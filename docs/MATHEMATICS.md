# Mathematics and Algorithms

## 1. Local polynomial least squares

For a window containing samples at offsets `x_i`, fit a degree-`p` polynomial

\[
q(x)=\sum_{j=0}^{p}\beta_jx^j.
\]

Construct the design matrix

\[
A_{i,j}=x_i^j,
\quad i=0,\ldots,W-1,
\quad j=0,\ldots,p.
\]

For window values `y`, minimize

\[
\lVert A\beta-y\rVert_2^2.
\]

The normal equations are

\[
(A^\mathsf{T}A)\beta=A^\mathsf{T}y.
\]

Define `X` by solving the multiple-right-hand-side system

\[
(A^\mathsf{T}A)X=A^\mathsf{T}.
\]

Do not explicitly form `(AᵀA)⁻¹`. Then `β=Xy`.

## 2. Evaluation row and convolution coefficients

To estimate derivative order `r` at local coordinate `x₀`, form row vector `v`:

\[
v_j=
\begin{cases}
\dfrac{j!}{(j-r)!}x_0^{j-r}, & j\ge r,\\
0, & j<r.
\end{cases}
\]

In sample-index coordinates, the convolution row before physical-time scaling is

\[
c^\mathsf{T}=v^\mathsf{T}X.
\]

For uniform sample interval `Δt`, scale derivative order `r` by

\[
c_i^{(r)}=\frac{c_i}{\Delta t^r}.
\]

The output is

\[
\hat y^{(r)}(x_0)=\sum_i c_i^{(r)}y_i.
\]

For centered smoothing, `r=0`, `x₀=0`, and offsets are `-m,…,m`. The row reduces to the first row of `X`. For a centered first derivative, `r=1`, `x₀=0`, and only the polynomial's linear coefficient contributes before `dt` scaling.

### Interpretation

- A smoothing kernel sums to one because the fitted model must reproduce the constant polynomial `q(x)=1`; applying the kernel to a constant therefore returns the same constant.
- SG weights may be negative because the least-squares projection is preserving polynomial moments, not forming a convex average. Edge and outer samples can subtract curvature bias while the full kernel still reproduces constants and low-degree polynomials.
- A derivative kernel is the fitted polynomial's derivative evaluation row multiplied by the same least-squares projection. It is not a finite-difference lookup table.
- Offsets are measured in samples, so an order-`r` derivative must be divided by `dt^r` to convert from change per sample to change per physical-time unit.
- Similar RMS error reduction can coexist with different peak distortion because RMSE averages error across the entire trace, while peak height and position measure localized feature preservation.

## 3. Required known case

For `W=5`, `p=2`, centered smoothing:

\[
c=\frac{1}{35}[-3,12,17,12,-3].
\]

This value is a test oracle only. Runtime code must derive it.

For `W=5`, `p=2`, centered first derivative with `Δt=1` and convolution applied as `Σ c_i y_{k+i}`:

\[
c=\frac{1}{10}[-2,-1,0,1,2].
\]

The sign convention must be tested with an increasing ramp.

## 4. Input validity

For the ordinary centered request:

- `W ≥ 3` and odd;
- `0 ≤ p < W`;
- `r ∈ {0,1}` for the MVP;
- `r ≤ p`;
- `Δt` is finite and positive;
- offsets and evaluation coordinate are finite;
- all offsets are distinct;
- the number of offsets is greater than `p`.

Reject degrees above 8 in the CLI MVP to avoid presenting poorly conditioned normal-equation results as trustworthy. The core may enforce the same bound. Recommended CLI windows are 3 through 51 and may be capped at 101.

## 5. Linear solver

Solve `MB=R`, where `M=AᵀA`, by Gaussian elimination with partial pivoting:

1. Clone `M` and `R`; callers retain their inputs.
2. For pivot column `k`, find row `q≥k` maximizing `|M[q,k]|`.
3. Compare the pivot with `ε × max(1, maxAbs(M))`, where `ε` is a documented tolerance such as `1e-12`.
4. Swap rows `k` and `q` in both matrices.
5. Eliminate rows below `k` using a stored factor.
6. Back-substitute every RHS column.
7. Reject non-finite intermediate or final values.

Use at least one test requiring a pivot row swap. Do not round coefficients.

Normal equations square the design matrix condition number. Document this limitation prominently; the bounded degree/window validation and invariant tests constrain the MVP, but a QR solver is the natural future enhancement.

## 6. Boundary modes

Let `m=(W-1)/2`.

### Valid

Evaluate only centers `k=m,…,N-m-1` with the centered kernel. Output length is `N-W+1`.

### Nearest

Map an out-of-range source index `j` to

\[
\min(N-1,\max(0,j)).
\]

Use the centered kernel.

### Mirror

Reflect indices without duplicating the edge sample. Repeatedly map:

\[
j<0 \Rightarrow j=-j,
\qquad
j\ge N \Rightarrow j=2N-2-j.
\]

Repeat until `0≤j<N`. Require `N≥2` for mirror mode; a single sample is rejected by the general sample-count constraints anyway.

### Shrink

This is the default and must remain a least-squares fit to real samples:

1. At output index `k`, choose the largest odd contiguous subwindow of length at most `W` that contains `k` and lies in `0..N-1`.
2. Prefer a centered subwindow; shift it only as required by an edge.
3. Express offsets relative to the subwindow's central sample.
4. Set `x₀` to the offset of `k` within that coordinate system.
5. Use effective degree `min(p, localLength-1)` and record any reduction.
6. Derive a kernel for those offsets and `x₀`.

For normal MVP constraints `N≥W`, shifting the full window is preferred over reducing its length: at the first sample use source samples `0..W-1`, offsets `-m..m`, and evaluate at `x₀=-m`. This is an off-center least-squares evaluation and produces one output per source sample. The word “shrink” is retained as the user-facing mode, but the algorithm should use a shifted full window whenever possible and only shrink when `N<W` is allowed in a future version. For this MVP, require `N≥W`, so degree reduction is not normally needed.

## 7. Moving average

For a centered window:

\[
c_i=\frac{1}{W}.
\]

Apply the same selected boundary policy and alignment rules as SG. For `Shrink`, a shifted full equal-weight window would introduce a misleading spatial offset at edges. Therefore evaluate a truncated symmetric neighborhood around `k` using equal weights over available samples. Record its local length. Metrics and plots must identify boundary mode so edge behavior is not hidden.

## 8. Mathematical invariants

Within stated tolerances:

- smoothing coefficients sum to `1`;
- derivative coefficients sum to `0`;
- centered smoothing coefficients are symmetric;
- centered first-derivative coefficients are antisymmetric;
- degree-`p` smoothing exactly reproduces sampled polynomials through degree `p` at the evaluation coordinate;
- derivative order one exactly reproduces derivatives of sampled polynomials through degree `p`;
- a constant input remains constant under smoothing;
- a constant input differentiates to zero;
- a linear input differentiated with `dt` returns slope per physical time unit.

## 9. Metrics

All comparisons use aligned clean values `y_i`, noisy values `n_i`, and filtered values `f_i` over the filter's emitted domain.

\[
RMSE(a,b)=\sqrt{\frac{1}{N}\sum_i(a_i-b_i)^2}.
\]

\[
R_{raw}=RMSE(n,y),\qquad R_{filtered}=RMSE(f,y).
\]

\[
G=R_{raw}/R_{filtered},\qquad G_{dB}=20\log_{10}(G).
\]

If both errors are zero, define `G=1`, `G_dB=0`. If filtered error is zero and raw error is positive, serialize ratio and dB as `null` plus status `perfect-reconstruction`; JSON must never emit non-standard infinity.
If raw error is zero while filtered error is positive, serialize `G=0`, dB as `null`,
and status `no-raw-error` because the logarithmic value is negative infinity.

For signals with a designated positive feature peak:

\[
E_h=f_{max}-y_{max},
\qquad
E_{h\%}=100\frac{E_h}{|y_{max}|}.
\]

Peak position error uses the first maximum when tied:

\[
E_k=argmax(f)-argmax(y),\qquad E_t=E_k\Delta t.
\]

Derivative RMSE compares the estimated derivative with analytical truth on the emitted domain.

## 10. Timing

- Warm up each operation once by default.
- Measure kernel derivation with a fresh uncached factory or explicit cache bypass.
- Measure filtering separately with an already-derived kernel/cache.
- Run 15 iterations by default and report the median.
- Use `Stopwatch.GetTimestamp()` and convert through `Stopwatch.Frequency`.
- Consume results so the measured work is observably used.
- Clearly label results as indicative timings, not a formal benchmark.
