# Testing Strategy

Use one .NET test project. Tests must be fast, deterministic, and runnable offline. Test names should state the mathematical behavior.

## Tolerances

Use a combined comparison:

```text
|actual-expected| <= absoluteTolerance
or
|actual-expected| <= relativeTolerance * max(|actual|, |expected|)
```

Defaults: absolute `1e-12`, relative `1e-10` for small kernels and polynomial reproduction; relax to `1e-9` for longer windows and composed filtering. Document every larger tolerance.

## Linear algebra tests

- Matrix construction rejects invalid dimensions and data length.
- Transpose and multiplication match hand-calculated examples.
- Solver returns known vector for a 2×2 and 3×3 system.
- Solver supports multiple RHS columns.
- Solver performs a required row swap when the leading element is zero.
- Solver does not mutate inputs.
- Singular and near-singular systems fail with a clear exception.
- Non-finite inputs fail.

## Kernel tests

- `W5/P2/D0` equals `[-3,12,17,12,-3]/35`.
- `W5/P2/D1/dt1` equals `[-2,-1,0,1,2]/10` under the documented application convention.
- Smoothing sum is one for representative valid `(W,p)` pairs.
- Derivative sum is zero.
- Centered smoothing symmetry and derivative antisymmetry hold.
- `dt=0.5` doubles a first-derivative kernel relative to `dt=1`.
- Invalid even/short window, degree, derivative, duplicate offsets, or nonpositive `dt` fails.
- Cache returns equivalent immutable data and cannot be corrupted by caller mutation.

Representative matrix:

```text
(W,p): (3,0), (3,1), (5,2), (7,3), (11,4), (21,5)
```

## Polynomial reproduction

For every degree `q=0..p`, generate `y(x)=x^q` over exact integer offsets and verify:

- smoothing returns `y(x₀)`;
- first derivative returns `q*x₀^(q-1)/dt` after mapping sample coordinate to time correctly;
- tests cover centered and off-center `x₀` values.

Add whole-trace tests for constant, ramp, quadratic, and cubic signals under `Valid` and `Shrink`.

## Boundary tests

Use a short labeled vector with hand-computable behavior.

- `Valid` length and source index alignment are correct.
- `Nearest` maps all outside indices by clamping.
- `Mirror` maps `-1→1`, `-2→2`, `N→N-2`, and repeated far indices correctly.
- `Shrink` returns `N` samples, uses shifted full windows at edges, and reproduces a noiseless polynomial at edge evaluation points.
- Moving-average `Shrink` uses only symmetric available neighbors.
- Every mode leaves input unchanged.
- `N<W` is rejected in the MVP.

## Signal tests

- SplitMix64 and Gaussian generator match committed golden vectors.
- Same seed/options produce bitwise-identical observations.
- Different seeds change noisy observations but not clean truth.
- Noise zero makes noisy equal clean exactly.
- Sine/ramp/Gaussian formulas match selected hand-calculated points.
- Analytical derivatives match central finite differences away from piecewise joints within a documented tolerance.
- Temperature trace is continuous at phase boundaries.
- Narrow-peak default maximum is at its configured center sample.

## Metric tests

- RMSE matches a hand-calculated vector.
- Metrics align `Valid` output to the correct truth slice.
- Identical raw and filtered errors give ratio `1` and `0 dB`.
- Perfect clean/noisy input uses the defined zero policy.
- Perfect filtered reconstruction uses nullable ratio/dB and status.
- Peak-height absolute/relative errors have correct sign.
- Peak-position error reports samples and time.
- Tied maxima choose the first index.
- Ramp peak metrics are not applicable.
- Derivative RMSE is omitted when derivative was not requested.

## CLI tests

- Global and command help exit `0`.
- A valid minimal command parses defaults.
- Every option accepts separated and equals syntax.
- Unknown option/command, duplicate scalar, missing value, positional text, invalid enum/list/number, NaN, and infinity exit `2`.
- Existing non-empty output without overwrite fails safely.
- `--verbose` affects unexpected diagnostics only.

Keep parsing separately testable without starting a child process. Add a small number of process-level smoke tests if reliable across platforms.

## Reporting tests

- CSV headers and row counts are correct; special text is quoted.
- JSON parses with `System.Text.Json` and contains schema version and complete configuration.
- SVG files parse as XML, have the SVG root namespace, title, description, viewBox, axes, and non-empty plotted geometry.
- Constant series produces finite SVG coordinates.
- XML-special signal labels are escaped.
- HTML contains all required sections and no `http:`, `https:`, `<script`, or external stylesheet.
- Fixed results produce stable normalized SVG structure; do not snapshot runtime text.

## End-to-end acceptance tests

Run a small `run`, `suite`, `sweep`, and `coefficients` case into unique temporary directories. Assert expected files, parse all machine-readable outputs, and clean only those exact temporary directories.

## Manual visual QA

Open at least:

- narrow-peak signal comparison;
- coefficient plot;
- derivative plot;
- sweep trade-off plot;
- combined HTML report.

Check clipping, overlapping labels, legends, consistent colors, visible negative coefficients, truthful observations, and behavior at both edges.
