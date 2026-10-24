namespace DotnetTuiToolkit;

/// <summary>
/// A single-line animated indicator: one frame glyph followed by an optional message.
/// Each call to <see cref="Advance"/> produces the next frame; push the result to <see cref="ILiveDisplay.Update"/> on every tick.
/// </summary>
public sealed class Spinner : IRenderable
{
    /// <summary>
    /// Initializes a new spinner.
    /// </summary>
    /// <param name="message">Text shown after the frame, or <see langword="null"/> for frame only.</param>
    /// <param name="frames">Animation frames and their interval; <see langword="null"/> uses <see cref="SpinnerFrames.Dots"/>.</param>
    /// <param name="tick">Index of the current animation step. Frames are chosen modulo the frame count.</param>
    /// <exception cref="ArgumentException"><paramref name="frames"/> contains no frames.</exception>
    public Spinner(string? message = null, SpinnerFrames? frames = null, int tick = 0)
    {
        Message = message;
        Frames = frames ?? SpinnerFrames.Dots;
        Tick = tick;

        if (Frames.Frames.Count == 0)
        {
            throw new ArgumentException("At least one frame is required.", nameof(frames));
        }
    }

    /// <summary>
    /// Gets the text shown after the frame, or <see langword="null"/> when there is no message.
    /// </summary>
    public string? Message { get; }

    /// <summary>
    /// Gets the animation frames and the interval between them.
    /// </summary>
    public SpinnerFrames Frames { get; }

    /// <summary>
    /// Gets the current animation step. The displayed frame is <c>Frames.Frames[Tick % Frames.Frames.Count]</c>.
    /// </summary>
    public int Tick { get; }

    /// <summary>
    /// Gets or initializes the style applied to the frame glyph. Defaults to cyan foreground.
    /// The message is always rendered unstyled.
    /// </summary>
    public Style Style { get; init; } = new(ConsoleColor.Cyan);

    /// <summary>
    /// Returns a new spinner one step further along the animation. The original instance is not modified.
    /// </summary>
    /// <returns>A new <see cref="Spinner"/> with <see cref="Tick"/> increased by one.</returns>
    public Spinner Advance() => new(Message, Frames, Tick + 1) { Style = Style };

    /// <inheritdoc />
    public Measurement Measure(int maxWidth)
    {
        var limit = Math.Max(0, maxWidth);
        var width = Math.Min(FrameWidth + MessageWidth, limit);

        return new Measurement(width, width);
    }

    /// <inheritdoc />
    public IEnumerable<Segment> Render(int width)
    {
        if (width <= 0)
        {
            yield break;
        }

        var frame = CurrentFrame.Length > width ? CurrentFrame[..width] : CurrentFrame;
        yield return new Segment(frame, Style);

        var remaining = width - frame.Length;
        if (remaining <= 0)
        {
            yield break;
        }

        var tail = HasMessage ? " " + CleanMessage : string.Empty;
        var fitted = tail.Length > remaining
            ? tail[..remaining]
            : tail + new string(' ', remaining - tail.Length);

        yield return new Segment(fitted);
    }

    private string CleanMessage => TextSanitizer.SingleLine(Message ?? string.Empty);

    private bool HasMessage => CleanMessage.Length > 0;

    private string CurrentFrame
    {
        get
        {
            var count = Frames.Frames.Count;
            return Frames.Frames[((Tick % count) + count) % count];
        }
    }

    private int FrameWidth => Frames.Frames.Max(frame => frame.Length);

    private int MessageWidth => HasMessage ? 1 + CleanMessage.Length : 0;
}

/// <summary>
/// An ordered set of animation frames and the time each frame is shown for.
/// </summary>
/// <param name="Frames">Frames in display order; must contain at least one entry.</param>
/// <param name="Interval">Time each frame stays on screen.</param>
public sealed record SpinnerFrames(IReadOnlyList<string> Frames, TimeSpan Interval)
{
    /// <summary>
    /// Braille dot spinner, 80 ms per frame.
    /// </summary>
    public static SpinnerFrames Dots { get; } = new(["⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏"], TimeSpan.FromMilliseconds(80));

    /// <summary>
    /// Classic rotating line spinner (<c>-</c>, <c>\</c>, <c>|</c>, <c>/</c>), 130 ms per frame.
    /// </summary>
    public static SpinnerFrames Line { get; } = new(["-", "\\", "|", "/"], TimeSpan.FromMilliseconds(130));

    /// <summary>
    /// Pulsing ASCII spinner (<c>.</c>, <c>o</c>, <c>O</c>, <c>o</c>), 200 ms per frame.
    /// Intended for <see cref="TuiOptions.UseUnicode"/> <see langword="false"/> terminals; pass it explicitly from the caller.
    /// </summary>
    public static SpinnerFrames Ascii { get; } = new([".", "o", "O", "o"], TimeSpan.FromMilliseconds(200));
}
