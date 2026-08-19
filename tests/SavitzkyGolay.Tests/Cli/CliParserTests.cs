using SavitzkyGolay.Cli.Parsing;
using SavitzkyGolay.Core.Configuration;

namespace SavitzkyGolay.Tests.Cli;

public sealed class CliParserTests
{
    [Fact]
    public void GlobalAndCommandHelpParse()
    {
        Assert.IsType<HelpCommand>(CliParser.Parse([]));
        Assert.Equal("run", Assert.IsType<HelpCommand>(CliParser.Parse(["run", "--help"])).Command);
    }

    [Fact]
    public void RunAcceptsSeparatedAndEqualsSyntax()
    {
        var command = Assert.IsType<RunCommand>(CliParser.Parse(
            ["run", "--signal=narrow-peak", "--window", "5", "--degree=2", "--dt", "0.5", "--derivative"]));

        Assert.Equal(SignalKind.NarrowPeak, command.Signal);
        Assert.Equal(0.5, command.SampleInterval);
        Assert.True(command.Derivative);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    public void InvalidNumericTextIsRejected(string text)
    {
        Assert.Throws<CliParseException>(() => CliParser.Parse(["run", "--signal", "sine", "--dt", text]));
    }

    [Fact]
    public void DuplicateScalarIsRejected()
    {
        Assert.Throws<CliParseException>(() => CliParser.Parse(
            ["run", "--signal", "sine", "--window", "5", "--window", "7"]));
    }

    [Fact]
    public void UnknownOptionAndPositionalTextAreRejected()
    {
        Assert.Throws<CliParseException>(() => CliParser.Parse(["run", "--signal", "sine", "--wat", "1"]));
        Assert.Throws<CliParseException>(() => CliParser.Parse(["run", "sine"]));
    }

    [Fact]
    public void SweepRejectsDuplicateAndEmptyListElements()
    {
        Assert.Throws<CliParseException>(() => CliParser.Parse(
            ["sweep", "--signal", "sine", "--windows", "5,5"]));
        Assert.Throws<CliParseException>(() => CliParser.Parse(
            ["sweep", "--signal", "sine", "--windows", "5,,9"]));
    }

    [Fact]
    public void CoefficientsRequiresWindowAndDegree()
    {
        Assert.Throws<CliParseException>(() => CliParser.Parse(["coefficients", "--window", "5"]));
    }
}
