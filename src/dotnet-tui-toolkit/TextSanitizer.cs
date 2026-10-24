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
    /// </summary>
    /// <param name="text">Text to sanitize.</param>
    /// <returns>Text that contains no control characters except <c>\n</c>.</returns>
    public static string Sanitize(string text)
    {
        if (text.All(c => !char.IsControl(c)))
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
            else if (c == '\n' || !char.IsControl(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// Sanitizes text for a single-line context: like <see cref="Sanitize"/>, but line breaks become spaces.
    /// </summary>
    /// <param name="text">Text to sanitize.</param>
    /// <returns>Text that contains no control characters at all.</returns>
    public static string SingleLine(string text) => Sanitize(text).Replace('\n', ' ');
}
