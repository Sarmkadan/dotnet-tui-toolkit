namespace DotnetTuiToolkit;

/// <summary>
/// A hierarchy of labelled nodes drawn with guide lines that connect each node to its parent and siblings.
/// </summary>
/// <remarks>
/// Trees are immutable: <see cref="TreeNode.AddChild(TreeNode)"/> returns a new node, so build the hierarchy
/// bottom-up or reassign the root after each change. Each level of nesting adds four columns of guides, so the
/// label of a node at depth <c>d</c> starts at column <c>4 * d</c>.
/// </remarks>
public sealed class Tree : IRenderable
{
    private const int GuideWidth = 4;

    /// <summary>
    /// Initializes a new tree rooted at <paramref name="root"/>.
    /// </summary>
    /// <param name="root">Node at the top of the hierarchy.</param>
    /// <exception cref="ArgumentNullException"><paramref name="root"/> is <see langword="null"/>.</exception>
    public Tree(TreeNode root)
    {
        ArgumentNullException.ThrowIfNull(root);

        Root = root;
    }

    /// <summary>
    /// Gets the node at the top of the hierarchy.
    /// </summary>
    public TreeNode Root { get; }

    /// <summary>
    /// Gets or initializes a value indicating whether Unicode box-drawing characters are used for guides. When
    /// <see langword="false"/>, the tree uses <c>|</c>, <c>-</c> and <c>`</c>. Defaults to <see langword="true"/>.
    /// </summary>
    public bool UseUnicode { get; init; } = true;

    /// <summary>
    /// Gets or initializes the style applied to guide characters, or <see langword="null"/> for the default style.
    /// Defaults to dark gray foreground.
    /// </summary>
    public Style? GuideStyle { get; init; } = new(ConsoleColor.DarkGray);

    /// <summary>
    /// Gets or initializes a value indicating whether the root node is drawn. When <see langword="false"/>, the
    /// root's children are drawn starting at depth 0. Defaults to <see langword="true"/>.
    /// </summary>
    public bool ShowRoot { get; init; } = true;

    /// <inheritdoc />
    public Measurement Measure(int maxWidth)
    {
        var rows = Flatten().ToArray();
        if (rows.Length == 0)
        {
            return new Measurement(0, 0);
        }

        var limit = Math.Max(0, maxWidth);
        var minimum = GuideWidth * rows.Max(row => row.Depth) + 1;
        var natural = rows.Max(row =>
            GuideWidth * row.Depth + row.Node.Label.Measure(Math.Max(0, limit - GuideWidth * row.Depth)).Preferred);

        return new Measurement(minimum, Math.Max(minimum, Math.Min(natural, limit)));
    }

    /// <inheritdoc />
    public IEnumerable<Segment> Render(int width)
    {
        if (width <= 0)
        {
            yield break;
        }

        var rows = Flatten().ToArray();
        for (var i = 0; i < rows.Length; i++)
        {
            if (i > 0)
            {
                yield return Segment.LineBreak;
            }

            var row = rows[i];
            var indent = GuideWidth * row.Depth;

            if (row.Prefix.Length > 0)
            {
                yield return Guide(row.Prefix, width);
            }

            var labelWidth = Math.Max(0, width - indent);
            foreach (var segment in row.Node.Label.Render(labelWidth))
            {
                if (!segment.IsLineBreak)
                {
                    yield return segment;
                    continue;
                }

                yield return Segment.LineBreak;
                if (row.Continuation.Length > 0)
                {
                    yield return Guide(row.Continuation, width);
                }
            }
        }
    }

    private Segment Guide(string text, int width) =>
        new(text[..Math.Min(text.Length, width)], GuideStyle);

    private IEnumerable<TreeRow> Flatten()
    {
        var guides = UseUnicode ? Guides.Unicode : Guides.Ascii;

        if (ShowRoot)
        {
            yield return new TreeRow(Root, 0, string.Empty, string.Empty);
        }

        foreach (var row in Visit(Root.Children, ShowRoot ? 1 : 0, string.Empty, guides))
        {
            yield return row;
        }
    }

    private static IEnumerable<TreeRow> Visit(IReadOnlyList<TreeNode> nodes, int depth, string ancestors, Guides guides)
    {
        for (var i = 0; i < nodes.Count; i++)
        {
            var isLast = i == nodes.Count - 1;

            // Depth 0 nodes have no guide of their own, so they never contribute a column to their descendants.
            var prefix = depth == 0 ? string.Empty : ancestors + (isLast ? guides.Last : guides.Middle);
            var childAncestors = depth == 0 ? string.Empty : ancestors + (isLast ? guides.Blank : guides.Vertical);

            yield return new TreeRow(nodes[i], depth, prefix, childAncestors);

            foreach (var row in Visit(nodes[i].Children, depth + 1, childAncestors, guides))
            {
                yield return row;
            }
        }
    }

    private readonly record struct TreeRow(TreeNode Node, int Depth, string Prefix, string Continuation);

    private sealed record Guides(string Middle, string Last, string Vertical, string Blank)
    {
        public static Guides Unicode { get; } = new("├── ", "└── ", "│   ", "    ");

        public static Guides Ascii { get; } = new("|-- ", "`-- ", "|   ", "    ");
    }
}

/// <summary>
/// A node in a <see cref="Tree"/>: a label plus an ordered list of children. Nodes are immutable.
/// </summary>
public sealed class TreeNode
{
    /// <summary>
    /// Initializes a new node with no children.
    /// </summary>
    /// <param name="label">Content displayed for this node.</param>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> is <see langword="null"/>.</exception>
    public TreeNode(IRenderable label)
        : this(label, [])
    {
    }

    /// <summary>
    /// Initializes a new node with no children whose label is plain text.
    /// </summary>
    /// <param name="label">Text displayed for this node.</param>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> is <see langword="null"/>.</exception>
    public TreeNode(string label)
        : this(new Text(label))
    {
    }

    private TreeNode(IRenderable label, IReadOnlyList<TreeNode> children)
    {
        ArgumentNullException.ThrowIfNull(label);

        Label = label;
        Children = children;
    }

    /// <summary>
    /// Gets the content displayed for this node.
    /// </summary>
    public IRenderable Label { get; }

    /// <summary>
    /// Gets the children of this node in display order.
    /// </summary>
    public IReadOnlyList<TreeNode> Children { get; }

    /// <summary>
    /// Returns a new node with <paramref name="child"/> appended to the children of this node.
    /// </summary>
    /// <param name="child">Child node to append.</param>
    /// <returns>The new node; this instance is unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="child"/> is <see langword="null"/>.</exception>
    public TreeNode AddChild(TreeNode child)
    {
        ArgumentNullException.ThrowIfNull(child);

        return new TreeNode(Label, [.. Children, child]);
    }

    /// <summary>
    /// Returns a new node with a plain-text child appended to the children of this node.
    /// </summary>
    /// <param name="label">Text of the child node to append.</param>
    /// <returns>The new node; this instance is unchanged.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> is <see langword="null"/>.</exception>
    public TreeNode AddChild(string label)
    {
        ArgumentNullException.ThrowIfNull(label);

        return AddChild(new TreeNode(label));
    }
}
