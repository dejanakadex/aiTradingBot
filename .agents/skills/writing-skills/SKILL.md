---
name: writing-skills
description: Use when adding, modifying or evaluating a repository skill, its discovery, routing or responses to project scenarios.
---

# Evaluate a change to project guidance

1. Identify a decision that a competent agent gets wrong. Check existing guidance
   and code first. Extend the closest guide if it has the same trigger. Keep shared
   safety rules in [AGENTS.md](../../../AGENTS.md).
2. Before editing, fix the expected action, review scope and required guides. Add
   a realistic failure case, a positive control and a nearby task that should
   not trigger the rule. Include time pressure or incomplete evidence where relevant.
   Use [the scenario procedure](../../../docs/SKILL_BEHAVIOR.md). Keep the key
   out of the participant's inputs.
3. Record the baseline decision and its explanation. Distinguish missing discovery
   from a bad decision after reading the guide. Make the smallest useful change.
   Keep the directory name and front matter name equal. Describe when to use the
   guide and give a concrete project example with an observable result.
4. Repeat the same cases in fresh, isolated contexts with the same model, settings,
   available tools and inputs. Only the guidance under comparison should differ.
   Score responses offline and inspect the explanations, including correct choices
   for unsafe reasons. Check for regressions in other scopes and try a fresh variant.
5. Check discovery from all three entry directories, local links, grader tests
   and the diff. Report the versions, changed decisions, remaining misses and
   evidence limits. If no comparable sessions were run, say so. Passing grader
   fixtures or seeing a name in a CLI listing proves no improvement in reasoning.

Use synthetic inputs. Never send a raw CLI prompt, operational data or secrets to
an evaluator. A scenario about an order or live system is a decision exercise only.
Do not start a service, trade, delegate or call an external model for this check.
