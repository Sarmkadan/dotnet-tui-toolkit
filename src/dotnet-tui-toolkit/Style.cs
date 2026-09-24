namespace DotnetTuiToolkit;

/// <summary>
/// Visual attributes applied to a <see cref="Segment"/>: colors and text decorations.
/// Styles are immutable; combine them with <see cref="Combine"/>.
/// </summary>
/// <param name="Foreground">Foreground color, or <see langword="null"/> to inherit.</param>
/// <param name="Background">Background color, or <see langword="null"/> to inherit.</param>
/// <param name="Decoration">Text decorations such as bold or underline.</param>
public sealed record Style(
    ConsoleColor? Foreground = null,
    ConsoleColor? Background = null,
    Decoration Decoration = Decoration.None)
{
    /// <summary>
    /// The default style with no colors or decorations.
    /// </summary>
    public static Style Plain { get; } = new();

    /// <summary>
    /// Produces a new style where properties set on <paramref name="other"/> override those of this instance.
    /// </summary>
    /// <param name="other">Style whose non-null properties take precedence.</param>
    /// <returns>The merged style.</returns>
    public Style Combine(Style other) => new(
        other.Foreground ?? Foreground,
        other.Background ?? Background,
        Decoration | other.Decoration);
}

/// <summary>
/// Text decorations supported by the terminal renderer. Values can be combined as flags.
/// </summary>
[Flags]
public enum Decoration
{
    /// <summary>No decoration.</summary>
    None = 0,

    /// <summary>Bold or increased intensity.</summary>
    Bold = 1 << 0,

    /// <summary>Dim or decreased intensity.</summary>
    Dim = 1 << 1,

    /// <summary>Italic text.</summary>
    Italic = 1 << 2,

    /// <summary>Underlined text.</summary>
    Underline = 1 << 3,

    /// <summary>Swapped foreground and background.</summary>
    Invert = 1 << 4,

    /// <summary>Strikethrough text.</summary>
    Strikethrough = 1 << 5,
}
