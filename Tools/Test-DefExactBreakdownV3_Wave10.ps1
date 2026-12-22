[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$base = Join-Path $PSScriptRoot '..\work\codex-sprint-20261219-wave10'
$fixture = Join-Path $base ('475b-fixture-' + [guid]::NewGuid().ToString('N'))
foreach ($dir in @('Mods','work\staging-mods-175036','work\generated-packs-175033\batch129b')) {
    New-Item -ItemType Directory -Force -Path (Join-Path $fixture $dir) | Out-Null
}
$audit = Join-Path $PSScriptRoot 'Audit-DefExactBreakdownV3_Wave10.ps1'
$report = Join-Path $fixture 'audit.md'
$results = New-Object 'System.Collections.Generic.List[string]'
function Test-Case([string]$name, [string]$xml, [string]$expected) {
    [IO.File]::WriteAllText((Join-Path $fixture 'Mods\case.xml'), $xml, (New-Object System.Text.UTF8Encoding($false)))
    $thrown = $false; $content = ''; $errorText = ''
    try { & $audit -Root $fixture -Output $report | Out-Null; $content = [IO.File]::ReadAllText($report) }
    catch { $thrown = $true; $errorText = $_.Exception.Message }
    $actual = if ($thrown) { 'rejected' } elseif ($content -match 'unresolved locally / ParentName') { 'missing parent' } elseif ($content -match 'unresolved locally / products/ThingDef') { 'broken reference' } elseif ($content -match 'Duplicate defName groups \(case-insensitive, all types\): 1') { 'duplicate' } else { 'no diagnostic' }
    $status = if ($actual -eq $expected) { 'PASS' } else { 'FAIL' }
    $results.Add("$status | $name | expected=$expected | actual=$actual | $errorText")
}
Test-Case 'valid base' '<Defs><ThingDef><defName>Good</defName></ThingDef></Defs>' 'no diagnostic'
Test-Case 'valid parent and product' '<Defs><ThingDef Name="Parent" Abstract="True"/><ThingDef ParentName="Parent"><defName>Product</defName></ThingDef><RecipeDef><defName>Recipe</defName><products><Product>1</Product></products></RecipeDef></Defs>' 'no diagnostic'
Test-Case 'duplicate case insensitive' '<Defs><ThingDef><defName>Same</defName></ThingDef><ThingDef><defName>same</defName></ThingDef></Defs>' 'duplicate'
Test-Case 'missing parent' '<Defs><ThingDef ParentName="Missing"><defName>Child</defName></ThingDef></Defs>' 'missing parent'
Test-Case 'non-abstract parent' '<Defs><ThingDef Name="Parent"><defName>Other</defName></ThingDef><ThingDef ParentName="Parent"><defName>Child</defName></ThingDef></Defs>' 'missing parent'
Test-Case 'missing product' '<Defs><RecipeDef><defName>Recipe</defName><products><MissingThing>1</MissingThing></products></RecipeDef></Defs>' 'broken reference'
Test-Case 'DTD' '<!DOCTYPE Defs [<!ENTITY x "bad">]><Defs><ThingDef><defName>&x;</defName></ThingDef></Defs>' 'rejected'
Test-Case 'Anomaly Def attribute' '<Defs><ThingDef MayRequire="Ludeon.RimWorld.Anomaly"><defName>A</defName></ThingDef></Defs>' 'rejected'
Test-Case 'Anomaly non-Defs root' '<Patch><Operation MayRequire="Ludeon.RimWorld.Anomaly"/></Patch>' 'rejected'
$results | ForEach-Object { Write-Output $_ }
Write-Output "Fixture: $fixture"
if (@($results | Where-Object { $_ -like 'FAIL*' }).Count -gt 0) { exit 1 }
