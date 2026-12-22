[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$audit = Join-Path $root 'Tools\Audit-Wave6StagedXmlDeepLint.ps1'
$base = Join-Path $root ('work\batch274b-selftest-' + [guid]::NewGuid().ToString('N'))
$stage = Join-Path $base 'stage'
$data = Join-Path $base 'data'
New-Item -ItemType Directory -Path $stage -Force | Out-Null
foreach ($pack in @('Core','Royalty','Ideology','Biotech','Odyssey')) {
    New-Item -ItemType Directory -Path (Join-Path $data "$pack\Defs") -Force | Out-Null
}
function Write-Xml([string]$Path, [string]$Content) {
    [IO.File]::WriteAllText($Path, $Content, (New-Object System.Text.UTF8Encoding($false)))
}
Write-Xml (Join-Path $data 'Core\Defs\base.xml') '<Defs><ThingDef Name="Base" Abstract="True" /></Defs>'
Write-Xml (Join-Path $data 'Biotech\Defs\biotech.xml') '<Defs><ThingDef><defName>BiotechOnly</defName></ThingDef></Defs>'
Write-Xml (Join-Path $stage 'cases.xml') @'
<Defs>
  <ThingDef ParentName="Missing"><defName>Bad-Name</defName><texPath>Missing/Texture</texPath><costList><Steel>-1</Steel><Wood>not-a-number</Wood><Gold>100000</Gold></costList><stuff>BiotechOnly</stuff></ThingDef>
  <ThingDef ParentName="Base"><defName>GoodName</defName><costList><Steel>2</Steel></costList></ThingDef>
  <ThingDef MayRequire="Ludeon.RimWorld.Biotech"><defName>Gated</defName><stuff>BiotechOnly</stuff></ThingDef>
  <RecipeDef><defName>Loop</defName><ingredients><li><filter><thingDefs><li>A</li></thingDefs></filter></li></ingredients><products><A>1</A></products></RecipeDef>
  <RecipeDef><defName>Chain</defName><ingredients><li><filter><thingDefs><li>B</li></thingDefs></filter></li></ingredients><products><C>1</C></products></RecipeDef>
</Defs>
'@
Write-Xml (Join-Path $stage 'bad.xml') '<Defs><ThingDef></Defs>'
Write-Xml (Join-Path $stage 'dtd.xml') '<!DOCTYPE Defs [<!ENTITY x "test">]><Defs>&x;</Defs>'
$before = (Get-FileHash (Join-Path $stage 'cases.xml') -Algorithm SHA256).Hash
$report = Join-Path $base 'report.md'
& $audit -StageRoot $stage -GameDataRoot $data -ReportPath $report
$text = [IO.File]::ReadAllText($report)
$expected = @{
    'XML parse error' = 2; 'Parent unresolved' = 1; 'defName pattern' = 1
    'Texture unresolved (bundles unknown)' = 1; 'Cost negative' = 1; 'Cost nonnumeric' = 1
    'Cost extreme candidate' = 1; 'Recipe cycle candidate' = 1; 'MayRequire candidate' = 1
    'Parent type mismatch' = 0; 'Parent DLC gate candidate' = 0
}
foreach ($kind in $expected.Keys) {
    $line = '- ' + $kind + ': ' + $expected[$kind]
    if (!$text.Contains($line + "`n") -and !$text.Contains($line + "`r`n")) { throw "Expected count missing: $line" }
}
if ((Get-FileHash (Join-Path $stage 'cases.xml') -Algorithm SHA256).Hash -cne $before) { throw 'Input modified' }
Write-Xml (Join-Path $stage 'anomaly.xml') '<Defs><ThingDef MayRequire="Ludeon.RimWorld.Anomaly" /></Defs>'
$rejected = $false
try { & $audit -StageRoot $stage -GameDataRoot $data -ReportPath (Join-Path $base 'rejected.md') } catch {
    if ($_.Exception.Message -match 'Anomaly DLC input rejected') { $rejected = $true } else { throw }
}
if (!$rejected) { throw 'Anomaly input was not rejected' }
Write-Output "PASS: synthetic counts, DTD rejection, negative controls, input hash, and Anomaly rejection. Evidence: $base"
