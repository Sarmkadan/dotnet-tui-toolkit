using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class TuiConsoleCreateTests
{
    [Fact]
    public void Create_ReturnsConsole_BoundToSystemTerminal()
    {
        var console = TuiConsole.Create();

        Assert.NotNull(console);
        Assert.IsType<SystemTerminal>(console.Terminal);
    }

    [Fact]
    public void Create_PreservesNone_WhenRequested()
    {
        var console = TuiConsole.Create(new TuiOptions { ColorMode = ColorMode.None });

        Assert.Equal(ColorMode.None, console.Options.ColorMode);
    }

    [Fact]
    public void Create_ResolvesAuto_ToStandardOrNone_WithoutMutatingCallerOptions()
    {
        var options = new TuiOptions { ColorMode = ColorMode.Auto };

        var console = TuiConsole.Create(options);

        Assert.Contains(console.Options.ColorMode, new[] { ColorMode.Standard, ColorMode.None });
        Assert.Equal(ColorMode.Auto, options.ColorMode);
        Assert.NotSame(options, console.Options);
    }
}
