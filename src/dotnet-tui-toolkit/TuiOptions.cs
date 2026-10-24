namespace DotnetTuiToolkit;

/// <summary>
/// Configuration for a <see cref="TuiConsole"/> instance.
/// </summary>
public sealed class TuiOptions
{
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
    internal TuiOptions Clone() => new()
    {
        ColorMode = ColorMode,
        UseUnicode = UseUnicode,
        RefreshRate = RefreshRate,
        FixedWidth = FixedWidth,
        DefaultStyle = DefaultStyle,
        HideCursorDuringLive = HideCursorDuringLive,
    };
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
