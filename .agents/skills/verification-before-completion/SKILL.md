---
name: verification-before-completion
description: Use before reporting a point complete, staging a commit, or relying on a build, regression, replay or integration result for aiTradingBot.
---

# Verify each claim on the current change

Start at the [root](../../../AGENTS.md). Read the approved point's acceptance criteria and [test procedure](../../../docs/CODEX_REVIEWS.md). Keep a short record per criterion with expected behavior, command or inspection, observed result, evidence location and remaining gap.

1. Compare the actual diff to the approved scope. Identify the base commit and pending changes. Preserve other work. Check local links and examples for documentation. Never start the host or a broker for a review.
2. Select tests from the point as well as the review scope. Compare the required classes with the actual TRX results. Run missing cases separately or extend the maintained selection with a regression. The All scope is a union of two filters. It covers neither every solution test nor a future feature by implication.
3. Run fresh checks after the final relevant edit. Use Release and the pinned IBKR dependency for code. Use `-SkipBuild` only with evidence of a matching build. Inspect exit codes, test counts, skipped cases, failures, class coverage and logs. A missing report, stale binary or zero tests blocks the claim. Report earlier evidence with its own revision.
4. For requested research, distinguish simulated, historical, shadow, external demo and IBKR paper results. Preserve every failed window and unavailable input. A complete run with no fills can be a valid negative result. Do not reopen holdout, authorize orders or infer profit.
5. Check documentation and status against the results. Run `git diff --check`, inspect the staged diff and run `git diff --cached --check`. Commit only the point's files. Confirm the resulting HEAD and working tree. Report exact commands, totals, evidence paths, known failures and unverified criteria. Distinguish a local commit from integration or a push.

## Example

For [K1](../../../docs/CRYPTO_PLAN.md), reconcile all seven listed regression classes with executed results, including `TradingSettingsTests`. Check the new venue identity and rejection tests separately. Until those exist and pass, existing regression coverage alone cannot establish K1.
