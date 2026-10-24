using System.Text;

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
    public TuiConsole(ITerminal terminal, TuiOptions? options = null)
    {
        _terminal = terminal ?? throw new ArgumentNullException(nameof(terminal));
        _options = options ?? new TuiOptions();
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

        if (effective.ColorMode == ColorMode.Auto)
        {
            effective.ColorMode = terminal.SupportsAnsi ? ColorMode.Standard : ColorMode.None;
        }

        return new TuiConsole(terminal, effective);
    }

    /// <summary>
    /// Renders a component once at the current cursor position, followed by a line break.
    /// </summary>
    /// <param name="renderable">Component to render.</param>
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
    public void WriteLine(string text, Style? style = null)
    {
        ArgumentNullException.ThrowIfNull(text);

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
    public Task<ILiveDisplay> LiveAsync(IRenderable initial, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Renders a component to a string without touching the terminal. Useful for tests and logging.
    /// </summary>
    /// <param name="renderable">Component to render.</param>
    /// <param name="width">Width in columns; <see langword="null"/> uses the terminal width.</param>
    /// <returns>Rendered text with ANSI sequences according to <see cref="TuiOptions.ColorMode"/>.</returns>
    public string RenderToString(IRenderable renderable, int? width = null)
    {
        ArgumentNullException.ThrowIfNull(renderable);

        var effectiveWidth = width ?? _options.FixedWidth ?? _terminal.Width;
        var emitColor = _options.ColorMode != ColorMode.None;
        var builder = new StringBuilder();

        foreach (var segment in renderable.Render(effectiveWidth))
        {
            if (segment.IsLineBreak)
            {
                builder.Append(Environment.NewLine);
            }
            else if (emitColor)
            {
                // Auto is treated as Standard here: no terminal probing, the 16 standard colors are always used.
                var style = _options.DefaultStyle.Combine(segment.Style ?? Style.Plain);
                builder.Append(AnsiWriter.Wrap(segment.Text, style));
            }
            else
            {
                builder.Append(segment.Text);
            }
        }

        return builder.ToString();
    }
}
