# Implementation Plan

Do not collapse phases. Each phase ends with a build and focused tests.

## Phase 0 — Repository foundation

- [x] Create `SavitzkyGolayFilterLab.slnx` and the three projects specified in `README.md`.
- [x] Add project references: CLI → Core; Tests → Core and CLI.
- [x] Add `Directory.Build.props` with `net10.0`, nullable, implicit usings, deterministic build, latest analysis level, and warnings as errors.
- [x] Add `.editorconfig`, `.gitignore`, MIT `LICENSE`, and a GitHub Actions workflow for restore/build/test on the .NET 10 SDK.
- [x] Add test dependencies only: Microsoft.NET.Test.Sdk plus one test framework and runner.
- [x] Confirm clean Debug and Release builds.

## Phase 1 — Domain model and validation

- [x] Implement `BoundaryMode`: `Shrink`, `Mirror`, `Nearest`, `Valid`.
- [x] Implement immutable options and results described in `docs/ARCHITECTURE.md`.
- [x] Centralize validation for window, degree, derivative order, sample count, `dt`, noise, and output dimensions.
- [x] Implement stable, user-facing validation messages.
- [x] Add option validation tests.

## Phase 2 — Minimal dense linear algebra

- [x] Implement row-major `DenseMatrix` with bounds checking, indexing, transpose, multiplication, and column extraction.
- [x] Implement matrix/vector and matrix/matrix multiplication needed by coefficient derivation.
- [x] Implement a square linear-system solver using Gaussian elimination with partial pivoting and multiple right-hand sides.
- [x] Detect non-finite inputs and singular/near-singular pivots.
- [x] Never calculate or expose a general matrix inverse.
- [x] Test identity, known systems, pivot swaps, multiple right-hand sides, and singular rejection.

## Phase 3 — Savitzky–Golay derivation

- [x] Build the Vandermonde-like design matrix from explicit sample offsets.
- [x] Compute `AᵀA` and `Aᵀ`, then solve `(AᵀA)X=Aᵀ`.
- [x] Evaluate the fitted polynomial or derivative at the requested local coordinate using the evaluation row from `docs/MATHEMATICS.md`.
- [x] Apply factorial and `dt` derivative scaling.
- [x] Return coefficients plus derivation metadata useful for reports.
- [x] Cache coefficients using a value key containing offsets, degree, derivative order, evaluation coordinate, and `dt`.
- [x] Add invariant and known-kernel tests before implementing full filtering.

## Phase 4 — Filters and boundaries

- [x] Implement moving-average coefficients and filtering through the same convolution contract.
- [x] Implement Savitzky–Golay smoothing and first-derivative filtering.
- [x] Implement `Mirror` with an unambiguous repeated-reflection index mapping.
- [x] Implement `Nearest` endpoint clamping.
- [x] Implement `Valid` with aligned start index and shorter output.
- [x] Implement `Shrink` by selecting the largest available odd local window, reducing degree only when strictly necessary, and evaluating at the sample's coordinate within that window; record the effective edge degree.
- [x] Ensure all filter outputs include source-index/time alignment.
- [x] Add boundary and polynomial-preservation tests.

## Phase 5 — Deterministic signals

- [x] Implement a dedicated deterministic Gaussian RNG using a documented algorithm rather than relying on unspecified framework sequence stability.
- [x] Implement clean signal and analytical derivative formulas from `docs/EXPERIMENTS.md`.
- [x] Add independent Gaussian measurement noise only to observations.
- [x] Return signal metadata and known peak metadata.
- [x] Test fixed vectors for RNG and fixed-seed signal reproducibility.

## Phase 6 — Analysis metrics

- [x] Implement raw and filtered RMSE against clean truth.
- [x] Implement effective RMS error reduction ratio and decibels with defined zero handling.
- [x] Implement peak value, absolute/relative peak-height distortion, and peak-position error.
- [x] Implement derivative RMSE where analytical truth exists.
- [x] Implement timed coefficient derivation and filtering with warm-up and repeat counts.
- [x] Keep runtime fields out of deterministic equality assertions.
- [x] Add hand-calculated metric tests.

## Phase 7 — Experiment orchestration

- [x] Implement `run`, `suite`, `sweep`, and `coefficients` use cases without console or file-system dependencies in Core.
- [x] Define stable result records consumed by all reporters.
- [x] Ensure sweep ordering is window ascending, then degree ascending, skipping invalid pairs with an explicit note.
- [x] Ensure one failing experiment cannot leave a partially named final report directory; write to a temporary sibling and move on success.
- [x] Add integration tests for all use cases.

## Phase 8 — CLI

- [x] Implement the grammar and defaults in `docs/CLI.md` without external packages.
- [x] Support `--help` globally and per command.
- [x] Detect missing values, duplicate scalar options, unknown options, invalid lists, and positional arguments.
- [x] Print concise configuration and metric tables.
- [x] Use documented exit codes.
- [x] Add parser and CLI smoke tests.

## Phase 9 — Report writers

- [x] Implement RFC 4180-compatible CSV with invariant numbers.
- [x] Implement stable indented JSON metrics/configuration.
- [x] Implement SVG line, residual, coefficient stem, derivative, and sweep scatter plots.
- [x] Add axes, ticks, units, legends, accessible titles/descriptions, and color-plus-dash differentiation.
- [x] Handle constant, empty optional, NaN-rejected, and single-point plot ranges safely.
- [x] Implement a self-contained HTML report with inline CSS and embedded SVG markup or relative local SVG references; no scripts or network resources.
- [x] Validate XML and HTML structure in tests.

## Phase 10 — Documentation and acceptance

- [x] Replace planned file-tree descriptions with the actual tree if it differs.
- [x] Add sample terminal output and generated-report screenshots or SVG examples.
- [x] Explain limitations of normal equations and uniform sampling.
- [x] Run all commands in `AGENTS.md`.
- [x] Execute every scenario in `docs/ACCEPTANCE.md`.
- [x] Inspect the narrow-peak report visually and confirm that it supports the stated lesson.
