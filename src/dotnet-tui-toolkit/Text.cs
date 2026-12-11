using System.Text;

namespace DotnetTuiToolkit;

/// <summary>
/// A block of plain text split on <c>\n</c>, with configurable overflow handling and alignment.
/// </summary>
public sealed class Text : IRenderable
{
    /// <summary>
    /// Initializes a new text widget.
    /// </summary>
    /// <param name="content">Text to display; line breaks are represented by <c>\n</c>.</param>
    /// <param name="style">Style applied to every rendered segment, or <see langword="null"/> for the default style.</param>
    public Text(string content, Style? style = null)
    {
        ArgumentNullException.ThrowIfNull(content);

        Content = TextSanitizer.Sanitize(content);
        Style = style;
    }

    /// <summary>
    /// Gets the text to display, with tabs replaced by spaces and other control characters removed.
    /// </summary>
    public string Content { get; }

    /// <summary>
    /// Gets the style applied to every rendered segment, or <see langword="null"/> for the default style.
    /// </summary>
    public Style? Style { get; }

    /// <summary>
    /// Gets or initializes how lines wider than the available width are handled. Defaults to <see cref="TextOverflow.Wrap"/>.
    /// </summary>
    public TextOverflow Overflow { get; init; } = TextOverflow.Wrap;

    /// <summary>
    /// Gets or initializes the horizontal alignment of each line. Defaults to <see cref="Justify.Left"/>.
    /// </summary>
    public Justify Alignment { get; init; } = Justify.Left;

    /// <inheritdoc />
    public Measurement Measure(int maxWidth)
    {
        var limit = Math.Max(0, maxWidth);
        var longestWord = Content
            .Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word.Length)
            .DefaultIfEmpty(0)
            .Max();
        var longestLine = Content.Split('\n').Max(line => line.Length);

        return new Measurement(Math.Min(longestWord, limit), Math.Min(longestLine, limit));
    }

    /// <inheritdoc />
    public IEnumerable<Segment> Render(int width)
    {
        if (width <= 0)
        {
            yield break;
        }

        var lines = Content.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0)
            {
                yield return Segment.LineBreak;
            }

            var fitted = Overflow == TextOverflow.Wrap
                ? WrapLine(lines[i], width)
                : new[] { FitLine(lines[i], width) };
            foreach (var line in fitted)
            {
                yield return new Segment(Align(line, width), Style);
            }
        }
    }

    private string FitLine(string line, int width) => Overflow switch
    {
        TextOverflow.Truncate when line.Length > width => line[..width],
        TextOverflow.Ellipsis when line.Length > width && width >= 4 => line[..(width - 1)] + "…",
        TextOverflow.Ellipsis when line.Length > width => new string('.', width),
        _ => line,
    };

    private IEnumerable<string> WrapLine(string line, int width)
    {
        if (line.Length <= width)
        {
            yield return line;
            yield break;
        }

        var current = new StringBuilder();
        var spaces = 0;
        var index = 0;
        while (index < line.Length)
        {
            if (line[index] == ' ')
            {
                spaces++;
                index++;
                continue;
            }

            var end = line.IndexOf(' ', index);
            if (end < 0)
            {
                end = line.Length;
            }

            var word = line[index..end];
            index = end;

            if (current.Length + spaces + word.Length <= width)
            {
                current.Append(' ', spaces).Append(word);
            }
            else
            {
                // Wrap point: the gap before the word is dropped, except a leading indent stays on the first line.
                if (current.Length == 0)
                {
                    current.Append(' ', Math.Min(spaces, width));
                }

                if (current.Length > 0)
                {
                    yield return current.ToString();
                    current.Clear();
                }

                var rest = word;
                while (rest.Length > width)
                {
                    yield return rest[..width];
                    rest = rest[width..];
                }

                current.Append(rest);
            }

            spaces = 0;
        }

        current.Append(' ', Math.Min(spaces, width - current.Length));
        yield return current.ToString();
    }

    private string Align(string line, int width)
    {
        var padding = width - line.Length;
        return Alignment switch
        {
            Justify.Center => new string(' ', padding / 2) + line + new string(' ', padding - padding / 2),
            Justify.Right => new string(' ', padding) + line,
            _ => line + new string(' ', padding),
        };
    }
}
