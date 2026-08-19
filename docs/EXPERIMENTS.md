# Experiments, Signals, and Reports

## Common sample model

For `i=0,…,N-1`:

\[
t_i=i\Delta t,
\qquad
y_i=f(t_i),
\qquad
n_i=y_i+\epsilon_i,
\qquad
\epsilon_i\sim\mathcal{N}(0,\sigma^2).
\]

Use this exact internal generator so output remains stable across runtime versions:

1. Store a 64-bit unsigned state initialized directly from `seed`.
2. For every SplitMix64 value, set `state += 0x9E3779B97F4A7C15` with unchecked overflow.
3. Set `z=state`; then `z=(z^(z>>30))*0xBF58476D1CE4E5B9`; then `z=(z^(z>>27))*0x94D049BB133111EB`; return `z^(z>>31)`, all with unchecked 64-bit overflow.
4. Convert to the open interval `(0,1)` with `u=((z>>11)+0.5)/9007199254740992.0`.
5. Generate standard-normal pairs using Box–Muller: `r=sqrt(-2*log(u1))`, `theta=2*pi*u2`, `z0=r*cos(theta)`, `z1=r*sin(theta)`.
6. Return `z0` and cache `z1` for the next request.
7. Measurement noise is `sigma*z`.

Pin SplitMix64 uniform words and the first several Gaussian samples for seed `42` with golden-vector tests. Do not use `System.Random`.

## Sine

Default parameters:

- amplitude `1`;
- frequency `0.7 Hz`;
- phase `0.2 rad`;
- offset `0`.

\[
f(t)=b+A\sin(2\pi ft+\phi)
\]

\[
f'(t)=2\pi fA\cos(2\pi ft+\phi)
\]

Purpose: general smoothing, amplitude attenuation, derivative accuracy, and absence of causal phase lag for a centered symmetric kernel.

Peak metrics are computed around the expected global positive maximum within the sampled domain. If multiple cycles exist, use the clean global maximum and the nearest filtered local maximum within half a period to avoid matching another cycle.

## Ramp

Defaults: intercept `0.25`, slope `0.4 units/s`.

\[
f(t)=b+st,
\qquad
f'(t)=s.
\]

Purpose: demonstrate polynomial preservation and exact first derivative away from floating-point error. Peak metrics are not meaningful and must be `null` with status `not-applicable`.

## Narrow peak

Use a baseline plus Gaussian:

\[
f(t)=b+A\exp\left(-\frac{(t-\mu)^2}{2\sigma_p^2}\right).
\]

\[
f'(t)=-\frac{t-\mu}{\sigma_p^2}A\exp\left(-\frac{(t-\mu)^2}{2\sigma_p^2}\right).
\]

Derive defaults from total duration `T=(N-1)dt`:

- baseline `0.1`;
- amplitude `1.0`;
- center `μ=0.5T`;
- peak width `σp=0.025T`.

Choose an odd sample count so `μ` lies exactly on a sample by default. Purpose: flagship demonstration of feature flattening and preservation.

## Temperature-like trace

Let total duration be `T=(N-1)dt` and define:

- ambient `Ta=22°C`;
- heating begins `th=0.10T`;
- heating target `Ttarget=82°C` with time constant `tauH=0.09T`;
- plateau begins `tp=0.48T`;
- cooling begins `tc=0.68T` toward ambient with time constant `tauC=0.12T`;
- add deterministic low-frequency drift `0.6 sin(2πu)` to the clean model.

First define the thermal component:

\[
H(t)=
\begin{cases}
T_a, & t<t_h,\\
T_a+(T_{target}-T_a)(1-e^{-(t-t_h)/\tau_H}), & t_h\le t<t_p,\\
H_p, & t_p\le t<t_c,\\
T_a+(H_p-T_a)e^{-(t-t_c)/\tau_C}, & t\ge t_c,
\end{cases}
\]

where

\[
H_p=T_a+(T_{target}-T_a)(1-e^{-(t_p-t_h)/\tau_H}).
\]

The complete clean signal is

\[
f(t)=H(t)+0.6\sin(2\pi t/T).
\]

Its derivative is

\[
f'(t)=H'(t)+0.6(2\pi/T)\cos(2\pi t/T),
\]

with

\[
H'(t)=
\begin{cases}
0, & t<t_h,\\
\dfrac{T_{target}-T_a}{\tau_H}e^{-(t-t_h)/\tau_H}, & t_h\le t<t_p,\\
0, & t_p\le t<t_c,\\
-\dfrac{H_p-T_a}{\tau_C}e^{-(t-t_c)/\tau_C}, & t\ge t_c.
\end{cases}
\]

At derivative discontinuities use the right-hand branch, matching the piecewise comparisons above. The value is continuous even though its derivative changes abruptly. Purpose: IoT-style warm-up, plateau, cooling, derivative estimation, and behavior around regime changes.

Peak distortion is available for the maximum temperature. Position error should be interpreted cautiously because the plateau may produce tied maxima; use first maximum consistently and explain this in the report.

## Default suite

| Signal | Samples | dt | Noise σ | Window | Degree | Derivative |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| Sine | 1001 | 0.01 | 0.12 | 11 | 3 | yes |
| Ramp | 1001 | 0.01 | 0.12 | 11 | 2 | yes |
| Narrow peak | 1001 | 0.01 | 0.12 | 21 | 3 | yes |
| Temperature | 1201 | 0.5 | 0.6 | 15 | 3 | yes |

Use seed `42` and `shrink` boundary mode.

## Report plots

### Signal comparison

Clean truth, noisy observations, moving average, and SG smoothing. Raw data uses a thin low-opacity stroke. Clean truth uses a dark solid stroke. Moving average and SG use distinguishable colors and dash patterns.

### Residuals

Plot `noisy-clean`, `movingAverage-clean`, and `sg-clean` with a horizontal zero line. This prevents a visually smooth curve from hiding bias.

### Coefficients

Stem plot for centered moving-average and SG coefficients, including zero baseline. State `window`, `degree`, derivative order, and `dt`. Negative SG weights must be visually obvious.

### Derivative

Analytical derivative and SG estimate. The moving-average derivative is outside MVP and must not be implied.

### Sweep trade-off

Scatter plot of error reduction/distortion with labels such as `W21/P3`. Include a small table sorted by filtered RMSE and another sorted by absolute peak distortion.

## SVG contract

- Standalone SVG 1.1-compatible XML with `viewBox` and explicit width/height.
- Default `1200×700`, margins sufficient for labels.
- White background, accessible `<title>` and `<desc>`.
- Escape all text and attributes.
- At least five sensible ticks per numerical axis where range permits.
- Use invariant decimal points and omit excessive digits using a stable format such as `G12`.
- Downsample only for rendering when sample count exceeds plot width; preserve extrema per pixel bucket. Never downsample CSV or metrics.
- Legends must not obscure data; reserve layout space.
- No embedded raster images, fonts, scripts, or external resources.

## HTML report

The report includes:

1. title and educational question;
2. complete configuration;
3. metric definitions and comparison table;
4. embedded plots;
5. coefficient derivation summary with `A`, `AᵀA`, and final kernel for the centered case;
6. observations generated from factual metric comparisons, not hard-coded claims;
7. numerical and modeling limitations;
8. reproducibility command.

Observation logic may say, for example, that SG preserved peak height better only when its absolute peak distortion is actually smaller. Avoid declaring a universal winner.

## CSV and JSON

CSV follows RFC 4180 quoting and uses `\n` line endings. JSON uses camelCase, indented formatting, finite numbers only, and explicit nullable/status fields where a metric is undefined. Include schema version `1` in JSON outputs.
