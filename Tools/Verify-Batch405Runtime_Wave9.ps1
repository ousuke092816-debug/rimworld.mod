param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-405b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261218-wave9'
$report = Join-Path $work '405b-Verification.md'
$bridge = Join-Path $root 'Source\World\RimWorld17EightScenarioPrologueRuntimeBridge.cs'
$lines = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failures++ }
    $script:lines.Add("- ${status}: ${name}: ${detail}")
}
$lines.Add('# Batch 405b verification')
$lines.Add('Scope: the 405a bridge, its compiled contract and dependency metadata. Static inspection is not a native game or save test.')
try {
    $source = [IO.File]::ReadAllText($bridge)
    $game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
    $compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $build = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
    $block = [regex]::Match($build, '(?s)\$referenceNames = @\((.*?)\)').Groups[1].Value
    $refs = @([regex]::Matches($block, "'([^']+\.dll)'") | ForEach-Object { '/reference:' + (Join-Path $game $_.Groups[1].Value) })
    if ($refs.Count -ne 30) { throw 'Expected 30 game references' }
    $refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.Core.dll')
    $refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.World.dll')
    $probe = Join-Path $work '405b-contract-probe.cs'
    @'
using Inheritance.World;
public static class ContractProbe {
    public static int Test(RimWorld17EightScenarioPrologueRuntimeBridge b, PrologueSnapshot s) {
        b.Prepare(s); b.ExposeData(); b.WorldComponentTick();
        RimWorld17EightScenarioPrologueRuntimeBridge.ValidateSnapshot("");
        return RimWorld17EightScenarioPrologueRuntimeBridge.GoodwillDelta(0, 1);
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
    $common = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+') + $refs
    foreach ($item in @(@('bridge', $bridge), @('contract', $probe))) {
        $out = Join-Path $work ('405b-' + $item[0] + '-probe.dll')
        $extra = @(); if ($item[0] -eq 'bridge') { $extra = @('/nowarn:0436') }
        $diagnostics = @(& $compiler @common @extra ('/out:' + $out) $item[1] 2>&1 | ForEach-Object { $_.ToString() })
        Check ('C# 5 warn-as-error ' + $item[0]) ($LASTEXITCODE -eq 0 -and $diagnostics.Count -eq 0) ("exit=$LASTEXITCODE " + ($diagnostics -join ' '))
    }
    Check 'Forbidden newer syntax scan' (-not ($source -match '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b')) 'bridge; compiler additionally checks language version'
    Check 'System.Xml.Linq / Anomaly' (-not ($source -match '(?i)System\s*\.\s*Xml\s*\.\s*Linq|anomaly')) 'zero occurrences in bridge'
    Check 'Non-ASCII' (-not ($source -match '[^\x00-\x7F]')) 'bridge is ASCII only'
    Check 'DLC API names' (-not ($source -match '(?i)ModsConfig|Royalty|Ideology|Biotech|Odyssey|Anomaly')) 'bridge scan; no named DLC API calls'
    $model = [IO.File]::ReadAllText((Join-Path $root 'Source\World\EightScenarioPrologueStateBuilderModel.cs'))
    Check 'Delegated XML reader settings' ($model -match 'DtdProcessing\s*=\s*DtdProcessing\.Prohibit' -and $model -match 'XmlResolver\s*=\s*null' -and $model -notmatch 'System\s*\.\s*Xml\s*\.\s*Linq') 'model source inspection'
    Check 'Delegated DLC allowlist' ($model -match '"Royalty",\s*"Ideology",\s*"Biotech",\s*"Odyssey"' -and $model -match 'Array\.IndexOf\(Dlcs, s\)\s*<\s*0\)\s*throw') 'model source inspection; unknown DLC rejected by allowlist'
    $keys = @([regex]::Matches($source, 'Scribe_\w+\.Look\s*\([^;]*?"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
    $dup = @($keys | Group-Object | Where-Object Count -gt 1)
    $collisions = @(); foreach ($key in $keys) { foreach ($file in @(Get-ChildItem (Join-Path $root 'Source') -Filter '*.cs' -File -Recurse)) { if ($file.FullName -ne $bridge -and [IO.File]::ReadAllText($file.FullName).Contains('"' + $key + '"')) { $collisions += $file.FullName + ':' + $key } } }
    Check 'Scribe literal keys' ($keys.Count -eq 4 -and $dup.Count -eq 0 -and $collisions.Count -eq 0) ("keys=$($keys -join ', '); collisions=$($collisions -join ', ')")
    $bad = @(); foreach ($part in @(@('Core','Inheritance\.(World|Colony)'),@('Colony','Inheritance\.World'),@('World','Inheritance\.Colony'))) { $dll = Join-Path $OutputDir ('Inheritance.' + $part[0] + '.dll'); $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll); foreach ($ref in $assembly.GetReferencedAssemblies()) { if ($ref.Name -match ('^' + $part[1] + '$')) { $bad += $part[0] + ' -> ' + $ref.Name } } }
    Check 'DLL dependency metadata' ($bad.Count -eq 0) ("violations=$($bad.Count) $($bad -join ', ')")
    Check 'Null guard patterns' ($source -match 'snapshot == null' -and $source -match 'Find\.TickManager == null' -and $source -match 'Find\.AnyPlayerHomeMap == null' -and $source -match 'Find\.FactionManager != null' -and $source -match 'Faction\.OfPlayer != null' -and $source -match 'Find\.LetterStack != null' -and $source -match 'def == null \? null' -and $source -match 'faction == null') 'presence check; not exhaustive path proof'
    $lines.Add('Bridge probe resolves pure-model calls against the built World DLL; CS0436 is suppressed only for the duplicate bridge type in that probe. The separate contract probe compiles without suppression against the built public API.')
    $lines.Add('DLC scan cannot prove transitive 0-DLC behavior. XML parsing and input rejection are delegated to the pure model; this bridge does not itself parse XML or inspect DLC inputs. Native execution, Anomaly input rejection, and save compatibility were not tested.')
    $lines.Add('The dedicated build is run separately; its output is not inferred from these probes. Usage-limit observations unavailable: get_usage_limits tool was not provided.')
    $lines.Add('Game version: ' + ([IO.File]::ReadAllText((Join-Path $game 'Version.txt')).Trim()))
    foreach ($name in @('Inheritance.Core.dll','Inheritance.World.dll','Inheritance.Colony.dll')) { $lines.Add($name + ' SHA256: ' + (Get-FileHash -LiteralPath (Join-Path $OutputDir $name) -Algorithm SHA256).Hash) }
} catch { $failures++; $lines.Add('- ERROR: ' + $_.Exception.ToString()) }
$lines.Add("Failures: $failures")
[IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Get-Content -LiteralPath $report
if ($failures -ne 0) { exit 1 }
