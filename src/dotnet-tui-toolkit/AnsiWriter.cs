using System.Text;

namespace DotnetTuiToolkit;

/// <summary>
/// Builds SGR (Select Graphic Rendition) escape sequences for <see cref="Style"/> values.
/// </summary>
internal static class AnsiWriter
{
    /// <summary>
    /// Sequence that resets all SGR attributes to their defaults.
    /// </summary>
    internal const string Reset = "\u001b[0m";

    /// <summary>
    /// Wraps <paramref name="text"/> in the SGR sequence for <paramref name="style"/>, followed by a reset.
    /// Plain styles return the text unchanged.
    /// </summary>
    /// <param name="text">Text to wrap.</param>
    /// <param name="style">Style to apply.</param>
    /// <returns>The text with escape sequences applied when the style is not plain.</returns>
    internal static string Wrap(string text, Style style)
    {
        if (style == Style.Plain)
        {
            return text;
        }

        return new StringBuilder()
            .Append(Sgr(style))
            .Append(text)
            .Append(Reset)
            .ToString();
    }

    /// <summary>
    /// Builds the opening SGR sequence for <paramref name="style"/>: decorations first, then foreground and background.
    /// </summary>
    /// <param name="style">Style to encode.</param>
    /// <returns>An escape sequence such as <c>ESC[1;31m</c>, or an empty string when the style has no attributes.</returns>
    internal static string Sgr(Style style)
    {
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
