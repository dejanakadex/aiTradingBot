# aiTradingBot development and reviews

## Work on one approved point at a time

1. Check branch, HEAD and local changes first. Preserve other work. The shared
   branch is `trading-bot-v2`. Never reset or force-push it. Check both worktrees
   before integrating a detached commit. Use a clean fast-forward only.
2. Read the [handoff](docs/PROJECT_HANDOFF.md), [README](README.md) and the latest entries in [plan](docs/V2_PLAN.md),
   [status](docs/IMPLEMENTATION_STATUS.md) and [review](docs/PROJECT_REVIEW.md).
   Follow the approved point's acceptance criteria. Check implementation before
   treating an old plan, example or status entry as current behavior.
3. All paths and commands below start at the repository root. Read the relevant
   local guides before working on their areas, even when starting at the root.
   When starting in a subdirectory, use the same checks. Read both for mixed work.
   - Adapters, collection, risk and execution → [Infrastructure](TradingBot.Infrastructure/AGENTS.md).
   - Research, datasets, replay and model operations → [ModelOps](TradingBot.ModelOps/AGENTS.md).
   - For the planned spot extension consult [K plan](docs/CRYPTO_PLAN.md).
4. Report the exact checks, failures, unverified assumptions and evidence level.
   Update relevant documentation and status. Review the diff, stage only the
   point's files and make a clear commit. Keep runtime data and secrets out of Git.

## Choose the scope

| Task | Procedure |
|---|---|
| Planning or documentation | Check source paths, links, examples and `git diff --check`. No application startup. |
| Code or test changes | Use [global.json](global.json), .NET 10 and the pinned official DLL in `third_party/ibkr`. Run relevant offline tests and stock/FX regressions. CI runs the full solution. No broker connection required. |
| Requested public data research | Use permitted public read-only sources. Record venue, environment, UTC window, units, gaps and provenance. No credentials, account access or orders. |
| External demo or IBKR paper | Requires its own approved scope. Verify account environment and permitted actions before connecting. A read-only check never authorizes orders. Follow the relevant protocol, including [FX paper](docs/FX12_PAPER_PROTOCOL.md) for FX. |

Use [the review procedure](docs/CODEX_REVIEWS.md) and existing tests.
- Data, features, labels, strategies, replay and backtests → [$strategy-validation](.agents/skills/strategy-validation/SKILL.md) and `./scripts/verify-review-checks.ps1 -Scope Strategy`.
- Orders, fills, exits, reconnect and reconciliation → [$order-execution-review](.agents/skills/order-execution-review/SKILL.md) and `./scripts/verify-review-checks.ps1 -Scope Orders`.
- Work spanning both → use both guides and run `./scripts/verify-review-checks.ps1 -Scope All` once.
  Treat a tick source change affecting data quality and reconnect as combined work.
  Include TWS unavailable, unverified input and stock/FX regression cases.

## Development procedures

Use the relevant procedure alongside the domain checks above. These guides do
not change approval boundaries or automatically launch other agents.

- For an unexpected result, use [$systematic-debugging](.agents/skills/systematic-debugging/SKILL.md) to isolate the first verified failure.
- For a fix or new behavior, use [$test-driven-development](.agents/skills/test-driven-development/SKILL.md) to demonstrate the missing behavior before changing it.
- For review or feedback, use [$independent-code-review](.agents/skills/independent-code-review/SKILL.md). Identify self-review explicitly.
- When changing a skill, use [$writing-skills](.agents/skills/writing-skills/SKILL.md) and [decision scenarios](docs/SKILL_BEHAVIOR.md). Check discovery with `./scripts/verify-agent-guidance.ps1`.
- Before committing or reporting completion, use [$verification-before-completion](.agents/skills/verification-before-completion/SKILL.md) to compare the acceptance criteria with actual evidence.

## Shared boundaries

- Extend Blazor, EF Core SQLite, Parquet, ML.NET and the existing simulator.
  Preserve multi-instrument stock and FX behavior, arbitration, risk and lifecycle.
- Reviews and development tooling must not restart or publish over the active
  collector, change its DB/settings, trading mode or model approvals, or mutate
  reserved data. Keep live disabled. Short execution requires separate authorization.
- Read [N5](docs/N5_DATASET_READINESS.md) before research. Use isolated new outputs
  and existing ModelOps. Preserve source times, coverage gaps, rule observations,
  predeclared splits and untouched holdout. Never relax criteria after seeing results.
- Separate implemented, simulated, public data, shadow, external demo and actual
  IBKR paper evidence. Tests alone cannot establish profit or trading readiness.
- For OpenAI/Codex API or configuration questions use OpenAI Docs MCP when available.
  Otherwise use official OpenAI documentation and report the limitation.
  Keep [.codex/config.toml](.codex/config.toml) free of credentials.
