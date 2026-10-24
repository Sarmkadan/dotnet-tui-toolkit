using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

/// <summary>
/// Scenario-level checks for <see cref="ProgressBar"/>: multi-step progress sequences, responsive label and
/// percentage dropping, clamping, styling of filled and unfilled parts, and width invariants across a range of columns.
/// </summary>
public sealed class ProgressBarScenarioTests
{
    [Fact]
    public void DownloadSimulation_PercentagesAndFillGrowMonotonically()
    {
        var download = new ProgressBar(total: 2048) { UseUnicode = false };

        var lines = new[] { 0, 512, 1024, 2048 }
            .Select(bytes => Text(download.WithValue(bytes), 30))
            .ToList();

        Assert.EndsWith(" 0%", lines[0]);
        Assert.EndsWith(" 25%", lines[1]);
        Assert.EndsWith(" 50%", lines[2]);
        Assert.EndsWith("100%", lines[3]);

        var filled = lines.Select(line => line.Count(c => c == '#')).ToList();
        Assert.Equal(filled.OrderBy(count => count), filled);
        Assert.True(filled[^1] > filled[0]);
    }

    [Fact]
    public void LabelIsPresent_AtWideWidth()
    {
        var bar = new ProgressBar(total: 100, value: 40) { Label = "Deploy", UseUnicode = false };

        var text = Text(bar, 40);

        Assert.StartsWith("Deploy ", text);
        Assert.EndsWith(" 40%", text);
        Assert.Equal(40, text.Length);
    }

    [Fact]
    public void LabelIsDropped_AtNarrowWidth_AndBarStillFillsEightColumns()
    {
        var bar = new ProgressBar(total: 100, value: 40) { Label = "Deploy", UseUnicode = false };

        var text = Text(bar, 8);

        Assert.DoesNotContain("Deploy", text);
        Assert.Equal(8, text.Length);
    }

    [Fact]
    public void OverRangeValue_ClampsToOneHundredPercent()
    {
        var bar = new ProgressBar(total: 100, value: 150) { UseUnicode = false };

        Assert.Equal(100, bar.Value);
        Assert.EndsWith("100%", Text(bar, 30));
        Assert.DoesNotContain("150", Text(bar, 30));
    }

    [Fact]
    public void NegativeValue_ClampsToZeroPercent()
    {
        var bar = new ProgressBar(total: 100, value: -25) { UseUnicode = false };

        Assert.Equal(0, bar.Value);
        Assert.EndsWith("  0%", Text(bar, 30));
        Assert.Equal(0, Text(bar, 30).Count(c => c == '#'));
    }

    [Fact]
    public void ZeroTotal_RendersZeroPercentWithoutThrowing()
    {
        var bar = new ProgressBar(total: 0, value: 5) { UseUnicode = false };

        var text = Text(bar, 30);

        Assert.EndsWith("  0%", text);
        Assert.Equal(30, text.Length);
    }

    [Theory]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(10)]
    [InlineData(17)]
    [InlineData(25)]
    [InlineData(40)]
    [InlineData(60)]
    public void EveryWidth_ProducesSingleLineOfExactlyThatWidth(int width)
    {
        var bar = new ProgressBar(total: 100, value: 37) { Label = "Deploy" };

        var segments = bar.Render(width).ToList();

        Assert.DoesNotContain(segments, segment => segment.IsLineBreak);
        Assert.Equal(width, Text(bar, width).Length);
    }

    [Fact]
    public void CompletedAndRemainingSegments_CarryTheirConfiguredStyles()
    {
        var completed = new Style(ConsoleColor.Magenta);
        var remaining = new Style(ConsoleColor.Yellow);
        var bar = new ProgressBar(total: 100, value: 60)
        {
            UseUnicode = false,
            CompletedStyle = completed,
            RemainingStyle = remaining,
        };

        var segments = bar.Render(30).ToList();

        var fill = segments.Single(segment => segment.Text.Contains('#'));
        var empty = segments.Single(segment => segment.Text.Contains('-'));
        Assert.Equal(completed, fill.Style);
        Assert.Equal(remaining, empty.Style);
    }

    [Fact]
    public void UnicodeMode_AtFiftyPercent_ContainsFullBlock()
    {
        var bar = new ProgressBar(total: 100, value: 50);

        Assert.Contains('█', Text(bar, 30));
    }

    [Fact]
    public void AsciiMode_NeverContainsUnicodeBlocks()
    {
        foreach (var value in new double[] { 0, 25, 50, 75, 100 })
        {
            var text = Text(new ProgressBar(total: 100, value: value) { UseUnicode = false }, 30);

            Assert.DoesNotContain('█', text);
            Assert.DoesNotContain('░', text);
            Assert.DoesNotContain('▌', text);
        }
    }

    [Fact]
    public void WithValue_LeavesOriginalValueUnchanged()
    {
        var original = new ProgressBar(total: 200, value: 20);

        var updated = original.WithValue(180);

        Assert.Equal(20, original.Value);
        Assert.Equal(180, updated.Value);
        Assert.NotSame(original, updated);
    }

    private static string Text(ProgressBar bar, int width) =>
        string.Concat(bar.Render(width).Select(segment => segment.Text));
}
