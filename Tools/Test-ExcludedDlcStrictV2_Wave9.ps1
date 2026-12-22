$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'work\codex-sprint-20261218-wave9'
$run = Join-Path $out ('427b-fixtures-' + [guid]::NewGuid().ToString('N'))
$audit = Join-Path $PSScriptRoot 'Audit-ExcludedDlcStrictV2_Wave9.ps1'
$utf8 = New-Object System.Text.UTF8Encoding($true)
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
$cases = @(
 @{ Name='clean'; Path='Docs\Release\fixture.txt'; Text='Royalty Ideology Biotech Odyssey'; Kind='clean' },
 @{ Name='guard'; Path='Source\Core\RimWorld17Fixture.cs'; Text='if (name == "Anomaly") throw new System.Exception();'; Kind='guard' },
 @{ Name='known-violation'; Path='Docs\Release\fixture.txt'; Text=' [i](Anomaly not required)[/i]'; Kind='replacement' },
 @{ Name='unknown-violation'; Path='Docs\Release\fixture.txt'; Text='Anomaly support is enabled.'; Kind='violation' },
 @{ Name='mixed'; Path='Docs\Release\fixture.txt'; Text=' [i](Anomaly not required)[/i] Anomaly support is enabled.'; Kind='unresolved' }
)
foreach ($case in $cases) {
 $base = Join-Path $run $case.Name
 $file = Join-Path $base $case.Path
 [void][IO.Directory]::CreateDirectory((Split-Path -Parent $file))
 [IO.File]::WriteAllText($file, $case.Text, $utf8)
 $before = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
 $output = & powershell -NoProfile -ExecutionPolicy Bypass -File $audit -Root $base 2>&1
 $exitCode = $LASTEXITCODE
 $report = Join-Path $base 'work\codex-sprint-20261218-wave9\patches\427a-TrueExcludedDlcCleanupPatch.md'
 $content = if (Test-Path -LiteralPath $report) { [IO.File]::ReadAllText($report, [Text.Encoding]::UTF8) } else { '' }
 $found = $content.Contains(('### {0}:1' -f $case.Path))
 $afterMarker = $content.Contains('After:')
 $unresolved = $content.Contains('Disposition: unresolved')
 $unchanged = $before -eq (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
 $pass = $exitCode -eq 0 -and $unchanged
 switch ($case.Kind) {
  'clean' { $pass = $pass -and -not $found }
  'guard' { $pass = $pass -and $found -and $content.Contains('Disposition: guard') -and -not $afterMarker }
  'replacement' { $pass = $pass -and $found -and $afterMarker -and -not $unresolved }
  'violation' { $pass = $pass -and $found -and $content.Contains('Disposition: violation') -and -not $afterMarker }
  'unresolved' { $pass = $pass -and $found -and $unresolved -and -not $afterMarker }
 }
 if (-not $pass) { $failed++ }
 $results.Add(('- {0}: {1}; exit={2}, located={3}, replacement={4}, unresolved={5}, input unchanged={6}' -f $case.Name, $(if ($pass) {'PASS'} else {'FAIL'}), $exitCode, $found, $afterMarker, $unresolved, $unchanged))
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 427b independent verification')
$lines.Add('')
$lines.Add('Five isolated synthetic roots invoke the original audit with -Root. Expected guard and violation labels test separation, not merely detection; a mixed line must not receive an automatic replacement. Input hashes are checked before and after.')
$lines.Add('')
foreach ($line in $results) { $lines.Add($line) }
$lines.Add('')
$lines.Add(('Result: {0}/5 PASS; {1} failed. An unresolved finding is not a classified guard or violation.' -f (5-$failed), $failed))
$lines.Add('Scope: these fixtures cannot prove universal classification or patch safety. No live game or save compatibility was tested.')
$lines.Add('Usage limits: get_usage_limits unavailable; start/end observations missing.')
$lines.Add(('Fixture evidence: ' + $run))
[IO.Directory]::CreateDirectory($out) | Out-Null
[IO.File]::WriteAllLines((Join-Path $out '427b-Verification.md'), $lines, $utf8)
$results | Write-Output
if ($failed -gt 0) { exit 1 }
