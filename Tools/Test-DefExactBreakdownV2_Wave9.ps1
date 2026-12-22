[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$base = Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9'
$fixture = Join-Path $base ('429b-fixture-' + [guid]::NewGuid().ToString('N'))
$dirs = @('Mods','work\staging-mods-175036','work\generated-packs-175033\batch129b')
foreach ($dir in $dirs) { New-Item -ItemType Directory -Force -Path (Join-Path $fixture $dir) | Out-Null }
$audit = Join-Path $PSScriptRoot 'Audit-DefExactBreakdownV2_Wave9.ps1'
$report = Join-Path $fixture 'report.md'
$results = New-Object 'System.Collections.Generic.List[string]'
function Run-Case([string]$name, [string]$xml, [string]$expected) {
  $path = Join-Path $fixture 'Mods\case.xml'
  [IO.File]::WriteAllText($path,$xml,(New-Object System.Text.UTF8Encoding($false)))
  $thrown = $false; $content = ''
  try { & $audit -Root $fixture -Output $report | Out-Null; $content = [IO.File]::ReadAllText($report) } catch { $thrown = $true }
  $actual = if ($thrown) { 'rejected' } elseif ($content -match 'Duplicate defName groups \(case-insensitive, all types\): 1') { 'duplicate' } else { 'no diagnostic' }
  $status = if ($actual -eq $expected) { 'PASS' } else { 'FAIL' }
  $results.Add("$status | $name | expected=$expected | actual=$actual")
}
Run-Case 'valid' '<Defs><ThingDef><defName>Good</defName></ThingDef></Defs>' 'no diagnostic'
Run-Case 'duplicate case insensitive' '<Defs><ThingDef><defName>Same</defName></ThingDef><ThingDef><defName>same</defName></ThingDef></Defs>' 'duplicate'
Run-Case 'missing parent' '<Defs><ThingDef ParentName="Missing"><defName>Child</defName></ThingDef></Defs>' 'missing parent'
Run-Case 'broken reference' '<Defs><RecipeDef><defName>Recipe</defName><products><MissingThing>1</MissingThing></products></RecipeDef></Defs>' 'broken reference'
Run-Case 'DTD' '<!DOCTYPE Defs [<!ENTITY x "bad">]><Defs><ThingDef><defName>&x;</defName></ThingDef></Defs>' 'rejected'
Run-Case 'Anomaly attribute' '<Defs><ThingDef MayRequire="Ludeon.RimWorld.Anomaly"><defName>A</defName></ThingDef></Defs>' 'rejected'
Run-Case 'Anomaly ordinary content' '<Defs><ThingDef><defName>A</defName><description>Anomaly</description></ThingDef></Defs>' 'rejected'
$results | ForEach-Object { Write-Output $_ }
Write-Output "Fixture: $fixture"
if (@($results | Where-Object { $_ -like 'FAIL*' }).Count -gt 0) { exit 1 }
