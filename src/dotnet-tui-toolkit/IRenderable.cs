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
/// Result of measuring an <see cref="IRenderable"/>.
/// </summary>
/// <param name="Min">Smallest width in columns the component can render without truncating structure.</param>
/// <param name="Preferred">Width the component would occupy if unconstrained.</param>
public readonly record struct Measurement(int Min, int Preferred);

/// <summary>
/// A run of text with a single style, the atomic unit of terminal output.
/// </summary>
/// <param name="Text">Text content; must not contain control characters.</param>
/// <param name="Style">Style applied to the text, or <see langword="null"/> for the default style.</param>
public readonly record struct Segment(string Text, Style? Style = null)
{
    /// <summary>
    /// Segment representing a line break.
    /// </summary>
    public static Segment LineBreak { get; } = new("\n");

    /// <summary>
    /// Gets a value indicating whether this segment is a line break.
    /// </summary>
    public bool IsLineBreak => Text == "\n";
}
