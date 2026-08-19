using SavitzkyGolay.Cli;
using SavitzkyGolay.Cli.Parsing;
using SavitzkyGolay.Core.Configuration;

namespace SavitzkyGolay.Tests.Cli;

public sealed class EndToEndCommandTests
{
    [Fact]
    public void SuiteCreatesFourReportsAndSummary()
    {
        var output = UniquePath();
        try
        {
            var exit = CommandExecution.Execute(new SuiteCommand(
                31, null, 0.01, 42, BoundaryMode.Shrink, output, false, false));

            Assert.Equal(0, exit);
            Assert.True(File.Exists(Path.Combine(output, "summary.json")));
            Assert.True(File.Exists(Path.Combine(output, "index.html")));
            Assert.All(new[] { "sine", "ramp", "narrow-peak", "temperature" },
                id => Assert.True(File.Exists(Path.Combine(output, id, "report.html")), id));
        }
        finally
        {
            Delete(output);
        }
    }

    [Fact]
    public void SweepCreatesOrderedMachineReadableOutputsAndPairDirectories()
    {
        var output = UniquePath();
        try
        {
            var exit = CommandExecution.Execute(new SweepCommand(
                SignalKind.NarrowPeak, 31, 0.01, 0.12, 42,
                BoundaryMode.Shrink, output, false, false,
                [5, 9], [2, 3], false));

            Assert.Equal(0, exit);
            Assert.True(File.Exists(Path.Combine(output, "sweep.csv")));
            Assert.True(File.Exists(Path.Combine(output, "sweep.json")));
            Assert.True(File.Exists(Path.Combine(output, "tradeoff.svg")));
            Assert.Equal(5, File.ReadLines(Path.Combine(output, "sweep.csv")).Count());
            Assert.True(Directory.Exists(Path.Combine(output, "w5-p2")));
            Assert.True(Directory.Exists(Path.Combine(output, "w9-p3")));
        }
        finally
        {
            Delete(output);
        }
    }

    [Fact]
    public void CoefficientsWritesSelectedFormatAndSvg()
    {
        var directory = UniquePath();
        Directory.CreateDirectory(directory);
        var output = Path.Combine(directory, "kernel.json");
        try
        {
            var exit = CommandExecution.Execute(new CoefficientsCommand(5, 2, 0, 1, 0, "json", output, false));

            Assert.Equal(0, exit);
            Assert.True(File.Exists(output));
            Assert.True(File.Exists(Path.Combine(directory, "kernel.svg")));
        }
        finally
        {
            Delete(directory);
        }
    }

    private static string UniquePath() => Path.Combine(Path.GetTempPath(), $"sglab-e2e-{Guid.NewGuid():N}");

    private static void Delete(string path)
    {
        if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
    }
}
