using System.Text.Json;
using SavitzkyGolay.Core.Analysis;

namespace SavitzkyGolay.Cli.Reporting;

public static class JsonReportWriter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public static void WriteExperiment(string path, ExperimentResult result)
    {
        var document = new
        {
            schemaVersion = 1,
            id = result.Id,
            configuration = result.Options,
            signal = new
            {
                result.Signal.Name,
                result.Signal.Unit,
                result.Signal.Metadata,
            },
            movingAverage = new { result.MovingAverage.Metrics, result.MovingAverage.Timing },
            savitzkyGolay = new { result.SavitzkyGolay.Metrics, result.SavitzkyGolay.Timing },
            derivation = new
            {
                result.CenteredSmoothingKernel.SampleOffsets,
                result.CenteredSmoothingKernel.EvaluationRow,
                result.CenteredSmoothingKernel.Coefficients,
            },
        };
        File.WriteAllText(path, JsonSerializer.Serialize(document, Options), new UTF8Encoding(false));
    }

    public static void WriteSuite(string path, IReadOnlyList<ExperimentResult> results) =>
        File.WriteAllText(
            path,
            JsonSerializer.Serialize(new
            {
                schemaVersion = 1,
                experiments = results.Select(result => new
                {
                    result.Id,
                    result.Options,
                    metrics = result.SavitzkyGolay.Metrics,
                }),
            }, Options),
            new UTF8Encoding(false));

    public static void WriteSweep(string path, SweepResult sweep) =>
        File.WriteAllText(
            path,
            JsonSerializer.Serialize(new
            {
                schemaVersion = 1,
                results = sweep.Experiments.Select(result => new
                {
                    window = result.Options.Filter.WindowLength,
                    degree = result.Options.Filter.PolynomialDegree,
                    metrics = result.SavitzkyGolay.Metrics,
                    timing = result.SavitzkyGolay.Timing,
                }),
                sweep.Skipped,
            }, Options),
            new UTF8Encoding(false));

    public static string SerializeKernel(SavitzkyGolay.Core.Filtering.DerivedKernel kernel) =>
        JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            kernel.WindowLength,
            kernel.PolynomialDegree,
            kernel.DerivativeOrder,
            kernel.EvaluationOffset,
            kernel.SampleInterval,
            kernel.SampleOffsets,
            kernel.EvaluationRow,
            kernel.RawSolutionRow,
            kernel.Coefficients,
            coefficientSum = kernel.Coefficients.Sum(),
        }, Options);
}
