namespace DotnetTuiToolkit;

/// <summary>
/// A region of the terminal that is redrawn in place as its content changes,
/// used for progress bars, spinners and any continuously updating widget.
/// </summary>
public interface ILiveDisplay : IAsyncDisposable
{
    /// <summary>
    /// Replaces the content shown in the live region. The redraw is scheduled according to
    /// <see cref="TuiOptions.RefreshRate"/> rather than performed synchronously.
    /// </summary>
    /// <param name="content">Component to show.</param>
    void Update(IRenderable content);

    /// <summary>
    /// Forces an immediate redraw regardless of the refresh rate.
    /// </summary>
    /// <param name="cancellationToken">Token that aborts the redraw.</param>
    Task RefreshAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops updating and leaves the final frame on screen. Called implicitly by <see cref="IAsyncDisposable.DisposeAsync"/>.
    /// </summary>
    /// <param name="cancellationToken">Token that aborts the stop.</param>
    Task StopAsync(CancellationToken cancellationToken = default);
}
