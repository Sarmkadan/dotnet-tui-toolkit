using System.Globalization;

namespace DotnetTuiToolkit;

/// <summary>
/// Configuration for a <see cref="TuiConsole"/> instance.
/// </summary>
public sealed class TuiOptions
{
    private static readonly TimeSpan MaxRefreshRate = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Gets or sets how colors are emitted. Defaults to <see cref="ColorMode.Auto"/>, which probes the terminal.
    /// </summary>
    public ColorMode ColorMode { get; set; } = ColorMode.Auto;

    /// <summary>
    /// Gets or sets whether Unicode box-drawing and symbol characters may be used.
    /// When <see langword="false"/>, ASCII fallbacks are used everywhere.
    /// </summary>
    public bool UseUnicode { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum redraw frequency for <see cref="ILiveDisplay"/> regions.
    /// </summary>
    public TimeSpan RefreshRate { get; set; } = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// Gets or sets a fixed width in columns to render at, overriding terminal detection.
    /// <see langword="null"/> uses the terminal's reported width.
    /// </summary>
    public int? FixedWidth { get; set; }

    /// <summary>
    /// Gets or sets the base style applied beneath every rendered segment.
    /// </summary>
    public Style DefaultStyle { get; set; } = Style.Plain;

    /// <summary>
    /// Gets or sets whether the cursor is hidden while a live display is active.
    /// </summary>
    public bool HideCursorDuringLive { get; set; } = true;

    /// <summary>
    /// Creates a copy with the same property values, so the copy can be adjusted without affecting this instance.
    /// </summary>
    /// <returns>A new options instance.</returns>
    public TuiOptions Clone() => new()
    {
        ColorMode = ColorMode,
        UseUnicode = UseUnicode,
        RefreshRate = RefreshRate,
        FixedWidth = FixedWidth,
        DefaultStyle = DefaultStyle,
        HideCursorDuringLive = HideCursorDuringLive,
    };

    /// <summary>
    /// Checks that the current values form a usable configuration.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <see cref="RefreshRate"/> is not in the range (0, 10 seconds], <see cref="FixedWidth"/> is set to a value of zero or less,
    /// or <see cref="ColorMode"/> is not a defined value.
    /// </exception>
    /// <exception cref="ArgumentNullException"><see cref="DefaultStyle"/> is <see langword="null"/>.</exception>
    public void Validate()
    {
        if (RefreshRate <= TimeSpan.Zero || RefreshRate > MaxRefreshRate)
        {
            throw new ArgumentOutOfRangeException(nameof(RefreshRate), RefreshRate, "RefreshRate must be greater than zero and at most 10 seconds.");
        }

        if (FixedWidth is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(FixedWidth), FixedWidth, "FixedWidth must be greater than zero when set.");
        }

        if (DefaultStyle is null)
        {
            throw new ArgumentNullException(nameof(DefaultStyle), "DefaultStyle must not be null.");
        }

        if (!Enum.IsDefined(ColorMode))
        {
            throw new ArgumentOutOfRangeException(nameof(ColorMode), ColorMode, "ColorMode must be a defined ColorMode value.");
        }
    }

    /// <summary>
    /// Creates options with defaults, adjusted by environment variables.
    /// </summary>
    /// <remarks>
    /// Recognized variables: <c>NO_COLOR</c> (a non-empty value disables color; takes precedence over <c>TUI_COLOR_MODE</c>),
    /// <c>TUI_COLOR_MODE</c> (<c>none</c>, <c>standard</c>, <c>8bit</c> or <c>truecolor</c>, case-insensitive),
    /// <c>TUI_UNICODE</c> (<c>0</c> or <c>false</c> disables Unicode), <c>TUI_WIDTH</c> (positive integer columns),
    /// and <c>TUI_REFRESH_MS</c> (positive integer milliseconds, at most 10000). Invalid values are ignored and the default is kept.
    /// </remarks>
    /// <returns>A new options instance. Call <see cref="Validate"/> before use if values may be out of range.</returns>
    public static TuiOptions FromEnvironment() => FromEnvironment(Environment.GetEnvironmentVariable);

    /// <summary>
    /// Creates options from a custom variable lookup. Used by tests to avoid touching the real environment.
    /// </summary>
    /// <param name="getVariable">Returns the value of a variable, or <see langword="null"/> when it is not set.</param>
    /// <returns>A new options instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="getVariable"/> is <see langword="null"/>.</exception>
    internal static TuiOptions FromEnvironment(Func<string, string?> getVariable)
    {
        ArgumentNullException.ThrowIfNull(getVariable);

        var options = new TuiOptions();

        var colorMode = getVariable("TUI_COLOR_MODE")?.ToLowerInvariant() switch
        {
            "none" => ColorMode.None,
            "standard" => ColorMode.Standard,
            "8bit" => ColorMode.EightBit,
            "truecolor" => ColorMode.TrueColor,
            _ => (ColorMode?)null,
        };

        if (colorMode is { } mode)
        {
            options.ColorMode = mode;
        }

        if (!string.IsNullOrEmpty(getVariable("NO_COLOR")))
        {
            options.ColorMode = ColorMode.None;
        }

        var unicode = getVariable("TUI_UNICODE");

        if (unicode is "0" || string.Equals(unicode, "false", StringComparison.OrdinalIgnoreCase))
        {
            options.UseUnicode = false;
        }

        if (TryParsePositive(getVariable("TUI_WIDTH"), out var width))
        {
            options.FixedWidth = width;
        }

        if (TryParsePositive(getVariable("TUI_REFRESH_MS"), out var refreshMs) && refreshMs <= MaxRefreshRate.TotalMilliseconds)
        {
            options.RefreshRate = TimeSpan.FromMilliseconds(refreshMs);
        }

        return options;
    }

    private static bool TryParsePositive(string? text, out int value)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value > 0;
    }
}

/// <summary>
/// Controls how colors are written to the terminal.
/// </summary>
public enum ColorMode
{
    /// <summary>Detect terminal capabilities at startup.</summary>
    Auto,

    /// <summary>Never emit color escape sequences.</summary>
    None,

    /// <summary>Use the 16 standard ANSI colors.</summary>
    Standard,

    /// <summary>Use the 256-color palette.</summary>
    EightBit,

    /// <summary>Use 24-bit true color.</summary>
    TrueColor,
}
