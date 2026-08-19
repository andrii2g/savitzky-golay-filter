using SavitzkyGolay.Core.Configuration;

namespace SavitzkyGolay.Tests.Configuration;

public sealed class OptionValidatorTests
{
    [Fact]
    public void ValidOptionsAreAccepted()
    {
        OptionValidator.Validate(CreateOptions());
    }

    [Theory]
    [InlineData(2)]
    [InlineData(10)]
    [InlineData(102)]
    public void InvalidWindowIsRejected(int window)
    {
        var options = CreateOptions() with { Filter = CreateOptions().Filter with { WindowLength = window } };

        var error = Assert.Throws<ArgumentOutOfRangeException>(() => OptionValidator.Validate(options));

        Assert.Contains("window length", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DerivativeWithDegreeZeroIsRejected()
    {
        var options = CreateOptions() with
        {
            Filter = new FilterOptions(5, 0, BoundaryMode.Shrink, true),
        };

        var error = Assert.Throws<ArgumentException>(() => OptionValidator.Validate(options));

        Assert.Contains("requires polynomial degree", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidSampleIntervalIsRejected(double sampleInterval)
    {
        var options = CreateOptions() with
        {
            Signal = CreateOptions().Signal with { SampleInterval = sampleInterval },
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => OptionValidator.Validate(options));
    }

    [Fact]
    public void SampleCountSmallerThanWindowIsRejected()
    {
        var options = CreateOptions() with
        {
            Signal = CreateOptions().Signal with { SampleCount = 5 },
            Filter = CreateOptions().Filter with { WindowLength = 7 },
        };

        var error = Assert.Throws<ArgumentException>(() => OptionValidator.Validate(options));

        Assert.Contains("sample count", error.Message, StringComparison.Ordinal);
    }

    private static ExperimentOptions CreateOptions() => new(
        new SignalOptions(SignalKind.NarrowPeak, 101, 0.01, 0.12, 42),
        new FilterOptions(11, 3, BoundaryMode.Shrink, true),
        new RuntimeOptions(1, 15));
}
