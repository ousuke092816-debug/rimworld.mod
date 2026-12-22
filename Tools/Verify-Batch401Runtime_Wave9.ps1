param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-401b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261218-wave9'
New-Item -ItemType Directory -Force -Path $work | Out-Null
$report = Join-Path $work '401b-Verification.md'
$bridge = Join-Path $root 'Source\World\RimWorld17SwarmAdaptationGameBridge.cs'
$source = [IO.File]::ReadAllText($bridge)
$lines = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failures++ }
    $script:lines.Add("- ${status}: ${name}: ${detail}")
}
$lines.Add('# Batch 401b verification')
$lines.Add('')
$lines.Add('Scope: Batch 401a bridge unless otherwise stated. Static checks are not native runtime or save tests.')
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
    $probe = Join-Path $work '401b-contract-probe.cs'
    @'
using System.Collections.Generic;
using Inheritance.World;
public static class ContractProbe {
    public static int Test(RimWorld17SwarmAdaptationGameBridge b, PurificationOperation op, SwarmCountermeasureResearchModel r, IList<string> h) {
        b.RecordOperation(op); b.SetResearch(r); b.ExposeData();
        RimWorld17SwarmAdaptationGameBridge.ValidateHistory(h);
        RimWorld17SwarmAdaptationGameBridge.ValidateTactic("x");
        return b.HistoryCount + b.TacticalBonusPercent + b.ResistanceFor("x") + RimWorld17SwarmAdaptationGameBridge.CalculateResistance(h, "x", r);
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
    $common = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+') + $refs
    foreach ($item in @(@('bridge', $bridge), @('contract', $probe))) {
        $out = Join-Path $work ('401b-' + $item[0] + '-probe.dll')
        $extra = @(); if ($item[0] -eq 'bridge') { $extra = @('/nowarn:0436') }
        $diagnostics = @(& $compiler @common @extra ('/out:' + $out) $item[1] 2>&1 | ForEach-Object { $_.ToString() })
        Check ("C# 5 warn-as-error " + $item[0]) ($LASTEXITCODE -eq 0 -and $diagnostics.Count -eq 0) (($diagnostics -join ' ') + ' exit=' + $LASTEXITCODE)
    }
    Check 'System.Xml.Linq' (-not ($source -match 'System\s*\.\s*Xml\s*\.\s*Linq')) 'bridge source scan'
    $anomaly = @([regex]::Matches($source, '(?i)anomaly'))
    Check 'Anomaly references' ($anomaly.Count -eq 1 -and $source -match 'IndexOf\("anomaly",\s*StringComparison\.OrdinalIgnoreCase\)\s*>=\s*0\)\s*throw') 'only occurrence is the explicit rejection guard'
    Check 'DLC API references' (-not ($source -match '(?i)ModsConfig|Royalty|Ideology|Biotech|Odyssey')) 'named API scan only; rejection message contains DLC'
    $keys = @([regex]::Matches($source, 'Scribe_\w+\.Look\s*\([^;]*?"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
    $duplicates = @($keys | Group-Object | Where-Object Count -gt 1)
    $all = @(Get-ChildItem (Join-Path $root 'Source') -Filter '*.cs' -File -Recurse)
    $collisions = @(); foreach ($key in $keys) { foreach ($file in $all) { if ($file.FullName -ne $bridge -and [IO.File]::ReadAllText($file.FullName).Contains('"' + $key + '"')) { $collisions += $file.FullName + ':' + $key } } }
    Check 'Scribe keys' ($keys.Count -eq 3 -and $duplicates.Count -eq 0 -and $collisions.Count -eq 0) ("keys=$($keys -join ', '); collisions=$($collisions -join ', ')")
    $bad = @(); foreach ($part in @(@('Core','Inheritance\.(World|Colony)'),@('Colony','Inheritance\.World'),@('World','Inheritance\.Colony'))) { $dll = Join-Path $OutputDir ('Inheritance.' + $part[0] + '.dll'); $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll); foreach ($ref in $assembly.GetReferencedAssemblies()) { if ($ref.Name -match ('^' + $part[1] + '$')) { $bad += $part[0] + ' -> ' + $ref.Name } } }
    Check 'DLL dependency metadata' ($bad.Count -eq 0) ("violations=$($bad.Count) $($bad -join ', ')")
    Check 'Null guard patterns' ($source -match 'operation == null' -and $source -match 'research == null' -and $source -match 'Find\.World == null' -and $source -match 'if \(history == null\) return' -and $source -match 'tactics == null' -and $source -match 'operationIds == null') 'static presence only; not exhaustive runtime null testing'
    Check 'Non-ASCII bridge characters' (-not ($source -match '[^\x00-\x7F]')) 'ASCII-only bridge; no simplified Chinese in this file'
    $lines.Add('')
    $lines.Add('The bridge compilation resolves calls to the existing pure models against the built World DLL; CS0436 is suppressed only for the bridge probe because its own type is also present in the referenced DLL. The separate contract probe resolves public methods against that DLL without suppression. Neither executes the game or proves all runtime paths, save compatibility, or all possible DLC APIs. No XML reader is implemented in the bridge. Anomaly rejection is source-inspected, not executed.')
    $lines.Add('Build output is checked separately by the requested Build-1.7.ps1 invocation; its command does not enable /warnaserror+, so the bridge and public-contract probes above supply that stricter check.')
    $lines.Add('Reference game version: ' + ([IO.File]::ReadAllText((Join-Path $game 'Version.txt')).Trim()))
    foreach ($name in @('Inheritance.Core.dll','Inheritance.World.dll','Inheritance.Colony.dll')) { $lines.Add($name + ' SHA256: ' + (Get-FileHash -LiteralPath (Join-Path $OutputDir $name) -Algorithm SHA256).Hash) }
    $lines.Add('Usage-limit observations unavailable: get_usage_limits tool was not provided.')
} catch { $failures++; $lines.Add('- ERROR: ' + $_.Exception.ToString()) }
$lines.Add('')
$lines.Add("Failures: $failures")
[IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Get-Content -LiteralPath $report
if ($failures -ne 0) { exit 1 }
