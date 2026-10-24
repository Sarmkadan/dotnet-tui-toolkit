namespace DotnetTuiToolkit.Tests;

/// <summary>
/// In-memory <see cref="ITerminal"/> that records written segments instead of touching the console.
/// </summary>
public sealed class FakeTerminal : ITerminal
{
    /// <summary>
    /// Creates a fake terminal with the given dimensions.
    /// </summary>
    /// <param name="width">Reported width in columns.</param>
    /// <param name="height">Reported height in rows.</param>
    public FakeTerminal(int width = 80, int height = 24)
    {
        Width = width;
        Height = height;
    }

    /// <inheritdoc />
    public int Width { get; }

    /// <inheritdoc />
    public int Height { get; }

    /// <inheritdoc />
    public bool SupportsAnsi { get; set; }

    /// <inheritdoc />
    public bool IsInteractive { get; set; }

    /// <inheritdoc />
    public int CursorRow { get; set; }

    /// <summary>
    /// Gets every segment written through <see cref="Write"/>, in order.
    /// </summary>
    public List<Segment> Segments { get; } = [];

    /// <summary>
    /// Gets every position passed to <see cref="SetCursorPosition"/>, in order.
    /// </summary>
    public List<(int Column, int Row)> CursorPositions { get; } = [];

    /// <summary>
    /// Gets every visibility value passed to <see cref="SetCursorVisible"/>, in order.
    /// </summary>
    public List<bool> CursorVisibility { get; } = [];

    /// <inheritdoc />
    public void Write(IEnumerable<Segment> segments) => Segments.AddRange(segments);

    /// <inheritdoc />
    public void SetCursorPosition(int column, int row)
    {
        CursorPositions.Add((column, row));
        CursorRow = row;
    }

    /// <inheritdoc />
    public void SetCursorVisible(bool visible) => CursorVisibility.Add(visible);

    /// <inheritdoc />
    public void Clear()
    {
    }

    /// <inheritdoc />
    public Task<ConsoleKeyInfo> ReadKeyAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new ConsoleKeyInfo('\0', ConsoleKey.NoName, false, false, false));

    /// <inheritdoc />
    public event EventHandler<TerminalResizedEventArgs>? Resized
    {
        add
        {
        }

        remove
        {
        }
    }
}
