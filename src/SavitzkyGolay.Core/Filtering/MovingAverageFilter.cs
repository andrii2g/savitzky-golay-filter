using SavitzkyGolay.Core.Configuration;

namespace SavitzkyGolay.Core.Filtering;

public sealed class MovingAverageFilter
{
    public FilteredTrace Apply(
        IReadOnlyList<double> input,
        IReadOnlyList<double> time,
        int windowLength,
        BoundaryMode boundaryMode)
    {
        Validate(input, time, windowLength);
        var half = windowLength / 2;
        if (boundaryMode == BoundaryMode.Valid)
        {
            var length = input.Count - windowLength + 1;
            var values = new double[length];
            var outputTime = new double[length];
            for (var output = 0; output < length; output++)
            {
                values[output] = Average(input, output, windowLength);
                outputTime[output] = time[output + half];
            }

            return new FilteredTrace(
                "Moving average",
                outputTime,
                values,
                half,
                [new KernelUsage(0, length - 1, 0, 0, EqualWeights(windowLength))]);
        }

        var allValues = new double[input.Count];
        var allTime = time.ToArray();
        var usages = new List<KernelUsage>();
        for (var output = 0; output < input.Count; output++)
        {
            if (boundaryMode == BoundaryMode.Shrink)
            {
                var radius = Math.Min(half, Math.Min(output, input.Count - 1 - output));
                var localLength = (2 * radius) + 1;
                allValues[output] = Average(input, output - radius, localLength);
                usages.Add(new KernelUsage(output, output, 0, 0, EqualWeights(localLength)));
                continue;
            }

            var sum = 0.0;
            for (var offset = -half; offset <= half; offset++)
            {
                sum += input[BoundaryIndex.Map(output + offset, input.Count, boundaryMode)];
            }

            allValues[output] = sum / windowLength;
        }

        if (boundaryMode != BoundaryMode.Shrink)
        {
            usages.Add(new KernelUsage(0, input.Count - 1, 0, 0, EqualWeights(windowLength)));
        }

        return new FilteredTrace("Moving average", allTime, allValues, 0, usages);
    }

    private static double Average(IReadOnlyList<double> input, int start, int count)
    {
        var sum = 0.0;
        for (var index = start; index < start + count; index++)
        {
            sum += input[index];
        }

        return sum / count;
    }

    private static double[] EqualWeights(int length) => Enumerable.Repeat(1.0 / length, length).ToArray();

    private static void Validate(IReadOnlyList<double> input, IReadOnlyList<double> time, int windowLength)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(time);
        if (input.Count != time.Count)
        {
            throw new ArgumentException("input and time arrays must have equal lengths.");
        }

        if (windowLength < 3 || windowLength % 2 == 0 || input.Count < windowLength)
        {
            throw new ArgumentException("window length must be odd, at least 3, and no greater than input length.", nameof(windowLength));
        }
    }
}
