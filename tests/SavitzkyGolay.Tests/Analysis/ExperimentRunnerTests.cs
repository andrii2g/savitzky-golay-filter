using SavitzkyGolay.Core.Analysis;
using SavitzkyGolay.Core.Configuration;
using SavitzkyGolay.Core.Filtering;

namespace SavitzkyGolay.Tests.Analysis;

public sealed class ExperimentRunnerTests
{
    private static readonly RuntimeOptions FastRuntime = new(0, 1);

    [Fact]
    public void RunProducesAlignedFilterAndDerivativeResults()
    {
        var options = new ExperimentOptions(
            new SignalOptions(SignalKind.NarrowPeak, 101, 0.01, 0.12, 42),
            new FilterOptions(11, 3, BoundaryMode.Shrink, true),
            FastRuntime);

        var result = new ExperimentRunner().Run(options);

        Assert.Equal(101, result.SavitzkyGolay.Trace.Values.Count);
        Assert.NotNull(result.SavitzkyGolay.Derivative);
        Assert.Equal(11, result.CenteredSmoothingKernel.WindowLength);
        Assert.True(result.SavitzkyGolay.Timing.FilteringMicroseconds >= 0);
    }

    [Fact]
    public void SuiteContainsAllFourSignalsInDocumentedOrder()
    {
        var suite = new ExperimentRunner().RunSuite(FastRuntime);

        Assert.Equal(["sine", "ramp", "narrow-peak", "temperature"], suite.Select(result => result.Id));
    }

    [Fact]
    public void SweepSortsPairsAndReportsInvalidPairs()
    {
        var signal = new SignalOptions(SignalKind.NarrowPeak, 101, 0.01, 0.12, 42);

        var sweep = new ExperimentRunner().RunSweep(
            signal,
            [9, 5, 4],
            [3, 2, 9],
            BoundaryMode.Shrink,
            FastRuntime);

        Assert.Equal(
            [(5, 2), (5, 3), (9, 2), (9, 3)],
            sweep.Experiments.Select(result => (result.Options.Filter.WindowLength, result.Options.Filter.PolynomialDegree)));
        Assert.NotEmpty(sweep.Skipped);
    }

    [Fact]
    public void CoefficientsUseCaseReturnsDerivedKernel()
    {
        var offsets = SavitzkyGolayKernelFactory.CenteredOffsets(5);

        var kernel = new ExperimentRunner().Coefficients(new KernelRequest(offsets, 2, 0, 0, 1));

        Assert.Equal(1, kernel.Coefficients.Sum(), 12);
    }
}
