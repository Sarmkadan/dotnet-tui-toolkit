namespace DotnetTuiToolkit;

/// <summary>
/// A grid of text cells drawn with box-drawing borders, with an optional header row and a title in the top border.
/// </summary>
/// <remarks>
/// Tables are immutable: <see cref="AddColumn(TableColumn)"/>, <see cref="AddColumn(string)"/> and <see cref="AddRow"/>
/// return new instances. When the natural width does not fit, the widest auto-sized column is narrowed one character at a time
/// (never below 3 columns) and its cells are truncated with an ellipsis; columns with an explicit width are narrowed only
/// after every auto-sized column has reached that minimum. Every rendered line has the same length.
/// </remarks>
public sealed class Table : IRenderable
{
    private const int MinColumnWidth = 3;
    private const int PaddingWidth = 2;

    /// <summary>
    /// Gets the columns in display order.
    /// </summary>
    public IReadOnlyList<TableColumn> Columns { get; private init; } = [];

    /// <summary>
    /// Gets the data rows in display order. Every row has exactly one cell per column.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<string>> Rows { get; private init; } = [];

    /// <summary>
    /// Gets or initializes a value indicating whether the header row and the separator beneath it are drawn.
    /// Defaults to <see langword="true"/>. When <see langword="false"/>, headers do not contribute to column widths.
    /// </summary>
    public bool ShowHeader { get; init; } = true;

    /// <summary>
    /// Gets or initializes a value indicating whether Unicode box-drawing characters are used. When <see langword="false"/>,
    /// the table uses <c>+</c>, <c>-</c> and <c>|</c>, and truncation uses <c>~</c>.
    /// </summary>
    public bool UseUnicode { get; init; } = true;

    /// <summary>
    /// Gets or initializes the style applied to border characters, or <see langword="null"/> for the default style.
    /// </summary>
    public Style? BorderStyle { get; init; }

    /// <summary>
    /// Gets or initializes the title centered in the top border, or <see langword="null"/> for no title.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Returns a new table with <paramref name="column"/> appended. Existing rows gain an empty cell in the new column.
    /// </summary>
    /// <param name="column">Column to append.</param>
    /// <returns>The new table.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="column"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="TableColumn.Width"/> is less than 1.</exception>
    public Table AddColumn(TableColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);

        if (column.Width is < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(column), column.Width, "Column width must be at least 1.");
        }

        var rows = Rows
            .Select(row => (IReadOnlyList<string>)row.Append(string.Empty).ToArray())
            .ToArray();

        return With([.. Columns, column], rows);
    }

    /// <summary>
    /// Returns a new table with a column that has only a header, sized to its content.
    /// </summary>
    /// <param name="header">Text shown in the header row.</param>
    /// <returns>The new table.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="header"/> is <see langword="null"/>.</exception>
    public Table AddColumn(string header)
    {
        ArgumentNullException.ThrowIfNull(header);

        return AddColumn(new TableColumn(header));
    }

    /// <summary>
    /// Returns a new table with a row appended.
    /// </summary>
    /// <param name="cells">One value per column, in column order.</param>
    /// <returns>The new table.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="cells"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="cells"/> does not contain exactly one value per column.</exception>
    public Table AddRow(params string[] cells)
    {
        ArgumentNullException.ThrowIfNull(cells);

        if (cells.Length != Columns.Count)
        {
            throw new ArgumentException(
                $"Row has {cells.Length} cells but the table has {Columns.Count} columns.",
                nameof(cells));
        }

        return With(Columns, [.. Rows, cells.ToArray()]);
    }

    /// <inheritdoc />
    public Measurement Measure(int maxWidth)
    {
        if (Columns.Count == 0)
        {
            return new Measurement(0, 0);
        }

        var limit = Math.Max(0, maxWidth);
        var natural = NaturalWidths().Sum() + ChromeWidth;

        return new Measurement(MinimumWidth, Math.Max(MinimumWidth, Math.Min(natural, limit)));
    }

    /// <inheritdoc />
    public IEnumerable<Segment> Render(int width)
    {
        if (Columns.Count == 0 || width < MinimumWidth)
        {
            yield break;
        }

        var glyphs = UseUnicode ? Glyphs.Unicode : Glyphs.Ascii;
        var widths = ColumnWidths(width);
        var lines = new List<IReadOnlyList<Segment>> { TopBorder(widths, glyphs) };

        if (ShowHeader)
        {
            lines.Add(CellLine(Columns.Select(column => column.Header).ToArray(), widths, glyphs, isHeader: true));
            lines.Add([new Segment(Rule(glyphs.MiddleLeft, glyphs.MiddleJoin, glyphs.MiddleRight, widths, glyphs.Horizontal), BorderStyle)]);
        }

        foreach (var row in Rows)
        {
            lines.Add(CellLine(row, widths, glyphs, isHeader: false));
        }

        lines.Add([new Segment(Rule(glyphs.BottomLeft, glyphs.BottomJoin, glyphs.BottomRight, widths, glyphs.Horizontal), BorderStyle)]);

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

    private int MinimumWidth => Columns.Count * (MinColumnWidth + PaddingWidth + 1) + 1;

    /// <summary>
    /// Width taken by vertical borders and cell padding: one border per column boundary plus two padding spaces per column.
    /// </summary>
    private int ChromeWidth => Columns.Count * (PaddingWidth + 1) + 1;

    private Table With(IReadOnlyList<TableColumn> columns, IReadOnlyList<IReadOnlyList<string>> rows) => new()
    {
        Columns = columns,
        Rows = rows,
        ShowHeader = ShowHeader,
        UseUnicode = UseUnicode,
        BorderStyle = BorderStyle,
        Title = Title,
    };

    private int[] NaturalWidths() => Columns
        .Select((column, index) => column.Width ?? Math.Max(
            ShowHeader ? Flatten(column.Header).Length : 0,
            Rows.Select(row => Flatten(row[index]).Length).DefaultIfEmpty(0).Max()))
        .ToArray();

    private int[] ColumnWidths(int width)
    {
        var widths = NaturalWidths();
        var budget = width - ChromeWidth;

        // Auto-sized columns give up space first so that explicit TableColumn.Width values are kept as long as possible.
        ShrinkToBudget(widths, budget, index => Columns[index].Width is null);
        ShrinkToBudget(widths, budget, index => Columns[index].Width is not null);

        return widths;
    }

    private void ShrinkToBudget(int[] widths, int budget, Func<int, bool> eligible)
    {
        var total = widths.Sum();

        while (total > budget)
        {
            var widest = -1;
            for (var i = 0; i < widths.Length; i++)
            {
                if (eligible(i) && widths[i] > MinColumnWidth && (widest < 0 || widths[i] > widths[widest]))
                {
                    widest = i;
                }
            }

            if (widest < 0)
            {
                break;
            }

            widths[widest]--;
            total--;
        }
    }

    private IReadOnlyList<Segment> TopBorder(int[] widths, Glyphs glyphs)
    {
        var line = Rule(glyphs.TopLeft, glyphs.TopJoin, glyphs.TopRight, widths, glyphs.Horizontal);
        if (string.IsNullOrEmpty(Title))
        {
            return [new Segment(line, BorderStyle)];
        }

        // The title sits between the corners and keeps one space of padding on each side.
        var interior = line.Length - 2;
        var available = interior - 2;
        if (available < 1)
        {
            return [new Segment(line, BorderStyle)];
        }

        var label = $" {Fit(Flatten(Title), available, glyphs.Ellipsis)} ";
        var start = 1 + (interior - label.Length) / 2;

        return
        [
            new Segment(line[..start], BorderStyle),
            new Segment(label),
            new Segment(line[(start + label.Length)..], BorderStyle),
        ];
    }

    private IReadOnlyList<Segment> CellLine(IReadOnlyList<string> cells, int[] widths, Glyphs glyphs, bool isHeader)
    {
        var segments = new List<Segment> { new(glyphs.Vertical, BorderStyle) };

        for (var i = 0; i < Columns.Count; i++)
        {
            var column = Columns[i];
            var text = Align(Fit(Flatten(cells[i]), widths[i], glyphs.Ellipsis), widths[i], column.Alignment);

            segments.Add(new Segment($" {text} ", isHeader ? column.HeaderStyle : null));
            segments.Add(new Segment(glyphs.Vertical, BorderStyle));
        }

        return segments;
    }

    private static string Rule(string left, string join, string right, int[] widths, string horizontal) =>
        left + string.Join(join, widths.Select(width => string.Concat(Enumerable.Repeat(horizontal, width + PaddingWidth)))) + right;

    private static string Fit(string text, int width, string ellipsis) =>
        text.Length <= width ? text : text[..(width - 1)] + ellipsis;

    private static string Align(string text, int width, Justify alignment)
    {
        var padding = width - text.Length;
        return alignment switch
        {
            Justify.Center => new string(' ', padding / 2) + text + new string(' ', padding - padding / 2),
            Justify.Right => new string(' ', padding) + text,
            _ => text + new string(' ', padding),
        };
    }

    private static string Flatten(string text) => TextSanitizer.SingleLine(text);

    private sealed record Glyphs(
        string TopLeft,
        string TopJoin,
        string TopRight,
        string MiddleLeft,
        string MiddleJoin,
        string MiddleRight,
        string BottomLeft,
        string BottomJoin,
        string BottomRight,
        string Horizontal,
        string Vertical,
        string Ellipsis)
    {
        public static Glyphs Unicode { get; } = new(
            "┌", "┬", "┐",
            "├", "┼", "┤",
            "└", "┴", "┘",
            "─", "│", "…");

        public static Glyphs Ascii { get; } = new(
            "+", "+", "+",
            "+", "+", "+",
            "+", "+", "+",
            "-", "|", "~");
    }
}
