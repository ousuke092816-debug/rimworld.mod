param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-402b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261218-wave9'
$report = Join-Path $work '402b-Verification.md'
$helper = Join-Path $root 'Source\World\RimWorld17SwarmPressureOverlayHelper.cs'
$model = Join-Path $root 'Source\World\WorldAtlasSafetyHeatMapModel.cs'
$lines = New-Object 'System.Collections.Generic.List[string]'
$script:failures = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $s = 'PASS' } else { $s = 'FAIL'; $script:failures++ }
    $script:lines.Add("- ${s}: ${name}: ${detail}")
}
$lines.Add('# Batch 402b verification')
$lines.Add('')
$lines.Add('Scope: 402a helper; static scans are limited and do not establish native gameplay or save compatibility.')
try {
    $source = [IO.File]::ReadAllText($helper)
    $modelText = [IO.File]::ReadAllText($model)
    $game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
    $compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $build = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
    $block = [regex]::Match($build, '(?s)\$referenceNames = @\((.*?)\)').Groups[1].Value
    $refs = @([regex]::Matches($block, "'([^']+\.dll)'") | ForEach-Object { '/reference:' + (Join-Path $game $_.Groups[1].Value) })
    if ($refs.Count -ne 30) { throw 'Expected 30 game references' }
    $refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.Core.dll')
    $refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.World.dll')
    $probe = Join-Path $work '402b-contract-probe.cs'
    @'
using System.Collections.Generic;
using Inheritance.World;
using UnityEngine;
public static class ContractProbe {
    public static void Test(IEnumerable<AtlasSafetySite> cities, IEnumerable<AtlasSafetyRoad> roads, IEnumerable<string> dlcs, AtlasSafetySite site) {
        WorldAtlasSafetyHeatMapModel model = RimWorld17SwarmPressureOverlayHelper.CreateModel(cities, roads, dlcs, 1, 1);
        int a = RimWorld17SwarmPressureOverlayHelper.CalculateSafety(site, 1, 1);
        int b = RimWorld17SwarmPressureOverlayHelper.CalculateDanger(site, 1, 1);
        Color32 c = RimWorld17SwarmPressureOverlayHelper.DangerColor(a);
        Color32 d = RimWorld17SwarmPressureOverlayHelper.PressureColor(b);
        string label = RimWorld17SwarmPressureOverlayHelper.FormatLabel(site, 1, 1, false);
        AtlasSafetySite found; Color32 color;
        bool ok = RimWorld17SwarmPressureOverlayHelper.TryGetCity(model, label, out found, out color);
        if (ok && c.a == d.a) throw new System.Exception();
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
    $common = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+') + $refs
    foreach ($item in @(@('helper', $helper), @('public contract', $probe))) {
        $out = Join-Path $work ('402b-' + $item[0].Replace(' ','-') + '-probe.dll')
        $diag = @(& $compiler @common ('/out:' + $out) $item[1] 2>&1 | ForEach-Object { $_.ToString() })
        $code = $LASTEXITCODE
        Check ('C# 5 warnings as errors / ' + $item[0]) ($code -eq 0 -and $diag.Count -eq 0) ("exit=$code; diagnostics=" + ($diag -join ' '))
    }
    Check 'System.Xml.Linq' ($source -notmatch 'System\s*\.\s*Xml\s*\.\s*Linq') 'helper source scan'
    Check 'Anomaly' ($source -notmatch '(?i)anomaly' -and $modelText -match 'd != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey"\) throw') 'helper has no reference; model allowlist rejects all other DLC identifiers, source inspection'
    Check 'DLC API' ($source -notmatch '(?i)ModsConfig|Royalty|Ideology|Biotech|Odyssey') 'no named DLC API in helper; static scan only'
    $keys = @([regex]::Matches($source, 'Scribe_\w+\.Look\s*\('))
    Check 'Scribe keys' ($keys.Count -eq 0) "helper has $($keys.Count) Scribe calls"
    $bad = @(); foreach ($part in @(@('Core','Inheritance\.(World|Colony)'),@('Colony','Inheritance\.World'),@('World','Inheritance\.Colony'))) {
        $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom((Join-Path $OutputDir ('Inheritance.' + $part[0] + '.dll')))
        foreach ($ref in $assembly.GetReferencedAssemblies()) { if ($ref.Name -match ('^' + $part[1] + '$')) { $bad += $part[0] + ' -> ' + $ref.Name } }
    }
    Check 'DLL dependency direction' ($bad.Count -eq 0) ("violations=$($bad.Count) " + ($bad -join ', '))
    Check 'Null guard inspection' ($source -match 'cities == null\) throw' -and $source -match 'roads == null\) roads =' -and $source -match 'dlcs == null\) dlcs =' -and ([regex]::Matches($source, 'site == null\) throw').Count -eq 2) -and $source -match 'model == null \|\| String\.IsNullOrEmpty\(cityId\)') 'source patterns; model rejects null city entries; not exhaustive execution'
    $nonAscii = @([regex]::Matches($source, '[^\x00-\x7F]') | ForEach-Object Value | Sort-Object -Unique)
    Check 'Japanese text inspection' (($nonAscii -join '') -notmatch '[还环压险]') ("limited simplified-character scan; non-ASCII characters: $($nonAscii -join '')")
    $lines.Add('')
    $lines.Add('The helper compile resolves pure-model references against the built World DLL. The separate contract probe compiles all seven public methods against that DLL. These checks do not execute the compiled assembly. The helper has no XML reader. The helper is not connected to an existing drawing caller. Base-only game execution, actual Anomaly rejection, full linguistic classification, native runtime and save tests remain unverified.')
    $lines.Add('Dedicated Build-1.7.ps1 was executed separately with Core, World and Colony; see recorded run output. Build itself does not enable /warnaserror+, so the helper and contract probes apply it separately.')
    $lines.Add('get_usage_limits unavailable; usage observations missing.')
} catch { $script:failures++; $lines.Add('- ERROR: ' + $_.Exception.ToString()) }
$lines.Add('')
$lines.Add("Failures: $script:failures")
[IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Get-Content -LiteralPath $report -Encoding UTF8
if ($script:failures -ne 0) { exit 1 }
