using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class FakeTerminalTests
{
    [Fact]
    public void Defaults_AreEightyByTwentyFour_WithAnsiAndInteractiveOff()
    {
        var terminal = new FakeTerminal();

        Assert.Equal(80, terminal.Width);
        Assert.Equal(24, terminal.Height);
        Assert.False(terminal.SupportsAnsi);
        Assert.False(terminal.IsInteractive);
    }

    [Fact]
    public void Write_AppendsSegmentsInOrder()
    {
        var terminal = new FakeTerminal();

        terminal.Write([new Segment("first"), Segment.LineBreak]);
        terminal.Write([new Segment("second")]);

        Assert.Equal(["first", "\n", "second"], terminal.Written.Select(s => s.Text));
    }

    [Fact]
    public void Output_JoinsWrittenText_RenderingLineBreaksAsNewlines()
    {
        var terminal = new FakeTerminal();

        terminal.Write([new Segment("one"), Segment.LineBreak, new Segment("two"), Segment.LineBreak]);

        Assert.Equal("one\ntwo\n", terminal.Output);
    }

    [Fact]
    public void SetCursorPosition_IsRecorded()
    {
        var terminal = new FakeTerminal();

        terminal.SetCursorPosition(2, 3);
        terminal.SetCursorPosition(0, 0);

        Assert.Equal([(2, 3), (0, 0)], terminal.CursorMoves);
    }

    [Fact]
    public void SetCursorVisible_IsRecorded()
    {
        var terminal = new FakeTerminal();

        terminal.SetCursorVisible(false);
        terminal.SetCursorVisible(true);

        Assert.Equal([false, true], terminal.CursorVisibility);
    }

    [Fact]
    public void Clear_IsCounted()
    {
        var terminal = new FakeTerminal();

        terminal.Clear();
        terminal.Clear();

        Assert.Equal(2, terminal.ClearCount);
    }

    [Fact]
    public async Task ReadKeyAsync_ReturnsQueuedKey()
    {
        var terminal = new FakeTerminal();
        var key = new ConsoleKeyInfo('q', ConsoleKey.Q, false, false, false);
        terminal.Keys.Enqueue(key);

        var result = await terminal.ReadKeyAsync();

        Assert.Equal(key, result);
        Assert.Empty(terminal.Keys);
    }

    [Fact]
    public async Task ReadKeyAsync_EmptyQueue_CancelsWithToken()
    {
        var terminal = new FakeTerminal();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => terminal.ReadKeyAsync(cts.Token));
    }

    [Fact]
    public void Resize_UpdatesDimensions_AndRaisesResized()
    {
        var terminal = new FakeTerminal();
        object? sender = null;
        TerminalResizedEventArgs? args = null;
        terminal.Resized += (s, e) =>
        {
            sender = s;
            args = e;
        };

        terminal.Resize(120, 40);

        Assert.Equal(120, terminal.Width);
        Assert.Equal(40, terminal.Height);
        Assert.Same(terminal, sender);
        Assert.NotNull(args);
        Assert.Equal(120, args.Width);
        Assert.Equal(40, args.Height);
    }

    [Fact]
    public void TerminalResizedEventArgs_ExposesWidthAndHeight()
    {
        var args = new TerminalResizedEventArgs(100, 30);

        Assert.Equal(100, args.Width);
        Assert.Equal(30, args.Height);
    }

    [Fact]
    public void TuiConsole_ExposesTerminalAndDefaultOptions()
    {
        var terminal = new FakeTerminal();

        var console = new TuiConsole(terminal);

        Assert.Same(terminal, console.Terminal);
        Assert.NotNull(console.Options);
        Assert.Equal(ColorMode.Auto, console.Options.ColorMode);
        Assert.True(console.Options.UseUnicode);
        Assert.Null(console.Options.FixedWidth);
        Assert.True(console.Options.HideCursorDuringLive);
    }
}
