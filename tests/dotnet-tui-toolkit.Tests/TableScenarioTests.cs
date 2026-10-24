using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

/// <summary>
/// Scenario-level checks for <see cref="Table"/>: realistic listings, empty tables, glyph sets, narrow-width
/// truncation, header and title options, immutability, and row validation.
/// </summary>
public sealed class TableScenarioTests
{
    [Fact]
    public void PackageListing_AsciiAtWideWidth_AlignsColumnsAndRightAlignsSize()
    {
        var table = new Table { UseUnicode = false }
            .AddColumn("Name")
            .AddColumn("Version")
            .AddColumn(new TableColumn("Size", Justify.Right))
            .AddRow("Newtonsoft.Json", "13.0.3", "5")
            .AddRow("Serilog", "3.1.1", "1024")
            .AddRow("xunit", "2.5.3", "87");

        var lines = Lines(table, 80);

        Assert.All(lines, line => Assert.Equal(lines[0].Length, line.Length));

        // Header appears exactly once.
        Assert.Single(lines, line => line.Contains("Version"));

        // Separator consists only of '+' and '-'.
        Assert.All(lines[2], c => Assert.Contains(c, "+-"));

        // Size is the third cell (index 3 after splitting on '|'). Its width is 4, so values are right-aligned to it.
        var sizeCells = lines.Skip(3).Take(3).Select(line => line.Split('|')[3]).ToArray();
        Assert.Equal(["    5 ", " 1024 ", "   87 "], sizeCells);
    }

    [Fact]
    public void EmptyTable_RendersHeaderSeparatorAndBottomBorderOnly()
    {
        var table = new Table { UseUnicode = false }
            .AddColumn("Name")
            .AddColumn("Version");

        var lines = Lines(table, 80);

        Assert.Equal(4, lines.Length);
        Assert.Equal("+------+---------+", lines[0]);
        Assert.Contains("Name", lines[1]);
        Assert.Contains("Version", lines[1]);
        Assert.Equal(lines[0], lines[2]);
        Assert.Equal(lines[0], lines[3]);
    }

    [Fact]
    public void UnicodeMode_UsesBoxDrawingCornersAndNoPlus()
    {
        var table = new Table { UseUnicode = true }
            .AddColumn("Name")
            .AddColumn("Version")
            .AddRow("xunit", "2.5.3");

        var text = string.Join("\n", Lines(table, 80));

        Assert.Contains("┌", text);
        Assert.Contains("┘", text);
        Assert.DoesNotContain("+", text);
    }

    [Fact]
    public void NarrowWidth_KeepsEveryLineWithinBudgetAndTruncatesCells()
    {
        var table = new Table { UseUnicode = false }
            .AddColumn("Package")
            .AddColumn("Summary")
            .AddColumn("Notes")
            .AddRow("dotnet-tui-toolkit", "Rich TUI framework .NET", "zero deps");

        Assert.Equal(60, table.Measure(int.MaxValue).Preferred);

        var lines = Lines(table, 20);

        Assert.All(lines, line => Assert.True(line.Length <= 20, $"Line too wide: '{line}'"));
        Assert.All(lines, line => Assert.Equal(lines[0].Length, line.Length));
        Assert.Contains(lines, line => line.Contains('~'));
    }

    [Fact]
    public void ShowHeaderFalse_FirstDataRowFollowsTopBorder()
    {
        var table = new Table { UseUnicode = false, ShowHeader = false }
            .AddColumn("Name")
            .AddColumn("Version")
            .AddRow("xunit", "2.5.3")
            .AddRow("serilog", "3.1.1");

        var lines = Lines(table, 80);

        Assert.StartsWith("+", lines[0]);
        Assert.Contains("xunit", lines[1]);
        Assert.DoesNotContain("Version", string.Join("\n", lines));
    }

    [Fact]
    public void Title_AppearsInFirstLine()
    {
        var table = new Table { UseUnicode = false, Title = "Packages" }
            .AddColumn("Name")
            .AddColumn("Version")
            .AddRow("xunit", "2.5.3");

        var lines = Lines(table, 80);

        Assert.Contains("Packages", lines[0]);
    }

    [Fact]
    public void AddRow_ReturnsNewTable_AndOriginalRowCountIsUnchanged()
    {
        var original = new Table { UseUnicode = false }
            .AddColumn("Name")
            .AddRow("xunit");

        var extended = original.AddRow("serilog");

        Assert.Single(original.Rows);
        Assert.Equal(2, extended.Rows.Count);
    }

    [Fact]
    public void AddRow_WithWrongCellCount_ThrowsArgumentException()
    {
        var table = new Table { UseUnicode = false }
            .AddColumn("Name")
            .AddColumn("Version");

        Assert.Throws<ArgumentException>(() => table.AddRow("xunit"));
        Assert.Throws<ArgumentException>(() => table.AddRow("xunit", "2.5.3", "extra"));
    }

    private static string[] Lines(Table table, int width) =>
        string.Concat(table.Render(width).Select(segment => segment.Text))
            .Split([Environment.NewLine, "\n"], StringSplitOptions.None);
}
