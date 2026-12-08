---
name: strategy-validation
description: Review aiTradingBot strategy changes and replay/backtest evidence for data quality, lookahead leakage, execution costs, chronological splits and reproducibility. Use for strategy validation or research reviews, not as permission to train, approve models or trade.
---

# Strategy validation

Work from the repository root. Read `AGENTS.md`, the latest entries in
`docs/IMPLEMENTATION_STATUS.md`, `docs/PROJECT_REVIEW.md` and the relevant plan.
For current FX research read `docs/N5_DATASET_READINESS.md` and the referenced
reservation, rather than assuming any historical date or completed milestone is current.
Use [the shared review procedure](../../../docs/CODEX_REVIEWS.md) for executable
commands and the distinction between DB-free inspection and research DB writes.

## Review against the actual engine

- **Data and availability:** inspect `MarketDataPipeline`, `MarketDataQualityService`,
  `MarketSnapshotService`, `ParquetMarketDatasetStore`, `ForexCollectionStreamAudit`
  and `ForexReplayCoveragePolicy` in `TradingBot.Infrastructure/Services` as relevant.
  Pin instrument identity, manifest/content hashes, source, UTC event AND receipt
  times, stale/future tolerance, paired bid/ask identity, callback sessions, coverage
  gaps and indicator warmup. Minute backfill is not tick recovery. Derived data must
  preserve the original and the `ForexDatasetDerivation` exclusion/coverage evidence.
  Counts of dates, quote minutes or model predictions are not session acceptance.
- **Lookahead:** trace `DeterministicReplayService` (including `.Forex.cs`),
  `ReplayTradeSimulator`, `ForexTradeSimulator`, feature creation and candidate
  availability. A quote/feature is usable only when available at the decision.
  Later trade completion must not leak its quotes into an earlier decision. Match
  live/replay canonical feature versions and configuration; do not infer parity
  from the two paths merely having the same indicator names.
- **Realizable labels and costs:** follow `CandidateLabelCalculator`,
  `ReplayBacktestService`, `ForexPatternResearchService` and the simulators. Separate
  horizon return from actual stop/target/timer exit PnL. Check executable bid/ask,
  entry/exit latency, slippage, minimum and per-fill fees, partial/unfilled orders,
  missing exit liquidity and unresolved outcomes. FX quote sizes are not assumed
  executable liquidity; base units, pip value, cost currency and rule availability
  differ from stock share sizing. Run the existing cost-stress evaluation and report
  assumptions; a profitable optimistic scenario alone is insufficient.
- **Temporal isolation:** inspect `ForexDatasetPlan` in `ForexDatasetReview.cs`,
  `ResearchEvaluationCalculator` and `NumericalModelService`. Keep predeclared
  train/validation/holdout boundaries and minimum samples. Purge labels whose actual
  exit crosses a boundary, and verify buffer against the maximum simulated lifecycle.
  Threshold/model selection must not use holdout outcomes. Generic replay/evaluate
  commands do not bind the N5 reservation automatically. Reject insufficient data
  rather than lowering the criteria or choosing better dates after seeing results.
- **Reproducibility:** record commit/diff, config, manifest, coverage/exclusion,
  feature/label/evaluation versions, simulator assumptions, rule `ObservedUtc` and
  `VerifiedAtUtc`, model/seed and replay identifiers. Renewed rules cannot repair
  historical availability. For a requested real replay repeat the same frozen
  input in isolated research DBs; compare canonical signals, fills, exits and hashes,
  not random run IDs or generated timestamps. State the tested numerical tolerance.

## Existing checks

Run `./scripts/verify-review-checks.ps1 -Scope Strategy`. The script is the maintained
selection of test classes. Important behavioral anchors include:

- `ReplayTradeSimulatorTests.LaterSignalCannotUseQuotesSeenWhileFinishingEarlierTrade`
  and `SignalsUseAvailabilityOrderAndQuotesAsOfTheirDecisionTime`;
- `ResearchEvaluationCalculatorTests.LabelsCrossingFoldOrHoldoutBoundaryArePurged`
  and `ThresholdUsesValidationReturnsRatherThanEarlyTrainingReturns`;
- `ForexResearchTests.ExecutableBidAskExitsAndFeesDetermineLabel` and
  `ParquetReplayIsDeterministicAndProducesIsolatedExecutionLabels`;
- `ForexDatasetReviewTests`, `ForexDatasetDerivationTests`,
  `ForexCollectionStreamAuditTests`, `ForexReplayCoverageTests`,
  `ForexStreamingReplayTests` and `StockCompatibilityBaselineTests`.

Read the relevant assertions and fixtures, not only test names. Add a focused
regression only for a demonstrated missing behavior. Do not copy the replay engine
into the skill. For actual input inspection use the existing ModelOps commands in
the shared procedure; a passing code suite is not validation of a specific dataset.

Report findings with source/test locations and impact, exact commands and report
paths, reproducibility identifiers, uncovered assumptions, and whether evidence is
implemented, simulated, shadow-observed or real IBKR paper-confirmed. Give a clear
pass/blocked/not-verified conclusion for the requested scope. Do not claim profit,
complete N5/FX-12, change model approval or switch trading mode from a review.
