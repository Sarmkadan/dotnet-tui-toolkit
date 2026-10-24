using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class SegmentTests
{
    [Fact]
    public void LineBreak_IsLineBreakAndTextIsNewline()
    {
        var lineBreak = Segment.LineBreak;

        Assert.True(lineBreak.IsLineBreak);
        Assert.Equal("\n", lineBreak.Text);
    }

    [Fact]
    public void LineBreak_RepeatedAccess_ReturnsEqualValue()
    {
        var first = Segment.LineBreak;
        var second = Segment.LineBreak;

        Assert.Equal(first, second);
    }

    [Fact]
    public void IsLineBreak_PlainText_IsFalse()
    {
        var segment = new Segment("abc");

        Assert.False(segment.IsLineBreak);
    }

    [Fact]
    public void IsLineBreak_NewlineWithStyle_IsTrue()
    {
        var segment = new Segment("\n", Style.Plain);

        Assert.True(segment.IsLineBreak);
    }

    [Fact]
    public void Style_WhenOmitted_IsNull()
    {
        var segment = new Segment("abc");

        Assert.Null(segment.Style);
    }

    [Fact]
    public void Equality_SameTextAndStyle_AreEqual()
    {
        var style = new Style(ConsoleColor.Green);

        Assert.Equal(new Segment("abc", style), new Segment("abc", style));
    }

    [Fact]
    public void Equality_DifferentStyle_AreNotEqual()
    {
        var plain = new Segment("abc", Style.Plain);
        var red = new Segment("abc", new Style(ConsoleColor.Red));

        Assert.NotEqual(plain, red);
    }

    [Fact]
    public void Equality_DifferentText_AreNotEqual()
    {
        Assert.NotEqual(new Segment("abc"), new Segment("abd"));
    }

    [Fact]
    public void Measurement_Deconstructs_IntoMinAndPreferred()
    {
        var (min, preferred) = new Measurement(3, 8);

        Assert.Equal(3, min);
        Assert.Equal(8, preferred);
    }

    [Fact]
    public void Measurement_SameValues_AreEqual()
    {
        Assert.Equal(new Measurement(3, 8), new Measurement(3, 8));
    }

    [Fact]
    public void Measurement_DifferentValues_AreNotEqual()
    {
        Assert.NotEqual(new Measurement(3, 8), new Measurement(3, 9));
    }

    [Fact]
    public void Measurement_WithExpression_ProducesNewValueAndLeavesOriginalUnchanged()
    {
        var original = new Measurement(3, 8);

        var updated = original with { Preferred = 10 };

        Assert.Equal(new Measurement(3, 10), updated);
        Assert.Equal(new Measurement(3, 8), original);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(3, 4)]
    public void SplitLines_CountsOneLinePerLineBreakPlusOne(int lineBreaks, int expectedLines)
    {
        var segments = Enumerable.Range(0, lineBreaks)
            .SelectMany(_ => new[] { new Segment("x"), Segment.LineBreak })
            .Append(new Segment("end"));

        var lines = SplitLines(segments);

        Assert.Equal(expectedLines, lines.Count);
    }

    [Fact]
    public void SplitLines_ConcatenatedParts_PreserveReadingOrderAndContent()
    {
        var left = new[] { new Segment("ab", Style.Plain), Segment.LineBreak, new Segment("c") };
        var right = new[] { Segment.LineBreak, new Segment("def") };

        var lines = SplitLines([.. left, .. right]);

        Assert.Equal(3, lines.Count);
        Assert.Equal(["ab", "\n"], lines[0].Select(s => s.Text));
        Assert.Equal(["c", "\n"], lines[1].Select(s => s.Text));
        Assert.Equal(["def"], lines[2].Select(s => s.Text));
    }

    /// <summary>
    /// Splits a flat, reading-ordered segment stream into lines, mirroring the
    /// <see cref="IRenderable.Render"/> contract: each <see cref="Segment.IsLineBreak"/>
    /// terminates the current line and is kept at its end. The trailing run after the last
    /// break is always returned as a final line, even when empty.
    /// </summary>
    private static List<List<Segment>> SplitLines(IEnumerable<Segment> segments)
    {
        var lines = new List<List<Segment>>();
        var current = new List<Segment>();

        foreach (var segment in segments)
        {
            current.Add(segment);

            if (segment.IsLineBreak)
            {
                lines.Add(current);
                current = new List<Segment>();
            }
        }

        lines.Add(current);
        return lines;
    }
}
