$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'work\codex-sprint-20261219-wave10'
$run = Join-Path $out ('473b-fixtures-' + [guid]::NewGuid().ToString('N'))
$audit = Join-Path $PSScriptRoot 'Audit-ExcludedDlcStrictV3_Wave10.ps1'
$utf8 = New-Object Text.UTF8Encoding($true)
$simplified = [string][char]0x7EED + [char]0x627F
$cases = @(
 @{Name='clean'; Path='Docs\Release\fixture.txt'; Text='Royalty Ideology Biotech Odyssey'; Kind='clean'},
 @{Name='guard'; Path='Source\Core\RimWorld17Fixture.cs'; Text='if (name == "Anomaly") throw new System.Exception();'; Kind='guard'},
 @{Name='document violation'; Path='Docs\Release\fixture.txt'; Text='Anomaly support is enabled.'; Kind='violation'},
 @{Name='code violation'; Path='Source\Core\RimWorld17Fixture.cs'; Text='EnableDlc("Anomaly");'; Kind='violation'},
 @{Name='simplified Chinese'; Path='Docs\Release\fixture.txt'; Text=$simplified; Kind='violation'}
)
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
foreach ($case in $cases) {
 $base = Join-Path $run ($case.Name.Replace(' ','-'))
 $file = Join-Path $base $case.Path
 $report = Join-Path $base 'audit.md'
 [void][IO.Directory]::CreateDirectory((Split-Path -Parent $file))
 [IO.File]::WriteAllText($file,$case.Text,$utf8)
 $before = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
 $output = & powershell -NoProfile -ExecutionPolicy Bypass -File $audit -Root $base -Report $report 2>&1
 $code = $LASTEXITCODE
 $content = if (Test-Path -LiteralPath $report) { [IO.File]::ReadAllText($report,[Text.Encoding]::UTF8) } else { '' }
 $found = $content.Contains(('### {0}:1' -f $case.Path))
 $actual = if (-not $found) { 'none' } elseif ($content -match 'Disposition: (guard|violation|replacement|unresolved)') { $Matches[1] } else { 'unknown' }
 $unchanged = $before -eq (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
 $expected = if ($case.Kind -eq 'clean') { 'none' } else { $case.Kind }
 $pass = $code -eq 0 -and $unchanged -and $actual -eq $expected
 if (-not $pass) { $failed++ }
 $results.Add(('- {0}: {1}; expected={2}; actual={3}; audit exit={4}; input unchanged={5}' -f $case.Name,$(if ($pass) {'PASS'} else {'FAIL'}),$expected,$actual,$code,$unchanged))
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 473b verification')
$lines.Add('Five isolated synthetic inputs; the original v3 auditor is invoked for each. A violation must be classified as violation, not merely unresolved or omitted. Inputs are hashed before and after.')
$lines.Add('')
foreach ($line in $results) { $lines.Add($line) }
$lines.Add('')
$lines.Add(('Result: {0}/5 PASS; {1} failed.' -f (5-$failed),$failed))
$lines.Add(('Fixture evidence: ' + $run))
$lines.Add('These cases do not establish universal classification. Usage limits tool unavailable; observations missing.')
[void][IO.Directory]::CreateDirectory($out)
[IO.File]::WriteAllLines((Join-Path $out '473b-Verification.md'),$lines,$utf8)
$results | Write-Output
if ($failed -gt 0) { exit 1 }
