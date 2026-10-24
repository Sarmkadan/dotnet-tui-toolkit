namespace DotnetTuiToolkit;

/// <summary>
/// The eight characters that draw a rectangular frame: four corners, the horizontal edges and the vertical edges.
/// </summary>
/// <param name="TopLeft">Character drawn at the top-left corner.</param>
/// <param name="Top">Character repeated along the top edge.</param>
/// <param name="TopRight">Character drawn at the top-right corner.</param>
/// <param name="Left">Character repeated down the left edge.</param>
/// <param name="Right">Character repeated down the right edge.</param>
/// <param name="BottomLeft">Character drawn at the bottom-left corner.</param>
/// <param name="Bottom">Character repeated along the bottom edge.</param>
/// <param name="BottomRight">Character drawn at the bottom-right corner.</param>
public sealed record BoxBorder(
    char TopLeft,
    char Top,
    char TopRight,
    char Left,
    char Right,
    char BottomLeft,
    char Bottom,
    char BottomRight)
{
    /// <summary>
    /// Single-line box-drawing border: <c>┌─┐│ │└─┘</c>.
    /// </summary>
    public static BoxBorder Square { get; } = new('┌', '─', '┐', '│', '│', '└', '─', '┘');

    /// <summary>
    /// Single-line border with rounded corners: <c>╭─╮│ │╰─╯</c>.
    /// </summary>
    public static BoxBorder Rounded { get; } = new('╭', '─', '╮', '│', '│', '╰', '─', '╯');

    /// <summary>
    /// Double-line box-drawing border: <c>╔═╗║ ║╚═╝</c>.
    /// </summary>
    public static BoxBorder Double { get; } = new('╔', '═', '╗', '║', '║', '╚', '═', '╝');

    /// <summary>
    /// Plain ASCII border: <c>+-+| |+-+</c>.
    /// </summary>
    public static BoxBorder Ascii { get; } = new('+', '-', '+', '|', '|', '+', '-', '+');

    /// <summary>
    /// Invisible border made of spaces. Keeps the layout of a panel without drawing any lines.
    /// </summary>
    public static BoxBorder None { get; } = new(' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ');
}
