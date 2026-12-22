$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$dest = Join-Path $root 'work/codex-sprint-20261219-wave10/478b-Verification.md'
$fixture = Join-Path $root ('work/codex-sprint-20261219-wave10/478b-fixture-' + [Guid]::NewGuid().ToString('N'))
$results = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Check([bool]$ok, [string]$label) {
    if ($ok) { $results.Add('- PASS: ' + $label) }
    else { $script:failures++; $results.Add('- FAIL: ' + $label) }
}
try {
    $catalog = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Audit-All26UiControllersMatrix_Wave9.ps1'))
    $names = @([regex]::Matches($catalog, "'(?<name>RimWorld17[A-Za-z0-9]+(?:Controller|Window))'") | ForEach-Object { $_.Groups['name'].Value })
    Check ($names.Count -eq 26 -and @($names | Select-Object -Unique).Count -eq 26) 'Catalog has 26 distinct UI names.'
    $null = New-Item -ItemType Directory -Path (Join-Path $fixture 'Tools'), (Join-Path $fixture 'Source') -Force
    Copy-Item (Join-Path $PSScriptRoot 'Audit-All26UiControllersMatrix_Wave9.ps1') (Join-Path $fixture 'Tools')
    Copy-Item (Join-Path $PSScriptRoot 'Audit-All26UiMatrixV3_Wave10.ps1') (Join-Path $fixture 'Tools')
    $found = 0
    foreach ($name in $names) {
        $files = @(Get-ChildItem (Join-Path $root 'Source') -Recurse -File -Filter ($name + '.cs'))
        if ($files.Count -ne 1) { throw "Expected one original file for $name; found $($files.Count)" }
        Copy-Item -LiteralPath $files[0].FullName -Destination (Join-Path $fixture ('Source/' + $name + '.cs'))
        $found++
    }
    Check ($found -eq 26) 'All 26 actual UI files resolve uniquely and were copied into the fixture.'
    $audit = Join-Path $fixture 'Tools/Audit-All26UiMatrixV3_Wave10.ps1'
    $report = Join-Path $fixture 'work/codex-sprint-20261219-wave10/478a-All26UiMatrixV3Report.md'
    & $audit -Dlc @() | Out-Null
    $baseline = [IO.File]::ReadAllText($report)
    Check (@([regex]::Matches($baseline, '(?m)^\| `RimWorld17[^`]+` \|')).Count -eq 26) 'Base input produces 26 inventory rows.'
    Check ($baseline.Contains('Base (0 DLC): unverified') -and @([regex]::Matches($baseline, '(?m)^- .+: unverified\s*$')).Count -eq 16) 'All 16 DLC configurations, including Base, are explicitly unverified.'
    $rejected = $false
    try { & $audit -Dlc @('Anomaly') | Out-Null } catch { $rejected = $_.Exception.Message -match 'Unsupported DLC' }
    Check $rejected 'Unsupported Anomaly input is rejected.'
    $first = Join-Path $fixture ('Source/' + $names[0] + '.cs')
    [IO.File]::AppendAllText($first, "`r`nScribe_Values.Look(ref a, `"syntheticCollision478b`", 0);`r`nScribe_Values.Look(ref b, `"syntheticCollision478b`", 0);`r`n")
    & $audit -Dlc @() | Out-Null
    $synthetic = [IO.File]::ReadAllText($report)
    $match = [regex]::Match($synthetic, '(?m)^- `syntheticCollision478b`: (?<locations>.+)$')
    Check ($match.Success -and @([regex]::Matches($match.Groups['locations'].Value, [regex]::Escape($names[0] + '.cs:'))).Count -eq 2) 'Synthetic duplicate key is reported with both source locations.'
} catch {
    $failures++
    $results.Add('- ERROR: ' + $_.Exception.Message)
} finally {
    $lines = @('# Batch 478b verification', '', 'Isolated-copy static scanner test. Duplicate literals are candidates, not proof of same-node collision. DLC rows enumerate inputs only; runtime 0-DLC safety and save/load are not tested.', '', '## Results', '') + @($results) + @('', ('Failures: ' + $failures), ('Fixture: ' + $fixture), 'Usage limits: get_usage_limits unavailable; observations missing.')
    [IO.Directory]::CreateDirectory((Split-Path $dest -Parent)) | Out-Null
    [IO.File]::WriteAllLines($dest, $lines, (New-Object Text.UTF8Encoding($false)))
    $lines | Write-Output
}
if ($failures -ne 0) { exit 1 }
