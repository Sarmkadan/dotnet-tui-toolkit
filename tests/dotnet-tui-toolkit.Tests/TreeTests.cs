using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class TreeTests
{
    [Fact]
    public void RootWithThreeChildren_AsciiRendersExactly()
    {
        var root = new TreeNode("root")
            .AddChild("a")
            .AddChild("b")
            .AddChild("c");

        var lines = Lines(new Tree(root) { UseUnicode = false }, 80);

        Assert.Equal(["root", "|-- a", "|-- b", "`-- c"], lines);
    }

    [Fact]
    public void NestedLastChild_UsesBlankContinuation()
    {
        var root = new TreeNode("root")
            .AddChild(new TreeNode("a").AddChild("a1").AddChild("a2"))
            .AddChild(new TreeNode("b").AddChild("b1"));

        var lines = Lines(new Tree(root) { UseUnicode = false }, 80);

        Assert.Equal(
            ["root", "|-- a", "|   |-- a1", "|   `-- a2", "`-- b", "    `-- b1"],
            lines);
    }

    [Fact]
    public void ShowRootFalse_ShiftsChildrenToDepthZero()
    {
        var root = new TreeNode("root")
            .AddChild(new TreeNode("a").AddChild("a1"))
            .AddChild("b");

        var lines = Lines(new Tree(root) { UseUnicode = false, ShowRoot = false }, 80);

        Assert.Equal(["a", "`-- a1", "b"], lines);
    }

    [Fact]
    public void UseUnicodeTrue_DrawsBoxGuides()
    {
        var root = new TreeNode("root")
            .AddChild(new TreeNode("a").AddChild("a1"))
            .AddChild("b");

        var lines = Lines(new Tree(root), 80);

        Assert.Equal(["root", "├── a", "│   └── a1", "└── b"], lines);
    }

    [Fact]
    public void AddChild_ReturnsNewNodeAndLeavesOriginalUnchanged()
    {
        var root = new TreeNode("root");

        var withChild = root.AddChild("a");

        Assert.NotSame(root, withChild);
        Assert.Empty(root.Children);
        Assert.Single(withChild.Children);
        Assert.Equal(["root"], Lines(new Tree(root) { UseUnicode = false }, 80));
    }

    [Fact]
    public void MultiLineLabel_ContinuesGuideOnSubsequentLines()
    {
        var root = new TreeNode("root")
            .AddChild(new TreeNode(new Text("x\ny")).AddChild("b"))
            .AddChild("c");

        var lines = Lines(new Tree(root) { UseUnicode = false }, 20);

        Assert.Equal(["root", "|-- x", "|   y", "|   `-- b", "`-- c"], lines);
    }

    [Fact]
    public void GuideSegments_CarryGuideStyle()
    {
        var style = new Style(ConsoleColor.Red);
        var root = new TreeNode("root").AddChild("a");

        var segments = new Tree(root) { GuideStyle = style }.Render(80).ToList();

        Assert.Equal("└── ", segments[2].Text);
        Assert.Equal(style, segments[2].Style);
        Assert.Null(segments[3].Style);
    }

    [Fact]
    public void Measure_ReturnsDeepestGuideMinimumAndWidestLabel()
    {
        var root = new TreeNode("root").AddChild("alpha");

        var measurement = new Tree(root).Measure(80);

        // Min: 4 * deepest depth (1) + 1. Preferred: child at indent 4 + "alpha" (5).
        Assert.Equal(new Measurement(Min: 5, Preferred: 9), measurement);
    }

    private static string[] Lines(Tree tree, int width) =>
        AnsiWriter.Render(tree.Render(width), ColorMode.None, "\n")
            .Split('\n')
            .Select(line => line.TrimEnd())
            .ToArray();
}
