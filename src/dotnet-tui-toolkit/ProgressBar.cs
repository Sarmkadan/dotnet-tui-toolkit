namespace DotnetTuiToolkit;

/// <summary>
/// A single-line horizontal bar showing how far <see cref="Value"/> has progressed toward <see cref="Total"/>.
/// Optionally shows a left-hand <see cref="Label"/> and a right-hand percentage.
/// </summary>
public sealed class ProgressBar : IRenderable
{
    private const int MinBarWidth = 4;
    private const int PercentageWidth = 5;
    private static readonly string[] PartialBlocks = ["▏", "▎", "▍", "▌", "▋", "▊", "▉"];

    private double _value;

    /// <summary>
    /// Initializes a new progress bar.
    /// </summary>
    /// <param name="total">Value that represents 100%. Values less than or equal to zero render as 0%.</param>
    /// <param name="value">Current progress, clamped to the range [0, <paramref name="total"/>].</param>
    public ProgressBar(double total, double value = 0)
    {
        Total = total;
        Value = value;
    }

    /// <summary>
    /// Gets or initializes the value that represents 100% completion.
    /// </summary>
    public double Total { get; init; }

    /// <summary>
    /// Gets or initializes the current progress. Reads are clamped to the range [0, <see cref="Total"/>];
    /// a non-finite or NaN value reads as 0.
    /// </summary>
    public double Value
    {
        get => Total > 0 && !double.IsNaN(_value) ? Math.Min(Math.Max(_value, 0), Total) : 0;
        init => _value = value;
    }

    /// <summary>
    /// Gets or initializes the text shown to the left of the bar, or <see langword="null"/> for no label.
    /// </summary>
    public string? Label { get; init; }

    /// <summary>
    /// Gets or initializes a value indicating whether the percentage is shown to the right of the bar. Defaults to <see langword="true"/>.
    /// </summary>
    public bool ShowPercentage { get; init; } = true;

    /// <summary>
    /// Gets or initializes a value indicating whether Unicode block characters are used. When <see langword="false"/>, the bar uses <c>#</c> and <c>-</c>.
    /// Defaults to <see langword="true"/>.
    /// </summary>
    public bool UseUnicode { get; init; } = true;

    /// <summary>
    /// Gets or initializes the style applied to the filled part of the bar. Defaults to green foreground.
    /// </summary>
    public Style CompletedStyle { get; init; } = new(ConsoleColor.Green);

    /// <summary>
    /// Gets or initializes the style applied to the unfilled part of the bar. Defaults to dark gray foreground.
    /// </summary>
    public Style RemainingStyle { get; init; } = new(ConsoleColor.DarkGray);

    private double Fraction => Total > 0 ? Value / Total : 0;

    private int Percent => (int)Math.Round(Fraction * 100, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Returns a copy of this progress bar with <see cref="Value"/> replaced. The original instance is not modified.
    /// </summary>
    /// <param name="value">New progress value; clamped the same way as <see cref="Value"/>.</param>
    /// <returns>A new <see cref="ProgressBar"/> with the updated value.</returns>
    public ProgressBar WithValue(double value)
    {
        var copy = (ProgressBar)MemberwiseClone();
        copy._value = value;
        return copy;
    }

    /// <inheritdoc />
    public Measurement Measure(int maxWidth)
    {
        var limit = Math.Max(0, maxWidth);
        var labelWidth = HasLabel ? Label!.Length + 1 : 0;
        var percentageWidth = ShowPercentage ? PercentageWidth : 0;
        var min = labelWidth + percentageWidth + MinBarWidth;

        return new Measurement(Math.Min(min, limit), limit);
    }

    /// <inheritdoc />
    public IEnumerable<Segment> Render(int width)
    {
        if (width <= 0)
        {
            yield break;
        }

        // Drop the label first, then the percentage, when there is no room for them plus a minimal bar.
        var label = HasLabel ? Label + " " : string.Empty;
        var percentage = ShowPercentage ? $"{Percent,4}%" : string.Empty;
        if (width < label.Length + percentage.Length + MinBarWidth)
        {
            label = string.Empty;
        }

        if (width < percentage.Length + MinBarWidth)
        {
            percentage = string.Empty;
        }

        var barWidth = width - label.Length - percentage.Length;

        if (label.Length > 0)
        {
            yield return new Segment(label);
        }

        foreach (var segment in RenderBar(barWidth))
        {
            yield return segment;
        }

        if (percentage.Length > 0)
        {
            yield return new Segment(percentage);
        }
    }

    private bool HasLabel => !string.IsNullOrEmpty(Label);

    private IEnumerable<Segment> RenderBar(int barWidth)
    {
        if (barWidth <= 0)
        {
            yield break;
        }

        // Work in eighths of a cell so Unicode partial blocks can express fractional fill.
        var eighths = (int)Math.Floor(Fraction * barWidth * 8 + 1e-9);
        var fullCells = eighths / 8;
        var partialIndex = UseUnicode ? eighths % 8 : 0;

        var filled = new string(UseUnicode ? '█' : '#', fullCells);
        if (partialIndex > 0)
        {
            filled += PartialBlocks[partialIndex - 1];
        }

        var remaining = barWidth - fullCells - (partialIndex > 0 ? 1 : 0);

        if (filled.Length > 0)
        {
            yield return new Segment(filled, CompletedStyle);
        }

        if (remaining > 0)
        {
            yield return new Segment(new string(UseUnicode ? '░' : '-', remaining), RemainingStyle);
        }
    }
}
