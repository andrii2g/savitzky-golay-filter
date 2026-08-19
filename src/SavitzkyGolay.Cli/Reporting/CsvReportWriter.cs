using System.Text;
using SavitzkyGolay.Core.Analysis;

namespace SavitzkyGolay.Cli.Reporting;

public static class CsvReportWriter
{
    public static void WriteSamples(string path, ExperimentResult result)
    {
        var builder = new StringBuilder();
        builder.Append("index,time,clean,noisy,moving_average,savitzky_golay,clean_derivative,sg_derivative\n");
        for (var index = 0; index < result.Signal.Time.Count; index++)
        {
            builder.Append(index).Append(',')
                .Append(InvariantText.Number(result.Signal.Time[index])).Append(',')
                .Append(InvariantText.Number(result.Signal.Clean[index])).Append(',')
                .Append(InvariantText.Number(result.Signal.Noisy[index])).Append(',')
                .Append(ValueAt(result.MovingAverage.Trace, index)).Append(',')
                .Append(ValueAt(result.SavitzkyGolay.Trace, index)).Append(',')
                .Append(InvariantText.Number(result.Signal.CleanFirstDerivative[index])).Append(',')
                .Append(result.SavitzkyGolay.Derivative is null ? string.Empty : ValueAt(result.SavitzkyGolay.Derivative, index))
                .Append('\n');
        }

        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(false));
    }

    public static void WriteSweep(string path, SweepResult sweep)
    {
        var builder = new StringBuilder("window,degree,filtered_rmse,peak_height_absolute_error,filtering_microseconds\n");
        foreach (var result in sweep.Experiments)
        {
            builder.Append(result.Options.Filter.WindowLength).Append(',')
                .Append(result.Options.Filter.PolynomialDegree).Append(',')
                .Append(InvariantText.Number(result.SavitzkyGolay.Metrics.FilteredRmse)).Append(',')
                .Append(result.SavitzkyGolay.Metrics.PeakHeightAbsoluteError is { } peak ? InvariantText.Number(Math.Abs(peak)) : string.Empty).Append(',')
                .Append(InvariantText.Number(result.SavitzkyGolay.Timing.FilteringMicroseconds)).Append('\n');
        }

        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(false));
    }

    private static string ValueAt(SavitzkyGolay.Core.Filtering.FilteredTrace trace, int sourceIndex)
    {
        var local = sourceIndex - trace.SourceStartIndex;
        return local >= 0 && local < trace.Values.Count ? InvariantText.Number(trace.Values[local]) : string.Empty;
    }
}
