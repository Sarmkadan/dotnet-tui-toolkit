namespace DotnetTuiToolkit;

/// <summary>
/// How a <see cref="Text"/> widget handles lines that are wider than the available width.
/// </summary>
public enum TextOverflow
{
    /// <summary>Break lines at spaces; words longer than the width are split across lines.</summary>
    Wrap,

    /// <summary>Cut each line at the available width.</summary>
    Truncate,

    /// <summary>Cut each line and mark the cut with an ellipsis.</summary>
    Ellipsis,
}

/// <summary>
/// Horizontal alignment of each rendered line of a <see cref="Text"/> widget.
/// </summary>
public enum Justify
{
    /// <summary>Align to the left edge.</summary>
    Left,

    /// <summary>Center within the available width.</summary>
    Center,

    /// <summary>Align to the right edge.</summary>
    Right,
}
