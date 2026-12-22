param([string]$OutputRoot = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261218-wave8'))
$ErrorActionPreference = 'Stop'
$id = [guid]::NewGuid().ToString('N')
$sandbox = Join-Path $OutputRoot ('372b-fixtures-' + $id)
$toolDir = Join-Path $sandbox 'Tools'
$sourceDir = Join-Path $sandbox 'Source'
New-Item -ItemType Directory -Path $toolDir,$sourceDir -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Audit-ScribeKeysAndZeroDlc_Wave8.ps1') -Destination $toolDir
$fixture = @'
class DuplicateSame {
 void ExposeData() {
  Scribe_Values.Look(ref a, "INH_same", 0);
  Scribe_Values.Look(ref b, "INH_same", 0);
 }
}
class DuplicateAcross {
 void ExposeData() { Scribe_Values.Look(ref a, "INH_cross", 0); Helper(); }
 void Helper() { Scribe_Values.Look(ref b, "INH_cross", 0); }
}
class SeparateNodes {
 void First() { Scribe_Values.Look(ref a, "INH_separate", 0); }
 void Second() { Scribe_Values.Look(ref b, "INH_separate", 0); }
}
class DlcCalls {
 void Run() {
  RoyaltyOnly.Call();
  IdeologyOnly.Call();
  BiotechOnly.Call();
  OdysseyOnly.Call();
 }
}
'@
[IO.File]::WriteAllText((Join-Path $sourceDir 'RimWorld17Synthetic.cs'), $fixture)
$report = Join-Path $sandbox 'audit.md'
$audit = Join-Path $toolDir 'Audit-ScribeKeysAndZeroDlc_Wave8.ps1'
& powershell -NoProfile -ExecutionPolicy Bypass -File $audit -ReportPath $report
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $report)) { throw 'Audit subprocess failed' }
$content = [IO.File]::ReadAllText($report)
$candidateSection = ($content -split '## 全呼出レジストリ')[0]
$checks = @(
 [pscustomobject]@{Name='same-method duplicate'; Pass=([regex]::Matches($candidateSection, '(?m)^\| P1 .*INH_same').Count -eq 2)},
 [pscustomobject]@{Name='cross-method duplicate in one node'; Pass=([regex]::Matches($candidateSection, '(?m)^\| P1 .*INH_cross').Count -eq 2)},
 [pscustomobject]@{Name='method names distinguished'; Pass=(($content -match 'DuplicateAcross\.ExposeData') -and ($content -match 'DuplicateAcross\.Helper'))},
 [pscustomobject]@{Name='separate methods not automatically marked duplicate'; Pass=([regex]::Matches($candidateSection, '(?m)^\| P1 .*INH_separate').Count -eq 0)},
 [pscustomobject]@{Name='unguarded Royalty call'; Pass=($candidateSection -match '(?m)^\| P[0-9].*RoyaltyOnly\.Call')},
 [pscustomobject]@{Name='unguarded Ideology call'; Pass=($candidateSection -match '(?m)^\| P[0-9].*IdeologyOnly\.Call')},
 [pscustomobject]@{Name='unguarded Biotech call'; Pass=($candidateSection -match '(?m)^\| P[0-9].*BiotechOnly\.Call')},
 [pscustomobject]@{Name='unguarded Odyssey call'; Pass=($candidateSection -match '(?m)^\| P[0-9].*OdysseyOnly\.Call')}
)
$checks | ForEach-Object { '{0}: {1}' -f $(if ($_.Pass) {'PASS'} else {'FAIL'}), $_.Name }
$checks | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $sandbox 'results.json') -Encoding UTF8
Write-Output ('fixture={0}' -f $sandbox)
if (@($checks | Where-Object { -not $_.Pass }).Count -gt 0) { exit 1 }
