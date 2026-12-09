param(
    [Parameter(Mandatory = $true)][string] $RuntimeDirectory,
    [ValidateSet(7497, 4002)][int] $PaperPort = 7497,
    [ValidateRange(1, 2147483647)][int] $ClientId = 96,
    [ValidateRange(1024, 65535)][int] $WebPort = 5098,
    [string] $TaskName = 'aiTradingBot-EURUSD-Collection-Recovery',
    [switch] $PrepareOnly
)

$ErrorActionPreference = 'Stop'
if ($RuntimeDirectory -notmatch '^[A-Za-z]:[\\/]') { throw 'A local absolute Windows runtime path is required.' }
$runtimeRoot = [IO.Path]::GetFullPath($RuntimeDirectory)
if ($runtimeRoot.Contains('"')) { throw 'Quotes are not supported in runtime paths.' }
if (-not (Test-Path -LiteralPath (Join-Path $runtimeRoot 'app/TradingBot.Web.dll'))) {
    throw 'Publish the collection runtime explicitly before installing recovery.'
}
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$deploy = Join-Path $runtimeRoot 'recovery'
New-Item -ItemType Directory -Path $deploy -Force | Out-Null
foreach ($file in @('start-forex-collection.ps1', 'watch-forex-collection.ps1')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination (Join-Path $deploy $file) -Force
}
# Built-in Windows PowerShell remains available after Codex/runtime package updates.
$powershell = Join-Path $env:SystemRoot 'System32/WindowsPowerShell/v1.0/powershell.exe'
$worker = Join-Path $deploy 'watch-forex-collection.ps1'
$arguments = '-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -File "{0}" -RuntimeDirectory "{1}" -PaperPort {2} -ClientId {3} -WebPort {4}' -f `
    $worker, $runtimeRoot, $PaperPort, $ClientId, $WebPort
$action = New-ScheduledTaskAction -Execute $powershell -Argument $arguments -WorkingDirectory $runtimeRoot
$triggers = @(
    (New-ScheduledTaskTrigger -AtStartup),
    (New-ScheduledTaskTrigger -AtLogOn -User $identity.Name),
    (New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(1) -RepetitionInterval (New-TimeSpan -Minutes 1))
)
$settings = New-ScheduledTaskSettingsSet -MultipleInstances IgnoreNew -StartWhenAvailable `
    -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Minutes 2)
# Same user, least privilege, passwordless S4U: local runtime/loopback only, no network shares.
# Registration of a task able to run before interactive login requires administrator rights.
$principal = New-ScheduledTaskPrincipal -UserId $identity.Name -LogonType S4U -RunLevel Limited
$task = New-ScheduledTask -Action $action -Trigger $triggers -Settings $settings -Principal $principal `
    -Description 'EUR/USD AnalysisOnly collector recovery; no orders. TWS still requires its own login.'
$xml = Export-ScheduledTask -InputObject $task
$xml | Set-Content -LiteralPath (Join-Path $deploy 'scheduled-task.xml') -Encoding UTF8
if ($PrepareOnly) { Write-Output "Prepared task and scripts: $deploy. Nothing registered or started."; return }
$existing = Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
if ($existing -and (@($existing.Actions).Count -ne 1 -or $existing.Actions.Arguments -ne $arguments)) {
    throw 'A different task already uses this name; it was not overwritten.'
}
Register-ScheduledTask -TaskName $TaskName -InputObject $task -Force | Out-Null
Start-ScheduledTask -TaskName $TaskName
Get-ScheduledTask -TaskName $TaskName | Select-Object TaskName, State
