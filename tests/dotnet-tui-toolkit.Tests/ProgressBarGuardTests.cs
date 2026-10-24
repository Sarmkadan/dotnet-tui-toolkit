using DotnetTuiToolkit;

namespace DotnetTuiToolkit.Tests;

public sealed class ProgressBarGuardTests
{
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-1)]
    public void Constructor_ThrowsForInvalidTotal(double total)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new ProgressBar(total));

        Assert.Equal("total", ex.ParamName);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Constructor_ThrowsForNonFiniteValue(double value)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new ProgressBar(total: 100, value: value));

        Assert.Equal("value", ex.ParamName);
    }

    [Fact]
    public void Constructor_ClampsFiniteValueAboveTotalInsteadOfThrowing()
    {
        var bar = new ProgressBar(total: 100, value: 150);

        Assert.Equal(100, bar.Value);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void WithValue_ThrowsForNonFiniteValue(double value)
    {
        var bar = new ProgressBar(total: 100);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => bar.WithValue(value));

        Assert.Equal("value", ex.ParamName);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    public void Total_InitSetter_ThrowsForInvalidTotal(double total)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new ProgressBar(total: 10) { Total = total });

        Assert.Equal("Total", ex.ParamName);
    }

    [Fact]
    public void Label_ThrowsWhenContainingLineBreak()
    {
        var ex = Assert.Throws<ArgumentException>(() => new ProgressBar(total: 100) { Label = "a\nb" });

        Assert.Equal("Label", ex.ParamName);
        Assert.Contains("U+000A", ex.Message);
    }

    [Fact]
    public void Label_ThrowsWhenContainingOtherControlCharacter()
    {
        var ex = Assert.Throws<ArgumentException>(() => new ProgressBar(total: 100) { Label = "a\tb" });

        Assert.Equal("Label", ex.ParamName);
        Assert.Contains("U+0009", ex.Message);
    }

    [Fact]
    public void Label_AcceptsNull()
    {
        var bar = new ProgressBar(total: 100) { Label = null };

        Assert.Null(bar.Label);
    }

    [Fact]
    public void CompletedStyle_ThrowsWhenNull()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ProgressBar(total: 100) { CompletedStyle = null! });

        Assert.Equal("CompletedStyle", ex.ParamName);
    }

    [Fact]
    public void RemainingStyle_ThrowsWhenNull()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ProgressBar(total: 100) { RemainingStyle = null! });

        Assert.Equal("RemainingStyle", ex.ParamName);
    }

    [Fact]
    public void Render_ThrowsForNegativeWidthWithoutEnumerating()
    {
        var bar = new ProgressBar(total: 100);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => bar.Render(-1));

        Assert.Equal("width", ex.ParamName);
    }

    [Fact]
    public void Render_ReturnsEmptyForZeroWidth()
    {
        var bar = new ProgressBar(total: 100, value: 50);

        Assert.Empty(bar.Render(0));
    }

    [Fact]
    public void Measure_ThrowsForNegativeMaxWidth()
    {
        var bar = new ProgressBar(total: 100);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => bar.Measure(-1));

        Assert.Equal("maxWidth", ex.ParamName);
    }
}
