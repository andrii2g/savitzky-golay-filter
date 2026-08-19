using SavitzkyGolay.Core.Analysis;
using SavitzkyGolay.Core.Configuration;
using SavitzkyGolay.Core.Filtering;
using SavitzkyGolay.Core.Signals;

namespace SavitzkyGolay.Tests.Analysis;

public sealed class MetricsCalculatorTests
{
    [Fact]
    public void RmseMatchesHandCalculatedVector()
    {
        var actual = MetricsCalculator.Rmse([1, 2, 3], [1, 4, 3]);

        Assert.Equal(2 / Math.Sqrt(3), actual, 12);
    }

    [Fact]
    public void ValidMetricsUseAlignedTruthSlice()
    {
        var signal = new SignalGenerator().Generate(new SignalOptions(SignalKind.Ramp, 9, 1, 0, 42));
        var filtered = new SavitzkyGolayFilter(new SavitzkyGolayKernelFactory())
            .Apply(signal.Noisy, signal.Time, 5, 2, 0, 1, BoundaryMode.Valid);

        var metrics = MetricsCalculator.Calculate(signal, filtered);

        Assert.True(metrics.RawRmse < 1e-15);
        Assert.True(metrics.FilteredRmse < 1e-12);
        Assert.Null(metrics.PeakHeightAbsoluteError);
    }

    [Fact]
    public void BothZeroUsesDefinedFinitePolicy()
    {
        var signal = new SignalGenerator().Generate(new SignalOptions(SignalKind.Ramp, 9, 1, 0, 42));
        var filtered = new FilteredTrace(
            "identity",
            signal.Time.ToArray(),
            signal.Clean.ToArray(),
            0,
            []);

        var metrics = MetricsCalculator.Calculate(signal, filtered);

        Assert.Equal(1, metrics.ErrorReductionRatio);
        Assert.Equal(0, metrics.ErrorReductionDecibels);
        Assert.Equal("both-zero", metrics.ErrorReductionStatus);
    }

    [Fact]
    public void PerfectReconstructionUsesNullRatioAndStatus()
    {
        var signal = new SignalGenerator().Generate(new SignalOptions(SignalKind.Ramp, 9, 1, 0.2, 42));
        var filtered = new FilteredTrace(
            "perfect",
            signal.Time.ToArray(),
            signal.Clean.ToArray(),
            0,
            []);

        var metrics = MetricsCalculator.Calculate(signal, filtered);

        Assert.Null(metrics.ErrorReductionRatio);
        Assert.Null(metrics.ErrorReductionDecibels);
        Assert.Equal("perfect-reconstruction", metrics.ErrorReductionStatus);
    }

    [Fact]
    public void PeakErrorsHaveCorrectSignAndPosition()
    {
        var signal = new SignalGenerator().Generate(new SignalOptions(SignalKind.NarrowPeak, 9, 1, 0, 42));
        var values = signal.Clean.Select(value => value * 0.5).ToArray();
        Array.Copy(values, 1, values, 0, values.Length - 1);
        values[^1] = values[^2];
        var filtered = new FilteredTrace("shifted", signal.Time.ToArray(), values, 0, []);

        var metrics = MetricsCalculator.Calculate(signal, filtered);

        Assert.True(metrics.PeakHeightAbsoluteError < 0);
        Assert.Equal(-1, metrics.PeakPositionErrorSamples);
        Assert.Equal(-1, metrics.PeakPositionErrorTime);
    }

    [Fact]
    public void DerivativeRmseIsReportedOnlyWhenProvided()
    {
        var signal = new SignalGenerator().Generate(new SignalOptions(SignalKind.Ramp, 9, 1, 0, 42));
        var filter = new SavitzkyGolayFilter(new SavitzkyGolayKernelFactory());
        var smoothing = filter.Apply(signal.Noisy, signal.Time, 5, 2, 0, 1, BoundaryMode.Shrink);
        var derivative = filter.Apply(signal.Noisy, signal.Time, 5, 2, 1, 1, BoundaryMode.Shrink);

        Assert.Null(MetricsCalculator.Calculate(signal, smoothing).DerivativeRmse);
        Assert.True(MetricsCalculator.Calculate(signal, smoothing, derivative).DerivativeRmse < 1e-12);
    }
}
