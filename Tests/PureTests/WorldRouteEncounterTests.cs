using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class WorldRouteEncounterTests
    {
        private static WorldRouteEncounterModel One(int seed, RouteTerritory territory, RouteRelation relation, bool occupied, int toll, int silver, int cargo, int marketSilver)
        {
            return new WorldRouteEncounterModel(seed, new WorldRouteLeg[] { new WorldRouteLeg(0, 1, territory, relation, occupied, toll) }, silver, cargo, marketSilver, 3);
        }
        private static WorldRouteEncounterModel Route(int seed)
        {
            return new WorldRouteEncounterModel(seed, new WorldRouteLeg[] {
                new WorldRouteLeg(0, 1, RouteTerritory.Starmound, RouteRelation.Allied, false, 0),
                new WorldRouteLeg(1, 2, RouteTerritory.Irontree, RouteRelation.Neutral, false, 5),
                new WorldRouteLeg(2, 3, RouteTerritory.SwarmBorderland, RouteRelation.Hostile, false, 0),
                new WorldRouteLeg(3, 4, RouteTerritory.Forge, RouteRelation.Neutral, true, 9)
            }, 20, 4, 20, 3);
        }
        private static void Balanced(WorldRouteEncounterModel m, long silver, long cargo)
        {
            PureAssert.AreEqual(silver, m.Silver + m.MarketSilver + m.TreasurySilver);
            PureAssert.AreEqual(cargo, m.Cargo + m.MarketCargo);
        }
        private static string Rehash(string xml)
        {
            int start = xml.IndexOf("<route ", StringComparison.Ordinal);
            int end = xml.LastIndexOf("</route>", StringComparison.Ordinal) + "</route>".Length;
            string payload = xml.Substring(start, end - start);
            byte[] bytes;
            using (SHA256 hash = SHA256.Create()) bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder digest = new StringBuilder();
            foreach (byte b in bytes) digest.Append(b.ToString("x2"));
            return "<worldRouteEncounter digest=\"" + digest + "\">" + payload + "</worldRouteEncounter>";
        }
        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("world-route/" + name, test); };
            for (int t = 0; t < 7; t++) for (int r = 0; r < 3; r++) for (int o = 0; o < 2; o++)
            {
                RouteTerritory territory = (RouteTerritory)t; RouteRelation relation = (RouteRelation)r; bool occupied = o == 1;
                add("border-" + t + "-" + r + "-" + o, delegate {
                    int toll = relation == RouteRelation.Neutral ? 7 : 0;
                    WorldRouteEncounterModel m = One(4, territory, relation, occupied, toll, 10, 0, 0);
                    PureAssert.AreEqual(occupied, m.OccupiedBypassWarning);
                    string before = m.StateDigest;
                    PureAssert.Throws<InvalidOperationException>(delegate { m.ResolveLeg(0, "wrong", !occupied); });
                    PureAssert.AreEqual(before, m.StateDigest);
                    WorldRouteReceipt receipt = m.ResolveLeg(0, "pass", occupied);
                    PureAssert.AreEqual(occupied, receipt.BypassedOccupation);
                    PureAssert.AreEqual(occupied ? 0 : toll, receipt.TollPaid);
                    PureAssert.AreEqual(relation == RouteRelation.Hostile && !occupied ? 30 : 0, receipt.AmbushRiskPercent);
                    if (receipt.AmbushRiskPercent == 0) PureAssert.IsFalse(receipt.Ambushed);
                    PureAssert.AreEqual((long)receipt.TollPaid, m.TreasurySilver);
                    PureAssert.AreEqual(10L - receipt.TollPaid, m.Silver);
                    Balanced(m, 10, 3);
                    PureAssert.IsTrue(m.Complete); PureAssert.IsFalse(m.OccupiedBypassWarning);
                });
            }
            int[] golden = { 0, 2, 3, 3, 1, 4, 2, 3, 4, 4 };
            for (int s = 0; s < 64; s++)
            {
                int seed = s;
                add("seed-" + seed, delegate {
                    WorldRouteEncounterModel swarm = One(seed, RouteTerritory.SwarmBorderland, RouteRelation.Hostile, false, 0, 10, 1, 2);
                    WorldRouteEncounterModel duplicate = One(seed, RouteTerritory.SwarmBorderland, RouteRelation.Hostile, false, 0, 10, 1, 2);
                    WorldRouteEncounterModel peaceful = One(seed, RouteTerritory.Forge, RouteRelation.Hostile, false, 0, 10, 1, 2);
                    WorldRouteReceipt a = swarm.ResolveLeg(0, "a", false); WorldRouteReceipt b = duplicate.ResolveLeg(0, "a", false);
                    WorldRouteReceipt p = peaceful.ResolveLeg(0, "a", false);
                    if (seed < golden.Length) PureAssert.AreEqual((RouteEncounter)golden[seed], a.Encounter);
                    PureAssert.AreEqual(a.Encounter, b.Encounter); PureAssert.AreEqual(a.Ambushed, b.Ambushed);
                    PureAssert.AreEqual(swarm.StateDigest, duplicate.StateDigest);
                    PureAssert.AreEqual(a.Encounter == RouteEncounter.SwarmSkirmish ? RouteEncounter.WeatherDelay : a.Encounter, p.Encounter);
                    PureAssert.AreEqual(a.Ambushed, p.Ambushed);
                    PureAssert.IsFalse(p.Encounter == RouteEncounter.SwarmSkirmish);
                    PureAssert.IsTrue(Enum.IsDefined(typeof(RouteEncounter), a.Encounter));
                    PureAssert.AreEqual(a.Encounter == RouteEncounter.WeatherDelay ? 1 : 0, a.DelayDays);
                    PureAssert.AreEqual(a.Encounter == RouteEncounter.MerchantSwap, a.TradeCompleted);
                    Balanced(swarm, 12, 4); Balanced(peaceful, 12, 4);
                });
            }
            add("encounter-set-and-ambush-outcomes", delegate {
                bool[] seen = new bool[5]; bool ambush = false; bool safe = false;
                for (int s = 0; s < 64; s++) { WorldRouteReceipt r = One(s, RouteTerritory.SwarmBorderland, RouteRelation.Hostile, false, 0, 0, 0, 0).ResolveLeg(0, "x", false); seen[(int)r.Encounter] = true; ambush |= r.Ambushed; safe |= !r.Ambushed; }
                foreach (bool found in seen) PureAssert.IsTrue(found);
                PureAssert.IsTrue(ambush); PureAssert.IsTrue(safe);
                string[] names = Enum.GetNames(typeof(RouteEncounter)); PureAssert.AreEqual(5, names.Length);
                foreach (string name in names) PureAssert.IsFalse(name.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0);
            });
            int[] tolls = { 0, 1, 2, 5, 999, 1000000000 };
            foreach (int amount in tolls)
            {
                int toll = amount;
                add("toll-boundary-" + toll, delegate {
                    WorldRouteEncounterModel exact = One(0, RouteTerritory.Forge, RouteRelation.Neutral, false, toll, toll, 0, 0);
                    WorldRouteReceipt paid = exact.ResolveLeg(0, "pay", false);
                    PureAssert.AreEqual(toll, paid.TollPaid); PureAssert.AreEqual(0L, exact.Silver); PureAssert.AreEqual((long)toll, exact.TreasurySilver); Balanced(exact, toll, 3);
                    if (toll > 0) { WorldRouteEncounterModel poor = One(0, RouteTerritory.Forge, RouteRelation.Neutral, false, toll, toll - 1, 0, 0); string state = poor.StateDigest; PureAssert.Throws<InvalidOperationException>(delegate { poor.ResolveLeg(0, "pay", false); }); PureAssert.AreEqual(state, poor.StateDigest); PureAssert.AreEqual(0, poor.NextLegIndex); }
                });
            }
            for (int cargo = 0; cargo <= 1; cargo++) for (int funds = 0; funds <= 3; funds++) for (int bypass = 0; bypass <= 1; bypass++)
            {
                int c = cargo; int f = funds; bool occupied = bypass != 0;
                add("merchant-" + c + "-" + f + "-" + bypass, delegate {
                    WorldRouteEncounterModel m = One(4, RouteTerritory.Forge, RouteRelation.Neutral, occupied, 1, 1, c, f);
                    WorldRouteReceipt r = m.ResolveLeg(0, "merchant", occupied);
                    bool trade = c > 0 && f >= 2 && !occupied;
                    PureAssert.AreEqual(RouteEncounter.MerchantSwap, r.Encounter); PureAssert.AreEqual(trade, r.TradeCompleted);
                    PureAssert.AreEqual((long)(c - (trade ? 1 : 0)), m.Cargo); PureAssert.AreEqual((long)(f - (trade ? 2 : 0)), m.MarketSilver);
                    PureAssert.AreEqual((long)(3 + (trade ? 1 : 0)), m.MarketCargo); PureAssert.AreEqual((long)((occupied ? 1 : 0) + (trade ? 2 : 0)), m.Silver);
                    Balanced(m, 1 + f, c + 3);
                });
            }
            for (int s = 0; s < 24; s++)
            {
                int seed = s;
                add("roundtrip-" + seed, delegate {
                    WorldRouteEncounterModel original = Route(seed); int count = seed % 5;
                    for (int i = 0; i < count; i++) original.ResolveLeg(i, "key<&\"-" + i, i == 3);
                    string xml = WorldRouteEncounterXmlCodec.Serialize(original); WorldRouteEncounterModel copy = WorldRouteEncounterXmlCodec.Deserialize(xml);
                    PureAssert.AreEqual(xml, WorldRouteEncounterXmlCodec.Serialize(copy)); PureAssert.AreEqual(original.StateDigest, copy.StateDigest);
                    PureAssert.AreEqual(count, copy.NextLegIndex); Balanced(copy, 40, 7);
                    if (count > 0) { string saved = copy.StateDigest; WorldRouteReceipt first = copy.Receipts[0]; PureAssert.IsTrue(Object.ReferenceEquals(first, copy.ResolveLeg(0, "key<&\"-0", false))); PureAssert.AreEqual(saved, copy.StateDigest); PureAssert.Throws<InvalidOperationException>(delegate { copy.ResolveLeg(1, "key<&\"-0", false); }); }
                    for (int i = count; i < 4; i++) { WorldRouteReceipt a = original.ResolveLeg(i, "key<&\"-" + i, i == 3); WorldRouteReceipt b = copy.ResolveLeg(i, "key<&\"-" + i, i == 3); PureAssert.AreEqual(a.Encounter, b.Encounter); PureAssert.AreEqual(a.Ambushed, b.Ambushed); }
                    PureAssert.AreEqual(original.StateDigest, copy.StateDigest); Balanced(copy, 40, 7);
                    PureAssert.Throws<InvalidOperationException>(delegate { copy.ResolveLeg(4, "after", false); });
                });
            }
            add("replay-conflicts-and-rejections-are-atomic", delegate {
                WorldRouteEncounterModel m = Route(4); string start = m.StateDigest;
                PureAssert.Throws<InvalidOperationException>(delegate { m.ResolveLeg(1, "early", false); });
                PureAssert.Throws<ArgumentException>(delegate { m.ResolveLeg(0, " ", false); });
                PureAssert.Throws<ArgumentException>(delegate { m.ResolveLeg(0, " key", false); });
                PureAssert.Throws<ArgumentException>(delegate { m.ResolveLeg(0, new string('x', 129), false); });
                PureAssert.AreEqual(start, m.StateDigest);
                WorldRouteReceipt r = m.ResolveLeg(0, "once", false); string after = m.StateDigest;
                PureAssert.IsTrue(Object.ReferenceEquals(r, m.ResolveLeg(0, "once", false)));
                PureAssert.Throws<InvalidOperationException>(delegate { m.ResolveLeg(0, "once", true); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.ResolveLeg(1, "once", false); });
                PureAssert.AreEqual(after, m.StateDigest); PureAssert.AreEqual(1, m.Receipts.Count);
            });
            add("route-validation-and-readonly-collections", delegate {
                PureAssert.Throws<ArgumentException>(delegate { new WorldRouteLeg(-1, 1, RouteTerritory.Forge, RouteRelation.Allied, false, 0); });
                PureAssert.Throws<ArgumentException>(delegate { new WorldRouteLeg(1, 1, RouteTerritory.Forge, RouteRelation.Allied, false, 0); });
                PureAssert.Throws<ArgumentException>(delegate { new WorldRouteLeg(0, 1, (RouteTerritory)7, RouteRelation.Allied, false, 0); });
                PureAssert.Throws<ArgumentException>(delegate { new WorldRouteLeg(0, 1, RouteTerritory.Forge, (RouteRelation)3, false, 0); });
                PureAssert.Throws<ArgumentException>(delegate { new WorldRouteLeg(0, 1, RouteTerritory.Forge, RouteRelation.Hostile, false, 1); });
                PureAssert.Throws<ArgumentException>(delegate { new WorldRouteLeg(0, 1, RouteTerritory.Forge, RouteRelation.Neutral, false, -1); });
                PureAssert.Throws<ArgumentException>(delegate { new WorldRouteLeg(0, 1, RouteTerritory.Forge, RouteRelation.Neutral, false, 1000000001); });
                PureAssert.Throws<ArgumentException>(delegate { new WorldRouteEncounterModel(0, new WorldRouteLeg[0], 0, 0, 0, 0); });
                PureAssert.Throws<ArgumentNullException>(delegate { new WorldRouteEncounterModel(0, null, 0, 0, 0, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { One(0, RouteTerritory.Forge, RouteRelation.Allied, false, 0, -1, 0, 0); });
                PureAssert.Throws<ArgumentException>(delegate { new WorldRouteEncounterModel(0, new WorldRouteLeg[] { new WorldRouteLeg(0, 1, RouteTerritory.Forge, RouteRelation.Allied, false, 0), new WorldRouteLeg(2, 3, RouteTerritory.Forge, RouteRelation.Allied, false, 0) }, 0, 0, 0, 0); });
                List<WorldRouteLeg> legs = new List<WorldRouteLeg>(); legs.Add(new WorldRouteLeg(0, 1, RouteTerritory.Forge, RouteRelation.Allied, false, 0));
                WorldRouteEncounterModel m = new WorldRouteEncounterModel(0, legs, 0, 0, 0, 0); legs.Clear(); PureAssert.AreEqual(1, m.Legs.Count);
                PureAssert.Throws<NotSupportedException>(delegate { m.Legs.Clear(); }); PureAssert.Throws<NotSupportedException>(delegate { m.Receipts.Clear(); });
            });
            WorldRouteEncounterModel fixture = Route(4);
            for (int i = 0; i < 4; i++) fixture.ResolveLeg(i, "key-" + i, i == 3);
            string valid = WorldRouteEncounterXmlCodec.Serialize(fixture);
            string[,] changes = {
                { "version=\"1\"", "version=\"2\"" }, { "seed=\"4\"", "seed=\"5\"" }, { "silver=\"20\"", "silver=\"21\"" },
                { "cargo=\"4\"", "cargo=\"5\"" }, { "marketSilver=\"20\"", "marketSilver=\"21\"" }, { "marketCargo=\"3\"", "marketCargo=\"4\"" },
                { "from=\"0\"", "from=\"2\"" }, { "to=\"1\"", "to=\"9\"" }, { "territory=\"0\"", "territory=\"7\"" },
                { "relation=\"0\"", "relation=\"3\"" }, { "occupied=\"1\"", "occupied=\"2\"" }, { "toll=\"9\"", "toll=\"-1\"" },
                { "index=\"0\"", "index=\"1\"" }, { "cause=\"key-0\"", "cause=\"key-1\"" }, { "bypass=\"1\"", "bypass=\"0\"" },
                { "encounter=\"1\"", "encounter=\"4\"" }, { "toll=\"5\"", "toll=\"6\"" }, { "trade=\"1\"", "trade=\"0\"" },
                { "risk=\"30\"", "risk=\"31\"" }, { "ambushed=\"0\"", "ambushed=\"1\"" }, { "delay=\"0\"", "delay=\"1\"" },
                { "treasurySilver=\"5\"", "treasurySilver=\"6\"" }, { "seed=\"4\"", "seed=\"04\"" }, { "version=\"1\"", "version=\"+1\"" },
                { "<route ", "<route extra=\"x\" " }, { "<leg ", "<leg extra=\"x\" " }, { "<resolution ", "<resolution extra=\"x\" " },
                { "<balances ", "<balances extra=\"x\" " }, { "</legs>", "<!--x--></legs>" }, { "</resolutions>", "<unknown /></resolutions>" },
                { "</route>", "<unknown /></route>" }, { "<worldRouteEncounter ", "<worldRouteEncounter extra=\"x\" " },
                { "digest=\"", "digest=\"0" }, { "</worldRouteEncounter>", "</worldRouteEncounter> " },
                { "<worldRouteEncounter", "<!DOCTYPE worldRouteEncounter [<!ENTITY x SYSTEM 'file:///secret'>]><worldRouteEncounter" }
            };
            for (int i = 0; i < changes.GetLength(0); i++)
            {
                int index = i;
                add("tamper-" + index, delegate {
                    PureAssert.IsTrue(valid.Contains(changes[index, 0]));
                    string altered = valid.Replace(changes[index, 0], changes[index, 1]);
                    PureAssert.Throws<Exception>(delegate { WorldRouteEncounterXmlCodec.Deserialize(altered); });
                });
            }
            string[,] forged = {
                { "encounter=\"1\"", "encounter=\"4\"" }, { "trade=\"1\"", "trade=\"0\"" },
                { "risk=\"30\"", "risk=\"31\"" }, { "delay=\"0\"", "delay=\"1\"" },
                { "treasurySilver=\"5\"", "treasurySilver=\"6\"" }, { "<balances ", "<balances extra=\"x\" " },
                { "</resolutions>", "<unknown /></resolutions>" }
            };
            for (int i = 0; i < forged.GetLength(0); i++)
            {
                int index = i;
                add("rehash-tamper-" + index, delegate {
                    PureAssert.IsTrue(valid.Contains(forged[index, 0]));
                    string altered = Rehash(valid.Replace(forged[index, 0], forged[index, 1]));
                    PureAssert.Throws<Exception>(delegate { WorldRouteEncounterXmlCodec.Deserialize(altered); });
                });
            }
        }
    }
}
