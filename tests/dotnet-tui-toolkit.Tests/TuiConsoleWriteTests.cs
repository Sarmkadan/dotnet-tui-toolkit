using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class TuiConsoleWriteTests
{
    [Fact]
    public void Write_AppendsTrailingLineBreak()
    {
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal);
        var renderable = new StubRenderable(_ => [new Segment("Hello")]);

        console.Write(renderable);

        Assert.Equal(["Hello", "\n"], terminal.Segments.Select(s => s.Text));
        Assert.True(terminal.Segments[^1].IsLineBreak);
    }

    [Fact]
    public void Write_AppliesDefaultStyleToUnstyledSegments()
    {
        var defaultStyle = new Style(ConsoleColor.DarkGreen, Decoration: Decoration.Underline);
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal, new TuiOptions { DefaultStyle = defaultStyle });
        var renderable = new StubRenderable(_ => [new Segment("plain")]);

        console.Write(renderable);

        Assert.Equal(defaultStyle, terminal.Segments[0].Style);
    }

    [Fact]
    public void Write_ExplicitSegmentStyleWinsOverDefaultStyle()
    {
        var defaultStyle = new Style(ConsoleColor.DarkGreen, Decoration: Decoration.Underline);
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal, new TuiOptions { DefaultStyle = defaultStyle });
        var renderable = new StubRenderable(_ => [new Segment("warn", new Style(ConsoleColor.DarkRed))]);

        console.Write(renderable);

        var style = terminal.Segments[0].Style;
        Assert.NotNull(style);
        Assert.Equal(ConsoleColor.DarkRed, style.Foreground);
        Assert.True(style.Decoration.HasFlag(Decoration.Underline));
    }

    [Fact]
    public void Write_KeepsLineBreaksFromRenderable()
    {
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal);
        var renderable = new StubRenderable(_ =>
        [
            new Segment("first"),
            Segment.LineBreak,
            new Segment("second"),
        ]);

        console.Write(renderable);

        Assert.Equal(["first", "\n", "second", "\n"], terminal.Segments.Select(s => s.Text));
    }

    [Fact]
    public void Write_UsesFixedWidthWhenSet()
    {
        var console = new TuiConsole(new FakeTerminal(width: 120), new TuiOptions { FixedWidth = 40 });
        var renderable = new StubRenderable(_ => []);

        console.Write(renderable);

        Assert.Equal(40, renderable.LastWidth);
    }

    [Fact]
    public void Write_FallsBackToTerminalWidthWhenFixedWidthIsNull()
    {
        var console = new TuiConsole(new FakeTerminal(width: 100));
        var renderable = new StubRenderable(_ => []);

        console.Write(renderable);

        Assert.Equal(100, renderable.LastWidth);
    }

    [Fact]
    public void WriteLine_EmitsTextFollowedByLineBreak()
    {
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal);

        console.WriteLine("hello");

        Assert.Equal(["hello", "\n"], terminal.Segments.Select(s => s.Text));
    }

    [Fact]
    public void WriteLine_UnstyledTextUsesDefaultStyle()
    {
        var defaultStyle = new Style(ConsoleColor.Cyan);
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal, new TuiOptions { DefaultStyle = defaultStyle });

        console.WriteLine("hello");

        Assert.Equal(defaultStyle, terminal.Segments[0].Style);
    }

    [Fact]
    public void WriteLine_ExplicitStyleWinsOverDefaultStyle()
    {
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal, new TuiOptions { DefaultStyle = new Style(ConsoleColor.Cyan) });
        var explicitStyle = new Style(ConsoleColor.Red, Decoration: Decoration.Bold);

        console.WriteLine("alert", explicitStyle);

        Assert.Equal(explicitStyle, terminal.Segments[0].Style);
    }

    [Fact]
    public void WriteLine_SplitsMultilineTextIntoSegmentsWithLineBreaks()
    {
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal);

        console.WriteLine("one\ntwo\nthree");

        Assert.Equal(
            ["one", "\n", "two", "\n", "three", "\n"],
            terminal.Segments.Select(s => s.Text));
    }

    [Fact]
    public void WriteLine_NormalizesCrLfSoNoControlCharactersRemain()
    {
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal);

        console.WriteLine("one\r\ntwo");

        Assert.Equal(["one", "\n", "two", "\n"], terminal.Segments.Select(s => s.Text));
    }

    [Fact]
    public void WriteLine_AppliesStyleToEveryLineOfMultilineText()
    {
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal);
        var style = new Style(ConsoleColor.Yellow);

        console.WriteLine("a\nb", style);

        Assert.Equal(style, terminal.Segments[0].Style);
        Assert.Equal(style, terminal.Segments[2].Style);
    }

    [Fact]
    public void Write_ColorModeNone_EmitsSegmentsWithoutStyle()
    {
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal, new TuiOptions
        {
            ColorMode = ColorMode.None,
            DefaultStyle = new Style(ConsoleColor.Red),
        });

        console.Write(new Text("hi", new Style(ConsoleColor.Green)));

        Assert.All(terminal.Segments, s => Assert.Null(s.Style));
    }

    [Fact]
    public void WriteLine_ColorModeNone_EmitsSegmentsWithoutStyle()
    {
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal, new TuiOptions
        {
            ColorMode = ColorMode.None,
            DefaultStyle = new Style(ConsoleColor.Red),
        });

        console.WriteLine("a\nb", new Style(ConsoleColor.Yellow, Decoration: Decoration.Bold));

        Assert.All(terminal.Segments, s => Assert.Null(s.Style));
        Assert.Equal(["a", "\n", "b", "\n"], terminal.Segments.Select(s => s.Text));
    }

    [Fact]
    public void Write_ColorModeStandard_StillCombinesDefaultStyle()
    {
        var defaultStyle = new Style(ConsoleColor.DarkGreen, Decoration: Decoration.Underline);
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal, new TuiOptions
        {
            ColorMode = ColorMode.Standard,
            DefaultStyle = defaultStyle,
        });
        var renderable = new StubRenderable(_ => [new Segment("plain")]);

        console.Write(renderable);

        Assert.Equal(defaultStyle, terminal.Segments[0].Style);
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
