using System.Globalization;
using System.Text;
using SavitzkyGolay.Cli.Parsing;
using SavitzkyGolay.Core.Analysis;
using SavitzkyGolay.Core.Configuration;
using SavitzkyGolay.Core.Filtering;

namespace SavitzkyGolay.Cli.Reporting;

public sealed class ReportCoordinator
{
    private readonly ExperimentRunner runner = new();

    public void Run(RunCommand command)
    {
        var options = new ExperimentOptions(
            new SignalOptions(command.Signal, command.Samples, command.SampleInterval, command.Noise, command.Seed),
            new FilterOptions(command.Window, command.Degree, command.Boundary, command.Derivative),
            new RuntimeOptions(command.Warmups, command.Iterations));
        var result = runner.Run(options);
        ArtifactTransaction.WriteDirectory(command.Output, command.Overwrite, directory =>
            WriteExperimentFiles(directory, result, Reproduction(command)));
        PrintSummary(result, Path.GetFullPath(command.Output));
    }

    public void Suite(SuiteCommand command)
    {
        var defaults = runner.RunSuite(new RuntimeOptions(1, 15));
        var results = defaults.Select(item =>
        {
            var signal = item.Options.Signal with
            {
                SampleCount = command.Samples ?? item.Options.Signal.SampleCount,
                SampleInterval = command.SampleInterval ?? item.Options.Signal.SampleInterval,
                NoiseStandardDeviation = command.Noise ?? item.Options.Signal.NoiseStandardDeviation,
                Seed = command.Seed,
            };
            var filter = item.Options.Filter with { BoundaryMode = command.Boundary };
            return runner.Run(new ExperimentOptions(signal, filter, item.Options.Runtime));
        }).ToArray();

        ArtifactTransaction.WriteDirectory(command.Output, command.Overwrite, directory =>
        {
            foreach (var result in results)
            {
                var child = Path.Combine(directory, result.Id);
                Directory.CreateDirectory(child);
                WriteExperimentFiles(child, result, $"sglab run --signal {result.Id} --samples {result.Options.Signal.SampleCount} --dt {InvariantText.Number(result.Options.Signal.SampleInterval)} --noise {InvariantText.Number(result.Options.Signal.NoiseStandardDeviation)} --window {result.Options.Filter.WindowLength} --degree {result.Options.Filter.PolynomialDegree} --seed {result.Options.Signal.Seed} --boundary {result.Options.Filter.BoundaryMode.ToString().ToLowerInvariant()} --derivative --output artifacts/{result.Id}");
            }

            JsonReportWriter.WriteSuite(Path.Combine(directory, "summary.json"), results);
            HtmlReportWriter.WriteIndex(
                Path.Combine(directory, "index.html"),
                "Savitzky-Golay default suite",
                results.Select(result => ($"{result.Id}/report.html", result.Signal.Name, $"SG RMSE {InvariantText.PlotNumber(result.SavitzkyGolay.Metrics.FilteredRmse)}")));
        });
        Console.Out.WriteLine($"suite reports: {Path.GetFullPath(command.Output)}");
    }

    public void Sweep(SweepCommand command)
    {
        var signal = new SignalOptions(command.Signal, command.Samples, command.SampleInterval, command.Noise, command.Seed);
        var sweep = runner.RunSweep(signal, command.Windows, command.Degrees, command.Boundary, new RuntimeOptions(1, 15), command.Derivative);
        ArtifactTransaction.WriteDirectory(command.Output, command.Overwrite, directory =>
        {
            foreach (var result in sweep.Experiments)
            {
                var name = $"w{result.Options.Filter.WindowLength}-p{result.Options.Filter.PolynomialDegree}";
                var child = Path.Combine(directory, name);
                Directory.CreateDirectory(child);
                WriteExperimentFiles(child, result, $"sglab sweep --signal {result.Id} --windows {result.Options.Filter.WindowLength} --degrees {result.Options.Filter.PolynomialDegree} --seed {result.Options.Signal.Seed} --output artifacts/sweep");
            }

            CsvReportWriter.WriteSweep(Path.Combine(directory, "sweep.csv"), sweep);
            JsonReportWriter.WriteSweep(Path.Combine(directory, "sweep.json"), sweep);
            SvgReportWriter.WriteSweep(Path.Combine(directory, "tradeoff.svg"), sweep);
            HtmlReportWriter.WriteIndex(
                Path.Combine(directory, "index.html"),
                "Savitzky-Golay parameter sweep",
                sweep.Experiments.Select(result =>
                {
                    var name = $"w{result.Options.Filter.WindowLength}-p{result.Options.Filter.PolynomialDegree}";
                    var peak = result.SavitzkyGolay.Metrics.PeakHeightAbsoluteError;
                    var detail = $"RMSE {InvariantText.PlotNumber(result.SavitzkyGolay.Metrics.FilteredRmse)}; peak distortion {(peak is null ? "n/a" : InvariantText.PlotNumber(Math.Abs(peak.Value)))}";
                    return ($"{name}/report.html", name, detail);
                }).Append(("tradeoff.svg", "Trade-off plot", "Filtered RMSE versus feature distortion")));
        });
        foreach (var skip in sweep.Skipped)
        {
            Console.Out.WriteLine($"skipped W{skip.WindowLength}/P{skip.PolynomialDegree}: {skip.Reason}");
        }
        Console.Out.WriteLine($"sweep reports: {Path.GetFullPath(command.Output)}");
    }

    public void Coefficients(CoefficientsCommand command)
    {
        var offsets = SavitzkyGolayKernelFactory.CenteredOffsets(command.Window);
        var kernel = runner.Coefficients(new KernelRequest(
            offsets,
            command.Degree,
            command.DerivativeOrder,
            command.EvaluationOffset,
            command.SampleInterval));
        var text = command.Format == "json" ? JsonReportWriter.SerializeKernel(kernel) : KernelText(kernel);
        Console.Out.WriteLine(text);
        if (command.Output is null)
        {
            return;
        }

        var output = Path.GetFullPath(command.Output);
        if (File.Exists(output))
        {
            throw new IOException($"output file already exists: {output}.");
        }

        var parent = Path.GetDirectoryName(output);
        if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
        File.WriteAllText(output, text + "\n", new UTF8Encoding(false));
        var svg = Path.Combine(parent ?? Environment.CurrentDirectory, $"{Path.GetFileNameWithoutExtension(output)}.svg");
        SvgReportWriter.WriteCoefficientPlot(svg, $"W{command.Window}/P{command.Degree}/D{command.DerivativeOrder} coefficients", kernel.Coefficients);
    }

    private static void WriteExperimentFiles(string directory, ExperimentResult result, string reproductionCommand)
    {
        CsvReportWriter.WriteSamples(Path.Combine(directory, "samples.csv"), result);
        JsonReportWriter.WriteExperiment(Path.Combine(directory, "metrics.json"), result);
        SvgReportWriter.WriteLinePlot(
            Path.Combine(directory, "signal-comparison.svg"),
            $"{result.Signal.Name}: signal comparison",
            "Clean truth, noisy observation, moving average, and derived Savitzky-Golay smoothing.",
            "time",
            result.Signal.Unit,
            [
                new PlotSeries("clean", result.Signal.Time, result.Signal.Clean, "#111111"),
                new PlotSeries("noisy", result.Signal.Time, result.Signal.Noisy, "#999999", "2 5"),
                new PlotSeries("moving average", result.MovingAverage.Trace.Time, result.MovingAverage.Trace.Values, "#d55e00", "8 4"),
                new PlotSeries("Savitzky-Golay", result.SavitzkyGolay.Trace.Time, result.SavitzkyGolay.Trace.Values, "#0072b2"),
            ]);
        SvgReportWriter.WriteLinePlot(
            Path.Combine(directory, "residuals.svg"),
            $"{result.Signal.Name}: residuals",
            "Errors relative to aligned clean truth; zero is unbiased reconstruction.",
            "time",
            "residual",
            [
                Residual("noisy-clean", result.Signal.Noisy, 0, result.Signal.Time, result.Signal.Clean, "#999999", "2 5"),
                Residual("MA-clean", result.MovingAverage.Trace.Values, 0, result.MovingAverage.Trace.Time, result.Signal.Clean, "#d55e00", "8 4", result.MovingAverage.Trace.SourceStartIndex),
                Residual("SG-clean", result.SavitzkyGolay.Trace.Values, 0, result.SavitzkyGolay.Trace.Time, result.Signal.Clean, "#0072b2", string.Empty, result.SavitzkyGolay.Trace.SourceStartIndex),
            ]);
        CoefficientComparisonSvgWriter.Write(
            Path.Combine(directory, "coefficients.svg"),
            Enumerable.Repeat(1.0 / result.Options.Filter.WindowLength, result.Options.Filter.WindowLength).ToArray(),
            result.CenteredSmoothingKernel.Coefficients);
        if (result.SavitzkyGolay.Derivative is { } derivative)
        {
            var truth = result.Signal.CleanFirstDerivative.Skip(derivative.SourceStartIndex).Take(derivative.Values.Count).ToArray();
            SvgReportWriter.WriteLinePlot(
                Path.Combine(directory, "derivative.svg"),
                $"{result.Signal.Name}: first derivative",
                "Analytical first derivative and Savitzky-Golay estimate.",
                "time",
                $"{result.Signal.Unit}/time",
                [
                    new PlotSeries("analytical", derivative.Time, truth, "#111111"),
                    new PlotSeries("SG estimate", derivative.Time, derivative.Values, "#009e73", "8 4"),
                ]);
        }

        HtmlReportWriter.WriteExperiment(Path.Combine(directory, "report.html"), result, reproductionCommand);
    }

    private static PlotSeries Residual(
        string name,
        IReadOnlyList<double> values,
        int valuesStart,
        IReadOnlyList<double> time,
        IReadOnlyList<double> clean,
        string color,
        string dash,
        int cleanStart = 0)
    {
        var residual = new double[time.Count];
        for (var index = 0; index < residual.Length; index++)
        {
            residual[index] = values[valuesStart + index] - clean[cleanStart + index];
        }
        return new PlotSeries(name, time, residual, color, dash);
    }

    private static string KernelText(DerivedKernel kernel)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"window: {kernel.WindowLength}")
            .AppendLine($"degree: {kernel.PolynomialDegree}")
            .AppendLine($"derivative order: {kernel.DerivativeOrder}")
            .AppendLine($"dt: {InvariantText.Number(kernel.SampleInterval)}")
            .AppendLine($"evaluation offset: {InvariantText.Number(kernel.EvaluationOffset)}")
            .AppendLine($"offsets: {string.Join(" ", kernel.SampleOffsets.Select(InvariantText.Number))}")
            .AppendLine("design matrix:")
            .Append(MatrixText(kernel.GetDesignMatrix()))
            .AppendLine("Gram matrix:")
            .Append(MatrixText(kernel.GetGramMatrix()))
            .AppendLine($"evaluation row: {string.Join(" ", kernel.EvaluationRow.Select(InvariantText.Number))}")
            .AppendLine($"raw solution row: {string.Join(" ", kernel.RawSolutionRow.Select(InvariantText.Number))}")
            .AppendLine($"coefficients: {string.Join(" ", kernel.Coefficients.Select(InvariantText.Number))}")
            .AppendLine($"sum: {InvariantText.Number(kernel.Coefficients.Sum())}")
            .AppendLine($"symmetry error: {InvariantText.Number(SymmetryError(kernel.Coefficients, kernel.DerivativeOrder == 1))}")
            .AppendLine($"polynomial reproduction maximum error: {InvariantText.Number(ReproductionError(kernel))}");
        return builder.ToString().TrimEnd();
    }

    private static string MatrixText(SavitzkyGolay.Core.LinearAlgebra.DenseMatrix matrix)
    {
        var builder = new StringBuilder();
        for (var row = 0; row < matrix.Rows; row++)
        {
            builder.AppendLine(string.Join(" ", Enumerable.Range(0, matrix.Columns).Select(column => InvariantText.Number(matrix[row, column]))));
        }
        return builder.ToString();
    }

    private static double SymmetryError(IReadOnlyList<double> coefficients, bool antisymmetric)
    {
        var maximum = 0.0;
        for (var index = 0; index < coefficients.Count; index++)
        {
            var expected = antisymmetric ? -coefficients[^(index + 1)] : coefficients[^(index + 1)];
            maximum = Math.Max(maximum, Math.Abs(coefficients[index] - expected));
        }
        return maximum;
    }

    private static double ReproductionError(DerivedKernel kernel)
    {
        var maximum = 0.0;
        for (var degree = 0; degree <= kernel.PolynomialDegree; degree++)
        {
            var values = kernel.SampleOffsets.Select(offset => Math.Pow(offset, degree)).ToArray();
            var actual = kernel.Coefficients.Select((coefficient, index) => coefficient * values[index]).Sum();
            var expected = kernel.DerivativeOrder == 0
                ? Math.Pow(kernel.EvaluationOffset, degree)
                : degree == 0 ? 0 : degree * Math.Pow(kernel.EvaluationOffset, degree - 1) / kernel.SampleInterval;
            maximum = Math.Max(maximum, Math.Abs(actual - expected));
        }
        return maximum;
    }

    private static string Reproduction(RunCommand command) => string.Create(
        CultureInfo.InvariantCulture,
        $"sglab run --signal {Signal(command.Signal)} --samples {command.Samples} --dt {command.SampleInterval} --noise {command.Noise} --window {command.Window} --degree {command.Degree} --seed {command.Seed} --boundary {command.Boundary.ToString().ToLowerInvariant()}{(command.Derivative ? " --derivative" : string.Empty)} --output {command.Output}");

    private static string Signal(SignalKind kind) => kind == SignalKind.NarrowPeak ? "narrow-peak" : kind.ToString().ToLowerInvariant();

    private static void PrintSummary(ExperimentResult result, string output)
    {
        Console.Out.WriteLine($"signal={result.Id} samples={result.Options.Signal.SampleCount} dt={InvariantText.Number(result.Options.Signal.SampleInterval)} window={result.Options.Filter.WindowLength} degree={result.Options.Filter.PolynomialDegree} boundary={result.Options.Filter.BoundaryMode.ToString().ToLowerInvariant()}");
        Console.Out.WriteLine("trace            rmse          reduction     peak-error     runtime-us");
        Console.Out.WriteLine($"moving-average   {InvariantText.PlotNumber(result.MovingAverage.Metrics.FilteredRmse),-13} {Display(result.MovingAverage.Metrics.ErrorReductionRatio),-13} {Display(result.MovingAverage.Metrics.PeakHeightAbsoluteError),-14} {InvariantText.PlotNumber(result.MovingAverage.Timing.FilteringMicroseconds)}");
        Console.Out.WriteLine($"savitzky-golay   {InvariantText.PlotNumber(result.SavitzkyGolay.Metrics.FilteredRmse),-13} {Display(result.SavitzkyGolay.Metrics.ErrorReductionRatio),-13} {Display(result.SavitzkyGolay.Metrics.PeakHeightAbsoluteError),-14} {InvariantText.PlotNumber(result.SavitzkyGolay.Timing.FilteringMicroseconds)}");
        if (result.SavitzkyGolay.Metrics.DerivativeRmse is { } derivative)
        {
            Console.Out.WriteLine($"sg-derivative    {InvariantText.PlotNumber(derivative)}");
        }
        Console.Out.WriteLine($"artifacts: {output}");
    }

    private static string Display(double? value) => value is null ? "n/a" : InvariantText.PlotNumber(value.Value);
}
