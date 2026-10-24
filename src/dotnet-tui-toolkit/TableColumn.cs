namespace DotnetTuiToolkit;

/// <summary>
/// Describes one column of a <see cref="Table"/>.
/// </summary>
/// <param name="Header">Text shown in the header row.</param>
/// <param name="Alignment">Horizontal alignment of the header and every cell in the column.</param>
/// <param name="Width">Fixed width in columns (at least 1), or <see langword="null"/> to size the column to its content.</param>
/// <param name="HeaderStyle">Style applied to the header cell, or <see langword="null"/> for the default style.</param>
public sealed record TableColumn(string Header, Justify Alignment = Justify.Left, int? Width = null, Style? HeaderStyle = null);
