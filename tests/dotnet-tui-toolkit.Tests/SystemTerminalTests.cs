using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

/// <summary>
/// Tests for <see cref="SystemTerminal"/> that run without a real TTY.
/// These tests mutate process-wide environment variables and <see cref="Console.Out"/>,
/// so they stay in this class: xunit runs a class's tests sequentially.
/// </summary>
public sealed class SystemTerminalTests
{
    private static readonly string[] AnsiHostVariables = ["WT_SESSION", "COLORTERM", "ANSICON"];

    [Fact]
    public void Width_AndHeight_ArePositive()
    {
        var terminal = new SystemTerminal();

        Assert.True(terminal.Width > 0);
        Assert.True(terminal.Height > 0);
    }

    [Fact]
    public void DetectAnsiSupport_ReturnsFalse_WhenTermIsDumb()
    {
        // Windows reports ANSI support from the OS version alone, so TERM cannot disable it there.
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var originalTerm = Environment.GetEnvironmentVariable("TERM");
        var originalHostValues = AnsiHostVariables.ToDictionary(name => name, Environment.GetEnvironmentVariable);

        try
        {
            Environment.SetEnvironmentVariable("TERM", "dumb");
            foreach (var name in AnsiHostVariables)
            {
                Environment.SetEnvironmentVariable(name, null);
            }

            Assert.False(SystemTerminal.DetectAnsiSupport());
        }
        finally
        {
            Environment.SetEnvironmentVariable("TERM", originalTerm);
            foreach (var (name, value) in originalHostValues)
            {
                Environment.SetEnvironmentVariable(name, value);
            }
        }
    }

    [Fact]
    public void Write_DoesNotThrow_WithRedirectedOutput()
    {
        var originalOut = Console.Out;
        var captured = new StringWriter();
        var terminal = new SystemTerminal();

        try
        {
            Console.SetOut(captured);

            terminal.Write([new Segment("hello", new Style(ConsoleColor.Red)), Segment.LineBreak, new Segment("world")]);
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        Assert.Contains("hello", captured.ToString());
        Assert.Contains("world", captured.ToString());
    }

    [Fact]
    public async Task ReadKeyCore_ReturnsKey_WhenAvailableAfterSomePolls()
    {
        var key = new ConsoleKeyInfo('a', ConsoleKey.A, false, false, false);
        var polls = 0;

        var result = await SystemTerminal.ReadKeyCoreAsync(
            () => ++polls >= 3,
            () => key,
            () => false,
            CancellationToken.None);

        Assert.Equal(key, result);
        Assert.Equal(3, polls);
    }

    [Fact]
    public async Task ReadKeyCore_CancelledWhileWaiting_ThrowsOperationCanceled()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        var task = SystemTerminal.ReadKeyCoreAsync(
            () => false,
            () => throw new InvalidOperationException("should not read"),
            () => false,
            cts.Token);

        var completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(1)));

        Assert.Same(task, completed);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }

    [Fact]
    public async Task ReadKeyCore_AlreadyCancelled_ThrowsWithoutPolling()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var polls = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            SystemTerminal.ReadKeyCoreAsync(
                () => { polls++; return true; },
                () => throw new InvalidOperationException("should not read"),
                () => false,
                cts.Token));

        Assert.Equal(0, polls);
    }

    [Fact]
    public async Task ReadKeyCore_RedirectedInput_ThrowsInvalidOperation()
    {
        var polls = 0;

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            SystemTerminal.ReadKeyCoreAsync(
                () => { polls++; return true; },
                () => throw new InvalidOperationException("should not read"),
                () => true,
                CancellationToken.None));

        Assert.Equal("ReadKeyAsync requires an interactive console; input is redirected.", exception.Message);
        Assert.Equal(0, polls);
    }

    [Fact]
    public void DispatchResized_ThrowingHandler_DoesNotStopLaterHandlers()
    {
        var laterHandlerRan = false;
        EventHandler<TerminalResizedEventArgs> handler = (_, _) => throw new InvalidOperationException("boom");
        handler += (_, _) => laterHandlerRan = true;

        var exception = Record.Exception(() =>
            SystemTerminal.DispatchResized(handler, this, new TerminalResizedEventArgs(100, 30)));

        Assert.Null(exception);
        Assert.True(laterHandlerRan);
    }

    [Fact]
    public void DispatchResized_NullHandler_DoesNothing()
    {
        var exception = Record.Exception(() =>
            SystemTerminal.DispatchResized(null, this, new TerminalResizedEventArgs(100, 30)));

        Assert.Null(exception);
    }

    [Fact]
    public void DispatchResized_PassesArgsToEveryHandler()
    {
        var args = new TerminalResizedEventArgs(120, 40);
        var received = new List<(object? Sender, TerminalResizedEventArgs Args)>();
        EventHandler<TerminalResizedEventArgs> handler = (sender, e) => received.Add((sender, e));
        handler += (sender, e) => received.Add((sender, e));

        SystemTerminal.DispatchResized(handler, this, args);

        Assert.Equal(2, received.Count);
        Assert.All(received, entry =>
        {
            Assert.Same(this, entry.Sender);
            Assert.Same(args, entry.Args);
        });
    }
}
