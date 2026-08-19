using SavitzkyGolay.Core.Filtering;

namespace SavitzkyGolay.Tests.Filtering;

public sealed class KernelFactoryTests
{
    private const double Tolerance = 1e-12;

    [Fact]
    public void W5P2SmoothingMatchesKnownKernel()
    {
        var kernel = Create(5, 2, 0, 1);
        var expected = new[] { -3 / 35.0, 12 / 35.0, 17 / 35.0, 12 / 35.0, -3 / 35.0 };

        AssertVector(expected, kernel.Coefficients);
        AssertClose(1, kernel.Coefficients.Sum());
    }

    [Fact]
    public void W5P2DerivativeMatchesKnownKernel()
    {
        var kernel = Create(5, 2, 1, 1);
        var expected = new[] { -0.2, -0.1, 0, 0.1, 0.2 };

        AssertVector(expected, kernel.Coefficients);
        AssertClose(0, kernel.Coefficients.Sum());
    }

    [Fact]
    public void CenteredSmoothingIsSymmetricAndDerivativeIsAntisymmetric()
    {
        var smoothing = Create(11, 4, 0, 1).Coefficients;
        var derivative = Create(11, 4, 1, 1).Coefficients;

        for (var index = 0; index < smoothing.Count; index++)
        {
            AssertClose(smoothing[index], smoothing[^(index + 1)]);
            AssertClose(derivative[index], -derivative[^(index + 1)]);
        }
    }

    [Fact]
    public void HalvingDtDoublesFirstDerivativeKernel()
    {
        var unit = Create(7, 3, 1, 1).Coefficients;
        var half = Create(7, 3, 1, 0.5).Coefficients;

        for (var index = 0; index < unit.Count; index++)
        {
            AssertClose(2 * unit[index], half[index]);
        }
    }

    [Fact]
    public void OffCenterKernelReproducesPolynomialAndDerivative()
    {
        var factory = new SavitzkyGolayKernelFactory();
        var offsets = SavitzkyGolayKernelFactory.CenteredOffsets(5);
        var values = offsets.Select(value => (3 * value * value) + (2 * value) + 7).ToArray();
        var smooth = factory.GetOrCreate(new KernelRequest(offsets, 2, 0, -2, 1));
        var derivative = factory.GetOrCreate(new KernelRequest(offsets, 2, 1, -2, 1));

        AssertClose(15, Dot(smooth.Coefficients, values));
        AssertClose(-10, Dot(derivative.Coefficients, values));
    }

    [Fact]
    public void CacheIncludesEvaluationOffsetAndReturnsImmutableData()
    {
        var factory = new SavitzkyGolayKernelFactory();
        var offsets = SavitzkyGolayKernelFactory.CenteredOffsets(5);
        var centered = factory.GetOrCreate(new KernelRequest(offsets, 2, 0, 0, 1));
        var centeredAgain = factory.GetOrCreate(new KernelRequest(offsets, 2, 0, 0, 1));
        var edge = factory.GetOrCreate(new KernelRequest(offsets, 2, 0, -2, 1));

        Assert.Same(centered, centeredAgain);
        Assert.NotEqual(centered.Coefficients, edge.Coefficients);
        Assert.Throws<NotSupportedException>(() => ((IList<double>)centered.Coefficients)[0] = 99);
    }

    [Fact]
    public void InvalidRequestIsRejected()
    {
        var factory = new SavitzkyGolayKernelFactory();

        Assert.Throws<ArgumentException>(() => factory.GetOrCreate(
            new KernelRequest([0, 0, 1], 1, 0, 0, 1)));
        Assert.Throws<ArgumentException>(() => factory.GetOrCreate(
            new KernelRequest([-1, 0, 1], 0, 1, 0, 1)));
    }

    private static DerivedKernel Create(int window, int degree, int derivative, double dt)
    {
        var offsets = SavitzkyGolayKernelFactory.CenteredOffsets(window);
        return new SavitzkyGolayKernelFactory().GetOrCreate(new KernelRequest(offsets, degree, derivative, 0, dt));
    }

    private static double Dot(IReadOnlyList<double> left, IReadOnlyList<double> right)
    {
        var result = 0.0;
        for (var index = 0; index < left.Count; index++)
        {
            result += left[index] * right[index];
        }

        return result;
    }

    private static void AssertVector(IReadOnlyList<double> expected, IReadOnlyList<double> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var index = 0; index < expected.Count; index++)
        {
            AssertClose(expected[index], actual[index]);
        }
    }

    private static void AssertClose(double expected, double actual)
    {
        Assert.True(Math.Abs(expected - actual) <= Tolerance, $"expected {expected:G17}, actual {actual:G17}");
    }
}
