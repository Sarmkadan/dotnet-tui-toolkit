namespace DotnetTuiToolkit;

/// <summary>
/// Convenience methods for wrapping any <see cref="IRenderable"/> in common layout widgets.
/// </summary>
public static class RenderableExtensions
{
    /// <summary>
    /// Wraps <paramref name="content"/> in a <see cref="Padder"/> with the same space on every side.
    /// </summary>
    /// <param name="content">Component to pad.</param>
    /// <param name="all">Number of columns or rows on each side.</param>
    /// <returns>A padder around <paramref name="content"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="all"/> is negative.</exception>
    public static Padder Pad(this IRenderable content, int all) => new(content, Padding.Uniform(all));

    /// <summary>
    /// Wraps <paramref name="content"/> in a <see cref="Padder"/> with the given space on each side.
    /// </summary>
    /// <param name="content">Component to pad.</param>
    /// <param name="padding">Blank space to add on each side.</param>
    /// <returns>A padder around <paramref name="content"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    public static Padder Pad(this IRenderable content, Padding padding) => new(content, padding);
}
