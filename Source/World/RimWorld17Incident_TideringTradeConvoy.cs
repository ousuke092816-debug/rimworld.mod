using System;
using RimWorld;
using Verse;

namespace Inheritance.World
{
    // The tariff concession is paid once as silver; it does not alter later trade prices.
    public sealed class RimWorld17Incident_TideringTradeConvoy : IncidentWorker
    {
        public static int CalculateExchangeBonus(float points)
        {
            if (Single.IsNaN(points) || Single.IsInfinity(points) || points < 0f)
                throw new ArgumentOutOfRangeException("points");
            return 100 + (int)Math.Min(400f, points / 5f);
        }

        public static int StackSize(int remaining, int stackLimit)
        {
            if (remaining < 0) throw new ArgumentOutOfRangeException("remaining");
            if (stackLimit <= 0) throw new ArgumentOutOfRangeException("stackLimit");
            return Math.Min(remaining, Math.Min(500, stackLimit));
        }

        public static void ValidateDlc(string dlc)
        {
            if (dlc == null) throw new ArgumentNullException("dlc");
            if (dlc != "" && dlc != "Base" && dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                throw new ArgumentException("Unsupported DLC.", "dlc");
        }

        private static Faction TideringFaction()
        {
            FactionDef factionDef = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_Tidering");
            if (factionDef == null || Find.FactionManager == null || Faction.OfPlayer == null) return null;
            Faction faction = Find.FactionManager.FirstFactionOfDef(factionDef);
            if (faction == null || faction.IsPlayer || faction.HostileTo(Faction.OfPlayer)) return null;
            return faction;
        }

        private static IncidentParms CaravanParms(Map map, Faction faction, float points, IncidentDef arrival)
        {
            IncidentParms result = StorytellerUtility.DefaultParmsNow(arrival.category, map);
            result.target = map;
            result.faction = faction;
            result.points = points;
            result.traderKind = DefDatabase<TraderKindDef>.GetNamedSilentFail("INH_Trader_Tidering_Caravan");
            return result;
        }

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms == null ? null : parms.target as Map;
            if (map == null || !map.IsPlayerHome || def == null || !base.CanFireNowSub(parms)) return false;
            Faction faction = TideringFaction();
            IncidentDef arrival = DefDatabase<IncidentDef>.GetNamedSilentFail("TraderCaravanArrival");
            if (faction == null || arrival == null || arrival.Worker == null || ThingDefOf.Silver == null || ThingDefOf.Silver.stackLimit <= 0) return false;
            if (Single.IsNaN(parms.points) || Single.IsInfinity(parms.points) || parms.points < 0f) return false;
            return arrival.Worker.CanFireNow(CaravanParms(map, faction, parms.points, arrival));
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            if (!CanFireNowSub(parms)) return false;
            Map map = (Map)parms.target;
            IntVec3 spot = DropCellFinder.TradeDropSpot(map);
            if (!spot.IsValid || !spot.InBounds(map)) return false;
            Faction faction = TideringFaction();
            IncidentDef arrival = DefDatabase<IncidentDef>.GetNamedSilentFail("TraderCaravanArrival");
            if (faction == null || arrival == null || arrival.Worker == null) return false;
            var book = PaymentBook707.Current;
            if (book == null || !book.CanRegisterConvoy) return false;
            if (!arrival.Worker.TryExecute(CaravanParms(map, faction, parms.points, arrival))) return false;

            try
            {
            int paid = book.RegisterConvoy(map, CalculateExchangeBonus(parms.points));
            if (Find.LetterStack != null)
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                string title = ja ? "潮環の沿岸交易船団" : "Tidering coastal trade convoy";
                string body = ja
                    ? "潮環の交易船団が到着しました。特産品交換と関税優遇の一時金として、銀 " + paid + " を受け取りました。この一時金は今後の取引価格を変更しません。"
                    : "A Tidering trade convoy has arrived. Its specialty exchange bonus and one-time tariff concession provide " + paid + " silver. This payment does not change future trade prices.";
                Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.PositiveEvent, new LookTargets(spot, map));
            }
            }
            catch (Exception ex) { Log.Warning("[Inheritance] Convoy accepted: " + ex.Message); }
            return true;
        }
    }
}
