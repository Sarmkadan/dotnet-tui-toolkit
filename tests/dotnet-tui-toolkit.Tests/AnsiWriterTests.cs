using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class AnsiWriterTests
{
    private const string Esc = "\u001b[";

    [Fact]
    public void Sgr_PlainStyle_ReturnsEmptyString()
    {
        var result = AnsiWriter.Sgr(Style.Plain, ColorMode.Standard);

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void Sgr_BoldRedOnBlack_EmitsDecorationForegroundThenBackground()
    {
        var style = new Style(ConsoleColor.Red, ConsoleColor.Black, Decoration.Bold);

        var result = AnsiWriter.Sgr(style, ColorMode.Standard);

        Assert.Equal($"{Esc}1;91;40m", result);
    }

    [Fact]
    public void Sgr_AllDecorations_EmitsCodesInDeclarationOrder()
    {
        var style = new Style(
            Decoration: Decoration.Bold | Decoration.Dim | Decoration.Italic
                | Decoration.Underline | Decoration.Invert | Decoration.Strikethrough);

        var result = AnsiWriter.Sgr(style, ColorMode.Standard);

        Assert.Equal($"{Esc}1;2;3;4;7;9m", result);
    }

    [Theory]
    [InlineData(ConsoleColor.Black, 30)]
    [InlineData(ConsoleColor.DarkRed, 31)]
    [InlineData(ConsoleColor.DarkGreen, 32)]
    [InlineData(ConsoleColor.DarkYellow, 33)]
    [InlineData(ConsoleColor.DarkBlue, 34)]
    [InlineData(ConsoleColor.DarkMagenta, 35)]
    [InlineData(ConsoleColor.DarkCyan, 36)]
    [InlineData(ConsoleColor.Gray, 37)]
    [InlineData(ConsoleColor.DarkGray, 90)]
    [InlineData(ConsoleColor.Red, 91)]
    [InlineData(ConsoleColor.Green, 92)]
    [InlineData(ConsoleColor.Yellow, 93)]
    [InlineData(ConsoleColor.Blue, 94)]
    [InlineData(ConsoleColor.Magenta, 95)]
    [InlineData(ConsoleColor.Cyan, 96)]
    [InlineData(ConsoleColor.White, 97)]
    public void Sgr_ForegroundColor_MapsToAnsiForegroundCode(ConsoleColor color, int code)
    {
        var result = AnsiWriter.Sgr(new Style(Foreground: color), ColorMode.Standard);

        Assert.Equal($"{Esc}{code}m", result);
    }

    [Theory]
    [InlineData(ConsoleColor.Black, 40)]
    [InlineData(ConsoleColor.DarkRed, 41)]
    [InlineData(ConsoleColor.DarkGreen, 42)]
    [InlineData(ConsoleColor.DarkYellow, 43)]
    [InlineData(ConsoleColor.DarkBlue, 44)]
    [InlineData(ConsoleColor.DarkMagenta, 45)]
    [InlineData(ConsoleColor.DarkCyan, 46)]
    [InlineData(ConsoleColor.Gray, 47)]
    [InlineData(ConsoleColor.DarkGray, 100)]
    [InlineData(ConsoleColor.Red, 101)]
    [InlineData(ConsoleColor.Green, 102)]
    [InlineData(ConsoleColor.Yellow, 103)]
    [InlineData(ConsoleColor.Blue, 104)]
    [InlineData(ConsoleColor.Magenta, 105)]
    [InlineData(ConsoleColor.Cyan, 106)]
    [InlineData(ConsoleColor.White, 107)]
    public void Sgr_BackgroundColor_MapsToAnsiBackgroundCode(ConsoleColor color, int code)
    {
        var result = AnsiWriter.Sgr(new Style(Background: color), ColorMode.Standard);

        Assert.Equal($"{Esc}{code}m", result);
    }

    [Theory]
    [InlineData(ColorMode.Standard)]
    [InlineData(ColorMode.EightBit)]
    [InlineData(ColorMode.TrueColor)]
    [InlineData(ColorMode.Auto)]
    public void Sgr_NonNoneModes_EmitTheSameSixteenColorCodes(ColorMode mode)
    {
        var style = new Style(ConsoleColor.Cyan, ConsoleColor.DarkBlue, Decoration.Underline);

        var result = AnsiWriter.Sgr(style, mode);

        Assert.Equal($"{Esc}4;96;44m", result);
    }

    [Fact]
    public void Sgr_ColorModeNone_ReturnsEmptyString()
    {
        var style = new Style(ConsoleColor.Red, ConsoleColor.Black, Decoration.Bold);

        var result = AnsiWriter.Sgr(style, ColorMode.None);

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void Render_ColorModeNone_StripsAllCodes()
    {
        var styled = new Style(ConsoleColor.Red, ConsoleColor.Black, Decoration.Bold | Decoration.Italic);
        var segments = new[]
        {
            new Segment("warn", styled),
            new Segment(" "),
            new Segment("again", styled),
            Segment.LineBreak,
            new Segment("end", new Style(Decoration: Decoration.Underline)),
        };

        var result = AnsiWriter.Render(segments, ColorMode.None, "\n");

        Assert.Equal("warn again\nend", result);
        Assert.DoesNotContain('\u001b', result);
    }

    [Fact]
    public void Render_PlacesResetOnlyAfterStyledSegments()
    {
        var segments = new[]
        {
            new Segment("plain"),
            new Segment("bold", new Style(Decoration: Decoration.Bold)),
            Segment.LineBreak,
            new Segment("explicit-plain", Style.Plain),
            new Segment("null-style", null),
        };

        var result = AnsiWriter.Render(segments, ColorMode.Standard, "\n");

        Assert.Equal($"plain{Esc}1mbold{AnsiWriter.Reset}\nexplicit-plainnull-style", result);
    }

    [Fact]
    public void Render_UsesProvidedNewLine()
    {
        var segments = new[] { new Segment("a"), Segment.LineBreak, new Segment("b") };

        var result = AnsiWriter.Render(segments, ColorMode.Standard, "\r\n");

        Assert.Equal("a\r\nb", result);
    }

    [Fact]
    public void Render_EmptySequence_ReturnsEmptyString()
    {
        var result = AnsiWriter.Render([], ColorMode.Standard, "\n");

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void Resolve_Auto_WithAnsiTerminal_ReturnsStandard()
    {
        var terminal = new FakeTerminal { SupportsAnsi = true };

        var result = AnsiWriter.Resolve(ColorMode.Auto, terminal);

        Assert.Equal(ColorMode.Standard, result);
    }

    [Fact]
    public void Resolve_Auto_WithoutAnsiTerminal_ReturnsNone()
    {
        var terminal = new FakeTerminal { SupportsAnsi = false };

        var result = AnsiWriter.Resolve(ColorMode.Auto, terminal);

        Assert.Equal(ColorMode.None, result);
    }

    [Theory]
    [InlineData(ColorMode.None, true)]
    [InlineData(ColorMode.None, false)]
    [InlineData(ColorMode.Standard, true)]
    [InlineData(ColorMode.Standard, false)]
    [InlineData(ColorMode.EightBit, true)]
    [InlineData(ColorMode.EightBit, false)]
    [InlineData(ColorMode.TrueColor, true)]
    [InlineData(ColorMode.TrueColor, false)]
    public void Resolve_ExplicitMode_IsReturnedUnchanged(ColorMode requested, bool supportsAnsi)
    {
        var terminal = new FakeTerminal { SupportsAnsi = supportsAnsi };

        var result = AnsiWriter.Resolve(requested, terminal);

        Assert.Equal(requested, result);
    }
}
