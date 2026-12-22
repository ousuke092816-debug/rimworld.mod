$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$audit = Join-Path $PSScriptRoot 'Audit-All26UiControllersMatrix_Wave9.ps1'
$dest = Join-Path $root 'work/codex-sprint-20261218-wave9/433b-Verification.md'
$fixture = Join-Path $root ('work/codex-sprint-20261218-wave9/433b-fixture-' + [Guid]::NewGuid().ToString('N'))
$results = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Check([bool]$ok, [string]$label) {
    if ($ok) { $results.Add('- PASS: ' + $label) }
    else { $script:failures++; $results.Add('- FAIL: ' + $label) }
}
try {
    $text = [IO.File]::ReadAllText($audit)
    $names = @([regex]::Matches($text, "'(?<name>RimWorld17[A-Za-z0-9]+(?:Controller|Window))'") | ForEach-Object { $_.Groups['name'].Value })
    Check ($names.Count -eq 26 -and @($names | Select-Object -Unique).Count -eq 26) 'Audit catalog contains 26 distinct names.'
    New-Item -ItemType Directory -Path (Join-Path $fixture 'Tools'), (Join-Path $fixture 'Source') -Force | Out-Null
    Copy-Item -LiteralPath $audit -Destination (Join-Path $fixture 'Tools/Audit.ps1')
    $allFound = $true
    foreach ($name in $names) {
        $files = @(Get-ChildItem (Join-Path $root 'Source') -Recurse -File -Filter ($name + '.cs'))
        if ($files.Count -ne 1) { $allFound = $false; continue }
        Copy-Item -LiteralPath $files[0].FullName -Destination (Join-Path $fixture ('Source/' + $name + '.cs'))
    }
    Check $allFound 'Each catalog name resolves to exactly one original source.'
    $isolatedAudit = Join-Path $fixture 'Tools/Audit.ps1'
    $report = Join-Path $fixture 'work/codex-sprint-20261218-wave9/433a-All26UiMatrixReport.md'
    & $isolatedAudit -Dlc @() | Out-Null
    $baseline = [IO.File]::ReadAllText($report)
    $rows = @([regex]::Matches($baseline, '(?m)^\| `RimWorld17[^`]+` \|'))
    Check ($rows.Count -eq 26) 'Zero-DLC argument produces 26 inventory rows.'
    $rejected = $false
    try { & $isolatedAudit -Dlc @('Anomaly') | Out-Null } catch { $rejected = $true }
    Check $rejected 'Anomaly argument is rejected.'
    $first = Join-Path $fixture ('Source/' + $names[0] + '.cs')
    [IO.File]::AppendAllText($first, "`r`n// synthetic same-node collision fixture`r`nScribe_Values.Look(ref a, `"syntheticCollision433b`", 0);`r`nScribe_Values.Look(ref b, `"syntheticCollision433b`", 0);`r`n")
    $collisionReported = $false
    try {
        & $isolatedAudit -Dlc @() | Out-Null
        $synthetic = [IO.File]::ReadAllText($report)
        $collisionReported = $synthetic -match '(?i)(collision|duplicate).{0,100}syntheticCollision433b|syntheticCollision433b.{0,100}(collision|duplicate)'
    } catch { $collisionReported = $_.Exception.Message -match '(?i)(collision|duplicate)' }
    Check $collisionReported 'Synthetic duplicate Scribe key is explicitly diagnosed as a collision.'
    Check ($baseline -match '(?i)(zero|0)\s+(scribe\s+)?collisions') 'Baseline audit establishes zero Scribe collisions.'
} catch {
    $failures++
    $results.Add('- ERROR: ' + $_.Exception.Message)
} finally {
    $lines = @('# Batch 433b: independent verification', '', 'Static isolated-copy self-test. A lexical inventory cannot establish save-node scope, GUI restoration, or native 0-DLC behavior.', '', '## Results', '') + @($results) + @('', ('Failures: ' + $failures), '', ('Fixture: ' + $fixture), '', 'Usage limits: get_usage_limits unavailable; observations missing.', 'Native game and save/load were not executed; Tier 1 acceptance remains pending.')
    [IO.Directory]::CreateDirectory((Split-Path $dest -Parent)) | Out-Null
    [IO.File]::WriteAllLines($dest, $lines, (New-Object Text.UTF8Encoding($false)))
    $lines | Write-Output
}
if ($failures -ne 0) { exit 1 }
