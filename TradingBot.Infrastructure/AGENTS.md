# Infrastructure guide for aiTradingBot

Apply the [root instructions](../AGENTS.md). Run commands from the repository root.
For work spanning data and orders, use both reviews and the All scope in the
[offline procedure](../docs/CODEX_REVIEWS.md). Use simulated faults, never a
disconnect of the running collector.

## Trace the path before changing it

- Start at [registrations](ServiceCollectionExtensions.cs) and
  [tick subscriptions](Background/TickMarketDataHostedService.cs). Check
  `ITickMarketDataService`, bar/history subscriptions and the configured instrument.
  Today the tick worker selects a single implementation and waits on IBKR.
  Registering a second implementation alone is unsafe. Check every non-Forex
  branch for implicit stock behavior when extending the instrument types.
- Trace event availability from [canonical input](../TradingBot.Application/DTOs/CanonicalMarketDataModels.cs)
  to MarketDataPipeline, quality assessment, Parquet, aggregates and consumers.
  Preserve source time and units, local receipt time, sequence namespace and
  subscription generation. Never synthesize missing broker times or replace
  missing ticks with bars. Preserve rejection and coverage evidence across retries.
- Keep source, instrument and environment distinct. Collection can run with
  trading disabled. Separate public, simulated and external demo routes. Unknown
  source or environment must block routing. Never retry a demo failure against live.

## Required failure cases

| Inject offline | Inspect before trusting new entries |
|---|---|
| TWS socket up with invalid FX BidAsk, stale reference, lost upstream or reconnect | Check both sides in ForexFeedConsistencyGuard and the adapter. Reject the pair atomically, record the gap, discard old confirmation and require fresh L1 plus warmup. Preserve protective exit handling. |
| Future spot source while TWS is unavailable | The independent source must keep collecting. Fail only affected subscriptions and block entries for unverified instruments. No fallback to a stock or IBKR order path. |
| Future spot book missing an update | Check the venue's sequence contract first. Distinguish snapshots, deltas and trade IDs. For a broken delta chain invalidate the book, record coverage, obtain a fresh snapshot and join buffered updates according to the venue rules. Reject updates from the old generation. Do not equate any numeric jump with a gap. |
| Submission timeout, restart or repeated fill | Trace SignalArbitrationService → PortfolioRiskService → TradingExecutionGuard → OrderManager. Verify durable intent, account, reservation and client ID. Reconcile open orders, executions, position and available balance before any retry. Preserve pending exits and operator pause. |
| Partial fill, cancellation and timer race | Verify net owned quantity, locked funds, fee currency and fill deduplication. Follow ExitManagementService and the first-fill deadline through restart without a new bar. Confirm cancellation and residual protection before releasing exposure. |

Use [the execution review](../.agents/skills/order-execution-review/SKILL.md) for
recovery and orders. For features, replay or dataset changes also read the
[research review](../.agents/skills/strategy-validation/SKILL.md) and the
[ModelOps guide](../TradingBot.ModelOps/AGENTS.md). Check [N4](../docs/N4_TRADE_LIFECYCLE.md) for the existing flow.

Anchor regressions in TickMarketDataTests, MarketDataSubscriptionHostedServiceTests,
ForexFeedConsistencyTests, StockCompatibilityBaselineTests, PaperFlowEndToEndTests
and BrokerStateReconciliationTests. Confirm the selected classes appear in TRX.
Spot scenarios above are acceptance cases for [future implementation](../docs/CRYPTO_PLAN.md).
Add the corresponding offline tests with that code. Existing IBKR tests do not
prove independent crypto routing, order-book recovery or exchange fills.
