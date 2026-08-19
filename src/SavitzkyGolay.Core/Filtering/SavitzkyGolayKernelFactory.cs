using System.Globalization;
using System.Text;
using SavitzkyGolay.Core.LinearAlgebra;

namespace SavitzkyGolay.Core.Filtering;

public sealed class SavitzkyGolayKernelFactory
{
    private readonly Dictionary<string, DerivedKernel> cache = new(StringComparer.Ordinal);

    public DerivedKernel GetOrCreate(KernelRequest request)
    {
        Validate(request);
        var key = BuildCacheKey(request);
        if (cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var derived = DeriveUncached(request);
        cache.Add(key, derived);
        return derived;
    }

    public DerivedKernel DeriveUncached(KernelRequest request)
    {
        Validate(request);
        var offsets = request.SampleOffsets.ToArray();
        var design = BuildDesignMatrix(offsets, request.PolynomialDegree);
        var transpose = design.Transpose();
        var gram = transpose.Multiply(design);
        var projection = DenseLinearSolver.Solve(gram, transpose);
        var evaluation = BuildEvaluationRow(
            request.PolynomialDegree,
            request.DerivativeOrder,
            request.EvaluationOffset);
        var raw = new double[offsets.Length];
        var coefficients = new double[offsets.Length];
        var scale = Math.Pow(request.SampleInterval, request.DerivativeOrder);

        for (var sample = 0; sample < offsets.Length; sample++)
        {
            var value = 0.0;
            for (var term = 0; term < evaluation.Length; term++)
            {
                value += evaluation[term] * projection[term, sample];
            }

            raw[sample] = value;
            coefficients[sample] = value / scale;
            if (!double.IsFinite(coefficients[sample]))
            {
                throw new InvalidOperationException("kernel derivation produced a non-finite coefficient.");
            }
        }

        return new DerivedKernel(
            coefficients,
            offsets,
            request.PolynomialDegree,
            request.DerivativeOrder,
            request.EvaluationOffset,
            request.SampleInterval,
            evaluation,
            raw,
            design,
            gram);
    }

    public static double[] CenteredOffsets(int windowLength)
    {
        if (windowLength < 3 || windowLength % 2 == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(windowLength), "window length must be odd and at least 3.");
        }

        var halfWindow = windowLength / 2;
        return Enumerable.Range(-halfWindow, windowLength).Select(value => (double)value).ToArray();
    }

    private static DenseMatrix BuildDesignMatrix(IReadOnlyList<double> offsets, int degree)
    {
        var design = new DenseMatrix(offsets.Count, degree + 1);
        for (var row = 0; row < offsets.Count; row++)
        {
            var power = 1.0;
            for (var column = 0; column <= degree; column++)
            {
                design[row, column] = power;
                power *= offsets[row];
            }
        }

        return design;
    }

    private static double[] BuildEvaluationRow(int degree, int derivativeOrder, double evaluationOffset)
    {
        var row = new double[degree + 1];
        for (var term = derivativeOrder; term <= degree; term++)
        {
            row[term] = FallingFactorial(term, derivativeOrder)
                * Math.Pow(evaluationOffset, term - derivativeOrder);
        }

        return row;
    }

    private static double FallingFactorial(int value, int count)
    {
        var result = 1.0;
        for (var index = 0; index < count; index++)
        {
            result *= value - index;
        }

        return result;
    }

    private static void Validate(KernelRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.SampleOffsets);
        if (request.SampleOffsets.Count < 3 || request.SampleOffsets.Count % 2 == 0)
        {
            throw new ArgumentException("sample offsets must contain an odd number of at least three values.", nameof(request));
        }

        if (request.PolynomialDegree < 0 || request.PolynomialDegree > 8 || request.PolynomialDegree >= request.SampleOffsets.Count)
        {
            throw new ArgumentException("polynomial degree must be from 0 through 8 and less than the offset count.", nameof(request));
        }

        if (request.DerivativeOrder is < 0 or > 1 || request.DerivativeOrder > request.PolynomialDegree)
        {
            throw new ArgumentException("derivative order must be 0 or 1 and no greater than polynomial degree.", nameof(request));
        }

        if (!double.IsFinite(request.EvaluationOffset))
        {
            throw new ArgumentException("evaluation offset must be finite.", nameof(request));
        }

        if (!double.IsFinite(request.SampleInterval) || request.SampleInterval <= 0)
        {
            throw new ArgumentException("sample interval must be finite and positive.", nameof(request));
        }

        var seen = new HashSet<long>();
        foreach (var offset in request.SampleOffsets)
        {
            if (!double.IsFinite(offset))
            {
                throw new ArgumentException("sample offsets must be finite.", nameof(request));
            }

            if (!seen.Add(BitConverter.DoubleToInt64Bits(offset)))
            {
                throw new ArgumentException("sample offsets must be distinct.", nameof(request));
            }
        }
    }

    private static string BuildCacheKey(KernelRequest request)
    {
        var builder = new StringBuilder();
        builder.Append(request.PolynomialDegree.ToString(CultureInfo.InvariantCulture)).Append('|')
            .Append(request.DerivativeOrder.ToString(CultureInfo.InvariantCulture)).Append('|')
            .Append(BitConverter.DoubleToInt64Bits(request.EvaluationOffset).ToString("X16", CultureInfo.InvariantCulture)).Append('|')
            .Append(BitConverter.DoubleToInt64Bits(request.SampleInterval).ToString("X16", CultureInfo.InvariantCulture));
        foreach (var offset in request.SampleOffsets)
        {
            builder.Append('|').Append(BitConverter.DoubleToInt64Bits(offset).ToString("X16", CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }
}
