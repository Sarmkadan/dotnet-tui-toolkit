using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class TuiConsoleGuardTests
{
    [Fact]
    public void Constructor_Throws_WhenTerminalIsNull()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new TuiConsole(null!));

        Assert.Equal("terminal", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_Throws_WhenRefreshRateIsNotPositive(int milliseconds)
    {
        var options = new TuiOptions { RefreshRate = TimeSpan.FromMilliseconds(milliseconds) };

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new TuiConsole(new FakeTerminal(), options));

        Assert.Equal("RefreshRate", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Constructor_Throws_WhenFixedWidthIsNotPositive(int width)
    {
        var options = new TuiOptions { FixedWidth = width };

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new TuiConsole(new FakeTerminal(), options));

        Assert.Equal("FixedWidth", ex.ParamName);
    }

    [Fact]
    public void Constructor_Accepts_UnsetFixedWidth_AndPositiveValues()
    {
        var unset = new TuiConsole(new FakeTerminal(), new TuiOptions { FixedWidth = null });
        var positive = new TuiConsole(new FakeTerminal(), new TuiOptions { FixedWidth = 1, RefreshRate = TimeSpan.FromMilliseconds(1) });

        Assert.Null(unset.Options.FixedWidth);
        Assert.Equal(1, positive.Options.FixedWidth);
    }

    [Fact]
    public void Write_Throws_WhenRenderableIsNull()
    {
        var console = new TuiConsole(new FakeTerminal());

        var ex = Assert.Throws<ArgumentNullException>(() => console.Write(null!));

        Assert.Equal("renderable", ex.ParamName);
    }

    [Fact]
    public void WriteLine_Throws_WhenTextIsNull()
    {
        var console = new TuiConsole(new FakeTerminal());

        var ex = Assert.Throws<ArgumentNullException>(() => console.WriteLine(null!));

        Assert.Equal("text", ex.ParamName);
    }

    [Theory]
    [InlineData("\u0000")]
    [InlineData("\u0007")]
    [InlineData("\u001b[31mred")]
    [InlineData("tab\u000bvertical")]
    [InlineData("\u007f")]
    [InlineData("\u0085")]
    public void WriteLine_Throws_WhenTextContainsControlCharacter(string text)
    {
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal);

        var ex = Assert.Throws<ArgumentException>(() => console.WriteLine(text));

        Assert.Equal("text", ex.ParamName);
        Assert.Empty(terminal.Written);
    }

    [Fact]
    public void WriteLine_ExpandsTabs_AndNormalizesCarriageReturn()
    {
        var terminal = new FakeTerminal();
        var console = new TuiConsole(terminal);

        console.WriteLine("a\tb\r\nc\nd");

        Assert.Equal("a    b\nc\nd\n", terminal.Output);
    }

    [Fact]
    public void LiveAsync_Throws_Synchronously_WhenInitialIsNull()
    {
        var console = new TuiConsole(new FakeTerminal());

        // Assert.Throws (not ThrowsAsync): the guard must fire on the call itself, not via a faulted task.
        // The discard keeps the lambda void-returning, so the analyzer does not treat this as async testing.
        var ex = Assert.Throws<ArgumentNullException>(() => { _ = console.LiveAsync(null!); });

        Assert.Equal("initial", ex.ParamName);
    }

    [Fact]
    public void RenderToString_Throws_WhenRenderableIsNull()
    {
        var console = new TuiConsole(new FakeTerminal());

        var ex = Assert.Throws<ArgumentNullException>(() => console.RenderToString(null!));

        Assert.Equal("renderable", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RenderToString_Throws_WhenWidthIsNotPositive(int width)
    {
        var console = new TuiConsole(new FakeTerminal());

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => console.RenderToString(new Text("hi"), width));

        Assert.Equal("width", ex.ParamName);
    }

    [Fact]
    public void RenderToString_Accepts_NullWidth()
    {
        var console = new TuiConsole(new FakeTerminal(width: 20));

        var output = console.RenderToString(new Text("hi"));

        Assert.Contains("hi", output);
    }
}
