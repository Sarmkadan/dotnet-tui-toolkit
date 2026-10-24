using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

/// <summary>
/// Scenario-level checks for <see cref="TuiConsole.RenderToString"/>: multi-line layouts, width resolution,
/// color modes, default styling, and the guarantee that rendering never reaches the terminal.
/// </summary>
public sealed class RenderToStringScenarioTests
{
    private const string Esc = "\u001b[";
    private const string Reset = "\u001b[0m";

    [Fact]
    public void MultiLineRenderable_AtExplicitWidth_JoinsLinesWithoutTrailingNewLine()
    {
        var console = new TuiConsole(new FakeTerminal(width: 80), new TuiOptions { ColorMode = ColorMode.None });
        var renderable = new StubRenderable(_ =>
        [
            new Segment("alpha"),
            Segment.LineBreak,
            new Segment("beta"),
            Segment.LineBreak,
            new Segment("gamma"),
        ]);

        var result = console.RenderToString(renderable, width: 10);

        Assert.Equal($"alpha{Environment.NewLine}beta{Environment.NewLine}gamma", result);
        Assert.Equal(10, renderable.LastWidth);
    }

    [Theory]
    [InlineData(30, 50, 120, 30)]
    [InlineData(null, 50, 120, 50)]
    [InlineData(null, null, 120, 120)]
    public void Width_ResolvesExplicitThenFixedThenTerminal(int? explicitWidth, int? fixedWidth, int terminalWidth, int expected)
    {
        var terminal = new FakeTerminal(width: terminalWidth);
        var console = new TuiConsole(terminal, new TuiOptions { ColorMode = ColorMode.None, FixedWidth = fixedWidth });
        var renderable = new StubRenderable(_ => [new Segment("x")]);

        console.RenderToString(renderable, explicitWidth);

        Assert.Equal(expected, renderable.LastWidth);
    }

    [Fact]
    public void ColorModeNone_OutputContainsNoEscapeCharacters()
    {
        var console = new TuiConsole(new FakeTerminal(), new TuiOptions { ColorMode = ColorMode.None });
        var renderable = new StubRenderable(_ =>
        [
            new Segment("ERROR", new Style(ConsoleColor.Red, ConsoleColor.Black, Decoration.Bold | Decoration.Underline)),
            new Segment(" build failed", new Style(ConsoleColor.Cyan, Decoration: Decoration.Italic)),
            Segment.LineBreak,
            new Segment("retrying", new Style(ConsoleColor.Yellow, Decoration: Decoration.Strikethrough)),
        ]);

        var result = console.RenderToString(renderable);

        Assert.DoesNotContain("\u001b", result, StringComparison.Ordinal);
        Assert.Equal($"ERROR build failed{Environment.NewLine}retrying", result);
    }

    [Fact]
    public void ColorModeStandard_BoldRedSegment_IsWrappedAndReset()
    {
        var console = new TuiConsole(new FakeTerminal(), new TuiOptions { ColorMode = ColorMode.Standard });
        var renderable = new StubRenderable(_ => [new Segment("ERROR", new Style(ConsoleColor.Red, Decoration: Decoration.Bold))]);

        var result = console.RenderToString(renderable);

        Assert.Contains(Esc, result);
        Assert.EndsWith(Reset, result);
        Assert.Equal($"{Esc}1;91mERROR{Reset}", result);
    }

    [Fact]
    public void DefaultStyle_AppliesToUnstyledSegments_AndIsOverriddenByOwnForeground()
    {
        var options = new TuiOptions
        {
            ColorMode = ColorMode.Standard,
            DefaultStyle = new Style(ConsoleColor.Cyan),
        };
        var console = new TuiConsole(new FakeTerminal(), options);
        var renderable = new StubRenderable(_ =>
        [
            new Segment("default"),
            new Segment("green", new Style(ConsoleColor.Green)),
        ]);

        var result = console.RenderToString(renderable);

        Assert.Equal($"{Esc}96mdefault{Reset}{Esc}92mgreen{Reset}", result);
    }

    [Fact]
    public void EmptyRenderable_YieldsEmptyString()
    {
        var console = new TuiConsole(new FakeTerminal(), new TuiOptions { ColorMode = ColorMode.Standard });
        var renderable = new StubRenderable(_ => []);

        var result = console.RenderToString(renderable);

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void RenderToString_NeverWritesToTerminal()
    {
        var terminal = new FakeTerminal(width: 60);
        var console = new TuiConsole(terminal, new TuiOptions { ColorMode = ColorMode.Standard });
        var renderable = new StubRenderable(_ =>
        [
            new Segment("status", new Style(ConsoleColor.Green, Decoration: Decoration.Bold)),
            Segment.LineBreak,
            new Segment("done"),
        ]);

        console.RenderToString(renderable);
        console.RenderToString(renderable, width: 20);

        Assert.Empty(terminal.Written);
    }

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
