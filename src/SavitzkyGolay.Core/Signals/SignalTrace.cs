using System.Collections.ObjectModel;

namespace SavitzkyGolay.Core.Signals;

public sealed record SignalMetadata(
    string Formula,
    double? ExpectedPeakTime,
    double? ExpectedPeakValue,
    IReadOnlyDictionary<string, double> Parameters);

public sealed class SignalTrace
{
    internal SignalTrace(
        string name,
        string unit,
        double sampleInterval,
        double[] time,
        double[] clean,
        double[] noisy,
        double[] cleanFirstDerivative,
        SignalMetadata metadata)
    {
        Name = name;
        Unit = unit;
        SampleInterval = sampleInterval;
        Time = Array.AsReadOnly((double[])time.Clone());
        Clean = Array.AsReadOnly((double[])clean.Clone());
        Noisy = Array.AsReadOnly((double[])noisy.Clone());
        CleanFirstDerivative = Array.AsReadOnly((double[])cleanFirstDerivative.Clone());
        Metadata = metadata;
    }

    public string Name { get; }

    public string Unit { get; }

    public double SampleInterval { get; }

    public ReadOnlyCollection<double> Time { get; }

    public ReadOnlyCollection<double> Clean { get; }

    public ReadOnlyCollection<double> Noisy { get; }

    public ReadOnlyCollection<double> CleanFirstDerivative { get; }

    public SignalMetadata Metadata { get; }
}
