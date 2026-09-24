using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class TuiOptionsTests
{
    [Fact]
    public void Defaults_AreSane()
    {
        var options = new TuiOptions();

        Assert.Equal(ColorMode.Auto, options.ColorMode);
        Assert.True(options.UseUnicode);
        Assert.Equal(TimeSpan.FromMilliseconds(100), options.RefreshRate);
        Assert.Null(options.FixedWidth);
    }

    [Fact]
    public void Style_Combine_OverridesOnlySetProperties()
    {
        var baseStyle = new Style(ConsoleColor.White, ConsoleColor.Black, Decoration.Bold);
        var overlay = new Style(Foreground: ConsoleColor.Red, Decoration: Decoration.Underline);

        var merged = baseStyle.Combine(overlay);

        Assert.Equal(ConsoleColor.Red, merged.Foreground);
        Assert.Equal(ConsoleColor.Black, merged.Background);
        Assert.Equal(Decoration.Bold | Decoration.Underline, merged.Decoration);
    }
}
