param([string]$WorkDir = (Join-Path $PSScriptRoot ('..\work\codex-sprint-20261218-wave9\434b-fixture-' + [guid]::NewGuid().ToString('N'))))
$ErrorActionPreference = 'Stop'
$work = [IO.Path]::GetFullPath($WorkDir)
if (Test-Path $work) { throw "Fixture directory already exists: $work" }
foreach ($dir in 'Tools','Source\Core','Source\World','Source\Colony') { [void][IO.Directory]::CreateDirectory((Join-Path $work $dir)) }
Copy-Item (Join-Path $PSScriptRoot 'Audit-ModelToRuntimeWiringGraph_Wave9.ps1') (Join-Path $work 'Tools\Audit-ModelToRuntimeWiringGraph_Wave9.ps1')
function Fixture($name, $content) { [IO.File]::WriteAllText((Join-Path $work $name), $content, [Text.UTF8Encoding]::new($false)) }
Fixture 'Source\Core\RimWorld17Bridge.cs' "namespace Live {`n partial class Shared { }`n class Bridge { Direct d; Relay r; string s = `"Ghost`"; /* Ghost */ }`n}"
Fixture 'Source\Core\DirectModel.cs' "class Direct { }"
Fixture 'Source\Core\Relay.cs' "class Relay { Indirect i; }"
Fixture 'Source\World\IndirectModel.cs' "class Indirect { }"
Fixture 'Source\World\GhostModel.cs' "class Ghost { }"
Fixture 'Source\Colony\UnrelatedModel.cs' "namespace Other {`n partial class Shared { }`n}"
$report = Join-Path $work 'graph.md'
& (Join-Path $work 'Tools\Audit-ModelToRuntimeWiringGraph_Wave9.ps1') -OutputPath $report
$graph = [IO.File]::ReadAllText($report)
$reachable = ($graph -split '## Reachable model paths \(one shortest file path per model\)')[1] -split '## Model candidates with no detected path' | Select-Object -First 1
$unreached = ($graph -split '## Model candidates with no detected path')[1] -split '## Duplicate simple type names across files' | Select-Object -First 1
$checks = @(
    @{Name='direct model reachable'; Pass=($reachable -match 'DirectModel\.cs')},
    @{Name='indirect model reachable through relay'; Pass=($reachable -match 'Relay\.cs[^\r\n]*IndirectModel\.cs')},
    @{Name='comment and string references ignored'; Pass=($unreached -match 'GhostModel\.cs')},
    @{Name='unrelated partial same-name model not reachable'; Pass=($unreached -match 'UnrelatedModel\.cs')}
)
$failed = 0
foreach ($check in $checks) { if ($check.Pass) { Write-Output "PASS $($check.Name)" } else { $failed++; Write-Output "FAIL $($check.Name)" } }
Write-Output "Fixture report: $report"
Write-Output "Checks: $($checks.Count); failures: $failed"
if ($failed -gt 0) { exit 1 }
