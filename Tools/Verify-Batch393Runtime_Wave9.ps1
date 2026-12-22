param(
    [string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-393b',
    [string]$Report = 'C:\Inheritance\work\codex-sprint-20261218-wave9\393b-Verification.md',
    [string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'Source\World\RimWorld17Incident_IrontreeGroveBlessing.cs'
$text = [IO.File]::ReadAllText($source)
$lines = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failures++ }
    $script:lines.Add(('- {0}: {1} — {2}' -f $status, $name, $detail))
}
$lines.Add('# Batch 393b verification')
$lines.Add('')
$lines.Add('Scope: target source and dedicated DLLs; static checks are not a proof of game runtime safety.')
$lines.Add(('Source SHA256: {0}' -f (Get-FileHash $source -Algorithm SHA256).Hash))
$lines.Add(('Game version: {0}' -f ([IO.File]::ReadAllText((Join-Path $GamePath 'Version.txt')).Trim())))
$lines.Add('')
foreach ($pair in @(@('System.Xml.Linq','System\.Xml\.Linq'), @('Anomaly references','(?i)\bAnomaly\b'), @('selected simplified-only characters','[这国为与门后发树铁龙云广东万亿个们还过开关]'), @('prohibited C# syntax','\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b'))) {
    $matchesFound = [regex]::Matches($text, $pair[1]).Count
    Check $pair[0] ($matchesFound -eq 0) ("target source textual matches: $matchesFound")
}
$scribe = [regex]::Matches($text, 'Scribe_\w+\s*\.\s*\w+\s*\([^;]*?"([^"]+)"')
$dupes = @($scribe | ForEach-Object { $_.Groups[1].Value } | Group-Object | Where-Object { $_.Count -gt 1 })
Check 'Scribe keys' ($dupes.Count -eq 0) ("$($scribe.Count) literal calls, $($dupes.Count) duplicate keys; target is stateless")
$dlcHits = [regex]::Matches($text, '(?i)ModsConfig|DLCDef|RoyaltyActive|IdeologyActive|BiotechActive|OdysseyActive').Count
Check 'DLC API static scan' ($dlcHits -eq 0) ("$dlcHits known DLC API markers; manual review and in-game 0-DLC test remain necessary")
Check 'null guards' ($text -match 'parms\s*==\s*null' -and $text -match 'map\s*==\s*null' -and $text -match 'thingDef\s*==\s*null' -and $text -match 'def\s*==\s*null') 'parameter, map, definition and stack definition guards present; not an exhaustive null proof'
Check 'pure model source connection' ($text -match 'SixCultureContentCatalogue\.CreateStandard60\s*\(') 'CreateStandard60 is called by target source'
foreach ($spec in @(@('Core','Inheritance\.(World|Colony)'), @('Colony','Inheritance\.World'), @('World','Inheritance\.Colony'))) {
    $hits = @(Get-ChildItem (Join-Path $root ('Source\' + $spec[0])) -Filter '*.cs' -File | ForEach-Object {
        $code = [IO.File]::ReadAllText($_.FullName)
        $code = [regex]::Replace($code, '(?s)@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|//[^\r\n]*|/\*.*?\*/', ' ')
        if ([regex]::IsMatch($code, $spec[1])) { $_.Name }
    })
    Check ('dependency source scan ' + $spec[0]) ($hits.Count -eq 0) ("$($hits.Count) files after stripping strings/comments")
}
New-Item -ItemType Directory -Force -Path (Split-Path $Report -Parent) | Out-Null
$buildText = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
$refBlock = [regex]::Match($buildText, '(?s)\$referenceNames\s*=\s*@\((.*?)\)').Groups[1].Value
$refs = @([regex]::Matches($refBlock, "'([^']+\.dll)'") | ForEach-Object { '/reference:' + (Join-Path $GamePath $_.Groups[1].Value) })
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$probe = Join-Path (Split-Path $Report -Parent) '393b-contract-probe.cs'
$probeDll = Join-Path (Split-Path $Report -Parent) '393b-contract-probe.dll'
@'
using Inheritance.World;
using Inheritance.Core;
public static class Batch393ContractProbe {
    public static int Check(float p) {
        RimWorld17Incident_IrontreeGroveBlessing.ValidateDlc("Base");
        return RimWorld17Incident_IrontreeGroveBlessing.CalculateWoodAmount(p)
            + RimWorld17Incident_IrontreeGroveBlessing.CountIrontreeCatalogueItems()
            + SixCultureContentCatalogue.CreateStandard60().Count;
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$core = Join-Path $OutputDir 'Inheritance.Core.dll'
$world = Join-Path $OutputDir 'Inheritance.World.dll'
$targetDll = Join-Path (Split-Path $Report -Parent) '393b-target-check.dll'
foreach ($job in @(@('C# 5 target warning-as-error compilation', $targetDll, $source), @('DLL public API and pure model compile probe', $probeDll, $probe))) {
    $args = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+',('/out:' + $job[1])) + $refs + @('/reference:' + $core)
    if ($job[2] -eq $probe) { $args += '/reference:' + $world }
    $args += $job[2]
    $old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
    try { $diag = @(& $compiler @args 2>&1 | ForEach-Object { $_.ToString() }); $code = $LASTEXITCODE } finally { $ErrorActionPreference = $old }
    Check $job[0] ($code -eq 0 -and $diag.Count -eq 0) ("exit=$code diagnostics=$($diag.Count) " + ($diag -join ' | '))
}
$lines.Add('')
$lines.Add('Limitations: no RimWorld launch, no save/load or actual 0-DLC execution; simplified-character scan uses a limited list. Source scans do not prove absence of indirect DLC calls or every possible dependency violation. The compiler probe establishes signatures and type resolution, not execution. Anomaly rejection is visible in ValidateDlc source but has not been executed here.')
$lines.Add(('Result: {0} failed checks.' -f $failures))
[IO.File]::WriteAllLines($Report, $lines, (New-Object Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($failures -ne 0) { exit 1 }
