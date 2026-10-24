namespace DotnetTuiToolkit;

/// <summary>
/// A single-line horizontal bar showing how far <see cref="Value"/> has progressed toward <see cref="Total"/>.
/// Optionally shows a left-hand <see cref="Label"/> and a right-hand percentage.
/// </summary>
/// <remarks>
/// Non-finite numbers (NaN, infinities) and invalid arguments are rejected on construction and on every update.
/// Finite progress values outside [0, <see cref="Total"/>] are clamped rather than rejected.
/// </remarks>
public sealed class ProgressBar : IRenderable
{
    private const int MinBarWidth = 4;
    private const int PercentageWidth = 5;
    private static readonly string[] PartialBlocks = ["▏", "▎", "▍", "▌", "▋", "▊", "▉"];

    private double _total;
    private double _value;
    private string? _label;
    private Style _completedStyle = new(ConsoleColor.Green);
    private Style _remainingStyle = new(ConsoleColor.DarkGray);

    /// <summary>
    /// Initializes a new progress bar.
    /// </summary>
    /// <param name="total">Value that represents 100%. Zero renders as 0%.</param>
    /// <param name="value">Current progress, clamped to the range [0, <paramref name="total"/>]. Finite values outside that range are clamped, not rejected.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="total"/> is NaN, infinite, or negative, or <paramref name="value"/> is NaN or infinite.
    /// </exception>
    public ProgressBar(double total, double value = 0)
    {
        _total = ValidateTotal(total, nameof(total));
        _value = ValidateValue(value, nameof(value));
    }

    /// <summary>
    /// Gets or initializes the value that represents 100% completion. Must be finite and not negative.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is NaN, infinite, or negative.</exception>
    public double Total
    {
        get => _total;
        init => _total = ValidateTotal(value, nameof(Total));
    }

    /// <summary>
    /// Gets or initializes the current progress. Reads are clamped to the range [0, <see cref="Total"/>].
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is NaN or infinite. Finite values outside the range are clamped, not rejected.</exception>
    public double Value
    {
        get => Math.Min(Math.Max(_value, 0), Total);
        init => _value = ValidateValue(value, nameof(Value));
    }

    /// <summary>
    /// Gets or initializes the text shown to the left of the bar, or <see langword="null"/> for no label.
    /// </summary>
    /// <exception cref="ArgumentException">The value contains a control character, such as a line break or tab.</exception>
    public string? Label
    {
        get => _label;
        init => _label = ValidateLabel(value);
    }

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
    /// <exception cref="ArgumentNullException">The value is <see langword="null"/>.</exception>
    public Style CompletedStyle
    {
        get => _completedStyle;
        init => _completedStyle = ValidateStyle(value, nameof(CompletedStyle));
    }

    /// <summary>
    /// Gets or initializes the style applied to the unfilled part of the bar. Defaults to dark gray foreground.
    /// </summary>
    /// <exception cref="ArgumentNullException">The value is <see langword="null"/>.</exception>
    public Style RemainingStyle
    {
        get => _remainingStyle;
        init => _remainingStyle = ValidateStyle(value, nameof(RemainingStyle));
    }

    private double Fraction => Total > 0 ? Value / Total : 0;

    private int Percent => (int)Math.Round(Fraction * 100, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Returns a copy of this progress bar with <see cref="Value"/> replaced. The original instance is not modified.
    /// </summary>
    /// <param name="value">New progress value; finite values are clamped the same way as <see cref="Value"/>.</param>
    /// <returns>A new <see cref="ProgressBar"/> with the updated value.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is NaN or infinite.</exception>
    public ProgressBar WithValue(double value)
    {
        var copy = (ProgressBar)MemberwiseClone();
        copy._value = ValidateValue(value, nameof(value));
        return copy;
    }

    /// <summary>
    /// Computes the width range this progress bar occupies within <paramref name="maxWidth"/> columns.
    /// </summary>
    /// <param name="maxWidth">Maximum width in columns the parent can offer. Must not be negative.</param>
    /// <returns>The minimum (label, percentage and a minimal bar) and preferred (<paramref name="maxWidth"/>) widths.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxWidth"/> is negative.</exception>
    public Measurement Measure(int maxWidth)
    {
        if (maxWidth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxWidth), maxWidth, "Max width must not be negative.");
        }

        var labelWidth = HasLabel ? Label!.Length + 1 : 0;
        var percentageWidth = ShowPercentage ? PercentageWidth : 0;
        var min = labelWidth + percentageWidth + MinBarWidth;

        return new Measurement(Math.Min(min, maxWidth), maxWidth);
    }

    /// <summary>
    /// Renders the progress bar as a single line exactly <paramref name="width"/> columns wide.
    /// </summary>
    /// <param name="width">Width in columns. Zero yields an empty sequence; the label and percentage are dropped when there is no room for them.</param>
    /// <returns>Segments for the label, bar and percentage, in that order, without line breaks.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> is negative.</exception>
    public IEnumerable<Segment> Render(int width)
    {
        if (width < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "Width must not be negative.");
        }

        return RenderLine(width);
    }

    private static double ValidateTotal(double total, string paramName)
    {
        if (!double.IsFinite(total))
        {
            throw new ArgumentOutOfRangeException(paramName, total, "Total must be a finite number.");
        }

        if (total < 0)
        {
            throw new ArgumentOutOfRangeException(paramName, total, "Total must not be negative.");
        }

        return total;
    }

    private static double ValidateValue(double value, string paramName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Value must be a finite number.");
        }

        return value;
    }

    private static string? ValidateLabel(string? label)
    {
        if (label is null)
        {
            return null;
        }

        foreach (var c in label)
        {
            if (char.IsControl(c))
            {
                throw new ArgumentException($"Label must not contain control characters (found U+{(int)c:X4}).", nameof(Label));
            }
        }

        return label;
    }

    private static Style ValidateStyle(Style? style, string paramName)
    {
        ArgumentNullException.ThrowIfNull(style, paramName);

        return style;
    }

    private bool HasLabel => !string.IsNullOrEmpty(Label);

    private IEnumerable<Segment> RenderLine(int width)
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
