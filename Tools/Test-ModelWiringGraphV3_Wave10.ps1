param([string]$WorkDir = (Join-Path $PSScriptRoot ('..\work\codex-sprint-20261219-wave10\479b-fixture-' + [guid]::NewGuid().ToString('N'))))
$ErrorActionPreference = 'Stop'
$work = [IO.Path]::GetFullPath($WorkDir)
if (Test-Path $work) { throw "Fixture directory already exists: $work" }
foreach ($dir in 'Tools','Source\Core','Source\World','Source\Colony') { [void][IO.Directory]::CreateDirectory((Join-Path $work $dir)) }
Copy-Item (Join-Path $PSScriptRoot 'Audit-ModelWiringGraphV3_Wave10.ps1') (Join-Path $work 'Tools\audit.ps1')
function Fixture($name, $content) { [IO.File]::WriteAllText((Join-Path $work $name), $content, [Text.UTF8Encoding]::new($false)) }
Fixture 'Source\Core\RimWorld17Bridge.cs' "namespace Test {`n partial class Shared { }`n class Bridge { Direct d; Relay r; string s = `"Ghost`"; /* Ghost */ }`n}"
Fixture 'Source\Core\SharedModel.cs' "namespace Test {`n partial class Shared { }`n}"
Fixture 'Source\Core\DirectModel.cs' "class Direct { }"
Fixture 'Source\Core\Relay.cs' "class Relay { Indirect i; }"
Fixture 'Source\Core\IndirectModel.cs' "class Indirect { }"
Fixture 'Source\Core\GhostModel.cs' "class Ghost { }"
Fixture 'Source\Core\Duplicate1.cs' "namespace Test {`n class Duplicate { }`n}"
Fixture 'Source\Core\Duplicate2.cs' "namespace Test {`n class Duplicate { }`n}"
$report = Join-Path $work 'graph.md'
& (Join-Path $work 'Tools\audit.ps1') -OutputPath $report
$graph = [IO.File]::ReadAllText($report)
$reachable = (($graph -split '## Reachable model paths \(one shortest file path per model\)')[1] -split '## Model candidates with no detected path')[0]
$unreached = (($graph -split '## Model candidates with no detected path')[1] -split '## Duplicate simple type names across files')[0]
$duplicates = (($graph -split '## Duplicate simple type names across files')[1] -split '## All detected file reference edges')[0]
$checks = @(
    @{Name='direct model reachable'; Pass=($reachable -match 'DirectModel\.cs')},
    @{Name='indirect model reachable'; Pass=($reachable -match 'Relay\.cs[^\r\n]*IndirectModel\.cs')},
    @{Name='comment and string ignored'; Pass=($unreached -match 'GhostModel\.cs')},
    @{Name='partial type not reported as duplicate'; Pass=($duplicates -notmatch '\bShared\b')},
    @{Name='real duplicate reported'; Pass=($duplicates -match 'Duplicate')}
)
$failed = 0
foreach ($check in $checks) { if ($check.Pass) { Write-Output "PASS $($check.Name)" } else { $failed++; Write-Output "FAIL $($check.Name)" } }
Write-Output "Fixture report: $report"
Write-Output "Checks: $($checks.Count); failures: $failed"
if ($failed -gt 0) { exit 1 }
