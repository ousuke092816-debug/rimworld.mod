using System;
using System.Collections.Generic;
using System.Globalization;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Partition = Inheritance.World.RimWorld17SeedTerritoryPartitioner;

namespace Inheritance.World
{
    public sealed class WorldGenStep_InheritanceSphereTerritories : WorldGenStep
    {
        public override int SeedPart { get { return 17504111; } }

        public override void GenerateFresh(string seed, PlanetLayer layer)
        {
            RimWorld.Planet.World world = Find.World;
            if (world == null || layer != world.grid.Surface || Scribe.mode != LoadSaveMode.Inactive) return;
            world.GetComponent<RimWorld17LiveCampaignController>().GenerateSeedTerritories(seed);
        }

        // The base implementation forwards GenerateWithoutWorldData to GenerateFresh.
        public override void GenerateWithoutWorldData(string seed, PlanetLayer layer) { }
        public override void GenerateFromScribe(string seed, PlanetLayer layer) { }
    }

    public sealed partial class RimWorld17LiveCampaignController
    {
        private bool seededLayout;
        private bool hasLocalSettlements;
        internal bool HasLocalSettlements { get { return hasLocalSettlements; } }
        private int[] seedOwners;
        private int[,] seedCities;

        internal bool HasSeedLayout { get { return seededLayout; } }
        internal static bool FreshLayoutReady
        {
            get { return Current != null && Current.HasSeedLayout; }
        }

        // Missing on all older v9 saves. Never infer a new layout from a partial city list.
        private void ExposeSeedLayout()
        {
            Scribe_Values.Look(ref hasLocalSettlements, "inhLocalSettlements11D", false);
            Scribe_Values.Look(ref seededLayout, "inhSeedTerritories11A", false);
        }

        private Partition.Cell[] ReadSurfaceCells()
        {
            var surface = world.grid.Surface;
            Partition.Cell[] cells = new Partition.Cell[surface.TilesCount];
            foreach (WorldObject o in Find.WorldObjects.AllWorldObjects)
            {
                int i = o.Tile.tileId;
                if (i >= 0 && i < cells.Length && o.Tile == new PlanetTile(i, 0)) cells[i].Reserved = true;
            }
            List<PlanetTile> neighbors = new List<PlanetTile>(8);
            for (int i = 0; i < cells.Length; i++)
            {
                SurfaceTile t = surface[i];
                neighbors.Clear();
                surface.GetTileNeighbors(new PlanetTile(i, 0), neighbors);
                Partition.Cell cell = cells[i];
                cell.Neighbors = new int[neighbors.Count];
                for (int j = 0; j < neighbors.Count; j++)
                {
                    int id = neighbors[j].tileId;
                    cell.Neighbors[j] = id;
                    if (surface[id].WaterCovered) cell.Coast = true;
                }
                cell.Land = IsBuildableLandTile(i) && t.PrimaryBiome.allowRoads &&
                    t.PrimaryBiome.defName != "IceSheet" && t.PrimaryBiome.defName != "SeaIce";
                if (cell.Land)
                {
                    Vector3 v = surface.GetTileCenter(i).normalized;
                    cell.X = v.x;
                    cell.Y = v.y;
                    cell.Z = v.z;
                    string biome = t.PrimaryBiome.defName;
                    cell.Cold = t.temperature < 4f || biome == "Tundra";
                    cell.Mountain = t.hilliness == Hilliness.Mountainous || t.hilliness == Hilliness.LargeHills;
                    cell.Forest = biome == "TemperateForest" || biome == "BorealForest" || biome == "TropicalRainforest"
                        || biome == "TemperateSwamp" || biome == "TropicalSwamp";
                    cell.Dry = t.rainfall < 500f || biome == "Desert" || biome == "ExtremeDesert" || biome == "AridShrubland";
                    cell.Hills = cell.Mountain || t.hilliness == Hilliness.SmallHills;
                    cell.Flat = t.hilliness == Hilliness.Flat;
                    cell.Plateau = t.elevation >= 900f;
                    cell.Temperate = t.temperature >= 7f && t.temperature <= 21f;
                    cell.Warm = t.temperature >= 15f;
                    cell.Grass = biome == "Grassland" || biome == "Savanna" ||
                        (!cell.Forest && !cell.Cold && !cell.Mountain && t.rainfall >= 350f && t.rainfall < 1100f);
                }
                cells[i] = cell;
            }
            return cells;
        }

        // Ice can belong to the adjoining nation but must never connect two
        // settlement networks. Grow only from existing borders, after routing.
        private void ClaimIce(Partition.Cell[] cells, Partition.Plan plan)
        {
            var frontier = new Queue<int>();
            int[] size = new int[6];
            for (int i = 0; i < cells.Length; i++)
            {
                int owner = plan.Owner[i];
                if (owner < 0) continue;
                size[owner]++;
                foreach (int j in cells[i].Neighbors)
                    if (!cells[j].Land && IsBuildableLandTile(j)) { frontier.Enqueue(i); break; }
            }
            int limit = plan.Claimed * 11 / 60;
            while (frontier.Count > 0)
            {
                int tile = frontier.Dequeue(), owner = plan.Owner[tile];
                foreach (int next in cells[tile].Neighbors)
                {
                    if (size[owner] >= limit) break;
                    if (plan.Owner[next] >= 0 || cells[next].Land || !IsBuildableLandTile(next)) continue;
                    plan.Owner[next] = owner;
                    size[owner]++;
                    frontier.Enqueue(next);
                }
            }
        }

        internal void GenerateSeedTerritories(string seed)
        {
            if (seededLayout || cityLayoutEstablished) return;
            foreach (WorldObject obj in Find.WorldObjects.AllWorldObjects)
                if (obj.def != null && obj.def.defName.StartsWith("INH_City_", StringComparison.Ordinal))
                    throw new InvalidOperationException("Existing city objects prevent fresh placement");

            WorldObjectDef[,] defs = new WorldObjectDef[6, 4];
            FactionDef[] providers = new FactionDef[6];
            Faction[] nations = new Faction[6];
            for (int n = 0; n < 6; n++)
            {
                providers[n] = DefDatabase<FactionDef>.GetNamed("INH_Faction_" + PascalNames[n]);
                if (providers[n] == null) throw new InvalidOperationException("Nation definition missing");
                for (int t = 0; t < 4; t++)
                {
                    string name = "INH_City_" + PascalNames[n] + "_Tier" + (t + 1).ToString(CultureInfo.InvariantCulture);
                    WorldObjectDef def = DefDatabase<WorldObjectDef>.GetNamed(name);
                    if (def == null || !typeof(Settlement).IsAssignableFrom(def.worldObjectClass))
                        throw new InvalidOperationException("Invalid settlement definition " + name);
                    defs[n, t] = def;
                }
            }
            for (int n = 0; n < 6; n++)
            {
                nations[n] = EnsureFactionExists(providers[n]);
                if (nations[n] == null) throw new InvalidOperationException("Nation missing " + CultureKeys[n]);
            }
            // Factions can seed generic towns before this step. Replace only the six
            // providers' unvisited surface placeholders, never other factions or sites.
            List<Settlement> placeholders = new List<Settlement>();
            foreach (WorldObject obj in Find.WorldObjects.AllWorldObjects)
            {
                Settlement town = obj as Settlement;
                if (town != null && !town.HasMap && town.Tile.Valid && town.Tile.Layer == world.grid.Surface &&
                    town.def == world.grid.Surface.Def.SettlementWorldObjectDef && Array.IndexOf(nations, town.Faction) >= 0)
                    placeholders.Add(town);
            }
            var cells = ReadSurfaceCells();
            Partition.Plan plan = Partition.Partition(cells, seed, world.info.planetCoverage);
            if (plan.Claimed * 10 < plan.LandCount * 9)
                Log.Warning("[Inheritance-World] Seed coverage below 90%: " + plan.Claimed + "/" + plan.LandCount);
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            List<Settlement> batch = new List<Settlement>(132);
            for (int n = 0; n < 6; n++)
                for (int t = 0; t < 4; t++)
                {
                    int id = plan.City[n, t];
                    if (!IsFreeBuildableTile(id)) throw new InvalidOperationException("Site unavailable " + id);
                    Settlement city = (Settlement)WorldObjectMaker.MakeWorldObject(defs[n, t]);
                    city.Tile = new PlanetTile(id, 0);
                    city.SetFaction(nations[n]);
                    var profile = RimWorld17CityDistrictLoreTable.Get(CultureKeys[n] + "-" + (t+1));
                    city.Name = ja ? SeedCityName(n, t) : profile.NameEn;
                    batch.Add(city);
                }

            var regional = DefDatabase<WorldObjectDef>.GetNamed("INH_Regional");
            var frontier = DefDatabase<WorldObjectDef>.GetNamed("INH_Frontier");
            for (int n = 0; n < 6; n++)
                for (int slot = 0; slot < plan.Local.GetLength(1); slot++)
                {
                    int id = plan.Local[n, slot];
                    if (id < 0) continue;
                    if (plan.Owner[id] != n || !IsFreeBuildableTile(id))
                        throw new InvalidOperationException("Local site unavailable " + id);
                    Settlement town = (Settlement)WorldObjectMaker.MakeWorldObject(slot < plan.RegionalCount ? regional : frontier);
                    town.Tile = new PlanetTile(id, 0);
                    town.SetFaction(nations[n]);
                    town.Name = LocalNames.Name(n, slot, seed, ja);
                    batch.Add(town);
                }

            try
            {
                foreach (Settlement city in batch) Find.WorldObjects.Add(city);
                Dictionary<string, int> index = ReadCityIndex();
                if (index.Count != 24) throw new InvalidOperationException("Incomplete planet city index");
                for (int n = 0; n < 6; n++)
                    for (int t = 0; t < 4; t++)
                        if (index[CultureKeys[n] + "-" + (t + 1).ToString(CultureInfo.InvariantCulture)] != plan.City[n, t])
                            throw new InvalidOperationException("Planet city tile mismatch");
                foreach (Settlement town in placeholders) Find.WorldObjects.Remove(town);
                cityTileCache = index;
            }
            catch
            {
                foreach (Settlement city in batch)
                    if (Find.WorldObjects.AllWorldObjects.Contains(city)) Find.WorldObjects.Remove(city);
                foreach (Settlement town in placeholders)
                    if (!Find.WorldObjects.Contains(town)) Find.WorldObjects.Add(town);
                throw;
            }
            new NationalRoads(world.grid, cells, plan).Build();
            ClaimIce(cells, plan);
            hasLocalSettlements = batch.Count > 24;
            seedOwners = plan.Owner;
            seedCities = plan.City;
            seededLayout = cityLayoutEstablished = planetCitiesSynced = true;
            syncedCityCount = 24;
            PublishSeedOverlay();
            Log.Message("[Inheritance-World] 6 nations, " + batch.Count + " settlements, nonpolar territory " + plan.Claimed + "/" + plan.LandCount);
        }

        private static string SeedCityName(int n, int tierIndex)
        {
            return tierIndex == 3 ? WorldPlanner.CapitalNames[n] : tierIndex == 2 ? WorldPlanner.CityNames[n]
                : tierIndex == 1 ? WorldPlanner.TownNames[n] : WorldPlanner.VillageNames[n];
        }

        internal WorldState BuildSeedState(List<TerrainRecord> terrain, long tick)
        {
            if (!seededLayout || seedOwners == null || seedCities == null)
                throw new InvalidOperationException("Missing seed layout");
            WorldState state = new WorldState { mode = "six-nations", seed = world.info.seedString,
                startTick = tick, stage = WorldGenerationStage.Planned, totalSurfaceTiles = seedOwners.Length, terrain = terrain };
            foreach (TerrainRecord tile in terrain) tile.region = seedOwners[tile.tile];
            state.terrainFingerprint = WorldPlanner.TerrainFingerprint(seedOwners.Length, terrain);
            for (int n = 0; n < 6; n++)
            {
                string key = CultureKeys[n];
                NationPlan nation = new NationPlan { culture = key, name = WorldPlanner.NationNames[n],
                    centerTile = seedCities[n, 3], generationKey = "p03:v1:nation:" + key };
                state.nations.Add(nation);
                for (int t = 0; t < 4; t++)
                    state.cities.Add(new CityPlan { culture = key, level = t + 1, tile = seedCities[n, t],
                        name = SeedCityName(n, t), lastIncomeTick = tick, initialNationKey = nation.generationKey,
                        generationKey = "p03:v1:city:" + key + ":l" + (t + 1).ToString(CultureInfo.InvariantCulture) });
            }
            state.planFingerprint = WorldPlanner.PlanFingerprint(state);
            return state;
        }

        // Rehydrate from the verified v9 payload. Live occupation never moves a founding city.
        internal void RestoreSeedLayout(WorldState state)
        {
            int[] owners = new int[state.totalSurfaceTiles];
            for (int i = 0; i < owners.Length; i++) owners[i] = -1;
            foreach (TerrainRecord tile in state.terrain) owners[tile.tile] = tile.region;
            int[,] cities = new int[6, 4];
            foreach (CityPlan city in state.cities) cities[Array.IndexOf(CultureKeys, city.culture), city.level - 1] = city.tile;
            seedOwners = owners;
            seedCities = cities;
            cityLayoutEstablished = true;
            PublishSeedOverlay();
        }

        public int SeedNationAt(int surfaceTile)
        {
            return seedOwners == null || surfaceTile < 0 || surfaceTile >= seedOwners.Length ? -1 : seedOwners[surfaceTile];
        }

        private void PublishSeedOverlay()
        {
            var overlay = world.GetComponent<RimWorld17WorldTerritoryOverlay>();
            if (overlay == null || seedOwners == null) return;
            overlay.SetTerritoryData((int[])seedOwners.Clone(), (int[])seedOwners.Clone(), new byte[seedOwners.Length]);
        }
    }
}
