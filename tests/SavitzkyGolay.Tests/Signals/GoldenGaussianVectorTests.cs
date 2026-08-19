using SavitzkyGolay.Core.Signals;

namespace SavitzkyGolay.Tests.Signals;

public sealed class GoldenGaussianVectorTests
{
    [Fact]
    public void Seed42GaussianSequenceMatchesGoldenVector()
    {
        var expected = new[]
        {
            0.41471975043153037,
            0.6526812221519428,
            -0.89188621362775677,
            1.3268335628141059,
            1.7295930879374035,
            -1.8834167889028148,
        };
        var random = new DeterministicGaussianRandom(42);

        var actual = expected.Select(_ => random.NextGaussian()).ToArray();

        Assert.Equal(expected, actual);
    }
}
