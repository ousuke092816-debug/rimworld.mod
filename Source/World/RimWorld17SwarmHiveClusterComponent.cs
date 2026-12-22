using System;
using System.Collections.Generic;
using System.Xml;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Inheritance.World
{
    public sealed class RimWorld17SwarmHiveClusterComponent : WorldComponent
    {
        private const int Radius = 3;
        private const string BattlefieldDef = "AttackedNonPlayerCaravan";
        private const string SwarmDef = "INH_ReductionSwarm";
        private const string HiveBiomeDefName = "INH_Biome_ReductionHive";
        private SwarmHiveClusterModel model;
        private string stateXml = String.Empty;
        private int activeAssaultTile = -1;
        private int activeAssaultMapId = -1;
        private bool generatingMap;
        private int nextGenerationTick;
        private bool biomesSynced;

        public RimWorld17SwarmHiveClusterComponent(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17SwarmHiveClusterComponent Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17SwarmHiveClusterComponent>(); }
        }

        public SwarmHiveClusterModel Model
        {
            get
            {
                if (model == null) model = new SwarmHiveClusterModel();
                return model;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving) stateXml = Model.ToXml();
            Scribe_Values.Look(ref stateXml, "INH_SwarmHiveCluster_StateV1", String.Empty);
            Scribe_Values.Look(ref activeAssaultTile, "INH_SwarmHiveCluster_AssaultTile", -1);
            Scribe_Values.Look(ref activeAssaultMapId, "INH_SwarmHiveCluster_AssaultMapId", -1);
            if (Scribe.mode != LoadSaveMode.LoadingVars) return;
            try { model = SwarmHiveClusterModel.FromXml(stateXml); }
            catch (Exception ex)
            {
                if (!(ex is XmlException || ex is FormatException || ex is OverflowException)) throw;
                Log.Warning("[Inheritance] Invalid hive state. " + ex.Message);
                model = new SwarmHiveClusterModel();
                ResetAssault();
            }
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            int tick = Find.TickManager.TicksGame;
            if (tick % 250 != 0) return;
            if (!Model.Generated && tick >= nextGenerationTick && GenDate.DaysPassed >= 4)
            {
                nextGenerationTick = tick + 60000;
                EnsureClusterGenerated(true);
            }
            if (Model.Generated && !biomesSynced) SyncClusterBiomes();
            if (activeAssaultMapId < 0 || generatingMap) return;
            Map map = AssaultMap();
            // Losing or withdrawing the caravan removes its temporary map. Do not award a clear.
            if (map == null)
            {
                ResetAssault();
                return;
            }
            bool defended = false;
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (pawn.Dead || pawn.Downed || !pawn.HostileTo(Faction.OfPlayer)) continue;
                if (activeAssaultTile == Model.CenterTile && pawn.kindDef != null &&
                    pawn.kindDef.defName == "INH_Swarm_GreatReductionBed") BoostFallback(pawn);
                if ((pawn.Faction != null && pawn.Faction.def.defName == SwarmDef) ||
                    (pawn.kindDef != null && pawn.kindDef.defName.StartsWith("INH_Swarm_", StringComparison.Ordinal)))
                    defended = true;
            }
            if (defended) return;
            if (activeAssaultTile == Model.CenterTile)
            {
                OnOvermindBossKilled(map);
                return;
            }
            HiveTileNode node = Model.FindNode(activeAssaultTile);
            ResetAssault();
            if (node == null || !Model.MarkTileCleared(node.Tile, GenDate.DaysPassed)) return;
            SyncClusterBiomes();
            int rank = 4 - node.RingDistance;
            IntVec3 spot = RewardCell(map);
            Drop(map, spot, "Silver", 300 * rank);
            Drop(map, spot, "INH_Swarm_RefinedAlloy", 4 * rank);
            if (rank >= 2) Drop(map, spot, "INH_Swarm_ResonanceCore", rank - 1);
            if (rank == 3) Drop(map, spot, "INH_Swarm_BroodCore", 1);
            bool ja = ReviewedContent.Japanese;
            Messages.Message(TierName(node.Tier, ja) + (ja ? "を掃討しました。戦利品は戦場にあります。障壁 " :
                " cleared. Recover the spoils on the battlefield. Shield ") + ShieldText(),
                new GlobalTargetInfo(spot, map), MessageTypeDefOf.PositiveEvent, false);
        }

        private static PlanetTile Surface(int id) { return new PlanetTile(id, 0); }

        private bool Land(int id)
        {
            if (id < 0 || id >= world.grid.Surface.TilesCount) return false;
            Tile t = world.grid.Surface[id];
            return t != null && !t.WaterCovered && t.PrimaryBiome != null && t.PrimaryBiome.implemented &&
                !t.PrimaryBiome.impassable && t.hilliness != Hilliness.Impassable;
        }

        // The list doubles as a FIFO. First discovery fixes the shortest passable ring distance.
        private List<HiveTileNode> Flood(int center, HashSet<int> reserved)
        {
            var nodes = new List<HiveTileNode>(37);
            var seen = new HashSet<int>();
            var neighbors = new List<PlanetTile>(6);
            seen.Add(center);
            nodes.Add(new HiveTileNode { Tile = center, Tier = HiveRingTier.CenterBoss,
                GarrisonPower = Model.RecommendedRaidPoints(HiveRingTier.CenterBoss) });
            for (int i = 0; i < nodes.Count; i++)
            {
                HiveTileNode parent = nodes[i];
                if (parent.RingDistance == Radius) break;
                int ring = parent.RingDistance + 1;
                HiveRingTier tier = (HiveRingTier)ring;
                neighbors.Clear();
                world.grid.Surface.GetTileNeighbors(Surface(parent.Tile), neighbors);
                foreach (PlanetTile next in neighbors)
                {
                    int id = next.tileId;
                    if (!seen.Add(id) || reserved.Contains(id) || !Land(id)) continue;
                    nodes.Add(new HiveTileNode { Tile = id, RingDistance = ring, Tier = tier,
                        GarrisonPower = Model.RecommendedRaidPoints(tier) });
                }
            }
            return nodes;
        }

        public void EnsureClusterGenerated() { EnsureClusterGenerated(true); }

        public void EnsureClusterGenerated(bool announce)
        {
            if (Model.Generated || world.grid == null || world.grid.Surface == null || Find.WorldObjects == null) return;
            int count = world.grid.Surface.TilesCount;
            if (count == 0) return;
            var reserved = new HashSet<int>();
            var avoid = new List<PlanetTile>();
            foreach (WorldObject obj in Find.WorldObjects.AllWorldObjects)
            {
                if (!(obj is MapParent) || !obj.Tile.Valid || obj.Tile.Layer != world.grid.Surface) continue;
                reserved.Add(obj.Tile.tileId);
                if (obj.Faction == Faction.OfPlayer) avoid.Add(obj.Tile);
            }
            foreach (Map map in Find.Maps)
            {
                if (map.Tile.Layer != world.grid.Surface) continue;
                reserved.Add(map.Tile.tileId);
                if (map.IsPlayerHome) avoid.Add(map.Tile);
            }
            var live = RimWorld17LiveCampaignController.Current;
            if (live != null)
            {
                foreach (string nation in Nations11.Keys)
                {
                    for (int rank = 1; rank <= 4; rank++)
                    {
                        int id;
                        if (!live.TryGetCityTile(nation + "-" + rank, out id) || id < 0 || id >= count) continue;
                        reserved.Add(id);
                        if (rank == 4) avoid.Add(Surface(id));
                    }
                }
            }

            int seed = GenText.StableStringHash(world.info.seedString) ^ 149371;
            var random = new System.Random(seed);
            List<HiveTileNode> best = null;
            int bestScore = -1;
            // Bounded sampling avoids a full planet flood. Prefer a remote, complete formation.
            for (int attempt = 0; attempt < 1024; attempt++)
            {
                int center = random.Next(count);
                if (reserved.Contains(center) || !Land(center)) continue;
                float distance = 12f;
                foreach (PlanetTile other in avoid)
                    distance = Mathf.Min(distance, world.grid.ApproxDistanceInTiles(Surface(center), other));
                if (distance <= Radius) continue;
                var nodes = Flood(center, reserved);
                if (nodes[nodes.Count - 1].RingDistance != Radius) continue;
                int score = (distance >= 12f ? 100 : Mathf.FloorToInt(distance)) + nodes.Count;
                if (score <= bestScore) continue;
                bestScore = score;
                best = nodes;
                if (distance >= 12f && nodes.Count == 37) break;
            }
            if (best == null) return;
            Model.Nodes = best;
            Model.CenterTile = best[0].Tile;
            Model.ClusterSeed = seed;
            Model.Generated = true;
            SyncClusterBiomes();
            if (!announce) return;
            bool ja = ReviewedContent.Japanese;
            Find.LetterStack.ReceiveLetter(ja ? "《還元群の大巣域（半径3タイル）》" : "Reduction Swarm hive discovered (radius 3)",
                ja ? "地殻の奥から共鳴が響き、原初還元王が目覚めました。周囲の" + Model.TotalRemainingSatelliteTiles() +
                    "か所の巣が王の甲殻に力を送っています。キャラバンを標的の3タイル以内へ進め、外側の巣から掃討して障壁を弱めましょう。" :
                    "A pulse shakes the crust. The Overmind has awoken. " + Model.TotalRemainingSatelliteTiles() +
                    " satellite hives feed its shield. Bring a caravan within three tiles of a hive and assault it to weaken the core.",
                LetterDefOf.ThreatBig, new LookTargets(new GlobalTargetInfo(Surface(Model.CenterTile))));
        }

        private void ResetAssault()
        {
            activeAssaultTile = -1;
            activeAssaultMapId = -1;
        }

        private Map AssaultMap()
        {
            if (activeAssaultMapId < 0 || activeAssaultTile < 0) return null;
            foreach (Map map in Find.Maps)
                if (map.uniqueID == activeAssaultMapId && map.Tile == Surface(activeAssaultTile) &&
                    !map.IsPlayerHome && map.Parent != null && map.Parent.def.defName == BattlefieldDef) return map;
            return null;
        }

        private int CaravanDistance(int tile, Caravan caravan)
        {
            if (caravan == null || !caravan.Spawned || !caravan.IsPlayerControlled ||
                !caravan.Tile.Valid || caravan.Tile.Layer != world.grid.Surface) return Int32.MaxValue;
            if (caravan.Tile.tileId == tile) return 0;
            // Resolve the three-tile cutoff by actual hex steps, independent of projection distortion.
            int steps = world.grid.TraversalDistanceBetween(Surface(tile), caravan.Tile, true, Radius);
            if (steps >= 1 && steps <= Radius) return steps;
            return Math.Max(Radius + 1, Mathf.RoundToInt(world.grid.ApproxDistanceInTiles(Surface(tile), caravan.Tile)));
        }

        private bool CanEnter(int tile, Caravan caravan)
        {
            HiveTileNode node = Model.FindNode(tile);
            if (!Model.Generated || Model.BossDefeated || node == null || node.Cleared || !Land(tile) ||
                CaravanDistance(tile, caravan) > Radius || AssaultMap() != null) return false;
            PlanetTile location = Surface(tile);
            foreach (WorldObject obj in Find.WorldObjects.AllWorldObjects)
                if (obj is MapParent && obj.Tile == location) return false;
            return CaravanIncidentUtility.CanFireIncidentWhichWantsToGenerateMapAt(location);
        }

        public bool TryAssaultTile(int tile, Caravan caravan, bool ja, out string msg)
        {
            msg = ja ? "未掃討の巣から3タイル以内にキャラバンが必要です。" :
                "Bring a caravan within three tiles of an uncleared hive.";
            if (generatingMap || AssaultMap() != null)
            {
                msg = ja ? "別の大巣域戦が進行中です。" : "A hive assault is already in progress.";
                return false;
            }
            if (!CanEnter(tile, caravan))
            {
                if (Land(tile) && CaravanDistance(tile, caravan) <= Radius)
                    msg = ja ? "このタイルでは戦闘を開始できません。" : "This tile is unavailable for battle.";
                return false;
            }
            Faction swarm = RimWorld17VanillaFactionReplacementBridge.Get(SwarmDef);
            WorldObjectDef def = DefDatabase<WorldObjectDef>.GetNamedSilentFail(BattlefieldDef);
            List<string> units = Garrison(Model.FindNode(tile).Tier);
            if (swarm == null || !swarm.HostileTo(Faction.OfPlayer) || def == null || !KindsLoaded(units))
            {
                msg = ja ? "還元群の守備隊を編成できません。" : "The hive garrison is unavailable.";
                return false;
            }

            generatingMap = true;
            LongEventHandler.QueueLongEvent(delegate {
                try
                {
                    if (Current != this || !CanEnter(tile, caravan) || !swarm.HostileTo(Faction.OfPlayer) ||
                        !EnterBattle(tile, caravan, def, swarm, units))
                        Messages.Message(ja ? "戦場を確保できず、突入を中止しました。" :
                            "Assault cancelled. The battlefield is unavailable.", MessageTypeDefOf.RejectInput, false);
                }
                finally { generatingMap = false; }
            }, "GeneratingMap", false, null);
            msg = ja ? "還元群の大巣域へ突入します。" : "Entering the Reduction Swarm hive.";
            return true;
        }

        private static void AddUnits(List<string> units, string kind, int count)
        {
            for (int i = 0; i < count; i++) units.Add(kind);
        }

        private static List<string> Garrison(HiveRingTier tier)
        {
            var units = new List<string>();
            if (tier == HiveRingTier.OuterPatrol)
            {
                // 4 x 50 + 2 x 110 + 3 x 160 = 900
                AddUnits(units, "Glider", 4);
                AddUnits(units, "Ingestor", 2);
                AddUnits(units, "PressureSpitter", 3);
            }
            else if (tier == HiveRingTier.BarrierRing)
            {
                // 160 + 3 x 450 + 110 + 280 = 1900
                units.Add("MembraneShield");
                AddUnits(units, "HardenedShell", 3);
                units.Add("Carrier");
                units.Add("NodeCommander");
            }
            else
            {
                // Inner: bed (450) + 2750. Center: Overmind + 4500.
                bool center = tier == HiveRingTier.CenterBoss;
                PawnKindDef boss = DefDatabase<PawnKindDef>.GetNamedSilentFail("INH_Swarm_OvermindBoss");
                units.Add(center && boss != null && boss.race != null ? "OvermindBoss" : "GreatReductionBed");
                int count = center ? 5 : 3;
                AddUnits(units, "MembraneShield", count);
                AddUnits(units, "PressureSpitter", count);
                AddUnits(units, "NodeCommander", count);
                AddUnits(units, "HardenedShell", center ? 3 : 2);
                AddUnits(units, "Glider", center ? 3 : 1);
            }
            return units;
        }

        private static bool KindsLoaded(List<string> units)
        {
            foreach (string unit in units)
            {
                var kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("INH_Swarm_" + unit);
                if (kind == null || kind.race == null || kind.race.race == null) return false;
            }
            return true;
        }

        private void BoostFallback(Pawn bed)
        {
            // Beds produce one pawn per cycle. Match the Overmind's rate without modifying shared Defs.
            // Comp properties are rebuilt from the race on load, so reapply on the assault check too.
            CompSwarmUnitBehavior behavior = bed.TryGetComp<CompSwarmUnitBehavior>();
            if (behavior == null) return;
            int interval = Model.BossReinforcementIntervalTicks() / 2;
            if (behavior.Props.abilityIntervalTicks == interval && behavior.Props.maxSpawns == 6) return;
            behavior.Initialize(new CompProperties_SwarmUnitBehavior {
                role = "GreatReductionBed", abilityIntervalTicks = interval, maxSpawns = 6
            });
        }

        private bool Deploy(Map map, Faction swarm, List<string> units, bool center, out IntVec3 anchor)
        {
            var pawns = new List<Pawn>(units.Count);
            anchor = IntVec3.Invalid;
            TraverseParms travel = TraverseParms.For(TraverseMode.PassDoors);
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(map.Center, 45f, true))
            {
                if (!cell.InBounds(map) || !cell.Standable(map) || cell.Fogged(map) || cell.GetFirstPawn(map) != null)
                    continue;
                if (!anchor.IsValid)
                {
                    if (!map.reachability.CanReachMapEdge(cell, travel)) continue;
                    anchor = cell;
                }
                else if (!map.reachability.CanReach(cell, anchor, PathEndMode.OnCell, travel)) continue;
                Pawn pawn = SwarmSiteGroup.Spawn(map, swarm, cell, units[pawns.Count]);
                if (pawn == null) return false;
                if (center && pawns.Count == 0 && units[0] == "GreatReductionBed")
                    BoostFallback(pawn);
                pawns.Add(pawn);
                if (pawns.Count == units.Count) break;
            }
            if (pawns.Count != units.Count) return false;
            LordMaker.MakeNewLord(swarm, new LordJob_AssaultColony(swarm, false, false, false, false, false), map, pawns);
            return true;
        }

        public static void TransformMapToReductionHive(Map map, IntVec3 clearCenter, bool addTacticalRidges)
        {
            if (map == null || map.terrainGrid == null) return;
            TerrainDef hiveMem = DefDatabase<TerrainDef>.GetNamedSilentFail("INH_Terrain_HiveMembrane");
            TerrainDef hiveCrust = DefDatabase<TerrainDef>.GetNamedSilentFail("INH_Terrain_HiveMineralCrust");
            ThingDef hiveWall = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Rock_HiveCarapace");
            ThingDef hiveSpire = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Plant_HiveCrystalSpire");
            if (hiveMem == null || hiveCrust == null) return;

            int sx = map.Size.x;
            int sz = map.Size.z;
            var toReplaceRocks = new List<IntVec3>();
            var toClearPlants = new List<Thing>();

            // 1. Convert 100% of map terrain edge-to-edge + collect vanilla rocks & flora
            for (int z = 0; z < sz; z++)
            {
                for (int x = 0; x < sx; x++)
                {
                    IntVec3 cell = new IntVec3(x, 0, z);
                    TerrainDef cur = map.terrainGrid.TerrainAt(cell);
                    if (cur == null || !cur.IsWater)
                    {
                        float dx = x - clearCenter.x;
                        float dz = z - clearCenter.z;
                        float radial = Mathf.Sqrt(dx * dx * 0.78f + dz * dz);
                        float wave = Mathf.Sin(x * 0.17f + z * 0.13f) * 3.8f + Mathf.Cos(x * 0.09f - z * 0.21f) * 3.2f;
                        bool isMembrane = ((radial + wave) < 22f) || (Mathf.Sin(x * 0.11f - z * 0.14f) + Mathf.Cos(x * 0.07f + z * 0.09f) > 0.25f);
                        try { map.terrainGrid.SetTerrain(cell, isMembrane ? hiveMem : hiveCrust); } catch { }
                    }

                    List<Thing> list = cell.GetThingList(map);
                    for (int i = 0; i < list.Count; i++)
                    {
                        Thing th = list[i];
                        if (th == null || th.Destroyed) continue;
                        if (th.def != null && th.def.building != null && th.def.building.isNaturalRock && th.def != hiveWall)
                        {
                            toReplaceRocks.Add(cell);
                            break;
                        }
                        if (th is Plant && th.def != hiveSpire)
                        {
                            toClearPlants.Add(th);
                        }
                    }
                }
            }

            // 2. Replace ALL vanilla natural rock/mountain walls across the entire map with custom Reduction Carapace Walls
            if (hiveWall != null)
            {
                for (int i = 0; i < toReplaceRocks.Count; i++)
                {
                    IntVec3 cell = toReplaceRocks[i];
                    List<Thing> list = cell.GetThingList(map);
                    for (int t = list.Count - 1; t >= 0; t--)
                    {
                        Thing th = list[t];
                        if (th != null && !th.Destroyed && th.def != null && th.def.building != null && th.def.building.isNaturalRock)
                        {
                            try { th.Destroy(DestroyMode.Vanish); } catch { }
                        }
                    }
                    try
                    {
                        Thing wall = ThingMaker.MakeThing(hiveWall, null);
                        if (wall != null) GenSpawn.Spawn(wall, cell, map, Rot4.North);
                    }
                    catch { }
                }
            }

            // 3. Remove vanilla plants & trees across the entire map
            for (int i = 0; i < toClearPlants.Count; i++)
            {
                Thing pl = toClearPlants[i];
                if (pl != null && !pl.Destroyed)
                {
                    try { pl.Destroy(DestroyMode.Vanish); } catch { }
                }
            }

            // 4. Optional dramatic carapace ridges framing the combat arena (used in Boss Demo / open plains)
            if (addTacticalRidges && hiveWall != null)
            {
                int[,] clusters = new int[,] {
                    { -24,  15, 5, 3 }, { -8,  16, 6, 3 }, {  10,  15, 6, 3 }, {  26,  14, 5, 3 },
                    { -24, -15, 5, 3 }, { -8, -16, 6, 3 }, {  10, -15, 6, 3 }, {  26, -14, 5, 3 },
                    { -30,   0, 3, 7 }, {  32,  0, 3, 7 },
                    {  -4,  10, 3, 2 }, {  -4, -10, 3, 2 }, {  6,  9, 2, 2 }, {  6, -9, 2, 2 }
                };
                for (int ci = 0; ci < clusters.GetLength(0); ci++)
                {
                    int cx = clearCenter.x + clusters[ci, 0];
                    int cz = clearCenter.z + clusters[ci, 1];
                    int rx = clusters[ci, 2];
                    int rz = clusters[ci, 3];
                    for (int dz = -rz; dz <= rz; dz++)
                    {
                        for (int dx = -rx; dx <= rx; dx++)
                        {
                            float norm = (dx * dx) / (float)(rx * rx + 0.5f) + (dz * dz) / (float)(rz * rz + 0.5f);
                            if (norm > 1.0f) continue;
                            IntVec3 cell = new IntVec3(cx + dx, 0, cz + dz);
                            if (!cell.InBounds(map) || cell.GetFirstPawn(map) != null || cell.GetEdifice(map) != null) continue;
                            try
                            {
                                Thing wall = ThingMaker.MakeThing(hiveWall, null);
                                if (wall != null) GenSpawn.Spawn(wall, cell, map, Rot4.North);
                            }
                            catch { }
                        }
                    }
                }
            }

            // 5. Scatter glowing Reduction Crystal Spires across open ground (keep combat lane uncluttered)
            if (hiveSpire != null)
            {
                for (int z = 2; z < sz - 2; z += 3)
                {
                    for (int x = 2; x < sx - 2; x += 3)
                    {
                        int h = ((x * 73856093) ^ (z * 19349663)) & 255;
                        if (h > 34) continue;
                        IntVec3 cell = new IntVec3(x + (h % 2), 0, z + ((h / 2) % 2));
                        if (!cell.InBounds(map) || !cell.Standable(map) || cell.GetEdifice(map) != null || cell.GetFirstPawn(map) != null) continue;
                        if (Math.Abs(cell.x - clearCenter.x) <= 21 && Math.Abs(cell.z - clearCenter.z) <= 8) continue;
                        try
                        {
                            Plant sp = ThingMaker.MakeThing(hiveSpire, null) as Plant;
                            if (sp != null)
                            {
                                sp.Growth = 0.65f + (h % 35) * 0.01f;
                                GenSpawn.Spawn(sp, cell, map, Rot4.South);
                            }
                        }
                        catch { }
                    }
                }
            }

            if (map.mapDrawer != null) map.mapDrawer.RegenerateEverythingNow();
        }

        private bool EnterBattle(int tile, Caravan caravan, WorldObjectDef def, Faction swarm, List<string> units)
        {
            PlanetTile location = Surface(tile);
            MapParent site = WorldObjectMaker.MakeWorldObject(def) as MapParent;
            if (site == null) return false;
            site.Tile = location;
            Find.WorldObjects.Add(site);
            bool entering = false;
            try
            {
                Map map = GetOrGenerateMapUtility.GetOrGenerateMap(location, new IntVec3(150, 1, 150), null);
                if (map != null) TransformMapToReductionHive(map, map.Center, false);
                IntVec3 anchor;
                if (map == null || map.Parent != site || map.Tile != location || map.IsPlayerHome ||
                    !Deploy(map, swarm, units, tile == Model.CenterTile, out anchor) || CaravanDistance(tile, caravan) > Radius)
                    return false;

                // From here the battlefield may hold player pawns. Never discard it on a partial transfer.
                entering = true;
                activeAssaultTile = tile;
                activeAssaultMapId = map.uniqueID;
                CaravanEnterMapUtility.Enter(caravan, map, CaravanEnterMode.Edge, CaravanDropInventoryMode.DoNotDrop, true,
                    delegate(IntVec3 cell) {
                        return map.reachability.CanReach(cell, anchor, PathEndMode.OnCell, TraverseParms.For(TraverseMode.PassDoors));
                    });
                Find.TickManager.Notify_GeneratedPotentiallyHostileMap();
                CameraJumper.TryJump(new GlobalTargetInfo(anchor, map));
                return true;
            }
            finally
            {
                if (!entering && Find.WorldObjects.Contains(site))
                {
                    Map failed = site.Map;
                    if (failed != null && failed.Parent == site && !failed.IsPlayerHome)
                        Verse.Current.Game.DeinitAndRemoveMap(failed, true);
                    if (!site.HasMap && Find.WorldObjects.Contains(site)) Find.WorldObjects.Remove(site);
                }
            }
        }

        public void OnOvermindBossKilled(Map map)
        {
            if (map == null || !Model.Generated || Model.BossDefeated || activeAssaultTile != Model.CenterTile ||
                map != AssaultMap() || !Model.MarkTileCleared(Model.CenterTile, GenDate.DaysPassed)) return;
            SyncClusterBiomes();
            ResetAssault();
            IntVec3 spot = RewardCell(map);
            Drop(map, spot, "INH_Swarm_OvermindHeart", 2);
            Drop(map, spot, "INH_Swarm_BroodCore", 4);
            Drop(map, spot, "INH_Swarm_ResonanceCore", 6);
            Drop(map, spot, "INH_Swarm_RefinedAlloy", 24);
            Drop(map, spot, "Silver", 3500);
            AwardGoodwill();
            bool ja = ReviewedContent.Japanese;
            Find.LetterStack.ReceiveLetter(ja ? "原初還元王、討滅！" : "The Overmind has fallen!",
                ja ? "王を支えていた共鳴が途絶え、還元群の大巣域は崩壊しました。六か国との友好度が20上昇します。戦場でボス限定素材『原初還元心核』2個、母巣結晶胚4個、共鳴中枢核6個、精製還元合金24個、シルバー3,500を回収できます。" :
                    "The last resonance fades. The entire hive has collapsed. Each of the six nations grants +20 goodwill. Recover 2 boss-exclusive Sovereign Overmind Hearts, 4 brood cores, 6 resonance cores, 24 refined alloy and 3,500 silver from the battlefield.",
                LetterDefOf.PositiveEvent, new LookTargets(new GlobalTargetInfo(spot, map)));
        }

        private static void AwardGoodwill()
        {
            IDiplomacyPort11 exchange = RimWorld17ExchangeWorld11.Current;
            string player = PaymentBook707.Player();
            foreach (string key in Nations11.Keys)
            {
                try
                {
                    // The campaign port also mirrors native goodwill. Never credit it twice.
                    if (exchange != null && !String.IsNullOrEmpty(player) && player != key &&
                        exchange.ChangeOnce("hive-collapse-" + key, key, 20)) continue;
                    Faction faction = RimWorld17ExchangeWorld11.NationalFaction(key);
                    if (faction != null && !faction.IsPlayer)
                        faction.TryAffectGoodwillWith(Faction.OfPlayer, 20, false, false, null, null);
                }
                catch (Exception ex) { Log.Warning("[Inheritance] Hive goodwill " + key + ": " + ex.Message); }
            }
        }

        private static IntVec3 RewardCell(Map map)
        {
            TraverseParms travel = TraverseParms.For(TraverseMode.PassDoors);
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(map.Center, 45f, true))
                if (cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map) &&
                    map.reachability.CanReachMapEdge(cell, travel)) return cell;
            foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned) return colonist.Position;
            return map.Center;
        }

        private static void Drop(Map map, IntVec3 spot, string name, int count)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
            if (def == null || def.stackLimit <= 0)
            {
                Log.Warning("[Inheritance] Missing hive reward " + name);
                return;
            }
            while (count > 0)
            {
                Thing item = ThingMaker.MakeThing(def);
                int amount = Math.Min(count, def.stackLimit);
                item.stackCount = amount;
                if (!GenPlace.TryPlaceThing(item, spot, map, ThingPlaceMode.Near))
                    DropPodUtility.DropThingsNear(spot, map, new List<Thing> { item }, 110, false, false, true, false);
                count -= amount;
            }
        }

        private string ShieldText()
        {
            return Mathf.RoundToInt(Model.BossDamageReductionRatio() * 100f) + "%";
        }

        private static string TierName(HiveRingTier tier, bool ja)
        {
            switch (tier)
            {
                case HiveRingTier.OuterPatrol: return ja ? "外3・外周哨戒域" : "R3 Outer patrol";
                case HiveRingTier.BarrierRing: return ja ? "中2・障壁環" : "R2 Barrier ring";
                case HiveRingTier.InnerGuard: return ja ? "内1・近衛域" : "R1 Inner guard";
                default: return ja ? "王・核　原初還元王" : "R0 Overmind core";
            }
        }

        private string Details(HiveTileNode node, bool ja)
        {
            return TierName(node.Tier, ja) + "  #" + node.Tile +
                (ja ? "\n推奨襲撃ポイント " : "\nRecommended raid points ") + node.GarrisonPower +
                (ja ? "\n周辺の巣 " : "\nSatellites left ") + Model.TotalRemainingSatelliteTiles() +
                (ja ? "　王の障壁 " : "   Shield ") + ShieldText();
        }

        private void OpenMenu(HiveTileNode node, bool ja)
        {
            Caravan nearest = null;
            int distance = Int32.MaxValue;
            foreach (Caravan caravan in Find.WorldObjects.Caravans)
            {
                int steps = CaravanDistance(node.Tile, caravan);
                if (steps >= distance) continue;
                nearest = caravan;
                distance = steps;
            }

            var options = new List<FloatMenuOption>();
            options.Add(new FloatMenuOption(Details(node, ja), null));
            string info = nearest == null ? (ja ? "キャラバンなし" : "No player caravan") :
                nearest.Label + "  " + (distance > Radius ? (ja ? "約" : "~") : "") +
                distance + (ja ? "タイル" : " tiles");
            options.Add(new FloatMenuOption(info, null));
            Map active = AssaultMap();
            if (active != null)
            {
                options.Add(new FloatMenuOption(ja ? "進行中の戦場を表示" : "View active assault",
                    delegate { CameraJumper.TryJump(new GlobalTargetInfo(active.Center, active)); }));
            }
            else if (nearest != null && distance <= Radius)
            {
                options.Add(new FloatMenuOption(ja ? "大巣域タイルへ突入・掃討する" : "Assault Hive Tile", delegate {
                    string msg;
                    bool ok = TryAssaultTile(node.Tile, nearest, ja, out msg);
                    Messages.Message(msg, ok ? MessageTypeDefOf.NeutralEvent : MessageTypeDefOf.RejectInput, false);
                }));
            }
            else options.Add(new FloatMenuOption(ja ? "突入には3タイル以内まで接近してください" :
                "Move within 3 tiles to assault", null));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void SyncClusterBiomes()
        {
            if (world == null || world.grid == null || world.grid.Surface == null || !Model.Generated) return;
            BiomeDef hiveBiome = DefDatabase<BiomeDef>.GetNamedSilentFail(HiveBiomeDefName);
            if (hiveBiome == null) { biomesSynced = true; return; }
            BiomeDef fallback = DefDatabase<BiomeDef>.GetNamedSilentFail("TemperateForest");
            var surface = world.grid.Surface;
            bool changed = false;
            foreach (HiveTileNode node in Model.Nodes)
            {
                if (node.Tile < 0 || node.Tile >= surface.TilesCount) continue;
                Tile tile = surface[node.Tile];
                if (tile == null) continue;
                if (!node.Cleared && !Model.BossDefeated)
                {
                    if (String.IsNullOrEmpty(node.OriginalBiome) && tile.PrimaryBiome != null &&
                        tile.PrimaryBiome.defName != HiveBiomeDefName)
                    {
                        node.OriginalBiome = tile.PrimaryBiome.defName;
                    }
                    if (tile.PrimaryBiome != hiveBiome)
                    {
                        tile.PrimaryBiome = hiveBiome;
                        changed = true;
                    }
                }
                else if (tile.PrimaryBiome == hiveBiome)
                {
                    BiomeDef orig = String.IsNullOrEmpty(node.OriginalBiome) ? fallback
                        : (DefDatabase<BiomeDef>.GetNamedSilentFail(node.OriginalBiome) ?? fallback);
                    if (orig != null)
                    {
                        tile.PrimaryBiome = orig;
                        changed = true;
                    }
                }
            }
            biomesSynced = true;
            if (changed && world.renderer != null)
            {
                world.renderer.SetDirty<WorldDrawLayer_Terrain>(surface);
                world.renderer.SetDirty<WorldDrawLayer_Hills>(surface);
            }
        }

        private static Texture2D coreIconTex;
        private static Texture2D innerNodeTex;
        private static Texture2D midNodeTex;
        private static Texture2D outerNodeTex;
        private static bool iconsLoaded;

        private static void EnsureIcons()
        {
            if (iconsLoaded) return;
            iconsLoaded = true;
            coreIconTex = ContentFinder<Texture2D>.Get("Inheritance/UI/INH_HiveCore_WorldIcon", false);
            innerNodeTex = ContentFinder<Texture2D>.Get("Inheritance/UI/INH_HiveNode_Inner", false);
            midNodeTex = ContentFinder<Texture2D>.Get("Inheritance/UI/INH_HiveNode_Mid", false);
            outerNodeTex = ContentFinder<Texture2D>.Get("Inheritance/UI/INH_HiveNode_Outer", false);
        }

        private readonly List<Vector2> positions = new List<Vector2>(37);
        private readonly List<HiveTileNode> visible = new List<HiveTileNode>(37);

        private static void DrawSleekHeader(Rect rect, string bossLabel, string shieldLabel, float ratio, bool hovered)
        {
            // Dark obsidian translucent glass card with crisp hairline accent and integrated slim shield bar
            Color bg = hovered ? new Color(0.11f, 0.14f, 0.21f, 0.94f) : new Color(0.06f, 0.08f, 0.12f, 0.88f);
            Color border = hovered ? new Color(0.98f, 0.45f, 0.72f, 0.95f) : new Color(0.36f, 0.85f, 0.90f, 0.72f);
            Widgets.DrawBoxSolid(rect, bg);
            GUI.color = border;
            Widgets.DrawBox(rect, 1);
            GUI.color = new Color(0.95f, 0.25f, 0.56f, 0.92f);
            Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, 2f), GUI.color);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = new Color(0.96f, 0.97f, 1f, 1f);
            Widgets.Label(new Rect(rect.x + 10f, rect.y + 4f, rect.width * 0.56f, 20f), bossLabel);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = new Color(0.55f, 0.96f, 0.98f, 1f);
            Widgets.Label(new Rect(rect.x + rect.width * 0.45f, rect.y + 4f, rect.width * 0.55f - 10f, 20f), shieldLabel);

            // Slim integrated shield gauge
            Rect barBg = new Rect(rect.x + 10f, rect.yMax - 9f, rect.width - 20f, 4f);
            Widgets.DrawBoxSolid(barBg, new Color(0.16f, 0.20f, 0.28f, 0.95f));
            float fillW = Mathf.Clamp01(ratio / 0.65f) * barBg.width;
            if (fillW > 1f)
            {
                Widgets.DrawBoxSolid(new Rect(barBg.x, barBg.y, fillW, barBg.height),
                    Color.Lerp(new Color(0.32f, 0.92f, 0.92f, 0.95f), new Color(0.96f, 0.24f, 0.54f, 0.98f), Mathf.Clamp01(ratio / 0.65f)));
            }
            GUI.color = Color.white;
        }

        public override void WorldComponentOnGUI()
        {
            if (!WorldRendererUtility.WorldRendered || !Model.Generated || Model.BossDefeated ||
                PlanetLayer.Selected != world.grid.Surface || Find.WorldObjects == null ||
                Find.UIRoot.screenshotMode.FiltersCurrentEvent) return;
            if (!biomesSynced) SyncClusterBiomes();
            EnsureIcons();
            bool ja = ReviewedContent.Japanese;
            visible.Clear();
            positions.Clear();
            float top = UI.screenHeight;
            foreach (HiveTileNode node in Model.Nodes)
            {
                if (node.Cleared || node.Tile < 0 || node.Tile >= world.grid.Surface.TilesCount) continue;
                Vector3 pos = world.grid.GetTileCenter(Surface(node.Tile));
                if (WorldRendererUtility.HiddenBehindTerrainNow(pos)) continue;
                Vector2 at = GenWorldUI.WorldToUIPosition(pos);
                if (at.x < 0f || at.y < 0f || at.x > UI.screenWidth || at.y > UI.screenHeight) continue;
                visible.Add(node);
                positions.Add(at);
                top = Mathf.Min(top, at.y);
            }
            if (visible.Count == 0) return;

            TextAnchor anchor = Text.Anchor;
            GameFont font = Text.Font;
            Color color = GUI.color;
            try
            {
                for (int i = visible.Count - 1; i >= 0; i--)
                {
                    HiveTileNode node = visible[i];
                    int ring = node.RingDistance;
                    Vector2 at = positions[i];
                    float spacingSquared = 72f * 72f;
                    for (int j = 0; j < positions.Count; j++)
                        if (i != j) spacingSquared = Mathf.Min(spacingSquared, (at - positions[j]).sqrMagnitude);
                    float spacing = Mathf.Sqrt(spacingSquared);

                    float iconSize;
                    Texture2D tex;
                    if (ring == 0)
                    {
                        iconSize = Mathf.Clamp(spacing * 0.95f, 26f, 46f);
                        tex = coreIconTex;
                    }
                    else if (ring == 1)
                    {
                        iconSize = Mathf.Clamp(spacing * 0.42f, 10f, 22f);
                        tex = innerNodeTex;
                    }
                    else if (ring == 2)
                    {
                        iconSize = Mathf.Clamp(spacing * 0.34f, 8f, 17f);
                        tex = midNodeTex;
                    }
                    else
                    {
                        iconSize = Mathf.Clamp(spacing * 0.26f, 6f, 13f);
                        tex = outerNodeTex;
                    }

                    Rect rect = new Rect(at.x - iconSize * 0.5f, at.y - iconSize * 0.5f, iconSize, iconSize);
                    bool hover = Mouse.IsOver(rect);
                    if (Event.current.type == EventType.Repaint)
                    {
                        if (tex != null)
                        {
                            Rect drawRect = hover ? rect.ExpandedBy(ring == 0 ? 4f : 2.5f) : rect;
                            GUI.color = hover ? Color.white : (ring == 0 ? Color.white : new Color(1f, 1f, 1f, 0.90f));
                            GUI.DrawTexture(drawRect, tex);
                            GUI.color = Color.white;
                        }
                        else
                        {
                            Widgets.DrawBoxSolid(rect, ring == 0 ? new Color(0.95f, 0.22f, 0.52f, 0.95f) : new Color(0.35f, 0.85f, 0.90f, 0.85f));
                        }
                    }
                    Interact(rect, node, ja);

                    if (ring != 0) continue;
                    // Single sleek floating status pill cleanly positioned above the cluster
                    float pillW = 192f;
                    float pillH = 36f;
                    Rect pill = new Rect(Mathf.Clamp(at.x - pillW * 0.5f, 6f, UI.screenWidth - pillW - 6f),
                        Mathf.Max(6f, top - pillH - 14f), pillW, pillH);
                    if (Event.current.type == EventType.Repaint)
                    {
                        DrawSleekHeader(pill,
                            ja ? "原初還元王" : "Overmind",
                            (ja ? "障壁 " : "Shield ") + ShieldText(),
                            Model.BossDamageReductionRatio(),
                            Mouse.IsOver(pill));
                    }
                    Interact(pill, node, ja);
                }
            }
            finally
            {
                Text.Anchor = anchor;
                Text.Font = font;
                GUI.color = color;
            }
        }

        private void Interact(Rect rect, HiveTileNode node, bool ja)
        {
            if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, Details(node, ja));
            // Keep the hive visible while placing route waypoints, but let the planner take clicks.
            if (Find.WorldRoutePlanner.Active || Find.WorldTargeter.IsTargeting) return;
            if (Widgets.ButtonInvisible(rect)) OpenMenu(node, ja);
        }
    }
}
