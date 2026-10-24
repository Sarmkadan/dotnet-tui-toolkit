using Microsoft.Extensions.Options;

namespace DotnetTuiToolkit.DependencyInjection;

/// <summary>
/// Validates <see cref="TuiOptions"/> resolved through the options pattern, so an invalid configuration
/// surfaces as an <see cref="OptionsValidationException"/> when the options are first read.
/// </summary>
internal sealed class TuiOptionsValidator : IValidateOptions<TuiOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, TuiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        try
        {
            options.Validate();
            return ValidateOptionsResult.Success;
        }
        catch (ArgumentException ex)
        {
            return ValidateOptionsResult.Fail(ex.Message);
        }
    }
}
