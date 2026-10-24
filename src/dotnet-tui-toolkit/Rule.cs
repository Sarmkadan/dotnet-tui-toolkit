namespace DotnetTuiToolkit;

/// <summary>
/// A single-line horizontal divider that fills the available width, optionally carrying a <see cref="Title"/>
/// such as <c>─── Deploy ──────</c>.
/// </summary>
public sealed class Rule : IRenderable
{
    private const int TitlePadding = 1;
    private const int LineRunWidth = 2;
    private const int MinTitledWidth = LineRunWidth + TitlePadding * 2 + 1;

    /// <summary>
    /// Initializes a new rule.
    /// </summary>
    /// <param name="title">Text shown inside the rule, or <see langword="null"/> for a plain divider.</param>
    public Rule(string? title = null)
    {
        Title = title;
    }

    /// <summary>
    /// Gets or initializes the text shown inside the rule, or <see langword="null"/> for a plain divider.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Gets or initializes the style applied to the line characters. Defaults to dark gray foreground.
    /// </summary>
    public Style? LineStyle { get; init; } = new(ConsoleColor.DarkGray);

    /// <summary>
    /// Gets or initializes the style applied to the title. Defaults to bold.
    /// </summary>
    public Style? TitleStyle { get; init; } = new(Decoration: Decoration.Bold);

    /// <summary>
    /// Gets or initializes a value indicating whether Unicode box-drawing characters are used. When <see langword="false"/>,
    /// the rule uses <c>-</c> and truncated titles end with <c>~</c>. Defaults to <see langword="true"/>.
    /// </summary>
    public bool UseUnicode { get; init; } = true;

    /// <summary>
    /// Gets or initializes where the title sits along the line. Defaults to <see cref="Justify.Center"/>.
    /// </summary>
    public Justify Alignment { get; init; } = Justify.Center;

    private bool HasTitle => !string.IsNullOrWhiteSpace(Title);

    private char LineChar => UseUnicode ? '─' : '-';

    /// <inheritdoc />
    public Measurement Measure(int maxWidth)
    {
        var limit = Math.Max(0, maxWidth);

        return new Measurement(Math.Min(1, limit), limit);
    }

    /// <inheritdoc />
    public IEnumerable<Segment> Render(int width)
    {
        if (width <= 0)
        {
            yield break;
        }

        // Below this width there is no room for a padded title next to the line characters.
        if (!HasTitle || width < MinTitledWidth)
        {
            yield return Line(width);
            yield break;
        }

        // The title may use everything except two line characters on each side, which keeps the rule readable.
        var title = FitTitle(TextSanitizer.SingleLine(Title!), width - LineRunWidth * 2);
        var titleSegment = new Segment(new string(' ', TitlePadding) + title + new string(' ', TitlePadding), TitleStyle);
        var remaining = width - titleSegment.Text.Length;

        var (leading, trailing) = Alignment switch
        {
            Justify.Left => (LineRunWidth, remaining - LineRunWidth),
            Justify.Right => (remaining - LineRunWidth, LineRunWidth),
            _ => (remaining / 2, remaining - remaining / 2),
        };

        if (leading > 0)
        {
            yield return Line(leading);
        }

        yield return titleSegment;

        if (trailing > 0)
        {
            yield return Line(trailing);
        }
    }

    private Segment Line(int length) => new(new string(LineChar, length), LineStyle);

    private string FitTitle(string title, int maxLength)
    {
        if (title.Length <= maxLength)
        {
            return title;
        }

        var marker = UseUnicode ? "…" : "~";
        return title[..(maxLength - marker.Length)] + marker;
    }
}
