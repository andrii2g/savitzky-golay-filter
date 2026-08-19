namespace SavitzkyGolay.Core.Configuration;

public enum SignalKind
{
    Sine,
    Ramp,
    NarrowPeak,
    Temperature,
}

public enum BoundaryMode
{
    Shrink,
    Mirror,
    Nearest,
    Valid,
}

public sealed record SignalOptions(
    SignalKind Kind,
    int SampleCount,
    double SampleInterval,
    double NoiseStandardDeviation,
    ulong Seed);

public sealed record FilterOptions(
    int WindowLength,
    int PolynomialDegree,
    BoundaryMode BoundaryMode,
    bool EstimateFirstDerivative);

public sealed record RuntimeOptions(int WarmupCount, int MeasurementIterations);

public sealed record ExperimentOptions(
    SignalOptions Signal,
    FilterOptions Filter,
    RuntimeOptions Runtime);

public static class OptionValidator
{
    public static void Validate(ExperimentOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        Validate(options.Signal);
        Validate(options.Filter);
        Validate(options.Runtime);

        if (options.Signal.SampleCount < options.Filter.WindowLength)
        {
            throw new ArgumentException(
                $"sample count must be greater than or equal to window length; received samples={options.Signal.SampleCount}, window={options.Filter.WindowLength}.",
                nameof(options));
        }

        if (options.Filter.BoundaryMode == BoundaryMode.Mirror && options.Signal.SampleCount < 2)
        {
            throw new ArgumentException("mirror boundary mode requires at least two samples.", nameof(options));
        }
    }

    public static void Validate(SignalOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.SampleCount < 3 || options.SampleCount > 1_000_000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                $"sample count must be between 3 and 1000000; received {options.SampleCount}.");
        }

        RequireFinitePositive(options.SampleInterval, "sample interval");
        if (!double.IsFinite(options.NoiseStandardDeviation) || options.NoiseStandardDeviation < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                $"noise standard deviation must be finite and nonnegative; received {options.NoiseStandardDeviation}.");
        }
    }

    public static void Validate(FilterOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.WindowLength < 3 || options.WindowLength > 101 || options.WindowLength % 2 == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                $"window length must be an odd integer from 3 through 101; received {options.WindowLength}.");
        }

        if (options.PolynomialDegree < 0 || options.PolynomialDegree > 8 || options.PolynomialDegree >= options.WindowLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                $"polynomial degree must be from 0 through 8 and less than window length; received degree={options.PolynomialDegree}, window={options.WindowLength}.");
        }

        if (options.EstimateFirstDerivative && options.PolynomialDegree == 0)
        {
            throw new ArgumentException("first-derivative estimation requires polynomial degree of at least 1.", nameof(options));
        }
    }

    public static void Validate(RuntimeOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.WarmupCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), $"warmup count must be nonnegative; received {options.WarmupCount}.");
        }

        if (options.MeasurementIterations < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), $"measurement iterations must be positive; received {options.MeasurementIterations}.");
        }
    }

    internal static void RequireFinitePositive(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0)
        {
            throw new ArgumentOutOfRangeException(name, $"{name} must be finite and positive; received {value}.");
        }
    }
}
