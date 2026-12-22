using System;
using System.IO;
using Inheritance.Core;
using Inheritance.World;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.VisualCapture
{
    public sealed class VisualCaptureMod : Mod
    {
        public VisualCaptureMod(ModContentPack content) : base(content)
        {
            Log.Message("[INH-VISUAL] VisualCaptureMod loaded.");
        }
    }

    public sealed class VisualCaptureGameComponent : GameComponent
    {
        private bool initialized;
        private bool enabled;
        private bool battleDemoMode;
        private bool battleDemoSpawned;
        private string outDir;
        private string[] shots;
        private int shotIndex;
        private int waitFrames;
        private int stage; // 0=open, 1=waitRender, 2=waitAck, 3=done
        private Window activeWindow;

        public VisualCaptureGameComponent(Game game) { }

        public override void GameComponentUpdate()
        {
            if (!initialized)
            {
                initialized = true;
                if (GenCommandLine.CommandLineArgPassed("inh-battle-demo"))
                {
                    battleDemoMode = true;
                    battleDemoSpawned = false;
                    waitFrames = 35;
                    Log.Message("[INH-VISUAL] Interactive Swarm Battle Demo enabled.");
                    return;
                }
                string dirVal;
                if (!GenCommandLine.TryGetCommandLineArg("inh-visual-dir", out dirVal) || String.IsNullOrEmpty(dirVal))
                {
                    enabled = false;
                    return;
                }
                outDir = dirVal.Trim('"');
                string listVal;
                if (GenCommandLine.TryGetCommandLineArg("inh-visual-shots", out listVal) && !String.IsNullOrEmpty(listVal))
                    shots = listVal.Trim('"').Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                else
                    shots = new[] { "hub_home", "hub_nations", "hub_growth", "hub_culture", "hub_threat", "world_map" };
                enabled = true;
                waitFrames = 110;
                stage = 0;
                shotIndex = 0;
                Log.Message("[INH-VISUAL] Enabled outDir=" + outDir + " shots=" + String.Join(",", shots));
            }

            if (battleDemoMode)
            {
                if (battleDemoSpawned || Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null) return;
                if (waitFrames > 0) { waitFrames--; return; }
                battleDemoSpawned = true;
                try { LaunchInteractiveSwarmBattle(Find.CurrentMap); }
                catch (Exception ex) { Log.Error("[INH-VISUAL] BattleDemo error: " + ex); }
                return;
            }

            if (!enabled || stage == 3) return;
            if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null || Find.WindowStack == null) return;
            if (LongEventHandler.AnyEventNowOrWaiting) return;

            if (waitFrames > 0)
            {
                waitFrames--;
                return;
            }

            try
            {
                if (stage == 0)
                {
                    if (Find.TickManager != null && !Find.TickManager.Paused)
                        Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;

                    CloseActive();
                    DismissIntroDialogs();

                    if (shotIndex >= shots.Length)
                    {
                        File.WriteAllText(Path.Combine(outDir, "done.txt"), "OK");
                        stage = 3;
                        Log.Message("[INH-VISUAL] All shots done. Shutting down.");
                        Root.Shutdown();
                        return;
                    }

                    string shot = shots[shotIndex].Trim().ToLowerInvariant();
                    OpenShot(shot);
                    waitFrames = (shot == "swarm_battle_live") ? 140 : 18;
                    stage = 1;
                }
                else if (stage == 1)
                {
                    if (Find.TickManager != null && !Find.TickManager.Paused)
                        Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
                    string shot = shots[shotIndex].Trim().ToLowerInvariant();
                    string readyFile = Path.Combine(outDir, String.Format("ready-{0:00}-{1}.txt", shotIndex + 1, shot));
                    if (!File.Exists(readyFile))
                        File.WriteAllText(readyFile, shot);
                    stage = 2;
                }
                else if (stage == 2)
                {
                    string ackFile = Path.Combine(outDir, String.Format("ack-{0:00}.txt", shotIndex + 1));
                    if (File.Exists(ackFile))
                    {
                        shotIndex++;
                        waitFrames = 6;
                        stage = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("[INH-VISUAL] Error: " + ex);
                try { File.WriteAllText(Path.Combine(outDir, "error.txt"), ex.ToString()); } catch { }
                stage = 3;
                Root.Shutdown();
            }
        }

        private void LaunchInteractiveSwarmBattle(Map m)
        {
            DismissIntroDialogs();
            IntVec3 c = PrepareShowcasePad(m, 23, 10);

            // Remove pre-existing random quicktest colonists/animals so exactly our 12 defenders appear cleanly
            if (m.mapPawns != null && m.mapPawns.AllPawnsSpawned != null)
            {
                var pre = new System.Collections.Generic.List<Pawn>(m.mapPawns.AllPawnsSpawned);
                for (int i = 0; i < pre.Count; i++)
                {
                    Pawn ep = pre[i];
                    if (ep != null && !ep.Destroyed && (ep.Faction == Faction.OfPlayer || ep.RaceProps.Animal))
                    {
                        try { ep.Destroy(DestroyMode.Vanish); } catch { }
                    }
                }
            }

            // Spawn 12 armed defenders (6 species x 2: Male + Female, 2 ranks on the far left)
            string[] xenos   = new[] { "INH_Xeno_Starmound", "INH_Xeno_Irontree", "INH_Xeno_Forge", "INH_Xeno_Whitecrown", "INH_Xeno_Tidering", "INH_Xeno_Skymark" };
            string[] coats   = new[] { "INH_App_StarmoundArmor", "INH_App_IrontreeCoat", "INH_App_ForgeArmor", "INH_App_WhitecrownCoat", "INH_App_TideringCoat", "INH_App_SkymarkCoat" };
            string[] hats    = new[] { "INH_App_StarmoundMantle", "INH_App_IrontreeHood", "INH_App_ForgeMask", "INH_App_WhitecrownHelm", "INH_App_TideringBoots", "INH_App_SkymarkGoggles" };
            string[] ranged  = new[] { "INH_Wep_StarmoundEchoGun", "INH_Wep_IrontreeBlowgun", "INH_Wep_ForgeShotgun", "INH_Wep_WhitecrownBow", "INH_Wep_TideringWaterJet", "INH_Wep_SkymarkRifle" };
            string[] melee   = new[] { "INH_Wep_StarmoundHammer", "INH_Wep_IrontreeSpear", "INH_Wep_ForgeMaul", "INH_Wep_WhitecrownSpear", "INH_Wep_TideringHarpoon", "INH_Wep_SkymarkSword" };

            // Read optional unit filter (-inh-battle-unit=All, OvermindBoss, or specific unit name) and count per type (default 3)
            string unitFilter;
            if (!GenCommandLine.TryGetCommandLineArg("inh-battle-unit", out unitFilter) || String.IsNullOrEmpty(unitFilter))
                unitFilter = "All";
            unitFilter = unitFilter.Trim('"').Trim();
            bool bossDemo = String.Equals(unitFilter, "OvermindBoss", StringComparison.OrdinalIgnoreCase);

            // Transform the ENTIRE Boss Demo map into the custom Reduction Hive Biome (full-map floors, carapace walls, and crystal spires!)
            if (bossDemo)
            {
                RimWorld17SwarmHiveClusterComponent.TransformMapToReductionHive(m, c, true);
            }

            int perType = 3;
            string countArg;
            int parsedCount;
            if (GenCommandLine.TryGetCommandLineArg("inh-battle-count", out countArg) && int.TryParse(countArg.Trim('"'), out parsedCount) && parsedCount >= 1 && parsedCount <= 8)
                perType = parsedCount;

            string[] caps = new[] { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
            string[] t3Weps = new[] { "INH_WepT3_StarmoundLauncher", "INH_WepT3_IrontreePulseBow", "INH_WepT3_ForgePlasmaMG", "INH_WepT3_WhitecrownRailRifle", "INH_WepT3_TideringHydroCannon", "INH_WepT3_SkymarkBeamRifle" };

            for (int rank = 0; rank < 2; rank++) // rank 0 = back ranged line, rank 1 = front mixed vanguard
            {
                for (int i = 0; i < xenos.Length; i++)
                {
                    XenotypeDef xd = DefDatabase<XenotypeDef>.GetNamedSilentFail(xenos[i]);
                    PawnGenerationRequest req = new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer);
                    req.ForceGenerateNewPawn = true; req.AllowDead = false; req.AllowDowned = false;
                    req.FixedGender = ((i + rank) % 2 == 0) ? Gender.Female : Gender.Male;
                    req.FixedBiologicalAge = 26f;
                    req.ForcedXenotype = xd;
                    Pawn p = PawnGenerator.GeneratePawn(req);
                    if (p == null) continue;
                    if (p.apparel != null) p.apparel.DestroyAll(DestroyMode.Vanish);
                    if (p.equipment != null) p.equipment.DestroyAllEquipment(DestroyMode.Vanish);
                    string[] wearList;
                    string wepName;
                    if (bossDemo)
                    {
                        bool isLeaderA = (rank == 0 && i == 0);
                        bool isLeaderB = (rank == 1 && i == 3);
                        wearList = (isLeaderA || isLeaderB)
                            ? new[] { "INH_AppDaily_" + caps[i], "INH_App_OvermindApexAegis", "INH_AppApexHelm_" + caps[i] }
                            : new[] { "INH_AppDaily_" + caps[i], "INH_AppApexArmor_" + caps[i], "INH_AppApexHelm_" + caps[i] };
                        wepName = isLeaderA ? "INH_Wep_OvermindApexCannon" : (isLeaderB ? "INH_Wep_OvermindApexBlade" : t3Weps[i]);
                    }
                    else
                    {
                        wearList = new[] { coats[i], hats[i] };
                        wepName = (rank == 0 || i == 1 || i == 4 || i == 5) ? ranged[i] : melee[i];
                    }
                    foreach (string an in wearList)
                    {
                        ThingDef aDef = DefDatabase<ThingDef>.GetNamedSilentFail(an);
                        if (aDef != null && p.apparel != null)
                        {
                            ThingDef stuff = aDef.MadeFromStuff ? GenStuff.DefaultStuffFor(aDef) : null;
                            Apparel app = ThingMaker.MakeThing(aDef, stuff) as Apparel;
                            if (app != null) p.apparel.Wear(app, false, true);
                        }
                    }
                    ThingDef wDef = DefDatabase<ThingDef>.GetNamedSilentFail(wepName);
                    if (wDef != null && p.equipment != null)
                    {
                        ThingDef stuff = wDef.MadeFromStuff ? GenStuff.DefaultStuffFor(wDef) : null;
                        ThingWithComps w = ThingMaker.MakeThing(wDef, stuff) as ThingWithComps;
                        if (w != null) p.equipment.AddEquipment(w);
                    }
                    int px = (rank == 0) ? (c.x - 19) : (c.x - 16);
                    int pz = c.z + 5 - i * 2;
                    IntVec3 cell = new IntVec3(px, 0, pz);
                    GenSpawn.Spawn(p, cell, m, Rot4.East);
                    if (p.drafter != null) p.drafter.Drafted = true;
                }
            }

            // Spawn Reduction Swarm well to the right (27-38 tiles away from defenders)
            Faction swFac = Find.FactionManager == null ? null : Find.FactionManager.FirstFactionOfDef(DefDatabase<FactionDef>.GetNamedSilentFail("INH_ReductionSwarm"));
            string[] allUnits = new[]
            {
                "Glider", "MembraneShield",
                "Ingestor", "HardenedShell",
                "PressureSpitter", "Carrier",
                "NodeCommander", "GreatReductionBed"
            };
            var spawnedSwarm = new System.Collections.Generic.List<Pawn>();
            bool singleType = !bossDemo && !String.Equals(unitFilter, "All", StringComparison.OrdinalIgnoreCase);

            if (bossDemo)
            {
                var hive = RimWorld17SwarmHiveClusterComponent.Current;
                if (hive != null)
                {
                    if (!hive.Model.Generated) hive.EnsureClusterGenerated(false);
                    int clearedOuter = 0;
                    for (int ni = 0; ni < hive.Model.Nodes.Count && clearedOuter < 18; ni++)
                    {
                        if (hive.Model.Nodes[ni].RingDistance == 3)
                        {
                            hive.Model.Nodes[ni].Cleared = true;
                            clearedOuter++;
                        }
                    }
                }
                PawnKindDef bossPk = DefDatabase<PawnKindDef>.GetNamedSilentFail("INH_Swarm_OvermindBoss");
                if (bossPk != null)
                {
                    Pawn boss = PawnGenerator.GeneratePawn(bossPk, swFac);
                    if (boss != null)
                    {
                        GenSpawn.Spawn(boss, new IntVec3(c.x + 15, 0, c.z), m, Rot4.West);
                        spawnedSwarm.Add(boss);
                    }
                }
                string[] guardKinds = new[] { "MembraneShield", "MembraneShield", "PressureSpitter", "PressureSpitter", "Glider", "Glider", "NodeCommander", "Carrier" };
                int[] gx = new[] { 11, 11, 17, 17, 13, 13, 18, 18 };
                int[] gz = new[] { 3, -3, 5, -5, 6, -6, 2, -2 };
                for (int gi = 0; gi < guardKinds.Length; gi++)
                {
                    PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamedSilentFail("INH_Swarm_" + guardKinds[gi]);
                    if (pk == null) continue;
                    Pawn gPawn = PawnGenerator.GeneratePawn(pk, swFac);
                    if (gPawn == null) continue;
                    IntVec3 gc = new IntVec3(c.x + gx[gi], 0, c.z + gz[gi]);
                    if (gc.InBounds(m))
                    {
                        GenSpawn.Spawn(gPawn, gc, m, Rot4.West);
                        spawnedSwarm.Add(gPawn);
                    }
                }
            }
            else if (singleType)
            {
                string kindDefName = unitFilter.StartsWith("INH_Swarm_", StringComparison.OrdinalIgnoreCase) ? unitFilter : ("INH_Swarm_" + unitFilter);
                PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamedSilentFail(kindDefName);
                if (pk != null)
                {
                    for (int n = 0; n < perType; n++)
                    {
                        Pawn sp = PawnGenerator.GeneratePawn(pk, swFac);
                        if (sp == null) continue;
                        int pz = c.z + (perType - 1) * 2 - n * 4;
                        IntVec3 cell = new IntVec3(c.x + 14, 0, pz);
                        GenSpawn.Spawn(sp, cell, m, Rot4.West);
                        spawnedSwarm.Add(sp);
                    }
                }
            }
            else
            {
                // 4 tactical echelons (each has 2 unit types x 3 copies = 6 units per echelon => 24 total)
                int[] colOffsets = new[] { 11, 14, 17, 20 };
                for (int uIdx = 0; uIdx < allUnits.Length; uIdx++)
                {
                    PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamedSilentFail("INH_Swarm_" + allUnits[uIdx]);
                    if (pk == null) continue;
                    int echelon = uIdx / 2;
                    bool lowerHalf = (uIdx % 2 == 1);
                    int sx = c.x + colOffsets[echelon];
                    for (int n = 0; n < perType; n++)
                    {
                        Pawn sp = PawnGenerator.GeneratePawn(pk, swFac);
                        if (sp == null) continue;
                        // Upper half: z = +8, +5, +2; Lower half: z = -2, -5, -8
                        int sz = lowerHalf ? (c.z - 2 - n * 3) : (c.z + 8 - n * 3);
                        IntVec3 cell = new IntVec3(sx, 0, sz);
                        if (cell.InBounds(m))
                        {
                            GenSpawn.Spawn(sp, cell, m, Rot4.West);
                            spawnedSwarm.Add(sp);
                        }
                    }
                }
            }

            if (swFac != null && spawnedSwarm.Count > 0)
            {
                Verse.AI.Group.LordMaker.MakeNewLord(swFac, new LordJob_AssaultColony(swFac, false, false, false, false, false), m, spawnedSwarm);
            }

            if (Find.CameraDriver != null)
                Find.CameraDriver.SetRootPosAndSize(c.ToVector3Shifted(), 17.8f);
            if (Find.TickManager != null)
                Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            string msg = bossDemo
                ? ("12 名決戦部隊（最強装備お試し込み） vs 新最終ボス《原初還元王》＋親衛隊 8 体のボス戦デモ準備完了！ スペースキーで開始してください。")
                : (singleType
                    ? ("12 名防衛隊 vs 還元群（" + unitFilter + " × " + perType + " 体）の戦闘デモ準備完了！ スペースキーで開始してください。")
                    : ("12 名防衛隊 vs 還元群 8 種 × 各 " + perType + " 体（計 " + spawnedSwarm.Count + " 体）の戦闘デモ準備完了！ スペースキーで開始してください。"));
            Messages.Message(msg, MessageTypeDefOf.NeutralEvent, false);
        }

        private void CloseActive()
        {
            if (activeWindow != null && Find.WindowStack != null)
            {
                try { Find.WindowStack.TryRemove(activeWindow, false); } catch { }
                activeWindow = null;
            }
        }

        private void DismissIntroDialogs()
        {
            if (Find.WindowStack == null || Find.WindowStack.Windows == null) return;
            var wins = Find.WindowStack.Windows;
            for (int i = wins.Count - 1; i >= 0; i--)
            {
                Window w = wins[i];
                if (w == null) continue;
                string name = w.GetType().Name;
                if (name.Contains("Dialog_NodeTree") || name.Contains("AffiliationChoice") || name.Contains("MiniGuide") || name.Contains("InheritanceHub") || name.Contains("FactionSituation"))
                {
                    try { Find.WindowStack.TryRemove(w, false); } catch { }
                }
            }
        }

        private System.Collections.Generic.List<Pawn> showcaseSpecies = new System.Collections.Generic.List<Pawn>();
        private System.Collections.Generic.List<Pawn> showcaseSwarm = new System.Collections.Generic.List<Pawn>();
        private System.Collections.Generic.List<Thing> showcaseThings = new System.Collections.Generic.List<Thing>();
        private IntVec3 showcaseCenter;

        private void ClearShowcaseThings()
        {
            for (int i = 0; i < showcaseThings.Count; i++)
            {
                Thing th = showcaseThings[i];
                if (th != null && !th.Destroyed)
                {
                    try { th.Destroy(DestroyMode.Vanish); } catch { }
                }
            }
            showcaseThings.Clear();
        }

        private void ClearShowcase(System.Collections.Generic.List<Pawn> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                Pawn p = list[i];
                if (p != null && !p.Destroyed)
                {
                    try { p.Destroy(DestroyMode.Vanish); } catch { }
                }
            }
            list.Clear();
        }

        private IntVec3 PrepareShowcasePad(Map m, int halfW, int halfH)
        {
            IntVec3 c = m.Center;
            if (m.mapPawns != null && m.mapPawns.FreeColonistsSpawnedCount > 0)
                c = m.mapPawns.FreeColonistsSpawned[0].Position;
            // Clamp away from edges
            c = new IntVec3(
                Mathf.Clamp(c.x, halfW + 6, m.Size.x - halfW - 7),
                0,
                Mathf.Clamp(c.z, halfH + 6, m.Size.z - halfH - 7));
            TerrainDef floor = DefDatabase<TerrainDef>.GetNamedSilentFail("FlagstoneGranite")
                ?? DefDatabase<TerrainDef>.GetNamedSilentFail("Concrete")
                ?? TerrainDefOf.Soil;
            for (int dz = -halfH; dz <= halfH; dz++)
            {
                for (int dx = -halfW; dx <= halfW; dx++)
                {
                    IntVec3 cell = new IntVec3(c.x + dx, 0, c.z + dz);
                    if (!cell.InBounds(m)) continue;
                    var things = cell.GetThingList(m);
                    for (int t = things.Count - 1; t >= 0; t--)
                    {
                        Thing th = things[t];
                        if (th != null && !(th is Pawn))
                        {
                            try { th.Destroy(DestroyMode.Vanish); } catch { }
                        }
                    }
                    try { m.terrainGrid.SetTerrain(cell, floor); } catch { }
                }
            }
            // Move existing quicktest pawns cleanly out of the showcase pad so they don't overlap
            if (m.mapPawns != null && m.mapPawns.AllPawnsSpawned != null)
            {
                var existing = m.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < existing.Count; i++)
                {
                    Pawn ep = existing[i];
                    if (ep == null || showcaseSpecies.Contains(ep) || showcaseSwarm.Contains(ep)) continue;
                    if (Math.Abs(ep.Position.x - c.x) <= halfW + 1 && Math.Abs(ep.Position.z - c.z) <= halfH + 1)
                    {
                        IntVec3 away = new IntVec3(Mathf.Clamp(c.x + halfW + 5, 2, m.Size.x - 3), 0, c.z);
                        try { ep.Position = away; } catch { }
                    }
                }
            }
            return c;
        }

        private void SpawnSpeciesShowcase(Map m, Rot4 rot)
        {
            if (showcaseSpecies.Count == 0)
            {
                showcaseCenter = PrepareShowcasePad(m, 9, 5);
                string[] xenos = new[] { "INH_Xeno_Starmound", "INH_Xeno_Irontree", "INH_Xeno_Forge", "INH_Xeno_Whitecrown", "INH_Xeno_Tidering", "INH_Xeno_Skymark" };
                string[] maleHairs   = new[] { "INH_Hair_H02_Starmound_Male", "INH_Hair_H04_Irontree_Male", "INH_Hair_H06_Forge_Male", "INH_Hair_H08_Whitecrown_Male", "INH_Hair_H10_Tidering_Male", "INH_Hair_H12_Skymark_Male" };
                string[] femaleHairs = new[] { "INH_Hair_H01_Starmound_Female", "INH_Hair_H03_Irontree_Female", "INH_Hair_H05_Forge_Female", "INH_Hair_H07_Whitecrown_Female", "INH_Hair_H09_Tidering_Female", "INH_Hair_H11_Skymark_Female" };
                string[] row3Hairs   = new[] { "INH_Hair_H13_Sphere_BraidCrown", "INH_Hair_H14_Sphere_ShortBob", "INH_Hair_H15_Sphere_LongTied", "INH_Hair_H16_Sphere_FluffyCurls", "INH_Hair_H09_Tidering_Female", "INH_Hair_H11_Skymark_Female" };
                string[] coats = new[] { "INH_App_StarmoundArmor", "INH_App_IrontreeCoat", "INH_App_ForgeArmor", "INH_App_WhitecrownCoat", "INH_App_TideringCoat", "INH_App_SkymarkCoat" };
                string[] hats  = new[] { "INH_App_StarmoundMantle", "INH_App_IrontreeHood", "INH_App_ForgeMask", "INH_App_WhitecrownHelm", "INH_App_TideringBoots", "INH_App_SkymarkGoggles" };
                string[] weps  = new[] { "INH_Wep_StarmoundEchoGun", "INH_Wep_IrontreeSpear", "INH_Wep_ForgeMaul", "INH_Wep_WhitecrownSpear", "INH_Wep_TideringHarpoon", "INH_Wep_SkymarkRifle" };

                for (int i = 0; i < xenos.Length; i++)
                {
                    XenotypeDef xd = DefDatabase<XenotypeDef>.GetNamedSilentFail(xenos[i]);
                    int cx = showcaseCenter.x - 5 + i * 2;
                    for (int row = 0; row < 3; row++)
                    {
                        Gender g = row == 0 ? Gender.Male : Gender.Female;
                        int cz = showcaseCenter.z + 2 - row * 2;
                        PawnGenerationRequest req = new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer);
                        req.ForceGenerateNewPawn = true;
                        req.AllowDead = false;
                        req.AllowDowned = false;
                        req.FixedGender = g;
                        req.FixedBiologicalAge = 25f;
                        req.ForcedXenotype = xd;
                        Pawn p = PawnGenerator.GeneratePawn(req);
                        if (p == null) continue;
                        if (p.story != null)
                        {
                            string hName = row == 0 ? maleHairs[i] : (row == 1 ? femaleHairs[i] : row3Hairs[i]);
                            HairDef hd = DefDatabase<HairDef>.GetNamedSilentFail(hName);
                            if (hd != null) p.story.hairDef = hd;
                        }
                        if (p.apparel != null) p.apparel.DestroyAll(DestroyMode.Vanish);
                        if (p.equipment != null) p.equipment.DestroyAllEquipment(DestroyMode.Vanish);
                        if (row == 2)
                        {
                            ThingDef cDef = DefDatabase<ThingDef>.GetNamedSilentFail(coats[i]);
                            if (cDef != null)
                            {
                                ThingDef stuff = cDef.MadeFromStuff ? GenStuff.DefaultStuffFor(cDef) : null;
                                Apparel app = ThingMaker.MakeThing(cDef, stuff) as Apparel;
                                if (app != null && p.apparel != null) p.apparel.Wear(app, false, true);
                            }
                            ThingDef hDef = DefDatabase<ThingDef>.GetNamedSilentFail(hats[i]);
                            if (hDef != null)
                            {
                                ThingDef stuff = hDef.MadeFromStuff ? GenStuff.DefaultStuffFor(hDef) : null;
                                Apparel hat = ThingMaker.MakeThing(hDef, stuff) as Apparel;
                                if (hat != null && p.apparel != null) p.apparel.Wear(hat, false, true);
                            }
                            ThingDef wDef = DefDatabase<ThingDef>.GetNamedSilentFail(weps[i]);
                            if (wDef != null && p.equipment != null)
                            {
                                ThingDef stuff = wDef.MadeFromStuff ? GenStuff.DefaultStuffFor(wDef) : null;
                                ThingWithComps w = ThingMaker.MakeThing(wDef, stuff) as ThingWithComps;
                                if (w != null) p.equipment.AddEquipment(w);
                            }
                        }
                        GenSpawn.Spawn(p, new IntVec3(cx, 0, cz), m, rot);
                        p.Rotation = rot;
                        if (p.Drawer != null && p.Drawer.renderer != null) p.Drawer.renderer.SetAllGraphicsDirty();
                        showcaseSpecies.Add(p);
                    }
                }
            }
            for (int i = 0; i < showcaseSpecies.Count; i++)
            {
                Pawn p = showcaseSpecies[i];
                if (p != null && p.Spawned) p.Rotation = rot;
            }
            if (Find.CameraDriver != null)
                Find.CameraDriver.SetRootPosAndSize(showcaseCenter.ToVector3Shifted(), 5.8f);
        }

        private void SpawnSwarmShowcase(Map m, Rot4 rot)
        {
            ClearShowcase(showcaseSpecies);
            if (showcaseSwarm.Count == 0)
            {
                showcaseCenter = PrepareShowcasePad(m, 9, 5);
                string[] kinds = new[]
                {
                    "INH_Swarm_Glider", "INH_Swarm_Ingestor", "INH_Swarm_MembraneShield", "INH_Swarm_PressureSpitter",
                    "INH_Swarm_HardenedShell", "INH_Swarm_Carrier", "INH_Swarm_NodeCommander", "INH_Swarm_GreatReductionBed"
                };
                Faction swFac = Find.FactionManager == null ? null : Find.FactionManager.FirstFactionOfDef(DefDatabase<FactionDef>.GetNamedSilentFail("INH_ReductionSwarm"));
                for (int i = 0; i < kinds.Length; i++)
                {
                    PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamedSilentFail(kinds[i]);
                    if (pk == null) { Log.Warning("[INH-VISUAL] Missing PawnKindDef: " + kinds[i]); continue; }
                    Pawn p = PawnGenerator.GeneratePawn(pk, swFac);
                    if (p == null) continue;
                    int col = i % 4;
                    int row = i / 4;
                    IntVec3 cell = new IntVec3(showcaseCenter.x - 6 + col * 4, 0, showcaseCenter.z + 2 - row * 4);
                    GenSpawn.Spawn(p, cell, m, rot);
                    p.Rotation = rot;
                    if (p.Drawer != null && p.Drawer.renderer != null) p.Drawer.renderer.SetAllGraphicsDirty();
                    showcaseSwarm.Add(p);
                }
            }
            for (int i = 0; i < showcaseSwarm.Count; i++)
            {
                Pawn p = showcaseSwarm[i];
                if (p != null && p.Spawned) p.Rotation = rot;
            }
            if (Find.CameraDriver != null)
                Find.CameraDriver.SetRootPosAndSize(showcaseCenter.ToVector3Shifted(), 8.2f);
        }

        private void SpawnHairExtraShowcase(Map m, Rot4 rot)
        {
            ClearShowcase(showcaseSpecies);
            ClearShowcase(showcaseSwarm);
            ClearShowcaseThings();
            showcaseCenter = PrepareShowcasePad(m, 9, 5);
            string[] xenos = new[] { "INH_Xeno_Starmound", "INH_Xeno_Irontree", "INH_Xeno_Forge", "INH_Xeno_Whitecrown", "INH_Xeno_Tidering", "INH_Xeno_Skymark" };
            string[] maleHairs   = new[] { "INH_Hair_H18_Starmound_SweptBack", "INH_Hair_H20_Irontree_SoftMash", "INH_Hair_H22_Forge_UndercutCrop", "INH_Hair_H24_Whitecrown_NobleSweep", "INH_Hair_H26_Tidering_TideWave", "INH_Hair_H28_Skymark_WindKnot" };
            string[] femaleHairs = new[] { "INH_Hair_H17_Starmound_SideBraid", "INH_Hair_H19_Irontree_HimeWave", "INH_Hair_H21_Forge_SidePony", "INH_Hair_H23_Whitecrown_NobleChignon", "INH_Hair_H25_Tidering_TwinBuns", "INH_Hair_H27_Skymark_AsymBob" };
            string[] row3Hairs   = new[] { "INH_Hair_H29_Sphere_LongRinglets", "INH_Hair_H30_Sphere_CenterBob", "INH_Hair_H31_Sphere_ElderLong", "INH_Hair_H32_Sphere_AhogeShort", "INH_Hair_H25_Tidering_TwinBuns", "INH_Hair_H27_Skymark_AsymBob" };
            string[] coats = new[] { "INH_App_StarmoundArmor", "INH_App_IrontreeCoat", "INH_App_ForgeArmor", "INH_App_WhitecrownCoat", "INH_App_TideringCoat", "INH_App_SkymarkCoat" };
            string[] hats  = new[] { "INH_App_StarmoundMantle", "INH_App_IrontreeHood", "INH_App_ForgeMask", "INH_App_WhitecrownHelm", "INH_App_TideringBoots", "INH_App_SkymarkGoggles" };
            for (int i = 0; i < xenos.Length; i++)
            {
                XenotypeDef xd = DefDatabase<XenotypeDef>.GetNamedSilentFail(xenos[i]);
                int cx = showcaseCenter.x - 5 + i * 2;
                for (int row = 0; row < 3; row++)
                {
                    Gender g = row == 0 ? Gender.Male : Gender.Female;
                    int cz = showcaseCenter.z + 2 - row * 2;
                    PawnGenerationRequest req = new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer);
                    req.ForceGenerateNewPawn = true; req.AllowDead = false; req.AllowDowned = false;
                    req.FixedGender = g; req.FixedBiologicalAge = 25f; req.ForcedXenotype = xd;
                    Pawn p = PawnGenerator.GeneratePawn(req);
                    if (p == null) continue;
                    if (p.story != null)
                    {
                        string hName = row == 0 ? maleHairs[i] : (row == 1 ? femaleHairs[i] : row3Hairs[i]);
                        HairDef hd = DefDatabase<HairDef>.GetNamedSilentFail(hName);
                        if (hd != null) p.story.hairDef = hd;
                    }
                    if (p.apparel != null) p.apparel.DestroyAll(DestroyMode.Vanish);
                    if (p.equipment != null) p.equipment.DestroyAllEquipment(DestroyMode.Vanish);
                    if (row == 2)
                    {
                        foreach (string an in new[] { coats[i], hats[i] })
                        {
                            ThingDef aDef = DefDatabase<ThingDef>.GetNamedSilentFail(an);
                            if (aDef != null)
                            {
                                ThingDef stuff = aDef.MadeFromStuff ? GenStuff.DefaultStuffFor(aDef) : null;
                                Apparel app = ThingMaker.MakeThing(aDef, stuff) as Apparel;
                                if (app != null && p.apparel != null) p.apparel.Wear(app, false, true);
                            }
                        }
                    }
                    GenSpawn.Spawn(p, new IntVec3(cx, 0, cz), m, rot);
                    p.Rotation = rot;
                    if (p.Drawer != null && p.Drawer.renderer != null) p.Drawer.renderer.SetAllGraphicsDirty();
                    showcaseSpecies.Add(p);
                }
            }
            if (Find.CameraDriver != null)
                Find.CameraDriver.SetRootPosAndSize(showcaseCenter.ToVector3Shifted(), 5.8f);
        }

        private void SpawnThingsShowcase(Map m)
        {
            ClearShowcase(showcaseSpecies);
            ClearShowcase(showcaseSwarm);
            ClearShowcaseThings();
            showcaseCenter = PrepareShowcasePad(m, 13, 6);
            string[] defs = new[]
            {
                // Row 0: 12 Buildings (Starmound, Irontree, Forge)
                "INH_Arch_StarmoundAnchorLamp","INH_Arch_StarmoundArchive","INH_Arch_StarmoundRepairBench","INH_Arch_StarmoundSteleWall",
                "INH_Arch_IrontreeBed","INH_Arch_IrontreeFence","INH_Arch_IrontreeGreenhouse","INH_Arch_IrontreeVat",
                "INH_Arch_ForgeAnvil","INH_Arch_ForgeFurnace","INH_Arch_ForgeGenerator","INH_Arch_ForgeShieldWall",
                // Row 1: 12 Buildings (Whitecrown, Tidering, Skymark)
                "INH_Arch_WhitecrownFloor","INH_Arch_WhitecrownRack","INH_Arch_WhitecrownTable","INH_Arch_WhitecrownWatchtower",
                "INH_Arch_TideringBasin","INH_Arch_TideringPurifier","INH_Arch_TideringRack","INH_Arch_TideringSeawall",
                "INH_Arch_SkymarkBench","INH_Arch_SkymarkFrame","INH_Arch_SkymarkSignal","INH_Arch_SkymarkTower",
                // Row 2: 12 Weapons
                "INH_Wep_StarmoundEchoGun","INH_Wep_StarmoundHammer","INH_Wep_IrontreeBlowgun","INH_Wep_IrontreeSpear",
                "INH_Wep_ForgeMaul","INH_Wep_ForgeShotgun","INH_Wep_WhitecrownBow","INH_Wep_WhitecrownSpear",
                "INH_Wep_TideringHarpoon","INH_Wep_TideringWaterJet","INH_Wep_SkymarkRifle","INH_Wep_SkymarkSword",
                // Row 3: 12 TradeGoods
                "INH_Good_StarmoundSalt","INH_Good_StarmoundTablet","INH_Good_IrontreeFungus","INH_Good_IrontreeSap",
                "INH_Good_ForgeCeramic","INH_Good_ForgeIron","INH_Good_WhitecrownMeat","INH_Good_WhitecrownTextile",
                "INH_Good_TideringMembrane","INH_Good_TideringSalt","INH_Good_SkymarkFrameGood","INH_Good_SkymarkLens",
                // Row 4: 12 Apparels (ground icons)
                "INH_App_StarmoundArmor","INH_App_StarmoundMantle","INH_App_IrontreeCoat","INH_App_IrontreeHood",
                "INH_App_ForgeArmor","INH_App_ForgeMask","INH_App_WhitecrownCoat","INH_App_WhitecrownHelm",
                "INH_App_TideringCoat","INH_App_TideringBoots","INH_App_SkymarkCoat","INH_App_SkymarkGoggles",
                // Row 5: First 12 Heirlooms
                "INH_Heirloom_StarmoundStele","INH_Heirloom_StarmoundLamp","INH_Heirloom_StarmoundSeal","INH_Heirloom_IrontreeSeed",
                "INH_Heirloom_IrontreeRoot","INH_Heirloom_IrontreeCup","INH_Heirloom_ForgeHammer","INH_Heirloom_ForgeTongs",
                "INH_Heirloom_ForgeGauge","INH_Heirloom_WhitecrownBrooch","INH_Heirloom_WhitecrownSignet","INH_Heirloom_WhitecrownRibbon",
                // Row 6: Last 6 Heirlooms
                "INH_Heirloom_TideringKnot","INH_Heirloom_TideringShell","INH_Heirloom_TideringWeight",
                "INH_Heirloom_SkymarkLens","INH_Heirloom_SkymarkCompass","INH_Heirloom_SkymarkMarker"
            };
            for (int i = 0; i < defs.Length; i++)
            {
                ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(defs[i]);
                if (td == null) continue;
                int col = i % 12;
                int row = i / 12;
                IntVec3 cell = new IntVec3(showcaseCenter.x - 11 + col * 2, 0, showcaseCenter.z + 5 - row * 2);
                if (!cell.InBounds(m)) continue;
                try
                {
                    ThingDef stuff = td.MadeFromStuff ? GenStuff.DefaultStuffFor(td) : null;
                    Thing th = ThingMaker.MakeThing(td, stuff);
                    if (th != null)
                    {
                        GenSpawn.Spawn(th, cell, m, Rot4.South);
                        showcaseThings.Add(th);
                    }
                }
                catch { }
            }
            if (Find.CameraDriver != null)
                Find.CameraDriver.SetRootPosAndSize(showcaseCenter.ToVector3Shifted(), 11.2f);
        }

        private void SpawnFaces36Showcase(Map m, Rot4 rot)
        {
            ClearShowcase(showcaseSpecies);
            ClearShowcase(showcaseSwarm);
            ClearShowcaseThings();
            showcaseCenter = PrepareShowcasePad(m, 9, 7);

            string[] xenos = new[] { "INH_Xeno_Starmound", "INH_Xeno_Irontree", "INH_Xeno_Forge", "INH_Xeno_Whitecrown", "INH_Xeno_Tidering", "INH_Xeno_Skymark" };
            string[] caps  = new[] { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
            string[] mHair = new[] { "INH_Hair_H02_Starmound_Male", "INH_Hair_H04_Irontree_Male", "INH_Hair_H06_Forge_Male", "INH_Hair_H08_Whitecrown_Male", "INH_Hair_H10_Tidering_Male", "INH_Hair_H12_Skymark_Male" };
            string[] fHair = new[] { "INH_Hair_H01_Starmound_Female", "INH_Hair_H03_Irontree_Female", "INH_Hair_H05_Forge_Female", "INH_Hair_H07_Whitecrown_Female", "INH_Hair_H09_Tidering_Female", "INH_Hair_H11_Skymark_Female" };
            string[] suffixes = new[] { "_Male", "_Male_Type2", "_Male_Type3", "_Female", "_Female_Type2", "_Female_Type3" };

            for (int row = 0; row < 6; row++)
            {
                bool isFemale = (row >= 3);
                for (int col = 0; col < 6; col++)
                {
                    XenotypeDef xd = DefDatabase<XenotypeDef>.GetNamedSilentFail(xenos[col]);
                    PawnGenerationRequest req = new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer);
                    req.ForceGenerateNewPawn = true; req.AllowDead = false; req.AllowDowned = false;
                    req.FixedGender = isFemale ? Gender.Female : Gender.Male;
                    req.FixedBiologicalAge = 24f;
                    req.ForcedXenotype = xd;
                    Pawn p = PawnGenerator.GeneratePawn(req);
                    if (p == null) continue;
                    HeadTypeDef ht = DefDatabase<HeadTypeDef>.GetNamedSilentFail("INH_Head_" + caps[col] + suffixes[row]);
                    if (ht != null && p.story != null) p.story.headType = ht;
                    HairDef hd = DefDatabase<HairDef>.GetNamedSilentFail(isFemale ? fHair[col] : mHair[col]);
                    if (hd != null && p.story != null) p.story.hairDef = hd;
                    if (p.apparel != null) p.apparel.DestroyAll(DestroyMode.Vanish);
                    IntVec3 cell = new IntVec3(showcaseCenter.x - 5 + col * 2, 0, showcaseCenter.z + 5 - row * 2);
                    GenSpawn.Spawn(p, cell, m, rot);
                    p.Rotation = rot;
                    if (p.Drawer != null && p.Drawer.renderer != null) p.Drawer.renderer.SetAllGraphicsDirty();
                    showcaseSpecies.Add(p);
                }
            }
            if (Find.CameraDriver != null)
                Find.CameraDriver.SetRootPosAndSize(showcaseCenter.ToVector3Shifted(), 8.8f);
        }

        private void SpawnCulture72Showcase(Map m)
        {
            ClearShowcase(showcaseSpecies);
            ClearShowcase(showcaseSwarm);
            ClearShowcaseThings();
            showcaseCenter = PrepareShowcasePad(m, 14, 8);
            string[] defs = new[]
            {
                // Row 0: Starmound 12
                "INH_Food_StarmoundRation","INH_Drug_StarmoundTea","INH_Med_StarmoundSalve","INH_Mat_StarmoundCore",
                "INH_Wep_StarmoundBlade","INH_Wep_StarmoundCannon","INH_App_StarmoundCirclet","INH_App_StarmoundBelt",
                "INH_Arch_StarmoundTurret","INH_Arch_StarmoundDesk","INH_Arch_StarmoundBed","INH_Arch_StarmoundObelisk",
                // Row 1: Irontree 12
                "INH_Food_IrontreeLoaf","INH_Drug_IrontreeBrew","INH_Med_IrontreePoultice","INH_Mat_IrontreeHeartwood",
                "INH_Wep_IrontreeGreatbow","INH_Wep_IrontreeHatchet","INH_App_IrontreeScarf","INH_App_IrontreeBelt",
                "INH_Arch_IrontreeTurret","INH_Arch_IrontreeTable","INH_Arch_IrontreeLantern","INH_Arch_IrontreeShrine",
                // Row 2: Forge 12
                "INH_Food_ForgeStew","INH_Drug_ForgeTonic","INH_Med_ForgeMedkit","INH_Mat_ForgeAlloyCore",
                "INH_Wep_ForgeRepeater","INH_Wep_ForgeCleaver","INH_App_ForgeGloves","INH_App_ForgeBelt",
                "INH_Arch_ForgeTurret","INH_Arch_ForgeBed","INH_Arch_ForgeLamp","INH_Arch_ForgeSculpture",
                // Row 3: Whitecrown 12
                "INH_Food_WhitecrownRoast","INH_Drug_WhitecrownWine","INH_Med_WhitecrownBalm","INH_Mat_WhitecrownIvory",
                "INH_Wep_WhitecrownSword","INH_Wep_WhitecrownRifle","INH_App_WhitecrownShawl","INH_App_WhitecrownBelt",
                "INH_Arch_WhitecrownTurret","INH_Arch_WhitecrownBed","INH_Arch_WhitecrownHearth","INH_Arch_WhitecrownThrone",
                // Row 4: Tidering 12
                "INH_Food_TideringMeal","INH_Drug_TideringTea","INH_Med_TideringMedkit","INH_Mat_TideringPearl",
                "INH_Wep_TideringCutlass","INH_Wep_TideringCarbine","INH_App_TideringHat","INH_App_TideringBelt",
                "INH_Arch_TideringTurret","INH_Arch_TideringBed","INH_Arch_TideringLamp","INH_Arch_TideringFountain",
                // Row 5: Skymark 12
                "INH_Food_SkymarkRation","INH_Drug_SkymarkTea","INH_Med_SkymarkMedkit","INH_Mat_SkymarkGyro",
                "INH_Wep_SkymarkPistol","INH_Wep_SkymarkHalberd","INH_App_SkymarkScarf","INH_App_SkymarkBelt",
                "INH_Arch_SkymarkTurret","INH_Arch_SkymarkBed","INH_Arch_SkymarkLamp","INH_Arch_SkymarkOrrery"
            };
            for (int i = 0; i < defs.Length; i++)
            {
                ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(defs[i]);
                if (td == null) continue;
                int col = i % 12;
                int row = i / 12;
                IntVec3 cell = new IntVec3(showcaseCenter.x - 12 + col * 2 + (col >= 9 ? 1 : 0), 0, showcaseCenter.z + 6 - row * 2);
                if (!cell.InBounds(m)) continue;
                try
                {
                    ThingDef stuff = td.MadeFromStuff ? GenStuff.DefaultStuffFor(td) : null;
                    Thing th = ThingMaker.MakeThing(td, stuff);
                    if (th != null)
                    {
                        GenSpawn.Spawn(th, cell, m, Rot4.South);
                        showcaseThings.Add(th);
                    }
                }
                catch { }
            }
            if (Find.CameraDriver != null)
                Find.CameraDriver.SetRootPosAndSize(showcaseCenter.ToVector3Shifted(), 11.8f);
        }

        private void SpawnMaterialsCropsShowcase(Map m)
        {
            ClearShowcase(showcaseSpecies);
            ClearShowcase(showcaseSwarm);
            ClearShowcaseThings();
            showcaseCenter = PrepareShowcasePad(m, 11, 9);

            // Row 0: 8 Swarm drops & refined materials + SwarmRegenKit
            string[] row0 = new[]
            {
                "INH_Swarm_CrystalShard","INH_Swarm_BioMembrane","INH_Swarm_HardShellPlate","INH_Swarm_HealingGland",
                "INH_Swarm_ResonanceCore","INH_Swarm_BroodCore","INH_Swarm_RefinedAlloy","INH_Swarm_RefinedGel","INH_Med_SwarmRegenKit"
            };
            for (int i = 0; i < row0.Length; i++)
            {
                ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(row0[i]);
                if (td == null) continue;
                IntVec3 cell = new IntVec3(showcaseCenter.x - 8 + i * 2, 0, showcaseCenter.z + 5);
                if (!cell.InBounds(m)) continue;
                Thing th = ThingMaker.MakeThing(td, null);
                if (th != null) { GenSpawn.Spawn(th, cell, m, Rot4.South); showcaseThings.Add(th); }
            }

            // Rows 1-4: 6 Cultures x (Immature Plant, Mature Plant, Raw Crop, Processed Good)
            string[] plants = new[] { "INH_Plant_Stargrain","INH_Plant_SapBerry","INH_Plant_EmberRoot","INH_Plant_FrostBerry","INH_Plant_PearlKelp","INH_Plant_WindMint" };
            string[] crops  = new[] { "INH_Crop_Stargrain","INH_Crop_SapBerry","INH_Crop_EmberRoot","INH_Crop_FrostBerry","INH_Crop_PearlKelp","INH_Crop_WindMint" };
            string[] procs  = new[] { "INH_Proc_StargrainFlour","INH_Proc_EmeraldSyrup","INH_Proc_EmberSpice","INH_Proc_FrostExtract","INH_Proc_KelpFiber","INH_Proc_WindEssence" };
            for (int col = 0; col < 6; col++)
            {
                int cx = showcaseCenter.x - 5 + col * 2;
                ThingDef pDef = DefDatabase<ThingDef>.GetNamedSilentFail(plants[col]);
                if (pDef != null)
                {
                    IntVec3 cImm = new IntVec3(cx, 0, showcaseCenter.z + 2);
                    m.terrainGrid.SetTerrain(cImm, TerrainDefOf.Soil);
                    Plant p1 = ThingMaker.MakeThing(pDef, null) as Plant;
                    if (p1 != null) { p1.Growth = 0.25f; GenSpawn.Spawn(p1, cImm, m, Rot4.South); showcaseThings.Add(p1); }
                    IntVec3 cMat = new IntVec3(cx, 0, showcaseCenter.z);
                    m.terrainGrid.SetTerrain(cMat, TerrainDefOf.Soil);
                    Plant p2 = ThingMaker.MakeThing(pDef, null) as Plant;
                    if (p2 != null) { p2.Growth = 1.0f; GenSpawn.Spawn(p2, cMat, m, Rot4.South); showcaseThings.Add(p2); }
                }
                ThingDef cDef = DefDatabase<ThingDef>.GetNamedSilentFail(crops[col]);
                if (cDef != null)
                {
                    Thing th = ThingMaker.MakeThing(cDef, null);
                    if (th != null) { GenSpawn.Spawn(th, new IntVec3(cx, 0, showcaseCenter.z - 2), m, Rot4.South); showcaseThings.Add(th); }
                }
                ThingDef prDef = DefDatabase<ThingDef>.GetNamedSilentFail(procs[col]);
                if (prDef != null)
                {
                    Thing th = ThingMaker.MakeThing(prDef, null);
                    if (th != null) { GenSpawn.Spawn(th, new IntVec3(cx, 0, showcaseCenter.z - 4), m, Rot4.South); showcaseThings.Add(th); }
                }
            }
            // Rows 5-6: 6 Tier-1 Early Weapons + 6 Tier-3 Endgame Apex Weapons
            string[] t1 = new[] { "INH_WepT1_StarmoundSling","INH_WepT1_IrontreeShortbow","INH_WepT1_ForgePistol","INH_WepT1_WhitecrownCarbine","INH_WepT1_TideringHarpoon","INH_WepT1_SkymarkCarbine" };
            string[] t3 = new[] { "INH_WepT3_StarmoundLauncher","INH_WepT3_IrontreePulseBow","INH_WepT3_ForgePlasmaMG","INH_WepT3_WhitecrownRailRifle","INH_WepT3_TideringHydroCannon","INH_WepT3_SkymarkBeamRifle" };
            for (int col = 0; col < 6; col++)
            {
                int cx = showcaseCenter.x - 5 + col * 2;
                ThingDef d1 = DefDatabase<ThingDef>.GetNamedSilentFail(t1[col]);
                if (d1 != null)
                {
                    Thing th = ThingMaker.MakeThing(d1, null);
                    if (th != null) { GenSpawn.Spawn(th, new IntVec3(cx, 0, showcaseCenter.z - 6), m, Rot4.South); showcaseThings.Add(th); }
                }
                ThingDef d3 = DefDatabase<ThingDef>.GetNamedSilentFail(t3[col]);
                if (d3 != null)
                {
                    Thing th = ThingMaker.MakeThing(d3, null);
                    if (th != null) { GenSpawn.Spawn(th, new IntVec3(cx, 0, showcaseCenter.z - 8), m, Rot4.South); showcaseThings.Add(th); }
                }
            }
            if (Find.CameraDriver != null)
                Find.CameraDriver.SetRootPosAndSize(new Vector3(showcaseCenter.x, 0f, showcaseCenter.z - 1.5f), 11.5f);
        }

        private void SpawnArmors18Showcase(Map m, Rot4 rot)
        {
            ClearShowcase(showcaseSpecies);
            ClearShowcase(showcaseSwarm);
            ClearShowcaseThings();
            showcaseCenter = PrepareShowcasePad(m, 9, 6);

            string[] xenos = new[] { "INH_Xeno_Starmound", "INH_Xeno_Irontree", "INH_Xeno_Forge", "INH_Xeno_Whitecrown", "INH_Xeno_Tidering", "INH_Xeno_Skymark" };
            string[] caps  = new[] { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
            string[] fHair = new[] { "INH_Hair_H01_Starmound_Female", "INH_Hair_H03_Irontree_Female", "INH_Hair_H05_Forge_Female", "INH_Hair_H07_Whitecrown_Female", "INH_Hair_H09_Tidering_Female", "INH_Hair_H11_Skymark_Female" };
            string[] mHair = new[] { "INH_Hair_H02_Starmound_Male", "INH_Hair_H04_Irontree_Male", "INH_Hair_H06_Forge_Male", "INH_Hair_H08_Whitecrown_Male", "INH_Hair_H10_Tidering_Male", "INH_Hair_H12_Skymark_Male" };

            for (int row = 0; row < 2; row++)
            {
                for (int col = 0; col < 6; col++)
                {
                    XenotypeDef xd = DefDatabase<XenotypeDef>.GetNamedSilentFail(xenos[col]);
                    PawnGenerationRequest req = new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer);
                    req.ForceGenerateNewPawn = true; req.AllowDead = false; req.AllowDowned = false;
                    req.FixedGender = (row == 0) ? Gender.Female : Gender.Male;
                    req.FixedBiologicalAge = 26f;
                    req.ForcedXenotype = xd;
                    Pawn p = PawnGenerator.GeneratePawn(req);
                    if (p == null) continue;
                    HairDef hd = DefDatabase<HairDef>.GetNamedSilentFail((row == 0) ? fHair[col] : mHair[col]);
                    if (hd != null && p.story != null) p.story.hairDef = hd;
                    if (p.apparel != null) p.apparel.DestroyAll(DestroyMode.Vanish);

                    string[] wear = (row == 0)
                        ? new[] { "INH_AppDaily_" + caps[col] }
                        : new[] { "INH_AppDaily_" + caps[col], "INH_AppApexArmor_" + caps[col], "INH_AppApexHelm_" + caps[col] };
                    foreach (string wn in wear)
                    {
                        ThingDef aDef = DefDatabase<ThingDef>.GetNamedSilentFail(wn);
                        if (aDef != null && p.apparel != null)
                        {
                            Apparel app = ThingMaker.MakeThing(aDef, null) as Apparel;
                            if (app != null) p.apparel.Wear(app, false, true);
                        }
                    }

                    IntVec3 cell = new IntVec3(showcaseCenter.x - 5 + col * 2, 0, showcaseCenter.z + 2 - row * 3);
                    GenSpawn.Spawn(p, cell, m, rot);
                    p.Rotation = rot;
                    if (p.Drawer != null && p.Drawer.renderer != null) p.Drawer.renderer.SetAllGraphicsDirty();
                    showcaseSpecies.Add(p);
                }
            }
            if (Find.CameraDriver != null)
                Find.CameraDriver.SetRootPosAndSize(showcaseCenter.ToVector3Shifted(), 6.8f);
        }

        private void SpawnBabiesChildrenShowcase(Map m, Rot4 rot)
        {
            ClearShowcase(showcaseSpecies);
            ClearShowcase(showcaseSwarm);
            ClearShowcaseThings();
            showcaseCenter = PrepareShowcasePad(m, 9, 7);

            string[] xenos = new[] { "INH_Xeno_Starmound", "INH_Xeno_Irontree", "INH_Xeno_Forge", "INH_Xeno_Whitecrown", "INH_Xeno_Tidering", "INH_Xeno_Skymark" };
            string[] caps  = new[] { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
            string[] fHair = new[] { "INH_Hair_H01_Starmound_Female", "INH_Hair_H03_Irontree_Female", "INH_Hair_H05_Forge_Female", "INH_Hair_H07_Whitecrown_Female", "INH_Hair_H09_Tidering_Female", "INH_Hair_H11_Skymark_Female" };
            float[] ages   = new[] { 0.5f, 6f, 26f };
            DevelopmentalStage[] stages = new[] { DevelopmentalStage.Baby, DevelopmentalStage.Child, DevelopmentalStage.Adult };

            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 6; col++)
                {
                    XenotypeDef xd = DefDatabase<XenotypeDef>.GetNamedSilentFail(xenos[col]);
                    PawnGenerationRequest req = new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer);
                    req.ForceGenerateNewPawn = true; req.AllowDead = false; req.AllowDowned = false;
                    req.FixedGender = (col % 2 == 0) ? Gender.Female : Gender.Male;
                    req.FixedBiologicalAge = ages[row];
                    req.AllowedDevelopmentalStages = stages[row];
                    req.ForcedXenotype = xd;
                    Pawn p = PawnGenerator.GeneratePawn(req);
                    if (p == null) continue;
                    if (row >= 1)
                    {
                        HairDef hd = DefDatabase<HairDef>.GetNamedSilentFail(fHair[col]);
                        if (hd != null && p.story != null) p.story.hairDef = hd;
                    }
                    if (p.apparel != null) p.apparel.DestroyAll(DestroyMode.Vanish);
                    if (row == 1)
                    {
                        ThingDef ks = DefDatabase<ThingDef>.GetNamedSilentFail("INH_AppDaily_" + caps[col]);
                        if (ks != null && p.apparel != null)
                        {
                            Apparel app = ThingMaker.MakeThing(ks, null) as Apparel;
                            if (app != null) p.apparel.Wear(app, false, true);
                        }
                    }
                    else if (row == 2)
                    {
                        ThingDef dDef = DefDatabase<ThingDef>.GetNamedSilentFail("INH_AppDaily_" + caps[col]);
                        if (dDef != null && p.apparel != null)
                        {
                            Apparel app = ThingMaker.MakeThing(dDef, null) as Apparel;
                            if (app != null) p.apparel.Wear(app, false, true);
                        }
                    }

                    IntVec3 cell = new IntVec3(showcaseCenter.x - 5 + col * 2, 0, showcaseCenter.z + 3 - row * 3);
                    GenSpawn.Spawn(p, cell, m, rot);
                    p.Rotation = rot;
                    if (p.Drawer != null && p.Drawer.renderer != null) p.Drawer.renderer.SetAllGraphicsDirty();
                    showcaseSpecies.Add(p);
                }
            }
            if (Find.CameraDriver != null)
                Find.CameraDriver.SetRootPosAndSize(showcaseCenter.ToVector3Shifted(), 7.8f);
        }

        private void SpawnOvermindShowcase(Map m)
        {
            ClearShowcase(showcaseSpecies);
            ClearShowcase(showcaseSwarm);
            ClearShowcaseThings();
            showcaseCenter = PrepareShowcasePad(m, 9, 6);

            // Row 0: Overmind Boss facing South, East, North
            PawnKindDef bossKind = DefDatabase<PawnKindDef>.GetNamedSilentFail("INH_Swarm_OvermindBoss");
            Faction swFac = Find.FactionManager != null ? Find.FactionManager.FirstFactionOfDef(DefDatabase<FactionDef>.GetNamedSilentFail("INH_ReductionSwarm")) : null;
            Rot4[] rots = new[] { Rot4.South, Rot4.East, Rot4.North };
            if (bossKind != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    Pawn b = PawnGenerator.GeneratePawn(new PawnGenerationRequest(bossKind, swFac, PawnGenerationContext.NonPlayer, -1, true, false, false, false, false, 0f, false, true, false, false, false, false, false, false, false, 0f, 0f, null, 0f, null, null, null, null, null, null, null, null, null, null, null, null, false, false, false, false, null, null, null, null, null, 0f, DevelopmentalStage.Adult, null, null, null, false));
                    if (b != null)
                    {
                        GenSpawn.Spawn(b, new IntVec3(showcaseCenter.x - 4 + i * 4, 0, showcaseCenter.z + 2), m, rots[i]);
                        b.Rotation = rots[i];
                        showcaseSwarm.Add(b);
                    }
                }
            }
            // Row 1: 3 Colonists wearing Overmind Apex Aegis (South / East / North)
            string[] xenos = new[] { "INH_Xeno_Starmound", "INH_Xeno_Whitecrown", "INH_Xeno_Skymark" };
            string[] weps = new[] { "INH_Wep_OvermindApexCannon", "INH_Wep_OvermindApexBlade", "INH_Wep_OvermindApexCannon" };
            for (int i = 0; i < 3; i++)
            {
                PawnGenerationRequest req = new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer);
                req.ForceGenerateNewPawn = true; req.AllowDead = false; req.AllowDowned = false;
                req.FixedGender = (i == 1) ? Gender.Female : Gender.Male;
                req.FixedBiologicalAge = 26f;
                req.ForcedXenotype = DefDatabase<XenotypeDef>.GetNamedSilentFail(xenos[i]);
                Pawn p = PawnGenerator.GeneratePawn(req);
                if (p == null) continue;
                if (p.apparel != null) p.apparel.DestroyAll(DestroyMode.Vanish);
                ThingDef aDef = DefDatabase<ThingDef>.GetNamedSilentFail("INH_App_OvermindApexAegis");
                if (aDef != null && p.apparel != null)
                {
                    Apparel app = ThingMaker.MakeThing(aDef, null) as Apparel;
                    if (app != null) p.apparel.Wear(app, false, true);
                }
                ThingDef wDef = DefDatabase<ThingDef>.GetNamedSilentFail(weps[i]);
                if (wDef != null && p.equipment != null)
                {
                    ThingWithComps w = ThingMaker.MakeThing(wDef, null) as ThingWithComps;
                    if (w != null) p.equipment.AddEquipment(w);
                }
                GenSpawn.Spawn(p, new IntVec3(showcaseCenter.x - 4 + i * 2, 0, showcaseCenter.z - 2), m, rots[i]);
                p.Rotation = rots[i];
                if (p.Drawer != null && p.Drawer.renderer != null) p.Drawer.renderer.SetAllGraphicsDirty();
                showcaseSpecies.Add(p);
            }
            // Row 1 Right: Ground Icons (Heart, Cannon, Blade, Aegis)
            string[] items = new[] { "INH_Swarm_OvermindHeart", "INH_Wep_OvermindApexCannon", "INH_Wep_OvermindApexBlade", "INH_App_OvermindApexAegis" };
            for (int i = 0; i < items.Length; i++)
            {
                ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(items[i]);
                if (d != null)
                {
                    Thing th = ThingMaker.MakeThing(d, null);
                    if (th != null) { GenSpawn.Spawn(th, new IntVec3(showcaseCenter.x + 2 + i * 2, 0, showcaseCenter.z - 2), m, Rot4.South); showcaseThings.Add(th); }
                }
            }
            if (Find.CameraDriver != null)
                Find.CameraDriver.SetRootPosAndSize(showcaseCenter.ToVector3Shifted(), 7.5f);
        }

        private void OpenShot(string shot)
        {
            if (shot == "art_overmind_showcase")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null) SpawnOvermindShowcase(m);
                return;
            }
            if (shot == "stage15_heroes" || shot == "stage15_bounties" || shot == "stage15_doctrine")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                var board = RimWorld17HeroBountyDoctrineComponent.Current;
                if (board != null) board.WorldComponentTick();
                int tabIdx = shot == "stage15_bounties" ? 1 : (shot == "stage15_doctrine" ? 2 : 0);
                Window hw = new RimWorld17HeroBountyDoctrineWindow(tabIdx);
                activeWindow = hw;
                Find.WindowStack.Add(hw);
                return;
            }
            if (shot == "stage15_animals_south" || shot == "stage15_animals_east" || shot == "stage15_wonders")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null)
                {
                    IntVec3 c = m.Center;
                    foreach (IntVec3 cell in CellRect.CenteredOn(c, 22, 16))
                    {
                        if (!cell.InBounds(m)) continue;
                        var things = cell.GetThingList(m);
                        for (int i = things.Count - 1; i >= 0; i--)
                        {
                            Pawn ep = things[i] as Pawn;
                            if (ep == null || !ep.IsColonist) things[i].Destroy(DestroyMode.Vanish);
                        }
                        m.terrainGrid.SetTerrain(cell, TerrainDefOf.PavedTile);
                    }
                    if (shot == "stage15_wonders")
                    {
                        string[] wonders = new string[] {
                            "INH_Wonder_MemorySpire", "INH_Wonder_GrandMotherTree", "INH_Wonder_DeepForgeCore",
                            "INH_Wonder_FrostCathedral", "INH_Wonder_TidalLighthouse", "INH_Wonder_StarObservatory"
                        };
                        for (int i = 0; i < wonders.Length; i++)
                        {
                            ThingDef wd = DefDatabase<ThingDef>.GetNamedSilentFail(wonders[i]);
                            if (wd != null)
                            {
                                Thing t = ThingMaker.MakeThing(wd);
                                t.SetFactionDirect(Faction.OfPlayer);
                                GenSpawn.Spawn(t, new IntVec3(c.x - 10 + i * 4, 0, c.z + 2), m, Rot4.North, WipeMode.Vanish);
                            }
                        }
                        ThingDef chestDef = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Building_AncientVaultChest");
                        if (chestDef != null) GenSpawn.Spawn(ThingMaker.MakeThing(chestDef), new IntVec3(c.x - 3, 0, c.z - 3), m, Rot4.North, WipeMode.Vanish);
                        ThingDef frostDef = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Building_FrostWallTemp");
                        if (frostDef != null) GenSpawn.Spawn(ThingMaker.MakeThing(frostDef), new IntVec3(c.x + 3, 0, c.z - 3), m, Rot4.North, WipeMode.Vanish);
                        if (Find.CameraDriver != null) { Find.CameraDriver.JumpToCurrentMapLoc(c); Find.CameraDriver.SetRootPosAndSize(c.ToVector3Shifted(), 13f); }
                        return;
                    }
                    string[] all24 = new string[] {
                        "INH_Animal_StoneTortoise", "INH_Animal_BarkStag", "INH_Animal_EmberHound", "INH_Animal_FrostWolf", "INH_Animal_TideDrake", "INH_Animal_SkymarkRoc",
                        "INH_Animal_SphereOx", "INH_Animal_MossSheep", "INH_Animal_LanternFox", "INH_Animal_CrestFowl", "INH_Animal_DuneStrider", "INH_Animal_CrystalStalker",
                        "INH_Animal_AmberBoar", "INH_Animal_GlowMoth", "INH_Animal_GlacierYak", "INH_Animal_MireHippo", "INH_Animal_PebbleRabbit", "INH_Animal_SpireGoat",
                        "INH_Animal_CoralCrab", "INH_Animal_SableOwl", "INH_Animal_CinderScorpion", "INH_Animal_CanopyApe", "INH_Animal_BorealElk", "INH_Animal_StarlightBear"
                    };
                    Rot4 dir = shot == "stage15_animals_east" ? Rot4.East : Rot4.South;
                    for (int i = 0; i < all24.Length; i++)
                    {
                        int col = i % 12;
                        int block = i / 12; // 0 = top half (0..11), 1 = bottom half (12..23)
                        int px = c.x - 16 + col * 3;
                        int adultZ = block == 0 ? (c.z + 7) : (c.z - 2);
                        int babyZ  = block == 0 ? (c.z + 4) : (c.z - 5);
                        PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamedSilentFail(all24[i]);
                        if (pk == null) continue;
                        Pawn adult = PawnGenerator.GeneratePawn(new PawnGenerationRequest(pk, Faction.OfPlayer, PawnGenerationContext.NonPlayer, -1, true, false, false, false, false, 0f, false, true, false, false, false, false, false, false, false, 0f, 0f, null, 0f, null, null, null, null, null, 3f, 3f));
                        GenSpawn.Spawn(adult, new IntVec3(px, 0, adultZ), m, dir, WipeMode.Vanish);
                        adult.Rotation = dir;
                        Pawn baby = PawnGenerator.GeneratePawn(new PawnGenerationRequest(pk, Faction.OfPlayer, PawnGenerationContext.NonPlayer, -1, true, true, false, false, false, 0f, false, true, false, false, false, false, false, false, false, 0f, 0f, null, 0f, null, null, null, null, null, 0.01f, 0.01f));
                        GenSpawn.Spawn(baby, new IntVec3(px, 0, babyZ), m, dir, WipeMode.Vanish);
                        baby.Rotation = dir;
                    }
                    if (Find.CameraDriver != null) { Find.CameraDriver.JumpToCurrentMapLoc(c); Find.CameraDriver.SetRootPosAndSize(c.ToVector3Shifted(), 18f); }
                }
                return;
            }
            if (shot == "stage15_showcase")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null)
                {
                    IntVec3 c = m.Center;
                    foreach (IntVec3 cell in CellRect.CenteredOn(c, 16, 12))
                    {
                        if (!cell.InBounds(m)) continue;
                        var things = cell.GetThingList(m);
                        for (int i = things.Count - 1; i >= 0; i--)
                        {
                            if (!(things[i] is Pawn)) things[i].Destroy(DestroyMode.Vanish);
                        }
                        m.terrainGrid.SetTerrain(cell, TerrainDefOf.PavedTile);
                    }
                    string[] wonders = new string[] {
                        "INH_Wonder_MemorySpire", "INH_Wonder_GrandMotherTree", "INH_Wonder_DeepForgeCore",
                        "INH_Wonder_FrostCathedral", "INH_Wonder_TidalLighthouse", "INH_Wonder_StarObservatory"
                    };
                    for (int i = 0; i < wonders.Length; i++)
                    {
                        ThingDef wd = DefDatabase<ThingDef>.GetNamedSilentFail(wonders[i]);
                        if (wd != null)
                        {
                            Thing t = ThingMaker.MakeThing(wd);
                            t.SetFactionDirect(Faction.OfPlayer);
                            GenSpawn.Spawn(t, new IntVec3(c.x - 10 + i * 4, 0, c.z + 5), m, Rot4.North, WipeMode.Vanish);
                        }
                    }
                    string[] animals = new string[] {
                        "INH_Animal_StoneTortoise", "INH_Animal_BarkStag", "INH_Animal_EmberHound",
                        "INH_Animal_FrostWolf", "INH_Animal_TideDrake", "INH_Animal_SkymarkRoc"
                    };
                    for (int i = 0; i < animals.Length; i++)
                    {
                        PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamedSilentFail(animals[i]);
                        if (pk != null)
                        {
                            Pawn p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(pk, Faction.OfPlayer, PawnGenerationContext.NonPlayer, -1, true, false, false, false, false, 0f, false, true, false, false, false, false, false, false, false, 0f, 0f, null, 0f, null, null, null, null, null, 2f, 2f));
                            GenSpawn.Spawn(p, new IntVec3(c.x - 10 + i * 4, 0, c.z), m, Rot4.South, WipeMode.Vanish);
                        }
                    }
                    string[] commonAnimals = new string[] {
                        "INH_Animal_SphereOx", "INH_Animal_MossSheep", "INH_Animal_LanternFox",
                        "INH_Animal_CrestFowl", "INH_Animal_DuneStrider", "INH_Animal_CrystalStalker"
                    };
                    for (int i = 0; i < commonAnimals.Length; i++)
                    {
                        PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamedSilentFail(commonAnimals[i]);
                        if (pk != null)
                        {
                            Pawn p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(pk, Faction.OfPlayer, PawnGenerationContext.NonPlayer, -1, true, false, false, false, false, 0f, false, true, false, false, false, false, false, false, false, 0f, 0f, null, 0f, null, null, null, null, null, 2f, 2f));
                            GenSpawn.Spawn(p, new IntVec3(c.x - 10 + i * 4, 0, c.z - 4), m, Rot4.South, WipeMode.Vanish);
                        }
                    }
                    ThingDef chestDef = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Building_AncientVaultChest");
                    if (chestDef != null) GenSpawn.Spawn(ThingMaker.MakeThing(chestDef), new IntVec3(c.x - 3, 0, c.z - 8), m, Rot4.North, WipeMode.Vanish);
                    ThingDef frostDef = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Building_FrostWallTemp");
                    if (frostDef != null) GenSpawn.Spawn(ThingMaker.MakeThing(frostDef), new IntVec3(c.x + 3, 0, c.z - 8), m, Rot4.North, WipeMode.Vanish);
                    if (Find.CameraDriver != null) { Find.CameraDriver.JumpToCurrentMapLoc(c); Find.CameraDriver.SetRootPosAndSize(c.ToVector3Shifted(), 18f); }
                }
                return;
            }
            if (shot == "stage14_world_live" || shot == "stage14_war_window" || shot == "stage14_hive_window")
            {
                var hive = RimWorld17SwarmHiveClusterComponent.Current;
                if (hive != null && !hive.Model.Generated) hive.EnsureClusterGenerated(false);
                var theater = RimWorld17LiveWarTheaterComponent.Current;
                if (theater != null && theater.Model.Parties.Count == 0 && Find.WorldObjects != null && Find.WorldObjects.Settlements != null)
                {
                    var list = Find.WorldObjects.Settlements;
                    int homeTile = Find.AnyPlayerHomeMap != null ? Find.AnyPlayerHomeMap.Tile.tileId : (list.Count > 0 ? list[0].Tile.tileId : 0);
                    int center = (hive != null && hive.Model.Generated) ? hive.Model.CenterTile : homeTile;
                    int destA = list.Count > 1 ? list[1].Tile.tileId : center;
                    int destB = list.Count > 2 ? list[2].Tile.tileId : homeTile;
                    theater.Model.TryLaunchParty(TheaterPartyKind.Warband, 2, 3, homeTile, destA, 1450, 4.0f, false, 5, "炉 戦団", "Forge Warband", theater.BuildRouteTiles(homeTile, destA, 40));
                    theater.Model.TryLaunchParty(TheaterPartyKind.Trader, 4, 0, destA, destB, 620, 3.5f, false, 5, "潮環 商隊", "Tidering Trader", theater.BuildRouteTiles(destA, destB, 40));
                    theater.Model.TryLaunchParty(TheaterPartyKind.BanditRaider, 7, -1, destB, homeTile, 780, 4.2f, false, 5, "無籍の混成略奪団", "Mixed Raiders", theater.BuildRouteTiles(destB, homeTile, 40));
                    theater.Model.TryLaunchParty(TheaterPartyKind.SwarmColumn, 6, 0, center, homeTile, 2100, 3.2f, false, 5, "還元群 侵攻群", "Swarm Column", theater.BuildRouteTiles(center, homeTile, 40));
                }
                if (shot == "stage14_world_live")
                {
                    if (Find.WorldInterface != null && Find.WorldInterface.selector != null)
                        Find.WorldInterface.selector.ClearSelection();
                    CameraJumper.TryShowWorld();
                    if (hive != null && hive.Model.Generated && Find.WorldCameraDriver != null)
                        Find.WorldCameraDriver.JumpTo(new PlanetTile(hive.Model.CenterTile, 0));
                    return;
                }
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Window sw = shot == "stage14_hive_window"
                    ? new RimWorld17StrategicWarDiplomacyWindow(3)
                    : new RimWorld17StrategicWarDiplomacyWindow(0);
                activeWindow = sw;
                Find.WindowStack.Add(sw);
                return;
            }
            if (shot == "art_babies_children_south" || shot == "art_babies_children_east")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null)
                    SpawnBabiesChildrenShowcase(m, shot == "art_babies_children_east" ? Rot4.East : Rot4.South);
                return;
            }
            if (shot == "art_armors18_south" || shot == "art_armors18_east" || shot == "art_armors18_north")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null)
                {
                    Rot4 r = shot == "art_armors18_east" ? Rot4.East : (shot == "art_armors18_north" ? Rot4.North : Rot4.South);
                    SpawnArmors18Showcase(m, r);
                }
                return;
            }
            if (shot == "art_materials_crops")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null) SpawnMaterialsCropsShowcase(m);
                return;
            }
            if (shot == "art_faces_36_south" || shot == "art_faces_36_east")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null) SpawnFaces36Showcase(m, shot == "art_faces_36_east" ? Rot4.East : Rot4.South);
                return;
            }
            if (shot == "art_culture72_showcase")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null) SpawnCulture72Showcase(m);
                return;
            }
            if (shot == "world_map")
            {
                if (Find.WorldInterface != null && Find.WorldInterface.selector != null)
                    Find.WorldInterface.selector.ClearSelection();
                CameraJumper.TryShowWorld();
                return;
            }
            if (shot == "art_lira_storyteller")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                StorytellerDef lira = DefDatabase<StorytellerDef>.GetNamedSilentFail("INH_Storyteller_Lira");
                if (lira != null && Find.Storyteller != null) Find.Storyteller.def = lira;
                Window stWin = new Page_SelectStorytellerInGame();
                activeWindow = stWin;
                Find.WindowStack.Add(stWin);
                return;
            }
            if (shot == "art_things_showcase")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null) SpawnThingsShowcase(m);
                return;
            }
            if (shot == "art_hair_extra_south" || shot == "art_hair_extra_east")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null) SpawnHairExtraShowcase(m, shot == "art_hair_extra_east" ? Rot4.East : Rot4.South);
                return;
            }
            if (shot == "art_species_south" || shot == "art_species_east" || shot == "art_species_north")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null)
                {
                    Rot4 r = shot == "art_species_east" ? Rot4.East : (shot == "art_species_north" ? Rot4.North : Rot4.South);
                    SpawnSpeciesShowcase(m, r);
                }
                return;
            }
            if (shot == "swarm_battle_live")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null)
                {
                    LaunchInteractiveSwarmBattle(m);
                    if (Find.TickManager != null)
                        Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
                    waitFrames = 75;
                }
                return;
            }
            if (shot == "art_swarm_showcase" || shot == "art_swarm_south" || shot == "art_swarm_east" || shot == "art_swarm_north")
            {
                if (WorldRendererUtility.WorldRendered) CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null)
                {
                    Rot4 r = shot == "art_swarm_east" ? Rot4.East : (shot == "art_swarm_north" ? Rot4.North : Rot4.South);
                    SpawnSwarmShowcase(m, r);
                }
                return;
            }
            if (shot == "colonists")
            {
                if (WorldRendererUtility.WorldRendered)
                    CameraJumper.TryHideWorld();
                Map m = Find.AnyPlayerHomeMap;
                if (m != null && m.mapPawns != null && m.mapPawns.FreeColonistsCount > 0)
                {
                    Pawn p = m.mapPawns.FreeColonistsSpawnedCount > 0 ? m.mapPawns.FreeColonistsSpawned[0] : m.mapPawns.FreeColonists[0];
                    if (p != null)
                    {
                        CameraJumper.TryJump(p);
                        if (Find.CameraDriver != null) Find.CameraDriver.SetRootPosAndSize(p.DrawPos, 11f);
                    }
                }
                return;
            }

            if (WorldRendererUtility.WorldRendered)
                CameraJumper.TryHideWorld();

            Window win = null;
            if (shot == "hub_home") win = new RimWorld17InheritanceHubWindow(HubKey.Overview, null);
            else if (shot == "hub_nations") win = new RimWorld17InheritanceHubWindow(HubKey.Powers, null);
            else if (shot == "hub_treaties") win = new RimWorld17InheritanceHubWindow(HubKey.Treaties, null);
            else if (shot == "hub_allegiance") win = new RimWorld17InheritanceHubWindow(HubKey.Allegiance, null);
            else if (shot == "hub_growth") win = new RimWorld17InheritanceHubWindow(HubKey.Growth, null);
            else if (shot == "hub_sites") win = new RimWorld17InheritanceHubWindow(HubKey.Sites, null);
            else if (shot == "hub_culture") win = new RimWorld17InheritanceHubWindow(HubKey.Festivals, null);
            else if (shot == "hub_genetics") win = new RimWorld17InheritanceHubWindow(HubKey.Genetics, null);
            else if (shot == "hub_news") win = new RimWorld17InheritanceHubWindow(HubKey.News, null);
            else if (shot == "hub_threat") win = new RimWorld17InheritanceHubWindow(HubKey.Threat, null);
            else if (shot == "hub_goals") win = new RimWorld17InheritanceHubWindow(HubKey.Goals, null);
            else if (shot == "faction_sit") win = new RimWorld17FactionSituationWindow();

            if (win != null)
            {
                activeWindow = win;
                Find.WindowStack.Add(win);
            }
        }
    }
}
