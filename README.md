# Savitzky–Golay Filter Lab

An educational .NET 10 laboratory that derives Savitzky–Golay smoothing and first-derivative convolution coefficients from local polynomial least squares, compares them with a moving average, and quantifies noise reduction versus signal distortion.

The repository implements the bounded MVP governed by `AGENTS.md`, `PLAN.md`, and `docs/ACCEPTANCE.md`.

## Learning goal

The project must show that a Savitzky–Golay filter is not a table of mysterious coefficients. For every requested odd window and polynomial degree, the application constructs a local polynomial design matrix, solves the least-squares projection, extracts a convolution row, and then displays the resulting coefficients beside the filtered signal.

The main experiment compares filters that can achieve similar apparent noise reduction but cause very different peak-height and feature-position distortion.

## MVP capabilities

- Generate deterministic clean and noisy sine, ramp, narrow Gaussian peak, and temperature-like sensor traces.
- Apply a moving average and a derived Savitzky–Golay smoother.
- Derive centered and edge coefficients from the design matrix; do not embed coefficient tables.
- Optionally estimate the first derivative.
- Support configurable odd window sizes, polynomial degree, sample count, sample interval, noise standard deviation, random seed, and boundary mode.
- Measure RMSE, effective RMS error reduction, peak-height distortion, peak-position error, derivative RMSE, coefficient-derivation time, filter runtime, and throughput.
- Export CSV data, standalone SVG plots, a JSON metrics file, and a self-contained HTML report.
- Run one experiment, the default suite, a parameter sweep, or coefficient inspection from the CLI.

## Non-goals

- Live sensors, serial ports, MQTT, streaming, or online filtering.
- Irregular timestamps, missing samples, multidimensional data, or adaptive filters.
- GUI, web server, database, or JavaScript charting.
- External linear-algebra, plotting, command-line, or benchmarking packages.
- Production DSP claims or a full frequency-response laboratory.

## Repository layout

```text
savitzky-golay-filter/
├── .github/workflows/ci.yml
├── .gitattributes
├── .editorconfig
├── .gitignore
├── AGENTS.md
├── README.md
├── LICENSE
├── Directory.Build.props
├── SavitzkyGolayFilterLab.slnx
├── src/
│   ├── SavitzkyGolay.Core/
│   │   ├── Analysis/
│   │   ├── Configuration/
│   │   ├── Filtering/
│   │   ├── LinearAlgebra/
│   │   └── Signals/
│   └── SavitzkyGolay.Cli/
│       └── Reporting/
├── tests/
│   └── SavitzkyGolay.Tests/
├── docs/
│   ├── ARCHITECTURE.md
│   ├── MATHEMATICS.md
│   ├── CLI.md
│   ├── EXPERIMENTS.md
│   ├── TESTING.md
│   └── ACCEPTANCE.md
└── examples/
    ├── generated/
    │   └── coefficient-example.svg
    └── presets/
        └── narrow-peak.json
```

## Required projects

| Project | Target | Purpose |
| --- | --- | --- |
| `SavitzkyGolay.Core` | `net10.0` | Numerical algorithms, signals, filters, metrics, and experiment orchestration |
| `SavitzkyGolay.Cli` | `net10.0` executable | CLI parsing, terminal output, CSV/JSON/SVG/HTML reporting |
| `SavitzkyGolay.Tests` | `net10.0` | Unit, invariant, integration, snapshot-structure, and deterministic regression tests |

The core project must not reference the CLI. Tests may reference both projects. Nullable reference types, implicit usings, deterministic builds, warnings as errors, invariant-culture file output, and Release verification are required.

## Commands

```bash
dotnet restore
dotnet build -c Release --no-restore
dotnet test -c Release --no-build

dotnet run -c Release --project src/SavitzkyGolay.Cli -- \
  run --signal narrow-peak --samples 1001 --dt 0.01 --noise 0.12 \
  --window 11 --degree 3 --seed 42 --boundary shrink \
  --derivative --output artifacts/narrow-peak

dotnet run -c Release --project src/SavitzkyGolay.Cli -- \
  suite --output artifacts/suite

dotnet run -c Release --project src/SavitzkyGolay.Cli -- \
  sweep --signal narrow-peak --windows 5,9,15,21 \
  --degrees 2,3,4 --output artifacts/sweep

dotnet run -c Release --project src/SavitzkyGolay.Cli -- \
  coefficients --window 5 --degree 2 --derivative-order 0
```

A typical narrow-peak run prints a stable plain-text summary (timings vary by machine):

```text
signal=narrow-peak samples=1001 dt=0.01 window=21 degree=3 boundary=shrink
trace            rmse          reduction     peak-error     runtime-us
moving-average   0.095...      1.28...       -0.36...       ...
savitzky-golay   0.064...      1.91...        0.002...      ...
sg-derivative    3.42...
artifacts: <resolved output directory>
```

A generated coefficient-plot example is committed at
[`examples/generated/coefficient-example.svg`](examples/generated/coefficient-example.svg).

## Required default demonstration

The default suite must make the central result visible without tuning by the user:

1. Generate a narrow Gaussian peak with fixed noise seed.
2. Apply a moving average and Savitzky–Golay smoothing with the same window.
3. Show clean, noisy, and filtered traces together.
4. Report noise/error reduction, peak height, peak location, and runtime.
5. Plot both kernels.
6. Explain in the report that smoothing strength alone is insufficient: feature preservation must also be measured.

## Documentation map

- `AGENTS.md`: binding implementation rules and definition of done.
- `PLAN.md`: ordered, checkable implementation work.
- `docs/ARCHITECTURE.md`: components, data flow, types, dependencies, and error policy.
- `docs/MATHEMATICS.md`: derivation, algorithms, edge evaluation, and invariants.
- `docs/CLI.md`: complete command and output contract.
- `docs/EXPERIMENTS.md`: signal definitions, defaults, metrics, and report contents.
- `docs/TESTING.md`: exact test matrix and tolerances.
- `docs/ACCEPTANCE.md`: externally observable completion criteria.

## License

Use MIT unless the repository owner chooses another license before implementation.
