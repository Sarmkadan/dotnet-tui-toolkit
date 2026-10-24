using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class ProgressBarTests
{
    [Fact]
    public void Render_AtZeroPercent_IsAllRemaining()
    {
        var bar = new ProgressBar(total: 100) { UseUnicode = false };

        Assert.Equal("---------------   0%", Text(bar, 20));
    }

    [Fact]
    public void Render_AtFiftyPercent_FillsHalfTheBar()
    {
        var bar = new ProgressBar(total: 100, value: 50) { UseUnicode = false };

        Assert.Equal("#######--------  50%", Text(bar, 20));
    }

    [Fact]
    public void Render_AtOneHundredPercent_IsAllCompleted()
    {
        var bar = new ProgressBar(total: 100, value: 100) { UseUnicode = false };

        Assert.Equal("############### 100%", Text(bar, 20));
    }

    [Fact]
    public void Render_WithUnicode_UsesPartialBlockForFractionalCell()
    {
        var bar = new ProgressBar(total: 100, value: 50);

        Assert.Equal("███████▌░░░░░░░  50%", Text(bar, 20));
    }

    [Fact]
    public void Render_WithShowPercentageFalse_UsesFullWidthForBar()
    {
        var bar = new ProgressBar(total: 100, value: 50) { UseUnicode = false, ShowPercentage = false };

        Assert.Equal("##########----------", Text(bar, 20));
    }

    [Fact]
    public void Render_ShowsPercentageRightAlignedInFiveColumns()
    {
        var bar = new ProgressBar(total: 100, value: 42) { UseUnicode = false };

        var text = Text(bar, 20);

        Assert.EndsWith("  42%", text);
        Assert.Equal(20, text.Length);
    }

    [Fact]
    public void Render_WithLabel_ShowsLabelOnTheLeft()
    {
        var bar = new ProgressBar(total: 100) { Label = "Build", UseUnicode = false };

        Assert.Equal("Build ---------   0%", Text(bar, 20));
    }

    [Fact]
    public void Render_NarrowWidth_DropsLabelBeforePercentage()
    {
        var bar = new ProgressBar(total: 100) { Label = "Build", UseUnicode = false };

        Assert.Equal("-------   0%", Text(bar, 12));
    }

    [Fact]
    public void Render_VeryNarrowWidth_DropsPercentageAsWell()
    {
        var bar = new ProgressBar(total: 100) { Label = "Build", UseUnicode = false };

        Assert.Equal("--------", Text(bar, 8));
    }

    [Fact]
    public void Constructor_ClampsValueAboveTotal()
    {
        var bar = new ProgressBar(total: 100, value: 150);

        Assert.Equal(100, bar.Value);
        Assert.EndsWith(" 100%", Text(bar, 20));
    }

    [Fact]
    public void Constructor_ClampsNegativeValueToZero()
    {
        var bar = new ProgressBar(total: 100, value: -5);

        Assert.Equal(0, bar.Value);
        Assert.EndsWith("   0%", Text(bar, 20));
    }

    [Fact]
    public void Render_NonPositiveTotal_RendersZeroPercent()
    {
        var bar = new ProgressBar(total: 0, value: 10) { UseUnicode = false };

        Assert.Equal(0, bar.Value);
        Assert.Equal("---------------   0%", Text(bar, 20));
    }

    [Fact]
    public void WithValue_ReturnsCopyWithoutMutatingOriginal()
    {
        var original = new ProgressBar(total: 100) { Label = "Build", UseUnicode = false };

        var updated = original.WithValue(50);

        Assert.Equal(0, original.Value);
        Assert.Equal(50, updated.Value);
        Assert.Equal("Build #######--------  50%", Text(updated, 26));
        Assert.Equal("Build ---------   0%", Text(original, 20));
        Assert.Equal("Build", updated.Label);
        Assert.False(updated.UseUnicode);
    }

    [Fact]
    public void WithValue_ClampsLikeConstructor()
    {
        var bar = new ProgressBar(total: 10).WithValue(999);

        Assert.Equal(10, bar.Value);
    }

    [Fact]
    public void Render_CompletedAndRemainingUseTheirStyles()
    {
        var completed = new Style(ConsoleColor.Red);
        var remaining = new Style(ConsoleColor.Blue);
        var bar = new ProgressBar(total: 100, value: 50)
        {
            UseUnicode = false,
            CompletedStyle = completed,
            RemainingStyle = remaining,
        };

        var segments = bar.Render(20).ToList();

        Assert.Equal(completed, segments.Single(s => s.Text.StartsWith('#')).Style);
        Assert.Equal(remaining, segments.Single(s => s.Text.StartsWith('-')).Style);
    }

    [Fact]
    public void Measure_IncludesLabelPercentageAndMinimalBar()
    {
        var bar = new ProgressBar(total: 100) { Label = "Build" };

        var measurement = bar.Measure(30);

        Assert.Equal(new Measurement(Min: 15, Preferred: 30), measurement);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(12)]
    [InlineData(15)]
    [InlineData(20)]
    [InlineData(33)]
    [InlineData(80)]
    public void Render_LineLengthEqualsWidth(int width)
    {
        foreach (var value in new double[] { 0, 1, 33.3, 50, 99.9, 100 })
        {
            var unicode = new ProgressBar(total: 100, value: value);
            var labelled = new ProgressBar(total: 100, value: value) { Label = "Upload" };
            var ascii = new ProgressBar(total: 100, value: value) { UseUnicode = false };

            Assert.Equal(width, Text(unicode, width).Length);
            Assert.Equal(width, Text(labelled, width).Length);
            Assert.Equal(width, Text(ascii, width).Length);
            Assert.DoesNotContain(unicode.Render(width), segment => segment.IsLineBreak);
        }
    }

    private static string Text(ProgressBar bar, int width) =>
        string.Concat(bar.Render(width).Select(segment => segment.Text));
}
