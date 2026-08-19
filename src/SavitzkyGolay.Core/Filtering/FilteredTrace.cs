using System.Collections.ObjectModel;

namespace SavitzkyGolay.Core.Filtering;

public sealed record KernelUsage(
    int OutputStartIndex,
    int OutputEndIndex,
    double EvaluationOffset,
    int EffectiveDegree,
    IReadOnlyList<double> Coefficients);

public sealed class FilteredTrace
{
    internal FilteredTrace(
        string filterName,
        double[] time,
        double[] values,
        int sourceStartIndex,
        IEnumerable<KernelUsage> kernelsUsed)
    {
        FilterName = filterName;
        Time = Array.AsReadOnly((double[])time.Clone());
        Values = Array.AsReadOnly((double[])values.Clone());
        SourceStartIndex = sourceStartIndex;
        KernelsUsed = Array.AsReadOnly(kernelsUsed.ToArray());
    }

    public string FilterName { get; }

    public ReadOnlyCollection<double> Time { get; }

    public ReadOnlyCollection<double> Values { get; }

    public int SourceStartIndex { get; }

    public ReadOnlyCollection<KernelUsage> KernelsUsed { get; }
}
