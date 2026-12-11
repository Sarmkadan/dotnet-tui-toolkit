using System.Text;

namespace DotnetTuiToolkit;

/// <summary>
/// Converts arbitrary strings into text that a <see cref="Segment"/> accepts.
/// </summary>
internal static class TextSanitizer
{
    private const string TabReplacement = "    ";

    /// <summary>
    /// Normalizes line endings to <c>\n</c>, replaces tabs with four spaces and drops every other control character.
    /// Bidirectional formatting characters (U+202A-U+202E, U+2066-U+2069, U+200E, U+200F, U+061C) are dropped too,
    /// so untrusted text cannot visually reorder or disguise its surroundings. Zero-width joiners and variation
    /// selectors are kept because emoji sequences depend on them.
    /// </summary>
    /// <param name="text">Text to sanitize.</param>
    /// <returns>Text that contains no control characters except <c>\n</c>.</returns>
    public static string Sanitize(string text)
    {
        if (text.All(c => !char.IsControl(c) && !IsBidiControl(c)))
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        foreach (var c in text.ReplaceLineEndings("\n"))
        {
            if (c == '\t')
            {
                builder.Append(TabReplacement);
            }
            else if (c == '\n' || (!char.IsControl(c) && !IsBidiControl(c)))
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    private static bool IsBidiControl(char c) =>
        c is (>= '\u202A' and <= '\u202E') or (>= '\u2066' and <= '\u2069') or '\u200E' or '\u200F' or '\u061C';

    /// <summary>
    /// Sanitizes text for a single-line context: like <see cref="Sanitize"/>, but line breaks become spaces.
    /// </summary>
    /// <param name="text">Text to sanitize.</param>
    /// <returns>Text that contains no control characters at all.</returns>
    public static string SingleLine(string text) => Sanitize(text).Replace('\n', ' ');
}
