using SavitzkyGolay.Core.Configuration;
using SavitzkyGolay.Core.Filtering;
using SavitzkyGolay.Core.Signals;

namespace SavitzkyGolay.Core.Analysis;

public sealed class ExperimentRunner
{
    public ExperimentResult Run(ExperimentOptions options)
    {
        OptionValidator.Validate(options);
        var signal = new SignalGenerator().Generate(options.Signal);
        var offsets = SavitzkyGolayKernelFactory.CenteredOffsets(options.Filter.WindowLength);

        var (centeredKernel, derivationMicroseconds) = PerformanceTimer.Measure(
            () => new SavitzkyGolayKernelFactory().DeriveUncached(
                new KernelRequest(
                    offsets,
                    options.Filter.PolynomialDegree,
                    0,
                    0,
                    options.Signal.SampleInterval)),
            options.Runtime.WarmupCount,
            options.Runtime.MeasurementIterations,
            result => result.Coefficients[0]);

        var kernelFactory = new SavitzkyGolayKernelFactory();
        _ = kernelFactory.GetOrCreate(new KernelRequest(
            offsets,
            options.Filter.PolynomialDegree,
            0,
            0,
            options.Signal.SampleInterval));
        var sgFilter = new SavitzkyGolayFilter(kernelFactory);
        var (sgTrace, sgMicroseconds) = PerformanceTimer.Measure(
            () => sgFilter.Apply(
                signal.Noisy,
                signal.Time,
                options.Filter.WindowLength,
                options.Filter.PolynomialDegree,
                0,
                options.Signal.SampleInterval,
                options.Filter.BoundaryMode),
            options.Runtime.WarmupCount,
            options.Runtime.MeasurementIterations,
            result => result.Values[0]);

        FilteredTrace? sgDerivative = null;
        DerivedKernel? centeredDerivativeKernel = null;
        if (options.Filter.EstimateFirstDerivative)
        {
            centeredDerivativeKernel = kernelFactory.GetOrCreate(new KernelRequest(
                offsets,
                options.Filter.PolynomialDegree,
                1,
                0,
                options.Signal.SampleInterval));
            sgDerivative = sgFilter.Apply(
                signal.Noisy,
                signal.Time,
                options.Filter.WindowLength,
                options.Filter.PolynomialDegree,
                1,
                options.Signal.SampleInterval,
                options.Filter.BoundaryMode);
        }

        var movingAverageFilter = new MovingAverageFilter();
        var (maTrace, maMicroseconds) = PerformanceTimer.Measure(
            () => movingAverageFilter.Apply(
                signal.Noisy,
                signal.Time,
                options.Filter.WindowLength,
                options.Filter.BoundaryMode),
            options.Runtime.WarmupCount,
            options.Runtime.MeasurementIterations,
            result => result.Values[0]);

        var maMetrics = MetricsCalculator.Calculate(signal, maTrace);
        var sgMetrics = MetricsCalculator.Calculate(signal, sgTrace, sgDerivative);
        var maTiming = new TimingMetrics(
            0,
            maMicroseconds,
            Throughput(maTrace.Values.Count, maMicroseconds),
            options.Runtime.MeasurementIterations);
        var sgTiming = new TimingMetrics(
            derivationMicroseconds,
            sgMicroseconds,
            Throughput(sgTrace.Values.Count, sgMicroseconds),
            options.Runtime.MeasurementIterations);

        return new ExperimentResult(
            Id(options.Signal.Kind),
            options,
            signal,
            new FilterAnalysis(maTrace, null, maMetrics, maTiming),
            new FilterAnalysis(sgTrace, sgDerivative, sgMetrics, sgTiming),
            centeredKernel,
            centeredDerivativeKernel);
    }

    public IReadOnlyList<ExperimentResult> RunSuite(RuntimeOptions? runtime = null)
    {
        var effectiveRuntime = runtime ?? new RuntimeOptions(1, 15);
        return
        [
            Run(Default(SignalKind.Sine, 1001, 0.01, 0.12, 11, 3, effectiveRuntime)),
            Run(Default(SignalKind.Ramp, 1001, 0.01, 0.12, 11, 2, effectiveRuntime)),
            Run(Default(SignalKind.NarrowPeak, 1001, 0.01, 0.12, 21, 3, effectiveRuntime)),
            Run(Default(SignalKind.Temperature, 1201, 0.5, 0.6, 15, 3, effectiveRuntime)),
        ];
    }

    public SweepResult RunSweep(
        SignalOptions signal,
        IEnumerable<int> windows,
        IEnumerable<int> degrees,
        BoundaryMode boundaryMode,
        RuntimeOptions runtime,
        bool estimateFirstDerivative = false)
    {
        ArgumentNullException.ThrowIfNull(signal);
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(degrees);
        var experiments = new List<ExperimentResult>();
        var skipped = new List<SweepSkip>();
        foreach (var window in windows.Distinct().Order())
        {
            foreach (var degree in degrees.Distinct().Order())
            {
                if (window < 3 || window % 2 == 0 || window > 101 || degree < 0 || degree > 8 || degree >= window)
                {
                    skipped.Add(new SweepSkip(window, degree, "invalid window/degree pair"));
                    continue;
                }

                experiments.Add(Run(new ExperimentOptions(
                    signal,
                    new FilterOptions(window, degree, boundaryMode, estimateFirstDerivative),
                    runtime)));
            }
        }

        if (experiments.Count == 0)
        {
            throw new ArgumentException("sweep contains no valid window/degree combinations.");
        }

        return new SweepResult(experiments, skipped);
    }

    public DerivedKernel Coefficients(KernelRequest request) => new SavitzkyGolayKernelFactory().DeriveUncached(request);

    private static ExperimentOptions Default(
        SignalKind kind,
        int sampleCount,
        double sampleInterval,
        double noise,
        int window,
        int degree,
        RuntimeOptions runtime) => new(
            new SignalOptions(kind, sampleCount, sampleInterval, noise, 42),
            new FilterOptions(window, degree, BoundaryMode.Shrink, true),
            runtime);

    private static double Throughput(int samples, double microseconds) => microseconds <= 0 ? 0 : samples * 1_000_000 / microseconds;

    private static string Id(SignalKind kind) => kind switch
    {
        SignalKind.Sine => "sine",
        SignalKind.Ramp => "ramp",
        SignalKind.NarrowPeak => "narrow-peak",
        SignalKind.Temperature => "temperature",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
