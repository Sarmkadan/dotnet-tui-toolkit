using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class LiveDisplayTests
{
    private const int Width = 10;

    [Fact]
    public async Task LiveAsync_NonInteractive_WritesInitialFrame()
    {
        var terminal = new FakeTerminal { IsInteractive = false };
        var console = new TuiConsole(terminal, FastOptions());

        await using var live = await console.LiveAsync(new Frame("first"));

        Assert.Equal("first\n", Text(terminal));
    }

    [Fact]
    public async Task UpdateThenRefreshAsync_WritesNewFrame()
    {
        var terminal = new FakeTerminal { IsInteractive = false };
        var console = new TuiConsole(terminal, FastOptions());
        var live = await console.LiveAsync(new Frame("first"));

        live.Update(new Frame("second"));
        await live.RefreshAsync();

        Assert.Equal("first\nsecond\n", Text(terminal));
        await live.DisposeAsync();
    }

    [Fact]
    public async Task StopAsync_RestoresCursorVisibility()
    {
        var terminal = new FakeTerminal { IsInteractive = true };
        var console = new TuiConsole(terminal, FastOptions());
        var live = await console.LiveAsync(new Frame("first"));

        Assert.Equal([false], terminal.CursorVisibility);

        await live.StopAsync();

        Assert.Equal([false, true], terminal.CursorVisibility);
    }

    [Fact]
    public async Task DisposeAsync_CalledTwice_DoesNotThrowAndRestoresCursorOnce()
    {
        var terminal = new FakeTerminal { IsInteractive = true };
        var console = new TuiConsole(terminal, FastOptions());
        var live = await console.LiveAsync(new Frame("first"));

        await live.DisposeAsync();
        await live.DisposeAsync();

        Assert.Equal([false, true], terminal.CursorVisibility);
    }

    [Fact]
    public async Task NonInteractive_DisposeWithoutUpdate_WritesFrameOnce()
    {
        var terminal = new FakeTerminal { IsInteractive = false };
        var console = new TuiConsole(terminal, FastOptions());
        var live = await console.LiveAsync(new Frame("bar"));

        await live.DisposeAsync();

        Assert.Equal("bar\n", Text(terminal));
    }

    [Fact]
    public async Task NonInteractive_UpdateThenDispose_WritesInitialAndFinalFrames()
    {
        var terminal = new FakeTerminal { IsInteractive = false };
        var console = new TuiConsole(terminal, FastOptions());
        var live = await console.LiveAsync(new Frame("a"));

        live.Update(new Frame("b"));
        await live.DisposeAsync();

        Assert.Equal("a\nb\n", Text(terminal));
    }

    [Fact]
    public async Task StopAsync_WithCancelledToken_Throws_AndKeepsDisplayRunnable()
    {
        var terminal = new FakeTerminal { IsInteractive = true };
        var console = new TuiConsole(terminal, SlowOptions());
        var live = await console.LiveAsync(new Frame("first"));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => live.StopAsync(cancellation.Token));

        Assert.Equal([false], terminal.CursorVisibility);

        live.Update(new Frame("second"));
        await live.RefreshAsync();

        Assert.Contains("second", Text(terminal));

        await live.StopAsync();

        Assert.Equal([false, true], terminal.CursorVisibility);
    }

    [Fact]
    public async Task NonInteractive_NeverCallsSetCursorPosition()
    {
        var terminal = new FakeTerminal { IsInteractive = false };
        var console = new TuiConsole(terminal, FastOptions());
        var live = await console.LiveAsync(new Frame("first"));

        live.Update(new Frame("second"));
        await live.RefreshAsync();
        await live.DisposeAsync();

        Assert.Empty(terminal.CursorPositions);
    }

    [Fact]
    public async Task Interactive_RedrawsFromStartRow_AndBlanksShrunkRows()
    {
        var terminal = new FakeTerminal { IsInteractive = true, CursorRow = 3 };
        var console = new TuiConsole(terminal, FastOptions());
        var live = await console.LiveAsync(new Frame("alpha", "beta"));

        live.Update(new Frame("c"));
        await live.RefreshAsync();
        await live.StopAsync();

        // The shrink parks the cursor on the row just below the one-line frame.
        Assert.Contains((0, 4), terminal.CursorPositions);
        Assert.All(terminal.CursorPositions, position => Assert.Contains(position, new[] { (0, 3), (0, 4) }));
        Assert.Contains("c" + new string(' ', Width - 1), Text(terminal));
        Assert.Contains(terminal.Segments, segment => segment.Text == new string(' ', Width));
    }

    [Fact]
    public async Task Interactive_FrameTallerThanTerminal_WritesAtMostHeightRows()
    {
        var terminal = new FakeTerminal { IsInteractive = true, Height = 5 };
        var console = new TuiConsole(terminal, SlowOptions());
        var live = await console.LiveAsync(new Frame("1", "2", "3", "4", "5", "6", "7", "8", "9", "10"));

        var frame = Text(terminal);
        await live.StopAsync();

        Assert.True(frame.Count(c => c == '\n') <= 5);
        Assert.Contains("...", frame);
    }

    [Fact]
    public async Task Interactive_StartRowNearBottom_IsShiftedUp()
    {
        var terminal = new FakeTerminal { IsInteractive = true, Height = 10, CursorRow = 8 };
        var console = new TuiConsole(terminal, SlowOptions());
        var live = await console.LiveAsync(new Frame("a", "b", "c", "d"));

        var lastRow = terminal.CursorMoves[^1].Row;
        await live.StopAsync();

        Assert.Equal(6, lastRow);
    }

    [Fact]
    public async Task Interactive_LineWiderThanWidth_IsTruncated()
    {
        var terminal = new FakeTerminal { IsInteractive = true };
        var console = new TuiConsole(terminal, SlowOptions());
        var live = await console.LiveAsync(new WideLine());

        var lines = Text(terminal).Split('\n');
        await live.StopAsync();

        Assert.All(lines, line => Assert.True(line.Length <= Width));
    }

    private static TuiOptions SlowOptions() => new()
    {
        RefreshRate = TimeSpan.FromSeconds(5),
        FixedWidth = Width,
    };

    private static TuiOptions FastOptions() => new()
    {
        RefreshRate = TimeSpan.FromMilliseconds(10),
        FixedWidth = Width,
    };

    private static string Text(FakeTerminal terminal) => string.Concat(terminal.Segments.Select(s => s.Text));

    private sealed class WideLine : IRenderable
    {
        public Measurement Measure(int maxWidth) => new(0, maxWidth);

        public IEnumerable<Segment> Render(int width)
        {
            yield return new Segment(new string('x', 20));
        }
    }

    private sealed class Frame(params string[] lines) : IRenderable
    {
        public Measurement Measure(int maxWidth) => new(0, maxWidth);

        public IEnumerable<Segment> Render(int width)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                {
                    yield return Segment.LineBreak;
                }

                yield return new Segment(lines[i]);
            }
        }
    }
}
