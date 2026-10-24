using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class SegmentGuardTests
{
    [Fact]
    public void Segment_Throws_WhenTextIsNull()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new Segment(null!));

        Assert.Equal("Text", ex.ParamName);
    }

    [Fact]
    public void Segment_Throws_WhenTextContainsBell_NamingCodePoint()
    {
        var ex = Assert.Throws<ArgumentException>(() => new Segment("\u0007"));

        Assert.Equal("Text", ex.ParamName);
        Assert.Contains("U+0007", ex.Message);
    }

    [Fact]
    public void Segment_Throws_WhenLineBreakIsEmbeddedInText()
    {
        var ex = Assert.Throws<ArgumentException>(() => new Segment("a\nb"));

        Assert.Equal("Text", ex.ParamName);
        Assert.Contains("U+000A", ex.Message);
    }

    [Fact]
    public void Segment_Accepts_LoneNewline()
    {
        var segment = new Segment("\n");

        Assert.True(segment.IsLineBreak);
        Assert.Equal(Segment.LineBreak, segment);
    }

    [Fact]
    public void Segment_Throws_WhenWithExpressionIntroducesTab()
    {
        var segment = new Segment("abc");

        var ex = Assert.Throws<ArgumentException>(() => segment with { Text = "\t" });

        Assert.Equal("Text", ex.ParamName);
        Assert.Contains("U+0009", ex.Message);
    }

    [Fact]
    public void Segment_WithExpression_KeepsValidValuesAndEquality()
    {
        var style = new Style(ConsoleColor.Red);
        var original = new Segment("abc", style);

        var updated = original with { Text = "def" };
        var (text, carriedStyle) = updated;

        Assert.Equal("def", text);
        Assert.Equal(style, carriedStyle);
        Assert.Equal(new Segment("def", style), updated);
        Assert.Equal("abc", original.Text);
    }

    [Fact]
    public void Segment_Deconstructs_IntoTextAndStyle()
    {
        var (text, style) = new Segment("hi");

        Assert.Equal("hi", text);
        Assert.Null(style);
    }

    [Fact]
    public void Measurement_Throws_WhenMinIsGreaterThanPreferred()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new Measurement(5, 3));

        Assert.Equal("Preferred", ex.ParamName);
    }

    [Fact]
    public void Measurement_Accepts_MinNotGreaterThanPreferred()
    {
        var measurement = new Measurement(3, 5);

        Assert.Equal(3, measurement.Min);
        Assert.Equal(5, measurement.Preferred);
    }

    [Theory]
    [InlineData(-1, 3)]
    [InlineData(0, -1)]
    public void Measurement_Throws_WhenAnyValueIsNegative(int min, int preferred)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Measurement(min, preferred));
    }

    [Fact]
    public void Measurement_WithExpression_ValidatesMinAgainstPreferred()
    {
        var measurement = new Measurement(3, 8);

        Assert.Throws<ArgumentOutOfRangeException>(() => measurement with { Min = 9 });
        Assert.Throws<ArgumentOutOfRangeException>(() => measurement with { Preferred = 2 });
        Assert.Throws<ArgumentOutOfRangeException>(() => measurement with { Min = -1 });
        Assert.Equal(new Measurement(3, 10), measurement with { Preferred = 10 });
    }

    [Fact]
    public void Text_ExpandsTabs_AndNormalizesLineEndings_SoRenderingNeverThrows()
    {
        var text = new Text("a\tb\r\nc") { Overflow = TextOverflow.Truncate };

        var segments = text.Render(20).ToArray();

        Assert.Equal("a    b", segments[0].Text.TrimEnd());
        Assert.Equal("c", segments[2].Text.TrimEnd());
    }

    [Fact]
    public void Rule_SanitizesTitle_WithoutThrowing()
    {
        var rule = new Rule("De\u0007ploy\tnow");

        var segments = rule.Render(40).ToArray();

        Assert.Contains(segments, segment => segment.Text.Contains("Deploy    now"));
    }
}
