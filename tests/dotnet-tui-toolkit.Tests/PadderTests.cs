using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class PadderTests
{
    [Fact]
    public void Uniform1_AroundSingleLine_AtWidth7_GivesThreeLinesOfLength7()
    {
        var padder = new Padder(new StubRenderable("hi"), Padding.Uniform(1));

        var lines = Lines(padder, 7);

        Assert.Equal(
            ["       ", " hi    ", "       "],
            lines);
        Assert.All(lines, line => Assert.Equal(7, line.Length));
    }

    [Fact]
    public void AsymmetricPadding_PlacesEachSideIndependently()
    {
        var padder = new Padder(new StubRenderable("abc"), new Padding(left: 2, top: 1, right: 1, bottom: 0));

        var lines = Lines(padder, 8);

        Assert.Equal(
            ["        ", "  abc   "],
            lines);
    }

    [Fact]
    public void MultiLineContent_IsPaddedToEqualLengthWithoutTrailingLineBreak()
    {
        var padder = new Padder(new StubRenderable("a", "bbb"), Padding.Symmetric(1, 1));

        var segments = padder.Render(6).ToList();
        var lines = Lines(padder, 6);

        Assert.Equal(
            ["      ", " a    ", " bbb  ", "      "],
            lines);
        Assert.False(segments[^1].IsLineBreak);
    }

    [Fact]
    public void PaddingSpaces_CarryFillStyle()
    {
        var fill = new Style(Foreground: ConsoleColor.Blue);
        var padder = new Padder(new StubRenderable("hi"), Padding.Uniform(1)) { Fill = fill };

        var segments = padder.Render(7).ToList();

        Assert.Equal(fill, segments[0].Style);
        Assert.Equal(Segment.LineBreak, segments[1]);
        Assert.Equal(fill, segments[2].Style);
        Assert.Equal(fill, segments[5].Style);
    }

    [Fact]
    public void ShortContent_InnerFiller_CarriesFillStyle()
    {
        var fill = new Style(Background: ConsoleColor.Blue);
        var padder = new Padder(new StubRenderable("ok"), Padding.Uniform(1)) { Fill = fill };

        var segments = padder.Render(10).ToList();
        var lines = Lines(padder, 10);

        Assert.All(
            segments.Where(segment => !segment.IsLineBreak && segment.Text != "ok"),
            segment => Assert.Equal(fill, segment.Style));
        Assert.All(lines, line => Assert.Equal(10, line.Length));
    }

    [Fact]
    public void NullFill_InnerFiller_IsUnstyled()
    {
        var padder = new Padder(new StubRenderable("ok"), Padding.Uniform(1));

        var segments = padder.Render(10).ToList();

        Assert.All(
            segments.Where(segment => !segment.IsLineBreak && segment.Text != "ok"),
            segment => Assert.Null(segment.Style));
    }

    [Fact]
    public void ContentWiderThanInner_IsPassedReducedWidth()
    {
        var content = new StubRenderable("hi");
        var padder = new Padder(content, Padding.Uniform(2));

        padder.Render(10).ToList();

        Assert.Equal(6, content.RenderedWidth);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(4)]
    public void WidthWithoutRoomForContent_RendersNothing(int width)
    {
        var padder = new Padder(new StubRenderable("hi"), Padding.Uniform(2));

        var segments = padder.Render(width).ToList();

        Assert.Empty(segments);
    }

    [Fact]
    public void Measure_MeasuresContentAtReducedWidthAndAddsHorizontalPadding()
    {
        var content = new StubRenderable("hello");
        var padder = new Padder(content, Padding.Uniform(1));

        var measurement = padder.Measure(6);

        Assert.Equal(4, content.MeasuredWidth);
        Assert.Equal(6, measurement.Preferred);
    }

    [Fact]
    public void Measure_WithRoom_AddsHorizontalPaddingToContent()
    {
        var padder = new Padder(new StubRenderable("hello"), Padding.Uniform(1));

        var measurement = padder.Measure(40);

        Assert.Equal(7, measurement.Preferred);
    }

    [Theory]
    [InlineData(-1, 0, 0, 0)]
    [InlineData(0, -1, 0, 0)]
    [InlineData(0, 0, -1, 0)]
    [InlineData(0, 0, 0, -1)]
    public void NegativeSide_Throws(int left, int top, int right, int bottom)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Padding(left, top, right, bottom));
    }

    [Fact]
    public void NegativeUniform_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Padding.Uniform(-1));
    }

    [Fact]
    public void NegativeSymmetric_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Padding.Symmetric(0, -1));
    }

    [Fact]
    public void PadExtension_WithInt_ReturnsPadder()
    {
        var content = new StubRenderable("hi");

        var padder = content.Pad(1);

        Assert.IsType<Padder>(padder);
        Assert.Equal(Lines(new Padder(content, Padding.Uniform(1)), 7), Lines(padder, 7));
    }

    [Fact]
    public void PadExtension_WithPadding_ReturnsPadder()
    {
        var content = new StubRenderable("hi");

        var padder = content.Pad(new Padding(1, 0, 2, 0));

        Assert.IsType<Padder>(padder);
        Assert.Equal([" hi  "], Lines(padder, 5));
    }

    private static string[] Lines(IRenderable renderable, int width) =>
        AnsiWriter.Render(renderable.Render(width), ColorMode.None, "\n").Split('\n');

    private sealed class StubRenderable : IRenderable
    {
        private readonly string[] _lines;

        public StubRenderable(params string[] lines)
        {
            _lines = lines;
        }

        public int? RenderedWidth { get; private set; }

        public int? MeasuredWidth { get; private set; }

        public Measurement Measure(int maxWidth)
        {
            MeasuredWidth = maxWidth;
            return new(0, _lines.Max(line => line.Length));
        }

        public IEnumerable<Segment> Render(int width)
        {
            RenderedWidth = width;

            for (var i = 0; i < _lines.Length; i++)
            {
                if (i > 0)
                {
                    yield return Segment.LineBreak;
                }

                yield return new Segment(_lines[i]);
            }
        }
    }
}
