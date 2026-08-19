using System.Net;
using System.Text;
using SavitzkyGolay.Core.Analysis;
using SavitzkyGolay.Core.LinearAlgebra;

namespace SavitzkyGolay.Cli.Reporting;

public static class HtmlReportWriter
{
    public static void WriteExperiment(string path, ExperimentResult result, string reproductionCommand)
    {
        var options = result.Options;
        var observation = Observation(result);
        var html = $$"""
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
            <title>{{Encode(result.Signal.Name)}} - Savitzky-Golay Filter Lab</title>
            <style>body{font-family:system-ui,sans-serif;max-width:1100px;margin:auto;padding:2rem;color:#202124}table{border-collapse:collapse;width:100%}th,td{border:1px solid #bbb;padding:.45rem;text-align:right}th:first-child,td:first-child{text-align:left}img{max-width:100%;height:auto;border:1px solid #ddd;margin:1rem 0}code,pre{background:#f5f5f5;padding:.2rem .35rem}pre{overflow:auto}.note{border-left:5px solid #0072b2;padding:1rem;background:#eef7fb}</style></head>
            <body>
            <h1>{{Encode(result.Signal.Name)}} filter comparison</h1>
            <p class="note"><strong>Educational question:</strong> How can filters with similar RMS error reduction preserve a narrow or changing feature differently?</p>
            <h2>Effective configuration</h2>
            <table><tr><th>Signal</th><td>{{Encode(result.Id)}}</td></tr><tr><th>Samples</th><td>{{options.Signal.SampleCount}}</td></tr><tr><th>dt</th><td>{{InvariantText.Number(options.Signal.SampleInterval)}}</td></tr><tr><th>Noise sigma</th><td>{{InvariantText.Number(options.Signal.NoiseStandardDeviation)}}</td></tr><tr><th>Seed</th><td>{{options.Signal.Seed}}</td></tr><tr><th>Window / degree</th><td>{{options.Filter.WindowLength}} / {{options.Filter.PolynomialDegree}}</td></tr><tr><th>Boundary</th><td>{{options.Filter.BoundaryMode}}</td></tr><tr><th>Derivative</th><td>{{options.Filter.EstimateFirstDerivative}}</td></tr></table>
            <h2>Metrics</h2>
            <p>RMSE compares each emitted trace with aligned clean truth. Error reduction is raw RMSE divided by filtered RMSE. Peak distortion is filtered peak minus clean peak; position uses the first maximum. Timings are indicative medians, not formal benchmarks.</p>
            {{MetricsTable(result)}}
            <p class="note">{{Encode(observation)}}</p>
            <h2>Signal and residuals</h2><img src="signal-comparison.svg" alt="Clean, noisy, moving-average, and Savitzky-Golay traces"><img src="residuals.svg" alt="Residual traces against clean truth">
            <h2>Centered kernels</h2><img src="coefficients.svg" alt="Moving-average and Savitzky-Golay coefficient stem plot">
            {{(result.SavitzkyGolay.Derivative is null ? string.Empty : "<h2>First derivative</h2><img src=\"derivative.svg\" alt=\"Analytical and estimated first derivative\">")}}
            <h2>Least-squares derivation</h2>
            <p>The design matrix uses integer sample offsets. The implementation forms <code>A^T A</code>, solves <code>(A^T A)X=A^T</code> with partial pivoting, and multiplies the evaluation row by <code>X</code>. It never stores a kernel table or forms an explicit inverse.</p>
            <h3>Design matrix A</h3>{{MatrixTable(result.CenteredSmoothingKernel.GetDesignMatrix())}}
            <h3>Gram matrix A<sup>T</sup>A</h3>{{MatrixTable(result.CenteredSmoothingKernel.GetGramMatrix())}}
            <h3>Final centered SG kernel</h3><pre>{{Encode(string.Join(", ", result.CenteredSmoothingKernel.Coefficients.Select(InvariantText.Number)))}}</pre>
            <h2>Limitations</h2><p>Uniform sampling is required. Normal equations square the design matrix condition number, so the CLI bounds degree and window; QR factorization is the natural future improvement. Timings depend on the current machine and runtime.</p>
            <h2>Reproduce</h2><pre>{{Encode(reproductionCommand)}}</pre>
            </body></html>
            """;
        File.WriteAllText(path, html.Replace("\r\n", "\n", StringComparison.Ordinal), new UTF8Encoding(false));
    }

    public static void WriteIndex(string path, string title, IEnumerable<(string Link, string Label, string Detail)> rows)
    {
        var body = string.Join("\n", rows.Select(row => $"<tr><td><a href=\"{Encode(row.Link)}\">{Encode(row.Label)}</a></td><td>{Encode(row.Detail)}</td></tr>"));
        var html = $"<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>{Encode(title)}</title><style>body{{font-family:system-ui;max-width:1000px;margin:auto;padding:2rem}}table{{border-collapse:collapse;width:100%}}td,th{{border:1px solid #bbb;padding:.5rem}}</style></head><body><h1>{Encode(title)}</h1><table><tr><th>Report</th><th>Summary</th></tr>{body}</table></body></html>";
        File.WriteAllText(path, html, new UTF8Encoding(false));
    }

    private static string MetricsTable(ExperimentResult result) => $"""
        <table><tr><th>Trace</th><th>RMSE</th><th>Error reduction</th><th>Peak height error</th><th>Peak position samples</th><th>Runtime us</th></tr>
        <tr><td>Moving average</td><td>{N(result.MovingAverage.Metrics.FilteredRmse)}</td><td>{N(result.MovingAverage.Metrics.ErrorReductionRatio)}</td><td>{N(result.MovingAverage.Metrics.PeakHeightAbsoluteError)}</td><td>{N(result.MovingAverage.Metrics.PeakPositionErrorSamples)}</td><td>{N(result.MovingAverage.Timing.FilteringMicroseconds)}</td></tr>
        <tr><td>Savitzky-Golay</td><td>{N(result.SavitzkyGolay.Metrics.FilteredRmse)}</td><td>{N(result.SavitzkyGolay.Metrics.ErrorReductionRatio)}</td><td>{N(result.SavitzkyGolay.Metrics.PeakHeightAbsoluteError)}</td><td>{N(result.SavitzkyGolay.Metrics.PeakPositionErrorSamples)}</td><td>{N(result.SavitzkyGolay.Timing.FilteringMicroseconds)}</td></tr></table>
        """;

    private static string Observation(ExperimentResult result)
    {
        var ma = result.MovingAverage.Metrics;
        var sg = result.SavitzkyGolay.Metrics;
        if (ma.PeakHeightAbsoluteError is { } maPeak && sg.PeakHeightAbsoluteError is { } sgPeak)
        {
            var preservation = Math.Abs(sgPeak) < Math.Abs(maPeak) ? "Savitzky-Golay" : "the moving average";
            return $"For this configured run, {preservation} has the smaller absolute peak-height distortion. RMSE alone does not establish feature preservation: MA RMSE={N(ma.FilteredRmse)}, SG RMSE={N(sg.FilteredRmse)}.";
        }

        return $"For this configured run, MA RMSE={N(ma.FilteredRmse)} and SG RMSE={N(sg.FilteredRmse)}. Peak metrics are not applicable, so no peak-preservation claim is made.";
    }

    private static string MatrixTable(DenseMatrix matrix)
    {
        var builder = new StringBuilder("<table>");
        for (var row = 0; row < matrix.Rows; row++)
        {
            builder.Append("<tr>");
            for (var column = 0; column < matrix.Columns; column++)
            {
                builder.Append("<td>").Append(Encode(InvariantText.Number(matrix[row, column]))).Append("</td>");
            }
            builder.Append("</tr>");
        }
        return builder.Append("</table>").ToString();
    }

    private static string N(double? value) => value is null ? "n/a" : InvariantText.PlotNumber(value.Value);

    private static string N(int? value) => value?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "n/a";

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
