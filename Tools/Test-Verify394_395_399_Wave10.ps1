param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261219-wave10'
$sandbox = Join-Path $work ('480b-fixture-' + [Guid]::NewGuid().ToString('N'))
$files = @('RimWorld17Incident_ForgeMasterworkTrial.cs','RimWorld17Incident_WhitecrownCouncilEnvoy.cs','RimWorld17SwarmDoctrineWaveCoordinator.cs')
foreach ($dir in @('Tools','Source\World','Build')) { New-Item -ItemType Directory -Force (Join-Path $sandbox $dir) | Out-Null }
Copy-Item (Join-Path $root 'Tools\Verify-Batch394_395_399_Wave10.ps1') (Join-Path $sandbox 'Tools')
foreach ($file in $files) { Copy-Item (Join-Path $root "Source\World\$file") (Join-Path $sandbox "Source\World\$file") }
$dllDir = Join-Path $root 'work\build-codex-w10\b-480b'
foreach ($name in @('Core','World','Colony')) { if (-not (Test-Path (Join-Path $dllDir "Inheritance.$name.dll"))) { throw "Missing prerequisite DLL: $name" } }
# The isolated verifier uses these real, previously built assemblies; this stub does not compile fixtures.
$stub = @'
param([switch]$WithWorld,[switch]$WithColony,[string]$OutputDir)
New-Item -ItemType Directory -Force $OutputDir | Out-Null
Copy-Item -Path (Join-Path $env:W480B_DLL_DIR '*.dll') -Destination $OutputDir
exit 0
'@
Set-Content -LiteralPath (Join-Path $sandbox 'Build\Build-1.7.ps1') -Value $stub -Encoding UTF8
$env:W480B_DLL_DIR = $dllDir
$target = Join-Path $sandbox ('Source\World\' + $files[0])
$original = [IO.File]::ReadAllText($target)
$verifier = Join-Path $sandbox 'Tools\Verify-Batch394_395_399_Wave10.ps1'
$results = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Run-Case([string]$label,[string]$extra,[int]$expected,[string]$expectedStatus) {
    [IO.File]::WriteAllText($target, $original + "`r`n" + $extra)
    $output = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $verifier 2>&1 | ForEach-Object { $_.ToString() })
    $rc = $LASTEXITCODE
    $text = $output -join "`n"
    $ok = ($rc -eq $expected -and $text.Contains($expectedStatus))
    if (-not $ok) { $script:failures++ }
    $status = if ($ok) { 'PASS' } else { 'FAIL' }
    $script:results.Add(('- {0}: {1}; verifier exit={2}; expected={3}; expected record={4}' -f $status,$label,$rc,$expected,$expectedStatus))
    $output | Set-Content -LiteralPath (Join-Path $sandbox ($label + '.log')) -Encoding UTF8
}
Run-Case 'baseline' '' 0 ('PASS: ' + $files[0])
Run-Case 'trivia' '// ?? => Inheritance.Colony Anomaly
/* nameof(x) System.Xml.Linq */
class Fixture { string a = "?? => Inheritance.Colony Anomaly"; string b = @"x "" =>"; }' 0 ('PASS: ' + $files[0])
Run-Case 'operator' 'class Fixture { object F(object a, object b) { return a ?? b; } }' 1 ('FAIL: ' + $files[0])
Run-Case 'dependency' 'using Inheritance.Colony;' 1 ('FAIL: ' + $files[0])
Run-Case 'anomaly' 'class Anomaly { }' 1 ('FAIL: ' + $files[0])
Run-Case 'interpolation' 'class Fixture { string s = $"value"; }' 1 ('FAIL: ' + $files[0])
Run-Case 'xml-linq' 'using System.Xml.Linq;' 1 ('FAIL: ' + $files[0])
$results | ForEach-Object { Write-Output $_ }
Write-Output ("Fixture logs: $sandbox")
if ($failures -ne 0) { exit 1 }
exit 0
