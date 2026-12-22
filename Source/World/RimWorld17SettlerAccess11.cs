using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Inheritance.World
{
    public sealed partial class RimWorld17ExchangeWorld11
    {
        internal const string Settler = "player-settlers";
        private string opened, openedCity;
        private long visitSerial;
        internal static bool Independent { get { return PaymentBook707.Player() == Settler; } }

        internal static Faction NationalFaction(string key)
        {
            int i = Nations11.Index(key);
            if (i < 0 || Find.FactionManager == null || Faction.OfPlayer == null) return null;
            var def = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + Nations11.Pascal(i));
            return def == null ? null : Find.FactionManager.FirstFactionOfDef(def);
        }

        internal static string PaidNative(string target, int amount)
        {
            var f = NationalFaction(target);
            if (f == null || f.IsPlayer || !f.TryAffectGoodwillWith(Faction.OfPlayer, amount, false, false, null, null))
                return "友好度は変わりませんでした。";
            return Nations11.Names[Nations11.Index(target)] + "との友好度が変化しました。";
        }

        internal DistrictAccessReport SettlerAccess(string city, out string active)
        {
            active = null;
            int i = Nations11.CityNation(city);
            var c = Campaign;
            if (i < 0 || c == null || c.World.IsFaulted || !Independent || (opened != null && openedCity != city)) return null;
            string key = Nations11.Keys[i];
            var f = NationalFaction(key);
            if (f == null || f.IsPlayer || f.HostileTo(Faction.OfPlayer) ||
                c.World.GetCityController(city, c.CurrentTick) != key ||
                c.World.GetCityGovernanceStatus(city, c.CurrentTick) != CityGovernanceStatus.Normal) return null;
            active = opened;
            return new DistrictAccessReport(city, Settler, key, c.World.GetCityEffectiveLevel(city, c.CurrentTick),
                CityGovernanceStatus.Normal, DiplomacyStance.Neutral, false, null,
                new List<CityDistrictKind> { CityDistrictKind.MarketSquare });
        }

        internal string StartSettler(string city)
        {
            string prior;
            if (SettlerAccess(city, out prior) == null || prior != null || visitSerial == Int64.MaxValue) return null;
            openedCity = city;
            opened = "inh11-visit-" + (++visitSerial);
            return opened;
        }

        internal bool EndSettler(string city, string id)
        {
            if (String.IsNullOrEmpty(id) || id != opened || city != openedCity) return false;
            opened = null; openedCity = null;
            return true;
        }
    }
}
