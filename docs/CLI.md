# CLI Contract

## Grammar

```text
sglab <command> [options]

commands:
  run           Run one signal/filter comparison
  suite         Run the four curated default experiments
  sweep         Compare valid window/degree combinations
  coefficients  Derive and display one kernel
  help          Show global or command help
```

The built executable may be named `sglab`; `dotnet run --project ... --` must behave identically.

Parsing is case-insensitive for command, signal, and boundary enum values. Option names are case-sensitive lowercase kebab-case. Numeric values use invariant culture. `--option=value` and `--option value` are accepted. Boolean flags take no value.

## Shared options

| Option | Type | Default | Validation |
| --- | --- | --- | --- |
| `--signal` | `sine|ramp|narrow-peak|temperature` | command-dependent | Required by `run`/`sweep` unless documented default |
| `--samples` | integer | `1001` | `>= window`, max `1,000,000` |
| `--dt` | double | `0.01` | finite, `>0` |
| `--noise` | double | `0.12` | finite, `>=0` |
| `--seed` | unsigned integer | `42` | 64-bit |
| `--boundary` | enum | `shrink` | known value |
| `--output` | path | `artifacts/<command>` | nonblank |
| `--overwrite` | flag | false | no value |
| `--verbose` | flag | false | no value |
| `--help`, `-h` | flag | false | exits 0 |

## `run`

Additional options:

| Option | Type | Default |
| --- | --- | --- |
| `--window` | odd integer | `11` |
| `--degree` | integer | `3` |
| `--derivative` | flag | false |
| `--warmups` | integer | `1` |
| `--iterations` | integer | `15` |

Output directory:

```text
<output>/
├── samples.csv
├── metrics.json
├── signal-comparison.svg
├── residuals.svg
├── coefficients.svg
├── derivative.svg       # only with --derivative
└── report.html
```

`samples.csv` columns: `index,time,clean,noisy,moving_average,savitzky_golay,clean_derivative,sg_derivative`. Optional columns remain present with empty fields to keep a stable schema.

## `suite`

Runs fixed, documented configurations for all four signals. Shared sample/noise options may override defaults globally. Each signal gets a subdirectory plus a top-level `index.html` and `summary.json`.

```text
<output>/
├── sine/
├── ramp/
├── narrow-peak/
├── temperature/
├── summary.json
└── index.html
```

## `sweep`

Additional options:

| Option | Type | Default |
| --- | --- | --- |
| `--windows` | comma-separated odd integers | `5,9,15,21` |
| `--degrees` | comma-separated integers | `2,3,4` |
| `--derivative` | flag | false |

Trim whitespace, reject empty list elements and duplicates, sort ascending, and report invalid combinations (`degree >= window`) as skipped. If every pair is invalid, exit 2.

Outputs: `sweep.csv`, `sweep.json`, `tradeoff.svg`, `index.html`, plus one subdirectory per valid pair named `w<window>-p<degree>`.

The trade-off plot uses filtered RMSE on the horizontal axis and absolute peak-height distortion on the vertical axis for peak-bearing signals. For other signals, use filtered RMSE versus runtime and state that peak metrics are unavailable.

## `coefficients`

Options:

| Option | Type | Default |
| --- | --- | --- |
| `--window` | odd integer | required |
| `--degree` | integer | required |
| `--derivative-order` | `0|1` | `0` |
| `--dt` | double | `1` |
| `--evaluation-offset` | double | `0` |
| `--format` | `text|json` | `text` |
| `--output` | file path | stdout only |

Print offsets, design matrix, Gram matrix, evaluation row, raw solution row, final scaled coefficients, sum, symmetry/antisymmetry error, and the polynomial-reproduction check. With `--output`, write the selected format and also create `<basename>.svg` containing a coefficient stem plot.

## Errors

Examples:

```text
error: --window must be an odd integer greater than or equal to 3; received 10.
hint: run 'sglab run --help' for usage.
```

Reject unknown commands/options, scalar duplicates, missing values, unexpected positional values, non-finite floating-point text, incompatible degree/window, derivative with degree zero, and existing output without `--overwrite`.

## Terminal summary

Print:

1. effective configuration;
2. one metric row each for raw, moving average, and SG;
3. derivative row when requested;
4. artifact directory.

Keep terminal tables plain Unicode-free text so redirected output is stable. Do not use ANSI color when stdout is redirected; color is optional when interactive.
