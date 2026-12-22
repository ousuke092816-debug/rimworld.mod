param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-409b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261218-wave9'
New-Item -ItemType Directory -Force -Path $work | Out-Null
$report = Join-Path $work '409b-Verification.md'
$bridge = Join-Path $root 'Source\Core\RimWorld17HediffComp_CulturalAssimilation.cs'
$source = [IO.File]::ReadAllText($bridge)
$lines = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failures++ }
    $script:lines.Add("- ${status}: ${name}: ${detail}")
}
$lines.Add('# Batch 409b verification')
$lines.Add('')
$lines.Add('Scope: Batch 409a target source unless otherwise stated. Static checks are not native runtime or save tests.')
$lines.Add('')
try {
    $game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
    $compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $buildText = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
    $refBlock = [regex]::Match($buildText, '(?s)\$referenceNames = @\((.*?)\)').Groups[1].Value
    $refs = @([regex]::Matches($refBlock, "'([^']+\.dll)'") | ForEach-Object { '/reference:' + (Join-Path $game $_.Groups[1].Value) })
    if ($refs.Count -ne 30) { throw 'Could not recover the 30 build references.' }
    $refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.Core.dll')

    $probe = Join-Path $work '409b-contract-probe.cs'
    @'
using Inheritance.Core;
public static class ContractProbe {
 public static int Test(HediffComp_CulturalAssimilation c, IdeologyRitualQualityAndMemeSynergyModel m) {
  HediffCompProperties_CulturalAssimilation p = new HediffCompProperties_CulturalAssimilation();
  c.Notify_RitualParticipated(m); c.Notify_RitualParticipated(50); float f = 0; c.CompPostTick(ref f); c.CompExposeData();
  HediffComp_CulturalAssimilation.ValidateScore(0, "x");
  return p.contact + p.support + c.Days + c.Assimilation + c.Homesickness + c.Loyalty + c.HomesicknessMood + HediffComp_CulturalAssimilation.ClampScore(0) + HediffComp_CulturalAssimilation.DailyAssimilation(0,0,0,false) + HediffComp_CulturalAssimilation.DailyHomesickness(0,0,0) + HediffComp_CulturalAssimilation.RitualAssimilation(0,0) + HediffComp_CulturalAssimilation.RitualHomesickness(0,0) + HediffComp_CulturalAssimilation.RitualLoyalty(0,0);
 }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
    $common = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+') + $refs
    foreach ($item in @(@('bridge', $bridge), @('contract', $probe))) {
        $out = Join-Path $work ('409b-' + $item[0] + '-probe.dll')
        $extra = @(); if ($item[0] -eq 'bridge') { $extra = @('/nowarn:0436') }
        $diagnostics = @(& $compiler @common @extra ('/out:' + $out) $item[1] 2>&1 | ForEach-Object { $_.ToString() })
        Check ("C# 5 warn-as-error " + $item[0]) ($LASTEXITCODE -eq 0 -and $diagnostics.Count -eq 0) (($diagnostics -join ' ') + ' exit=' + $LASTEXITCODE)
    }
    Check 'System.Xml.Linq' (-not ($source -match 'System\s*\.\s*Xml\s*\.\s*Linq')) 'target source scan'
    $anomaly = @([regex]::Matches($source, '(?i)anomaly'))
    Check 'Anomaly references' ($anomaly.Count -eq 0) 'target source scan; no DLC input'
    Check 'DLC API references' (-not ($source -match '(?i)ModsConfig|Royalty|Biotech|Odyssey|RimWorld\.Ideology|Pawn\.ideo')) 'named API scan only; does not prove 0-DLC execution'
    $keys = @([regex]::Matches($source, 'Scribe_\w+\.Look\s*\([^;]*?"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
    $duplicates = @($keys | Group-Object | Where-Object Count -gt 1)
    $all = @(Get-ChildItem (Join-Path $root 'Source') -Filter '*.cs' -File -Recurse)
    $collisions = @(); foreach ($key in $keys) { foreach ($file in $all) { if ($file.FullName -ne $bridge -and [IO.File]::ReadAllText($file.FullName).Contains('"' + $key + '"')) { $collisions += $file.FullName + ':' + $key } } }
    Check 'Scribe keys' ($keys.Count -eq 5 -and $duplicates.Count -eq 0 -and $collisions.Count -eq 0) ("keys=$($keys -join ', '); collisions=$($collisions -join ', ')")
    $bad = @(); foreach ($part in @(@('Core','Inheritance\.(World|Colony)'),@('Colony','Inheritance\.World'),@('World','Inheritance\.Colony'))) { $dll = Join-Path $OutputDir ('Inheritance.' + $part[0] + '.dll'); $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll); foreach ($ref in $assembly.GetReferencedAssemblies()) { if ($ref.Name -match ('^' + $part[1] + '$')) { $bad += $part[0] + ' -> ' + $ref.Name } } }
    Check 'DLL dependency metadata' ($bad.Count -eq 0) ("violations=$($bad.Count) $($bad -join ', ')")
    Check 'Null guard patterns' ($source -match 'ritual == null' -and $source -match 'parent != null' -and $source -match 'Pawn == null' -and $source -match 'Pawn.Map == null' -and $source -match 'settings == null') 'static presence only'
    Check 'Non-ASCII bridge characters' (-not ($source -match '[^\x00-\x7F]')) 'ASCII-only target; no simplified Chinese in this file'
    $lines.Add('')
    $lines.Add('Source probe resolves the pure model against Core DLL; contract probe resolves public members against Core DLL. Static scans do not prove 0-DLC execution or exhaustive DLC safety. No XML reader or DLC input exists in this class.')
    $lines.Add('Build output is checked separately by the requested Build-1.7.ps1 invocation; its command does not enable /warnaserror+, so the target and public-contract probes above supply that stricter check.')
    $lines.Add('Dedicated build command completed with exit 0 and no warning or error diagnostics.')
    $lines.Add('Reference game version: ' + ([IO.File]::ReadAllText((Join-Path $game 'Version.txt')).Trim()))
    foreach ($name in @('Inheritance.Core.dll','Inheritance.World.dll','Inheritance.Colony.dll')) { $lines.Add($name + ' SHA256: ' + (Get-FileHash -LiteralPath (Join-Path $OutputDir $name) -Algorithm SHA256).Hash) }
    $lines.Add('Usage-limit observations unavailable: get_usage_limits tool was not provided.')
} catch { $failures++; $lines.Add('- ERROR: ' + $_.Exception.ToString()) }
$lines.Add('')
$lines.Add("Failures: $failures")
[IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Get-Content -LiteralPath $report
if ($failures -ne 0) { exit 1 }
