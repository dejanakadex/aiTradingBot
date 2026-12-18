---
name: independent-code-review
description: Use to prepare a review handoff, review an aiTradingBot change against an approved point, or evaluate reviewer feedback before applying it.
---

# Review a specific change

Follow [AGENTS.md](../../../AGENTS.md) and [the offline procedure](../../../docs/CODEX_REVIEWS.md). Review alone authorizes inspection and relevant offline checks. Do not edit the author's tree, start services, access accounts or change approvals during a review.

## Author handoff

Specify the point, acceptance criteria, exclusions, base and candidate commit IDs, intended files and verification evidence. For pending work include the actual unstaged and staged diffs plus relevant new files. Omit runtime data, credentials and unrelated work. State which cases have no evidence. Request a separate reviewer only when authorized. Never send the handoff externally by default.

## Reviewer

1. Confirm the revision and scope. Inspect `git diff --stat BASE HEAD_ID`, then `git diff BASE HEAD_ID` and relevant surrounding code. Replace BASE and HEAD_ID with the supplied revisions. For local changes inspect `git diff`, `git diff --cached` and `git status --short`. Derive the acceptance checklist from the request and plan before relying on the author's report.
2. **Requirements pass.** Map each criterion to a code path and an actual assertion or observation. Distinguish missing behavior, unnecessary changes and missing evidence. Read the [strategy](../strategy-validation/SKILL.md) and/or [execution](../order-execution-review/SKILL.md) reviews by impact. Verify stock and FX compatibility. Check uncertain order outcomes, stale data and unchanged holdout where applicable.
3. **Failure pass.** Trace one adversarial case across the changed boundary. Inspect callers and persistence. Ask which test would fail for a plausible wrong branch. Check that the selected suites ran on this change with [fresh evidence](../verification-before-completion/SKILL.md). Reuse matching evidence when appropriate and identify any checks you did not run.
4. Lead with actionable findings ordered by impact. Give severity, file and symbol or line, trigger, expected and actual effect, evidence and smallest useful regression. Block on credible loss of order protection, duplicate execution, data leakage or an unmet mandatory criterion. Label unverified risks separately. End with verdict (ready, changes required or insufficient evidence) and gaps, even when there are no findings.

A second pass by the author is a self-review. Claim independent review only for a separate reviewer who examined the specified change. Record the reviewer role and revision.

## Receiving feedback

Reproduce the issue or verify the cited path before acting. Mark each item accepted, disputed with evidence, or unresolved with the missing observation. Correct confirmed issues within scope, run the focused regression and affected checks, and review the new diff. Preserve original failures. A reviewer's suggestion cannot authorize a broader change, a threshold reduction, a broker action or integration.
