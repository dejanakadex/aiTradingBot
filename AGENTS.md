# aiTradingBot development and reviews

- Check branch, HEAD and local changes first; preserve unrelated work. Shared branch
  is `trading-bot-v2`; do not reset or force-push it. Read README.md and the latest
  entries in docs/V2_PLAN.md, docs/IMPLEMENTATION_STATUS.md and docs/PROJECT_REVIEW.md.
- Extend the existing .NET 10 / Blazor / EF Core SQLite / Parquet / ML.NET engine.
  Use global.json and the pinned official IBKR dependency in third_party/ibkr.
  Preserve multi-instrument stock and FX behavior. Do not substitute a new simulator.
- Use [strategy-validation](.agents/skills/strategy-validation/SKILL.md) for strategy,
  data/feature/label, replay or backtest validation; invoke as `$strategy-validation`.
  Use [order-execution-review](.agents/skills/order-execution-review/SKILL.md) for
  execution, fills, exits or reconnect/reconciliation reviews; invoke as
  `$order-execution-review`. Cross-cutting changes can need both.
- Repeatable offline checks: `./scripts/verify-review-checks.ps1 -Scope All`
  (or Strategy / Orders). See [procedure and limitations](docs/CODEX_REVIEWS.md).
  CI still runs the full solution tests. Report exact scope and test results.
- Reviews do not authorize broker calls or orders. Do not restart/publish over the
  active collector, alter its DB/settings, change trading mode/model approvals, or
  mutate reserved research data as a side effect of review/development tooling.
  For authorized research use new isolated outputs and the existing ModelOps engine.
- Read docs/N5_DATASET_READINESS.md before research work. Preserve predeclared splits,
  untouched holdout, source timestamps, coverage gaps and rule-observation history.
  Never relax acceptance criteria after observing results to obtain a pass.
- Distinguish implemented, locally simulated, shadow-observed and actual IBKR paper
  evidence. Tests/builds do not establish profit or live/paper execution readiness.
  Keep live trading disabled; short execution requires its own authorized scope.
- Use the OpenAI Docs MCP for OpenAI/Codex API or configuration questions when
  available; otherwise use official OpenAI documentation and report the limitation.
  Its project configuration is .codex/config.toml. Never store credentials there.
- Update relevant docs/status with completed changes, checks and limitations; make
  a clear commit for the authorized point. Keep runtime data and secrets out of Git.
