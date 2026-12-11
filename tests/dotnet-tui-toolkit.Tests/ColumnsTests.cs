using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class ColumnsTests
{
    [Fact]
    public void TwoEqualColumns_AtWidth21_SplitTenEach()
    {
        var left = new StubRenderable("a");
        var right = new StubRenderable("b");

        _ = Lines(new Columns(left, right) { Gap = 1 }, 21);

        Assert.Equal([10, 10], [.. left.RenderedWidths, .. right.RenderedWidths]);
    }

    [Fact]
    public void RatioColumns_AtWidth40_SplitOneToThree()
    {
        var left = new StubRenderable("a");
        var right = new StubRenderable("b");

        _ = Lines(new Columns(left, right) { Gap = 1, Ratios = [1, 3] }, 40);

        Assert.Equal([9, 30], [.. left.RenderedWidths, .. right.RenderedWidths]);
    }

    [Fact]
    public void EqualColumns_RemainderIsDistributedFromLeft()
    {
        var children = new[] { new StubRenderable("a"), new StubRenderable("b"), new StubRenderable("c") };

        _ = Lines(new Columns(children) { Gap = 0 }, 10);

        Assert.Equal([4, 3, 3], children.Select(child => child.RenderedWidths.Single()));
    }

    [Fact]
    public void ShorterChild_IsPaddedWithBlankLines()
    {
        var tall = new StubRenderable("a", "b", "c");
        var brief = new StubRenderable("x");

        var lines = Lines(new Columns(tall, brief) { Gap = 1 }, 7);

        Assert.Equal(
            [
                "a".PadRight(3) + " " + "x".PadRight(3),
                "b".PadRight(3) + " " + new string(' ', 3),
                "c".PadRight(3) + " " + new string(' ', 3),
            ],
            lines);
    }

    [Fact]
    public void AllLines_HaveIdenticalLength()
    {
        var columns = new Columns(new StubRenderable("alpha", "b"), new StubRenderable("x", "yy", "zzz")) { Gap = 1 };

        var lines = Lines(columns, 30);

        Assert.Equal(3, lines.Length);
        Assert.All(lines, line => Assert.Equal(30, line.Length));
    }

    [Fact]
    public void SingleChild_EqualsItsOwnRenderPaddedToWidth()
    {
        var columns = new Columns(new StubRenderable("hi", "there"));

        var lines = Lines(columns, 8);

        Assert.Equal(["hi".PadRight(8), "there".PadRight(8)], lines);
    }

    [Fact]
    public void Minimums_AreHonored_WhenTheyFit()
    {
        var narrow = new StubRenderable("x") { Minimum = 8 };
        var wide = new StubRenderable("y");

        _ = Lines(new Columns(narrow, wide) { Gap = 0, Ratios = [1, 9] }, 10);

        Assert.Equal([8, 2], [.. narrow.RenderedWidths, .. wide.RenderedWidths]);
    }

    [Fact]
    public void EqualShares_AreUsed_WhenMinimumsDoNotFit()
    {
        var left = new StubRenderable("x") { Minimum = 8 };
        var right = new StubRenderable("y") { Minimum = 8 };

        _ = Lines(new Columns(left, right) { Gap = 0 }, 10);

        Assert.Equal([5, 5], [.. left.RenderedWidths, .. right.RenderedWidths]);
    }

    [Fact]
    public void MinimumsDoNotFit_RemainderIsDistributed_LineFillsWidth()
    {
        var children = new[]
        {
            new StubRenderable("aaaaaaaaaa") { Minimum = 10 },
            new StubRenderable("aaaaaaaaaa") { Minimum = 10 },
            new StubRenderable("aaaaaaaaaa") { Minimum = 10 },
        };

        _ = Lines(new Columns(children) { Gap = 1 }, 21);

        Assert.Equal([7, 6, 6], children.Select(child => child.RenderedWidths.Single()));
        Assert.Equal(21, children.Sum(child => child.RenderedWidths.Single()) + 2);
    }

    [Fact]
    public void MinimumsDoNotFit_WithRatios_LineFillsWidth()
    {
        var children = new[]
        {
            new StubRenderable("aaaaaaaaaa") { Minimum = 10 },
            new StubRenderable("aaaaaaaaaa") { Minimum = 10 },
            new StubRenderable("aaaaaaaaaa") { Minimum = 10 },
        };

        _ = Lines(new Columns(children) { Gap = 1, Ratios = [1, 2, 1] }, 21);

        Assert.Equal([4, 9, 6], children.Select(child => child.RenderedWidths.Single()));
        Assert.Equal(21, children.Sum(child => child.RenderedWidths.Single()) + 2);
    }

    [Fact]
    public void NonExpanding_UsesPreferredWidths()
    {
        var left = new StubRenderable("ab");
        var right = new StubRenderable("c");

        _ = Lines(new Columns(left, right) { Gap = 1, Expand = false }, 40);

        Assert.Equal([2, 1], [.. left.RenderedWidths, .. right.RenderedWidths]);
    }

    private static string[] Lines(Columns columns, int width) =>
        AnsiWriter.Render(columns.Render(width), ColorMode.None, "\n").Split('\n');

    private sealed class StubRenderable : IRenderable
    {
        private readonly string[] _lines;

        public StubRenderable(params string[] lines)
        {
            _lines = lines;
        }

        public int Minimum { get; init; }

        public List<int> RenderedWidths { get; } = [];

        public Measurement Measure(int maxWidth)
        {
            var min = Math.Min(Minimum, maxWidth);

            return new(min, Math.Max(min, Math.Min(_lines.Max(line => line.Length), maxWidth)));
        }

        public IEnumerable<Segment> Render(int width)
        {
            RenderedWidths.Add(width);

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
