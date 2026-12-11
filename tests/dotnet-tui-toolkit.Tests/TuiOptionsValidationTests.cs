using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class TuiOptionsValidationTests
{
    [Fact]
    public void Defaults_Validate()
    {
        var options = new TuiOptions();

        options.Validate();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_Throws_WhenRefreshRateIsNotPositive(int milliseconds)
    {
        var options = new TuiOptions { RefreshRate = TimeSpan.FromMilliseconds(milliseconds) };

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());

        Assert.Equal("RefreshRate", ex.ParamName);
    }

    [Fact]
    public void Validate_Throws_WhenRefreshRateExceedsTenSeconds()
    {
        var options = new TuiOptions { RefreshRate = TimeSpan.FromSeconds(10) + TimeSpan.FromMilliseconds(1) };

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());

        Assert.Equal("RefreshRate", ex.ParamName);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10_000)]
    public void Validate_Accepts_RefreshRateAtBounds(int milliseconds)
    {
        var options = new TuiOptions { RefreshRate = TimeSpan.FromMilliseconds(milliseconds) };

        options.Validate();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Validate_Throws_WhenFixedWidthIsNotPositive(int width)
    {
        var options = new TuiOptions { FixedWidth = width };

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());

        Assert.Equal("FixedWidth", ex.ParamName);
    }

    [Fact]
    public void Validate_Throws_WhenDefaultStyleIsNull()
    {
        var options = new TuiOptions { DefaultStyle = null! };

        var ex = Assert.Throws<ArgumentNullException>(() => options.Validate());

        Assert.Equal("DefaultStyle", ex.ParamName);
    }

    [Fact]
    public void Validate_Throws_WhenColorModeIsUndefined()
    {
        var options = new TuiOptions { ColorMode = (ColorMode)99 };

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());

        Assert.Equal("ColorMode", ex.ParamName);
    }

    [Fact]
    public void Clone_CopiesValues_AndIsIndependent()
    {
        var original = new TuiOptions
        {
            ColorMode = ColorMode.TrueColor,
            UseUnicode = false,
            RefreshRate = TimeSpan.FromMilliseconds(250),
            FixedWidth = 90,
            HideCursorDuringLive = false,
        };

        var copy = original.Clone();
        copy.FixedWidth = 10;

        Assert.Equal(ColorMode.TrueColor, copy.ColorMode);
        Assert.False(copy.UseUnicode);
        Assert.Equal(TimeSpan.FromMilliseconds(250), copy.RefreshRate);
        Assert.False(copy.HideCursorDuringLive);
        Assert.Equal(90, original.FixedWidth);
    }

    [Theory]
    [InlineData("none", ColorMode.None)]
    [InlineData("standard", ColorMode.Standard)]
    [InlineData("8bit", ColorMode.EightBit)]
    [InlineData("truecolor", ColorMode.TrueColor)]
    [InlineData("TrueColor", ColorMode.TrueColor)]
    [InlineData("STANDARD", ColorMode.Standard)]
    [InlineData("bogus", ColorMode.Auto)]
    public void FromEnvironment_ReadsTuiColorMode_CaseInsensitively(string value, ColorMode expected)
    {
        var options = TuiOptions.FromEnvironment(Lookup(("TUI_COLOR_MODE", value)));

        Assert.Equal(expected, options.ColorMode);
    }

    [Theory]
    [InlineData("1")]
    public void FromEnvironment_NoColor_DisablesColorForAnySetValue(string value)
    {
        var options = TuiOptions.FromEnvironment(Lookup(("NO_COLOR", value)));

        Assert.Equal(ColorMode.None, options.ColorMode);
    }

    [Fact]
    public void FromEnvironment_EmptyNoColor_KeepsAuto()
    {
        var options = TuiOptions.FromEnvironment(Lookup(("NO_COLOR", "")));

        Assert.Equal(ColorMode.Auto, options.ColorMode);
    }

    [Fact]
    public void FromEnvironment_NoColor_TakesPrecedenceOverTuiColorMode()
    {
        var options = TuiOptions.FromEnvironment(Lookup(("NO_COLOR", "1"), ("TUI_COLOR_MODE", "truecolor")));

        Assert.Equal(ColorMode.None, options.ColorMode);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("false")]
    [InlineData("FALSE")]
    public void FromEnvironment_TuiUnicodeFalse_DisablesUnicode(string value)
    {
        var options = TuiOptions.FromEnvironment(Lookup(("TUI_UNICODE", value)));

        Assert.False(options.UseUnicode);
    }

    [Fact]
    public void FromEnvironment_TuiUnicodeOther_KeepsUnicode()
    {
        var options = TuiOptions.FromEnvironment(Lookup(("TUI_UNICODE", "yes")));

        Assert.True(options.UseUnicode);
    }

    [Fact]
    public void FromEnvironment_TuiWidth_SetsFixedWidth()
    {
        var options = TuiOptions.FromEnvironment(Lookup(("TUI_WIDTH", "120")));

        Assert.Equal(120, options.FixedWidth);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("abc")]
    [InlineData("")]
    public void FromEnvironment_TuiWidth_IgnoresInvalidValues(string value)
    {
        var options = TuiOptions.FromEnvironment(Lookup(("TUI_WIDTH", value)));

        Assert.Null(options.FixedWidth);
    }

    [Fact]
    public void FromEnvironment_TuiRefreshMs_SetsRefreshRate()
    {
        var options = TuiOptions.FromEnvironment(Lookup(("TUI_REFRESH_MS", "250")));

        Assert.Equal(TimeSpan.FromMilliseconds(250), options.RefreshRate);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-10")]
    public void FromEnvironment_TuiRefreshMs_IgnoresInvalidValues(string value)
    {
        var options = TuiOptions.FromEnvironment(Lookup(("TUI_REFRESH_MS", value)));

        Assert.Equal(TimeSpan.FromMilliseconds(100), options.RefreshRate);
    }

    [Fact]
    public void FromEnvironment_TuiRefreshMs_AboveTenSeconds_IsIgnored()
    {
        var options = TuiOptions.FromEnvironment(Lookup(("TUI_REFRESH_MS", "60000")));

        Assert.Equal(TimeSpan.FromMilliseconds(100), options.RefreshRate);
    }

    [Fact]
    public void FromEnvironment_TuiRefreshMs_AtTenSeconds_IsAccepted()
    {
        var options = TuiOptions.FromEnvironment(Lookup(("TUI_REFRESH_MS", "10000")));

        Assert.Equal(TimeSpan.FromSeconds(10), options.RefreshRate);
    }

    [Theory]
    [InlineData("NO_COLOR", "")]
    [InlineData("NO_COLOR", "1")]
    [InlineData("TUI_COLOR_MODE", "bogus")]
    [InlineData("TUI_WIDTH", "99999999999")]
    [InlineData("TUI_WIDTH", "0")]
    [InlineData("TUI_REFRESH_MS", "60000")]
    [InlineData("TUI_REFRESH_MS", "2147483647")]
    [InlineData("TUI_REFRESH_MS", "-1")]
    [InlineData("TUI_REFRESH_MS", "")]
    [InlineData("TUI_UNICODE", "")]
    public void FromEnvironment_Result_AlwaysValidates(string name, string value)
    {
        var options = TuiOptions.FromEnvironment(Lookup((name, value)));

        options.Validate();
    }

    [Fact]
    public void FromEnvironment_WithNoVariables_ReturnsDefaults()
    {
        var options = TuiOptions.FromEnvironment(Lookup());

        Assert.Equal(ColorMode.Auto, options.ColorMode);
        Assert.True(options.UseUnicode);
        Assert.Null(options.FixedWidth);
        Assert.Equal(TimeSpan.FromMilliseconds(100), options.RefreshRate);
    }

    [Fact]
    public void FromEnvironment_Throws_WhenLookupIsNull()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => TuiOptions.FromEnvironment(null!));

        Assert.Equal("getVariable", ex.ParamName);
    }

    [Fact]
    public void TuiConsole_Constructor_Throws_WhenRefreshRateIsZero()
    {
        var options = new TuiOptions { RefreshRate = TimeSpan.Zero };

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new TuiConsole(new FakeTerminal(), options));

        Assert.Equal("RefreshRate", ex.ParamName);
    }

    private static Func<string, string?> Lookup(params (string Name, string Value)[] variables)
    {
        var map = variables.ToDictionary(v => v.Name, v => v.Value, StringComparer.Ordinal);

        return name => map.TryGetValue(name, out var value) ? value : null;
    }
}
