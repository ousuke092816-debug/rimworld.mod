$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$sandbox = Join-Path $root ('work\batch313b-selftest-' + [guid]::NewGuid().ToString('N'))
$toolDir = Join-Path $sandbox 'Tools'
$sourceDir = Join-Path $sandbox 'Source'
New-Item -ItemType Directory -Force $toolDir, $sourceDir | Out-Null
Copy-Item (Join-Path $root 'Tools\Audit-Wave7All16WebGeminiUis.ps1') $toolDir
Set-Content -LiteralPath (Join-Path $toolDir 'Audit-Wave5ScribeKeyRegistry.ps1') -Value 'param([string]$ReportPath) [IO.File]::WriteAllText($ReportPath, "stub")' -Encoding UTF8
$audit = Join-Path $toolDir 'Audit-Wave7All16WebGeminiUis.ps1'
$fixture = Join-Path $sourceDir 'RimWorld17Fixture.cs'
$report = Join-Path $sandbox 'work\codex-sprint-20261218-wave7\313a-All16WebGeminiUiAudit.md'
$checks = 0
function Check([bool]$value, [string]$message) { $script:checks++; if (!$value) { throw "FAIL: $message" } }
[IO.File]::WriteAllLines($fixture, [string[]]@('Scribe_Values.Look(ref value, "key");','ModsConfig.RoyaltyActive;','GetNamed("thing");','thing.stackCount = 1;','BeginScrollView(rect);','GUI.color = value;','AnomalyActive;','// Scribe_Values.Look(ref value, "comment");','var text = "BeginScrollView(";','Scribe_Values','    .Look(ref value, "split");'))
$dlcs = @('Royalty','Ideology','Biotech','Odyssey')
for ($mask=0; $mask -lt 16; $mask++) {
 $selected = @(); for ($i=0; $i -lt 4; $i++) { if (($mask -band (1 -shl $i)) -ne 0) { $selected += $dlcs[$i] } }
 & $audit -Dlc $selected | Out-Null
 $text = [IO.File]::ReadAllText($report)
 foreach ($pair in @(@('Scribe calls \(scope and dynamic keys require review\)',2),@('DLC guards and def lookups',2),@('Stack and delivery',1),@('Scroll and GUI state',3),@('Anomaly references',1))) {
  Check ($text -match ('(?m)^- ' + $pair[0] + ': ' + $pair[1] + '\s*$')) ("mask $mask count " + $pair[0])
 }
 Check ($text -notmatch 'RimWorld17Fixture.cs:10`') 'multiline absence'
}
$rejected = $false
try { & $audit -Dlc @('Anomaly') | Out-Null } catch { $rejected = $_.Exception.Message -match 'Unsupported DLC: Anomaly' }
Check $rejected 'Anomaly input rejection'
$rejected = $false
try { & $audit -Dlc @('royalty') | Out-Null } catch { $rejected = $_.Exception.Message -match 'Unsupported DLC' }
Check $rejected 'case-sensitive unsupported DLC rejection'
Write-Output "PASS $checks assertions; fixture and reports: $sandbox"
Write-Output 'Known lexical false positives: comment Scribe and string BeginScrollView. Known false negative: multiline Scribe call.'
