#requires -Version 7.0
# Render the initial context locally. Never print or persist the raw prompt.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = Split-Path $PSScriptRoot -Parent
$cli = (Get-Command codex -CommandType Application | Select-Object -First 1).Source
$guides = [ordered]@{}
foreach ($dir in '.', 'TradingBot.Infrastructure', 'TradingBot.ModelOps') {
    $file = Join-Path $repo $dir 'AGENTS.md'
    $body = (Get-Content -LiteralPath $file -Raw -Encoding utf8).Replace("`r", '').Trim()
    if (!$body) { throw "Empty instructions in $dir" }
    $guides[$dir] = $body
}

foreach ($scope in 'Strategy', 'Orders', 'All') {
    if (!$guides['.'].Contains("./scripts/verify-review-checks.ps1 -Scope $scope")) {
        throw "Missing root review command for $scope"
    }
}

# Compare the root's promised guides with the files on disk and the CLI catalog.
$skills = @(Get-ChildItem -LiteralPath (Join-Path $repo '.agents/skills') -Directory |
    Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'SKILL.md') -PathType Leaf } |
    ForEach-Object { $_.Name })
$linked = @([regex]::Matches($guides['.'], '\(\.agents/skills/([a-z0-9-]+)/SKILL\.md\)') |
    ForEach-Object { $_.Groups[1].Value })
if (!$skills.Count -or !$linked.Count -or (Compare-Object $skills $linked -CaseSensitive)) {
    throw 'Root skill links and installed project skills differ'
}

foreach ($dir in $guides.Keys) {
    Push-Location (Join-Path $repo $dir)
    try {
        # Fresh CLI process per directory. No model request, Web host or broker.
        $json = & $cli debug prompt-input 'Check project guidance only.' 2>$null | Out-String
        if ($LASTEXITCODE -ne 0) {
            throw "Could not render $dir. Check Codex CLI support for debug prompt-input."
        }
        try {
            $items = $json | ConvertFrom-Json -AsHashtable -Depth 100
            $catalog = ($(foreach ($item in $items) {
                if ($item['type'] -ne 'message' -or $item['role'] -notin 'developer', 'user') { continue }
                foreach ($part in $item['content']) {
                    if ($part['type'] -eq 'input_text') { $part['text'] }
                }
            }) -join "`n").Replace('\', '/')
            $text = ($(foreach ($item in $items) {
                if ($item['type'] -ne 'message' -or $item['role'] -ne 'user') { continue }
                foreach ($part in $item['content']) {
                    if ($part['type'] -eq 'input_text') { $part['text'] }
                }
            }) -join "`n").Replace("`r", '')
        }
        catch { throw "Unexpected Codex prompt format for $dir" }

        $rootIndex = $text.IndexOf($guides['.'], [StringComparison]::Ordinal)
        if ($rootIndex -lt 0) { throw "Missing or truncated root instructions in $dir" }
        foreach ($child in $guides.Keys) {
            if ($child -eq '.') { continue }
            $index = $text.IndexOf($guides[$child], [StringComparison]::Ordinal)
            if ($dir -eq $child) {
                if ($index -le $rootIndex) { throw "Expected root followed by $child instructions" }
            } elseif ($index -ge 0) { throw "Unexpected $child instructions in $dir" }
        }
        foreach ($skill in $skills) {
            # CLI paths can have aliased roots. Ignore Markdown links in AGENTS.md.
            $name = [regex]::Escape($skill)
            if ($catalog -cnotmatch "(?m)^[ \t]*-[ \t]+${name}[ \t]*:[^\r\n]*?/${name}/SKILL\.md\b") {
                throw "Missing CLI catalog entry for $skill in $dir"
            }
        }
        Write-Output "PASS $dir (guides in order, $($skills.Count) project skills listed)"
    }
    finally {
        Remove-Variable json, items, item, part, text, catalog -ErrorAction SilentlyContinue
        Pop-Location
    }
}
