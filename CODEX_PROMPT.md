# Initial Codex Implementation Prompt

Implement this repository's complete MVP.

Before editing anything, read `AGENTS.md`, `README.md`, `PLAN.md`, and every file under `docs/`. Treat those files as the governing specification. Work through `PLAN.md` in order, updating its checkboxes only after the corresponding implementation and tests pass.

Important constraints:

- Use .NET 10.
- Derive every Savitzky–Golay kernel from the local polynomial design matrix.
- Do not hard-code coefficient tables or explicitly invert matrices.
- Do not add production NuGet packages.
- Keep numerical code in Core and file/console/reporting code in CLI.
- Implement deterministic signal/noise generation and all four boundary modes.
- Generate and validate CSV, JSON, SVG, and offline HTML artifacts.
- Run the full Release verification and acceptance scenarios before declaring completion.

If a specification detail appears inconsistent, stop and report the exact conflicting passages and the smallest proposed correction. Do not silently choose a different mathematical, CLI, or artifact contract.

At completion, report:

1. implemented capabilities;
2. any documented deviations;
3. build/test command results and test count;
4. acceptance artifact locations;
5. remaining limitations already declared by the specification.
