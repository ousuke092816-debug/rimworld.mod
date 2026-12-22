using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Inheritance.World
{
    public sealed class WorldObject_AncientInheritanceVault : MapParent
    {
        public string vaultCultureId = "starmound";
        public bool layoutGenerated;
        public bool vaultCleared;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref vaultCultureId, "vaultCultureId", "starmound");
            Scribe_Values.Look(ref layoutGenerated, "layoutGenerated", false);
            Scribe_Values.Look(ref vaultCleared, "vaultCleared", false);
        }

        internal static string CultureName(string id, bool ja)
        {
            int index = Nations11.Index(id);
            if (index < 0) return ja ? "不明" : "Unknown";
            return ja ? Nations11.Names[index] : Nations11.Pascal(index);
        }

        public override string GetInspectString()
        {
            bool ja = ReviewedContent.Japanese;
            string origin = CultureName(vaultCultureId, ja);
            string info = ja ? "起源文化　" + origin : "Origin culture  " + origin;
            info += vaultCleared ? (ja ? "\n開封済み。撤収後に遺跡は崩壊します。" :
                "\nUnsealed. The vault will collapse after you leave.") :
                (ja ? "\n封印中。守備隊と自動砲台に警戒してください。" :
                "\nSealed. Beware of guards and automated turrets.");
            string existing = base.GetInspectString();
            return String.IsNullOrEmpty(existing) ? info : existing.TrimEnd() + "\n" + info;
        }

        protected override bool UseGenericEnterMapFloatMenuOption { get { return false; } }

        // RimWorld 1.7.5041 dispatches caravan orders through GetFloatMenuOptions.
        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Caravan caravan)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(caravan)) yield return option;
            foreach (FloatMenuOption option in GetCaravanFloatMenuOptions(caravan)) yield return option;
        }

        public IEnumerable<FloatMenuOption> GetCaravanFloatMenuOptions(Caravan caravan)
        {
            return CaravanArrivalActionUtility.GetFloatMenuOptions<CaravanArrivalAction_EnterAncientVault>(
                delegate { return CanEnter(caravan); },
                delegate { return new CaravanArrivalAction_EnterAncientVault(this); },
                CaravanArrivalAction_EnterAncientVault.EnterLabel, caravan, Tile, this);
        }

        internal bool CanEnter(Caravan caravan)
        {
            return Spawned && (!vaultCleared || HasMap) && caravan != null && caravan.Spawned &&
                caravan.IsPlayerControlled && caravan.Tile.Layer == Tile.Layer;
        }

        public override bool ShouldRemoveMapNow(out bool alsoRemoveWorldObject)
        {
            // PawnsInFaction includes carried and contained pawns as well as spawned ones.
            alsoRemoveWorldObject = vaultCleared && HasMap &&
                Map.mapPawns.PawnsInFaction(Faction.OfPlayer).Count == 0 && !Map.mapPawns.AnyPawnBlockingMapRemoval;
            return alsoRemoveWorldObject;
        }

        public override void Notify_MyMapRemoved(Map map)
        {
            base.Notify_MyMapRemoved(map);
            // If an uncleared site survives map removal, its next visit needs a new layout.
            if (!vaultCleared) layoutGenerated = false;
        }
    }

    public sealed class CaravanArrivalAction_EnterAncientVault : CaravanArrivalAction
    {
        private WorldObject_AncientInheritanceVault vault;

        public CaravanArrivalAction_EnterAncientVault() { }
        public CaravanArrivalAction_EnterAncientVault(WorldObject_AncientInheritanceVault vault)
        {
            this.vault = vault;
        }

        internal static string EnterLabel
        {
            get { return ReviewedContent.Japanese ? "古代《継承庫》へ突入する" : "Enter Ancient Inheritance Vault"; }
        }

        public override string Label { get { return EnterLabel; } }
        public override string ReportString
        {
            get { return ReviewedContent.Japanese ? "古代《継承庫》へ移動中" : "Traveling to the Ancient Inheritance Vault"; }
        }

        public override FloatMenuAcceptanceReport StillValid(Caravan caravan, PlanetTile destinationTile)
        {
            FloatMenuAcceptanceReport report = base.StillValid(caravan, destinationTile);
            if (!report.Accepted) return report;
            return vault != null && vault.Tile == destinationTile && vault.CanEnter(caravan);
        }

        public override void Arrived(Caravan caravan)
        {
            RimWorld17AncientVaultComponent.EnterVault(caravan, vault);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref vault, "vault");
        }
    }

    public sealed class CompProperties_VaultLootCache : CompProperties
    {
        public CompProperties_VaultLootCache() { compClass = typeof(CompVaultLootCache); }
    }

    public sealed class CompVaultLootCache : ThingComp
    {
        private bool Guarded()
        {
            foreach (Thing thing in GenRadial.RadialDistinctThingsAround(parent.Position, parent.Map, 12f, true))
            {
                Pawn pawn = thing as Pawn;
                if (pawn != null && !pawn.Dead && !pawn.Downed && pawn.HostileTo(Faction.OfPlayer)) return true;
                Building_TurretGun turret = thing as Building_TurretGun;
                if (turret != null && turret.Active && turret.HostileTo(Faction.OfPlayer)) return true;
            }
            return false;
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (!parent.Spawned || !(parent.Map.Parent is WorldObject_AncientInheritanceVault)) yield break;
            bool ja = ReviewedContent.Japanese;
            var open = new Command_Action
            {
                defaultLabel = ja ? "封印宝物庫を開封する" : "Unseal Vault Reliquary",
                defaultDesc = ja ? "半径12マス以内の守備隊と砲台を無力化し、宝物を取り出します。" :
                    "Neutralize guards and turrets within 12 cells to recover the treasure.",
                icon = parent.def.uiIcon,
                action = Unseal
            };
            if (Guarded()) open.Disable(ja ? "近くに守備隊または砲台がいます。" : "Hostile defenders are nearby.");
            yield return open;
        }

        private void Unseal()
        {
            if (!parent.Spawned || Guarded()) return;
            Map map = parent.Map;
            IntVec3 pos = parent.Position;
            var vault = map.Parent as WorldObject_AncientInheritanceVault;
            if (vault == null) return;
            // Consume the chest before rolling loot. Vanish never triggers the combat reward.
            parent.Destroy(DestroyMode.Vanish);
            DropVaultTreasure(map, pos, vault.vaultCultureId);
        }

        public override void PostDestroy(DestroyMode mode, Map previousMap)
        {
            base.PostDestroy(mode, previousMap);
            if (previousMap == null || (mode != DestroyMode.KillFinalize && mode != DestroyMode.KillFinalizeLeavingsOnly))
                return;
            var vault = previousMap.Parent as WorldObject_AncientInheritanceVault;
            if (vault != null) DropVaultTreasure(previousMap, parent.Position, vault.vaultCultureId);
        }

        public static void DropVaultTreasure(Map map, IntVec3 pos, string cultureId)
        {
            if (map == null || !pos.InBounds(map)) return;
            Drop(map, pos, ThingDefOf.Silver, Rand.RangeInclusive(450, 900));
            Drop(map, pos, DefDatabase<ThingDef>.GetNamed("INH_Swarm_RefinedAlloy"), Rand.RangeInclusive(15, 30));
            Drop(map, pos, DefDatabase<ThingDef>.GetNamed("INH_Swarm_CrystalShard"), Rand.RangeInclusive(20, 40));

            var relics = new List<ThingDef>();
            var local = new List<ThingDef>();
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (!def.defName.StartsWith("INH_Heirloom_", StringComparison.Ordinal) &&
                    !def.defName.StartsWith("INH_WepT3_", StringComparison.Ordinal)) continue;
                relics.Add(def);
                if (!String.IsNullOrEmpty(cultureId) && def.defName.IndexOf("_" + cultureId,
                    StringComparison.OrdinalIgnoreCase) >= 0) local.Add(def);
            }
            if (relics.Count > 0) Drop(map, pos, (local.Count > 0 ? local : relics).RandomElement(), 1);
            if (Rand.Chance(0.25f)) Drop(map, pos, DefDatabase<ThingDef>.GetNamed("INH_Swarm_OvermindHeart"), 1);
            if (ModsConfig.BiotechActive) DropGenepacks(map, pos);

            // All three caches pay out independently. Only the first breaks the vault seal.
            var vault = map.Parent as WorldObject_AncientInheritanceVault;
            if (vault == null || vault.vaultCleared) return;
            vault.vaultCleared = true;
            bool ja = ReviewedContent.Japanese;
            string origin = WorldObject_AncientInheritanceVault.CultureName(cultureId, ja);
            Find.LetterStack.ReceiveLetter(ja ? "《継承庫》の封印を解いた！" : "Inheritance Vault unsealed!",
                ja ? origin + "の宝物が再び光を浴びました。遺跡は最後の仲間が去ると崩壊します。残る宝物庫も調べてから撤収しましょう。" :
                "The treasures of " + origin + " see daylight again. Search the remaining reliquaries and collect the spoils before the last of your party leaves.",
                LetterDefOf.PositiveEvent, new LookTargets(new GlobalTargetInfo(pos, map)));
            Action<int> cleared = RimWorld17AncientVaultComponent.OnVaultCleared;
            if (cleared != null) cleared(vault.Tile.tileId);
        }

        private static void DropGenepacks(Map map, IntVec3 pos)
        {
            var pool = new List<GeneDef>();
            foreach (GeneDef gene in DefDatabase<GeneDef>.AllDefsListForReading)
                if (gene.canGenerateInGeneSet && gene.defName.StartsWith("INH_Gene_", StringComparison.Ordinal))
                    pool.Add(gene);
            if (pool.Count == 0) return;
            int count = Rand.RangeInclusive(1, 2);
            for (int i = 0; i < count; i++)
            {
                GeneDef first = pool.RandomElement();
                var genes = new List<GeneDef> { first };
                if (Rand.Bool)
                {
                    var compatible = pool.FindAll(delegate(GeneDef gene) { return gene != first && !first.ConflictsWith(gene); });
                    if (compatible.Count > 0) genes.Add(compatible.RandomElement());
                }
                Genepack pack = (Genepack)ThingMaker.MakeThing(ThingDefOf.Genepack);
                pack.Initialize(genes);
                Place(map, pos, pack);
            }
        }

        private static void Drop(Map map, IntVec3 pos, ThingDef def, int count)
        {
            if (def == null || def.stackLimit < 1) return;
            while (count > 0)
            {
                Thing item = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
                item.stackCount = Math.Min(count, def.stackLimit);
                count -= item.stackCount;
                Place(map, pos, item);
            }
        }

        private static void Place(Map map, IntVec3 pos, Thing item)
        {
            if (!GenPlace.TryPlaceThing(item, pos, map, ThingPlaceMode.Near))
                DropPodUtility.DropThingsNear(pos, map, new List<Thing> { item }, 110, false, false, true, false);
        }
    }

    public sealed class RimWorld17AncientVaultComponent : WorldComponent
    {
        private const string VaultDef = "INH_WorldObject_AncientVault";
        private const string ChestDef = "INH_Building_AncientVaultChest";
        public static Action<int> OnVaultCleared;

        // Other systems can bind this delegate without retaining a previous save's WorldComponent.
        public static readonly Func<int, int> RegisterSpawnHook = delegate(int originTile)
        {
            RimWorld17AncientVaultComponent component = Current;
            return component == null ? -1 : component.SpawnVaultSiteNear(originTile);
        };

        public RimWorld17AncientVaultComponent(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17AncientVaultComponent Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17AncientVaultComponent>(); }
        }

        private static int ActiveVaults()
        {
            int count = 0;
            foreach (MapParent site in Find.WorldObjects.MapParents)
            {
                var vault = site as WorldObject_AncientInheritanceVault;
                if (vault != null && !vault.vaultCleared) count++;
            }
            return count;
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            if (Find.TickManager.TicksGame % 1500 != 0 || Find.WorldObjects == null) return;
            // Keep the third slot available for a requested expedition.
            for (int count = ActiveVaults(); count < 2; count++)
            {
                Map home = Find.AnyPlayerHomeMap;
                int origin = home != null && home.Tile.Layer == world.grid.Surface ? home.Tile.tileId : -1;
                if (SpawnVaultSiteNear(origin) < 0) break;
            }
        }

        private HashSet<int> ReservedTiles()
        {
            // TileFinder runs its own flood fill. Precompute the exclusion rings so its
            // validator never starts a nested traversal on the same planet layer.
            var reserved = new HashSet<int>();
            var queue = new List<PlanetTile>();
            foreach (MapParent site in Find.WorldObjects.MapParents)
                if (site is WorldObject_AncientInheritanceVault && site.Tile.Layer == world.grid.Surface &&
                    reserved.Add(site.Tile.tileId)) queue.Add(site.Tile);

            var neighbors = new List<PlanetTile>(6);
            int next = 0;
            for (int ring = 1; ring < 8; ring++)
            {
                int end = queue.Count;
                while (next < end)
                {
                    neighbors.Clear();
                    world.grid.Surface.GetTileNeighbors(queue[next++], neighbors);
                    foreach (PlanetTile tile in neighbors)
                        if (reserved.Add(tile.tileId)) queue.Add(tile);
                }
            }

            // Campaign cities and hive nodes may not have native MapParents yet.
            var live = RimWorld17LiveCampaignController.Current;
            if (live != null)
                foreach (string key in Nations11.Keys)
                    for (int rank = 1; rank <= 4; rank++)
                    {
                        int tile;
                        if (live.TryGetCityTile(key + "-" + rank, out tile)) reserved.Add(tile);
                    }
            var hive = RimWorld17SwarmHiveClusterComponent.Current;
            if (hive != null && !hive.Model.BossDefeated)
                foreach (HiveTileNode node in hive.Model.Nodes)
                    if (!node.Cleared) reserved.Add(node.Tile);
            return reserved;
        }

        public int SpawnVaultSiteNear(int originTile)
        {
            if (world.grid == null || world.grid.Surface == null || Find.WorldObjects == null || ActiveVaults() >= 3)
                return -1;
            WorldObjectDef def = DefDatabase<WorldObjectDef>.GetNamedSilentFail(VaultDef);
            int count = world.grid.Surface.TilesCount;
            if (def == null || count == 0) return -1;
            HashSet<int> reserved = ReservedTiles();
            Predicate<PlanetTile> valid = delegate(PlanetTile tile)
            {
                if (!tile.Valid || tile.Layer != world.grid.Surface || reserved.Contains(tile.tileId)) return false;
                Tile land = world.grid.Surface[tile.tileId];
                return land != null && !land.WaterCovered && land.PrimaryBiome != null && land.PrimaryBiome.implemented &&
                    !land.PrimaryBiome.impassable && land.hilliness != Hilliness.Impassable && world.pathGrid.Passable(tile) &&
                    !Find.WorldObjects.AnySettlementAt(tile) && !Find.WorldObjects.AnyMapParentAt(tile);
            };

            PlanetTile target = PlanetTile.Invalid;
            if (originTile >= 0 && originTile < count)
                TileFinder.TryFindPassableTileWithTraversalDistance(new PlanetTile(originTile, 0), 6, 28, out target, valid);
            for (int i = 0; !target.Valid && i < 512; i++)
            {
                PlanetTile candidate = new PlanetTile(Rand.Range(0, count), 0);
                if (valid(candidate)) target = candidate;
            }
            if (!target.Valid) return -1;
            var vault = WorldObjectMaker.MakeWorldObject(def) as WorldObject_AncientInheritanceVault;
            if (vault == null) return -1;
            vault.Tile = target;
            vault.vaultCultureId = Nations11.Keys.RandomElement();
            Find.WorldObjects.Add(vault);
            return target.tileId;
        }

        public static void EnterVault(Caravan caravan, WorldObject_AncientInheritanceVault vault)
        {
            if (vault == null || !vault.CanEnter(caravan) || caravan.Tile != vault.Tile) return;
            if (vault.HasMap)
            {
                EnterMap(caravan, vault);
                return;
            }
            LongEventHandler.QueueLongEvent(delegate
            {
                if (vault.CanEnter(caravan) && caravan.Tile == vault.Tile && Find.WorldObjects.Contains(vault))
                    EnterMap(caravan, vault);
            }, "GeneratingMap", false, null);
        }

        private static void EnterMap(Caravan caravan, WorldObject_AncientInheritanceVault vault)
        {
            bool ja = ReviewedContent.Japanese;
            bool fresh = !vault.HasMap;
            Map map = GetOrGenerateMapUtility.GetOrGenerateMap(vault.Tile, new IntVec3(120, 1, 120), null);
            if (map == null || map.IsPlayerHome || map.Parent != vault || map.Tile != vault.Tile) return;
            if (!vault.layoutGenerated)
            {
                if (map.mapPawns.PawnsInFaction(Faction.OfPlayer).Count != 0) return;
                try
                {
                    if (!BuildComplex(map, vault.vaultCultureId))
                    {
                        Messages.Message(ja ? "継承庫を生成できませんでした。" : "The vault could not be generated.",
                            MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    vault.layoutGenerated = true;
                }
                finally
                {
                    // A failed build can be retried. Never remove a map after transfer starts.
                    if (fresh && !vault.layoutGenerated && map.mapPawns.PawnsInFaction(Faction.OfPlayer).Count == 0)
                        Verse.Current.Game.DeinitAndRemoveMap(map, true);
                }
            }

            TraverseParms travel = TraverseParms.For(TraverseMode.PassDoors);
            CaravanEnterMapUtility.Enter(caravan, map, CaravanEnterMode.Edge, CaravanDropInventoryMode.DoNotDrop, true,
                delegate(IntVec3 cell) { return map.reachability.CanReach(cell, map.Center, PathEndMode.OnCell, travel); });
            Find.TickManager.Notify_GeneratedPotentiallyHostileMap();
            var center = new GlobalTargetInfo(map.Center, map);
            CameraJumper.TryJump(center);
            if (!fresh) return;
            string origin = WorldObject_AncientInheritanceVault.CultureName(vault.vaultCultureId, ja);
            Find.LetterStack.ReceiveLetter(ja ? "古代《継承庫》" : "Ancient Inheritance Vault",
                ja ? "崩れた城壁の奥で、" + origin + "の灯がひとつずつともります。中庭では砲台が旋回し、守備隊が動き始めました。奥の聖室に三つの封印宝物庫があります。" :
                "Beyond the broken walls, the lamps of " + origin + " flicker to life. Turrets turn and sentries stir in the courtyard. Three sealed reliquaries lie in the inner sanctum.",
                LetterDefOf.ThreatBig, new LookTargets(center));
        }

        private static bool BuildComplex(Map map, string cultureId)
        {
            ThingDef chest = DefDatabase<ThingDef>.GetNamedSilentFail(ChestDef);
            if (chest == null || !chest.HasComp<CompVaultLootCache>()) return false;
            Faction faction = HostileFaction("INH_Faction_MixedBandits") ?? HostileFaction("Pirate") ??
                HostileFaction("Mechanoid");
            if (faction == null) return false;
            int index = Nations11.Index(cultureId);
            string culture = Nations11.Pascal(index < 0 ? 0 : index);
            ThingDef wall = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Rock_HiveCarapace") ?? ThingDefOf.Wall;
            TerrainDef crust = DefDatabase<TerrainDef>.GetNamedSilentFail("INH_Terrain_HiveMineralCrust") ??
                TerrainDefOf.PavedTile;
            ThingDef spire = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Plant_HiveCrystalSpire");
            ThingDef lamp = VaultLamp(culture);
            ThingDef turret = VaultTurret(culture);
            IntVec3 center = map.Center;
            bool northSouth = Rand.Bool;
            int breach = Rand.Bool ? 1 : 3;
            CellRect arena = new CellRect(center.x - 18, center.z - 18, 36, 36);
            foreach (IntVec3 cell in arena) map.roofGrid.SetRoof(cell, null);
            foreach (IntVec3 cell in arena)
            {
                // Doubled coordinates put the axis between cells for exact even-sided squares.
                int x = Math.Abs(2 * (cell.x - center.x) + 1);
                int z = Math.Abs(2 * (cell.z - center.z) + 1);
                int radius = Math.Max(x, z);
                int band = (int)Math.Sqrt(x * x + z * z) % 8;
                ClearCell(map, cell, crust);
                if (band < 2 || Math.Min(x, z) == 1) map.terrainGrid.SetTerrain(cell, TerrainDefOf.MetalTile);
                else if (band < 5) map.terrainGrid.SetTerrain(cell, TerrainDefOf.PavedTile);
                bool outer = radius == 27 && Math.Min(x, z) > breach;
                bool inner = radius == 11 && (northSouth ? x : z) > 1;
                if (outer || inner)
                {
                    Thing block = Spawn(map, cell, wall, null);
                    if (outer) block.HitPoints = Rand.RangeInclusive(block.MaxHitPoints / 3, block.MaxHitPoints);
                }
            }

            // Keep the central approach open regardless of the sanctum's orientation.
            for (int i = -1; i <= 1; i++)
            {
                int across = i * 3;
                int along = i == 0 ? 3 : -2;
                Spawn(map, center + (northSouth ? new IntVec3(across, 0, along) : new IntVec3(along, 0, across)),
                    chest, null);
            }
            for (int quadrant = 0; quadrant < 4; quadrant++)
            {
                int dx = (quadrant & 1) == 0 ? -1 : 1;
                int dz = (quadrant & 2) == 0 ? -1 : 1;
                Spawn(map, Corner(center, dx, dz, 4), lamp, null);
                if (spire != null)
                {
                    AddSpire(map, Corner(center, dx, dz, 3), spire, crust);
                    AddSpire(map, Corner(center, dx, dz, 13), spire, crust);
                }
                int distance = Rand.RangeInclusive(9, 11);
                IntVec3 gunCell = Corner(center, dx, dz, distance);
                if (turret.HasComp<CompPowerTrader>())
                {
                    ThingDef power = DefDatabase<ThingDef>.GetNamedSilentFail("VanometricPowerCell");
                    if (power != null) Spawn(map, gunCell + new IntVec3(dx, 0, 0), power, faction);
                }
                Spawn(map, gunCell, turret, faction);
            }

            // Mountain and river maps can enclose the entire complex. Open an approach
            // only when the generated map provides no walkable way in.
            TraverseParms travel = TraverseParms.For(TraverseMode.PassDoors);
            if (!map.reachability.CanReachMapEdge(center, travel))
            {
                for (int z = arena.minZ - 1; z >= 0; z--)
                    for (int x = center.x - 1; x <= center.x; x++)
                    {
                        IntVec3 cell = new IntVec3(x, 0, z);
                        map.roofGrid.SetRoof(cell, null);
                        ClearCell(map, cell, crust);
                    }
                if (!map.reachability.CanReachMapEdge(center, travel)) return false;
            }
            return DeployGuards(map, faction);
        }

        private static IntVec3 Corner(IntVec3 center, int dx, int dz, int radius)
        {
            return center + new IntVec3(dx < 0 ? -radius : radius - 1, 0, dz < 0 ? -radius : radius - 1);
        }

        private static void ClearCell(Map map, IntVec3 cell, TerrainDef crust)
        {
            // Despawning multi-cell ruins can change several lists at once.
            foreach (Thing thing in cell.GetThingList(map).ToArray())
            {
                if (!thing.Spawned || !thing.def.destroyable) continue;
                if (thing is Building || thing is Plant || thing is Filth || thing.def.category == ThingCategory.Item)
                    thing.Destroy(DestroyMode.Vanish);
            }
            map.terrainGrid.SetTerrain(cell, crust);
            if (cell.Fogged(map)) map.fogGrid.Unfog(cell);
        }

        private static Thing Spawn(Map map, IntVec3 cell, ThingDef def, Faction faction)
        {
            Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
            if (faction != null) thing.SetFactionDirect(faction);
            return GenSpawn.Spawn(thing, cell, map, Rot4.North);
        }

        private static void AddSpire(Map map, IntVec3 cell, ThingDef spire, TerrainDef crust)
        {
            map.terrainGrid.SetTerrain(cell, crust);
            Plant plant = (Plant)ThingMaker.MakeThing(spire);
            plant.Growth = Rand.Range(0.75f, 1f);
            GenSpawn.Spawn(plant, cell, map, Rot4.South);
        }

        private static ThingDef VaultLamp(string culture)
        {
            string suffix = culture == "Irontree" ? "Lantern" : culture == "Whitecrown" ? "Hearth" : "Lamp";
            ThingDef lamp = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Lamp_" + culture) ??
                DefDatabase<ThingDef>.GetNamedSilentFail("INH_Arch_" + culture + suffix);
            return lamp != null && !lamp.HasComp<CompPowerTrader>() ? lamp : ThingDefOf.TorchLamp;
        }

        private static ThingDef VaultTurret(string culture)
        {
            // The existing Irontree and Whitecrown guns are self-contained, including their first barrel.
            ThingDef turret = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Turret_" + culture);
            if (turret != null) return turret;
            string autonomous = culture == "Whitecrown" ? "Whitecrown" : "Irontree";
            return DefDatabase<ThingDef>.GetNamedSilentFail("INH_Arch_" + autonomous + "Turret") ??
                ThingDefOf.Turret_MiniTurret;
        }

        private static Faction HostileFaction(string name)
        {
            Faction faction = RimWorld17VanillaFactionReplacementBridge.Get(name);
            return faction != null && !faction.defeated && faction.HostileTo(Faction.OfPlayer) ? faction : null;
        }

        private static bool DeployGuards(Map map, Faction faction)
        {
            // One faction for guns and guards prevents the garrison fighting itself.
            PawnKindDef heavy = DefDatabase<PawnKindDef>.GetNamedSilentFail("INH_Bandit_Heavy");
            PawnKindDef gunner = DefDatabase<PawnKindDef>.GetNamedSilentFail("INH_Bandit_Gunner");
            bool useSwarm = !faction.def.humanlikeFaction || heavy == null || gunner == null;
            string[] swarm = { "HardenedShell", "PressureSpitter", "Glider" };
            int count = Rand.RangeInclusive(6, 10);
            var guards = new List<Pawn>(count);
            for (int i = 0; i < count; i++)
            {
                IntVec3 cell;
                if (!CellFinder.TryFindRandomCellNear(map.Center, map, 12, delegate(IntVec3 c)
                {
                    int radius = Math.Max(Math.Abs(c.x - map.Center.x), Math.Abs(c.z - map.Center.z));
                    return radius >= 7 && c.Standable(map) && c.GetFirstPawn(map) == null && c.GetEdifice(map) == null;
                }, out cell)) return false;
                Pawn pawn;
                if (useSwarm)
                {
                    pawn = SwarmSiteGroup.Spawn(map, faction, cell, swarm.RandomElement());
                    if (pawn == null) return false;
                }
                else
                {
                    PawnKindDef kind = i % 3 == 0 ? heavy : gunner;
                    pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, faction,
                        PawnGenerationContext.NonPlayer, map.Tile));
                    if (pawn == null) return false;
                    GenSpawn.Spawn(pawn, cell, map, Rot4.Random);
                }
                guards.Add(pawn);
            }
            LordMaker.MakeNewLord(faction, new LordJob_DefendPoint(map.Center), map, guards);
            return true;
        }
    }
}
