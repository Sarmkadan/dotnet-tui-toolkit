using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DotnetTuiToolkit.DependencyInjection;

/// <summary>
/// Registers the toolkit's services with a dependency-injection container.
/// </summary>
public static class TuiServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="TuiConsole"/> as a singleton, together with its <see cref="ITerminal"/> and <see cref="TuiOptions"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="ITerminal"/> is registered as <see cref="SystemTerminal"/> unless the application has already registered
    /// its own. <see cref="TuiOptions"/> is bound through the options pattern and validated with <see cref="TuiOptions.Validate"/>
    /// when it is first read. Resolving <see cref="TuiConsole"/> with invalid options throws <see cref="OptionsValidationException"/>.
    /// </remarks>
    /// <param name="services">Service collection to add the registrations to.</param>
    /// <param name="configure">Optional callback that adjusts the default <see cref="TuiOptions"/>.</param>
    /// <returns>The same service collection, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddTuiConsole(this IServiceCollection services, Action<TuiOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<ITerminal, SystemTerminal>();

        var optionsBuilder = services.AddOptions<TuiOptions>();

        if (configure is not null)
        {
            optionsBuilder.Configure(configure);
        }

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<TuiOptions>, TuiOptionsValidator>());
        services.TryAddSingleton(static provider =>
        {
            var terminal = provider.GetRequiredService<ITerminal>();
            var options = provider.GetRequiredService<IOptions<TuiOptions>>().Value.Clone();

            options.ColorMode = AnsiWriter.Resolve(options.ColorMode, terminal);

            return new TuiConsole(terminal, options);
        });

        return services;
    }

    /// <summary>
    /// Registers <see cref="TuiConsole"/> as a singleton that uses the given <see cref="TuiOptions"/> instance.
    /// </summary>
    /// <remarks>
    /// The instance is used as-is and is not run through the <see cref="IValidateOptions{TOptions}"/> registered by
    /// <see cref="AddTuiConsole(IServiceCollection, Action{TuiOptions}?)"/>. <see cref="TuiConsole"/> still calls
    /// <see cref="TuiOptions.Validate"/> when it is constructed.
    /// </remarks>
    /// <param name="services">Service collection to add the registrations to.</param>
    /// <param name="options">Options instance the console is built with.</param>
    /// <returns>The same service collection, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="options"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddTuiConsole(this IServiceCollection services, TuiOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);

        services.TryAddSingleton<IOptions<TuiOptions>>(Options.Create(options));

        return services.AddTuiConsole(configure: null);
    }
}
