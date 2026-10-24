using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class PanelTests
{
    [Fact]
    public void AsciiSingleLinePanel_RendersExactly()
    {
        var panel = new Panel(new StubRenderable("hi")) { Border = BoxBorder.Ascii };

        var lines = Lines(panel, 8);

        Assert.Equal(
            ["+------+", "| hi   |", "+------+"],
            lines);
    }

    [Fact]
    public void Title_IsEmbeddedInTopBorderStartingAtColumnOne()
    {
        var panel = new Panel(new StubRenderable("hi")) { Border = BoxBorder.Ascii, Title = "T" };

        var lines = Lines(panel, 12);

        Assert.Equal(
            [
                "+ T " + new string('-', 7) + "+",
                "| " + "hi".PadRight(8) + " |",
                "+" + new string('-', 10) + "+",
            ],
            lines);
    }

    [Fact]
    public void LongTitle_IsTruncatedToTopBorder()
    {
        var panel = new Panel(new StubRenderable("hi")) { Border = BoxBorder.Ascii, Title = "A very long title" };

        var lines = Lines(panel, 8);

        Assert.Equal("+ A ver+", lines[0]);
    }

    [Fact]
    public void MultiLineContent_IsPaddedToEqualLength()
    {
        var panel = new Panel(new StubRenderable("a", "bbbb")) { Border = BoxBorder.Ascii };

        var lines = Lines(panel, 10);

        Assert.Equal(
            [
                "+--------+",
                "| " + "a".PadRight(6) + " |",
                "| " + "bbbb".PadRight(6) + " |",
                "+--------+",
            ],
            lines);
        Assert.All(lines, line => Assert.Equal(lines[0].Length, line.Length));
    }

    [Fact]
    public void ExpandFalse_UsesContentPreferredWidth()
    {
        var panel = new Panel(new StubRenderable("abc")) { Border = BoxBorder.Ascii, Expand = false };

        var lines = Lines(panel, 40);

        Assert.Equal(
            ["+-----+", "| abc |", "+-----+"],
            lines);
        Assert.Equal(7, panel.Measure(40).Preferred);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(4)]
    public void WidthWithoutRoomForContent_RendersNothing(int width)
    {
        var panel = new Panel(new StubRenderable("hi"));

        var segments = panel.Render(width).ToList();

        Assert.Empty(segments);
    }

    private static string[] Lines(Panel panel, int width) =>
        AnsiWriter.Render(panel.Render(width), ColorMode.None, "\n").Split('\n');

    private sealed class StubRenderable : IRenderable
    {
        private readonly string[] _lines;

        public StubRenderable(params string[] lines)
        {
            _lines = lines;
        }

        public Measurement Measure(int maxWidth) => new(0, _lines.Max(line => line.Length));

        public IEnumerable<Segment> Render(int width)
        {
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
