param(
    [Parameter(Mandatory = $true)][string] $RuntimeDirectory,
    [ValidateSet(7497, 4002)][int] $PaperPort = 7497,
    [ValidateRange(1, 2147483647)][int] $ClientId = 96,
    [ValidateRange(1024, 65535)][int] $WebPort = 5098
)

# One bounded watchdog invocation. Windows Task Scheduler supplies startup + retries.
# No credentials, publish, broker orders, rules renewal, or repair of missing ticks.
$ErrorActionPreference = 'Stop'
if ($RuntimeDirectory -notmatch '^[A-Za-z]:[\\/]' -and $RuntimeDirectory -notmatch '^/') {
    throw 'RuntimeDirectory must be absolute.'
}
$runtimeRoot = [IO.Path]::GetFullPath($RuntimeDirectory)
if (-not (Test-Path -LiteralPath $runtimeRoot -PathType Container)) { throw 'Existing runtime required.' }
$status = [ordered]@{ CheckedUtc = [DateTime]::UtcNow.ToString('o'); State = 'Starting'; CanUsePrices = $false }
$exitCode = 0
try {
    if (Test-Path -LiteralPath (Join-Path $runtimeRoot 'collection-recovery.disabled')) {
        $status.State = 'Disabled'
    } else {
        $status.StartResult = (& (Join-Path $PSScriptRoot 'start-forex-collection.ps1') `
            -RuntimeDirectory $runtimeRoot -PaperPort $PaperPort -ClientId $ClientId -WebPort $WebPort `
            -Background -SkipPublish -IfNotRunning) -join ' '
        try {
            $feed = @(Invoke-RestMethod -Uri "http://127.0.0.1:$WebPort/api/market-data/forex-consistency" -TimeoutSec 5) |
                Where-Object { $_.instrumentId -eq 'FX-CASH-EUR-USD-IDEALPRO' } | Select-Object -First 1
            $fresh = $feed -and $feed.updatedUtc -and
                ([DateTime]::UtcNow - [DateTime]::Parse($feed.updatedUtc).ToUniversalTime()).TotalSeconds -le 30
            $status.CanUsePrices = [bool]($feed -and $feed.canUsePrices -and $fresh)
            $status.State = if ($status.CanUsePrices) { 'Healthy' } else { 'AwaitingFeed' }
            $status.FeedState = if ($feed) { $feed.state } else { 'Unavailable' }
            $status.FeedUpdatedUtc = if ($feed) { $feed.updatedUtc } else { $null }
        } catch {
            # A running collector waits/reconnects internally. Never kill it for TWS logout,
            # market closure or a slow HTTP response; this would erase useful diagnostics.
            $status.State = 'AwaitingWebOrFeed'
        }
    }
} catch {
    $status.State = 'RecoveryFailed'
    $status.Error = $_.Exception.Message
    $exitCode = 1
}
$json = $status | ConvertTo-Json -Compress
$statusPath = Join-Path $runtimeRoot 'collection-recovery-status.json'
$tempPath = "$statusPath.$([Guid]::NewGuid().ToString('N')).tmp"
$json | Set-Content -LiteralPath $tempPath -Encoding UTF8
Move-Item -LiteralPath $tempPath -Destination $statusPath -Force
$logPath = Join-Path $runtimeRoot 'collection-recovery.log'
if ((Test-Path -LiteralPath $logPath) -and (Get-Item -LiteralPath $logPath).Length -gt 2MB) {
    Move-Item -LiteralPath $logPath -Destination "$logPath.1" -Force
}
$json | Add-Content -LiteralPath $logPath -Encoding UTF8
Write-Output $json
exit $exitCode
