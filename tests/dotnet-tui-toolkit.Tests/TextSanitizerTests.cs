using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class TextSanitizerTests
{
    [Fact]
    public void Sanitize_RemovesRightToLeftOverride()
    {
        var result = TextSanitizer.Sanitize("a\u202Eb");

        Assert.Equal("ab", result);
    }

    [Theory]
    [InlineData('\u202A')]
    [InlineData('\u202B')]
    [InlineData('\u202C')]
    [InlineData('\u202D')]
    [InlineData('\u202E')]
    [InlineData('\u2066')]
    [InlineData('\u2067')]
    [InlineData('\u2068')]
    [InlineData('\u2069')]
    [InlineData('\u200E')]
    [InlineData('\u200F')]
    [InlineData('\u061C')]
    public void Sanitize_RemovesEveryBidiControl(char control)
    {
        var result = TextSanitizer.Sanitize("a" + control + "b");

        Assert.Equal("ab", result);
    }

    [Fact]
    public void Sanitize_KeepsZeroWidthJoinerInEmojiSequence()
    {
        const string family = "\U0001F468\u200D\U0001F469";

        var result = TextSanitizer.Sanitize(family);

        Assert.Equal(family, result);
    }

    [Fact]
    public void Sanitize_PlainText_ReturnsSameInstance()
    {
        var text = "hello";

        var result = TextSanitizer.Sanitize(text);

        Assert.Same(text, result);
    }

    [Fact]
    public void Table_CellWithRightToLeftOverride_IsRenderedWithoutIt()
    {
        var table = new Table { UseUnicode = false }
            .AddColumn("File")
            .AddRow("invoice\u202Etxt.exe");

        var output = AnsiWriter.Render(table.Render(80), ColorMode.None, "\n");

        Assert.DoesNotContain('\u202E', output);
        Assert.Contains("invoicetxt.exe", output);
    }
}
