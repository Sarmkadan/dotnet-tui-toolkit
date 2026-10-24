using System.Text;

namespace DotnetTuiToolkit;

/// <summary>
/// Converts <see cref="Style"/> and <see cref="Segment"/> values into ANSI SGR (Select Graphic Rendition) text.
/// </summary>
/// <remarks>
/// <see cref="ConsoleColor"/> has only 16 values, so <see cref="ColorMode.EightBit"/> and
/// <see cref="ColorMode.TrueColor"/> emit the same 16-color codes as <see cref="ColorMode.Standard"/>.
/// Only <see cref="ColorMode.None"/> suppresses color and decoration codes.
/// </remarks>
public static class AnsiWriter
{
    /// <summary>
    /// Sequence that resets all SGR attributes to their defaults.
    /// </summary>
    public const string Reset = "\u001b[0m";

    /// <summary>
    /// Builds the opening SGR sequence for <paramref name="style"/>: decorations first, then foreground and background.
    /// </summary>
    /// <remarks>
    /// <see cref="ColorMode.EightBit"/> and <see cref="ColorMode.TrueColor"/> produce the same 16-color codes as
    /// <see cref="ColorMode.Standard"/>, because <see cref="ConsoleColor"/> cannot express richer palettes.
    /// </remarks>
    /// <param name="style">Style to encode.</param>
    /// <param name="mode">Color mode that controls whether any codes are emitted.</param>
    /// <returns>
    /// An escape sequence such as <c>ESC[1;91;40m</c>, or an empty string when <paramref name="mode"/> is
    /// <see cref="ColorMode.None"/> or <paramref name="style"/> is <see cref="Style.Plain"/>.
    /// </returns>
    public static string Sgr(Style style, ColorMode mode)
    {
        ArgumentNullException.ThrowIfNull(style);

        if (mode == ColorMode.None || style == Style.Plain)
        {
            return string.Empty;
        }

        var codes = new List<int>();

        AddDecorationCodes(style.Decoration, codes);

        if (style.Foreground is { } foreground)
        {
            codes.Add(ForegroundCode(foreground));
        }

        if (style.Background is { } background)
        {
            codes.Add(BackgroundCode(background));
        }

        return codes.Count == 0
            ? string.Empty
            : $"\u001b[{string.Join(';', codes)}m";
    }

    /// <summary>
    /// Converts segments into a single string with ANSI sequences applied according to <paramref name="mode"/>.
    /// </summary>
    /// <remarks>
    /// Each styled segment is written as its <see cref="Sgr(Style, ColorMode)"/> sequence, the text, and
    /// <see cref="Reset"/>. Segments whose SGR sequence is empty are written as plain text with no reset.
    /// </remarks>
    /// <param name="segments">Segments to convert, in reading order.</param>
    /// <param name="mode">Color mode that controls which codes are emitted.</param>
    /// <param name="newLine">Text written for each <see cref="Segment.LineBreak"/>.</param>
    /// <returns>The rendered text.</returns>
    public static string Render(IEnumerable<Segment> segments, ColorMode mode, string newLine)
    {
        ArgumentNullException.ThrowIfNull(segments);
        ArgumentNullException.ThrowIfNull(newLine);

        var builder = new StringBuilder();

        foreach (var segment in segments)
        {
            if (segment.IsLineBreak)
            {
                builder.Append(newLine);
                continue;
            }

            var sgr = Sgr(segment.Style ?? Style.Plain, mode);

            if (sgr.Length == 0)
            {
                builder.Append(segment.Text);
            }
            else
            {
                builder.Append(sgr).Append(segment.Text).Append(Reset);
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// Resolves <see cref="ColorMode.Auto"/> to a concrete mode using the terminal's ANSI support.
    /// </summary>
    /// <param name="requested">Mode requested by the caller.</param>
    /// <param name="terminal">Terminal the output will be written to.</param>
    /// <returns>
    /// <see cref="ColorMode.Standard"/> or <see cref="ColorMode.None"/> for <see cref="ColorMode.Auto"/>, depending on
    /// <see cref="ITerminal.SupportsAnsi"/>; any other mode is returned unchanged.
    /// </returns>
    public static ColorMode Resolve(ColorMode requested, ITerminal terminal)
    {
        ArgumentNullException.ThrowIfNull(terminal);

        if (requested != ColorMode.Auto)
        {
            return requested;
        }

        return terminal.SupportsAnsi ? ColorMode.Standard : ColorMode.None;
    }

    private static void AddDecorationCodes(Decoration decoration, List<int> codes)
    {
        if (decoration.HasFlag(Decoration.Bold))
        {
            codes.Add(1);
        }

        if (decoration.HasFlag(Decoration.Dim))
        {
            codes.Add(2);
        }

        if (decoration.HasFlag(Decoration.Italic))
        {
            codes.Add(3);
        }

        if (decoration.HasFlag(Decoration.Underline))
        {
            codes.Add(4);
        }

        if (decoration.HasFlag(Decoration.Invert))
        {
            codes.Add(7);
        }

        if (decoration.HasFlag(Decoration.Strikethrough))
        {
            codes.Add(9);
        }
    }

    private static int ForegroundCode(ConsoleColor color)
    {
        var index = AnsiIndex(color);
        return index < 8 ? 30 + index : 90 + (index - 8);
    }

    private static int BackgroundCode(ConsoleColor color)
    {
        var index = AnsiIndex(color);
        return index < 8 ? 40 + index : 100 + (index - 8);
    }

    /// <summary>
    /// Maps a <see cref="ConsoleColor"/> to its position in the ANSI 16-color palette (0-7 normal, 8-15 bright).
    /// The enum order does not match the ANSI order, so this cannot be done with a cast.
    /// </summary>
    private static int AnsiIndex(ConsoleColor color) => color switch
    {
        ConsoleColor.Black => 0,
        ConsoleColor.DarkRed => 1,
        ConsoleColor.DarkGreen => 2,
        ConsoleColor.DarkYellow => 3,
        ConsoleColor.DarkBlue => 4,
        ConsoleColor.DarkMagenta => 5,
        ConsoleColor.DarkCyan => 6,
        ConsoleColor.Gray => 7,
        ConsoleColor.DarkGray => 8,
        ConsoleColor.Red => 9,
        ConsoleColor.Green => 10,
        ConsoleColor.Yellow => 11,
        ConsoleColor.Blue => 12,
        ConsoleColor.Magenta => 13,
        ConsoleColor.Cyan => 14,
        ConsoleColor.White => 15,
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, null),
    };
}
