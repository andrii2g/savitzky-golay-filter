# AGENTS.md

These instructions govern the entire repository.

## Mission

Implement the bounded MVP described in `README.md`. The educational value comes from deriving filters from least squares and exposing trade-offs; do not replace the derivation with stored kernels or a third-party filter implementation.

## Required working behavior

1. Read `README.md`, `PLAN.md`, and every document under `docs/` before changing implementation files.
2. Work in the order in `PLAN.md`; mark items complete only after their tests pass.
3. Keep the repository buildable at the end of every phase.
4. Prefer small, immutable domain records and pure numerical functions.
5. Use `double` throughout numerical calculations.
6. Use `CultureInfo.InvariantCulture` for CLI numeric parsing and every persisted numeric value.
7. Validate arguments at the boundary and return clear actionable errors without stack traces for user mistakes.
8. Keep generated artifacts under an ignored `artifacts/` directory.
9. Never silently substitute a window, degree, boundary mode, or derivative order.
10. Document a changed mathematical or CLI contract in the same commit as its implementation.

## Technical constraints

- .NET 10 and C# supported by the .NET 10 SDK.
- No runtime NuGet dependency outside the test SDK and test framework.
- No MathNet, plotting library, System.CommandLine, BenchmarkDotNet, templating engine, or JavaScript.
- No explicit matrix inversion. Solve linear systems with partial pivoting.
- No hard-coded Savitzky–Golay coefficient lookup tables. Known kernels may appear only in tests and documentation.
- No reflection-based plugin system, dependency-injection container, database, network access, or background service.
- SVG output must be authored as escaped XML with invariant numbers and deterministic element ordering.
- JSON must use `System.Text.Json` with stable property naming.
- All text files use UTF-8 and LF endings.

## Numerical policy

- Validate all inputs as specified in `docs/MATHEMATICS.md`.
- Use scaled partial pivoting or ordinary partial pivoting with an explicit relative singularity tolerance.
- Do not compare floating-point results for exact equality in mathematical tests.
- Centered coordinates are integer offsets `-m..m` in sample units. Apply `dt` scaling only to derivative kernels.
- Generate a separate kernel when the evaluation location differs, including `shrink` boundary windows.
- Cache immutable kernels by all inputs that affect them.
- Exclude unavailable edge samples consistently when comparing metrics across `valid` results.

## Design rules

- `Core` has no file-system, console, SVG, JSON, or HTML concerns.
- `Cli` owns parsing, reporting, and process exit codes.
- Domain functions receive explicit options; they do not read environment variables or global mutable settings.
- Signal generation returns clean truth, analytical derivative when available, and noisy observation on the same sample grid.
- Filtering never mutates the input arrays.
- Reports must contain the complete effective configuration and metric definitions.

## Verification before completion

Run:

```bash
dotnet format --verify-no-changes
dotnet build -c Release
dotnet test -c Release --no-build
dotnet run -c Release --project src/SavitzkyGolay.Cli -- suite --output artifacts/acceptance
```

Then verify that the acceptance directory contains non-empty CSV, JSON, SVG, and HTML outputs; every SVG is well-formed XML; the HTML references no network resource; and repeated fixed-seed runs produce equivalent data and metrics apart from runtime fields.

## Definition of done

The task is done only when every checkbox in `PLAN.md` and requirement in `docs/ACCEPTANCE.md` is satisfied, tests pass in Release, documentation matches actual CLI behavior, and the default report makes the noise-reduction versus feature-distortion trade-off clear.
