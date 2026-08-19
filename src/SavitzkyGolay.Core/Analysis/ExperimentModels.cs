using SavitzkyGolay.Core.Configuration;
using SavitzkyGolay.Core.Filtering;
using SavitzkyGolay.Core.Signals;

namespace SavitzkyGolay.Core.Analysis;

public sealed record FilterAnalysis(
    FilteredTrace Trace,
    FilteredTrace? Derivative,
    AccuracyMetrics Metrics,
    TimingMetrics Timing);

public sealed record ExperimentResult(
    string Id,
    ExperimentOptions Options,
    SignalTrace Signal,
    FilterAnalysis MovingAverage,
    FilterAnalysis SavitzkyGolay,
    DerivedKernel CenteredSmoothingKernel,
    DerivedKernel? CenteredDerivativeKernel);

public sealed record SweepSkip(int WindowLength, int PolynomialDegree, string Reason);

public sealed record SweepResult(
    IReadOnlyList<ExperimentResult> Experiments,
    IReadOnlyList<SweepSkip> Skipped);
