"""Exercise the runner's failure handling with a fake dotnet, never a broker."""
import json
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest

REPO = Path(__file__).resolve().parents[2]


class ReviewChecksTests(unittest.TestCase):
    def run_case(self, mode, skip_build=True, scope="All"):
        # A disposable checkout-shaped directory: no runtime paths or real binaries.
        with tempfile.TemporaryDirectory(prefix="review-runner-") as temp:
            root = Path(temp)
            (root / "scripts").mkdir()
            shutil.copyfile(REPO / "scripts/verify-review-checks.ps1", root / "scripts/verify-review-checks.ps1")
            binaries = root / "TradingBot.Tests/bin/Release/net10.0"
            vendor = root / "third_party/ibkr/10.49.02"
            binaries.mkdir(parents=True)
            vendor.mkdir(parents=True)
            (binaries / "TradingBot.Tests.dll").write_bytes(b"fixture")
            (binaries / "CSharpAPI.dll").write_bytes(b"pinned-fixture")
            (vendor / "CSharpAPI.dll").write_bytes(b"pinned-fixture")
            wrapper = root / "run.ps1"
            wrapper.write_text(r'''
param([string] $Mode, [string] $Scope, [switch] $Skip)
$ErrorActionPreference = 'Stop'
function global:git {
    $global:LASTEXITCODE = 0
    if ($args[0] -eq 'rev-parse') { 'fixture-commit' }
}
function global:dotnet {
    $global:LASTEXITCODE = 0
    if ($args[0] -eq '--version') { '10.0.fixture'; return }
    if ($args[0] -eq 'restore' -and $Mode -eq 'restore-fails') { $global:LASTEXITCODE = 5; return }
    if ($args[0] -ne 'test') { return }
    if ($Mode -eq 'command-fails') { $global:LASTEXITCODE = 7; return }
    if ($Mode -eq 'no-trx') { return }
    $run = $args[[Array]::IndexOf($args, '--results-directory') + 1]
    $filter = $args[[Array]::IndexOf($args, '--filter') + 1]
    $names = @($filter.Split('|') | ForEach-Object { $_.Substring('FullyQualifiedName~'.Length).TrimEnd('.') })
    if ($Mode -eq 'missing-class') { $names = @($names | Select-Object -Skip 1) }
    $n = if ($Mode -eq 'empty') { 0 } else { $names.Count }
    $passed = if ($Mode -eq 'skipped') { $n - 1 } else { $n }
    $failed = if ($Mode -eq 'failed-counter') { 1 } else { 0 }
    $defs = ($names | ForEach-Object { '<UnitTest id="' + $_ + '"><TestMethod className="' + $_ + '" /></UnitTest>' }) -join ''
    $results = ($names | ForEach-Object { '<UnitTestResult testId="' + $_ + '" outcome="Passed" />' }) -join ''
    if ($Mode -eq 'unexecuted-class') {
        # The definitions are intact, but a second result for one class hides another.
        $results = $results.Replace($names[0], $names[1])
    }
    if ($Mode -eq 'orphan-id') { $results = $results.Replace($names[0], 'unknown') }
    if ($Mode -eq 'wrong-outcome') { $results = $results.Replace('Passed', 'Failed') }
    if ($Mode -eq 'wrong-total') { $n++; $passed++ }
    $xml = '<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010"><TestDefinitions>' + $defs +
        '</TestDefinitions><Results>' + $results + '</Results><ResultSummary><Counters total="' + $n + '" executed="' + $passed + '" passed="' +
        $passed + '" failed="' + $failed + '" /></ResultSummary></TestRun>'
    [IO.File]::WriteAllText((Join-Path $run 'review.trx'), $xml)
}
try { & "$PSScriptRoot/scripts/verify-review-checks.ps1" -Scope $Scope -SkipBuild:$Skip }
catch { Write-Output $_.Exception.Message; exit 1 }
''', encoding="utf-8")
            command = ["pwsh", "-NoProfile", "-File", str(wrapper), "-Mode", mode, "-Scope", scope]
            if skip_build:
                command.append("-Skip")
            run = subprocess.run(command, cwd=root, capture_output=True, text=True, timeout=60)
            reports = list(root.glob("TestResults/review-checks/*/summary.json"))
            self.assertEqual(len(reports), 1, run.stdout + run.stderr)
            return run, json.loads(reports[0].read_text(encoding="utf-8-sig"))

    def test_scopes_produce_nonempty_distinct_evidence(self):
        classes = {}
        for scope in ("Strategy", "Orders", "All"):
            run, report = self.run_case("success", scope=scope)
            self.assertEqual(run.returncode, 0, run.stdout + run.stderr)
            self.assertTrue(report["passed"])
            self.assertFalse(report["canSendOrders"])
            self.assertTrue(report["trxSha256"])
            classes[scope] = set(report["testClasses"])
            self.assertEqual(set(report["passedByClass"]), classes[scope])
            self.assertEqual(sum(report["passedByClass"].values()), report["counts"]["passed"])
        self.assertEqual(classes["All"], classes["Strategy"] | classes["Orders"])
        self.assertNotEqual(classes["Strategy"], classes["Orders"])
        shared = {"TradingBot.Tests." + name for name in (
            "TickMarketDataTests", "MarketDataSubscriptionHostedServiceTests",
            "ForexFeedConsistencyTests", "StockCompatibilityBaselineTests",
        )}
        self.assertTrue(shared <= classes["Strategy"] & classes["Orders"])
        # Independent acceptance list from docs/CRYPTO_PLAN.md, K1 through K5.
        required = {"TradingBot.Tests." + name for name in (
            "TradingSettingsTests", "ForexInstrumentConfigurationTests",
            "StockCompatibilityBaselineTests", "TickMarketDataTests",
            "MarketDataSubscriptionHostedServiceTests", "ParquetMarketDatasetStoreTests",
            "ShortAggregateTests",
        )}
        for scope in ("Strategy", "All"):
            self.assertEqual(required - classes[scope], set(), scope)

    def test_definitions_without_passing_results_are_not_coverage(self):
        run, report = self.run_case("unexecuted-class")
        self.assertNotEqual(run.returncode, 0)
        self.assertFalse(report["passed"])
        self.assertIn("class", report["error"].lower())

    def test_no_trx_is_not_success(self):
        run, report = self.run_case("no-trx")
        self.assertNotEqual(run.returncode, 0)
        self.assertFalse(report["passed"])

    def test_empty_skipped_or_missing_class_fails_closed(self):
        for mode in ("empty", "skipped", "missing-class", "failed-counter",
                     "orphan-id", "wrong-outcome", "wrong-total"):
            with self.subTest(mode=mode):
                run, report = self.run_case(mode)
                self.assertNotEqual(run.returncode, 0)
                self.assertFalse(report["passed"])
                self.assertTrue(report["error"])

    def test_native_test_failure_is_not_swallowed(self):
        run, report = self.run_case("command-fails")
        self.assertNotEqual(run.returncode, 0)
        self.assertIn("test failed (7)", report["error"])

    def test_restore_failure_stops_before_tests(self):
        run, report = self.run_case("restore-fails", skip_build=False)
        self.assertNotEqual(run.returncode, 0)
        self.assertIn("restore failed (5)", report["error"])
        self.assertIsNone(report["counts"])


if __name__ == "__main__":
    unittest.main()
