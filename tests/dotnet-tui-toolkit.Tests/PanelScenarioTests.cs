using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

/// <summary>
/// Scenario-level checks for <see cref="Panel"/> and <see cref="BoxBorder"/>: status boxes, titles, border presets,
/// sizing with and without expansion, degenerate widths, border and content styling, and nesting.
/// </summary>
public sealed class PanelScenarioTests
{
    [Fact]
    public void StatusBox_AsciiBorder_RendersFourEqualLines()
    {
        var panel = new Panel(new LinesRenderable("Build: ok", "Tests: 42 passed")) { Border = BoxBorder.Ascii };

        var lines = Lines(panel, 24);

        Assert.Equal(4, lines.Length);
        Assert.All(lines, line => Assert.Equal(24, line.Length));
        Assert.Equal("+" + new string('-', 22) + "+", lines[0]);
        Assert.StartsWith("| Build: ok", lines[1]);
        Assert.EndsWith("|", lines[1]);
    }

    [Fact]
    public void Title_AppearsInTopBorder_AndLineKeepsWidth()
    {
        var panel = new Panel(new LinesRenderable("Build: ok", "Tests: 42 passed")) { Border = BoxBorder.Ascii, Title = "CI" };

        var lines = Lines(panel, 24);

        Assert.StartsWith("+ CI ", lines[0]);
        Assert.Equal(24, lines[0].Length);
    }

    [Fact]
    public void RoundedBorder_StartsWithRoundedCorner()
    {
        var panel = new Panel(new LinesRenderable("ok")) { Border = BoxBorder.Rounded };

        var lines = Lines(panel, 12);

        Assert.Equal('╭', lines[0][0]);
        Assert.Equal('╰', lines[^1][0]);
    }

    [Fact]
    public void DoubleBorder_StartsWithDoubleCorner()
    {
        var panel = new Panel(new LinesRenderable("ok")) { Border = BoxBorder.Double };

        var lines = Lines(panel, 12);

        Assert.Equal('╔', lines[0][0]);
        Assert.Equal('╚', lines[^1][0]);
    }

    [Fact]
    public void NoneBorder_LinesStartWithSpace()
    {
        var panel = new Panel(new LinesRenderable("ok", "two")) { Border = BoxBorder.None };

        var lines = Lines(panel, 12);

        Assert.Equal(4, lines.Length);
        Assert.All(lines, line => Assert.StartsWith(" ", line));
        Assert.All(lines, line => Assert.Equal(12, line.Length));
    }

    [Fact]
    public void ExpandFalse_WidthIsPreferredContentPlusFrame()
    {
        var content = new LinesRenderable("Build: ok", "Tests: 42 passed");
        var panel = new Panel(content) { Border = BoxBorder.Ascii, Padding = 1, Expand = false };

        var lines = Lines(panel, 80);

        var preferred = content.Measure(80).Preferred;
        Assert.Equal(preferred + 4, lines[0].Length);
        Assert.All(lines, line => Assert.Equal(preferred + 4, line.Length));
    }

    [Fact]
    public void WidthWithNoInnerRoom_RendersNoSegments()
    {
        var panel = new Panel(new LinesRenderable("Build: ok")) { Border = BoxBorder.Ascii };

        Assert.Empty(panel.Render(3));
    }

    [Fact]
    public void BorderSegments_CarryBorderStyle_AndContentKeepsItsOwnStyle()
    {
        var blue = new Style(ConsoleColor.Blue);
        var panel = new Panel(new LinesRenderable("Build: ok")) { Border = BoxBorder.Ascii, BorderStyle = blue };

        var segments = panel.Render(24).Where(segment => !segment.IsLineBreak).ToList();

        Assert.Equal(blue, segments.First(segment => segment.Text == "|").Style);
        Assert.Equal(blue, segments.First(segment => segment.Text.StartsWith('+')).Style);
        Assert.Null(segments.Single(segment => segment.Text == "Build: ok").Style);
    }

    [Fact]
    public void NestedPanel_RendersSixEqualLinesAtWidthThirty()
    {
        var inner = new Panel(new LinesRenderable("Build: ok", "Tests: 42 passed")) { Border = BoxBorder.Ascii };
        var outer = new Panel(inner) { Border = BoxBorder.Ascii };

        var lines = Lines(outer, 30);

        Assert.Equal(6, lines.Length);
        Assert.All(lines, line => Assert.Equal(30, line.Length));
    }

    private static string[] Lines(Panel panel, int width) =>
        AnsiWriter.Render(panel.Render(width), ColorMode.None, "\n").Split('\n');

    /// <summary>
    /// Renderable that emits fixed lines without styling. Preferred width is the longest line; minimum width is the longest word.
    /// </summary>
    private sealed class LinesRenderable : IRenderable
    {
        private readonly string[] _lines;

        public LinesRenderable(params string[] lines)
        {
            _lines = lines;
        }

        public Measurement Measure(int maxWidth)
        {
            var min = _lines.SelectMany(line => line.Split(' ')).Max(word => word.Length);
            var preferred = _lines.Max(line => line.Length);
            return new Measurement(min, preferred);
        }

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
