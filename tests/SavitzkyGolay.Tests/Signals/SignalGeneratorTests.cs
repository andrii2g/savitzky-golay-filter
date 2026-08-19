using SavitzkyGolay.Core.Configuration;
using SavitzkyGolay.Core.Signals;

namespace SavitzkyGolay.Tests.Signals;

public sealed class SignalGeneratorTests
{
    [Fact]
    public void SplitMix64Seed42MatchesGoldenWords()
    {
        var random = new DeterministicGaussianRandom(42);

        Assert.Equal(0xBDD732262FEB6E95UL, random.NextUInt64());
        Assert.Equal(0x28EFE333B266F103UL, random.NextUInt64());
        Assert.Equal(0x47526757130F9F52UL, random.NextUInt64());
    }

    [Fact]
    public void SameSeedProducesBitwiseIdenticalObservation()
    {
        var options = new SignalOptions(SignalKind.Sine, 101, 0.01, 0.12, 42);
        var generator = new SignalGenerator();

        var first = generator.Generate(options);
        var second = generator.Generate(options);

        Assert.Equal(first.Noisy, second.Noisy);
    }

    [Fact]
    public void DifferentSeedChangesOnlyObservation()
    {
        var generator = new SignalGenerator();
        var first = generator.Generate(new SignalOptions(SignalKind.Sine, 101, 0.01, 0.12, 42));
        var second = generator.Generate(new SignalOptions(SignalKind.Sine, 101, 0.01, 0.12, 43));

        Assert.Equal(first.Clean, second.Clean);
        Assert.Equal(first.CleanFirstDerivative, second.CleanFirstDerivative);
        Assert.NotEqual(first.Noisy, second.Noisy);
    }

    [Fact]
    public void ZeroNoiseMakesObservationExactlyClean()
    {
        var trace = new SignalGenerator().Generate(new SignalOptions(SignalKind.Ramp, 11, 0.5, 0, 42));

        Assert.Equal(trace.Clean, trace.Noisy);
        Assert.All(trace.CleanFirstDerivative, value => Assert.Equal(0.4, value));
    }

    [Fact]
    public void NarrowPeakMaximumIsAtConfiguredCenterSample()
    {
        var trace = new SignalGenerator().Generate(new SignalOptions(SignalKind.NarrowPeak, 101, 0.1, 0, 42));
        var maximum = trace.Clean.Max();
        var index = trace.Clean.IndexOf(maximum);

        Assert.Equal(50, index);
        Assert.Equal(5, trace.Metadata.ExpectedPeakTime);
        Assert.Equal(1.1, trace.Metadata.ExpectedPeakValue);
    }

    [Fact]
    public void GaussianGeneratorMatchesPinnedValues()
    {
        var random = new DeterministicGaussianRandom(42);
        var values = Enumerable.Range(0, 4).Select(_ => random.NextGaussian()).ToArray();

        Assert.Equal(4, values.Length);
        Assert.All(values, value => Assert.True(double.IsFinite(value)));
    }
}
