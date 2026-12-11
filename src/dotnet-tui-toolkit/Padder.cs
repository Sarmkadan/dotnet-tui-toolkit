namespace DotnetTuiToolkit;

/// <summary>
/// Blank space, in columns and rows, on each side of a <see cref="Padder"/>.
/// </summary>
public readonly record struct Padding
{
    /// <summary>
    /// Initializes padding with the given space on each side.
    /// </summary>
    /// <param name="left">Number of columns on the left side.</param>
    /// <param name="top">Number of rows above the content.</param>
    /// <param name="right">Number of columns on the right side.</param>
    /// <param name="bottom">Number of rows below the content.</param>
    /// <exception cref="ArgumentOutOfRangeException">Any side is negative.</exception>
    public Padding(int left, int top, int right, int bottom)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(left);
        ArgumentOutOfRangeException.ThrowIfNegative(top);
        ArgumentOutOfRangeException.ThrowIfNegative(right);
        ArgumentOutOfRangeException.ThrowIfNegative(bottom);

        Left = left;
        Top = top;
        Right = right;
        Bottom = bottom;
    }

    /// <summary>
    /// Gets the number of columns on the left side.
    /// </summary>
    public int Left { get; }

    /// <summary>
    /// Gets the number of rows above the content.
    /// </summary>
    public int Top { get; }

    /// <summary>
    /// Gets the number of columns on the right side.
    /// </summary>
    public int Right { get; }

    /// <summary>
    /// Gets the number of rows below the content.
    /// </summary>
    public int Bottom { get; }

    /// <summary>
    /// Padding with no space on any side.
    /// </summary>
    public static Padding Zero { get; } = new(0, 0, 0, 0);

    /// <summary>
    /// Creates padding with the same number of columns or rows on every side.
    /// </summary>
    /// <param name="all">Number of columns or rows on each side.</param>
    /// <returns>The padding.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="all"/> is negative.</exception>
    public static Padding Uniform(int all) => new(all, all, all, all);

    /// <summary>
    /// Creates padding with equal space left and right, and equal space top and bottom.
    /// </summary>
    /// <param name="horizontal">Number of columns on the left and right sides.</param>
    /// <param name="vertical">Number of rows on the top and bottom sides.</param>
    /// <returns>The padding.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Either value is negative.</exception>
    public static Padding Symmetric(int horizontal, int vertical) => new(horizontal, vertical, horizontal, vertical);
}

/// <summary>
/// Surrounds another <see cref="IRenderable"/> with blank space on each side.
/// </summary>
/// <remarks>
/// Padders are immutable: the fill style is set through an init-only property. The content is rendered into the width
/// that remains after the left and right padding; when that width is less than one column nothing is rendered. Content
/// lines shorter than the inner width are filled with spaces, so every rendered line has the same length.
/// </remarks>
public sealed class Padder : IRenderable
{
    private readonly IRenderable _content;
    private readonly Padding _padding;

    /// <summary>
    /// Initializes a new padder around <paramref name="content"/>.
    /// </summary>
    /// <param name="content">Component drawn inside the padding.</param>
    /// <param name="padding">Blank space to add on each side of the content.</param>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    public Padder(IRenderable content, Padding padding)
    {
        ArgumentNullException.ThrowIfNull(content);

        _content = content;
        _padding = padding;
    }

    /// <summary>
    /// Gets or initializes the style applied to the padding spaces, or <see langword="null"/> for the default style.
    /// </summary>
    public Style? Fill { get; init; }

    /// <inheritdoc />
    public Measurement Measure(int maxWidth)
    {
        var limit = Math.Max(0, maxWidth);
        var horizontal = _padding.Left + _padding.Right;
        var content = _content.Measure(Math.Max(0, limit - horizontal));

        return new Measurement(
            Math.Min(content.Min + horizontal, limit),
            Math.Min(content.Preferred + horizontal, limit));
    }

    /// <inheritdoc />
    public IEnumerable<Segment> Render(int width)
    {
        var innerWidth = width - _padding.Left - _padding.Right;

        if (innerWidth < 1)
        {
            yield break;
        }

        var lines = new List<List<Segment>>();

        for (var i = 0; i < _padding.Top; i++)
        {
            lines.Add(BlankLine(width));
        }

        foreach (var line in SplitLines(_content.Render(innerWidth)))
        {
            lines.Add(ContentLine(line, innerWidth));
        }

        for (var i = 0; i < _padding.Bottom; i++)
        {
            lines.Add(BlankLine(width));
        }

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

    private List<Segment> BlankLine(int width) => [new Segment(new string(' ', width), Fill)];

    private List<Segment> ContentLine(IReadOnlyList<Segment> content, int innerWidth)
    {
        var contentWidth = content.Sum(segment => segment.Text.Length);

        var line = new List<Segment>();
        AddRun(line, new string(' ', _padding.Left), Fill);
        line.AddRange(content);
        AddRun(line, new string(' ', Math.Max(0, innerWidth - contentWidth)), Fill);
        AddRun(line, new string(' ', _padding.Right), Fill);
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
