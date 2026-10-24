using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class SpinnerTests
{
    [Fact]
    public void Frame_CyclesModuloFrameCount()
    {
        var frames = Enumerable.Range(0, 6)
            .Select(tick => Text(new Spinner(frames: SpinnerFrames.Line, tick: tick), 1))
            .ToArray();

        Assert.Equal(["-", "\\", "|", "/", "-", "\\"], frames);
    }

    [Fact]
    public void Frame_NegativeTick_StillSelectsAValidFrame()
    {
        var spinner = new Spinner(frames: SpinnerFrames.Line, tick: -1);

        Assert.Equal("/", Text(spinner, 1));
    }

    [Fact]
    public void Advance_ReturnsNewInstanceAndLeavesOriginalUnchanged()
    {
        var original = new Spinner("Working", SpinnerFrames.Ascii, tick: 2);

        var next = original.Advance();

        Assert.NotSame(original, next);
        Assert.Equal(2, original.Tick);
        Assert.Equal(3, next.Tick);
        Assert.Equal("Working", next.Message);
        Assert.Same(SpinnerFrames.Ascii, next.Frames);
    }

    [Fact]
    public void Advance_PreservesStyle()
    {
        var original = new Spinner("Working") { Style = new(ConsoleColor.Yellow) };

        Assert.Equal(new Style(ConsoleColor.Yellow), original.Advance().Style);
    }

    [Fact]
    public void Defaults_UseDotsFramesAndCyanStyle()
    {
        var spinner = new Spinner();

        Assert.Same(SpinnerFrames.Dots, spinner.Frames);
        Assert.Equal(0, spinner.Tick);
        Assert.Null(spinner.Message);
        Assert.Equal(new Style(ConsoleColor.Cyan), spinner.Style);
    }

    [Fact]
    public void Render_WithMessage_PadsToExactWidth()
    {
        var spinner = new Spinner("Build", SpinnerFrames.Line);

        var text = Text(spinner, 12);

        Assert.Equal("- Build     ", text);
        Assert.Equal(12, text.Length);
    }

    [Fact]
    public void Render_WithoutMessage_PadsFrameToExactWidth()
    {
        var spinner = new Spinner(frames: SpinnerFrames.Line);

        Assert.Equal("-    ", Text(spinner, 5));
    }

    [Fact]
    public void Render_LongMessage_TruncatesToWidth()
    {
        var spinner = new Spinner("Downloading dependencies", SpinnerFrames.Line);

        var text = Text(spinner, 10);

        Assert.Equal("- Download", text);
        Assert.Equal(10, text.Length);
    }

    [Fact]
    public void Render_FrameIsStyledAndMessageIsNot()
    {
        var spinner = new Spinner("Build", SpinnerFrames.Line);

        var segments = spinner.Render(10).ToArray();

        Assert.Equal(new Style(ConsoleColor.Cyan), segments[0].Style);
        Assert.Equal("-", segments[0].Text);
        Assert.Null(segments[1].Style);
    }

    [Fact]
    public void Render_ZeroWidth_ProducesNoSegments()
    {
        var spinner = new Spinner("Build", SpinnerFrames.Line);

        Assert.Empty(spinner.Render(0));
    }

    [Fact]
    public void Render_WidthOfOne_ShowsOnlyFrame()
    {
        var spinner = new Spinner("Build", SpinnerFrames.Line, tick: 1);

        Assert.Equal("\\", Text(spinner, 1));
    }

    [Fact]
    public void Measure_WithMessage_IsFramePlusSpaceAndMessage()
    {
        var spinner = new Spinner("Build", SpinnerFrames.Line);

        Assert.Equal(new Measurement(7, 7), spinner.Measure(80));
    }

    [Fact]
    public void Measure_WithoutMessage_IsFrameWidth()
    {
        var spinner = new Spinner(frames: SpinnerFrames.Line);

        Assert.Equal(new Measurement(1, 1), spinner.Measure(80));
    }

    [Fact]
    public void Measure_CapsAtMaxWidth()
    {
        var spinner = new Spinner("Downloading dependencies", SpinnerFrames.Line);

        Assert.Equal(new Measurement(10, 10), spinner.Measure(10));
    }

    [Fact]
    public void Constructor_RejectsEmptyFrameList()
    {
        var empty = new SpinnerFrames([], TimeSpan.FromMilliseconds(100));

        Assert.Throws<ArgumentException>(() => new Spinner(frames: empty));
    }

    private static string Text(IRenderable renderable, int width) =>
        string.Concat(renderable.Render(width).Select(segment => segment.Text));
}
