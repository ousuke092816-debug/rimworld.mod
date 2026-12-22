using System;
using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // City IDs matching the six nation names represent their taxable economic base.
    // Each round reduces those bases in proportion to the nation's remaining strength.
    public sealed class RimWorld17BorderSkirmishRuntimeBridge : WorldComponent
    {
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private string skirmishXml = String.Empty;
        private string economyXml = String.Empty;
        private InterFactionBorderSkirmishResolverModel skirmish;
        private SphereEconomicInflationAndTaxModel economy;

        public RimWorld17BorderSkirmishRuntimeBridge(RimWorld.Planet.World world) : base(world) { }
        public static RimWorld17BorderSkirmishRuntimeBridge Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17BorderSkirmishRuntimeBridge>(); }
        }
        public InterFactionBorderSkirmishResolverModel Skirmish { get { return skirmish; } }
        public SphereEconomicInflationAndTaxModel Economy { get { return economy; } }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref skirmishXml, "INH_Skirmish_Conflict", String.Empty);
            Scribe_Values.Look(ref economyXml, "INH_Skirmish_Economy", String.Empty);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (String.IsNullOrEmpty(skirmishXml) && String.IsNullOrEmpty(economyXml))
                {
                    skirmish = null; economy = null; return;
                }
                SetSnapshots(skirmishXml, economyXml);
            }
        }

        public void SetSnapshots(string conflict, string economic)
        {
            InterFactionBorderSkirmishResolverModel s = InterFactionBorderSkirmishResolverModel.Deserialize(conflict);
            SphereEconomicInflationAndTaxModel e = SphereEconomicInflationAndTaxModel.FromXml(economic);
            ValidatePair(s, e);
            string nextSkirmish = s.Serialize();
            string nextEconomy = e.ToXml();
            skirmish = s; economy = e; skirmishXml = nextSkirmish; economyXml = nextEconomy;
        }

        // Explicit advancement avoids inventing wars or changing an existing world's schedule.
        public void AdvanceRound()
        {
            if (skirmish == null || economy == null) throw new InvalidOperationException("No skirmish and economy configured.");
            InterFactionBorderSkirmishResolverModel next = skirmish.ResolveRound();
            SphereEconomicInflationAndTaxModel nextEconomy = Synchronize(skirmish, next, economy);
            SetSnapshots(next.Serialize(), nextEconomy.ToXml());
        }

        public static void ValidatePair(InterFactionBorderSkirmishResolverModel conflict, SphereEconomicInflationAndTaxModel economic)
        {
            if (conflict == null) throw new ArgumentNullException("conflict");
            if (economic == null) throw new ArgumentNullException("economic");
            if (conflict.Dlc.Count != economic.Dlcs.Count) throw new ArgumentException("DLC snapshots differ.");
            for (int i = 0; i < conflict.Dlc.Count; i++)
                if (!String.Equals(conflict.Dlc[i], economic.Dlcs[i], StringComparison.Ordinal)) throw new ArgumentException("DLC snapshots differ.");
        }

        public static SphereEconomicInflationAndTaxModel Synchronize(InterFactionBorderSkirmishResolverModel before, InterFactionBorderSkirmishResolverModel after, SphereEconomicInflationAndTaxModel economic)
        {
            ValidatePair(before, economic);
            ValidatePair(after, economic);
            InterFactionBorderSkirmishResolverModel expected = before.ResolveRound();
            if (!String.Equals(expected.Serialize(), after.Serialize(), StringComparison.Ordinal)) throw new ArgumentException("Expected exactly one resolved round.", "after");
            List<SphereEconomicCity> cities = new List<SphereEconomicCity>();
            foreach (SphereEconomicCity city in economic.Cities)
            {
                int index = Array.IndexOf(Nations, city.Id);
                decimal taxBase = city.TaxBase;
                if (index >= 0 && before.Strength[index] > 0)
                    taxBase = taxBase * after.Strength[index] / before.Strength[index];
                cities.Add(new SphereEconomicCity(city.Id, city.BasketWeight, city.PriceIndex, taxBase, city.TaxRate));
            }
            return new SphereEconomicInflationAndTaxModel(cities, economic.Dlcs, economic.BondPrincipal, economic.BondRate, economic.CurrencySupply, economic.StabilizationReserve, economic.TargetIndex);
        }
    }
}

