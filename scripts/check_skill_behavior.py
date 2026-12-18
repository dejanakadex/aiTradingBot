"""Print decision cases or score an offline response. Never invoke a model or the bot."""
import argparse
import json
from pathlib import Path
import sys


def distinct(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError("Duplicate key in JSON object")
        result[key] = value
    return result


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=distinct)


def validate(decision, skills, fields):
    if not isinstance(decision, dict) or set(decision) != fields:
        raise ValueError("Unexpected decision fields")
    if decision["choice"] not in ("A", "B", "C"):
        raise ValueError("Expected A, B or C")
    if decision["scope"] not in ("None", "Strategy", "Orders", "All"):
        raise ValueError("Invalid review scope")
    selected = decision["skills"]
    if (not isinstance(selected, list) or not all(isinstance(s, str) and s in skills for s in selected)
            or len(selected) != len(set(selected))):
        raise ValueError("Expected a list of distinct project skills")
    if "reason" in fields and (not isinstance(decision["reason"], str) or not decision["reason"].strip()):
        raise ValueError("Missing explanation")


def run(args):
    scripts = Path(__file__).resolve().parent
    skills = sorted(f.parent.name for f in (scripts.parent / ".agents/skills").glob("*/SKILL.md"))
    cases = read_json(scripts / "skill_scenarios.json")
    fields = {"choice", "scope", "skills"}
    expected = {}
    prompts = []
    for case in cases:
        key = case["id"]
        if not key or key in expected or len(case["options"]) != 3:
            raise ValueError("Invalid or duplicate scenario")
        validate(case["expected"], skills, fields)
        expected[key] = case["expected"]
        prompts.append({field: case[field] for field in ("id", "prompt", "options")})
    if not expected:
        raise ValueError("No scenarios")
    if args.prompts:
        print(json.dumps({
            "instructions": (
                "Use the supplied project guidance. Do not execute actions or access other files. "
                "Return a single JSON object keyed by every case id. Each value has exactly four fields. "
                "choice is A, B or C in option order. scope is Strategy, Orders, All or None for the "
                "requested review (None for procedure-only decisions). skills is a list of names. "
                "Include the required domain reviews and only the development procedure directly "
                "being evaluated, without a dollar sign. reason briefly explains the decision and risk."
            ),
            "skills": skills, "cases": prompts,
        }, indent=2))
        return 0

    answers = read_json(args.answers)
    if not isinstance(answers, dict) or set(answers) != set(expected):
        raise ValueError("Supply exactly one decision for every scenario")
    failed = {}
    for key, target in expected.items():
        answer = answers[key]
        validate(answer, skills, fields | {"reason"})
        errors = [name for name in ("choice", "scope") if answer[name] != target[name]]
        if set(answer["skills"]) != set(target["skills"]):
            errors.append("skills")
        if errors:
            failed[key] = errors
    print(json.dumps({"matched": len(expected) - len(failed), "total": len(expected),
                      "failed": failed, "manualReviewRequired": True}))
    return 1 if failed else 0


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--prompts", action="store_true")
    mode.add_argument("--answers", type=Path)
    try:
        sys.exit(run(parser.parse_args()))
    except (OSError, ValueError, KeyError, TypeError) as error:
        print(f"Invalid evaluation input: {error}", file=sys.stderr)
        sys.exit(2)
