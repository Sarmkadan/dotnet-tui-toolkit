using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class StyleTests
{
    [Fact]
    public void Plain_CombinedWithPlain_EqualsPlain()
    {
        Assert.Equal(Style.Plain, Style.Plain.Combine(Style.Plain));
    }

    [Fact]
    public void Combine_WithBackgroundOnlyOverlay_KeepsForegroundAndDecoration()
    {
        var baseStyle = new Style(ConsoleColor.White, null, Decoration.Bold);
        var overlay = new Style(Background: ConsoleColor.Black);

        var merged = baseStyle.Combine(overlay);

        Assert.Equal(ConsoleColor.White, merged.Foreground);
        Assert.Equal(ConsoleColor.Black, merged.Background);
        Assert.Equal(Decoration.Bold, merged.Decoration);
    }

    [Fact]
    public void Combine_ForegroundIsNotCommutative()
    {
        var a = new Style(ConsoleColor.Red);
        var b = new Style(ConsoleColor.Blue);

        Assert.Equal(ConsoleColor.Blue, a.Combine(b).Foreground);
        Assert.Equal(ConsoleColor.Red, b.Combine(a).Foreground);
        Assert.NotEqual(a.Combine(b).Foreground, b.Combine(a).Foreground);
    }

    [Fact]
    public void Combine_DecorationIsCommutative()
    {
        var a = new Style(Decoration: Decoration.Bold | Decoration.Italic);
        var b = new Style(Decoration: Decoration.Underline);

        Assert.Equal(a.Combine(b).Decoration, b.Combine(a).Decoration);
        Assert.Equal(Decoration.Bold | Decoration.Italic | Decoration.Underline, a.Combine(b).Decoration);
    }

    [Fact]
    public void Combine_IsAssociative()
    {
        var a = new Style(ConsoleColor.Red, null, Decoration.Bold);
        var b = new Style(ConsoleColor.Green, ConsoleColor.Black, Decoration.Italic);
        var c = new Style(Background: ConsoleColor.White, Decoration: Decoration.Strikethrough);

        var left = a.Combine(b).Combine(c);
        var right = a.Combine(b.Combine(c));

        Assert.Equal(left, right);
        Assert.Equal(ConsoleColor.Green, left.Foreground);
        Assert.Equal(ConsoleColor.White, left.Background);
        Assert.Equal(Decoration.Bold | Decoration.Italic | Decoration.Strikethrough, left.Decoration);
    }

    [Theory]
    [InlineData(Decoration.Bold)]
    [InlineData(Decoration.Dim)]
    [InlineData(Decoration.Italic)]
    [InlineData(Decoration.Underline)]
    [InlineData(Decoration.Invert)]
    [InlineData(Decoration.Strikethrough)]
    public void Decoration_SingleFlag_IsDetectedByHasFlag(Decoration flag)
    {
        var style = new Style(Decoration: flag);

        Assert.True(style.Decoration.HasFlag(flag));
    }

    [Fact]
    public void Decoration_AllFlags_OrToSixtyThree()
    {
        var all = Decoration.Bold
            | Decoration.Dim
            | Decoration.Italic
            | Decoration.Underline
            | Decoration.Invert
            | Decoration.Strikethrough;

        Assert.Equal(63, (int)all);
    }

    [Fact]
    public void Decoration_FlagValues_ArePowersOfTwoWithoutOverlap()
    {
        var flags = Enum.GetValues<Decoration>().Where(v => v != Decoration.None).ToArray();

        Assert.Equal(6, flags.Length);
        foreach (var flag in flags)
        {
            int value = (int)flag;
            Assert.True(value > 0 && (value & (value - 1)) == 0, $"{flag} is not a power of two");
        }
    }

    [Fact]
    public void Record_EqualValues_AreEqual()
    {
        var first = new Style(ConsoleColor.Red);
        var second = new Style(ConsoleColor.Red);

        Assert.Equal(first, second);
        Assert.NotSame(first, second);
    }

    [Fact]
    public void Record_WithExpression_CreatesDistinctInstanceAndLeavesOriginalUnchanged()
    {
        var original = new Style(ConsoleColor.Red);

        var modified = original with { Decoration = Decoration.Bold };

        Assert.NotSame(original, modified);
        Assert.NotEqual(original, modified);
        Assert.Equal(Decoration.None, original.Decoration);
        Assert.Equal(ConsoleColor.Red, original.Foreground);
        Assert.Equal(Decoration.Bold, modified.Decoration);
        Assert.Equal(ConsoleColor.Red, modified.Foreground);
    }

    [Fact]
    public void Plain_IsSingleton()
    {
        var first = Style.Plain;
        var second = Style.Plain;

        Assert.True(ReferenceEquals(first, second));
    }
}
