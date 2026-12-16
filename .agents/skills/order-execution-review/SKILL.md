---
name: order-execution-review
description: Review aiTradingBot order and position lifecycle changes for duplicate submission, partial fills, reconnect recovery, protective exits and broker reconciliation. Use for execution reviews or incident analysis with existing offline tests; it does not authorize broker orders or trading-mode changes.
---

# Order execution review

Read `AGENTS.md`, the latest `docs/IMPLEMENTATION_STATUS.md`,
`docs/N4_TRADE_LIFECYCLE.md`, `docs/FX12_PAPER_PROTOCOL.md` and relevant findings in
`docs/PROJECT_REVIEW.md`. Follow [the shared procedure](../../../docs/CODEX_REVIEWS.md)
for offline checks; preserve active collector configuration and research reservations.

## Trace one decision through its persisted lifecycle

- **Duplicate orders and uncertain acceptance:** inspect `OrderManager`,
  `SignalArbitrationService`, `PortfolioRiskService` and `TradingExecutionGuard`
  in `TradingBot.Infrastructure/Services`. Follow signal/decision identity through
  durable intent, idempotency key, broker order ID and reservations. Check concurrent
  duplicate submissions and process restart after broker acceptance but before local
  acknowledgement. An uncertain submission is not evidence that no order exists;
  do not free committed exposure or resubmit blindly. Reconcile first.
- **Partial fills:** check individual execution IDs versus cumulative quantity,
  weighted fill price, decimal FX base units versus stock shares, cancellation of
  remaining entry quantity and protection of exactly filled exposure. Duplicate
  callbacks and late commissions must update one execution/result, not add another
  fill. Trace `CompletedTradeAnalysisService` and the automatic post-trade worker
  as well as `OrderManager`; confirm fee currency and late result updates.
- **Reconnect:** trace `IbkrConnectionService`, `IbkrBrokerService` and
  `BrokerStateReconciliationService` plus the startup/runtime reconciliation workers.
  An open socket is not broker readiness. Compare local positions, open orders,
  unresolved intents and pending exits with the broker snapshot. Unknown/missing
  orders, account/environment mismatch and an overdue deferred exit must keep new
  entries blocked. Successful reconnect must not erase a durable operator pause.
- **Protective exits:** inspect `ExitManagementService`, `.Forex.cs` and
  `ExitManagementHostedService`. Review FixedBracket and AtrTrailing independently:
  rejected child orders, stop/target siblings, OCA/cancel acknowledgement, timer races,
  partial exits and no duplicate SELL/over-close. The persisted first-fill deadline
  must survive restart and be checked without new bars. Trailing changes use available
  ATR and valid tick-rounded prices. A cancellation request is not cancellation proof.
- **Final guards:** review `ForexFeedConsistencyGuard`/broker guard integration,
  rules expiry, quote age, risk/plan freshness and final refresh before entry. A BUY
  block must not silently disable protective SELL/cancel paths. Maintain stock
  compatibility and shared multi-instrument capital reservations; do not introduce
  FX short execution just because research models can label short candidates.

Verify the concrete class/file name with `rg` if the repository has moved it;
report missing implementation rather than inventing a safety guarantee.

## Spot execution extension

Read [Infrastructure guidance](../../../TradingBot.Infrastructure/AGENTS.md).
For combined work use the strategy review too and run the All scope once.
Trace the [shared spot example](../../../docs/CODEX_REVIEWS.md#spot-review-example)
through the proposed order path and report unimplemented checks explicitly.

- Match venue, environment, account and symbol to the persisted intent.
  Verify demo-only routing and required flags before submission. A missing
  flag or timeout must never trigger a production retry. Distinguish exchange
  resets from confirmed liquidation or cancellation.
- Reconstruct net inventory from unique fills and actual commissions per asset.
  Compare free, held and reserved amounts. Check whether a late base-asset
  commission changes the sellable quantity. Round down, recheck minimum value
  and carry dust as inventory. Do not borrow, double reserve or oversell.
- Simulate a disconnect between a partial fill and its acknowledgement. On
  restart reconcile history, open orders, locks, balances and existing protection
  before resuming. Verify venue-specific OCO behavior, user-stream expiry, timer
  races and protection gaps. If coverage cannot be established, block further
  entries and surface the unresolved exposure. Never assume IBKR bracket rules.

## Existing checks

For execution-only checks run `./scripts/verify-review-checks.ps1 -Scope Orders`. Read the relevant production
paths and assertions; the script selects the existing suites, including:

- `TickMarketDataTests`, `MarketDataSubscriptionHostedServiceTests` and
  `ForexFeedConsistencyTests` for current subscription and feed failures,
- `OrderManagerTests` (duplicate/concurrent submit, partial fills, late fees,
  cancellation confirmation and rejected bracket children);
- `PaperFlowEndToEndTests.DisconnectAfterBrokerAcceptance_RestartCannotDuplicateEntry`
  and `Deadline_CancelsProtectionBeforeSubmittingAndFillingManagedExit`;
- `ForexPaperLifecycleTests.PartialFillProtectsOnlyFilledBaseUnitsAndCancelsUnfilledRemainder`,
  `RestartRetainsTimerAndCommittedCapacityUntilConfirmedExit` and
  `ConcurrentSameSignalHasExactlyOneDurableReservation`;
- `BrokerStateReconciliationTests`, `IbkrForexLifecycleAdapterTests`,
  `ExitManagementServiceTests`, `ExitManagementHostedServiceTests`,
  `CompletedTradeAnalysisTests` and `ForexFeedConsistencyTests`.

These tests use fake brokers/in-memory or temporary SQLite and synthetic SDK
callbacks. IBKR assembly presence and callback tests do not establish real paper
fills, exchange protection or reconnect behavior. `fx-paper-preflight` is a separate
read-only readiness check described in `docs/FX12_PAPER_PROTOCOL.md`; it is not an
order test. Never run broker probes, Web startup, model approval, or a paper order
merely because the skill is invoked. Use an explicitly requested bounded paper
protocol for that separate evidence level.

For each finding report trigger, persisted/broker state before and after, duplicate
or unprotected exposure risk, existing test/evidence and the smallest missing check.
Sanitize account identifiers and credentials. End with commands/report paths,
implemented versus simulated versus broker-confirmed status and remaining limits.
A green suite neither enables trading nor establishes strategy profitability.
