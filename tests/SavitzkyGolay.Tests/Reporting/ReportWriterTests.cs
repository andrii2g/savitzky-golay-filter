using System.Text.Json;
using System.Xml.Linq;
using SavitzkyGolay.Cli.Parsing;
using SavitzkyGolay.Cli.Reporting;
using SavitzkyGolay.Core.Configuration;

namespace SavitzkyGolay.Tests.Reporting;

public sealed class ReportWriterTests
{
    [Fact]
    public void DerivativeRunProducesParseableOfflineArtifacts()
    {
        var output = UniquePath();
        try
        {
            var command = new RunCommand(
                SignalKind.NarrowPeak, 101, 0.01, 0.12, 42,
                BoundaryMode.Shrink, output, false, false,
                11, 3, true, 0, 1);

            new ReportCoordinator().Run(command);

            var expected = new[]
            {
                "samples.csv", "metrics.json", "signal-comparison.svg", "residuals.svg",
                "coefficients.svg", "derivative.svg", "report.html",
            };
            Assert.All(expected, file => Assert.True(new FileInfo(Path.Combine(output, file)).Length > 0, file));
            using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(output, "metrics.json")));
            Assert.Equal(1, json.RootElement.GetProperty("schemaVersion").GetInt32());
            foreach (var svg in expected.Where(file => file.EndsWith(".svg", StringComparison.Ordinal)))
            {
                var document = XDocument.Load(Path.Combine(output, svg));
                Assert.Equal("svg", document.Root?.Name.LocalName);
                Assert.NotNull(document.Root?.Element(XName.Get("title", "http://www.w3.org/2000/svg")));
                Assert.NotNull(document.Root?.Element(XName.Get("desc", "http://www.w3.org/2000/svg")));
            }

            var html = File.ReadAllText(Path.Combine(output, "report.html"));
            Assert.DoesNotContain("http:", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("https:", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Least-squares derivation", html, StringComparison.Ordinal);
            Assert.Equal(102, File.ReadLines(Path.Combine(output, "samples.csv")).Count());
        }
        finally
        {
            Delete(output);
        }
    }

    [Fact]
    public void ExistingNonemptyOutputRequiresOverwrite()
    {
        var output = UniquePath();
        Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(output, "keep.txt"), "keep");
        try
        {
            var command = new RunCommand(
                SignalKind.Ramp, 21, 0.01, 0, 42,
                BoundaryMode.Shrink, output, false, false,
                5, 2, false, 0, 1);

            Assert.Throws<IOException>(() => new ReportCoordinator().Run(command));
            Assert.Equal("keep", File.ReadAllText(Path.Combine(output, "keep.txt")));
        }
        finally
        {
            Delete(output);
        }
    }

    [Fact]
    public void ConstantPlotProducesFiniteCoordinates()
    {
        var output = UniquePath() + ".svg";
        try
        {
            SvgReportWriter.WriteLinePlot(
                output, "constant", "constant series", "x", "y",
                [new PlotSeries("constant", [0, 1], [2, 2], "black")]);

            var text = File.ReadAllText(output);
            Assert.DoesNotContain("NaN", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Infinity", text, StringComparison.Ordinal);
            _ = XDocument.Load(output);
        }
        finally
        {
            if (File.Exists(output)) File.Delete(output);
        }
    }

    private static string UniquePath() => Path.Combine(Path.GetTempPath(), $"sglab-tests-{Guid.NewGuid():N}");

    private static void Delete(string path)
    {
        if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
    }
}
