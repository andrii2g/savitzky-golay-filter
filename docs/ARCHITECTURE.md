# Architecture

## Dependency direction

```mermaid
flowchart TD
    CLI["CLI parsing"] --> Runner["Experiment runner"]
    Reports["CSV / JSON / SVG / HTML"] --> Results["Experiment results"]
    Runner --> Signals["Clean and noisy signals"]
    Runner --> Filters["MA and SG filters"]
    Filters --> Kernel["Kernel derivation"]
    Kernel --> LA["Dense linear algebra"]
    Runner --> Metrics["Metrics"]
```

`SavitzkyGolay.Core` contains Runner, Results, Signals, Filters, Kernel, Linear Algebra, and Metrics. `SavitzkyGolay.Cli` contains only command parsing, terminal presentation, artifact writing, and composition.

## Required core types

Names may change slightly, but responsibilities and data must remain.

### Configuration

```csharp
public enum SignalKind { Sine, Ramp, NarrowPeak, Temperature }
public enum BoundaryMode { Shrink, Mirror, Nearest, Valid }

public sealed record SignalOptions(
    SignalKind Kind,
    int SampleCount,
    double SampleInterval,
    double NoiseStandardDeviation,
    ulong Seed);

public sealed record FilterOptions(
    int WindowLength,
    int PolynomialDegree,
    BoundaryMode BoundaryMode,
    bool EstimateFirstDerivative);

public sealed record RuntimeOptions(int WarmupCount, int MeasurementIterations);
public sealed record ExperimentOptions(
    SignalOptions Signal,
    FilterOptions Filter,
    RuntimeOptions Runtime);
```

Signal-specific parameters may be represented by validated records or a discriminated hierarchy. Avoid a single bag of nullable values.

### Signal data

```csharp
public sealed record SignalTrace(
    string Name,
    string Unit,
    double SampleInterval,
    double[] Time,
    double[] Clean,
    double[] Noisy,
    double[]? CleanFirstDerivative,
    SignalMetadata Metadata);
```

Arrays must have equal lengths and be privately copied or treated as owned immutable buffers. `SignalMetadata` contains formula parameters and, where meaningful, expected peak time/value.

### Coefficients

```csharp
public sealed record KernelRequest(
    IReadOnlyList<double> SampleOffsets,
    int PolynomialDegree,
    int DerivativeOrder,
    double EvaluationOffset,
    double SampleInterval);

public sealed record DerivedKernel(
    double[] Coefficients,
    int WindowLength,
    int PolynomialDegree,
    int DerivativeOrder,
    double EvaluationOffset,
    double SampleInterval,
    double[,] DesignMatrix,
    double[,] GramMatrix);
```

Design and Gram matrices are included for the `coefficients` explanation. If retaining them on every cached kernel is undesirable, expose a separate derivation-details result while keeping the computation identical.

### Filter output

```csharp
public sealed record FilteredTrace(
    string FilterName,
    double[] Time,
    double[] Values,
    int SourceStartIndex,
    IReadOnlyList<KernelUsage> KernelsUsed);
```

`KernelUsage` identifies sample range, evaluation offset, effective degree, and kernel. Deduplicate equivalent kernels in reports.

### Metrics and results

```csharp
public sealed record AccuracyMetrics(
    double RawRmse,
    double FilteredRmse,
    double? ErrorReductionRatio,
    double? ErrorReductionDecibels,
    string ErrorReductionStatus,
    double? PeakHeightAbsoluteError,
    double? PeakHeightRelativePercent,
    int? PeakPositionErrorSamples,
    double? PeakPositionErrorTime,
    double? DerivativeRmse);

public sealed record TimingMetrics(
    double CoefficientDerivationMicroseconds,
    double FilteringMicroseconds,
    double SamplesPerSecond,
    int Iterations);
```

`ErrorReductionStatus` is `finite`, `both-zero`, `perfect-reconstruction`, or
`no-raw-error`. The ratio and decibel values are `null` for `perfect-reconstruction`;
decibels are also `null` for `no-raw-error`, so JSON
never needs non-standard infinity values.

Separate moving-average and SG result records may share these value types. Runtime measurements use median elapsed time across iterations to reduce outlier influence.

## Core services

| Service | Responsibility | Must not do |
| --- | --- | --- |
| `DenseLinearSolver` | Solve square systems with multiple RHS columns | Invert matrices, log, allocate per elimination cell |
| `SavitzkyGolayKernelFactory` | Validate and derive immutable kernels | Store lookup tables |
| `MovingAverageFilter` | Apply equal weights with boundary policy | Special-case metrics |
| `SavitzkyGolayFilter` | Obtain and apply derived kernels | Generate signals or write files |
| `SignalGenerator` | Produce truth, derivative truth, and observation | Use wall-clock seeds |
| `MetricsCalculator` | Compare aligned arrays | Guess alignment |
| `ExperimentRunner` | Coordinate pure components | Use console or filesystem |

## Filtering alignment

- `Mirror`, `Nearest`, and `Shrink` return one value per input sample with identical time coordinates.
- `Valid` returns `N-W+1` centered results, starts at source index `m`, and ends at `N-m-1`.
- Metrics compare only times present in the filtered result. Raw RMSE for a filter comparison is recomputed over exactly the same aligned domain.
- A derivative result has the same alignment as its corresponding smoothing result.

## Kernel caching

Use a thread-safe or ordinary dictionary owned by the factory; the CLI is single-threaded, so complex concurrency is unnecessary. A cache key must compare the complete ordered offset sequence and bitwise-stable scalar inputs. The standard centered case can use `(window, degree, derivative, dt)`. Edge cases additionally include evaluation position and actual offsets.

Return copies or read-only immutable arrays so callers cannot corrupt cached kernels.

## Failure model and exit codes

Core throws:

- `ArgumentException` for invalid mathematical requests;
- `InvalidOperationException` for singular/ill-conditioned derived systems or impossible internal state;
- no custom exception hierarchy is required.

CLI maps failures to:

| Exit | Meaning |
| ---: | --- |
| 0 | Success |
| 2 | Command syntax or validation error |
| 3 | Numerical failure |
| 4 | File/reporting failure |
| 1 | Unexpected internal failure |

Expected user errors print one-line messages plus a help hint to stderr. Unexpected errors may include a stack trace only when `--verbose` is present.

## Artifact transaction

Write a run into `<output>.tmp-<process-id>`, then rename it to the requested directory after all files succeed. Refuse to overwrite an existing non-empty target unless `--overwrite` is supplied. With `--overwrite`, remove only the resolved requested target after validating it is neither a root nor the current working directory.

## Determinism

Given identical options, clean samples, noisy samples, kernels, filtered samples, metrics other than timing, CSV, JSON excluding timing, and SVG geometry must be identical. Timestamps must not appear in deterministic artifact content. Runtime measurements are explicitly nondeterministic.
