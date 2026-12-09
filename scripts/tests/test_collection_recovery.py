"""Recovery safety checks with disposable runtimes and fake process/broker boundaries."""
import json
from pathlib import Path
import shutil
import socket
import subprocess
import tempfile
import unittest

REPO = Path(__file__).resolve().parents[2]


class CollectionRecoveryTests(unittest.TestCase):
    def run_start(self, mode):
        with tempfile.TemporaryDirectory(prefix="collection-recovery-") as temp:
            root = Path(temp)
            app = root / "app"
            app.mkdir()
            if mode != "missing":
                (app / "TradingBot.Web.dll").write_bytes(b"not an executable")
            shutil.copyfile(REPO / "scripts/start-forex-collection.ps1", root / "start.ps1")
            wrapper = root / "run.ps1"
            wrapper.write_text(r'''
param([string] $Mode, [int] $Port)
$ErrorActionPreference = 'Stop'
function global:Get-CimInstance {
    $guards = '--IbkrSettings:ReadOnlyApi=true --TradingSettings:Enabled=false --TradingSettings:OperatingMode=AnalysisOnly --TradingSettings:LiveTradingExplicitlyEnabled=false --TradingSettings:ForexPaperExecutionEnabled=false --ForexResearch:AutomaticPaperSignalsEnabled=false'
    if ($Mode -eq 'unsafe') { $guards = $guards.Replace('--TradingSettings:Enabled=false', '--TradingSettings:Enabled=true') }
    if ($Mode -in @('running', 'unsafe', 'duplicate')) {
        [pscustomobject]@{ ProcessId=123; CommandLine=('dotnet "' + (Join-Path $PSScriptRoot 'app/TradingBot.Web.dll') + '" ' + $guards) }
        if ($Mode -eq 'duplicate') { [pscustomobject]@{ProcessId=124; CommandLine=('dotnet "' + (Join-Path $PSScriptRoot 'app/TradingBot.Web.dll') + '" ' + $guards)} }
    }
}
function global:Get-Command { [pscustomobject]@{ Source='fake-dotnet' } }
function global:Get-FileHash {
    [pscustomobject]@{ Hash=$(if ($Mode -eq 'bad-dll') { 'WRONG' } else { '6CAA826F09F5C9860E1729FDAC95E7EAB4E58C9CE1F60DCDE09F4069C9BB8D3D' }) }
}
function global:Start-Process {
    param($FilePath, $ArgumentList, $WorkingDirectory, $WindowStyle, [switch]$PassThru, $RedirectStandardOutput, $RedirectStandardError)
    if ($WindowStyle -ne 'Hidden') { throw 'Visible process forbidden' }
    $ArgumentList | ConvertTo-Json | Set-Content (Join-Path $PSScriptRoot 'launch.json')
    [pscustomobject]@{ Id=456 }
}
function global:dotnet { throw 'Unattended publish forbidden' }
$lock = $null
try {
    if ($Mode -eq 'locked') { $lock=[IO.File]::Open((Join-Path $PSScriptRoot 'collector-start.lock'), 'OpenOrCreate', 'ReadWrite', 'None') }
    & "$PSScriptRoot/start.ps1" -RuntimeDirectory $PSScriptRoot -Background -SkipPublish -IfNotRunning -WebPort $Port
} catch { Write-Output $_.Exception.Message; exit 1 }
finally { if ($lock) { $lock.Dispose() } }
''', encoding="utf-8")
            with socket.socket() as sock:
                sock.bind(("127.0.0.1", 0))
                port = sock.getsockname()[1]
                if mode != "port-busy":
                    sock.close()
                else:
                    sock.listen()
                run = subprocess.run(["pwsh", "-NoProfile", "-File", str(wrapper),
                                      "-Mode", mode, "-Port", str(port)],
                                     capture_output=True, text=True, timeout=30)
            launched = root / "launch.json"
            return run, json.loads(launched.read_text(encoding="utf-8-sig")) if launched.exists() else None

    def test_absent_process_starts_with_guards_without_publish(self):
        run, args = self.run_start("absent")
        self.assertEqual(run.returncode, 0, run.stdout + run.stderr)
        for flag in ["--IbkrSettings:ReadOnlyApi=true", "--TradingSettings:Enabled=false",
                     "--TradingSettings:OperatingMode=AnalysisOnly", "--TradingSettings:LiveTradingExplicitlyEnabled=false",
                     "--TradingSettings:ForexPaperExecutionEnabled=false", "--ForexResearch:AutomaticPaperSignalsEnabled=false"]:
            self.assertIn('"' + flag + '"', args)

    def test_existing_process_is_not_duplicated(self):
        run, args = self.run_start("running")
        self.assertEqual(run.returncode, 0, run.stdout + run.stderr)
        self.assertIsNone(args)

    def test_unsafe_duplicate_missing_changed_locked_or_busy_never_launch(self):
        for mode in ["unsafe", "duplicate", "missing", "bad-dll", "locked", "port-busy"]:
            with self.subTest(mode=mode):
                run, args = self.run_start(mode)
                self.assertNotEqual(run.returncode, 0, run.stdout + run.stderr)
                self.assertIsNone(args)

    def run_watch(self, mode):
        with tempfile.TemporaryDirectory(prefix="collection-watch-") as temp:
            root = Path(temp)
            shutil.copyfile(REPO / "scripts/watch-forex-collection.ps1", root / "watch.ps1")
            (root / "start-forex-collection.ps1").write_text(r'''
param($RuntimeDirectory, $PaperPort, $ClientId, $WebPort, [switch]$Background, [switch]$SkipPublish, [switch]$IfNotRunning)
if (-not ($Background -and $SkipPublish -and $IfNotRunning)) { throw 'Recovery flags missing' }
if ($Mode -eq 'launch-fails') { throw 'Simulated startup failure' }
'called' | Set-Content (Join-Path $PSScriptRoot 'called.txt')
'Collector already running: 123.'
''', encoding="utf-8")
            (root / "run.ps1").write_text(r'''
param([string]$Mode)
function global:Invoke-RestMethod {
    if ($Mode -eq 'offline') { throw 'TWS unavailable' }
    $age = if ($Mode -eq 'stale') { 120 } else { 0 }
    [pscustomobject]@{instrumentId='FX-CASH-EUR-USD-IDEALPRO';state='Healthy';canUsePrices=$true;updatedUtc=[DateTime]::UtcNow.AddSeconds(-$age).ToString('o')}
}
& "$PSScriptRoot/watch.ps1" -RuntimeDirectory $PSScriptRoot
exit $LASTEXITCODE
''', encoding="utf-8")
            if mode == "disabled":
                (root / "collection-recovery.disabled").touch()
            run = subprocess.run(["pwsh", "-NoProfile", "-File", str(root / "run.ps1"), "-Mode", mode],
                                 capture_output=True, text=True, timeout=30)
            status = json.loads((root / "collection-recovery-status.json").read_text(encoding="utf-8-sig"))
            return run, status, (root / "called.txt").exists()

    def test_watch_distinguishes_process_and_feed_readiness(self):
        for mode, state in [("healthy", "Healthy"), ("stale", "AwaitingFeed"), ("offline", "AwaitingWebOrFeed")]:
            with self.subTest(mode=mode):
                run, status, called = self.run_watch(mode)
                self.assertEqual(run.returncode, 0, run.stdout + run.stderr)
                self.assertEqual(status["State"], state)
                self.assertEqual(status["CanUsePrices"], mode == "healthy")
                self.assertTrue(called)

    def test_pause_and_launch_failure(self):
        for mode, state, code in [("disabled", "Disabled", 0), ("launch-fails", "RecoveryFailed", 1)]:
            with self.subTest(mode=mode):
                run, status, called = self.run_watch(mode)
                self.assertEqual(run.returncode, code, run.stdout + run.stderr)
                self.assertEqual(status["State"], state)
                self.assertFalse(called)


if __name__ == "__main__":
    unittest.main()
