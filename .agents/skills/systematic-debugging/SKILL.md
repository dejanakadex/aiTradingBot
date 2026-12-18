---
name: systematic-debugging
description: Use for a failing test, intermittent stall, incorrect quote, duplicate order or other unexpected aiTradingBot behavior. Diagnosis alone does not authorize deployment or broker access.
---

# Diagnose a failure before changing behavior

Follow the [project scope](../../../AGENTS.md). Use the relevant [Infrastructure](../../../TradingBot.Infrastructure/AGENTS.md) and [ModelOps](../../../TradingBot.ModelOps/AGENTS.md) guides. Apply the [review procedure](../../../docs/CODEX_REVIEWS.md) by impact. Use both reviews for a tick source change affecting quality and reconnect.

1. **Establish the symptom.** Record the expected invariant, first observed violation, exact error, UTC range, commit, configuration version and whether the evidence is simulated or observed. Separate a running process, a healthy feed and durable writes. Redact secrets and account identifiers.
2. **Localize it.** Reproduce with the smallest isolated fixture or frozen input allowed by the task. Compare against a healthy run on the same contract. Trace the first divergence backwards through the real code. Keep source and receipt times, monotonic durations and correlation IDs distinct. Compare recent diffs. State missing observations explicitly.
3. **Test one explanation.** Write a prediction and a result that would disprove it. Vary one input under controlled conditions. For races use barriers or an observable state with a bounded wait. Keep actual timeout semantics when elapsed time is the behavior. If evidence disagrees, drop the hypothesis. After repeated failures revisit assumptions and component boundaries before another patch.
4. **Verify the repair.** Within an approved fix, reproduce the failure in a regression test, make one focused change and rerun it plus the affected stock/FX checks. Retain the original thresholds, missing intervals and failure evidence. If reproduction fails, report what is unknown and the next discriminating measurement. Do not claim a root cause from a stack frame alone.

## Example from the collector

For an overdue final checkpoint, trace [StopAsync](../../../TradingBot.Infrastructure/Services/MarketDataQualityCheckpoints.cs) from cancellation and stream lock acquisition through worker completion and flush. In a disposable test, block a stream assessment, begin shutdown, then release it. Compare normal completion and cancellation before release. Check whether the checkpoint was persisted and whether the uncovered tail is recorded on recovery. Compare the independent Parquet writer timings from [N3](../../../docs/N3_COLLECTION_LATENCY.md). An empty writer queue cannot prove a successful quality checkpoint.

Never restart the collector, disturb TWS, change recovery markers or read reserved outcomes for a reproduction. For an uncertain order, preserve the durable intent, protection and capacity while investigating. Reconcile before any retry.

Report symptom, reproduction, observed boundary, competing explanations, evidence for or against each, remaining uncertainty, and checks actually run.
