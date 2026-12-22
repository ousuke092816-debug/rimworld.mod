param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-406b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261218-wave9'
$report = Join-Path $work '406b-Verification.md'
$bridge = Join-Path $root 'Source\World\RimWorld17SeasonalFestivalRuntimeBridge.cs'
$src = [IO.File]::ReadAllText($bridge)
$planner = [IO.File]::ReadAllText((Join-Path $root 'Source\World\CulturalFestivalSeasonPlannerModel.cs'))
$lines = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failures++ }
    $script:lines.Add("- ${status}: ${name}: ${detail}")
}
$lines.Add('# Batch 406b verification')
$lines.Add('Scope: 406a bridge and named model; static checks are not native runtime or save tests.')
try {
    $game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
    $compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $build = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
    $block = [regex]::Match($build, '(?s)\$referenceNames = @\((.*?)\)').Groups[1].Value
    $refs = @([regex]::Matches($block, "'([^']+\.dll)'") | ForEach-Object { '/reference:' + (Join-Path $game $_.Groups[1].Value) })
    if ($refs.Count -ne 30) { throw 'Reference list missing or changed' }
    $refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.Core.dll')
    $refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.World.dll')
    $probe = Join-Path $work '406b-contract-probe.cs'
    @'
using System.Collections.Generic;
using Inheritance.World;
using RimWorld;
public static class ContractProbe {
    public static int Test(RimWorld17SeasonalFestivalRuntimeBridge b) {
        b.ExposeData(); b.WorldComponentTick();
        List<CulturalFestivalEvent> e = RimWorld17SeasonalFestivalRuntimeBridge.CalculateSeason(1, 0, new string[0]);
        return e.Count + RimWorld17SeasonalFestivalRuntimeBridge.SeasonIndex(Season.Spring);
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
    $common = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+') + $refs
    foreach ($item in @(@('bridge',$bridge),@('contract',$probe))) {
        $extra = @(); if ($item[0] -eq 'bridge') { $extra = @('/nowarn:0436') }
        $out = Join-Path $work ('406b-' + $item[0] + '-probe.dll')
        $inputs = @($item[1]); if ($item[0] -eq 'bridge') { $inputs += (Join-Path $root 'Source\World\CulturalFestivalCalendarModel.cs'); $inputs += (Join-Path $root 'Source\World\CulturalFestivalSeasonPlannerModel.cs') }
        $diag = @(& $compiler @common @extra ('/out:' + $out) @inputs 2>&1 | ForEach-Object { $_.ToString() })
        Check ('C#5 warn-as-error ' + $item[0]) ($LASTEXITCODE -eq 0 -and $diag.Count -eq 0) ("exit=$LASTEXITCODE " + ($diag -join ' '))
    }
    Check 'System.Xml.Linq' (-not ($src -match 'System\s*\.\s*Xml\s*\.\s*Linq')) 'bridge scan; no XML reader present'
    Check 'Anomaly rejection' ($src -match 'new CulturalFestivalSeasonPlannerModel\(0, dlcs' -and $planner -match 'pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey"') 'planner allowlist inspection; not executed'
    Check 'DLC API references' (-not ($src -match '(?i)ModsConfig|Royalty|Ideology|Biotech|Odyssey|Anomaly')) 'named bridge API scan only'
    $keys = @([regex]::Matches($src, 'Scribe_\w+\.Look\s*\([^;]*?"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
    $collisions = @(); foreach ($key in $keys) { foreach ($f in (Get-ChildItem (Join-Path $root 'Source') -Filter '*.cs' -File -Recurse)) { if ($f.FullName -ne $bridge -and [IO.File]::ReadAllText($f.FullName).Contains('"' + $key + '"')) { $collisions += $f.FullName + ':' + $key } } }
    Check 'Scribe keys' ($keys.Count -eq 2 -and @($keys | Group-Object | Where-Object Count -gt 1).Count -eq 0 -and $collisions.Count -eq 0) ("keys=$($keys -join ', '); collisions=$($collisions.Count)")
    $bad = @(); foreach ($part in @(@('Core','Inheritance\.(World|Colony)'),@('Colony','Inheritance\.World'),@('World','Inheritance\.Colony'))) { $a = [Reflection.Assembly]::ReflectionOnlyLoadFrom((Join-Path $OutputDir ('Inheritance.' + $part[0] + '.dll'))); foreach ($ref in $a.GetReferencedAssemblies()) { if ($ref.Name -match ('^' + $part[1] + '$')) { $bad += $part[0] + ' -> ' + $ref.Name } } }
    Check 'DLL dependency metadata' ($bad.Count -eq 0) ("violations=$($bad.Count) $($bad -join ', ')")
    Check 'Null guards' ($src -match 'Find\.TickManager == null' -and $src -match 'home == null' -and $src -match 'Find\.LetterStack == null' -and $src -match 'pawn != null' -and $src -match 'pawn\.needs\.mood\.thoughts\.memories != null' -and $planner -match 'dlcs == null') 'selected guards; not exhaustive'
    $known = '星墓鉄樹炉白冠潮環空標春夏秋冬・の祭典が季節訪れを祝います。'
    $unknown = @([regex]::Matches($src, '[^\x00-\x7F]') | ForEach-Object { $_.Value } | Sort-Object -Unique | Where-Object { -not $known.Contains($_) })
    Check 'Japanese character whitelist' ($unknown.Count -eq 0) ("unexpected=$($unknown -join '')")
    $lines.Add('Bridge probe compiles the two pure model sources alongside the bridge because CultureIndex is internal; CS0436 is suppressed for duplicate source types. The separate contract probe resolves public methods in the built DLL without suppression. The dedicated full build resolves the actual same-assembly references.')
    $lines.Add('Static named API and character scans cannot prove all 0-DLC paths or identify every possible simplified Chinese character. No game, save/reload, or 1.7.5037 run was performed.')
    $lines.Add('Dedicated build observed separately: 1.7.5041 rev1065, 0 warnings and 0 errors. Rerun the build to refresh that observation.')
    $lines.Add('Reference version: ' + ([IO.File]::ReadAllText((Join-Path $game 'Version.txt')).Trim()))
    foreach ($name in @('Inheritance.Core.dll','Inheritance.World.dll','Inheritance.Colony.dll')) { $lines.Add($name + ' SHA256: ' + (Get-FileHash -LiteralPath (Join-Path $OutputDir $name) -Algorithm SHA256).Hash) }
    $lines.Add('Usage limits unavailable: get_usage_limits tool was not provided.')
} catch { $failures++; $lines.Add('- ERROR: ' + $_.Exception.ToString()) }
$lines.Add("Failures: $failures")
[IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Get-Content -LiteralPath $report -Encoding UTF8
if ($failures -ne 0) { exit 1 }
