namespace DotnetTuiToolkit;

/// <summary>
/// <see cref="ILiveDisplay"/> that redraws its region in place on an interactive terminal. On a redirected
/// stream it writes one frame per <see cref="RefreshAsync"/> or <see cref="StopAsync"/> call instead, so the
/// output stays readable in logs.
/// </summary>
/// <remarks>
/// The region is anchored to the row the cursor was on when the display was created. Lines wider than the width
/// are cut, and a frame taller than the space below the anchor is scrolled into place or truncated so the
/// anchor stays valid.
/// </remarks>
internal sealed class LiveDisplay : ILiveDisplay
{
    private readonly ITerminal _terminal;
    private readonly TuiOptions _options;
    private readonly object _gate = new();
    private readonly CancellationTokenSource _cancellation;
    private readonly Task _loop;
    private int _startRow;
    private volatile IRenderable _content;
    private volatile bool _dirty = true;
    private int _stopped;

    // Guarded by _gate.
    private int _lineCount;
    private bool _cursorHidden;

    /// <summary>
    /// Creates the display and starts its background refresh loop. Nothing is drawn until the first redraw.
    /// </summary>
    /// <param name="terminal">Terminal the region is drawn into.</param>
    /// <param name="options">Rendering options, including the refresh rate and cursor behaviour.</param>
    /// <param name="initial">Content shown until the first <see cref="Update"/>.</param>
    /// <param name="cancellationToken">Token that stops the refresh loop.</param>
    public LiveDisplay(ITerminal terminal, TuiOptions options, IRenderable initial, CancellationToken cancellationToken)
    {
        _terminal = terminal;
        _options = options;
        _content = initial;
        _cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        if (terminal.IsInteractive)
        {
            _startRow = terminal.CursorRow;

            if (options.HideCursorDuringLive)
            {
                terminal.SetCursorVisible(false);
                _cursorHidden = true;
            }
        }

        _loop = Task.Run(() => RunAsync(_cancellation.Token));
    }

    /// <inheritdoc />
    public void Update(IRenderable content)
    {
        ArgumentNullException.ThrowIfNull(content);

        _content = content;
        _dirty = true;
    }

    /// <inheritdoc />
    public Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (Volatile.Read(ref _stopped) == 0)
        {
            Redraw();
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    /// <remarks>
    /// If <paramref name="cancellationToken"/> is already cancelled, the call throws without stopping and the display
    /// stays usable. Once stopping has begun, the final frame and the cursor restore always run, even if the wait for
    /// the refresh loop is cancelled, so the terminal is never left with a hidden cursor. On a redirected stream the
    /// final frame is written only when content changed since the last draw.
    /// </remarks>
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (Interlocked.Exchange(ref _stopped, 1) == 1)
        {
            return;
        }

        _cancellation.Cancel();

        try
        {
            await _loop.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (_dirty || _terminal.IsInteractive)
            {
                Redraw();
            }

            lock (_gate)
            {
                if (_cursorHidden)
                {
                    _terminal.SetCursorVisible(true);
                    _cursorHidden = false;
                }
            }
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync() => await StopAsync().ConfigureAwait(false);

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        if (!_terminal.IsInteractive)
        {
            return;
        }

        using var timer = new PeriodicTimer(_options.RefreshRate);

        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                if (_dirty)
                {
                    Redraw();
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Stopping is the normal way out of the loop.
        }
    }

    private void Redraw()
    {
        lock (_gate)
        {
            _dirty = false;

            var width = _options.FixedWidth ?? _terminal.Width;
            var lines = SplitLines(_content.Render(width));

            if (_terminal.IsInteractive)
            {
                DrawInPlace(lines, width);
            }
            else
            {
                DrawAppended(lines);
            }

            _lineCount = lines.Count;
        }
    }

    private void DrawInPlace(List<List<Segment>> lines, int width)
    {
        var height = _terminal.Height;

        if (lines.Count > Math.Max(1, height - _startRow) && _startRow > 0)
        {
            // Scroll once from the bottom row so the frame ends at the bottom and the anchor moves up with it.
            var newStartRow = Math.Max(0, height - lines.Count);
            var scrollBy = _startRow - newStartRow;

            if (scrollBy > 0)
            {
                _terminal.SetCursorPosition(0, height - 1);
                _terminal.Write(Enumerable.Repeat(Segment.LineBreak, scrollBy));
                _startRow = newStartRow;
            }
        }

        if (lines.Count > height)
        {
            // Keep what fits above the marker row. The caller's list is trimmed so the line count stays accurate.
            var keep = Math.Max(1, height - 1);

            lines.RemoveRange(keep, lines.Count - keep);
            lines[keep - 1] = [new Segment("...", _options.DefaultStyle)];
        }

        // Redraw over the previous frame's rows and blank any rows it used beyond the new frame.
        var rows = Math.Max(lines.Count, _lineCount);
        var frame = new List<Segment>();

        for (var i = 0; i < rows; i++)
        {
            var line = i < lines.Count ? FitToWidth(lines[i], width) : [];
            var used = line.Sum(segment => segment.Text.Length);

            frame.AddRange(line);

            if (used < width)
            {
                frame.Add(new Segment(new string(' ', width - used), _options.DefaultStyle));
            }

            // A break on the last terminal row would scroll the terminal and move the anchor, so skip it there.
            if (_startRow + i + 1 < height)
            {
                frame.Add(Segment.LineBreak);
            }
        }

        _terminal.SetCursorPosition(0, _startRow);
        _terminal.Write(frame);

        // Park the cursor just below the new frame so whatever is printed next follows it.
        if (rows > lines.Count)
        {
            _terminal.SetCursorPosition(0, _startRow + lines.Count);
        }
    }

    private static List<Segment> FitToWidth(List<Segment> line, int width)
    {
        var fitted = new List<Segment>();
        var remaining = width;

        foreach (var segment in line)
        {
            if (remaining <= 0)
            {
                break;
            }

            var text = segment.Text.Length > remaining ? segment.Text[..remaining] : segment.Text;

            fitted.Add(new Segment(text, segment.Style));
            remaining -= text.Length;
        }

        return fitted;
    }

    private void DrawAppended(List<List<Segment>> lines)
    {
        var frame = new List<Segment>();

        foreach (var line in lines)
        {
            frame.AddRange(line);
            frame.Add(Segment.LineBreak);
        }

        _terminal.Write(frame);
    }

    private List<List<Segment>> SplitLines(IEnumerable<Segment> segments)
    {
        var lines = new List<List<Segment>>();
        var current = new List<Segment>();

        foreach (var segment in segments)
        {
            if (segment.IsLineBreak)
            {
                lines.Add(current);
                current = [];
                continue;
            }

            current.Add(new Segment(segment.Text, _options.DefaultStyle.Combine(segment.Style ?? Style.Plain)));
        }

        if (current.Count > 0 || lines.Count == 0)
        {
            lines.Add(current);
        }

        return lines;
    }
}
