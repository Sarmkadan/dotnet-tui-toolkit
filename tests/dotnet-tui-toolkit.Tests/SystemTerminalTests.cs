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
}
