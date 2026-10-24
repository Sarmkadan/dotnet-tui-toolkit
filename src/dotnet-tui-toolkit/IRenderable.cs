namespace DotnetTuiToolkit;

/// <summary>
/// A component that can measure itself and render into a fixed-size terminal region.
/// Every widget (table, tree, progress bar, layout panel) implements this contract.
/// </summary>
public interface IRenderable
{
    /// <summary>
    /// Computes the width range the component would like to occupy given the available width.
    /// </summary>
    /// <param name="maxWidth">Maximum width in columns the parent can offer.</param>
    /// <returns>The minimum and preferred width in columns.</returns>
    Measurement Measure(int maxWidth);

    /// <summary>
    /// Renders the component into a sequence of styled segments that fit within <paramref name="width"/>.
    /// </summary>
    /// <param name="width">Width in columns the component must fit into.</param>
    /// <returns>Segments in reading order; line breaks are represented by <see cref="Segment.LineBreak"/>.</returns>
    IEnumerable<Segment> Render(int width);
}

/// <summary>
/// Result of measuring an <see cref="IRenderable"/>. Values are validated on construction and on every <c>with</c> update.
/// </summary>
public readonly record struct Measurement
{
    private readonly int _min;
    private readonly int _preferred;

    /// <summary>
    /// Initializes a new measurement.
    /// </summary>
    /// <param name="Min">Smallest width in columns the component can render without truncating structure.</param>
    /// <param name="Preferred">Width the component would occupy if unconstrained.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="Min"/> or <paramref name="Preferred"/> is negative, or <paramref name="Preferred"/> is less than <paramref name="Min"/>.
    /// </exception>
    public Measurement(int Min, int Preferred)
    {
        if (Min < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Min), Min, "Min must not be negative.");
        }

        if (Preferred < Min)
        {
            throw new ArgumentOutOfRangeException(nameof(Preferred), Preferred, "Preferred must not be less than Min.");
        }

        _min = Min;
        _preferred = Preferred;
    }

    /// <summary>
    /// Gets the smallest width in columns the component can render without truncating structure.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative or greater than <see cref="Preferred"/>.</exception>
    public int Min
    {
        get => _min;
        init
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Min), value, "Min must not be negative.");
            }

            if (value > _preferred)
            {
                throw new ArgumentOutOfRangeException(nameof(Min), value, "Min must not be greater than Preferred.");
            }

            _min = value;
        }
    }

    /// <summary>
    /// Gets the width the component would occupy if unconstrained.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than <see cref="Min"/>.</exception>
    public int Preferred
    {
        get => _preferred;
        init
        {
            if (value < _min)
            {
                throw new ArgumentOutOfRangeException(nameof(Preferred), value, "Preferred must not be less than Min.");
            }

            _preferred = value;
        }
    }

    /// <summary>
    /// Deconstructs the measurement into its minimum and preferred widths.
    /// </summary>
    /// <param name="min">Receives <see cref="Min"/>.</param>
    /// <param name="preferred">Receives <see cref="Preferred"/>.</param>
    public void Deconstruct(out int min, out int preferred)
    {
        min = _min;
        preferred = _preferred;
    }
}

/// <summary>
/// A run of text with a single style, the atomic unit of terminal output.
/// </summary>
/// <remarks>
/// Line breaks are the only control character allowed in a segment, and only as a segment on its own
/// (<see cref="LineBreak"/>). Widgets that display arbitrary strings must split and sanitize them first.
/// </remarks>
public readonly record struct Segment
{
    private readonly string _text;

    /// <summary>
    /// Initializes a new segment.
    /// </summary>
    /// <param name="Text">Text content; must not contain control characters other than a lone <c>\n</c>.</param>
    /// <param name="Style">Style applied to the text, or <see langword="null"/> for the default style.</param>
    /// <exception cref="ArgumentNullException"><paramref name="Text"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="Text"/> contains a control character other than a segment consisting solely of <c>\n</c>.
    /// </exception>
    public Segment(string Text, Style? Style = null)
    {
        _text = Validate(Text);
        this.Style = Style;
    }

    /// <summary>
    /// Segment representing a line break.
    /// </summary>
    public static Segment LineBreak { get; } = new("\n");

    /// <summary>
    /// Gets the text content. Never contains control characters, except a segment that is exactly <c>\n</c>.
    /// </summary>
    /// <exception cref="ArgumentNullException">The value is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// The value contains a control character other than a segment consisting solely of <c>\n</c>.
    /// </exception>
    public string Text
    {
        get => _text;
        init => _text = Validate(value);
    }

    /// <summary>
    /// Gets the style applied to the text, or <see langword="null"/> for the default style.
    /// </summary>
    public Style? Style { get; init; }

    /// <summary>
    /// Gets a value indicating whether this segment is a line break.
    /// </summary>
    public bool IsLineBreak => Text == "\n";

    /// <summary>
    /// Deconstructs the segment into its text and style.
    /// </summary>
    /// <param name="text">Receives <see cref="Text"/>.</param>
    /// <param name="style">Receives <see cref="Style"/>.</param>
    public void Deconstruct(out string text, out Style? style)
    {
        text = Text;
        style = Style;
    }

    private static string Validate(string? text)
    {
        ArgumentNullException.ThrowIfNull(text, nameof(Text));

        if (text == "\n")
        {
            return text;
        }

        foreach (var c in text)
        {
            if (char.IsControl(c))
            {
                var hint = c == '\n' ? "; line breaks must be separate segments" : string.Empty;
                throw new ArgumentException($"Text must not contain control character U+{(int)c:X4}{hint}.", nameof(Text));
            }
        }

        return text;
    }
}
