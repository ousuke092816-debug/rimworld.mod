$ErrorActionPreference = 'Stop'
$base = 'C:\Inheritance\work\codex-sprint-20261219-wave10'
$root = Join-Path $base ('477b-fixture-' + [guid]::NewGuid().ToString('N'))
$report = Join-Path $root 'audit.md'
New-Item -ItemType Directory -Path (Join-Path $root 'Textures\Example') -Force | Out-Null
[IO.File]::WriteAllText((Join-Path $root 'defs.xml'), '<Defs><ThingDef><texPath>Example/Exact</texPath></ThingDef><ThingDef><texPath>Example/Directional</texPath></ThingDef></Defs>')
foreach ($name in @('Exact.png','Directional_north.png','Directional_south.png','Directional_east.png','Directional_west.png')) {
    [IO.File]::WriteAllBytes((Join-Path $root ('Textures\Example\' + $name)), [byte[]]@(137,80,78,71))
}
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
try {
    & (Join-Path $PSScriptRoot 'Audit-ArtTexPathExactV3_Wave10.ps1') -Root $root -Report $report
    $content = [IO.File]::ReadAllText($report)
    foreach ($case in @(@('exact','Example/Exact','1'), @('directional','Example/Directional','4'))) {
        $line = @($content -split "`n" | Where-Object { $_.Contains('`' + $case[1] + '`') })
        $ok = $line.Count -eq 1 -and $line[0] -match ('local candidates: ' + $case[2] + '\s*$')
        if (-not $ok) { $failed++ }
        $results.Add(('{0}: {1}; expected {2}; actual {3}' -f $case[0], $(if ($ok) {'PASS'} else {'FAIL'}), $case[2], ($line -join ' | ')))
    }
    $failed++
    $results.Add('five-category classification: FAIL; auditor explicitly reports INCOMPLETE and exposes no category results to verify.')
} catch {
    $failed++
    $results.Add(('execution: FAIL; ' + $_.Exception.Message))
}
$lines = @('# 477b verification', '', ('Fixture: ' + $root), '', 'Synthetic results:') + @($results) + @('', ('Failures: ' + $failed), 'The 143 PNG count is the separate 477a staging inventory, not a validated classification.', 'Dedicated build: 1.7.5041 rev1065; Core, World, Colony built; exit 0; no warnings or errors in output.', 'Usage limits: unavailable in this session.')
[IO.File]::WriteAllLines((Join-Path $base '477b-Verification.md'), [string[]]$lines, (New-Object System.Text.UTF8Encoding($false)))
$results | Write-Output
if ($failed -gt 0) { exit 1 }
exit 0
