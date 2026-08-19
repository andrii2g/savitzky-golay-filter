# Acceptance Criteria

The MVP is acceptable only when all requirements below are demonstrably true.

## Build and repository

- [ ] `dotnet restore`, Release build, and Release tests succeed with the .NET 10 SDK.
- [ ] Production projects have no external NuGet dependencies.
- [ ] No compiler warnings, analyzer warnings, generated build directories, or report artifacts are committed.
- [ ] CI performs restore, Release build, and Release test on Linux.

## Mathematical behavior

- [ ] Runtime code derives every SG kernel from its design matrix.
- [ ] Runtime code never uses a coefficient table or explicit matrix inverse.
- [ ] Known W5/P2 smoothing and derivative kernels pass within tolerance.
- [ ] Polynomial reproduction, coefficient sums, symmetry, antisymmetry, and `dt` scaling tests pass.
- [ ] Invalid or numerically unsafe requests fail explicitly.
- [ ] Documentation states the conditioning limitation of normal equations.

## Functional behavior

- [ ] All four signals generate clean truth, noisy observation, and analytical first derivative.
- [ ] Moving average and SG support all four boundary modes and correct alignment.
- [ ] The CLI supports `run`, `suite`, `sweep`, and `coefficients` with useful help.
- [ ] Fixed-seed results are repeatable except timings.
- [ ] Metric values are computed against aligned clean truth, not against the noisy observation.
- [ ] Undefined/infinite metrics serialize safely with a status rather than non-standard numbers.

## Artifacts

- [ ] A derivative-enabled `run` produces CSV, JSON, four SVG plots, and HTML.
- [ ] Every SVG is well-formed, readable at default size, labeled, accessible, and independent of network resources.
- [ ] HTML is self-contained/offline, includes configuration, definitions, metrics, plots, derivation summary, limitations, and reproducibility command.
- [ ] `suite` creates four experiment reports and a summary index.
- [ ] `sweep` creates ordered machine-readable results and a labeled trade-off plot.
- [ ] Artifact replacement requires explicit `--overwrite` and targets only the resolved requested directory.

## Required acceptance scenarios

### A. Known coefficients

```bash
sglab coefficients --window 5 --degree 2 --derivative-order 0
sglab coefficients --window 5 --degree 2 --derivative-order 1 --dt 1
```

Confirm the known kernels, sums, and symmetry diagnostics.

### B. Polynomial preservation

Run the ramp with zero noise, SG degree 2, and derivative enabled. Interior smoothing error and derivative error must be within `1e-10` apart from justified floating-point accumulation.

### C. Narrow-peak comparison

```bash
sglab run --signal narrow-peak --samples 1001 --dt 0.01 \
  --noise 0.12 --window 21 --degree 3 --seed 42 \
  --boundary shrink --derivative --output artifacts/peak
```

The report must visibly show raw, MA, and SG curves and quantitatively compare RMSE, peak height, and peak position. Any explanatory statement about better preservation must follow actual metrics.

### D. Parameter sweep

```bash
sglab sweep --signal narrow-peak --windows 5,9,15,21 \
  --degrees 2,3,4 --seed 42 --output artifacts/sweep
```

All valid combinations appear once, invalid combinations are reported, point labels are readable, and sorted result tables expose the trade-off.

### E. Boundary behavior

Run a small zero-noise ramp under each boundary mode. Output lengths and time alignment must match the contract; `Shrink` must preserve the ramp at edges within tolerance.

### F. Offline suite

Disconnect networking and run `suite`. It must complete successfully and its reports must render without fetching resources.

## Educational review

A reader should be able to answer these questions using only the generated report and repository documentation:

1. Which least-squares matrix produces the kernel?
2. Why do smoothing coefficients sum to one?
3. Why can SG coefficients be negative?
4. How is the derivative kernel related to the fitted polynomial?
5. Why does sample interval scale derivative estimates?
6. Why can similar RMS improvement coexist with different peak distortion?
7. Why are normal equations acceptable only within the bounded educational scope?

If any answer is hidden only in source code, documentation is incomplete.
