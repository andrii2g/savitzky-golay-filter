using SavitzkyGolay.Core.Filtering;
using SavitzkyGolay.Core.Signals;

namespace SavitzkyGolay.Core.Analysis;

public sealed record AccuracyMetrics(
    double RawRmse,
    double FilteredRmse,
    double? ErrorReductionRatio,
    double? ErrorReductionDecibels,
    string ErrorReductionStatus,
    double? PeakHeightAbsoluteError,
    double? PeakHeightRelativePercent,
    int? PeakPositionErrorSamples,
    double? PeakPositionErrorTime,
    double? DerivativeRmse);

public sealed record TimingMetrics(
    double CoefficientDerivationMicroseconds,
    double FilteringMicroseconds,
    double SamplesPerSecond,
    int Iterations);

public static class MetricsCalculator
{
    public static AccuracyMetrics Calculate(
        SignalTrace signal,
        FilteredTrace filtered,
        FilteredTrace? derivative = null)
    {
        ArgumentNullException.ThrowIfNull(signal);
        ArgumentNullException.ThrowIfNull(filtered);
        ValidateAlignment(signal, filtered);

        var rawRmse = Rmse(signal.Noisy, filtered.SourceStartIndex, filtered.Values.Count, signal.Clean, filtered.SourceStartIndex);
        var filteredRmse = Rmse(filtered.Values, 0, filtered.Values.Count, signal.Clean, filtered.SourceStartIndex);
        var (ratio, decibels, status) = ErrorReduction(rawRmse, filteredRmse);

        double? peakAbsolute = null;
        double? peakRelative = null;
        int? peakPositionSamples = null;
        double? peakPositionTime = null;
        if (signal.Metadata.ExpectedPeakTime is not null)
        {
            var cleanPeak = IndexOfFirstMaximum(signal.Clean, filtered.SourceStartIndex, filtered.Values.Count);
            var filteredPeak = IndexOfFirstMaximum(filtered.Values, 0, filtered.Values.Count);
            var cleanPeakValue = signal.Clean[cleanPeak];
            var filteredPeakValue = filtered.Values[filteredPeak];
            peakAbsolute = filteredPeakValue - cleanPeakValue;
            peakRelative = cleanPeakValue == 0 ? null : 100 * peakAbsolute / Math.Abs(cleanPeakValue);
            peakPositionSamples = (filtered.SourceStartIndex + filteredPeak) - cleanPeak;
            peakPositionTime = peakPositionSamples * signal.SampleInterval;
        }

        double? derivativeRmse = null;
        if (derivative is not null)
        {
            ValidateAlignment(signal, derivative);
            derivativeRmse = Rmse(
                derivative.Values,
                0,
                derivative.Values.Count,
                signal.CleanFirstDerivative,
                derivative.SourceStartIndex);
        }

        return new AccuracyMetrics(
            rawRmse,
            filteredRmse,
            ratio,
            decibels,
            status,
            peakAbsolute,
            peakRelative,
            peakPositionSamples,
            peakPositionTime,
            derivativeRmse);
    }

    public static double Rmse(IReadOnlyList<double> first, IReadOnlyList<double> second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        if (first.Count != second.Count || first.Count == 0)
        {
            throw new ArgumentException("RMSE inputs must be non-empty and have equal lengths.");
        }

        return Rmse(first, 0, first.Count, second, 0);
    }

    private static double Rmse(
        IReadOnlyList<double> first,
        int firstStart,
        int count,
        IReadOnlyList<double> second,
        int secondStart)
    {
        var sum = 0.0;
        for (var index = 0; index < count; index++)
        {
            var difference = first[firstStart + index] - second[secondStart + index];
            sum += difference * difference;
        }

        return Math.Sqrt(sum / count);
    }

    private static (double? Ratio, double? Decibels, string Status) ErrorReduction(double raw, double filtered)
    {
        if (raw == 0 && filtered == 0)
        {
            return (1, 0, "both-zero");
        }

        if (raw > 0 && filtered == 0)
        {
            return (null, null, "perfect-reconstruction");
        }

        if (raw == 0)
        {
            return (0, null, "no-raw-error");
        }

        var ratio = raw / filtered;
        return (ratio, 20 * Math.Log10(ratio), "finite");
    }

    private static int IndexOfFirstMaximum(IReadOnlyList<double> values, int start, int count)
    {
        var maximum = start;
        for (var index = start + 1; index < start + count; index++)
        {
            if (values[index] > values[maximum])
            {
                maximum = index;
            }
        }

        return maximum;
    }

    private static void ValidateAlignment(SignalTrace signal, FilteredTrace trace)
    {
        if (trace.SourceStartIndex < 0 || trace.SourceStartIndex + trace.Values.Count > signal.Clean.Count)
        {
            throw new ArgumentException("filtered trace alignment is outside the signal domain.", nameof(trace));
        }

        for (var index = 0; index < trace.Time.Count; index++)
        {
            if (trace.Time[index] != signal.Time[trace.SourceStartIndex + index])
            {
                throw new ArgumentException("filtered trace time alignment does not match the signal grid.", nameof(trace));
            }
        }
    }
}
