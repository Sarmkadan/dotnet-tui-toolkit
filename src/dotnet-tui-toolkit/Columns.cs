namespace DotnetTuiToolkit;

/// <summary>
/// Lays out child components side by side, separated by a fixed gap, and aligns their lines row by row.
/// </summary>
/// <remarks>
/// Columns are immutable: configuration is set through init-only properties. The width left after the gaps is divided
/// among the children by <see cref="Ratios"/>, or equally when it is <see langword="null"/>. Each child receives at least
/// its minimum width when the minimums fit; otherwise the width is divided by the same weights without minimums. Each child's
/// lines are padded with spaces to its column width, so every rendered line has the same length.
/// </remarks>
public sealed class Columns : IRenderable
{
    private readonly IRenderable[] _children;

    /// <summary>
    /// Initializes a new column layout from the given children, in display order.
    /// </summary>
    /// <param name="children">Components laid out from left to right.</param>
    /// <exception cref="ArgumentNullException"><paramref name="children"/> or one of its elements is <see langword="null"/>.</exception>
    public Columns(params IRenderable[] children)
        : this((IEnumerable<IRenderable>)children)
    {
    }

    /// <summary>
    /// Initializes a new column layout from the given children, in display order.
    /// </summary>
    /// <param name="children">Components laid out from left to right.</param>
    /// <exception cref="ArgumentNullException"><paramref name="children"/> or one of its elements is <see langword="null"/>.</exception>
    public Columns(IEnumerable<IRenderable> children)
    {
        ArgumentNullException.ThrowIfNull(children);

        _children = children.ToArray();
        if (_children.Any(child => child is null))
        {
            throw new ArgumentNullException(nameof(children), "Columns cannot contain null children.");
        }
    }

    /// <summary>
    /// Gets or initializes the number of spaces between adjacent columns. Defaults to 1. Negative values are treated as zero.
    /// </summary>
    public int Gap { get; init; } = 1;

    /// <summary>
    /// Gets or initializes the relative weight of each column, in child order, or <see langword="null"/> for equal columns.
    /// The list must have one entry per child. Negative weights are treated as zero. Each column receives its proportional
    /// share, rounded down, and the rounding remainder goes to the last column.
    /// </summary>
    public IReadOnlyList<int>? Ratios { get; init; }

    /// <summary>
    /// Gets or initializes a value indicating whether the columns fill the width they are given. Defaults to <see langword="true"/>.
    /// When <see langword="false"/>, the layout is as wide as the children's preferred widths plus gaps, capped at the given width.
    /// </summary>
    public bool Expand { get; init; } = true;

    private int GapWidth => Math.Max(0, Gap);

    private int TotalGapWidth => Math.Max(0, _children.Length - 1) * GapWidth;

    /// <inheritdoc />
    public Measurement Measure(int maxWidth)
    {
        var limit = Math.Max(0, maxWidth);
        var childLimit = Math.Max(0, limit - TotalGapWidth);
        var measurements = _children.Select(child => child.Measure(childLimit)).ToArray();

        return new Measurement(
            Math.Min(measurements.Sum(measurement => measurement.Min) + TotalGapWidth, limit),
            Math.Min(measurements.Sum(measurement => measurement.Preferred) + TotalGapWidth, limit));
    }

    /// <inheritdoc />
    public IEnumerable<Segment> Render(int width)
    {
        if (_children.Length == 0)
        {
            yield break;
        }

        var outerWidth = Expand ? width : Measure(width).Preferred;
        var widths = ColumnWidths(Math.Max(0, outerWidth - TotalGapWidth));

        var columns = _children
            .Select((child, i) => SplitLines(child.Render(widths[i])))
            .ToArray();

        var rowCount = columns.Max(lines => lines.Count);
        for (var row = 0; row < rowCount; row++)
        {
            if (row > 0)
            {
                yield return Segment.LineBreak;
            }

            var line = new List<Segment>();
            for (var column = 0; column < columns.Length; column++)
            {
                if (column > 0)
                {
                    AddRun(line, new string(' ', GapWidth), null);
                }

                var cell = row < columns[column].Count ? columns[column][row] : new List<Segment>();
                var cellWidth = cell.Sum(segment => segment.Text.Length);

                line.AddRange(cell);
                AddRun(line, new string(' ', Math.Max(0, widths[column] - cellWidth)), null);
            }

            foreach (var segment in line)
            {
                yield return segment;
            }
        }
    }

    private int[] ColumnWidths(int available)
    {
        var count = _children.Length;
        var weights = Weights(count);
        var minimums = _children.Select(child => child.Measure(available).Min).ToArray();

        if (minimums.Sum() > available)
        {
            return Share(available, weights, proportional: Ratios is not null);
        }

        var widths = new int[count];
        var locked = new bool[count];

        // Columns whose proportional share falls below their minimum are pinned at that minimum and the rest is
        // shared again. Each pass pins at least one column or finishes, so the loop runs at most `count` times.
        while (true)
        {
            var free = Enumerable.Range(0, count).Where(i => !locked[i]).ToArray();
            var lockedTotal = Enumerable.Range(0, count).Where(i => locked[i]).Sum(i => widths[i]);
            var shares = Share(
                available - lockedTotal,
                free.Select(i => weights[i]).ToArray(),
                proportional: Ratios is not null);

            var pinned = false;
            for (var k = 0; k < free.Length; k++)
            {
                if (shares[k] < minimums[free[k]])
                {
                    widths[free[k]] = minimums[free[k]];
                    locked[free[k]] = true;
                    pinned = true;
                }
            }

            if (!pinned)
            {
                for (var k = 0; k < free.Length; k++)
                {
                    widths[free[k]] = shares[k];
                }

                return widths;
            }
        }
    }

    private long[] Weights(int count)
    {
        if (Ratios is null)
        {
            return Enumerable.Repeat(1L, count).ToArray();
        }

        if (Ratios.Count != count)
        {
            throw new InvalidOperationException(
                $"{nameof(Ratios)} has {Ratios.Count} entries but there are {count} columns.");
        }

        var weights = Ratios.Select(ratio => (long)Math.Max(0, ratio)).ToArray();
        return weights.Sum() > 0 ? weights : Enumerable.Repeat(1L, count).ToArray();
    }

    private static int[] Share(int total, long[] weights, bool proportional)
    {
        var count = weights.Length;
        if (count == 0)
        {
            return [];
        }

        var weightSum = weights.Sum();
        var shares = weights
            .Select(weight => weightSum == 0 ? 0 : (int)(total * weight / weightSum))
            .ToArray();

        var remainder = total - shares.Sum();
        if (proportional)
        {
            shares[^1] += remainder;
        }
        else
        {
            for (var i = 0; i < remainder; i++)
            {
                shares[i] += 1;
            }
        }

        return shares;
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
