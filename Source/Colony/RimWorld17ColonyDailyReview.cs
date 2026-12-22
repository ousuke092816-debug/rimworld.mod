using System;
using System.Collections.Generic;
using System.Linq;
using Inheritance.Core;
using RimWorld;
using Verse;

namespace Inheritance.Colony
{
    public sealed partial class RimWorld17DelegatedLogisticsRuntime
    {
        private int lastReviewDay = -1;

        private static List<string> Packs()
        {
            var packs = new List<string>();
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseRoyalty()) packs.Add("Royalty");
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseIdeology()) packs.Add("Ideology");
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech()) packs.Add("Biotech");
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseOdyssey()) packs.Add("Odyssey");
            return packs;
        }

        private static int UpdateFoodQuota(string site, int delivered)
        {
            var bridge = RimWorld17DelegatedQuotaRuntimeBridge.Current;
            int day = Find.TickManager.TicksGame / 60000;
            var model = bridge.Get(site);
            if (model == null)
            {
                model = new DelegatedColonyQuotaAndCrisisModel(site, day, 0, 3, Packs(),
                    new[] { new DelegatedQuota("food", "Food", 30, 0, day + 7) });
                bridge.Put(model);
            }
            var food = model.Quotas.FirstOrDefault(q => q.Id == "food");
            if (food == null) return -1;
            int amount = Math.Min(delivered, food.Target - food.Delivered);
            if (amount > 0) model = bridge.Deliver(site, "food", amount);
            return model.CrisisLevel;
        }

        public override void WorldComponentTick()
        {
            if (Find.TickManager == null || Find.TickManager.TicksGame % 2500 != 0 || Scribe.mode != LoadSaveMode.Inactive) return;
            int day = Find.TickManager.TicksGame / 60000;
            if (day <= lastReviewDay || Find.AnyPlayerHomeMap == null) return;
            lastReviewDay = day;
            ReviewHomes();
        }

        public void ReviewHomes()
        {
            var packs = Packs();
            var target = FindFirstDelegatedBase();
            int crisis = target == null ? -1 : UpdateFoodQuota(target.Id, 0);
            var shifts = RimWorld17DelegatedRosterShiftBridge.Current;
            var roster = RimWorld17DelegatedRosterAndCrisisController.Current.GetAllRosterEntries();
            if (roster.Any(e => e == null || String.IsNullOrWhiteSpace(e.pawnThingId)) ||
                roster.Select(e => e.pawnThingId).Distinct().Count() != roster.Count)
            {
                Log.WarningOnce("[Inheritance] Skipping incomplete delegated roster.", 183724180);
                return;
            }
            var sick = new List<string>();
            foreach (var entry in roster)
                foreach (Map map in Find.Maps)
                    if (map.mapPawns != null && map.mapPawns.FreeColonistsSpawned.Any(p => p.ThingID == entry.pawnThingId && p.Downed))
                        sick.Add(entry.pawnThingId);
            int round = 0;
            if (roster.Count == 0) shifts.ClearState();
            else if (shifts.SynchronizeRoster(sick, packs))
                round = shifts.Advance((roster.Count - sick.Count + 1) / 2, 0).Round;
            var parole = RimWorld17PrisonerParoleRuntimeBridge.Current;
            var genetics = world.GetComponent<RimWorld17XenotypeCrossInheritanceBridge>();
            foreach (Map home in Find.Maps)
            {
                if (!home.IsPlayerHome || home.mapPawns == null) continue;
                foreach (Pawn prisoner in home.mapPawns.PrisonersOfColonySpawned)
                {
                    if (prisoner == null || prisoner.Dead || prisoner.Faction == null || prisoner.Faction.IsPlayer ||
                        parole.Offers.Any(o => o != null && o.prisoner == prisoner)) continue;
                    var offer = parole.CreateOffer(prisoner, prisoner.Faction, 150, 150, 50, 0, 50, true, packs);
                    Log.Message("[Inheritance] parole=" + prisoner.LabelShort + " chance=" +
                        PrisonerParoleAndRansomOfferModel.FromXml(offer.snapshot).AcceptanceChance + "%");
                }
                if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech()) PreviewCross(home, genetics, packs);
                var bonus = home.GetComponent<RimWorld17MapComp_CityLandmarkBonus>();
                var hospitality = home.GetComponent<RimWorld17MapComp_HospitalityDistrictTracker>();
                var food = home.GetComponent<RimWorld17ColonySpoilageForecastBridge>().Forecast;
                Log.Message("[Inheritance] map=" + home.uniqueID + bonus.Report() + " visitors=" + hospitality.Ledger.Visitors.Count +
                    " supplyDays=" + (food == null ? "-" : food.SafeDays.ToString()) + " crisis=" + crisis + " shift=" + round +
                    " parole=" + parole.Offers.Count + " crosses=" + genetics.Evaluations);
            }
        }

        // Preview one real cross-cultural pair. Never mutate genes or determine births.
        private static void PreviewCross(Map map, RimWorld17XenotypeCrossInheritanceBridge bridge, List<string> packs)
        {
            HybridParent first = null;
            var genes = new Dictionary<string, HybridGene>();
            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            {
                if (pawn == null || pawn.genes == null || pawn.genes.Xenotype == null || pawn.genes.Endogenes == null) continue;
                string name = pawn.genes.Xenotype.defName;
                if (String.IsNullOrEmpty(name) || !name.StartsWith("INH_Xeno_", StringComparison.Ordinal) ||
                    RimWorld17ThoughtWorker_CulturalHarmony.CultureForSpeciesDef("INH_Species_" + name.Substring(9)) == null) continue;
                string culture = name.Substring(9);
                if (first != null && culture == first.Culture) continue;
                var ids = new HashSet<string>();
                foreach (var gene in pawn.genes.Endogenes)
                {
                    if (gene == null || gene.def == null || String.IsNullOrEmpty(gene.def.defName) || !gene.def.defName.StartsWith("INH_", StringComparison.Ordinal)) continue;
                    ids.Add(gene.def.defName);
                    genes[gene.def.defName] = new HybridGene(gene.def.defName, gene.def.biostatMet, new string[0]);
                    if (genes.Count > 16) return;
                }
                if (ids.Count == 0) continue;
                var parent = new HybridParent(culture, 5000, ids);
                if (first == null) { first = parent; continue; }
                var forecast = bridge.Evaluate(new HybridOffspringSnapshot(packs, genes.Values, first, parent, -5, 5));
                if (forecast != null) Log.Message("[Inheritance] cross=" + first.Culture + "/" + culture +
                    " balanced=" + forecast.BalancedProbability.ToString("P1"));
                return;
            }
        }
    }
}
