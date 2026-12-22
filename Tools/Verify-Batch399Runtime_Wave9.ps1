$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261218-wave9'
$build = Join-Path $root 'work\build-codex-w9\b-399b'
$report = Join-Path $out '399b-Verification.md'
New-Item -ItemType Directory -Force -Path $out,$build | Out-Null
$lines = New-Object System.Collections.Generic.List[string]
$failures = 0
function Result([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failures++ }
    $script:lines.Add("- **$status** $name : $detail")
}
$lines.Add('# Batch 399b verification')
$lines.Add('')
$lines.Add('Scope: coordinator source and its built public contract; static checks do not establish game runtime behavior.')
$src = Join-Path $root 'Source\World\RimWorld17SwarmDoctrineWaveCoordinator.cs'
$code = [IO.File]::ReadAllText($src)
$lines.Add('')
$lines.Add('## Build')
$log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
$exit = $LASTEXITCODE
if ($exit -ne 0 -and ($log -join "`n") -match '(?i)(used by another process|sharing violation|being used by another process)') {
    Start-Sleep -Seconds 3
    $log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
    $exit = $LASTEXITCODE
}
[IO.File]::WriteAllLines((Join-Path $out '399b-build.log'), [string[]]$log, [Text.UTF8Encoding]::new($false))
$diagnostics = @($log | Where-Object { $_ -match '(?i)\b(warning|error)\s+CS\d+' })
Result 'Dedicated C# 5 build' ($exit -eq 0 -and $diagnostics.Count -eq 0) "exit=$exit; compiler diagnostics=$($diagnostics.Count); see 399b-build.log. Build uses /langversion:5; zero warnings observed (script does not pass /warnaserror+)."
$lines.Add('')
$lines.Add('## Source checks')
$patterns = '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\b(?:ValueTuple|Tuple)\s*<'
Result 'Forbidden syntax scan' (-not [regex]::IsMatch($code,$patterns)) 'Coordinator only; tuple syntax additionally relies on C# 5 compilation.'
Result 'System.Xml.Linq and Anomaly' (-not [regex]::IsMatch($code,'(?i)System\.Xml\.Linq|\bAnomaly\b')) 'Coordinator text scan; no XML reader or DLC input exists in this class.'
$nonAscii = @($code.ToCharArray() | Where-Object { [int]$_ -gt 127 }).Count
Result 'Simplified Chinese' ($nonAscii -eq 0) "Coordinator contains $nonAscii non-ASCII characters."
$keys = @([regex]::Matches($code,'Scribe_\w+\.Look\s*\([^;]*?,\s*"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
$duplicates = @($keys | Group-Object | Where-Object Count -gt 1)
Result 'Scribe keys' ($keys.Count -eq 2 -and $duplicates.Count -eq 0) "Coordinator keys=$($keys -join ', '); duplicate keys in this class=$($duplicates.Count)."
Result 'DLC API scan' (-not [regex]::IsMatch($code,'(?i)ModsConfig|Royalty|Ideology|Biotech|Odyssey|Anomaly')) 'No DLC-specific names found in coordinator; no Base game execution performed.'
Result 'Null guards' ($code -match 'frontline\s*==\s*null' -and $code -match 'doctrine\s*==\s*null' -and $code -match 'plan\s*==\s*null') 'Explicit guards for frontline, doctrine and plan; downstream behavior is not exercised.'
$violations = @()
foreach ($pair in @(@('Core','Inheritance\.(World|Colony)'),@('Colony','Inheritance\.World'),@('World','Inheritance\.Colony'))) {
    $files = Get-ChildItem (Join-Path $root ('Source\' + $pair[0])) -Filter '*.cs' -File
    foreach ($file in $files) { if ([regex]::IsMatch([IO.File]::ReadAllText($file.FullName),$pair[1])) { $violations += $file.FullName } }
}
Result 'Dependency direction scan' ($violations.Count -eq 0) "Matching files=$($violations.Count): $(($violations | ForEach-Object { $_.Substring($root.Length + 1) }) -join ', '). Includes strings/comments; Core\RimWorldAdapterContracts.cs contains reflection type names for World and Colony. Review required."
$lines.Add('')
$lines.Add('## Compiled contract')
# Compile a consumer against the actual output and game references. This resolves both
# overloads and their pure-model argument/return types, without loading .NET 10 into Windows PowerShell.
$probe = Join-Path $out '399b-contract-probe.cs'
@'
using Inheritance.World;
public static class Batch399ContractProbe {
    public static SwarmRaidPlan A(ReductionSwarmFrontlineModel f, DoctrineTactic t) { return RimWorld17SwarmDoctrineWaveCoordinator.CalculatePlan(f, 0, 100, t); }
    public static SwarmRaidPlan B(ReductionSwarmFrontlineModel f, ReductionSwarmInvasionDoctrineModel d) { return RimWorld17SwarmDoctrineWaveCoordinator.CalculatePlan(f, 0, 100, d); }
    public static void C(RimWorld17SwarmDoctrineWaveCoordinator c, SwarmRaidPlan p) { c.ExposeData(); c.CanStart(0); c.CommitDeployedWave(p, 0, 0); long n = c.NextAllowedTick; int w = c.CompletedWaves; }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$refs = @('System.Private.CoreLib.dll','System.Runtime.dll','Assembly-CSharp.dll','UnityStubs.dll') | ForEach-Object { '/reference:' + (Join-Path $game $_) }
$refs += '/reference:' + (Join-Path $build 'Inheritance.World.dll')
$refs += '/reference:' + (Join-Path $build 'Inheritance.Core.dll')
if ($exit -eq 0) {
    $probeLog = @(& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /noconfig /nostdlib+ /target:library /langversion:5 /warnaserror+ (('/out:' + (Join-Path $out '399b-contract-probe.dll'))) $refs $probe 2>&1 | ForEach-Object { $_.ToString() })
    $probeExit = $LASTEXITCODE
    [IO.File]::WriteAllLines((Join-Path $out '399b-probe.log'), [string[]]$probeLog, [Text.UTF8Encoding]::new($false))
    Result 'DLL public contract and model types' ($probeExit -eq 0 -and $probeLog.Count -eq 0) "Consumer compile exit=$probeExit; diagnostics=$($probeLog.Count); see 399b-probe.log."
} else { Result 'DLL public contract and model types' $false 'Skipped because build failed.' }
$lines.Add('')
$lines.Add('Limitations: static scans are not semantic proofs of all DLC calls, dependency aliases, null paths, or global Scribe uniqueness. Anomaly rejection applies only where DLC input is accepted. No RimWorld launch, save/load, 0-DLC execution, or independent review was performed. Wave deployment integration remains unimplemented.')
$lines.Add("`nFailures: $failures")
[IO.File]::WriteAllLines($report, [string[]]$lines, [Text.UTF8Encoding]::new($false))
$lines | ForEach-Object { Write-Output $_ }
if ($failures -gt 0) { exit 1 }
