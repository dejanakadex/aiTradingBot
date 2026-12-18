# Codex review skills

Invoke `$strategy-validation` or `$order-execution-review` with the change,
strategy or incident to review. These two domain reviews can also be selected
automatically. The [development procedures](../AGENTS.md#development-procedures)
cover debugging, test-first changes, review, verification and maintaining skills.
Use [offline scenarios](SKILL_BEHAVIOR.md) to check decisions separately from
CLI discovery and xUnit execution. All trading approvals remain separate.

## Repeatable offline checks

From the repository root, with PowerShell 7, Git and the SDK selected by `global.json`:

```powershell
./scripts/verify-review-checks.ps1
# Narrow a review when only one area changed:
./scripts/verify-review-checks.ps1 -Scope Strategy
./scripts/verify-review-checks.ps1 -Scope Orders
```

The default restores/builds the existing solution in Release and runs the selected
existing xUnit tests. It verifies the pinned IBKR DLL, requires nonempty passing TRX
results and matches each passing result to its test definition by ID. Every selected
class must have a passing result. See `passedByClass` in the summary. Each run creates a new
`TestResults/review-checks/<id>` directory with command logs, TRX and `summary.json`
(commit, dirty-tree flag, SDK, filter, counts and assembly/TRX hashes). Keep the diff
alongside the report when reviewing uncommitted changes. A passing subset is not a
claim that the entire suite passed. `-SkipBuild` is only for a Release build of the
same working tree; stale binaries are not detected by source hashing.

The runner accepts no runtime database/dataset path, starts no Web host or TWS,
and calls no ModelOps approval/training commands. The tests exercise the production
services with temporary SQLite/Parquet fixtures, fake brokers and synthetic adapter
callbacks. CI continues to run the full suite; the wrapper's failure handling has
separate tests: `python -m unittest discover -s scripts/tests -p test_review_checks.py`.

The Strategy and All selections include the seven existing regression classes in
[K1–K5](CRYPTO_PLAN.md), including `TradingSettingsTests`. The selection is
checked independently in the wrapper tests. For each point compare actual
`passedByClass` entries to the plan and run new or missing cases separately.
Use [verification-before-completion](../.agents/skills/verification-before-completion/SKILL.md)
before calling the point complete.

The Strategy selection includes `ParquetManifestJournalTests`: interrupted batch
publication/retry, concurrent capture, metadata integrity and stock/FX replay
compatibility. See [manifest format and deployment limits](MANIFEST_JOURNAL.md).

The Strategy selection also includes `CandidateResearchServiceTests` and
`CandidateLabelQueueTests`. They cover stock label persistence/calculation,
availability, an empty mature-label queue without candidate-history reads,
the existing SQLite pending/time index, later maturity, live/replay scope,
version filtering, grace boundaries, stable ordering, multi-horizon candidate
limits and cancellation. The fast empty-queue probe does not change label
semantics or optimize the existing nonempty candidate query. See the
[N3 query investigation](N3_COLLECTION_LATENCY.md#prazan-red-labela--11122026).

## Spot review example

Use the same hypothetical fixture for both skills. It is an acceptance example
for [K6–K12](CRYPTO_PLAN.md), not a market quote or an implemented spot test.
From the repository root run `./scripts/verify-review-checks.ps1 -Scope All`
for a combined review. Strategy and Orders both cover TickMarketDataTests,
MarketDataSubscriptionHostedServiceTests, ForexFeedConsistencyTests and
StockCompatibilityBaselineTests. Strategy also checks ShortAggregateTests and
ForexInstrumentConfigurationTests. Those suites protect existing behavior.

1. At 12:00:00.100 UTC the last verified ask received at .090 is 44,000 USDC.
   A better ask has source time .080 but arrives at .120. The decision can
   use only the former. Model execution separately at order arrival, subject
   to book continuity and depth. Do not backdate the later quote.
2. A 0.00100 BTC buy partially fills 0.00060 BTC at 44,000. The exchange
   charges 0.10% in BTC. Quote spent is 26.40 USDC. The fee is 0.00000060 BTC
   and the net increase is 0.00059940 BTC. With a 0.00001 BTC step, at most
   0.00059 BTC can be sold if free and otherwise eligible. Preserve the
   0.00000940 BTC remainder. Check sale minimums and locked amounts separately.
3. Simulate restart before the cancellation of the remaining 0.00040 BTC
   is confirmed. Replaying the same execution ID must leave one fill and one
   fee. Preserve the pending reservation, original first-fill deadline and
   existing protection. Inspect open orders and balances before placing any
   additional protection. A later fill requires recalculating the net position.

Verify the arithmetic and identify missing business tests in the review report.
When spot support lands, put its fixtures in TradingBot.Tests and add their
actual class names to the runner. Never implement a second simulator here.

## Existing real-data workflow (separate from the runner)

Read `docs/N5_DATASET_READINESS.md` and the current reserved split JSON before
touching research data. The runner does **not** accept N5 days or finish FX-12.
Use the existing ModelOps executable after building; do not start Web to run a review:

```powershell
$ops = 'TradingBot.ModelOps/bin/Release/net10.0/TradingBot.ModelOps.dll'
dotnet $ops --help
```

Check [ModelOps instructions](../TradingBot.ModelOps/AGENTS.md) and
[CLI dispatch](../TradingBot.ModelOps/ModelOpsProgram.cs) for the effects of each
command. These FX inspections do not need `--db`:

```text
fx-snapshot --dataset ABSOLUTE_SOURCE --output-dir NEW_ABSOLUTE_SNAPSHOT --instrument-id ID --from UTC --to UTC
fx-collection-stream-audit --dataset ABSOLUTE_FROZEN --config JSON --plan RESERVED_JSON --from UTC --to UTC --coverage JSON --output NEW_ABSOLUTE_REPORT
fx-dataset-review --dataset ABSOLUTE_FROZEN --config JSON --plan RESERVED_JSON --from UTC --to UTC --output NEW_ABSOLUTE_REPORT
fx-derive --dataset ABSOLUTE_RAW_FROZEN --derived-dataset NEW_ABSOLUTE_DIR --config JSON --plan RESERVED_JSON --coverage JSON --from UTC --to UTC --output NEW_ABSOLUTE_REPORT
```

Use new destinations. Preserve event/receipt times, quality flags, coverage gaps
and hashes; raw diagnostic rows must not be silently deleted. `fx-derive` records
exclusions and binds coverage; it does not repair missing tick history. Review/audit
refuse a snapshot containing the reserved holdout. Do not feed an active collector
directory to replay or alter any reserved dataset just to obtain a passing review.

When a user actually requests a replay, use a **new disposable research DB** and an
explicit research config, not the collector DB. ModelOps `migrate` and `fx-replay`
write that DB; `evaluate` and `train` also write state. For example, after resolving
and checking paths, dates, split membership and snapshot hashes:

```text
migrate --db NEW_ABSOLUTE_RESEARCH_DB --config JSON
fx-replay --db RESEARCH_DB --config JSON --dataset ABSOLUTE_FROZEN --instrument-id ID --strategy-id ID --from UTC --to UTC --coverage JSON
fx-replay-status --db RESEARCH_DB --config JSON
evaluate --db RESEARCH_DB --config JSON --instrument-id ID --strategy-id ID --horizon-seconds N --from UTC --to UTC --replay-run-id GUID
```

`fx-replay`/`evaluate` do not automatically enforce the reserved plan JSON. Verify
actual decision and label end times against `ForexDatasetPlan.ContainsLabel`, the
boundary buffer, purging and the configured fold/holdout dates **before** running
them. Do not inspect holdout outcomes to select thresholds. For stocks the existing
`ReplayBacktestService`/`ReplayTradeSimulator` are exercised by
`DeterministicReplayServiceTests` and `ReplayTradeSimulatorTests`; there is no
invented stock-backtest CLI here. Reuse those services/tests rather than creating
another simulator. The skills require code and evidence review in addition to tests.

## MCP configuration and limits

The project `.codex/config.toml` adds `openaiDeveloperDocs` at the
[official documentation-only MCP endpoint](https://developers.openai.com/learn/docs-mcp).
No credentials are stored. Existing user-level servers are left intact. Project
configuration is loaded only for a trusted project; confirm with `codex mcp list`
from this checkout. See the [Codex MCP configuration guide](https://learn.chatgpt.com/docs/extend/mcp?surface=cli).
If the current chat does not expose newly configured tools, reload/start a new
Codex session for this repository; a successful HTTP probe is not proof of tool
availability in an already running chat. Do not weaken trust/sandbox settings.

OpenAI Docs provides OpenAI documentation, not IBKR entitlements, market data or
trading approval. Use official IBKR sources for broker rules. Offline tests,
historical simulation, shadow evidence and real IBKR paper fills are distinct
evidence levels; none by itself establishes profitability or live readiness.

## Requesting and receiving review

Use [independent-code-review](../.agents/skills/independent-code-review/SKILL.md)
alongside the domain checks. A handoff can be a short message with the following fields.

| Field | Example for review of A8 |
|---|---|
| Point and diff | A8, `git diff 5749f37 9dab866`. Review the selection and evidence checks only. |
| Acceptance | Strategy and All cover all seven existing K1–K5 regression classes. Each selected class has a passed TRX result. |
| Counterexample | A TRX definition exists for a class whose only result was attributed to another class. A green counter alone must fail this case. |
| Evidence | Inspect the negative wrapper test, the real TRX and the counts in `summary.json`. Distinguish script fixtures from actual xUnit results. |
| Out of scope | Spot implementation, collector changes, external services and trading approval. |

Record the reviewer role, findings with locations and impact, unresolved criteria
and verdict. For each response record the decision, supporting evidence and
recheck revision. Use the label *self-review* for review by the implementer.
This example supplies a handoff, not an independent sign-off.
