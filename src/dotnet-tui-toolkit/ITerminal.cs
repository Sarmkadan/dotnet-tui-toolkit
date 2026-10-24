namespace DotnetTuiToolkit;

/// <summary>
/// Abstraction over the physical terminal: output, cursor control and input.
/// Implementations wrap <see cref="System.Console"/> or a test double.
/// </summary>
public interface ITerminal
{
    /// <summary>
    /// Gets the current terminal width in columns.
    /// </summary>
    int Width { get; }

    /// <summary>
    /// Gets the current terminal height in rows.
    /// </summary>
    int Height { get; }

    /// <summary>
    /// Gets a value indicating whether the terminal supports ANSI escape sequences.
    /// </summary>
    bool SupportsAnsi { get; }

    /// <summary>
    /// Gets a value indicating whether the terminal is interactive (a TTY rather than a redirected stream).
    /// </summary>
    bool IsInteractive { get; }

    /// <summary>
    /// Gets the zero-based row the cursor is currently on. Only meaningful when <see cref="IsInteractive"/> is <see langword="true"/>.
    /// </summary>
    int CursorRow { get; }

    /// <summary>
    /// Writes styled segments to the terminal at the current cursor position.
    /// </summary>
    /// <param name="segments">Segments to write.</param>
    void Write(IEnumerable<Segment> segments);

    /// <summary>
    /// Moves the cursor to the given zero-based position.
    /// </summary>
    /// <param name="column">Zero-based column.</param>
    /// <param name="row">Zero-based row.</param>
    void SetCursorPosition(int column, int row);

    /// <summary>
    /// Shows or hides the cursor.
    /// </summary>
    /// <param name="visible"><see langword="true"/> to show the cursor.</param>
    void SetCursorVisible(bool visible);

    /// <summary>
    /// Clears the visible screen.
    /// </summary>
    void Clear();

    /// <summary>
    /// Waits for and returns the next key press.
    /// </summary>
    /// <param name="cancellationToken">Token that aborts the wait.</param>
    /// <returns>The key that was pressed.</returns>
    Task<ConsoleKeyInfo> ReadKeyAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Raised when the terminal is resized.
    /// </summary>
    event EventHandler<TerminalResizedEventArgs>? Resized;
}

/// <summary>
/// Arguments for <see cref="ITerminal.Resized"/>.
/// </summary>
/// <param name="Width">New width in columns.</param>
/// <param name="Height">New height in rows.</param>
public sealed class TerminalResizedEventArgs(int Width, int Height) : EventArgs
{
    /// <summary>
    /// Gets the new width in columns.
    /// </summary>
    public int Width { get; } = Width;

    /// <summary>
    /// Gets the new height in rows.
    /// </summary>
    public int Height { get; } = Height;
}
