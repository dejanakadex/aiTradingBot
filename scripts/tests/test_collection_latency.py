import importlib.util
import json
import pathlib
import tempfile
import unittest

spec = importlib.util.spec_from_file_location("latency", pathlib.Path(__file__).parents[1] / "analyze-collection-latency.py")
latency = importlib.util.module_from_spec(spec)
spec.loader.exec_module(latency)


class CollectionReportTests(unittest.TestCase):
    def test_empty_or_naive_time_cannot_look_ready(self):
        with self.assertRaises(ValueError):
            latency.utc("2026-11-20T12:00:00")
        result = latency.analyze([], latency.utc("2026-11-20T12:00:00Z"), latency.utc("2026-11-20T13:00:00Z"))
        self.assertFalse(result["localLatencyThresholdsMet"])
        self.assertFalse(result["minimum60TickWindowsPresent"])
        self.assertIsNone(result["storageAttribution"]["sampledMedianFlushMs"])
        self.assertIsNone(result["storageAttribution"]["sampledManifestSharePercent"])

    def test_overlap_and_other_instrument_do_not_inflate_evidence(self):
        metrics = {"Version": "collection-timing-v2", "Events": 10, "FailedProcessing": 0,
                   "NegativeQueueClockDeltas": 0, "ReceiveAgeOverTwoSeconds": 0,
                   "Pipeline": {"P99UpperMs": 5}, "MaxPipelineMs": 6,
                   "QueueMonotonic": {"P99UpperMs": 8, "MaxMs": 10}}
        line = "Tick latency Instrument=EURUSD AsOfUtc=2026-11-20T12:01:00Z Metrics=" + json.dumps(metrics) + "\n"
        with tempfile.TemporaryDirectory() as folder:
            path = pathlib.Path(folder) / "log.txt"
            path.write_text(line + line + line.replace("EURUSD", "GBPUSD"), encoding="utf-8")
            result = latency.analyze([path, path], latency.utc("2026-11-20T12:00:00Z"), latency.utc("2026-11-20T13:00:00Z"), "EURUSD")
        self.assertEqual(1, result["tickWindows"])
        self.assertEqual(10, result["events"])
        self.assertEqual(5, result["worstWindowPipelineP99UpperMs"])
        self.assertFalse(result["localLatencyThresholdsMet"])  # No storage evidence.
        self.assertFalse(result["minimum60TickWindowsPresent"])

    def test_journal_times_and_durable_batches_remain_independent_of_flush_maxima(self):
        stamp = "2026-11-20T12:05:00Z"
        oldest = {"Milliseconds": 8000, "BeforeWriteMs": 7900, "WriteMs": 100, "Rows": 10}
        metrics = {"Failures": 0, "OldestDurableBatch": oldest, "Flush": {"MaxMs": 1700}}
        validation = ("Revalidated dataset journal Files=20 Depth=8 Phase=Checkpoint TotalMs=540.2 "
                      "DeltaReadSumMs=1800.9 DeltasAtLeast100Ms=4 SlowestFileHashMs=2.3")
        lines = [validation, validation + " AsOfUtc=" + stamp, validation + " AsOfUtc=2026-11-20T13:00:00Z",
                 f"Dataset storage latency AsOfUtc={stamp} Metrics=" + json.dumps(metrics)]
        with tempfile.TemporaryDirectory() as folder:
            path = pathlib.Path(folder) / "log.txt"
            path.write_text("\n".join(lines) + "\n", encoding="utf-8")
            result = latency.analyze([path, path], latency.utc("2026-11-20T12:00:00Z"), latency.utc("2026-11-20T13:00:00Z"))
        detail = result["storageAttribution"]
        self.assertEqual([oldest], detail["oldestDurableBatches"])
        self.assertEqual(1, len(detail["journalValidations"]))
        validation = detail["journalValidations"][0]
        self.assertEqual(540.2, validation["TotalMs"])
        self.assertEqual(1800.9, validation["DeltaReadSumMs"])
        self.assertEqual(4, validation["DeltasAtLeast100Ms"])
        self.assertEqual(1700, result["maxFlushMs"])
        self.assertIsNone(result["maxEnqueueToDurableMs"])
        self.assertFalse(result["localLatencyThresholdsMet"])

    def test_storage_attribution_uses_paired_observations_not_histogram_maxima(self):
        lines = []
        for minute, wall, read, write in [(1, 100, 10, 20), (2, 200, 80, 60)]:
            metric = {"Failures": 0, "Flush": {"MaxMs": 9999},
                      "Phases": {"ManifestRead": {"MaxMs": 9999}, "ManifestWrite": {"MaxMs": 9999}},
                      "SlowestFlush": {"Milliseconds": wall, "Rows": 10,
                                       "Phases": {"ManifestRead": read, "ManifestWrite": write}}}
            lines.append(f"Dataset storage latency AsOfUtc=2026-11-20T12:0{minute}:00Z Metrics=" + json.dumps(metric) + "\n")
        lines.append("Slow database transaction AsOfUtc=2026-11-20T12:03:00Z Milliseconds=1800 Phase=Commit\n")
        with tempfile.TemporaryDirectory() as folder:
            path = pathlib.Path(folder) / "log.txt"
            path.write_text("".join(lines) * 2, encoding="utf-8")
            result = latency.analyze([path, path], latency.utc("2026-11-20T12:00:00Z"), latency.utc("2026-11-20T13:00:00Z"))
        attribution = result["storageAttribution"]
        self.assertEqual(2, attribution["sampleCount"])
        self.assertEqual(150, attribution["sampledMedianFlushMs"])
        self.assertAlmostEqual(170 / 300 * 100, attribution["sampledManifestSharePercent"])
        self.assertEqual(200, attribution["largestFlushes"][0]["Milliseconds"])
        self.assertEqual(1800, result["maxSlowDatabaseMilliseconds"])
        self.assertFalse(result["localLatencyThresholdsMet"])


if __name__ == "__main__":
    unittest.main()
