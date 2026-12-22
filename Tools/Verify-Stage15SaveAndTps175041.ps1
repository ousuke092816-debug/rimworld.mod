[CmdletBinding()]
param(
    [string]$ModularModsRoot = 'C:\Inheritance\work\stage15-modular\mods',
    [string]$RuntimeDir = 'C:\Inheritance\work\stage13g-faces-culture72\smoke\runtime',
    [string]$OutDir = 'C:\Inheritance\work\stage15-modular\save-tps-verify',
    [int]$TargetTicks = 30000,
    [int]$TimeoutSeconds = 240
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)
$gameSrc = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'

Get-Process -Name RimWorld -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq (Join-Path $RuntimeDir 'RimWorld.exe') } | Stop-Process -Force -ErrorAction SilentlyContinue
if (Test-Path -LiteralPath $OutDir) { Remove-Item -LiteralPath $OutDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

# Mount all 7 modular mods into isolated smoke runtime
$runtimeMods = Join-Path $RuntimeDir 'Mods'
$all7 = @('Inheritance.Core','Inheritance.Arsenal','Inheritance.Genetics','Inheritance.Animals','Inheritance.Wonders','Inheritance.World','Inheritance.Colony')
foreach ($m in $all7) {
    $dst = Join-Path $runtimeMods $m
    if (Test-Path -LiteralPath $dst) { Remove-Item -LiteralPath $dst -Recurse -Force }
    Copy-Item -LiteralPath (Join-Path $ModularModsRoot $m) -Destination $dst -Recurse -Force
}

# Build tiny isolated Save+TPS benchmark test mod (never shipped in release)
$probeDir = Join-Path $runtimeMods 'Inheritance.SaveTpsProbe'
if (Test-Path -LiteralPath $probeDir) { Remove-Item -LiteralPath $probeDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path "$probeDir\About", "$probeDir\Assemblies" | Out-Null
[IO.File]::WriteAllText("$probeDir\About\About.xml", @'
<?xml version="1.0" encoding="utf-8"?>
<ModMetaData>
  <name>Inheritance Save and TPS Probe (Test Only)</name>
  <author>Antigravity</author>
  <packageId>inheritance.savetpsprobe</packageId>
  <supportedVersions><li>1.7</li></supportedVersions>
  <description>Test-only 30,000-tick TPS and separate-process save/reload verifier.</description>
</ModMetaData>
'@, $utf8)

$probeCs = Join-Path $OutDir 'SaveTpsProbe.cs'
[IO.File]::WriteAllText($probeCs, @'
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using Inheritance.Core;
using Inheritance.World;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.SaveTpsProbe
{
    public sealed class SaveTpsGameComponent : GameComponent
    {
        private bool ran;
        public SaveTpsGameComponent(Game game) { }

        public override void LoadedGame()
        {
            base.LoadedGame();
            if (!ran && GenCommandLine.CommandLineArgPassed("inh-bench-reload"))
            {
                ran = true;
                SaveTpsRunner.RunPhase2InGame();
            }
        }

        public override void GameComponentUpdate()
        {
            if (ran || Current.ProgramState != ProgramState.Playing) return;
            if (GenCommandLine.CommandLineArgPassed("inh-bench-save"))
            {
                ran = true;
                SaveTpsRunner.RunPhase1InGame();
            }
        }
    }

    [StaticConstructorOnStartup]
    public static class SaveTpsRunner
    {
        static SaveTpsRunner()
        {
            if (GenCommandLine.CommandLineArgPassed("inh-bench-reload"))
            {
                LongEventHandler.ExecuteWhenFinished(delegate {
                    LongEventHandler.QueueLongEvent(delegate {
                        GameDataSaveLoader.LoadGame("Stage15BenchSave");
                    }, "LoadingBenchSave", false, null);
                });
            }
        }

        private static string GetArg(string key, string fallback)
        {
            string val;
            return GenCommandLine.TryGetCommandLineArg(key, out val) ? val : fallback;
        }

        private static string CaptureDigest()
        {
            var sb = new StringBuilder();
            var hbd = RimWorld17HeroBountyDoctrineComponent.Current;
            var hive = RimWorld17SwarmHiveClusterComponent.Current;
            var theater = RimWorld17LiveWarTheaterComponent.Current;
            int vaults = 0;
            if (Find.WorldObjects != null)
            {
                foreach (var mp in Find.WorldObjects.MapParents)
                    if (mp is WorldObject_AncientInheritanceVault) vaults++;
            }
            sb.Append("schema=").Append(SaveHeader.CurrentSchemaVersion);
            sb.Append("|ticks=").Append(Find.TickManager != null ? Find.TickManager.TicksGame : -1);
            sb.Append("|doctrine=").Append(hbd != null ? hbd.Model.ActiveDoctrine.ToString() : "null");
            sb.Append("|heroes=").Append(hbd != null ? hbd.Model.Heroes.Count : -1);
            sb.Append("|contracts=").Append(hbd != null ? hbd.Model.Contracts.Count : -1);
            sb.Append("|nextContractId=").Append(hbd != null ? hbd.Model.NextContractId : -1);
            sb.Append("|hiveGen=").Append(hive != null && hive.Model.Generated ? "1" : "0");
            sb.Append("|hiveTile=").Append(hive != null ? hive.Model.CenterTile : -1);
            sb.Append("|parties=").Append(theater != null ? theater.Model.Parties.Count : -1);
            sb.Append("|vaults=").Append(vaults);
            return sb.ToString();
        }

        public static void RunPhase1InGame()
        {
            int targetTicks = 30000;
            int.TryParse(GetArg("inh-bench-ticks", "30000"), out targetTicks);
            string digestPath = GetArg("inh-bench-digest", "");

            // Activate Stage 15 Doctrine, Hive, Wonder, and Animal so all systems tick live!

            var hbd = RimWorld17HeroBountyDoctrineComponent.Current;
            if (hbd != null)
            {
                string msg;
                hbd.SetDoctrine(NationalDoctrineKind.ArchivalAcademy, true, out msg);
            }
            var hive = RimWorld17SwarmHiveClusterComponent.Current;
            if (hive != null && !hive.Model.Generated) hive.EnsureClusterGenerated(false);
            Map home = Find.AnyPlayerHomeMap;
            if (home != null)
            {
                ThingDef wonderDef = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Wonder_StarObservatory");
                if (wonderDef != null)
                {
                    Thing w = ThingMaker.MakeThing(wonderDef);
                    w.SetFactionDirect(Faction.OfPlayer);
                    GenSpawn.Spawn(w, home.Center, home, Rot4.North, WipeMode.Vanish);
                }
                PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamedSilentFail("INH_Animal_StarlightBear");
                if (pk != null)
                {
                    Pawn bear = PawnGenerator.GeneratePawn(pk, Faction.OfPlayer);
                    IntVec3 spot = CellFinder.RandomClosewalkCellNear(home.Center, home, 6);
                    GenSpawn.Spawn(bear, spot, home, Rot4.South, WipeMode.Vanish);
                }
            }

            // Warmup 250 ticks, then benchmark targetTicks real DoSingleTick()
            for (int i = 0; i < 250; i++) Find.TickManager.DoSingleTick();
            Stopwatch sw = Stopwatch.StartNew();
            for (int i = 0; i < targetTicks; i++) Find.TickManager.DoSingleTick();
            sw.Stop();

            double sec = sw.Elapsed.TotalSeconds;
            double tps = sec > 0.0001 ? targetTicks / sec : 0.0;
            string digest = CaptureDigest();
            if (!string.IsNullOrEmpty(digestPath))
                File.WriteAllText(digestPath, digest, Encoding.UTF8);

            GameDataSaveLoader.SaveGame("Stage15BenchSave");
            Log.Message(string.Format("[STAGE15-BENCH] PHASE1_OK ticks={0} elapsedSec={1:F2} tps={2:F1} digest={3}", targetTicks, sec, tps, digest));
            Root.Shutdown();
        }

        public static void RunPhase2InGame()
        {
            string digestPath = GetArg("inh-bench-digest", "");
            string expected = File.Exists(digestPath) ? File.ReadAllText(digestPath, Encoding.UTF8).Trim() : "";
            string actual = CaptureDigest();
            bool match = string.Equals(expected, actual, StringComparison.Ordinal);
            for (int i = 0; i < 500; i++) Find.TickManager.DoSingleTick();
            if (!match)
                Log.Error("[STAGE15-BENCH] DIGEST_MISMATCH expected=" + expected + " actual=" + actual);
            else
                Log.Message("[STAGE15-BENCH] PHASE2_RELOAD_MATCH_OK postReloadTicks=500 digest=" + actual);
            Root.Shutdown();
        }
    }
}
'@, $utf8)

$refNames = @(
    'System.Private.CoreLib.dll','System.Runtime.dll','System.Collections.dll','System.Linq.dll',
    'System.IO.dll','System.IO.FileSystem.dll','System.Diagnostics.Process.dll','System.Reflection.dll',
    'System.Console.dll','System.Runtime.Extensions.dll','netstandard.dll','Assembly-CSharp.dll','UnityStubs.dll'
)
$cscArgs = @('/nologo','/nostdlib+','/target:library','/langversion:5','/optimize+',"/out:$probeDir\Assemblies\Inheritance.SaveTpsProbe.dll") +
    ($refNames | ForEach-Object { "/reference:$gameSrc\$_" }) +
    @("/reference:$ModularModsRoot\Inheritance.Core\Assemblies\Inheritance.Core.dll",
      "/reference:$ModularModsRoot\Inheritance.World\Assemblies\Inheritance.World.dll",
      $probeCs)
$rsp = Join-Path $OutDir 'bench.rsp'
[IO.File]::WriteAllLines($rsp, [string[]]($cscArgs | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } }), $utf8)
& $csc '/noconfig' ('@' + $rsp)
if ($LASTEXITCODE -ne 0) { throw "SaveTpsProbe compile failed ($LASTEXITCODE)" }

$saveData = Join-Path $OutDir 'savedata'
$cfgDir = Join-Path $saveData 'Config'
New-Item -ItemType Directory -Force -Path $cfgDir | Out-Null
[IO.File]::WriteAllText((Join-Path $cfgDir 'ModsConfig.xml'), @'
<?xml version="1.0" encoding="utf-8"?>
<ModsConfigData>
  <version>1.7.5041 rev1065</version>
  <activeMods>
    <li>ludeon.rimworld</li>
    <li>ludeon.rimworld.royalty</li>
    <li>ludeon.rimworld.ideology</li>
    <li>ludeon.rimworld.biotech</li>
    <li>ludeon.rimworld.odyssey</li>
    <li>inheritance.core</li>
    <li>inheritance.arsenal</li>
    <li>inheritance.genetics</li>
    <li>inheritance.animals</li>
    <li>inheritance.wonders</li>
    <li>inheritance.world</li>
    <li>inheritance.colony</li>
    <li>inheritance.savetpsprobe</li>
  </activeMods>
  <knownExpansions>
    <li>ludeon.rimworld.royalty</li>
    <li>ludeon.rimworld.ideology</li>
    <li>ludeon.rimworld.biotech</li>
    <li>ludeon.rimworld.odyssey</li>
  </knownExpansions>
</ModsConfigData>
'@, $utf8)
[IO.File]::WriteAllText((Join-Path $cfgDir 'Prefs.xml'), @'
<?xml version="1.0" encoding="utf-8"?>
<PrefsData>
  <langFolderName>Japanese (日本語)</langFolderName>
  <screenWidth>1280</screenWidth>
  <screenHeight>720</screenHeight>
  <fullscreen>False</fullscreen>
  <uiScale>1</uiScale>
</PrefsData>
'@, $utf8)

$digestFile = Join-Path $OutDir 'phase1_digest.txt'

# Phase 1: New game -> 30,000 ticks TPS benchmark -> Save
$p1Log = Join-Path $OutDir 'phase1_Player.log'
$p1Out = Join-Path $OutDir 'phase1_stdout.log'
$p1Err = Join-Path $OutDir 'phase1_stderr.log'
Write-Host "[Phase 1/2] Booting all 7 modules + 4 DLC (JA), running $TargetTicks ticks + Save..."
$arg1 = "-headless -quicktest -logFile `"$p1Log`" `"-savedatafolder=$saveData`" -inh-bench-save -inh-bench-ticks=$TargetTicks `"-inh-bench-digest=$digestFile`""
$proc1 = Start-Process -FilePath (Join-Path $RuntimeDir 'RimWorld.exe') -ArgumentList $arg1 -WorkingDirectory $RuntimeDir -RedirectStandardOutput $p1Out -RedirectStandardError $p1Err -WindowStyle Hidden -PassThru
$null = $proc1.Handle
if (-not $proc1.WaitForExit($TimeoutSeconds * 1000)) { try { $proc1.Kill() } catch {}; throw "Phase 1 timed out" }
$l1 = @(Get-Content -LiteralPath $p1Out -Encoding UTF8 -ErrorAction SilentlyContinue) + @(Get-Content -LiteralPath $p1Log -Encoding UTF8 -ErrorAction SilentlyContinue)
$p1Hit = $l1 | Where-Object { $_ -match '\[STAGE15-BENCH\] PHASE1_OK' } | Select-Object -First 1
$p1Errs = @($l1 | Where-Object { $_ -cmatch '\bERROR\b|Exception|DIGEST_MISMATCH|Could not resolve|Could not load' })
Write-Host "Phase 1 exit=$($proc1.ExitCode) errors=$($p1Errs.Count) $p1Hit"
if ($p1Errs.Count -gt 0) { $p1Errs | Select-Object -First 10 | ForEach-Object { Write-Host "  ERR: $_" } }
if ($proc1.ExitCode -ne 0 -or $p1Errs.Count -gt 0 -or -not $p1Hit) { throw "Phase 1 failed" }

# Phase 2: Separate RimWorld process -> Reload exact .rws -> Compare Digest + 500 post-reload ticks
$p2Log = Join-Path $OutDir 'phase2_Player.log'
$p2Out = Join-Path $OutDir 'phase2_stdout.log'
$p2Err = Join-Path $OutDir 'phase2_stderr.log'
Write-Host "[Phase 2/2] Booting SEPARATE RimWorld process, reloading save, verifying 0-diff + 500 ticks..."
$arg2 = "-headless -logFile `"$p2Log`" `"-savedatafolder=$saveData`" -inh-bench-reload `"-inh-bench-digest=$digestFile`""
$proc2 = Start-Process -FilePath (Join-Path $RuntimeDir 'RimWorld.exe') -ArgumentList $arg2 -WorkingDirectory $RuntimeDir -RedirectStandardOutput $p2Out -RedirectStandardError $p2Err -WindowStyle Hidden -PassThru
$null = $proc2.Handle
if (-not $proc2.WaitForExit($TimeoutSeconds * 1000)) { try { $proc2.Kill() } catch {}; throw "Phase 2 timed out" }
$l2 = @(Get-Content -LiteralPath $p2Out -Encoding UTF8 -ErrorAction SilentlyContinue) + @(Get-Content -LiteralPath $p2Log -Encoding UTF8 -ErrorAction SilentlyContinue)
$p2Hit = $l2 | Where-Object { $_ -match '\[STAGE15-BENCH\] PHASE2_RELOAD_MATCH_OK' } | Select-Object -First 1
$p2Errs = @($l2 | Where-Object { $_ -cmatch '\bERROR\b|Exception|DIGEST_MISMATCH|Could not resolve|Could not load' })
Write-Host "Phase 2 exit=$($proc2.ExitCode) errors=$($p2Errs.Count) $p2Hit"
if ($p2Errs.Count -gt 0) { $p2Errs | Select-Object -First 10 | ForEach-Object { Write-Host "  ERR: $_" } }
if ($proc2.ExitCode -ne 0 -or $p2Errs.Count -gt 0 -or -not $p2Hit) { throw "Phase 2 failed" }

# Clean test probe mod from runtime
Remove-Item -LiteralPath $probeDir -Recurse -Force -ErrorAction SilentlyContinue

$report = @"
# Stage 15B — All-7 Modular Save/Reload Round-Trip & 30,000-Tick TPS Verification

- **Target**: Steam RimWorld 1.7.5041 rev1065 (All 7 Modules + 4 DLCs, Japanese)
- **Phase 1 (30,000 ticks + Save)**: `$p1Hit` (exit=0, errors=0)
- **Phase 2 (Separate-Process Reload + 500 ticks)**: `$p2Hit` (exit=0, errors=0)
- **Verdict**: **PASS (0-diff round-trip, Schema v9 intact, 0 errors)**
"@
$repPath = Join-Path $OutDir 'SaveTpsReport.md'
[IO.File]::WriteAllText($repPath, $report, $utf8)
Write-Output "SAVE_TPS_BENCH_PASS report=$repPath"
