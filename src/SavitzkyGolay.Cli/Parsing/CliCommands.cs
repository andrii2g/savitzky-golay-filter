using SavitzkyGolay.Core.Configuration;

namespace SavitzkyGolay.Cli.Parsing;

public abstract record CliCommand(bool Verbose);

public sealed record HelpCommand(string? Command) : CliCommand(false);

public sealed record RunCommand(
    SignalKind Signal,
    int Samples,
    double SampleInterval,
    double Noise,
    ulong Seed,
    BoundaryMode Boundary,
    string Output,
    bool Overwrite,
    bool VerboseOutput,
    int Window,
    int Degree,
    bool Derivative,
    int Warmups,
    int Iterations) : CliCommand(VerboseOutput);

public sealed record SuiteCommand(
    int? Samples,
    double? SampleInterval,
    double? Noise,
    ulong Seed,
    BoundaryMode Boundary,
    string Output,
    bool Overwrite,
    bool VerboseOutput) : CliCommand(VerboseOutput);

public sealed record SweepCommand(
    SignalKind Signal,
    int Samples,
    double SampleInterval,
    double Noise,
    ulong Seed,
    BoundaryMode Boundary,
    string Output,
    bool Overwrite,
    bool VerboseOutput,
    IReadOnlyList<int> Windows,
    IReadOnlyList<int> Degrees,
    bool Derivative) : CliCommand(VerboseOutput);

public sealed record CoefficientsCommand(
    int Window,
    int Degree,
    int DerivativeOrder,
    double SampleInterval,
    double EvaluationOffset,
    string Format,
    string? Output,
    bool VerboseOutput) : CliCommand(VerboseOutput);
