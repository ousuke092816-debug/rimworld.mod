using System;
using System.Collections.Generic;

namespace Inheritance.Core
{
    // All times are elapsed simulation ticks. The day argument is completed days.
    public static class Balance722
    {
        private static readonly int[,] Costs = {
            {295,510}, {415,1180}, {810,1420}, {1165,2125}, {410,725}
        };
        public static int Silver(int site, int currentTier)
        {
            if (site < 0 || site >= 5 || currentTier < 1 || currentTier > 3)
                throw new ArgumentOutOfRangeException();
            return currentTier == 3 ? 0 : Costs[site,currentTier - 1];
        }
        public static int Cargo(int count, int tier)
        {
            if (count < 0 || tier < 1 || tier > 3) throw new ArgumentOutOfRangeException();
            return checked((int)((long)count * (tier == 1 ? 100 : tier == 2 ? 135 : 175) / 100));
        }
        public static int Demand(int p)
        {
            if (p < 1 || p > 10000) throw new ArgumentOutOfRangeException("p");
            return (32*p+99)/100;
        }
        public static int Initial(int p) { return 21 * Demand(p); }
        public static int Weekly(int p) { return (35 * Demand(p) + 3) / 4; }
        public static int Target(int day, int preset)
        {
            if (day < 0 || preset < 0 || preset > 2) throw new ArgumentOutOfRangeException();
            return 650 + 50*preset - (100 + 25*preset)*Math.Min(180,Math.Max(0,day-300))/180;
        }
        public static bool Stage5(int day, int preset, int score, int people, int allies, int maps, int treaties, int tech)
        {
            return day >= 180 && (score >= Target(day,preset) ||
                (people >= 11+preset && allies >= 3) ||
                (maps >= 2 && treaties >= 4+preset && tech >= 3+preset));
        }
        public static int Gain(int value, decimal multiplier)
        {
            if (value <= 0) return value;
            return (int)Math.Min(200m, Decimal.Round(value*multiplier,0,MidpointRounding.AwayFromZero));
        }
        public static int Term(int u)
        {
            if (u < 0 || u > 99) throw new ArgumentOutOfRangeException("u");
            return 45 + u*31/100;
        }
        public static bool Capture(int days, int attacker, int defender, bool capital)
        {
            return days >= 3 && attacker < 5 && defender >= 4 && !capital;
        }
        public static int Budget(int b, int n, int pressure, int resistance, bool cap)
        {
            int t = Math.Min(12,Math.Max(0,n-6));
            int raw = Math.Min(10000,Math.Max(150,b)) + 10*(pressure+resistance);
            int adjusted = Math.Max(150,Math.Min(10000,raw*((12-t)*425+t*775)/12000));
            if (!cap) return adjusted;
            int m = Math.Max(1,n*80/100);
            return Math.Min(adjusted,2*(150*m*(100-resistance)/100));
        }
        // From year 16 match the wave to available defenders, with a gradual
        // transition after year 10. Fortifications lose part of their value to sappers.
        public static int LateWave(int budget, int year, int ready, int wealth, int resistance)
        {
            if (year <= 10) return budget;
            int defenses = 15 * Math.Min(5, 1 + wealth / 125000) + 20 * Math.Min(5, wealth / 120000);
            int strength = Math.Max(1, ready) * (150 + Math.Max(0, defenses - 20));
            int target = Math.Min(10000, Math.Max(150, 25 + strength * Math.Max(0, 100 - resistance) / 100));
            return budget + (target - budget) * Math.Min(6, year - 10) / 6;
        }
        public static long CheckTotal(long total)
        {
            if (total < 0 || total > 1000000000L) throw new ArgumentOutOfRangeException("total");
            return total;
        }
        public static int Charge(int value, int goodwill)
        {
            if (value != 235 && value != 420) throw new ArgumentOutOfRangeException("value");
            int discount = Math.Min(25,Math.Max(0,goodwill/4));
            return value + (value*10*(100-discount)+9999)/10000 + (value*2+99)/100;
        }
        public static int Receipt(int value, int season)
        {
            if ((value != 235 && value != 420) || season < 0 || season > 3) throw new ArgumentOutOfRangeException();
            return value*(season == 0 ? 125 : season == 1 ? 123 : season == 2 ? 122 : 130)/100;
        }
        // One instance per map. The retained interval is [now-60000, now].
        public static long Loss(List<int> ids,List<long> ticks,long until,int id,long now)
        {
            if (ids.Count != ticks.Count || now < 0) throw new ArgumentException();
            if (ids.Contains(id)) return until;
            if (ticks.Count > 0 && now < ticks[ticks.Count-1]) throw new ArgumentException();
            if (ticks.Count > 0 && now-ticks[ticks.Count-1] <= 60000L) until = Math.Max(until,checked(now + 180000L));
            ids.Add(id);
            ticks.Add(now);
            return until;
        }
        public static bool Hold(long now, long until, bool hostile) { return hostile && now < until; }
    }
}

namespace Inheritance.Core
{
    // One persistent slot per importing culture. Cargo is the outstanding record,
    // never a marketable Thing. Matching city and account balances are supplied by the caller.
    public class Delivery722
    {
        public long sequence, issued, next;
        public int escrow, cost;
        public string city = "";
        public bool Issue(long id, int from, int to, string destination, int v, int season,
            int goodwill, long now, ref long wallet, ref long reserve)
        {
            if (id <= sequence || escrow != 0 || now < next || from == to ||
                from < 0 || from > 5 || to < 0 || to > 5 || String.IsNullOrEmpty(destination)) return false;
            int buy = Balance722.Charge(v,goodwill), pay = Balance722.Receipt(v,season);
            if (reserve < pay || wallet < buy) return false;
            sequence = id;
            city = destination;
            issued = now;
            cost = buy;
            escrow = pay;
            wallet -= buy;
            reserve -= pay;
            return true;
        }
        public bool Settle(long id, string at, long now, ref long wallet)
        {
            if (id != sequence || escrow == 0 || at != city || now-issued < 60000L) return false;
            long ready = checked(now + 300000L);
            wallet = checked(wallet + escrow);
            escrow = 0;
            next = ready;
            return true;
        }
        public bool Cancel(long id, string destination, ref long wallet, ref long reserve)
        {
            if (id != sequence || escrow == 0 || destination != city) return false;
            long refund = checked(wallet + cost);
            long release = checked(reserve + escrow);
            wallet = refund;
            reserve = release;
            escrow = 0;
            return true;
        }
    }
}
