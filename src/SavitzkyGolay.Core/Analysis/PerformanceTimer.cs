using System.Diagnostics;

namespace SavitzkyGolay.Core.Analysis;

public static class PerformanceTimer
{
    public static (T Result, double MedianMicroseconds) Measure<T>(
        Func<T> operation,
        int warmupCount,
        int iterations,
        Func<T, double> consume)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(consume);
        if (warmupCount < 0 || iterations < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(iterations));
        }

        T result = default!;
        var sink = 0.0;
        for (var index = 0; index < warmupCount; index++)
        {
            result = operation();
            sink += consume(result);
        }

        var measurements = new double[iterations];
        for (var index = 0; index < iterations; index++)
        {
            var start = Stopwatch.GetTimestamp();
            result = operation();
            var elapsed = Stopwatch.GetTimestamp() - start;
            sink += consume(result);
            measurements[index] = elapsed * 1_000_000.0 / Stopwatch.Frequency;
        }

        GC.KeepAlive(sink);
        Array.Sort(measurements);
        var middle = measurements.Length / 2;
        var median = measurements.Length % 2 == 1
            ? measurements[middle]
            : (measurements[middle - 1] + measurements[middle]) / 2;
        return (result, median);
    }
}
