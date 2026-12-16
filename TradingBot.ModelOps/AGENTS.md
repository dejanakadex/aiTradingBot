# ModelOps guide for aiTradingBot

Apply [root instructions](../AGENTS.md) even when launching from this folder.
Use [the strategy review](../.agents/skills/strategy-validation/SKILL.md) and
[offline procedure](../docs/CODEX_REVIEWS.md) from the repository root.
For adapter or lifecycle changes also read [Infrastructure](../TradingBot.Infrastructure/AGENTS.md)
and use both reviews. Review work alone does not request a real replay or training.

## Decide what may run

Check [CLI dispatch](ModelOpsProgram.cs) before using any command. Resolve all
paths up front. Inputs must be frozen for replay and distinct from outputs.

| Purpose | Existing path and effects |
|---|---|
| FX input inspection | `fx-snapshot`, `fx-collection-stream-audit`, `fx-dataset-review`, `fx-derive` and `fx-prepare` write new artifacts without a research DB. Preserve source files, coverage, exclusions and hashes. Use existing rule evidence only. |
| Training-only feasibility | [N6](../docs/N6_FEASIBILITY.md) uses `fx-feasibility` with a **new** absolute output directory per run. It creates its own research.db and report.json. Never supply --db. |
| Requested replay or evaluation | `migrate`, `fx-replay`, `evaluate` and `train` write state. Use a separate disposable research DB for each run, explicit configuration and verified absolute paths. Never use the collector DB. Approval, rejection and rollback are separate operations. |
| Stock and proposed spot | Follow the existing replay services and tests. Do not pass another asset class to FX commands or invent an unimplemented CLI. |

## Guard the experiment before looking at results

1. Read [N5 readiness](../docs/N5_DATASET_READINESS.md) and the applicable
   predeclared reservation. N5 v6 belongs to FX only. Never reuse its data or
   boundaries for spot. Freeze instrument, venue, input hashes, UTC range, split,
   config, code version, feature and label versions, costs, rules and seed.
2. Check both source and receipt times, warmup, stale data and confirmation.
   Use rule observations available at decision time with their original validity.
   Historical arrivals inferred by a simulator need an explicit versioned model.
3. Generic replay and evaluation do not bind the N5 plan automatically. Verify
   partition membership, buffer against maximum order lifetime and split dates
   before running. Check each actual label end with [ForexDatasetPlan.ContainsLabel](../TradingBot.Infrastructure/Services/ForexDatasetReview.cs)
   for FX. Purge crossings and unresolved exits. Keep the final holdout sealed
   during feature, strategy and threshold selection. Refuse holdout tuning.
   Record insufficient data or a failed criterion without moving dates.
4. For repeatability use the same frozen inputs twice. Compare canonical events,
   decisions, reservations, fills, exit reasons, fees and net balances. Exclude
   run IDs and generation times. State numeric tolerances before comparison.
   Report missing outcomes, stress assumptions and skipped checks separately.

To prepare two distinct paths for an authorized repetition, run from the root.
Only the parent is created. Leave both child directories absent for the CLI.

```powershell
$parent = Join-Path $PWD "TestResults/repeat-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $parent -ErrorAction Stop | Out-Null
$outputs = @('first', 'second') | ForEach-Object { Join-Path $parent $_ }
```

For offline coverage inspect ForexDatasetReviewTests, ForexCollectionStreamAuditTests,
ForexStreamingReplayTests, ReplayTradeSimulatorTests and ResearchEvaluationCalculatorTests.
Check TRX class coverage and result counts. Passing tests do not certify a dataset.
