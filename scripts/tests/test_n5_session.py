import runpy
import unittest
from pathlib import Path
from datetime import timedelta

module = runpy.run_path(str(Path(__file__).resolve().parents[1] / "check_n5_session.py"))
thresholds, daylight, utc = (module[k] for k in ("thresholds", "daylight", "utc"))


class DaylightTests(unittest.TestCase):
    plan = dict(reservedUtc="2026-12-09T16:00:00Z", trainingFromUtc="2026-12-14T08:00:00Z",
                validationFromUtc="2026-12-16T08:00:00Z", holdoutFromUtc="2026-12-17T08:00:00Z")

    def test_fixed_minimums(self):
        self.assertTrue(thresholds(360, 5472, 5759, 0))
        self.assertFalse(thresholds(359, 5759, 5759, 0))
        self.assertFalse(thresholds(480, 5471, 5759, 0))
        self.assertFalse(thresholds(480, 5759, 5759, 1))
        with self.assertRaises(ValueError):
            thresholds(480, 4000, 4000, 0)

    def test_reject_partial_shifted_and_reserved(self):
        for day in (14, 15, 16, 17):
            start = utc(f"2026-12-{day}T08:00:00Z")
            end = start + timedelta(hours=8)
            if day < 17:
                self.assertEqual("training" if day < 16 else "validation", daylight(self.plan, start, end))
            else:
                with self.assertRaises(ValueError):
                    daylight(self.plan, start, end)
            with self.assertRaises(ValueError):
                daylight(self.plan, start, end - timedelta(seconds=1))
            with self.assertRaises(ValueError):
                daylight(self.plan, start + timedelta(minutes=1), end + timedelta(minutes=1))
