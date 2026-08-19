using SavitzkyGolay.Core.Configuration;

namespace SavitzkyGolay.Core.Filtering;

public sealed class SavitzkyGolayFilter(SavitzkyGolayKernelFactory kernelFactory)
{
    private readonly SavitzkyGolayKernelFactory kernelFactory = kernelFactory ?? throw new ArgumentNullException(nameof(kernelFactory));

    public FilteredTrace Apply(
        IReadOnlyList<double> input,
        IReadOnlyList<double> time,
        int windowLength,
        int polynomialDegree,
        int derivativeOrder,
        double sampleInterval,
        BoundaryMode boundaryMode)
    {
        Validate(input, time, windowLength, polynomialDegree, derivativeOrder, sampleInterval);
        var offsets = SavitzkyGolayKernelFactory.CenteredOffsets(windowLength);
        var half = windowLength / 2;
        var centered = kernelFactory.GetOrCreate(
            new KernelRequest(offsets, polynomialDegree, derivativeOrder, 0, sampleInterval));

        if (boundaryMode == BoundaryMode.Valid)
        {
            var length = input.Count - windowLength + 1;
            var values = new double[length];
            var outputTime = new double[length];
            for (var output = 0; output < length; output++)
            {
                values[output] = Dot(centered.Coefficients, input, output);
                outputTime[output] = time[output + half];
            }

            return new FilteredTrace(
                Name(derivativeOrder),
                outputTime,
                values,
                half,
                [new KernelUsage(0, length - 1, 0, polynomialDegree, centered.Coefficients)]);
        }

        var allValues = new double[input.Count];
        var usages = new List<KernelUsage>();
        for (var output = 0; output < input.Count; output++)
        {
            if (boundaryMode == BoundaryMode.Shrink)
            {
                var start = Math.Clamp(output - half, 0, input.Count - windowLength);
                var evaluationOffset = output - (start + half);
                var kernel = kernelFactory.GetOrCreate(
                    new KernelRequest(offsets, polynomialDegree, derivativeOrder, evaluationOffset, sampleInterval));
                allValues[output] = Dot(kernel.Coefficients, input, start);
                usages.Add(new KernelUsage(output, output, evaluationOffset, polynomialDegree, kernel.Coefficients));
                continue;
            }

            var sum = 0.0;
            for (var offset = -half; offset <= half; offset++)
            {
                var source = BoundaryIndex.Map(output + offset, input.Count, boundaryMode);
                sum += centered.Coefficients[offset + half] * input[source];
            }

            allValues[output] = sum;
        }

        if (boundaryMode != BoundaryMode.Shrink)
        {
            usages.Add(new KernelUsage(0, input.Count - 1, 0, polynomialDegree, centered.Coefficients));
        }

        return new FilteredTrace(Name(derivativeOrder), time.ToArray(), allValues, 0, usages);
    }

    private static double Dot(IReadOnlyList<double> coefficients, IReadOnlyList<double> input, int start)
    {
        var value = 0.0;
        for (var index = 0; index < coefficients.Count; index++)
        {
            value += coefficients[index] * input[start + index];
        }

        return value;
    }

    private static string Name(int derivativeOrder) => derivativeOrder == 0 ? "Savitzky-Golay" : "Savitzky-Golay derivative";

    private static void Validate(
        IReadOnlyList<double> input,
        IReadOnlyList<double> time,
        int windowLength,
        int polynomialDegree,
        int derivativeOrder,
        double sampleInterval)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(time);
        if (input.Count != time.Count)
        {
            throw new ArgumentException("input and time arrays must have equal lengths.");
        }

        if (input.Count < windowLength)
        {
            throw new ArgumentException("input length must be at least the window length.", nameof(input));
        }

        if (windowLength < 3 || windowLength % 2 == 0)
        {
            throw new ArgumentException("window length must be odd and at least 3.", nameof(windowLength));
        }

        if (polynomialDegree < 0 || polynomialDegree > 8 || polynomialDegree >= windowLength)
        {
            throw new ArgumentException("polynomial degree must be from 0 through 8 and less than window length.", nameof(polynomialDegree));
        }

        if (derivativeOrder is < 0 or > 1 || derivativeOrder > polynomialDegree)
        {
            throw new ArgumentException("derivative order must be 0 or 1 and no greater than polynomial degree.", nameof(derivativeOrder));
        }

        if (!double.IsFinite(sampleInterval) || sampleInterval <= 0)
        {
            throw new ArgumentException("sample interval must be finite and positive.", nameof(sampleInterval));
        }
    }
}
