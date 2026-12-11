using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class TableTests
{
    [Fact]
    public void TwoByTwoAsciiTable_RendersExactly()
    {
        var table = new Table { UseUnicode = false }
            .AddColumn("A")
            .AddColumn("B")
            .AddRow("1", "2")
            .AddRow("3", "4");

        var lines = Lines(table, 80);

        Assert.Equal(
            ["+---+---+", "| A | B |", "+---+---+", "| 1 | 2 |", "| 3 | 4 |", "+---+---+"],
            lines);
    }

    [Fact]
    public void RightAlignedColumn_PadsValuesOnTheLeft()
    {
        var table = new Table { UseUnicode = false }
            .AddColumn(new TableColumn("N", Justify.Right))
            .AddRow("1")
            .AddRow("100");

        var lines = Lines(table, 80);

        Assert.Equal(
            ["+-----+", "|   N |", "+-----+", "|   1 |", "| 100 |", "+-----+"],
            lines);
    }

    [Fact]
    public void NarrowWidth_ShrinksWidestColumnAndTruncatesWithEllipsis()
    {
        var table = new Table()
            .AddColumn("Name")
            .AddColumn("Description")
            .AddRow("alpha", "the quick brown fox");

        var lines = Lines(table, 20);

        Assert.Equal(
            [
                "┌───────┬──────────┐",
                "│ Name  │ Descrip… │",
                "├───────┼──────────┤",
                "│ alpha │ the qui… │",
                "└───────┴──────────┘",
            ],
            lines);
    }

    [Fact]
    public void AllLines_HaveIdenticalLength()
    {
        var table = new Table { Title = "Report" }
            .AddColumn(new TableColumn("Name", Width: 6))
            .AddColumn(new TableColumn("Value", Justify.Center))
            .AddColumn("Notes")
            .AddRow("short", "1", "a much longer note than the others")
            .AddRow("x", "12345678", "y");

        foreach (var width in new[] { 19, 25, 30, 40, 80 })
        {
            var lines = Lines(table, width);

            Assert.All(lines, line => Assert.Equal(lines[0].Length, line.Length));
            Assert.All(lines, line => Assert.True(line.Length <= width));
        }
    }

    [Fact]
    public void AddRow_WithWrongCellCount_Throws()
    {
        var table = new Table().AddColumn("A").AddColumn("B");

        Assert.Throws<ArgumentException>(() => table.AddRow("only one"));
    }

    [Fact]
    public void AddRow_ReturnsNewInstanceAndLeavesOriginalUnchanged()
    {
        var original = new Table().AddColumn("A");

        var extended = original.AddRow("1");

        Assert.Empty(original.Rows);
        Assert.Single(extended.Rows);
    }

    [Fact]
    public void ShowHeaderFalse_OmitsHeaderAndSeparator()
    {
        var table = new Table { UseUnicode = false, ShowHeader = false }
            .AddColumn("A")
            .AddColumn("B")
            .AddRow("1", "2");

        var lines = Lines(table, 80);

        Assert.Equal(["+---+---+", "| 1 | 2 |", "+---+---+"], lines);
    }

    [Fact]
    public void Title_IsCenteredInTopBorder()
    {
        var table = new Table { UseUnicode = false, Title = "T" }
            .AddColumn("A")
            .AddColumn("B")
            .AddRow("1", "2");

        var lines = Lines(table, 80);

        Assert.Equal("+-- T --+", lines[0]);
    }

    [Fact]
    public void Measure_ReturnsMinimumAndNaturalWidth()
    {
        var table = new Table()
            .AddColumn("Name")
            .AddColumn("Id")
            .AddRow("alpha", "1");

        var measurement = table.Measure(80);

        // Min: 2 columns * (3 + 3) + 1. Natural: (5 + 2) + 2 * 3 + 1.
        Assert.Equal(new Measurement(Min: 13, Preferred: 14), measurement);
    }

    [Fact]
    public void NoFixedColumns_BehaviourUnchanged()
    {
        var table = new Table()
            .AddColumn("Name")
            .AddColumn("Description")
            .AddRow("alpha", "the quick brown fox");

        var lines = Lines(table, 20);

        Assert.Equal(
            [
                "┌───────┬──────────┐",
                "│ Name  │ Descrip… │",
                "├───────┼──────────┤",
                "│ alpha │ the qui… │",
                "└───────┴──────────┘",
            ],
            lines);
    }

    [Fact]
    public void FixedWidthColumn_IsKept_WhileAutoColumnsCanShrink()
    {
        var table = new Table { UseUnicode = false }
            .AddColumn(new TableColumn("ID", Width: 10))
            .AddColumn("Name")
            .AddRow("0123456789", "a fairly long name value");

        var lines = Lines(table, 30);

        Assert.Contains("| 0123456789 |", lines[3]);
        Assert.Contains("~", lines[3]);
        Assert.All(lines, line => Assert.Equal(lines[0].Length, line.Length));
    }

    [Fact]
    public void FixedWidthColumn_Shrinks_WhenAutoColumnsAtMinimum()
    {
        var table = new Table { UseUnicode = false }
            .AddColumn(new TableColumn("ID", Width: 10))
            .AddColumn("Name")
            .AddRow("0123456789", "a fairly long name value");

        var lines = Lines(table, 15);

        Assert.Equal(
            [
                "+-------+-----+",
                "| ID    | Na~ |",
                "+-------+-----+",
                "| 0123~ | a ~ |",
                "+-------+-----+",
            ],
            lines);
        Assert.All(lines, line => Assert.Equal(lines[0].Length, line.Length));
        Assert.All(lines, line => Assert.True(line.Length <= 15));
    }

    private static string[] Lines(Table table, int width) =>
        AnsiWriter.Render(table.Render(width), ColorMode.None, "\n").Split('\n');
}
