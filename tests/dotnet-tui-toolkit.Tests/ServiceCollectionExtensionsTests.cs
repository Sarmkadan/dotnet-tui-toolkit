using DotnetTuiToolkit.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DotnetTuiToolkit.Tests;

public sealed class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddTuiConsole_ResolvesTuiConsole_BoundToSystemTerminal()
    {
        using var provider = new ServiceCollection().AddTuiConsole().BuildServiceProvider();

        var console = provider.GetRequiredService<TuiConsole>();

        Assert.IsType<SystemTerminal>(console.Terminal);
    }

    [Fact]
    public void AddTuiConsole_UsesPreRegisteredTerminal_InsteadOfSystemTerminal()
    {
        var terminal = new FakeTerminal();
        var services = new ServiceCollection();
        services.AddSingleton<ITerminal>(terminal);

        using var provider = services.AddTuiConsole().BuildServiceProvider();

        var console = provider.GetRequiredService<TuiConsole>();

        Assert.Same(terminal, console.Terminal);
    }

    [Fact]
    public void AddTuiConsole_AppliesConfigure_ToResolvedOptions()
    {
        using var provider = new ServiceCollection()
            .AddTuiConsole(options => options.ColorMode = ColorMode.None)
            .BuildServiceProvider();

        var console = provider.GetRequiredService<TuiConsole>();

        Assert.Equal(ColorMode.None, console.Options.ColorMode);
    }

    [Fact]
    public void AddTuiConsole_WithInvalidRefreshRate_ThrowsOptionsValidationException()
    {
        using var provider = new ServiceCollection()
            .AddTuiConsole(options => options.RefreshRate = TimeSpan.Zero)
            .BuildServiceProvider();

        var exception = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<TuiConsole>());

        Assert.Contains(exception.Failures, failure => failure.Contains("RefreshRate", StringComparison.Ordinal));
    }

    [Fact]
    public void AddTuiConsole_WithOptionsInstance_UsesThatInstance()
    {
        var options = new TuiOptions { ColorMode = ColorMode.None };
        using var provider = new ServiceCollection()
            .AddTuiConsole(options)
            .BuildServiceProvider();

        var console = provider.GetRequiredService<TuiConsole>();

        Assert.Equal(options.ColorMode, console.Options.ColorMode);
        Assert.Equal(options.UseUnicode, console.Options.UseUnicode);
        Assert.Equal(options.RefreshRate, console.Options.RefreshRate);
        Assert.Equal(options.FixedWidth, console.Options.FixedWidth);
        Assert.Equal(options.HideCursorDuringLive, console.Options.HideCursorDuringLive);
    }

    [Fact]
    public void AddTuiConsole_ResolvesAuto_ToNone_WhenTerminalHasNoAnsi()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ITerminal>(new FakeTerminal { SupportsAnsi = false });

        using var provider = services.AddTuiConsole().BuildServiceProvider();

        var console = provider.GetRequiredService<TuiConsole>();

        Assert.Equal(ColorMode.None, console.Options.ColorMode);
    }

    [Fact]
    public void AddTuiConsole_ResolvesAuto_ToStandard_WhenTerminalSupportsAnsi()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ITerminal>(new FakeTerminal { SupportsAnsi = true });

        using var provider = services.AddTuiConsole().BuildServiceProvider();

        var console = provider.GetRequiredService<TuiConsole>();

        Assert.Equal(ColorMode.Standard, console.Options.ColorMode);
    }

    [Fact]
    public void AddTuiConsole_ExplicitMode_IsKept()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ITerminal>(new FakeTerminal { SupportsAnsi = false });

        using var provider = services.AddTuiConsole(options => options.ColorMode = ColorMode.TrueColor)
            .BuildServiceProvider();

        var console = provider.GetRequiredService<TuiConsole>();

        Assert.Equal(ColorMode.TrueColor, console.Options.ColorMode);
    }

    [Fact]
    public void AddTuiConsole_DoesNotMutateRegisteredOptions()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ITerminal>(new FakeTerminal { SupportsAnsi = false });

        using var provider = services.AddTuiConsole().BuildServiceProvider();

        _ = provider.GetRequiredService<TuiConsole>();

        Assert.Equal(ColorMode.Auto, provider.GetRequiredService<IOptions<TuiOptions>>().Value.ColorMode);
    }

    [Fact]
    public void AddTuiConsole_RegistersTuiConsoleAsSingleton()
    {
        using var provider = new ServiceCollection().AddTuiConsole().BuildServiceProvider();

        var first = provider.GetRequiredService<TuiConsole>();
        var second = provider.GetRequiredService<TuiConsole>();

        Assert.Same(first, second);
    }
}
