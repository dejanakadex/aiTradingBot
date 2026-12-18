param(
    [ValidateSet('All', 'Strategy', 'Orders')][string] $Scope = 'All',
    # Use only after a Release build of this exact working tree (e.g. CI).
    [switch] $SkipBuild
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repoRoot = Split-Path -Parent $PSScriptRoot
$runRoot = Join-Path $repoRoot "TestResults/review-checks/$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $runRoot -Force | Out-Null

# Existing tests only. No Web host, broker, operational DB or dataset input.
$strategy = @(
    'TradingSettingsTests',
    'TickMarketDataTests', 'MarketDataSubscriptionHostedServiceTests', 'ShortAggregateTests',
    'ForexInstrumentConfigurationTests', 'ForexFeedConsistencyTests',
    'ParquetMarketDatasetStoreTests', 'ParquetManifestJournalTests', 'CanonicalMarketDataTests', 'MarketSnapshotServiceTests',
    'FeatureEngineTests', 'ForexFeatureTests', 'ForexClockSkewTests', 'ForexDatasetSnapshotTests',
    'ForexDatasetReviewTests', 'ForexDatasetDerivationTests', 'ForexCollectionStreamAuditTests',
    'ForexReplayCoverageTests', 'ForexStreamingReplayTests', 'ForexResearchTests',
    'ForexResearchPreparationTests', 'DeterministicReplayServiceTests', 'ReplayTradeSimulatorTests',
    'CandidateLabelCalculatorTests', 'CandidateResearchServiceTests', 'CandidateLabelQueueTests', 'ResearchEvaluationCalculatorTests',
    'ResearchEvaluationServiceTests', 'NumericalModelServiceTests', 'StockCompatibilityBaselineTests', 'ForexWatermarkIndexTests'
)
$orders = @(
    'TickMarketDataTests', 'MarketDataSubscriptionHostedServiceTests',
    'OrderManagerTests', 'FakeIbkrOrderLifecycleTests', 'IbkrForexLifecycleAdapterTests',
    'IbkrConnectionServiceTests', 'BrokerStateReconciliationTests', 'TradingExecutionGuardTests',
    'ExitManagementServiceTests', 'ExitManagementHostedServiceTests', 'CompletedTradeAnalysisTests',
    'PaperFlowEndToEndTests', 'ForexPaperLifecycleTests', 'ForexFeedConsistencyTests',
    'PortfolioRiskServiceTests', 'SignalArbitrationServiceTests', 'OperationalSafetyTests',
    'AppSettingsSafetyTests', 'StockCompatibilityBaselineTests'
)
$selected = @(switch ($Scope) { 'Strategy' { $strategy }; 'Orders' { $orders }; 'All' { $strategy; $orders } })
$classes = @($selected | Sort-Object -Unique | ForEach-Object { "TradingBot.Tests.$_" })
$filter = ($classes | ForEach-Object { "FullyQualifiedName~$_." }) -join '|'
$report = [ordered]@{
    scope = $Scope; startedUtc = [DateTime]::UtcNow.ToString('o'); completedUtc = $null
    commit = $null; workingTreeDirty = $null; sdk = $null; skippedBuild = [bool]$SkipBuild
    testClasses = $classes; passedByClass = @{}; filter = $filter; passed = $false; counts = $null
    testAssemblySha256 = $null; ibkrAssemblySha256 = $null; trxSha256 = $null
    error = $null; canSendOrders = $false; evidenceLevel = 'Offline tests with simulated brokers'
}

function Invoke-Dotnet([string[]] $Arguments, [string] $LogName) {
    & dotnet @Arguments 2>&1 | Tee-Object -FilePath (Join-Path $runRoot $LogName) | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($Arguments[0]) failed ($LASTEXITCODE). See $LogName." }
}

Push-Location $repoRoot
try {
    $report.commit = (& git rev-parse HEAD | Out-String).Trim()
    if ($LASTEXITCODE -ne 0) { throw 'Cannot identify reviewed Git commit.' }
    $report.workingTreeDirty = [bool](& git status --porcelain)
    if ($LASTEXITCODE -ne 0) { throw 'Cannot read working tree status.' }
    $report.sdk = (& dotnet --version | Out-String).Trim()
    if ($LASTEXITCODE -ne 0) { throw 'Cannot read .NET SDK version.' }
    if (-not $SkipBuild) {
        Invoke-Dotnet @('restore', 'TradingBot.sln', '-m:1') 'restore.log'
        Invoke-Dotnet @('build', 'TradingBot.sln', '-c', 'Release', '--no-restore', '-m:1') 'build.log'
    }
    $assembly = Join-Path $repoRoot 'TradingBot.Tests/bin/Release/net10.0/TradingBot.Tests.dll'
    $api = Join-Path $repoRoot 'TradingBot.Tests/bin/Release/net10.0/CSharpAPI.dll'
    $vendor = Join-Path $repoRoot 'third_party/ibkr/10.49.02/CSharpAPI.dll'
    $report.testAssemblySha256 = (Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash
    $report.ibkrAssemblySha256 = (Get-FileHash -LiteralPath $api -Algorithm SHA256).Hash
    if ($report.ibkrAssemblySha256 -ne (Get-FileHash -LiteralPath $vendor -Algorithm SHA256).Hash) {
        throw 'Test output does not contain the pinned IBKR assembly.'
    }
    Invoke-Dotnet @('test', 'TradingBot.Tests/TradingBot.Tests.csproj', '-c', 'Release', '--no-build',
        '--no-restore', '--filter', $filter, '--logger', 'trx;LogFileName=review.trx',
        '--results-directory', $runRoot) 'tests.log'
    $trxPath = Join-Path $runRoot 'review.trx'
    # A zero exit code alone is insufficient: vstest can succeed with zero matches.
    [xml] $trx = Get-Content -LiteralPath $trxPath -Raw
    $c = $trx.TestRun.ResultSummary.Counters
    $report.counts = @{ total = [int]$c.total; executed = [int]$c.executed; passed = [int]$c.passed; failed = [int]$c.failed }
    if ([int]$c.total -le 0 -or [int]$c.failed -ne 0 -or [int]$c.passed -ne [int]$c.total -or [int]$c.executed -ne [int]$c.total) {
        throw 'Review suite has no tests, failures, or skipped/unexecuted cases.'
    }
    # A test definition can exist without an executed result. Join on the TRX test ID.
    $byId = @{}
    foreach ($definition in $trx.TestRun.TestDefinitions.UnitTest) {
        $byId.Add($definition.id, $definition.TestMethod.className)
    }
    $results = @($trx.TestRun.Results.UnitTestResult)
    if ($results.Count -ne [int]$c.passed) { throw 'TRX result count differs from the pass counter.' }
    foreach ($result in $results) {
        $class = $byId[$result.testId]
        if (!$class -or $result.outcome -ne 'Passed') { throw 'Unmapped or unsuccessful TRX result.' }
        $report.passedByClass[$class] = 1 + [int]$report.passedByClass[$class]
    }
    $missing = @($classes | Where-Object { !$report.passedByClass.ContainsKey($_) })
    if ($missing.Count) { throw "Expected test classes absent from TRX: $($missing -join ', ')" }
    $report.trxSha256 = (Get-FileHash -LiteralPath $trxPath -Algorithm SHA256).Hash
    $report.passed = $true
}
catch {
    $report.error = $_.Exception.Message
    throw
}
finally {
    $report.completedUtc = [DateTime]::UtcNow.ToString('o')
    $report | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $runRoot 'summary.json') -Encoding utf8
    Pop-Location
    Write-Host "Review evidence: $runRoot"
}
