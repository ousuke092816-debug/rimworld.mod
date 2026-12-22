using System;
using System.Collections.Generic;
using System.Text;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed partial class RimWorld17ExchangeWorld11
    {
        private int observed = -1;
        private readonly Dictionary<string, PlanetTile> markers = new Dictionary<string, PlanetTile>();
        private List<News11> news = new List<News11>();

        internal Guidance11 Guide(string territory, string nearest, bool named, bool decided, bool stocked, bool ja = true)
        {
            var board = RimWorld17CulturalQuestBoardController.Current;
            var council = RimWorld17SixNationTreatyController.Current;
            var defense = RimWorld17CityDefenseAndLiberationController.Current;
            bool caravan = false;
            foreach (var party in Find.WorldObjects.Caravans)
                if (party.IsPlayerControlled) { caravan = true; break; }
            return RimWorld17ProgressiveGuidanceDirector.Now(new Progress11 {
                Day = 1 + Find.TickManager.TicksGame / 60000, Territory = territory, Nearest = nearest,
                Named = named, AllegianceChosen = decided, Supplies = stocked, Caravan = caravan,
                Visited = !String.IsNullOrEmpty(visit), Quest = board != null && board.CompletedQuestsCount > 0,
                Treaty = council != null && (council.SignedTreatyCount > 0 || concessions.Count > 0),
                Siege = defense != null && defense.ActiveSieges != null && defense.ActiveSieges.Count != 0
            }, ja);
        }

        private void Observe()
        {
            if (Campaign == null || Find.TickManager == null) return;
            int bucket = Find.TickManager.TicksGame / 250;
            if (observed == bucket) return;
            observed = bucket;
            var alerts = RimWorld17CityDefenseAndLiberationController.Current;
            var cities = new List<string>();
            if (alerts != null && alerts.ActiveSieges != null)
                foreach (var a in alerts.ActiveSieges) if (a != null) cities.Add(a.cityId);
            var c = Campaign;
            news = SixNationActivity11.ForDay(1 + Find.TickManager.TicksGame / 60000,
                delegate(string a, string b) {
                    var r = c.World.GetRelation(a, b);
                    if (r.Stance == DiplomacyStance.Hostile) return -101;
                    if (r.Stance == DiplomacyStance.Truce || r.Stance == DiplomacyStance.NonAggression)
                        return Math.Max(0, r.Goodwill);
                    return r.Goodwill;
                }, cities);
            markers.Clear();
            foreach (var n in news)
            {
                int tile;
                if (RimWorld17LiveCampaignController.Current.TryGetCityTile(n.Destination, out tile) && tile >= 0)
                    markers[n.Destination] = new PlanetTile(tile, 0);
            }
        }

        private static string Detail(News11 n)
        {
            var city = RimWorld17CityDistrictLoreTable.Get(n.Destination);
            return n.Text + (city == null ? "" : "（" + city.NameJa + "）");
        }

        internal static string Gazette()
        {
            var w = Current;
            if (w == null || Campaign == null) return "";
            w.Observe();
            StringBuilder b = new StringBuilder();
            foreach (var n in w.news) b.AppendLine().Append(Detail(n));
            return b.ToString();
        }

        public override void WorldComponentOnGUI()
        {
            if (!WorldRendererUtility.WorldRendered || Campaign == null || Find.WorldObjects == null ||
                RimWorld17LiveCampaignController.Current == null || Find.WorldGrid == null) return;
            Observe();
            foreach (var n in news)
            {
                PlanetTile tile;
                if (!markers.TryGetValue(n.Destination, out tile) || !Find.WorldGrid.InBounds(tile)) continue;
                Vector3 pos = Find.WorldGrid.GetTileCenter(tile);
                if (WorldRendererUtility.HiddenBehindTerrainNow(pos)) continue;
                Vector2 at = GenWorldUI.WorldToUIPosition(pos);
                Rect rect = new Rect(at.x - 22f, at.y - 39f, 46f, 23f);
                if (rect.x < 0 || rect.y < 0 || rect.xMax > UI.screenWidth || rect.yMax > UI.screenHeight) continue;
                Widgets.DrawBoxSolid(rect, n.Kind == NewsKind11.Relief ? new Color(0.68f, 0.12f, 0.07f, 0.94f) :
                    n.Kind == NewsKind11.Border ? new Color(0.6f, 0.34f, 0.09f, 0.92f) : new Color(0.07f, 0.32f, 0.34f, 0.92f));
                Widgets.Label(new Rect(rect.x + 7f, rect.y, 39f, 23f), n.Mark);
                TooltipHandler.TipRegion(rect, Detail(n));
            }
        }
    }
}
