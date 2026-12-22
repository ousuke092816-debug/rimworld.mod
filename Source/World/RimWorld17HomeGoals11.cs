using System;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    public sealed partial class RimWorld17ExchangeWorld11
    {
        private int guideBucket = -1;
        private string localCity;
        private bool supplies;

        internal Guidance11 HomeGoals(string owner, bool named, bool chosen)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            int bucket = Find.TickManager.TicksGame / 250;
            if (bucket != guideBucket)
            {
                guideBucket = bucket;
                localCity = null;
                supplies = false;
                var home = Find.AnyPlayerHomeMap;
                if (home != null && home.Tile.Valid)
                {
                    double best = Double.MaxValue;
                    var live = RimWorld17LiveCampaignController.Current;
                    foreach (var town in Find.WorldObjects.Settlements)
                    {
                        if (town == null || town.def == null || town.Tile.Layer != home.Tile.Layer || !town.Tile.Valid ||
                            !town.def.defName.StartsWith("INH_City_", StringComparison.Ordinal)) continue;
                        double distance = Find.WorldGrid.ApproxDistanceInTiles(home.Tile, town.Tile);
                        if (distance >= best || live == null || town.Faction == null || town.Faction.HostileTo(Faction.OfPlayer)) continue;
                        localCity = town.Label;
                        best = distance;
                    }
                    var payment = HomePayment.On(home);
                    supplies = payment.CountMatching(delegate(Thing t) { return t.def.IsNutritionGivingIngestible && t.def.ingestible.HumanEdible; }) >= 10 &&
                        payment.CountMatching(delegate(Thing t) { return t.def.IsMedicine; }) >= 2;
                }
            }
            int i = Nations11.Index(owner);
            bool founded = RimWorld17TerritoryGovernanceAndIndependenceController.Active &&
                RimWorld17TerritoryGovernanceAndIndependenceController.Instance.State.Founded;
            return Guide(founded ? (ja ? "独立領" : "Independent") : i < 0 ? null : CanonicalCultureNames.Get(owner, ja), localCity, named, chosen, supplies, ja);
        }
    }
}
