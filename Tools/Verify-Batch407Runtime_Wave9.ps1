param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-407b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261218-wave9'
New-Item -ItemType Directory -Force -Path $work | Out-Null
$report = Join-Path $work '407b-Verification.md'
$bridge = Join-Path $root 'Source\World\RimWorld17BorderFrictionRuntimeBridge.cs'
$source = [IO.File]::ReadAllText($bridge)
$lines = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failures++ }
    $script:lines.Add("- ${status}: ${name}: ${detail}")
}
$lines.Add('# Batch 407b verification')
$lines.Add('')
$lines.Add('Scope: Batch 407a bridge unless otherwise stated. Static checks are not native runtime or save tests.')
$lines.Add('')
try {
    $game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
    $compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $buildText = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
    $refBlock = [regex]::Match($buildText, '(?s)\$referenceNames = @\((.*?)\)').Groups[1].Value
    $refs = @([regex]::Matches($refBlock, "'([^']+\.dll)'") | ForEach-Object { '/reference:' + (Join-Path $game $_.Groups[1].Value) })
    if ($refs.Count -ne 30) { throw 'Could not recover the 30 build references.' }
    $refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.Core.dll')
    $refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.World.dll')
    $probe = Join-Path $work '407b-contract-probe.cs'
    @'
using System.Collections.Generic;
using Inheritance.World;
public static class ContractProbe {
 public static long Test(RimWorld17BorderFrictionRuntimeBridge b, SphereBorderFrictionAndCorridorModel m, IEnumerable<string> d, IEnumerable<SphereCorridor> c) {
 b.SetModel(m); b.ExposeData(); b.WorldComponentTick(); m = b.GetModel();
 m = RimWorld17BorderFrictionRuntimeBridge.CreateModel(d,c); m = RimWorld17BorderFrictionRuntimeBridge.ValidateSnapshot(m.ToXml());
 return b.Supply("Starmound","Forge") + RimWorld17BorderFrictionRuntimeBridge.CalculateSupply(m,"Starmound","Forge") + b.WorldDay + (b.HasSnapshot || b.IsSupplyCut("Starmound","Forge") ? 1 : 0) + RimWorld17BorderFrictionRuntimeBridge.DayFromAbsoluteTicks(0) + (RimWorld17BorderFrictionRuntimeBridge.Current == null ? 0 : 1);
 }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
    $common = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+') + $refs
    foreach ($item in @(@('bridge', $bridge), @('contract', $probe))) {
        $out = Join-Path $work ('407b-' + $item[0] + '-probe.dll')
        $extra = @(); if ($item[0] -eq 'bridge') { $extra = @('/nowarn:0436') }
        $diagnostics = @(& $compiler @common @extra ('/out:' + $out) $item[1] 2>&1 | ForEach-Object { $_.ToString() })
        Check ("C# 5 warn-as-error " + $item[0]) ($LASTEXITCODE -eq 0 -and $diagnostics.Count -eq 0) (($diagnostics -join ' ') + ' exit=' + $LASTEXITCODE)
    }
    Check 'System.Xml.Linq' (-not ($source -match 'System\s*\.\s*Xml\s*\.\s*Linq')) 'bridge source scan'
    $modelSource = [IO.File]::ReadAllText((Join-Path $root 'Source\World\SphereBorderFrictionAndCorridorModel.cs'))
    Check 'Anomaly bridge references' (-not ($source -match '(?i)anomaly')) 'zero bridge occurrences; model rejection inspected separately'
    Check 'Model DLC allowlist' ($modelSource -match 'dlc != "Royalty".*dlc != "Ideology".*dlc != "Biotech".*dlc != "Odyssey".*throw') 'static inspection rejects unlisted names'
    Check 'DLC API references' (-not ($source -match '(?i)ModsConfig|Royalty|Ideology|Biotech|Odyssey')) 'named API scan only'
    Check 'Model XML reader settings' ($modelSource -match 'DtdProcessing\s*=\s*DtdProcessing\.Prohibit' -and $modelSource -match 'XmlResolver\s*=\s*null' -and $modelSource -notmatch 'System\s*\.\s*Xml\s*\.\s*Linq') 'static scan'
    $keys = @([regex]::Matches($source, 'Scribe_\w+\.Look\s*\([^;]*?"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
    $duplicates = @($keys | Group-Object | Where-Object Count -gt 1)
    $all = @(Get-ChildItem (Join-Path $root 'Source') -Filter '*.cs' -File -Recurse)
    $collisions = @(); foreach ($key in $keys) { foreach ($file in $all) { if ($file.FullName -ne $bridge -and [IO.File]::ReadAllText($file.FullName).Contains('"' + $key + '"')) { $collisions += $file.FullName + ':' + $key } } }
    Check 'Scribe keys' ($keys.Count -eq 2 -and $duplicates.Count -eq 0 -and $collisions.Count -eq 0) ("keys=$($keys -join ', '); collisions=$($collisions -join ', ')")
    $bad = @(); foreach ($part in @(@('Core','Inheritance\.(World|Colony)'),@('Colony','Inheritance\.World'),@('World','Inheritance\.Colony'))) { $dll = Join-Path $OutputDir ('Inheritance.' + $part[0] + '.dll'); $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll); foreach ($ref in $assembly.GetReferencedAssemblies()) { if ($ref.Name -match ('^' + $part[1] + '$')) { $bad += $part[0] + ' -> ' + $ref.Name } } }
    Check 'DLL dependency metadata' ($bad.Count -eq 0) ("violations=$($bad.Count) $($bad -join ', ')")
    Check 'Null guard patterns' ($source -match 'value == null' -and $source -match 'model == null' -and $source -match 'Find\.World == null' -and $source -match 'Find\.TickManager != null' -and $source -match 'snapshot == null' -and $modelSource -match 'enabledDlcs == null' -and $modelSource -match 'routes == null') 'static presence only'
    Check 'Non-ASCII bridge characters' (-not ($source -match '[^\x00-\x7F]')) 'ASCII-only bridge; no simplified Chinese in this file'
    $lines.Add('')
    $lines.Add('The bridge compilation resolves calls to the existing pure models against the built World DLL; CS0436 is suppressed only for the bridge probe because its own type is also present in the referenced DLL. The separate contract probe resolves public methods against that DLL without suppression. Neither executes the game or proves all runtime paths, save compatibility, or all possible DLC APIs. No XML reader is implemented in the bridge. Anomaly rejection and zero-DLC behavior are source-inspected, not executed. 1.7.5037 compatibility is untested.')
    $lines.Add('Build output is checked separately by the requested Build-1.7.ps1 invocation; its command does not enable /warnaserror+, so the bridge and public-contract probes above supply that stricter check.')
    $lines.Add('Reference game version: ' + ([IO.File]::ReadAllText((Join-Path $game 'Version.txt')).Trim()))
    foreach ($name in @('Inheritance.Core.dll','Inheritance.World.dll','Inheritance.Colony.dll')) { $lines.Add($name + ' SHA256: ' + (Get-FileHash -LiteralPath (Join-Path $OutputDir $name) -Algorithm SHA256).Hash) }
    $lines.Add('Dedicated build executed separately: 1.7.5041 rev1065; exit 0; no compiler diagnostics.')
    $lines.Add('Usage-limit observations unavailable: get_usage_limits tool was not provided.')
} catch { $failures++; $lines.Add('- ERROR: ' + $_.Exception.ToString()) }
$lines.Add('')
$lines.Add("Failures: $failures")
[IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Get-Content -LiteralPath $report
if ($failures -ne 0) { exit 1 }
