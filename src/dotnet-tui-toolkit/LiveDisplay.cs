namespace DotnetTuiToolkit;

/// <summary>
/// <see cref="ILiveDisplay"/> that redraws its region in place on an interactive terminal. On a redirected
/// stream it writes one frame per <see cref="RefreshAsync"/> or <see cref="StopAsync"/> call instead, so the
/// output stays readable in logs.
/// </summary>
/// <remarks>
/// The region is anchored to the row the cursor was on when the display was created. Rendered lines must fit
/// within the width, and the region must not scroll the terminal, because scrolling moves the anchor row.
/// </remarks>
internal sealed class LiveDisplay : ILiveDisplay
{
    private readonly ITerminal _terminal;
    private readonly TuiOptions _options;
    private readonly object _gate = new();
    private readonly CancellationTokenSource _cancellation;
    private readonly Task _loop;
    private readonly int _startRow;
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
    /// The final frame and the cursor restore always run, even when <paramref name="cancellationToken"/> is already
    /// cancelled, so the terminal is never left with a hidden cursor.
    /// </remarks>
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _stopped, 1) == 1)
        {
            return;
        }

        _cancellation.Cancel();

        try
        {
            await _loop.ConfigureAwait(false);
        }
        finally
        {
            Redraw();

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
        // Redraw over the previous frame's rows and blank any rows it used beyond the new frame.
        var rows = Math.Max(lines.Count, _lineCount);
        var frame = new List<Segment>();

        for (var i = 0; i < rows; i++)
        {
            var line = i < lines.Count ? lines[i] : [];
            var used = line.Sum(segment => segment.Text.Length);

            frame.AddRange(line);

            if (used < width)
            {
                frame.Add(new Segment(new string(' ', width - used), _options.DefaultStyle));
            }

            frame.Add(Segment.LineBreak);
        }

        _terminal.SetCursorPosition(0, _startRow);
        _terminal.Write(frame);

        // Park the cursor just below the new frame so whatever is printed next follows it.
        if (rows > lines.Count)
        {
            _terminal.SetCursorPosition(0, _startRow + lines.Count);
        }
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
