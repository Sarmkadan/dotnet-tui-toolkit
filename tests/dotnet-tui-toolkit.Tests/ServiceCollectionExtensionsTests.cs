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

        Assert.Same(options, console.Options);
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
