using System;
using System.Globalization;
#if !VISUALS_TEST
using RimWorld.Planet;
using UnityEngine;
using Verse;
#endif

namespace Inheritance.World
{
#if !VISUALS_TEST
    [StaticConstructorOnStartup]
#endif
    public static class RimWorld17CityRankIconResolver
    {
        internal static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Independent" };
        internal static readonly string[] Japanese = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標", "独立領" };
        private static readonly string[] Labels = { "辺境拠点", "地方都市", "主要都市", "首都", "委任拠点", "開拓地", "集落", "町", "都市", "継承都市" };
        private static readonly string[] English = { "Frontier", "Regional city", "Major city", "Capital", "Delegated outpost", "Homestead", "Village", "Town", "City", "Inheritance city" };

        public static string Path(CityRank rank, int tier)
        {
            if (rank < CityRank.Frontier || rank > CityRank.Player || tier < 1 || tier > 5)
                throw new ArgumentOutOfRangeException("rank");
            return "World/Inheritance/CityIcon_" + (rank == CityRank.Player ?
                "PlayerTier" + tier.ToString(CultureInfo.InvariantCulture) : rank.ToString());
        }

        public static string Label(CityRank rank, int tier, bool ja)
        {
            int i = rank == CityRank.Player ? 4 + tier : (int)rank;
            return ja ? Labels[i] : English[i];
        }

        public static bool TryCity(string def, out int nation, out int tier)
        {
            nation = -1;
            tier = 0;
            if (String.IsNullOrEmpty(def) || !def.StartsWith("INH_City_", StringComparison.Ordinal)) return false;
            int suffix = def.Length - 6;
            if (suffix <= 9 || String.CompareOrdinal(def, suffix, "_Tier", 0, 5) != 0) return false;
            int n = Array.IndexOf(Nations, def.Substring(9, suffix - 9));
            int t = def[def.Length - 1] - '0';
            if (n < 0 || n >= 6 || t < 1 || t > 4) return false;
            nation = n;
            tier = t;
            return true;
        }

#if !VISUALS_TEST
        internal static bool TryLocal(Settlement city, out int nation, out int tier)
        {
            nation = -1;
            tier = 0;
            if (city == null || city.def == null || city.Faction == null || city.Faction.def == null) return false;
            string id = city.def.defName;
            tier = id == "INH_Regional" ? 2 : id == "INH_Frontier" ? 1 : 0;
            if (tier == 0) return false;
            for (int i = 0; i < 6; i++)
                if (city.Faction.def.defName == "INH_Faction_" + Nations[i]) { nation = i; return true; }
            return false;
        }

        private static readonly Texture2D[] icons = new Texture2D[10];
        public static Texture2D ExpandingIcon(CityRank rank, int tier)
        {
            int i = rank == CityRank.Player ? 4 + tier : (int)rank;
            if (icons[i] == null) icons[i] = ContentFinder<Texture2D>.Get(Path(rank, tier), true);
            return icons[i];
        }
#endif
    }
#if !VISUALS_TEST
    // Same Settlement data and scribing. No additional fields.
    public sealed class RimWorld17RankedSettlement : Settlement
    {
        private static void InvalidateSites()
        {
            if (Find.World == null) return;
            var controller = RimWorld17LiveCampaignController.Current;
            if (controller != null) controller.InvalidateCityIndex();
            var overlay = RimWorld17WorldTerritoryOverlay.Current;
            if (overlay != null) overlay.InvalidateSites();
        }
        public override void PostAdd() { base.PostAdd(); InvalidateSites(); }
        public override void PostRemove() { base.PostRemove(); InvalidateSites(); }

        public override Texture2D ExpandingIcon
        {
            get
            {
                TerritorySite site;
                var overlay = RimWorld17WorldTerritoryOverlay.Current;
                if (overlay != null && Tile.Valid && overlay.TrySite(Tile.tileId, out site))
                    return RimWorld17CityRankIconResolver.ExpandingIcon(site.Rank, site.Tier);
                int n, t;
                if (RimWorld17CityRankIconResolver.TryLocal(this, out n, out t) ||
                    RimWorld17CityRankIconResolver.TryCity(def.defName, out n, out t))
                    return RimWorld17CityRankIconResolver.ExpandingIcon((CityRank)(t - 1), t);
                return base.ExpandingIcon;
            }
        }
        public override Color ExpandingIconColor { get { return Color.white; } }
        public override Material ExpandingMaterial { get { return null; } }
    }
#endif
}