namespace DotnetTuiToolkit;

/// <summary>
/// Wraps another <see cref="IRenderable"/> in a rectangular frame with an optional title in the top border.
/// </summary>
/// <remarks>
/// Panels are immutable: configuration is set through init-only properties. The frame takes two columns for the
/// left and right borders plus <c>2 * Padding</c> columns of horizontal padding; the content is rendered into what
/// remains. Negative padding is treated as zero. Content lines shorter than the inner width are filled with spaces,
/// so every rendered line has the same length.
/// </remarks>
public sealed class Panel : IRenderable
{
    private const int BorderWidth = 2;

    private readonly IRenderable _content;

    /// <summary>
    /// Initializes a new panel around <paramref name="content"/>.
    /// </summary>
    /// <param name="content">Component drawn inside the frame.</param>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    public Panel(IRenderable content)
    {
        ArgumentNullException.ThrowIfNull(content);

        _content = content;
    }

    /// <summary>
    /// Gets or initializes the characters used to draw the frame. Defaults to <see cref="BoxBorder.Square"/>.
    /// </summary>
    public BoxBorder Border { get; init; } = BoxBorder.Square;

    /// <summary>
    /// Gets or initializes the style applied to border characters and the title, or <see langword="null"/> for the default style.
    /// </summary>
    public Style? BorderStyle { get; init; }

    /// <summary>
    /// Gets or initializes the title embedded in the top border as <c> Title </c>, or <see langword="null"/> for no title.
    /// A title wider than the top border is truncated.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Gets or initializes the number of spaces between each vertical border and the content. Defaults to 1.
    /// </summary>
    public int Padding { get; init; } = 1;

    /// <summary>
    /// Gets or initializes a value indicating whether the panel fills the width it is given. Defaults to <see langword="true"/>.
    /// When <see langword="false"/>, the panel is as wide as the content's preferred width plus its frame, capped at the given width.
    /// </summary>
    public bool Expand { get; init; } = true;

    private int Gutter => Math.Max(0, Padding);

    private int Chrome => BorderWidth + (2 * Gutter);

    /// <inheritdoc />
    public Measurement Measure(int maxWidth)
    {
        var limit = Math.Max(0, maxWidth);
        var content = _content.Measure(Math.Max(0, limit - Chrome));

        return new Measurement(
            Math.Min(content.Min + Chrome, limit),
            Math.Min(content.Preferred + Chrome, limit));
    }

    /// <inheritdoc />
    public IEnumerable<Segment> Render(int width)
    {
        var outerWidth = Expand ? width : Measure(width).Preferred;
        var innerWidth = outerWidth - Chrome;

        if (innerWidth < 1)
        {
            yield break;
        }

        var interior = outerWidth - BorderWidth;
        var lines = new List<IReadOnlyList<Segment>> { TopBorder(interior) };

        foreach (var line in SplitLines(_content.Render(innerWidth)))
        {
            lines.Add(ContentLine(line, innerWidth));
        }

        lines.Add(BottomBorder(interior));

        for (var i = 0; i < lines.Count; i++)
        {
            if (i > 0)
            {
                yield return Segment.LineBreak;
            }

            foreach (var segment in lines[i])
            {
                yield return segment;
            }
        }
    }

    private List<Segment> TopBorder(int interior)
    {
        var label = Title is null ? string.Empty : $" {TextSanitizer.SingleLine(Title)} ";
        if (label.Length > interior)
        {
            label = label[..interior];
        }

        var line = new List<Segment>();
        AddRun(line, Border.TopLeft.ToString(), BorderStyle);
        AddRun(line, label, BorderStyle);
        AddRun(line, new string(Border.Top, interior - label.Length), BorderStyle);
        AddRun(line, Border.TopRight.ToString(), BorderStyle);
        return line;
    }

    private List<Segment> BottomBorder(int interior)
    {
        var line = new List<Segment>();
        AddRun(line, Border.BottomLeft.ToString(), BorderStyle);
        AddRun(line, new string(Border.Bottom, interior), BorderStyle);
        AddRun(line, Border.BottomRight.ToString(), BorderStyle);
        return line;
    }

    private List<Segment> ContentLine(IReadOnlyList<Segment> content, int innerWidth)
    {
        var contentWidth = content.Sum(segment => segment.Text.Length);
        var fill = Math.Max(0, innerWidth - contentWidth) + Gutter;

        var line = new List<Segment>();
        AddRun(line, Border.Left.ToString(), BorderStyle);
        AddRun(line, new string(' ', Gutter), null);
        line.AddRange(content);
        AddRun(line, new string(' ', fill), null);
        AddRun(line, Border.Right.ToString(), BorderStyle);
        return line;
    }

    private static List<List<Segment>> SplitLines(IEnumerable<Segment> segments)
    {
        var lines = new List<List<Segment>> { new() };

        foreach (var segment in segments)
        {
            if (segment.IsLineBreak)
            {
                lines.Add(new List<Segment>());
            }
            else
            {
                lines[^1].Add(segment);
            }
        }

        return lines;
    }

    private static void AddRun(List<Segment> line, string text, Style? style)
    {
        if (text.Length > 0)
        {
            line.Add(new Segment(text, style));
        }
    }
}
