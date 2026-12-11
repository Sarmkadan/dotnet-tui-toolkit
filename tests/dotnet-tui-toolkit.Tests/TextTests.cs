using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class TextTests
{
    [Fact]
    public void Wrap_BreaksAtWordBoundary()
    {
        var text = new Text("the quick brown fox");

        var lines = Lines(text, 10);

        Assert.Equal(["the quick ", "brown fox "], lines);
    }

    [Fact]
    public void Wrap_HardSplitsWordLongerThanWidth()
    {
        var text = new Text("abcdefghij");

        var lines = Lines(text, 4);

        Assert.Equal(["abcd", "efgh", "ij  "], lines);
    }

    [Fact]
    public void Wrap_LineThatFits_IsKeptVerbatim()
    {
        var text = new Text("  a  b");

        var lines = Lines(text, 20);

        Assert.Equal(["  a  b" + new string(' ', 14)], lines);
    }

    [Fact]
    public void Wrap_LeadingIndent_IsKeptOnFirstWrappedLine()
    {
        var text = new Text("    alpha beta gamma");

        var lines = Lines(text, 12);

        Assert.Equal(["    alpha   ", "beta gamma  "], lines);
    }

    [Fact]
    public void Wrap_TabExpandedIndent_IsKept()
    {
        var text = new Text("\tx");

        var lines = Lines(text, 10);

        Assert.Equal(["    x" + new string(' ', 5)], lines);
    }

    [Fact]
    public void Wrap_NoLineExceedsWidth_AndNonSpaceCharactersPreserved()
    {
        var random = new Random(20261211);

        for (var iteration = 0; iteration < 200; iteration++)
        {
            var chars = new char[random.Next(0, 60)];
            for (var i = 0; i < chars.Length; i++)
            {
                chars[i] = random.Next(4) == 0 ? ' ' : (char)('a' + random.Next(3));
            }

            var input = new string(chars);
            var width = random.Next(1, 31);

            var lines = Lines(new Text(input), width);

            Assert.All(lines, line => Assert.Equal(width, line.Length));
            Assert.Equal(NonSpace(input), NonSpace(string.Concat(lines)));
        }
    }

    private static string NonSpace(string value) => new(value.Where(c => c != ' ').ToArray());

    [Fact]
    public void Truncate_CutsLineToWidth()
    {
        var text = new Text("hello world") { Overflow = TextOverflow.Truncate };

        var lines = Lines(text, 5);

        Assert.Equal(["hello"], lines);
    }

    [Fact]
    public void Ellipsis_CutsLineAndAppendsEllipsisWithinWidth()
    {
        var text = new Text("hello world") { Overflow = TextOverflow.Ellipsis };

        var lines = Lines(text, 8);

        Assert.Equal(["hello w…"], lines);
    }

    [Fact]
    public void Ellipsis_UsesThreeDotsWhenWidthBelowFour()
    {
        var text = new Text("hello world") { Overflow = TextOverflow.Ellipsis };

        var lines = Lines(text, 3);

        Assert.Equal(["..."], lines);
    }

    [Fact]
    public void Center_PadsEvenlyOnBothSides()
    {
        var text = new Text("hi") { Alignment = Justify.Center };

        var lines = Lines(text, 6);

        Assert.Equal(["  hi  "], lines);
    }

    [Fact]
    public void Measure_ReturnsLongestWordAndLongestLine()
    {
        var text = new Text("short\nlongest line here\nmid");

        var measurement = text.Measure(100);

        Assert.Equal(new Measurement(Min: 7, Preferred: 17), measurement);
    }

    [Fact]
    public void Measure_CapsResultsAtMaxWidth()
    {
        var text = new Text("short\nlongest line here\nmid");

        var measurement = text.Measure(10);

        Assert.Equal(new Measurement(Min: 7, Preferred: 10), measurement);
    }

    [Fact]
    public void EmptyContent_RendersSingleBlankLineOfWidth()
    {
        var text = new Text(string.Empty);

        var segments = text.Render(5).ToList();

        Assert.Equal([new Segment("     ")], segments);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void NonPositiveWidth_RendersNothing(int width)
    {
        var text = new Text("anything");

        Assert.Empty(text.Render(width));
    }

    [Fact]
    public void MultipleLines_AreSeparatedByLineBreaksWithNoTrailingBreak()
    {
        var text = new Text("ab\ncd");

        var segments = text.Render(3).ToList();

        Assert.Equal(
            [new Segment("ab "), Segment.LineBreak, new Segment("cd ")],
            segments);
    }

    private static List<string> Lines(Text text, int width) =>
        text.Render(width).Where(segment => !segment.IsLineBreak).Select(segment => segment.Text).ToList();
}
