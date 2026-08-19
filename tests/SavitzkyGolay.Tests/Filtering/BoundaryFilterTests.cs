using SavitzkyGolay.Core.Configuration;
using SavitzkyGolay.Core.Filtering;

namespace SavitzkyGolay.Tests.Filtering;

public sealed class BoundaryFilterTests
{
    [Theory]
    [InlineData(-1, 1)]
    [InlineData(-2, 2)]
    [InlineData(5, 3)]
    [InlineData(6, 2)]
    [InlineData(-9, 1)]
    public void MirrorMappingMatchesContract(int index, int expected)
    {
        Assert.Equal(expected, BoundaryIndex.Map(index, 5, BoundaryMode.Mirror));
    }

    [Fact]
    public void ValidOutputHasCorrectLengthAndAlignment()
    {
        var input = Enumerable.Range(0, 9).Select(value => (double)value).ToArray();
        var trace = CreateFilter().Apply(input, input, 5, 2, 0, 1, BoundaryMode.Valid);

        Assert.Equal(5, trace.Values.Count);
        Assert.Equal(2, trace.SourceStartIndex);
        Assert.Equal([2, 3, 4, 5, 6], trace.Time);
    }

    [Fact]
    public void ShrinkReproducesQuadraticAtEveryEdge()
    {
        var time = Enumerable.Range(0, 9).Select(value => (double)value).ToArray();
        var input = time.Select(value => (value * value) + (2 * value) + 1).ToArray();

        var trace = CreateFilter().Apply(input, time, 5, 2, 0, 1, BoundaryMode.Shrink);

        AssertVector(input, trace.Values, 1e-10);
    }

    [Fact]
    public void ShrinkDerivativeReproducesRampAtEveryEdge()
    {
        var time = Enumerable.Range(0, 9).Select(value => value * 0.5).ToArray();
        var input = time.Select(value => 3 + (4 * value)).ToArray();

        var trace = CreateFilter().Apply(input, time, 5, 2, 1, 0.5, BoundaryMode.Shrink);

        AssertVector(Enumerable.Repeat(4.0, input.Length).ToArray(), trace.Values, 1e-10);
    }

    [Fact]
    public void NearestAndMirrorReturnOneValuePerInputWithoutMutation()
    {
        var input = Enumerable.Range(0, 9).Select(value => (double)value).ToArray();
        var original = (double[])input.Clone();
        var time = (double[])input.Clone();
        var filter = CreateFilter();

        Assert.Equal(input.Length, filter.Apply(input, time, 5, 2, 0, 1, BoundaryMode.Nearest).Values.Count);
        Assert.Equal(input.Length, filter.Apply(input, time, 5, 2, 0, 1, BoundaryMode.Mirror).Values.Count);
        Assert.Equal(original, input);
    }

    [Fact]
    public void MovingAverageShrinkUsesSymmetricAvailableNeighbors()
    {
        double[] input = [1, 2, 3, 4, 5];
        var trace = new MovingAverageFilter().Apply(input, input, 5, BoundaryMode.Shrink);

        Assert.Equal([1, 2, 3, 4, 5], trace.Values);
    }

    private static SavitzkyGolayFilter CreateFilter() => new(new SavitzkyGolayKernelFactory());

    private static void AssertVector(IReadOnlyList<double> expected, IReadOnlyList<double> actual, double tolerance)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var index = 0; index < expected.Count; index++)
        {
            Assert.True(Math.Abs(expected[index] - actual[index]) <= tolerance,
                $"index {index}: expected {expected[index]:G17}, actual {actual[index]:G17}");
        }
    }
}
