# Savitzky–Golay Filter Lab

CLI for deriving Savitzky–Golay smoothing and first-derivative filters from local polynomial least squares. It compares the derived filters with a moving average and measures noise reduction against feature distortion.

The implementation derives every kernel at runtime. It builds the local design matrix, forms the normal equations, and solves them with partial pivoting—there are no stored coefficient tables or runtime numerical packages.

## Demonstration

![Narrow Gaussian peak comparing noisy observations, clean truth, moving average, and Savitzky–Golay smoothing](examples/generated/narrow-peak-demo.svg)

This fixed-seed run uses 1,001 samples, noise standard deviation 0.12, a 21-sample window, degree 3, and shrink boundaries. The moving average achieves lower overall RMSE (0.02842 versus 0.04114), but its peak-height error is much larger (-0.06194 versus -0.01711). The plot demonstrates why smoothing quality must be judged together with feature preservation.

## Features

- Deterministic sine, ramp, narrow Gaussian peak, and temperature-like signals with optional Gaussian noise.
- Savitzky–Golay smoothing and first-derivative estimation.
- Moving-average comparison using the same convolution contract.
- `shrink`, `mirror`, `nearest`, and `valid` boundary handling.
- Configurable window, polynomial degree, sample interval, noise, seed, and derivative settings.
- RMSE, RMS error reduction, peak-height distortion, peak-position error, derivative RMSE, runtime, and throughput metrics.
- Single experiments, a default demonstration suite, parameter sweeps, and coefficient inspection.
- Deterministic CSV, JSON, SVG, and self-contained offline HTML reports.

## Build and test

```bash
dotnet restore
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
```

## CLI

```text
Usage: sglab <run|suite|sweep|coefficients> [options]
```

Run a narrow-peak experiment:

```bash
dotnet run -c Release --project src/SavitzkyGolay.Cli -- \
  run --signal narrow-peak --samples 1001 --dt 0.01 --noise 0.12 \
  --window 11 --degree 3 --seed 42 --boundary shrink \
  --derivative --output artifacts/narrow-peak
```

Generate the default comparison suite:

```bash
dotnet run -c Release --project src/SavitzkyGolay.Cli -- \
  suite --output artifacts/suite
```

Run a parameter sweep:

```bash
dotnet run -c Release --project src/SavitzkyGolay.Cli -- \
  sweep --signal narrow-peak --windows 5,9,15,21 \
  --degrees 2,3,4 --output artifacts/sweep
```

Inspect a derived kernel:

```bash
dotnet run -c Release --project src/SavitzkyGolay.Cli -- \
  coefficients --window 5 --degree 2 --derivative-order 0
```

Use `dotnet run -c Release --project src/SavitzkyGolay.Cli -- <command> --help` for the complete options of a command.

## Reports

The `run`, `suite`, and `sweep` commands write to the selected output directory through a temporary sibling directory, then publish the completed report atomically. Depending on the command, reports contain:

- sampled signal and filtered-series CSV data;
- effective configuration and metrics in JSON;
- signal, residual, derivative, coefficient, or sweep SVG plots;
- a self-contained HTML report with no scripts or network resources.

Generated artifacts belong under the ignored `artifacts/` directory. A committed coefficient-plot example is available at [`examples/generated/coefficient-example.svg`](examples/generated/coefficient-example.svg).

## Project structure

```text
src/
  SavitzkyGolay.Core/   Numerical algorithms, signals, filters, and metrics
  SavitzkyGolay.Cli/    Command parsing and CSV/JSON/SVG/HTML reporting
tests/
  SavitzkyGolay.Tests/  Unit, invariant, integration, and CLI tests
docs/                   Mathematical, CLI, architecture, and test contracts
examples/               Presets and generated examples
```

`SavitzkyGolay.Core` has no console, file-system, JSON, SVG, or HTML concerns. The CLI project owns parsing, reporting, artifacts, and process exit codes.

## How the filter is derived

For offsets `-m..m` and degree `p`, the core builds a Vandermonde-like design matrix `A`. It solves `(AᵀA)X = Aᵀ` using Gaussian elimination with partial pivoting, then applies the polynomial evaluation row to obtain the convolution coefficients. Derivative kernels additionally apply factorial and sample-interval scaling.

Edge locations that need different evaluation coordinates—including `shrink` windows—receive separately derived kernels. Immutable kernels are cached by every input that affects their values.

The normal-equations approach is intentionally compact and educational. It is less numerically robust than QR or SVD for large or poorly conditioned problems, so the implementation validates inputs and rejects singular or near-singular systems.

## Documentation

- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md): components, data flow, and error policy.
- [`docs/MATHEMATICS.md`](docs/MATHEMATICS.md): derivation, boundary evaluation, and invariants.
- [`docs/CLI.md`](docs/CLI.md): commands, options, outputs, and exit codes.
- [`docs/EXPERIMENTS.md`](docs/EXPERIMENTS.md): signals, defaults, metrics, and report contents.
- [`docs/TESTING.md`](docs/TESTING.md): test matrix and numerical tolerances.
- [`docs/ACCEPTANCE.md`](docs/ACCEPTANCE.md): externally observable acceptance scenarios.
