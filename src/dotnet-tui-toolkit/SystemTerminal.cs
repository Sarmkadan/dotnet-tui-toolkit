namespace DotnetTuiToolkit;

/// <summary>
/// <see cref="ITerminal"/> backed by the process's <see cref="System.Console"/>.
/// This is the only type in the library that touches <see cref="System.Console"/> directly.
/// </summary>
public sealed class SystemTerminal : ITerminal
{
    private const int FallbackWidth = 80;
    private const int FallbackHeight = 24;
    private static readonly TimeSpan ResizePollInterval = TimeSpan.FromMilliseconds(500);
    private static readonly string[] AnsiHostVariables = ["WT_SESSION", "COLORTERM", "ANSICON"];

    private readonly object _resizeLock = new();
    private EventHandler<TerminalResizedEventArgs>? _resized;
    private PeriodicTimer? _resizeTimer;
    private CancellationTokenSource? _resizeCts;
    private int _lastWidth;
    private int _lastHeight;

    /// <summary>
    /// Initializes a new instance that reads from and writes to the process's standard streams.
    /// </summary>
    public SystemTerminal()
    {
        SupportsAnsi = DetectAnsiSupport();
    }

    /// <inheritdoc />
    public int Width => ReadWindowSize(() => Console.WindowWidth, FallbackWidth);

    /// <inheritdoc />
    public int Height => ReadWindowSize(() => Console.WindowHeight, FallbackHeight);

    /// <inheritdoc />
    public bool SupportsAnsi { get; }

    /// <inheritdoc />
    public bool IsInteractive => !Console.IsOutputRedirected && !Console.IsInputRedirected;

    /// <inheritdoc />
    public int CursorRow => ReadCursorTop();

    /// <inheritdoc />
    public void Write(IEnumerable<Segment> segments)
    {
        ArgumentNullException.ThrowIfNull(segments);

        var mode = SupportsAnsi ? ColorMode.Standard : ColorMode.None;
        Console.Out.Write(AnsiWriter.Render(segments, mode, Environment.NewLine));
    }

    /// <inheritdoc />
    public void SetCursorPosition(int column, int row) =>
        IgnoreWhenRedirected(() => Console.SetCursorPosition(column, row));

    /// <inheritdoc />
    public void SetCursorVisible(bool visible) =>
        IgnoreWhenRedirected(() => Console.CursorVisible = visible);

    /// <inheritdoc />
    public void Clear() => IgnoreWhenRedirected(Console.Clear);

    /// <inheritdoc />
    public Task<ConsoleKeyInfo> ReadKeyAsync(CancellationToken cancellationToken = default) =>
        ReadKeyCoreAsync(
            () => Console.KeyAvailable,
            () => Console.ReadKey(intercept: true),
            () => Console.IsInputRedirected,
            cancellationToken);

    /// <inheritdoc />
    /// <remarks>
    /// Size changes are detected by polling <see cref="Width"/> and <see cref="Height"/> every 500 ms.
    /// Polling starts with the first subscriber and stops when the last one unsubscribes.
    /// </remarks>
    public event EventHandler<TerminalResizedEventArgs>? Resized
    {
        add
        {
            lock (_resizeLock)
            {
                _resized += value;

                if (_resizeTimer is null)
                {
                    StartResizePolling();
                }
            }
        }

        remove
        {
            lock (_resizeLock)
            {
                _resized -= value;

                if (_resized is null)
                {
                    StopResizePolling();
                }
            }
        }
    }

    /// <summary>
    /// Decides whether the current console is expected to understand ANSI escape sequences.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when output is not redirected and either <c>TERM</c> is set to something other
    /// than <c>dumb</c>, a known ANSI-capable host variable is set, or the OS is Windows 10 or later.
    /// </returns>
    internal static bool DetectAnsiSupport()
    {
        if (Console.IsOutputRedirected)
        {
            return false;
        }

        var term = Environment.GetEnvironmentVariable("TERM");
        if (!string.IsNullOrEmpty(term) && term != "dumb")
        {
            return true;
        }

        if (AnsiHostVariables.Any(name => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name))))
        {
            return true;
        }

        return OperatingSystem.IsWindowsVersionAtLeast(10);
    }

    /// <summary>
    /// Waits until a key is available, then reads it without blocking a thread.
    /// </summary>
    /// <param name="keyAvailable">Reports whether a key can be read without blocking.</param>
    /// <param name="readKey">Reads the next key; called only after <paramref name="keyAvailable"/> returned <see langword="true"/>.</param>
    /// <param name="inputRedirected">Reports whether standard input is redirected, in which case no key can be read.</param>
    /// <param name="cancellationToken">Cancels the wait; checked before the first poll and between polls.</param>
    /// <returns>The key read from the console.</returns>
    /// <exception cref="OperationCanceledException">The token was cancelled before a key arrived.</exception>
    /// <exception cref="InvalidOperationException">Standard input is redirected.</exception>
    internal static async Task<ConsoleKeyInfo> ReadKeyCoreAsync(
        Func<bool> keyAvailable,
        Func<ConsoleKeyInfo> readKey,
        Func<bool> inputRedirected,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (inputRedirected())
        {
            throw new InvalidOperationException("ReadKeyAsync requires an interactive console; input is redirected.");
        }

        while (!keyAvailable())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(15), cancellationToken).ConfigureAwait(false);
        }

        return readKey();
    }

    private static int ReadWindowSize(Func<int> read, int fallback)
    {
        try
        {
            var size = read();
            return size > 0 ? size : fallback;
        }
        catch (IOException)
        {
            return fallback;
        }
        catch (PlatformNotSupportedException)
        {
            return fallback;
        }
    }

    private static int ReadCursorTop()
    {
        try
        {
            return Console.CursorTop;
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException)
        {
            // Redirected output has no cursor; callers only rely on this value for interactive terminals.
            return 0;
        }
    }

    private static void IgnoreWhenRedirected(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException && Console.IsOutputRedirected)
        {
            // Cursor and screen control have no meaning when output goes to a file or pipe.
        }
    }

    private void StartResizePolling()
    {
        _lastWidth = Width;
        _lastHeight = Height;
        _resizeCts = new CancellationTokenSource();
        _resizeTimer = new PeriodicTimer(ResizePollInterval);

        _ = PollResizeAsync(_resizeTimer, _resizeCts.Token);
    }

    private void StopResizePolling()
    {
        _resizeCts?.Cancel();
        _resizeCts?.Dispose();
        _resizeTimer?.Dispose();
        _resizeCts = null;
        _resizeTimer = null;
    }

    private async Task PollResizeAsync(PeriodicTimer timer, CancellationToken cancellationToken)
    {
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                lock (_resizeLock)
                {
                    // A timer replaced by unsubscribe/resubscribe belongs to a stale poll loop.
                    if (!ReferenceEquals(timer, _resizeTimer))
                    {
                        return;
                    }
                }

                RaiseIfResized();
            }
        }
        catch (OperationCanceledException)
        {
            // Polling was stopped by the last unsubscribe.
        }
    }

    private void RaiseIfResized()
    {
        var width = Width;
        var height = Height;
        EventHandler<TerminalResizedEventArgs>? handler;

        lock (_resizeLock)
        {
            if (width == _lastWidth && height == _lastHeight)
            {
                return;
            }

            _lastWidth = width;
            _lastHeight = height;
            handler = _resized;
        }

        DispatchResized(handler, this, new TerminalResizedEventArgs(width, height));
    }

    /// <summary>
    /// Invokes each subscriber in turn. A subscriber that throws is traced and skipped so that
    /// later subscribers still run and the polling loop keeps going.
    /// </summary>
    /// <param name="handler">The multicast delegate to invoke; <c>null</c> means no subscribers.</param>
    /// <param name="sender">The value passed as the sender to every subscriber.</param>
    /// <param name="args">The same event arguments are passed to every subscriber.</param>
    internal static void DispatchResized(EventHandler<TerminalResizedEventArgs>? handler, object sender, TerminalResizedEventArgs args)
    {
        if (handler is null)
        {
            return;
        }

        foreach (var subscriber in handler.GetInvocationList().Cast<EventHandler<TerminalResizedEventArgs>>())
        {
            try
            {
                subscriber(sender, args);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("A Resized subscriber threw {0}; the exception was ignored.", ex.GetType().FullName);
            }
        }
    }
}
