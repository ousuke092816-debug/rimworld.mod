using System;

namespace Inheritance.World
{
    internal enum Arrival11 { Remote, Caravan, Pod, Shuttle, Debug }
    internal sealed class ArrivalFacts11
    {
        internal Arrival11 Mode;
        internal string City;
        internal int Rank = 3;
        internal int Tile = -1, Destination = -1, Relation;
        internal bool Player, Spawned, Stopped, SameLayer, Hostile, Access, HasOwner;
    }

    internal sealed class DistrictOffer11
    {
        internal readonly string Nation, Specialty, Request, Faction, Role;
        internal readonly int PricePercent, Nights, Rank;
        private static readonly string[] Roles = { "石工", "木工職人", "鍛冶職人", "織物職人", "製塩職人", "レンズ職人" };
        internal DistrictOffer11(int i, int goodwill, int tariff, int rank = 3)
        {
            Rank = rank;
            Nation = Nations11.Keys[i];
            Specialty = "INH_Good_" + Nations11.Goods[i];
            Request = "INH_Quest_" + Nations11.Pascal(i);
            Faction = "INH_Faction_" + Nations11.Pascal(i);
            Role = Roles[i];
            int discount = goodwill >= 75 ? 15 : goodwill >= 20 ? 10 : 0;
            Nights = goodwill >= 75 ? 2 : goodwill >= 20 ? 1 : 0;
            if (rank == 4 && Nights > 0) Nights++;
            PricePercent = (rank == 1 ? 75 : rank == 2 ? 88 + i * 2 : 82 + i * 4) - discount + tariff;
        }
        internal int Price(int basis)
        {
            if (basis <= 0) throw new ArgumentOutOfRangeException("basis");
            return checked((int)(((long)basis * PricePercent + 99) / 100));
        }
    }

    internal static class RimWorld17PhysicalCityVisitGate
    {
        internal static bool DebugAllowed(bool devMode, bool explicitTest)
        {
            return devMode && explicitTest;
        }

        internal static string Evaluate(ArrivalFacts11 f, bool devMode, int surcharge, out DistrictOffer11 offer)
        {
            offer = null;
            if (f == null || Nations11.CityNation(f.City) < 0 || f.Destination < 0) return "訪問先の都市を確認できません。";
            if (f.Hostile) return "敵対中のため、街の門は閉ざされています。";
            if (!f.Access || f.Relation < -100 || f.Relation > 100 || surcharge < 0 || surcharge > 25)
                return "入場許可を確認できません。";
            if (!DebugAllowed(devMode, f.Mode == Arrival11.Debug))
            {
                if (f.Mode != Arrival11.Caravan && f.Mode != Arrival11.Pod && f.Mode != Arrival11.Shuttle)
                    return "都市に到着したキャラバンから入場してください。";
                if (!f.Player || !f.Spawned || !f.HasOwner || !f.Stopped || !f.SameLayer || f.Tile != f.Destination)
                    return "自分のキャラバンが都市に到着してから入場してください。";
            }
            offer = new DistrictOffer11(Nations11.CityNation(f.City), f.Relation, surcharge, f.Rank);
            return null;
        }
    }
}
