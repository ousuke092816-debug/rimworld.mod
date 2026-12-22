using System;
using System.Collections;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Icons = Inheritance.World.RimWorld17CityRankIconResolver;

namespace Inheritance.World
{
    public enum WorldTerritoryOverlayMode { Off, TintAndBorders, Light, Borders }
    public enum RegionalSafetyLevel { Neutral, SafeHinterland, AlertZone, WarZone, SwarmInfested }

    public sealed partial class RimWorld17WorldTerritoryOverlay : WorldComponent
    {
        private static readonly Color32[] Palette = {
            new Color32(37,99,235,255), new Color32(22,163,74,255), new Color32(234,88,12,255),
            new Color32(234,179,8,255), new Color32(6,182,212,255), new Color32(147,51,234,255),
            new Color32(225,29,72,255)
        };

        public static Color32 TerritoryColor(int nation, bool border, bool light)
        {
            Color32 c = Palette[nation];
            c.a = (byte)(border ? 225 : light ? 28 : 55);
            return c;
        }

        private WorldTerritoryOverlayMode mode = WorldTerritoryOverlayMode.TintAndBorders;
        private bool pressure;
        private byte[] safety;
        private int[] baseline;
        private RimWorld17DynamicTerritoryPainter painter;
        private readonly List<PlanetTile> adjacent = new List<PlanetTile>(8);
        private readonly List<int> delegated = new List<int>();
        private readonly Dictionary<int, TerritorySite> cities = new Dictionary<int, TerritorySite>();
        private readonly Dictionary<int, Settlement> settlements = new Dictionary<int, Settlement>();
        internal readonly int[] Labels = { -1,-1,-1,-1,-1,-1,-1 };
        private float nextCheck;
        private int settlementCount, mapCount;
        private readonly List<Settlement> majorSites = new List<Settlement>(24);
        private readonly List<int> pendingDelegated = new List<int>();
        private bool sitesDirty = true;
        internal void InvalidateSites() { sitesDirty = true; }
        private int threat;
        // Stage 11B may supply affiliation, Tier 5 and a local pressure field.
        public static Func<int, int> PlayerOwner;
        public static Func<Map, int> PlayerTier;
        public static Func<int, bool> LocalPressure;
        public static Action<int[]> PoliticalMapChanged;

        public RimWorld17WorldTerritoryOverlay(RimWorld.Planet.World world) : base(world) { }
        public static RimWorld17WorldTerritoryOverlay Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17WorldTerritoryOverlay>(); }
        }
        public int TerritoryTileCount { get { return painter == null ? 0 : painter.OwnedCount; } }
        private WorldTerritoryOverlayMode lastStyle = WorldTerritoryOverlayMode.TintAndBorders;

        public WorldTerritoryOverlayMode ToggleTerritoryColor()
        {
            Mode = mode == WorldTerritoryOverlayMode.Off ? lastStyle : WorldTerritoryOverlayMode.Off;
            return mode;
        }

        public void NextTerritoryStyle()
        {
            if (mode == WorldTerritoryOverlayMode.Off) return;
            Mode = mode == WorldTerritoryOverlayMode.Borders ? WorldTerritoryOverlayMode.TintAndBorders :
                (WorldTerritoryOverlayMode)((int)mode + 1);
        }

        public WorldTerritoryOverlayMode Mode
        {
            get { return mode; }
            set { if (mode != value) { mode = value; if (value != WorldTerritoryOverlayMode.Off) lastStyle = value; MarkDirty(); } }
        }
        public bool Pressure
        {
            get { return pressure; }
            set { if (pressure != value) { pressure = value; MarkDirty(); } }
        }
        public WorldTerritoryOverlayMode CycleMode()
        {
            Mode = (WorldTerritoryOverlayMode)(((int)Mode + 1) % 4);
            return Mode;
        }
        public static string ModeLabel(WorldTerritoryOverlayMode m, bool ja)
        {
            if (m == WorldTerritoryOverlayMode.TintAndBorders) return ja ? "くっきり塗り" : "Vivid borders and tint";
            if (m == WorldTerritoryOverlayMode.Light) return ja ? "薄塗り" : "Light tint and borders";
            if (m == WorldTerritoryOverlayMode.Borders) return ja ? "国境線のみ" : "Borders only";
            return "OFF";
        }

        public void SetTerritoryData(int[] cultureByTile, int[] politicalByTile, byte[] safetyByTile)
        {
            var surface = world.grid.Surface;
            int count = surface.TilesCount;
            if ((politicalByTile != null && politicalByTile.Length != count) ||
                (cultureByTile != null && cultureByTile.Length != count) ||
                (safetyByTile != null && safetyByTile.Length != count)) throw new ArgumentException("Surface size");
            // The legacy producer's political map includes an already occupied Voronoi cell.
            // With live governance, restore from the founding map and apply current claims only once.
            var runtime = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            bool live = runtime != null && runtime.IsEnabled && runtime.Campaign != null && runtime.Campaign.World != null;
            int[] partition = live && cultureByTile != null ? cultureByTile : politicalByTile;
            if (partition == null) partition = cultureByTile;
            int[] initial = new int[count];
            for (int i = 0; i < count; i++)
            {
                Tile t = surface[i];
                int owner = partition == null ? -1 : partition[i];
                initial[i] = t == null || t.WaterCovered || t.PrimaryBiome == null ||
                    t.PrimaryBiome.impassable || !t.PrimaryBiome.canBuildBase || t.hilliness == Hilliness.Impassable ? -2 : owner;
            }
            painter = new RimWorld17DynamicTerritoryPainter(initial, Neighbors, OnRepainted);
            baseline = initial;
            safety = safetyByTile == null ? new byte[count] : (byte[])safetyByTile.Clone();
            RefreshSites();
        }

        private void Neighbors(int id, List<int> output)
        {
            adjacent.Clear();
            world.grid.Surface.GetTileNeighbors(new PlanetTile(id, 0), adjacent);
            foreach (PlanetTile tile in adjacent) output.Add(tile.tileId);
        }

        public int OwnerAt(int id) { return painter == null ? -2 : painter.OwnerAt(id); }

        private void OnRepainted()
        {
            MarkDirty();
            int[] current = new int[baseline.Length];
            for (int i = 0; i < current.Length; i++)
                current[i] = Math.Max(-1, OwnerAt(i));
            RimWorld17TerritoryGovernanceAndIndependenceController.SetPoliticalMap(current);
            if (PoliticalMapChanged != null) PoliticalMapChanged(current);
        }

        public void MarkDirty()
        {
            if (world.renderer != null && world.grid != null && world.grid.Surface != null)
                world.renderer.SetDirty<WorldDrawLayer_InheritanceTerritory>(world.grid.Surface);
        }

        internal bool TrySite(int tile, out TerritorySite site) { return cities.TryGetValue(tile, out site); }

        private bool Allowed(int t) { return t >= 0 && t < baseline.Length && baseline[t] != -2; }
        private int PlayerAt(int tile)
        {
            int owner = PlayerOwner == null ? RimWorld17TerritoryGovernanceAndIndependenceController.ClaimOwner() : PlayerOwner(tile);
            return owner >= 0 && owner <= 6 ? owner : -1;
        }

        // Both views read the same live owner and displayed rank, even with the world map closed.
        internal static bool TryNationSite(Settlement city, InheritanceCampaignFacade camp, bool dense,
            out TerritorySite site, out string id)
        {
            int t = city.Tile.tileId, n, tier;
            id = null;
            site = default(TerritorySite);
            if (Icons.TryLocal(city, out n, out tier))
                site = new TerritorySite(t, n, (CityRank)(tier - 1), tier, false);
            else if (Icons.TryCity(city.def.defName, out n, out tier))
            {
                id = Icons.Nations[n].ToLowerInvariant() + "-" + tier;
                bool occupied = camp != null && camp.World != null &&
                    camp.World.GetCityGovernanceStatus(id, camp.CurrentTick) == CityGovernanceStatus.Occupied;
                int owner = n;
                if (occupied)
                {
                    string key = camp.World.GetCityController(id, camp.CurrentTick);
                    for (int i = 0; i < 7; i++)
                        if (String.Equals(Icons.Nations[i], key, StringComparison.OrdinalIgnoreCase)) owner = i;
                    if (key == "player" || key == "player-settlers") owner = 6;
                }
                // The original capital stays a capital. Economic growth never creates a second crown.
                int rankTier = tier;
                if (tier < 4 && camp != null && camp.World != null)
                    rankTier = Math.Max(1, Math.Min(3, camp.World.GetCityEffectiveLevel(id, camp.CurrentTick)));
                // Founding level remains the stable lore key. Rank changes still reflect live governance.
                if (dense && rankTier == tier && tier < 4) rankTier = 3;
                site = new TerritorySite(t, owner, (CityRank)(rankTier - 1), rankTier, occupied && owner != n);
            }
            else return false;
            return true;
        }

        public void RefreshSites()
        {
            if (painter == null) return;
            var host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            var camp = host == null || !host.IsEnabled ? null : host.Campaign;
            int oldThreat = threat;
            threat = camp == null || camp.World == null || camp.World.Threat == null ? 0 : camp.World.Threat.ThreatPoints;
            var tiers = RimWorld17PlayerCityTierController.TryGetCurrent();
            bool dense = world.GetComponent<RimWorld17LiveCampaignController>().HasLocalSettlements;
            sitesDirty = false;
            majorSites.Clear();
            settlementCount = Find.WorldObjects == null ? -1 : Find.WorldObjects.Settlements.Count;
            mapCount = Find.Maps.Count;
            cities.Clear();
            settlements.Clear();
            if (Find.WorldObjects != null)
            foreach (WorldObject obj in Find.WorldObjects.Settlements)
            {
                Settlement city = obj as Settlement;
                if (city == null || city.def == null || !city.Tile.Valid) continue;
                int t = city.Tile.tileId;
                if (!Allowed(t) || city.Tile != new PlanetTile(t, 0)) continue;
                TerritorySite site;
                string cityId;
                if (TryNationSite(city, camp, dense, out site, out cityId)) cities[t] = site;
                else if (city.HasMap && city.Map.IsPlayerHome)
                {
                    var record = tiers == null ? null : tiers.FindRecordByMapId(city.Map.uniqueID);
                    int tier = PlayerTier != null ? PlayerTier(city.Map) : record == null ? 1 : record.CurrentTier;
                    cities[t] = new TerritorySite(t, Math.Max(0, PlayerAt(t)), CityRank.Player, Math.Max(1, Math.Min(5, tier)), false);
                }
                else continue;
                if (cityId != null) majorSites.Add(city);
                settlements[t] = city;
            }
            delegated.Clear();
            var collect = RimWorld17TerritoryBridge.CollectDelegatedTiles;
            if (collect != null) collect(delegated);
            foreach (int t in delegated)
                if (Allowed(t) && !cities.ContainsKey(t))
                    cities[t] = new TerritorySite(t, Math.Max(0, PlayerAt(t)), CityRank.Delegated, 1, false);
            var active = new List<TerritorySite>();
            foreach (TerritorySite s in cities.Values)
                if (s.Rank < CityRank.Delegated || PlayerAt(s.Tile) >= 0) active.Add(s);
            if (!painter.Repaint(active) && Pressure && (oldThreat >= 60) != (threat >= 60)) MarkDirty();
        }

        public override void WorldComponentUpdate()
        {
            if (Scribe.mode != LoadSaveMode.Inactive || painter == null || !WorldRendererUtility.WorldSelected || Time.realtimeSinceStartup < nextCheck) return;
            nextCheck = Time.realtimeSinceStartup + 0.5f;
            // Only the 24 founding cities have timed governance changes. Local
            // settlements are static between changes to the settlement list.
            if (!sitesDirty && Find.WorldObjects != null && settlementCount == Find.WorldObjects.Settlements.Count &&
                mapCount == Find.Maps.Count && !DynamicSitesChanged()) return;
            RefreshSites();
        }

        private bool DynamicSitesChanged()
        {
            var host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            var camp = host == null || !host.IsEnabled ? null : host.Campaign;
            int points = camp == null || camp.World == null || camp.World.Threat == null ? 0 : camp.World.Threat.ThreatPoints;
            if (Pressure && (points >= 60) != (threat >= 60)) return true;
            pendingDelegated.Clear();
            var collect = RimWorld17TerritoryBridge.CollectDelegatedTiles;
            if (collect != null) collect(pendingDelegated);
            if (pendingDelegated.Count != delegated.Count) return true;
            for (int i = 0; i < delegated.Count; i++) if (pendingDelegated[i] != delegated[i]) return true;
            bool dense = world.GetComponent<RimWorld17LiveCampaignController>().HasLocalSettlements;
            foreach (var city in majorSites)
            {
                TerritorySite before, after;
                string id;
                if (!city.Spawned || !cities.TryGetValue(city.Tile.tileId, out before) ||
                    !TryNationSite(city, camp, dense, out after, out id) || before.Owner != after.Owner ||
                    before.Occupied != after.Occupied || before.Tier != after.Tier) return true;
            }
            return false;
        }

        internal bool UnderPressure(int tile, bool border)
        {
            if (!pressure || !Allowed(tile)) return false;
            if (LocalPressure != null) return LocalPressure(tile);
            return safety[tile] == (byte)RegionalSafetyLevel.SwarmInfested || (border && threat >= 60);
        }
    }

    [StaticConstructorOnStartup]
    public sealed class WorldDrawLayer_InheritanceTerritory : WorldDrawLayer
    {
        private static readonly Material[] materials = new Material[23];
        private static Material Ink(int index)
        {
            if (materials[index] != null) return materials[index];
            // 0..6 vivid, 7..13 national stripe, 14 pressure, 15 keyline, 16..22 light.
            bool tint = index < 7 || index >= 16;
            Color32 color = index == 14 ? new Color32(192,60,209,98) :
                index == 15 ? new Color32(12,16,27,244) :
                RimWorld17WorldTerritoryOverlay.TerritoryColor(index >= 16 ? index - 16 : index % 7, !tint, index >= 16);
            // Bake RGBA in the sampled texel. No dependence on mesh COLOR or a shader tint property.
            Texture2D tex = SolidColorMaterials.NewSolidColorTexture((Color)color);
            Shader shader = ShaderDatabase.WorldOverlayTransparent;
            if (shader == null) shader = ShaderDatabase.Transparent;
            materials[index] = MaterialPool.MatFrom(tex, shader, Color.white,
                WorldMaterials.WorldObjectRenderQueue - (tint ? 3 : index == 14 ? 2 : 1));
            return materials[index];
        }

        private static void Add(LayerSubMesh mesh, Vector3 v)
        {
            mesh.verts.Add(v);
            mesh.uvs.Add(new Vector3(0.5f,0.5f,0f));
        }

        private void Fill(int ink, List<Vector3> verts, float lift)
        {
            LayerSubMesh m = GetSubMesh(Ink(ink));
            int start = m.verts.Count;
            for (int i = 0; i < verts.Count; i++) Add(m, verts[i] * lift);
            for (int i = 2; i < verts.Count; i++)
            {
                m.tris.Add(start);
                m.tris.Add(start + i);
                m.tris.Add(start + i - 1);
            }
        }

        private void Border(int owner, Vector3 center, List<Vector3> verts, int mask)
        {
            // Each nation owns its inward half of an international border, without z-fighting.
            for (int i = 0; i < verts.Count; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                Vector3 a = verts[i], b = verts[(i + 1) % verts.Count];
                Stripe(15, a, b, center, 0f, 0.075f);
                Stripe(owner + 7, a, b, center, 0.075f, 0.37f);
                Stripe(15, a, b, center, 0.37f, 0.43f);
            }
        }

        private void Stripe(int ink, Vector3 a, Vector3 b, Vector3 center, float outer, float inner)
        {
            LayerSubMesh m = GetSubMesh(Ink(ink));
            int k = m.verts.Count;
            Add(m, Vector3.Lerp(a, center, outer) * 1.002f);
            Add(m, Vector3.Lerp(b, center, outer) * 1.002f);
            Add(m, Vector3.Lerp(b, center, inner) * 1.002f);
            Add(m, Vector3.Lerp(a, center, inner) * 1.002f);
            m.tris.Add(k); m.tris.Add(k+2); m.tris.Add(k+1);
            m.tris.Add(k); m.tris.Add(k+3); m.tris.Add(k+2);
        }

        public override IEnumerable Regenerate()
        {
            foreach (object step in base.Regenerate()) yield return step;
            var overlay = RimWorld17WorldTerritoryOverlay.Current;
            if (overlay == null || planetLayer != Find.World.grid.Surface) yield break;
            for (int n = 0; n < 7; n++) overlay.Labels[n] = -1;
            bool borders = overlay.Mode != WorldTerritoryOverlayMode.Off;
            if (!borders) yield break;
            var verts = new List<Vector3>(8);
            var other = new List<Vector3>(8);
            var neighbors = new List<PlanetTile>(8);
            var sums = new Vector3[7];
            var best = new float[7];
            for (int id = 0; id < planetLayer.TilesCount; id++)
            {
                int owner = overlay.OwnerAt(id);
                if (owner < 0 && !overlay.UnderPressure(id, false)) continue;
                verts.Clear();
                planetLayer.GetTileVertices(id, verts);
                if (verts.Count < 3) continue;
                Vector3 center = planetLayer.GetTileCenter(id);
                int mask = 0;
                if (owner >= 0)
                {
                    neighbors.Clear();
                    planetLayer.GetTileNeighbors(new PlanetTile(id, 0), neighbors);
                    bool rim = neighbors.Count != verts.Count;
                    foreach (PlanetTile p in neighbors)
                        if (overlay.OwnerAt(p.tileId) != owner) { rim = true; break; }
                    if (rim)
                    {
                        mask = (1 << verts.Count) - 1;
                        foreach (PlanetTile p in neighbors)
                        {
                            if (overlay.OwnerAt(p.tileId) != owner) continue;
                            other.Clear();
                            planetLayer.GetTileVertices(p.tileId, other);
                            mask = RimWorld17DynamicTerritoryPainter.RemoveInterior(mask, verts, other);
                        }
                    }
                    if (borders)
                    {
                        sums[owner] += center.normalized;
                        if (overlay.Mode == WorldTerritoryOverlayMode.TintAndBorders) Fill(owner, verts, 1.001f);
                        else if (overlay.Mode == WorldTerritoryOverlayMode.Light) Fill(owner + 16, verts, 1.001f);
                        if (mask != 0) Border(owner, center, verts, mask);
                    }
                }
                if (overlay.UnderPressure(id, mask != 0)) Fill(14, verts, 1.0015f);
            }
            if (borders)
            for (int id = 0; id < planetLayer.TilesCount; id++)
            {
                int n = overlay.OwnerAt(id);
                if (n < 0) continue;
                float score = Vector3.Dot(sums[n], planetLayer.GetTileCenter(id).normalized);
                if (overlay.Labels[n] < 0 || score > best[n]) { best[n] = score; overlay.Labels[n] = id; }
            }
            FinalizeMesh(MeshParts.All);
        }
    }
}