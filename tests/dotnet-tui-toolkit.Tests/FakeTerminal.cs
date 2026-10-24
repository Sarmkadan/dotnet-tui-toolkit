namespace DotnetTuiToolkit.Tests;

/// <summary>
/// In-memory <see cref="ITerminal"/> that records output and cursor calls instead of touching the console.
/// Input is scripted through <see cref="Keys"/>, and resizing is simulated with <see cref="Resize"/>.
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
    public int Width { get; set; }

    /// <inheritdoc />
    public int Height { get; set; }

    /// <inheritdoc />
    public bool SupportsAnsi { get; set; }

    /// <inheritdoc />
    public bool IsInteractive { get; set; }

    /// <inheritdoc />
    public int CursorRow { get; set; }

    /// <summary>
    /// Gets every segment written through <see cref="Write"/>, in order.
    /// </summary>
    public List<Segment> Written { get; } = [];

    /// <summary>
    /// Gets the written text with line breaks rendered as <c>\n</c>, in order.
    /// </summary>
    public string Output => string.Concat(Written.Select(segment => segment.Text));

    /// <summary>
    /// Gets every position passed to <see cref="SetCursorPosition"/>, in order.
    /// </summary>
    public List<(int Column, int Row)> CursorMoves { get; } = [];

    /// <summary>
    /// Gets every visibility value passed to <see cref="SetCursorVisible"/>, in order.
    /// </summary>
    public List<bool> CursorVisibility { get; } = [];

    /// <summary>
    /// Gets the number of times <see cref="Clear"/> was called.
    /// </summary>
    public int ClearCount { get; private set; }

    /// <summary>
    /// Gets the scripted key presses returned by <see cref="ReadKeyAsync"/>, first in first out.
    /// </summary>
    public Queue<ConsoleKeyInfo> Keys { get; } = new();

    /// <summary>
    /// Gets the same list as <see cref="Written"/>. Kept for existing tests.
    /// </summary>
    public List<Segment> Segments => Written;

    /// <summary>
    /// Gets the same list as <see cref="CursorMoves"/>. Kept for existing tests.
    /// </summary>
    public List<(int Column, int Row)> CursorPositions => CursorMoves;

    /// <inheritdoc />
    public event EventHandler<TerminalResizedEventArgs>? Resized;

    /// <inheritdoc />
    public void Write(IEnumerable<Segment> segments) => Written.AddRange(segments);

    /// <inheritdoc />
    public void SetCursorPosition(int column, int row)
    {
        CursorMoves.Add((column, row));
        CursorRow = row;
    }

    /// <inheritdoc />
    public void SetCursorVisible(bool visible) => CursorVisibility.Add(visible);

    /// <inheritdoc />
    public void Clear() => ClearCount++;

    /// <summary>
    /// Returns the next scripted key. When no key is queued, the returned task never completes on its own
    /// and faults with <see cref="OperationCanceledException"/> once <paramref name="cancellationToken"/> is cancelled.
    /// </summary>
    /// <param name="cancellationToken">Token that aborts the wait.</param>
    /// <returns>The dequeued key, or a task waiting for cancellation.</returns>
    public Task<ConsoleKeyInfo> ReadKeyAsync(CancellationToken cancellationToken = default)
    {
        if (Keys.TryDequeue(out var key))
        {
            return Task.FromResult(key);
        }

        var completion = new TaskCompletionSource<ConsoleKeyInfo>(TaskCreationOptions.RunContinuationsAsynchronously);
        cancellationToken.Register(() => completion.TrySetException(new OperationCanceledException(cancellationToken)));

        return completion.Task;
    }

    /// <summary>
    /// Simulates a terminal resize: updates <see cref="Width"/> and <see cref="Height"/>, then raises <see cref="Resized"/>.
    /// </summary>
    /// <param name="width">New width in columns.</param>
    /// <param name="height">New height in rows.</param>
    public void Resize(int width, int height)
    {
        Width = width;
        Height = height;
        Resized?.Invoke(this, new TerminalResizedEventArgs(width, height));
    }
}
