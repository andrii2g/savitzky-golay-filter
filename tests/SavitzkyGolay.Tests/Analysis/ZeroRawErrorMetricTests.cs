using SavitzkyGolay.Core.Analysis;
using SavitzkyGolay.Core.Configuration;
using SavitzkyGolay.Core.Filtering;
using SavitzkyGolay.Core.Signals;

namespace SavitzkyGolay.Tests.Analysis;

public sealed class ZeroRawErrorMetricTests
{
    [Fact]
    public void ZeroRawErrorAndNonzeroFilteredErrorUsesFiniteJsonPolicy()
    {
        var signal = new SignalGenerator().Generate(new SignalOptions(SignalKind.Ramp, 5, 1, 0, 42));
        var changed = signal.Clean.ToArray();
        changed[0] += 1;
        var filtered = new FilteredTrace("changed", signal.Time.ToArray(), changed, 0, []);

        var metrics = MetricsCalculator.Calculate(signal, filtered);

        Assert.Equal(0, metrics.ErrorReductionRatio);
        Assert.Null(metrics.ErrorReductionDecibels);
        Assert.Equal("no-raw-error", metrics.ErrorReductionStatus);
    }
}
