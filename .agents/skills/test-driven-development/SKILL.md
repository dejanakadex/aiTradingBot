---
name: test-driven-development
description: Use when implementing a feature, regression fix or change to development tooling in aiTradingBot. Use the documentation checks for guidance-only changes.
---

# Test one observable behavior at a time

Read the approved point and the [project rules](../../../AGENTS.md). Use [existing suites](../../../docs/CODEX_REVIEWS.md) and their fixtures. Preserve unrelated work, including any code already present.

1. State the behavior and a plausible mistake the test must detect. Identify the real boundary and nearest test. Derive expected values independently. For a confirmed defect, capture its minimal reproduction.
2. **Red.** Add a focused test, run it against the current implementation and inspect the failure. A compile error, missing dependency, timeout in setup or zero matched tests is inconclusive. If it already passes, check whether the behavior already exists. Record the observed baseline.
3. **Green.** Change the smallest production path that satisfies the behavior. Rerun the same test. Include rejection paths and check durable side effects. Preserve unrelated tests, time limits, holdout and safety gates.
4. **Refactor.** Remove duplication while the test stays green. Verify that a plausible wrong branch, fee currency, missing check or duplicate callback would fail an assertion. Try a temporary mutation only in an isolated copy. Run affected regressions after the final change. For refactoring already covered behavior, establish a passing baseline first.
5. Record the failing assertion, passing command, test count, limitations and wider regression evidence. A previously implemented change can be checked against a clean earlier revision. Never discard work to recreate a red result.

## How to choose tests

- Use real domain services, disposable SQLite and verified temporary Parquet fixtures where appropriate. Replace network, broker and clock at the boundary. Never contact an external service for an offline regression.
- Drive callbacks in controlled order. Signal readiness with a barrier or await an observable condition with a timeout. Test timing rules with an explicit clock or deadline. Increasing a sleep cannot establish ordering.
- For scripts exercise the public command, result and generated evidence. Derive required tests from the acceptance criteria independently of the runner's filter.
- **Future K1 example.** Configure BTC/USDC on two venues alongside SPY and EUR/USD. Assert distinct stable identities and preservation of legacy behavior. Reject an unknown market without IBKR fallback. A test of enum values alone would miss a symbol collision. This is a proposed test, not permission to implement spot.
- For a partial fill use the [worked example](../../../docs/CODEX_REVIEWS.md#spot-review-example). Check net owned quantity, locked funds and the original deadline after a duplicate fill and restart. Keep simulated execution distinct from paper evidence.
