[CmdletBinding()]
param(
    [string]$ModularModsRoot = 'C:\Inheritance\work\stage15-modular\mods',
    [string]$RuntimeDir = 'C:\Inheritance\work\stage13g-faces-culture72\smoke\runtime',
    [string]$OutDir = 'C:\Inheritance\work\stage15-modular\combo-verify',
    [int]$TimeoutSeconds = 60
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)
$gameSrc = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'

# Clean any stray headless RimWorld from previous run in this runtime
Get-Process -Name RimWorld -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq (Join-Path $RuntimeDir 'RimWorld.exe') } | Stop-Process -Force -ErrorAction SilentlyContinue

if (Test-Path -LiteralPath $OutDir) { Remove-Item -LiteralPath $OutDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

# Mount all 7 modular mods into isolated smoke runtime Mods/
$runtimeMods = Join-Path $RuntimeDir 'Mods'
New-Item -ItemType Directory -Force -Path $runtimeMods | Out-Null
$all7 = @('Inheritance.Core','Inheritance.Arsenal','Inheritance.Genetics','Inheritance.Animals','Inheritance.Wonders','Inheritance.World','Inheritance.Colony')
foreach ($m in $all7) {
    $dst = Join-Path $runtimeMods $m
    if (Test-Path -LiteralPath $dst) { Remove-Item -LiteralPath $dst -Recurse -Force }
    Copy-Item -LiteralPath (Join-Path $ModularModsRoot $m) -Destination $dst -Recurse -Force
}

# Build tiny isolated ModularProbe test mod (never shipped in release ZIP)
$probeDir = Join-Path $runtimeMods 'Inheritance.ModularProbe'
if (Test-Path -LiteralPath $probeDir) { Remove-Item -LiteralPath $probeDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path "$probeDir\About", "$probeDir\Assemblies" | Out-Null
[IO.File]::WriteAllText("$probeDir\About\About.xml", @'
<?xml version="1.0" encoding="utf-8"?>
<ModMetaData>
  <name>Inheritance Modular Probe (Test Only)</name>
  <author>Antigravity</author>
  <packageId>inheritance.modularprobe</packageId>
  <supportedVersions><li>1.7</li></supportedVersions>
  <description>Test-only headless ConfigErrors verifier for modular combos.</description>
</ModMetaData>
'@, $utf8)

$probeCs = Join-Path $OutDir 'ModularProbe.cs'
[IO.File]::WriteAllText($probeCs, @'
using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Inheritance.ModularProbe
{
    [StaticConstructorOnStartup]
    public static class ModularProbeRunner
    {
        static ModularProbeRunner()
        {
            if (!GenCommandLine.CommandLineArgPassed("inh-modular-probe")) return;
            LongEventHandler.ExecuteWhenFinished(delegate {
                int cfgErrors = 0;
                int totalDefs = 0;
                foreach (Type t in typeof(Def).AllSubclassesNonAbstract())
                {
                    var dbType = typeof(DefDatabase<>).MakeGenericType(t);
                    var prop = dbType.GetProperty("AllDefsListForReading");
                    if (prop == null) continue;
                    var list = prop.GetValue(null, null) as System.Collections.IEnumerable;
                    if (list == null) continue;
                    foreach (object obj in list)
                    {
                        Def d = obj as Def;
                        if (d == null) continue;
                        totalDefs++;
                        foreach (string err in d.ConfigErrors())
                        {
                            cfgErrors++;
                            Log.Error("[MODULAR-PROBE] ConfigError on " + d.defName + ": " + err);
                        }
                    }
                }
                Log.Message("[MODULAR-PROBE] DONE mods=" + LoadedModManager.RunningModsListForReading.Count + " defs=" + totalDefs + " ConfigErrors=" + cfgErrors);
                Root.Shutdown();
            });
        }
    }
}
'@, $utf8)

$refNames = @(
    'System.Private.CoreLib.dll','System.Runtime.dll','System.Collections.dll','System.Linq.dll',
    'System.IO.dll','System.Reflection.dll','System.Console.dll','System.Runtime.Extensions.dll',
    'netstandard.dll','Assembly-CSharp.dll','UnityStubs.dll'
)
$cscArgs = @('/nologo','/nostdlib+','/target:library','/langversion:5','/optimize+',"/out:$probeDir\Assemblies\Inheritance.ModularProbe.dll") +
    ($refNames | ForEach-Object { "/reference:$gameSrc\$_" }) + @($probeCs)
$rsp = Join-Path $OutDir 'probe.rsp'
[IO.File]::WriteAllLines($rsp, [string[]]($cscArgs | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } }), $utf8)
& $csc '/noconfig' ('@' + $rsp)
if ($LASTEXITCODE -ne 0) { throw "ModularProbe compile failed ($LASTEXITCODE)" }

$fourDlc = @('ludeon.rimworld','ludeon.rimworld.royalty','ludeon.rimworld.ideology','ludeon.rimworld.biotech','ludeon.rimworld.odyssey')
$baseOnly = @('ludeon.rimworld')

$combos = @(
    @{ Name='M1_CoreOnly_BaseEN';  Lang='English';          Dlc=$baseOnly; Mods=@('inheritance.core') },
    @{ Name='M2_CoreOnly_4DLC_JA'; Lang='Japanese (日本語)'; Dlc=$fourDlc;  Mods=@('inheritance.core') },
    @{ Name='M3_Core_Arsenal_JA';  Lang='Japanese (日本語)'; Dlc=$fourDlc;  Mods=@('inheritance.core','inheritance.arsenal') },
    @{ Name='M4_Core_Genetics_JA'; Lang='Japanese (日本語)'; Dlc=$fourDlc;  Mods=@('inheritance.core','inheritance.genetics') },
    @{ Name='M5_Core_Animals_JA';  Lang='Japanese (日本語)'; Dlc=$fourDlc;  Mods=@('inheritance.core','inheritance.animals') },
    @{ Name='M6_Core_Wonders_JA';  Lang='Japanese (日本語)'; Dlc=$fourDlc;  Mods=@('inheritance.core','inheritance.wonders') },
    @{ Name='M7_Core_World_JA';    Lang='Japanese (日本語)'; Dlc=$fourDlc;  Mods=@('inheritance.core','inheritance.world') },
    @{ Name='M8_All7_4DLC_JA';     Lang='Japanese (日本語)'; Dlc=$fourDlc;  Mods=@('inheritance.core','inheritance.arsenal','inheritance.genetics','inheritance.animals','inheritance.wonders','inheritance.world','inheritance.colony') },
    @{ Name='M9_All7_BaseEN';      Lang='English';          Dlc=$baseOnly; Mods=@('inheritance.core','inheritance.arsenal','inheritance.genetics','inheritance.animals','inheritance.wonders','inheritance.world','inheritance.colony') }
)

$results = @()
$failed = 0
foreach ($c in $combos) {
    $cDir = Join-Path $OutDir $c.Name
    $cfgDir = Join-Path $cDir 'Config'
    New-Item -ItemType Directory -Force -Path $cfgDir | Out-Null

    $activeLis = (($c.Dlc + $c.Mods + @('inheritance.modularprobe')) | ForEach-Object { "    <li>$_</li>" }) -join "`r`n"
    $modsCfg = @"
<?xml version="1.0" encoding="utf-8"?>
<ModsConfigData>
  <version>1.7.5041 rev1065</version>
  <activeMods>
$activeLis
  </activeMods>
  <knownExpansions>
    <li>ludeon.rimworld.royalty</li>
    <li>ludeon.rimworld.ideology</li>
    <li>ludeon.rimworld.biotech</li>
    <li>ludeon.rimworld.odyssey</li>
  </knownExpansions>
</ModsConfigData>
"@
    [IO.File]::WriteAllText((Join-Path $cfgDir 'ModsConfig.xml'), $modsCfg, $utf8)

    $prefsXml = @"
<?xml version="1.0" encoding="utf-8"?>
<PrefsData>
  <langFolderName>$($c.Lang)</langFolderName>
  <screenWidth>1280</screenWidth>
  <screenHeight>720</screenHeight>
  <fullscreen>False</fullscreen>
  <uiScale>1</uiScale>
</PrefsData>
"@
    [IO.File]::WriteAllText((Join-Path $cfgDir 'Prefs.xml'), $prefsXml, $utf8)

    $logPath = Join-Path $cDir 'Player.log'
    $stdoutPath = Join-Path $cDir 'stdout.log'
    $stderrPath = Join-Path $cDir 'stderr.log'
    $argStr = '-headless -logFile "' + $logPath + '" "-savedatafolder=' + $cDir + '" -inh-modular-probe'
    $p = Start-Process -FilePath (Join-Path $RuntimeDir 'RimWorld.exe') -ArgumentList $argStr -WorkingDirectory $RuntimeDir -RedirectStandardOutput $stdoutPath -RedirectStandardError $stderrPath -WindowStyle Hidden -PassThru
    $null = $p.Handle
    $exited = $p.WaitForExit($TimeoutSeconds * 1000)
    if (-not $exited) {
        try { $p.Kill() } catch {}
        $verdict = 'TIMEOUT'; $errCount = -1; $firstErr = 'Timed out'; $probeLine = ''; $failed++
    } else {
        $lines = @()
        if (Test-Path -LiteralPath $stdoutPath) { $lines += Get-Content -LiteralPath $stdoutPath -Encoding UTF8 }
        if (Test-Path -LiteralPath $logPath)    { $lines += Get-Content -LiteralPath $logPath    -Encoding UTF8 }
        $probeHit = $lines | Where-Object { $_ -match '\[MODULAR-PROBE\] DONE' } | Select-Object -First 1
        $probeLine = if ($probeHit) { $probeHit.Trim() } else { 'NO_PROBE_DONE' }
        $errs = @($lines | Where-Object { $_ -match '\bERROR\b|ConfigError on|Could not resolve|Could not load|Exception|XML error' })
        $errCount = $errs.Count
        $firstErr = if ($errCount -gt 0) { $errs[0] } else { '' }
        $verdict = if ($p.ExitCode -eq 0 -and $errCount -eq 0 -and $probeHit) { 'PASS_CLEAN_LOG' } else { "FAIL(exit=$($p.ExitCode),err=$errCount)" }
        if ($verdict -ne 'PASS_CLEAN_LOG') { $failed++ }
    }
    Write-Host ("[{0}] {1} errors={2} {3} {4}" -f $c.Name, $verdict, $errCount, $probeLine, $firstErr)
    $results += [pscustomobject]@{ Combo=$c.Name; Verdict=$verdict; Errors=$errCount; Probe=$probeLine; FirstError=$firstErr }
}

$md = New-Object System.Text.StringBuilder
[void]$md.AppendLine('# Stage 15 — 7-Module Independence Verification (Steam 1.7.5041 rev1065)')
[void]$md.AppendLine('')
[void]$md.AppendLine('| Combo | Verdict | Errors | Probe | FirstError |')
[void]$md.AppendLine('|---|---|---:|---|---|')
foreach ($r in $results) {
    [void]$md.AppendLine("| $($r.Combo) | $($r.Verdict) | $($r.Errors) | $($r.Probe -replace '\|','/') | $($r.FirstError -replace '\|','/') |")
}
$reportPath = Join-Path $OutDir 'ModularComboSummary.md'
[IO.File]::WriteAllText($reportPath, $md.ToString(), $utf8)

if ($failed -gt 0) { throw "MODULAR_COMBO_FAIL failed=$failed/$($combos.Count) report=$reportPath" }
Write-Output "MODULAR_COMBO_ALL_PASS passed=$($combos.Count)/$($combos.Count) report=$reportPath"
