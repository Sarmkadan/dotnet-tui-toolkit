using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class TuiConsoleRenderToStringTests
{
    private const string Esc = "\u001b[";
    private const string Reset = "\u001b[0m";

    [Fact]
    public void PlainText_WithColorModeNone_EmitsPlainText()
    {
        var console = CreateConsole(ColorMode.None);
        var renderable = new StubRenderable(_ => [new Segment("Hello"), new Segment(" world")]);

        var result = console.RenderToString(renderable);

        Assert.Equal("Hello world", result);
    }

    [Fact]
    public void PlainText_WithColorModeNone_IgnoresSegmentStyles()
    {
        var console = CreateConsole(ColorMode.None);
        var styled = new Style(ConsoleColor.Red, ConsoleColor.Blue, Decoration.Bold);
        var renderable = new StubRenderable(_ => [new Segment("warn", styled)]);

        var result = console.RenderToString(renderable);

        Assert.Equal("warn", result);
    }

    [Fact]
    public void LineBreaks_BecomeNewLines()
    {
        var console = CreateConsole(ColorMode.None);
        var renderable = new StubRenderable(_ =>
        [
            new Segment("first"),
            Segment.LineBreak,
            new Segment("second"),
            Segment.LineBreak,
        ]);

        var result = console.RenderToString(renderable);

        Assert.Equal($"first{Environment.NewLine}second{Environment.NewLine}", result);
    }

    [Theory]
    [InlineData(40, 60, 120, 40)]
    [InlineData(null, 60, 120, 60)]
    [InlineData(null, null, 120, 120)]
    [InlineData(null, null, 80, 80)]
    public void Width_FallsBackFromArgumentToFixedWidthToTerminal(int? argument, int? fixedWidth, int terminalWidth, int expected)
    {
        var terminal = new FakeTerminal(width: terminalWidth);
        var console = new TuiConsole(terminal, new TuiOptions { ColorMode = ColorMode.None, FixedWidth = fixedWidth });
        var renderable = new StubRenderable(_ => []);

        console.RenderToString(renderable, argument);

        Assert.Equal(expected, renderable.LastWidth);
    }

    [Fact]
    public void StyledSegment_ProducesEscapeCodesAndReset()
    {
        var console = CreateConsole(ColorMode.Standard);
        var style = new Style(ConsoleColor.DarkRed, ConsoleColor.DarkBlue, Decoration.Bold);
        var renderable = new StubRenderable(_ => [new Segment("text", style)]);

        var result = console.RenderToString(renderable);

        Assert.Equal($"{Esc}1;31;44mtext{Reset}", result);
    }

    [Fact]
    public void StandardColors_MapBrightAndDarkVariants()
    {
        var console = CreateConsole(ColorMode.Standard);
        var renderable = new StubRenderable(_ =>
        [
            new Segment("d", new Style(ConsoleColor.DarkRed)),
            new Segment("b", new Style(ConsoleColor.Red)),
            new Segment("g", new Style(Background: ConsoleColor.DarkGray)),
            new Segment("w", new Style(Background: ConsoleColor.White)),
        ]);

        var result = console.RenderToString(renderable);

        Assert.Equal(
            $"{Esc}31md{Reset}{Esc}91mb{Reset}{Esc}100mg{Reset}{Esc}107mw{Reset}",
            result);
    }

    [Fact]
    public void AllDecorations_MapToSgrCodes()
    {
        var console = CreateConsole(ColorMode.Standard);
        var decoration = Decoration.Bold | Decoration.Dim | Decoration.Italic
            | Decoration.Underline | Decoration.Invert | Decoration.Strikethrough;
        var renderable = new StubRenderable(_ => [new Segment("x", new Style(Decoration: decoration))]);

        var result = console.RenderToString(renderable);

        Assert.Equal($"{Esc}1;2;3;4;7;9mx{Reset}", result);
    }

    [Fact]
    public void PlainStyledSegment_IsNotWrapped()
    {
        var console = CreateConsole(ColorMode.Standard);
        var renderable = new StubRenderable(_ => [new Segment("plain", Style.Plain)]);

        var result = console.RenderToString(renderable);

        Assert.Equal("plain", result);
    }

    [Fact]
    public void DefaultStyle_AppliesBeneathSegmentStyle()
    {
        var options = new TuiOptions
        {
            ColorMode = ColorMode.Standard,
            DefaultStyle = new Style(ConsoleColor.DarkGreen, Decoration: Decoration.Underline),
        };
        var console = new TuiConsole(new FakeTerminal(), options);
        var renderable = new StubRenderable(_ =>
        [
            new Segment("inherits"),
            new Segment("overrides", new Style(ConsoleColor.DarkYellow)),
        ]);

        var result = console.RenderToString(renderable);

        Assert.Equal($"{Esc}4;32minherits{Reset}{Esc}4;33moverrides{Reset}", result);
    }

    [Fact]
    public void ColorModeAuto_IsTreatedAsStandard()
    {
        var console = CreateConsole(ColorMode.Auto);
        var renderable = new StubRenderable(_ => [new Segment("c", new Style(ConsoleColor.Cyan))]);

        var result = console.RenderToString(renderable);

        Assert.Equal($"{Esc}96mc{Reset}", result);
    }

    private static TuiConsole CreateConsole(ColorMode colorMode) =>
        new(new FakeTerminal(), new TuiOptions { ColorMode = colorMode });

    /// <summary>
    /// Renderable that produces segments from a delegate and remembers the width it was asked to render at.
    /// </summary>
    private sealed class StubRenderable(Func<int, IEnumerable<Segment>> render) : IRenderable
    {
        public int LastWidth { get; private set; } = -1;

        public Measurement Measure(int maxWidth) => new(0, maxWidth);

        public IEnumerable<Segment> Render(int width)
        {
            LastWidth = width;
            return render(width);
        }
    }
}
