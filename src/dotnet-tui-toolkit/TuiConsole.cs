namespace DotnetTuiToolkit;

/// <summary>
/// Entry point of the toolkit. Owns an <see cref="ITerminal"/> and renders <see cref="IRenderable"/>
/// components into it, either as one-shot output or as a live region.
/// </summary>
public sealed class TuiConsole
{
    private readonly ITerminal _terminal;
    private readonly TuiOptions _options;

    /// <summary>
    /// Initializes a new instance bound to the given terminal.
    /// </summary>
    /// <param name="terminal">Terminal to render into.</param>
    /// <param name="options">Rendering options; <see langword="null"/> uses defaults.</param>
    /// <exception cref="ArgumentNullException"><paramref name="terminal"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <see cref="TuiOptions.RefreshRate"/> is zero or negative, or <see cref="TuiOptions.FixedWidth"/> is set to a value of zero or less.
    /// </exception>
    public TuiConsole(ITerminal terminal, TuiOptions? options = null)
    {
        _terminal = terminal ?? throw new ArgumentNullException(nameof(terminal));
        _options = options ?? new TuiOptions();

        if (_options.RefreshRate <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), _options.RefreshRate, "RefreshRate must be greater than zero.");
        }

        if (_options.FixedWidth is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), _options.FixedWidth, "FixedWidth must be greater than zero when set.");
        }
    }

    /// <summary>
    /// Gets the options this console was created with.
    /// </summary>
    public TuiOptions Options => _options;

    /// <summary>
    /// Gets the terminal this console renders into.
    /// </summary>
    public ITerminal Terminal => _terminal;

    /// <summary>
    /// Creates a console bound to the current process's standard output.
    /// </summary>
    /// <remarks>
    /// <see cref="ColorMode.Auto"/> is resolved against the terminal: <see cref="ColorMode.Standard"/> when it
    /// supports ANSI sequences, <see cref="ColorMode.None"/> otherwise. The caller's options are not modified.
    /// </remarks>
    /// <param name="options">Rendering options; <see langword="null"/> uses defaults.</param>
    /// <returns>A console ready to render.</returns>
    public static TuiConsole Create(TuiOptions? options = null)
    {
        var terminal = new SystemTerminal();
        var effective = (options ?? new TuiOptions()).Clone();

        effective.ColorMode = AnsiWriter.Resolve(effective.ColorMode, terminal);

        return new TuiConsole(terminal, effective);
    }

    /// <summary>
    /// Renders a component once at the current cursor position, followed by a line break.
    /// </summary>
    /// <param name="renderable">Component to render.</param>
    /// <exception cref="ArgumentNullException"><paramref name="renderable"/> is <see langword="null"/>.</exception>
    public void Write(IRenderable renderable)
    {
        ArgumentNullException.ThrowIfNull(renderable);

        var width = _options.FixedWidth ?? _terminal.Width;
        var segments = new List<Segment>();

        foreach (var segment in renderable.Render(width))
        {
            segments.Add(segment.IsLineBreak
                ? segment
                : new Segment(segment.Text, _options.DefaultStyle.Combine(segment.Style ?? Style.Plain)));
        }

        segments.Add(Segment.LineBreak);
        _terminal.Write(segments);
    }

    /// <summary>
    /// Writes a line of plain or styled text.
    /// </summary>
    /// <param name="text">Text to write.</param>
    /// <param name="style">Style to apply; <see langword="null"/> uses <see cref="TuiOptions.DefaultStyle"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="text"/> contains a control character other than <c>\n</c>, <c>\r</c> or <c>\t</c>.
    /// </exception>
    public void WriteLine(string text, Style? style = null)
    {
        ArgumentNullException.ThrowIfNull(text);

        foreach (var c in text)
        {
            if (char.IsControl(c) && c is not ('\n' or '\r' or '\t'))
            {
                throw new ArgumentException("Text must not contain control characters other than \\n, \\r and \\t.", nameof(text));
            }
        }

        var effectiveStyle = style ?? _options.DefaultStyle;
        var lines = text.Split(["\r\n", "\n"], StringSplitOptions.None);
        var segments = new List<Segment>(lines.Length * 2);

        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0)
            {
                segments.Add(Segment.LineBreak);
            }

            segments.Add(new Segment(lines[i], effectiveStyle));
        }

        segments.Add(Segment.LineBreak);
        _terminal.Write(segments);
    }

    /// <summary>
    /// Starts a live region that redraws <paramref name="initial"/> in place until disposed.
    /// </summary>
    /// <param name="initial">Content shown until the first <see cref="ILiveDisplay.Update"/>.</param>
    /// <param name="cancellationToken">Token that stops the live region.</param>
    /// <returns>Handle used to push updates and stop the region.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="initial"/> is <see langword="null"/>. Thrown synchronously, not via the returned task.</exception>
    public Task<ILiveDisplay> LiveAsync(IRenderable initial, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(initial);

        return LiveCoreAsync(initial, cancellationToken);
    }

    private async Task<ILiveDisplay> LiveCoreAsync(IRenderable initial, CancellationToken cancellationToken)
    {
        var live = new LiveDisplay(_terminal, _options, initial, cancellationToken);

        try
        {
            await live.RefreshAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            await live.DisposeAsync().ConfigureAwait(false);
            throw;
        }

        return live;
    }

    /// <summary>
    /// Renders a component to a string without touching the terminal. Useful for tests and logging.
    /// </summary>
    /// <param name="renderable">Component to render.</param>
    /// <param name="width">Width in columns; <see langword="null"/> uses the terminal width.</param>
    /// <returns>Rendered text with ANSI sequences according to <see cref="TuiOptions.ColorMode"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="renderable"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> is provided and is zero or negative.</exception>
    public string RenderToString(IRenderable renderable, int? width = null)
    {
        ArgumentNullException.ThrowIfNull(renderable);

        if (width is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "Width must be greater than zero when provided.");
        }

        var effectiveWidth = width ?? _options.FixedWidth ?? _terminal.Width;
        var segments = new List<Segment>();

        foreach (var segment in renderable.Render(effectiveWidth))
        {
            segments.Add(segment.IsLineBreak
                ? segment
                : new Segment(segment.Text, _options.DefaultStyle.Combine(segment.Style ?? Style.Plain)));
        }

        // Auto is not probed here: AnsiWriter emits the 16 standard colors for it, same as Standard.
        return AnsiWriter.Render(segments, _options.ColorMode, Environment.NewLine);
    }
}
