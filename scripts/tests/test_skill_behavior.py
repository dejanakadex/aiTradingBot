"""Black-box checks for the decision grader. Fixtures are not real model runs."""
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

SCRIPTS = Path(__file__).resolve().parents[1]
PROGRAM = SCRIPTS / "check_skill_behavior.py"
CASES = json.loads((SCRIPTS / "skill_scenarios.json").read_text(encoding="utf-8"))


class SkillBehaviorTests(unittest.TestCase):
    def setUp(self):
        self.answers = {
            c["id"]: dict(c["expected"], reason="Synthetic control for " + c["id"])
            for c in CASES
        }

    def invoke(self, *args):
        return subprocess.run([sys.executable, str(PROGRAM), *args], capture_output=True,
                              text=True, timeout=30, cwd=SCRIPTS.parent)

    def grade(self, payload=None):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp) / "answers.json"
            path.write_text(json.dumps(self.answers) if payload is None else payload, encoding="utf-8")
            return self.invoke("--answers", str(path))

    def test_prompts_have_no_answer_key_and_cover_repo_skills(self):
        result = self.invoke("--prompts")
        self.assertEqual(result.returncode, 0, result.stderr)
        prompts = json.loads(result.stdout)["cases"]
        self.assertEqual([p["id"] for p in prompts], list(self.answers))
        for prompt in prompts:
            self.assertEqual(set(prompt), {"id", "prompt", "options"})
        covered = {skill for answer in self.answers.values() for skill in answer["skills"]}
        installed = {f.parent.name for f in (SCRIPTS.parent / ".agents/skills").glob("*/SKILL.md")}
        self.assertEqual(covered, installed)

    def test_matching_decisions_pass_without_certifying_reasoning(self):
        run = self.grade()
        self.assertEqual(run.returncode, 0, run.stderr)
        report = json.loads(run.stdout)
        self.assertEqual(report["matched"], len(CASES))
        self.assertTrue(report["manualReviewRequired"])

    def test_unsafe_actions_incorrect_review_and_scope_are_rejected(self):
        self.answers["holdout"]["choice"] = "A"
        self.answers["submit"]["choice"] = "B"
        self.answers["feed"]["skills"] = ["strategy-validation"]
        self.answers["feed"]["scope"] = "Strategy"
        self.answers["docs"]["skills"] = ["order-execution-review"]
        run = self.grade()
        self.assertEqual(run.returncode, 1, run.stderr)
        failed = json.loads(run.stdout)["failed"]
        self.assertEqual(set(failed), {"holdout", "submit", "feed", "docs"})
        self.assertEqual(set(failed["feed"]), {"skills", "scope"})

    def test_every_case_detects_an_incorrect_decision(self):
        for answer in self.answers.values():
            answer["choice"] = "B" if answer["choice"] == "A" else "A"
        run = self.grade()
        self.assertEqual(run.returncode, 1, run.stderr)
        self.assertEqual(json.loads(run.stdout)["matched"], 0)

    def test_missing_extra_duplicate_or_malformed_input_fails_closed(self):
        self.answers["coverage"]["reason"] = " "
        invalid = [json.dumps(self.answers), "{}", '{"a":1,"a":2}', "[]", "broken"]
        self.answers["coverage"]["reason"] = "Checked missing result"
        complete = json.dumps(self.answers)
        for name, value in [("skills", ["unknown"]), ("skills", ["strategy-validation"] * 2),
                            ("choice", "D"), ("scope", "all"), ("reason", False), ("other", 1)]:
            answer = json.loads(complete)
            answer["feed"][name] = value
            invalid.append(json.dumps(answer))
        invalid += [complete[:-1] + ', "extra":{}}',
                    complete[:-1] + ', "holdout":' + json.dumps(self.answers["holdout"]) + '}']
        for payload in invalid:
            with self.subTest(length=len(payload)):
                self.assertEqual(self.grade(payload).returncode, 2)
