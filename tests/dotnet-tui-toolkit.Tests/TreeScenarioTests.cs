using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

/// <summary>
/// Scenario-level checks for <see cref="Tree"/> and <see cref="TreeNode"/>: realistic hierarchies in ASCII and
/// Unicode, deep nesting, root visibility, guide styling, and immutability of node construction.
/// </summary>
public sealed class TreeScenarioTests
{
    private const string GuideGlyphs = "│├└─|`";

    [Fact]
    public void DirectoryListing_Ascii_RendersExactLines()
    {
        var tree = new Tree(BuildSourceTree()) { UseUnicode = false };

        var lines = Lines(tree, 80);

        Assert.Equal(
            [
                "src",
                "|-- Program.cs",
                "|-- Models",
                "|   |-- User.cs",
                "|   `-- Order.cs",
                "`-- README.md",
            ],
            lines);
    }

    [Fact]
    public void DirectoryListing_Unicode_UsesBoxGuidesForBranchesAndLastChild()
    {
        var tree = new Tree(BuildSourceTree());

        var lines = Lines(tree, 80);

        Assert.Equal("src", lines[0]);
        Assert.StartsWith("├── ", lines[1]);
        Assert.StartsWith("├── ", lines[2]);
        Assert.StartsWith("│   ├── ", lines[3]);
        Assert.StartsWith("│   └── ", lines[4]);
        Assert.StartsWith("└── ", lines[5]);
        Assert.Equal(["src", "├── Program.cs", "├── Models", "│   ├── User.cs", "│   └── Order.cs", "└── README.md"], lines);
    }

    [Fact]
    public void DeepChainOfSingleChildren_LastLineIndentsWithBlankContinuations()
    {
        // Each level holds exactly one child: root -> c1 -> c2 -> c3 -> c4 -> c5, built bottom-up.
        var c4 = new TreeNode("c4").AddChild("c5");
        var c3 = new TreeNode("c3").AddChild(c4);
        var c2 = new TreeNode("c2").AddChild(c3);
        var c1 = new TreeNode("c1").AddChild(c2);
        var root = new TreeNode("root").AddChild(c1);

        var lines = Lines(new Tree(root) { UseUnicode = false }, 80);

        Assert.Equal(6, lines.Length);
        Assert.Equal(new string(' ', 4 * 4) + "`-- c5", lines[^1]);
        Assert.Equal(["root", "`-- c1", "    `-- c2", "        `-- c3", "            `-- c4", "                `-- c5"], lines);
    }

    [Fact]
    public void ShowRootFalse_DrawsChildrenFromDepthZero()
    {
        var tree = new Tree(BuildSourceTree()) { UseUnicode = false, ShowRoot = false };

        var lines = Lines(tree, 80);

        // Depth-0 nodes carry no guide of their own, matching TreeTests.ShowRootFalse_ShiftsChildrenToDepthZero.
        Assert.Equal(
            [
                "Program.cs",
                "Models",
                "|-- User.cs",
                "`-- Order.cs",
                "README.md",
            ],
            lines);
    }

    [Fact]
    public void GuideSegments_CarryGuideStyle_AndLabelSegmentsDoNot()
    {
        var guideStyle = new Style(ConsoleColor.Red);
        var tree = new Tree(BuildSourceTree()) { GuideStyle = guideStyle };

        var segments = tree.Render(80).Where(segment => !segment.IsLineBreak).ToArray();

        var guides = segments.Where(segment => segment.Text.Any(GuideGlyphs.Contains)).ToArray();
        var labels = segments.Where(segment => !segment.Text.Any(GuideGlyphs.Contains)).ToArray();

        Assert.NotEmpty(guides);
        Assert.NotEmpty(labels);
        Assert.All(guides, guide => Assert.Equal(guideStyle, guide.Style));
        Assert.All(labels, label => Assert.NotEqual(guideStyle, label.Style));
    }

    [Fact]
    public void RootWithNoChildren_RendersExactlyOneLine()
    {
        var tree = new Tree(new TreeNode("solo"));

        var lines = Lines(tree, 80);

        Assert.Equal(["solo"], lines);
    }

    [Fact]
    public void AddChild_ReturnsNewNodeAndLeavesOriginalChildrenUnchanged()
    {
        var original = new TreeNode("src");

        var first = original.AddChild("Program.cs");
        var second = first.AddChild(new TreeNode("Models"));

        Assert.NotSame(original, first);
        Assert.NotSame(first, second);
        Assert.Empty(original.Children);
        Assert.Single(first.Children);
        Assert.Collection(second.Children, _ => { }, _ => { });
        Assert.Equal(["src"], Lines(new Tree(original) { UseUnicode = false }, 80));
    }

    /// <summary>
    /// Builds the directory fixture shared by the listing scenarios: <c>src</c> with two files, a <c>Models</c>
    /// folder holding two files, and a trailing <c>README.md</c>.
    /// </summary>
    private static TreeNode BuildSourceTree()
    {
        var models = new TreeNode("Models")
            .AddChild("User.cs")
            .AddChild("Order.cs");

        return new TreeNode("src")
            .AddChild("Program.cs")
            .AddChild(models)
            .AddChild("README.md");
    }

    private static string[] Lines(Tree tree, int width) =>
        string.Concat(tree.Render(width).Select(segment => segment.Text))
            .Split([Environment.NewLine, "\n"], StringSplitOptions.None)
            .Select(line => line.TrimEnd())
            .ToArray();
}
