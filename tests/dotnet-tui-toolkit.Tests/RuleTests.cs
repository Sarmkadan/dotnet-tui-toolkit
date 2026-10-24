using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class RuleTests
{
    [Fact]
    public void NoTitle_AsciiWidth10_IsPlainDashes()
    {
        var rule = new Rule { UseUnicode = false };

        var line = Line(rule, 10);

        Assert.Equal("----------", line);
    }

    [Fact]
    public void NoTitle_Unicode_UsesBoxDrawingCharacter()
    {
        var rule = new Rule();

        var line = Line(rule, 5);

        Assert.Equal("─────", line);
    }

    [Fact]
    public void CenteredTitle_AtWidth20_SplitsLineEvenly()
    {
        var rule = new Rule("Deploy") { UseUnicode = false };

        var line = Line(rule, 20);

        Assert.Equal("------ Deploy ------", line);
    }

    [Fact]
    public void LeftTitle_AtWidth20_FollowsTwoLineCharacters()
    {
        var rule = new Rule("Deploy") { UseUnicode = false, Alignment = Justify.Left };

        var line = Line(rule, 20);

        Assert.Equal("-- Deploy ----------", line);
    }

    [Fact]
    public void RightTitle_AtWidth20_PrecedesTwoLineCharacters()
    {
        var rule = new Rule("Deploy") { UseUnicode = false, Alignment = Justify.Right };

        var line = Line(rule, 20);

        Assert.Equal("---------- Deploy --", line);
    }

    [Fact]
    public void OddRemainder_CenteredTitle_PutsExtraLineCharacterOnRight()
    {
        var rule = new Rule("Deploy") { UseUnicode = false };

        var line = Line(rule, 21);

        Assert.Equal("------ Deploy -------", line);
    }

    [Fact]
    public void TitleLongerThanBudget_IsTruncatedWithEllipsis()
    {
        var rule = new Rule("Continuous deployment") { UseUnicode = true, Alignment = Justify.Left };

        var line = Line(rule, 10);

        Assert.Equal("── Conti… ", line);
    }

    [Fact]
    public void TitleLongerThanBudget_AsciiTruncatesWithTilde()
    {
        var rule = new Rule("Continuous deployment") { UseUnicode = false, Alignment = Justify.Left };

        var line = Line(rule, 10);

        Assert.Equal("-- Conti~ ", line);
    }

    [Fact]
    public void TitleExactlyFillingBudget_IsNotTruncated()
    {
        var rule = new Rule("Deploy") { UseUnicode = false, Alignment = Justify.Left };

        var line = Line(rule, 10);

        Assert.Equal("-- Deploy ", line);
    }

    [Fact]
    public void WidthBelowFive_RendersPlainLineWithoutTitle()
    {
        var rule = new Rule("Deploy") { UseUnicode = false };

        var line = Line(rule, 4);

        Assert.Equal("----", line);
    }

    [Fact]
    public void WidthFive_KeepsOnlyOneTitleCharacter()
    {
        var rule = new Rule("Deploy") { UseUnicode = false };

        var line = Line(rule, 5);

        Assert.Equal("- ~ -", line);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void NonPositiveWidth_RendersNothing(int width)
    {
        var rule = new Rule("Deploy");

        Assert.Empty(rule.Render(width));
    }

    [Fact]
    public void CenteredTitle_EmitsLineRunsAndTitleAsSeparateStyledSegments()
    {
        var rule = new Rule("Deploy") { UseUnicode = false };

        var segments = rule.Render(20).ToList();

        Assert.Equal(
            [
                new Segment("------", new Style(ConsoleColor.DarkGray)),
                new Segment(" Deploy ", new Style(Decoration: Decoration.Bold)),
                new Segment("------", new Style(ConsoleColor.DarkGray)),
            ],
            segments);
    }

    [Fact]
    public void CustomStyles_AreAppliedToLineAndTitleSegments()
    {
        var lineStyle = new Style(ConsoleColor.Cyan);
        var titleStyle = new Style(ConsoleColor.Yellow, Decoration: Decoration.Underline);
        var rule = new Rule("Deploy") { UseUnicode = false, LineStyle = lineStyle, TitleStyle = titleStyle };

        var segments = rule.Render(20).ToList();

        Assert.Equal(lineStyle, segments[0].Style);
        Assert.Equal(titleStyle, segments[1].Style);
        Assert.Equal(lineStyle, segments[2].Style);
    }

    [Fact]
    public void NullStyles_ProduceSegmentsWithoutStyle()
    {
        var rule = new Rule("Deploy") { UseUnicode = false, LineStyle = null, TitleStyle = null };

        var segments = rule.Render(20).ToList();

        Assert.All(segments, segment => Assert.Null(segment.Style));
    }

    [Fact]
    public void EmptyTitle_IsTreatedAsNoTitle()
    {
        var rule = new Rule(string.Empty) { UseUnicode = false };

        var line = Line(rule, 8);

        Assert.Equal("--------", line);
    }

    [Fact]
    public void NoEmptySegments_AreEmitted()
    {
        var rule = new Rule("Deploy") { UseUnicode = false, Alignment = Justify.Left };

        var segments = rule.Render(8).ToList();

        Assert.DoesNotContain(segments, segment => segment.Text.Length == 0);
    }

    [Fact]
    public void Measure_ReturnsOneToMaxWidth()
    {
        var rule = new Rule("Deploy");

        Assert.Equal(new Measurement(Min: 1, Preferred: 40), rule.Measure(40));
    }

    [Fact]
    public void Measure_ZeroWidth_ClampsToZero()
    {
        var rule = new Rule("Deploy");

        Assert.Equal(new Measurement(Min: 0, Preferred: 0), rule.Measure(0));
    }

    private static string Line(Rule rule, int width) =>
        string.Concat(rule.Render(width).Select(segment => segment.Text));
}
