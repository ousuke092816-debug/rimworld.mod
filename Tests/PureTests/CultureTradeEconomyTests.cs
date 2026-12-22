using System;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class CultureTradeEconomyTests
    {
        private static CultureTradeEconomyEngine Engine(int tier, long reserve)
        { return new CultureTradeEconomyEngine("city", "starmound", tier, reserve); }
        private static string Item(int i) { return SixCultureContentCatalogue.CreateStandard60()[i].DefName; }
        private static string Change(string xml, string path, string attribute, string value)
        {
            XmlDocument d = new XmlDocument(); d.LoadXml(xml);
            XmlElement e = (XmlElement)d.SelectSingleNode(path); PureAssert.IsNotNull(e);
            e.SetAttribute(attribute, value); return d.OuterXml;
        }
        private static string Fixture()
        {
            var e = Engine(2, 10000); e.SetMarket(DiplomacyStance.Neutral, 20, CityGovernanceStatus.Normal, false, 100);
            e.Buy(Item(0), 2, "buy-1"); e.Sell(Item(1), 1, "sell-1"); e.PurchaseBlueprint(Item(2), "blue-1"); e.RestockAtDay(5);
            return CultureTradeEconomyXmlCodec.Write(e);
        }
        private static void Reject(string xml) { PureAssert.Throws<Exception>(delegate { CultureTradeEconomyXmlCodec.Read(xml); }); }
        public static void Register(TestSuiteRunner runner)
        {
            var catalogue = SixCultureContentCatalogue.CreateStandard60();
            runner.Add("trade cross-city bounds across market configurations", delegate {
                string[] cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
                foreach (string culture in cultures) for (int tier = 1; tier <= 4; tier++) {
                    var market = new CultureTradeEconomyEngine("sweep", culture, tier, 100000);
                    foreach (DiplomacyStance stance in (DiplomacyStance[])Enum.GetValues(typeof(DiplomacyStance))) for (int relation = -100; relation <= 100; relation++) foreach (int scarcity in new[] { 100, 300 }) {
                        market.SetMarket(stance, relation, CityGovernanceStatus.Normal, false, scarcity);
                        foreach (CultureContentItem item in catalogue) {
                            long floor = Math.Max(2L, (long)Decimal.Ceiling((decimal)item.MarketValueSilver)); var q = market.Quote(item.DefName);
                            if (q.PlayerBuyPrice < floor || q.PlayerSellPrice * 100L > floor * 85L) throw new Exception("Cross-city bound violated");
                        }
                    }
                    for (int scarcity = 100; scarcity <= 300; scarcity++) foreach (int relation in new[] { -100, 100 }) foreach (DiplomacyStance stance in (DiplomacyStance[])Enum.GetValues(typeof(DiplomacyStance))) {
                        market.SetMarket(stance, relation, CityGovernanceStatus.Normal, false, scarcity);
                        foreach (CultureContentItem item in catalogue) { long floor = Math.Max(2L, (long)Decimal.Ceiling((decimal)item.MarketValueSilver)); var q = market.Quote(item.DefName); if (q.PlayerBuyPrice < floor || q.PlayerSellPrice * 100L > floor * 85L) throw new Exception("Scarcity bound violated"); }
                    }
                }
            });
            runner.Add("trade legacy XML prices and replay survive migration", delegate {
                var old = Engine(4, 100000); old.LegacyReplay = true; old.SetMarket(DiplomacyStance.Allied, 100, CityGovernanceStatus.Normal, false, 100);
                long paid = old.Buy(Item(0), 2, "old-buy"); old.LegacyReplay = false;
                XmlDocument d = new XmlDocument(); d.LoadXml(CultureTradeEconomyXmlCodec.Write(old)); d.DocumentElement.SetAttribute("version", "1");
                foreach (XmlElement entry in d.DocumentElement.ChildNodes) { entry.RemoveAttribute("silver"); entry.RemoveAttribute("legacy"); }
                var migrated = CultureTradeEconomyXmlCodec.Read(d.OuterXml); PureAssert.AreEqual(paid, migrated.Buy(Item(0), 2, "old-buy"));
                string upgraded = CultureTradeEconomyXmlCodec.Write(migrated); var reloaded = CultureTradeEconomyXmlCodec.Read(upgraded); PureAssert.AreEqual(paid, reloaded.Buy(Item(0), 2, "old-buy"));
                long newPaid = reloaded.Buy(Item(0), 1, "new-buy"); reloaded.RestockAtDay(5); PureAssert.IsTrue(reloaded.Sell(Item(0), 1, "new-sell") < newPaid);
                var other = new CultureTradeEconomyEngine("other", "forge", 1, 100000); other.SetMarket(DiplomacyStance.Tense, -100, CityGovernanceStatus.Normal, false, 300); other.RestockAtDay(100);
                PureAssert.IsTrue(other.Sell(Item(0), 2, "cross-city") < paid);
            });
            runner.Add("trade blueprint replay returns recorded silver after reload", delegate {
                var e = Engine(4, 10000); e.SetMarket(DiplomacyStance.Allied, 100, CityGovernanceStatus.Normal, false, 100);
                long price = e.PurchaseBlueprint(Item(0), "bp"); e.SetMarket(DiplomacyStance.Tense, -100, CityGovernanceStatus.Normal, false, 300);
                e = CultureTradeEconomyXmlCodec.Read(CultureTradeEconomyXmlCodec.Write(e)); PureAssert.AreEqual(price, e.PurchaseBlueprint(Item(0), "bp"));
            });
            runner.Add("trade catalogue has 60 items", delegate { PureAssert.AreEqual(60, catalogue.Count); });
            foreach (CultureContentItem content in catalogue)
            {
                string id = content.DefName;
                for (int tier = 1; tier <= 4; tier++)
                foreach (int relation in new int[] { -100, 0, 100 })
                {
                    int t = tier, rel = relation;
                    runner.Add("trade spread " + id + " tier " + t + " relation " + rel, delegate {
                        var e = Engine(t, 10000);
                        foreach (DiplomacyStance stance in (DiplomacyStance[])Enum.GetValues(typeof(DiplomacyStance)))
                        foreach (CityGovernanceStatus governance in (CityGovernanceStatus[])Enum.GetValues(typeof(CityGovernanceStatus)))
                        foreach (bool war in new bool[] { false, true })
                        foreach (int scarcity in new int[] { 100, 300 })
                        {
                            e.SetMarket(stance, rel, governance, war, scarcity);
                            CultureTradeQuote q = e.Quote(id);
                            if (!(q.PlayerSellPrice < q.PlayerBuyPrice && q.PlayerSellPrice * 100 <= q.PlayerBuyPrice * 85))
                                throw new Exception("Spread violation " + stance + "/" + governance + "/" + war + "/" + scarcity);
                        }
                    });
                }
            }
            runner.Add("trade buy conserves city silver and stock", delegate { var e = Engine(2, 10000); string id = Item(0); long unit = e.Quote(id).PlayerBuyPrice; long paid = e.Buy(id, 3, "buy"); PureAssert.AreEqual(unit * 3, paid); PureAssert.AreEqual(10000L + paid, e.SilverReserve); PureAssert.AreEqual(17, e.StockOf(id)); });
            runner.Add("trade sell conserves city silver and stock", delegate { var e = Engine(2, 10000); string id = Item(0); long unit = e.Quote(id).PlayerSellPrice; long paid = e.Sell(id, 3, "sell"); PureAssert.AreEqual(unit * 3, paid); PureAssert.AreEqual(10000L - paid, e.SilverReserve); PureAssert.AreEqual(23, e.StockOf(id)); });
            runner.Add("trade rejects insufficient stock atomically", delegate { var e = Engine(1, 10000); string before = e.StateDigest; PureAssert.Throws<InvalidOperationException>(delegate { e.Buy(Item(0), 11, "x"); }); PureAssert.AreEqual(before, e.StateDigest); });
            runner.Add("trade rejects insufficient city silver atomically", delegate { var e = Engine(1, 0); string before = e.StateDigest; PureAssert.Throws<InvalidOperationException>(delegate { e.Sell(Item(0), 1, "x"); }); PureAssert.AreEqual(before, e.StateDigest); });
            foreach (int mode in new int[] { 0, 1, 2, 3 }) { int m = mode; runner.Add("trade blocked market " + m, delegate { var e = Engine(1, 10000); e.SetMarket(m == 0 ? DiplomacyStance.Hostile : DiplomacyStance.Neutral, 0, m == 1 ? CityGovernanceStatus.Occupied : m == 2 ? CityGovernanceStatus.Evacuated : CityGovernanceStatus.Normal, m == 3, 100); string before = e.StateDigest; PureAssert.IsFalse(e.CanTrade); PureAssert.Throws<InvalidOperationException>(delegate { e.Buy(Item(0), 1, "b"); }); PureAssert.Throws<InvalidOperationException>(delegate { e.Sell(Item(0), 1, "s"); }); PureAssert.Throws<InvalidOperationException>(delegate { e.PurchaseBlueprint(Item(0), "p"); }); PureAssert.AreEqual(before, e.StateDigest); }); }
            foreach (bool buy in new bool[] { false, true }) { bool b = buy; runner.Add("trade cause replay and conflict " + b, delegate { var e = Engine(1, 10000); string id = Item(0); long paid = b ? e.Buy(id, 1, "key") : e.Sell(id, 1, "key"); e.SetMarket(DiplomacyStance.Tense, -50, CityGovernanceStatus.Normal, false, 300); string before = e.StateDigest; PureAssert.AreEqual(paid, b ? e.Buy(id, 1, "key") : e.Sell(id, 1, "key")); e = CultureTradeEconomyXmlCodec.Read(CultureTradeEconomyXmlCodec.Write(e)); PureAssert.AreEqual(paid, b ? e.Buy(id, 1, "key") : e.Sell(id, 1, "key")); PureAssert.Throws<InvalidOperationException>(delegate { if (b) e.Buy(id, 2, "key"); else e.Sell(Item(1), 1, "key"); }); PureAssert.Throws<InvalidOperationException>(delegate { if (b) e.Sell(id, 1, "key"); else e.Buy(id, 1, "key"); }); PureAssert.AreEqual(before, e.StateDigest); }); }
            foreach (int relation in new int[] { -100, 0, 19, 20, 21, 100 }) { int rel = relation; runner.Add("blueprint relation threshold " + rel, delegate { var e = Engine(1, 10000); e.SetMarket(DiplomacyStance.Neutral, rel, CityGovernanceStatus.Normal, false, 100); string id = Item(0); if (rel < 20) { string before = e.StateDigest; PureAssert.Throws<InvalidOperationException>(delegate { e.PurchaseBlueprint(id, "bp"); }); PureAssert.AreEqual(before, e.StateDigest); } else { long price = e.Quote(id).PlayerBuyPrice; PureAssert.AreEqual(price, e.PurchaseBlueprint(id, "bp")); PureAssert.IsTrue(e.IsBlueprintUnlocked(id)); PureAssert.AreEqual(10000L + price, e.SilverReserve); string before = e.StateDigest; PureAssert.AreEqual(price, e.PurchaseBlueprint(id, "bp")); PureAssert.Throws<InvalidOperationException>(delegate { e.PurchaseBlueprint(id, "other"); }); PureAssert.Throws<InvalidOperationException>(delegate { e.PurchaseBlueprint(Item(1), "bp"); }); PureAssert.AreEqual(before, e.StateDigest); } }); }
            for (int tier = 1; tier <= 4; tier++) { int t = tier; runner.Add("restock deterministic and boundaries tier " + t, delegate { var a = Engine(t, 10000); var b = Engine(t, 10000); string id = Item(0); a.Buy(id, t * 5, "buy"); b.Buy(id, t * 5, "buy"); a.Sell(Item(1), 1, "sell"); b.Sell(Item(1), 1, "sell"); int initial = a.StockOf(id); a.RestockAtDay(4); b.RestockAtDay(4); PureAssert.AreEqual(initial, a.StockOf(id)); a.RestockAtDay(5); b.RestockAtDay(5); PureAssert.AreEqual(initial + t, a.StockOf(id)); a.RestockAtDay(100); b.RestockAtDay(100); PureAssert.AreEqual(t * 10, a.StockOf(id)); PureAssert.AreEqual(a.StateDigest, b.StateDigest); PureAssert.AreEqual(CultureTradeEconomyXmlCodec.Write(a), CultureTradeEconomyXmlCodec.Write(b)); string before = a.StateDigest; PureAssert.Throws<ArgumentOutOfRangeException>(delegate { a.RestockAtDay(99); }); PureAssert.AreEqual(before, a.StateDigest); }); }
            runner.Add("restock replenishes depleted reserve", delegate { var e = Engine(1, 10000); e.Sell(Item(0), 2, "sell"); long depleted = e.SilverReserve; e.RestockAtDay(5); PureAssert.AreEqual(Math.Min(10000L, depleted + 1000), e.SilverReserve); });
            runner.Add("trade XML full round trip and continuation", delegate { string xml = Fixture(); var e = CultureTradeEconomyXmlCodec.Read(xml); PureAssert.AreEqual(xml, CultureTradeEconomyXmlCodec.Write(e)); PureAssert.AreEqual(e.Ledger[1].SilverAmount, e.Buy(Item(0), 2, "buy-1")); PureAssert.Throws<InvalidOperationException>(delegate { e.Buy(Item(0), 1, "buy-1"); }); PureAssert.IsTrue(e.IsBlueprintUnlocked(Item(2))); e.RestockAtDay(10); string next = CultureTradeEconomyXmlCodec.Write(e); PureAssert.AreEqual(next, CultureTradeEconomyXmlCodec.Write(CultureTradeEconomyXmlCodec.Read(next))); });
            string[,] corrupt = new string[,] {
                {"/CultureTradeEconomy", "StateDigest", "bad"}, {"/CultureTradeEconomy", "version", "3"}, {"/CultureTradeEconomy", "city", ""}, {"/CultureTradeEconomy", "culture", "invalid"}, {"/CultureTradeEconomy", "tier", "0"}, {"/CultureTradeEconomy", "tier", "5"}, {"/CultureTradeEconomy", "tier", "02"}, {"/CultureTradeEconomy", "reserve", "-1"}, {"/CultureTradeEconomy", "reserve", "999999999999999999999"}, {"/CultureTradeEconomy", "extra", "x"},
                {"/CultureTradeEconomy/Entry[1]", "sequence", "2"}, {"/CultureTradeEconomy/Entry[1]", "operation", "unknown"}, {"/CultureTradeEconomy/Entry[1]", "cause", "2,101,0,0"}, {"/CultureTradeEconomy/Entry[1]", "cause", "2,20,0,2"}, {"/CultureTradeEconomy/Entry[1]", "item", "unexpected"}, {"/CultureTradeEconomy/Entry[1]", "value", "99"}, {"/CultureTradeEconomy/Entry[1]", "previous", "bad"}, {"/CultureTradeEconomy/Entry[1]", "hash", "bad"}, {"/CultureTradeEconomy/Entry[1]", "extra", "x"},
                {"/CultureTradeEconomy/Entry[2]", "value", "-1"}, {"/CultureTradeEconomy/Entry[2]", "value", "0"}, {"/CultureTradeEconomy/Entry[2]", "value", "999"}, {"/CultureTradeEconomy/Entry[2]", "item", "unknown"}, {"/CultureTradeEconomy/Entry[2]", "cause", ""}, {"/CultureTradeEconomy/Entry[2]", "hash", "bad"}, {"/CultureTradeEconomy/Entry[3]", "cause", "buy-1"}, {"/CultureTradeEconomy/Entry[3]", "sequence", "2"}, {"/CultureTradeEconomy/Entry[4]", "value", "2"}, {"/CultureTradeEconomy/Entry[5]", "value", "-1"}, {"/CultureTradeEconomy/Entry[5]", "value", "01"}
            };
            for (int i = 0; i < corrupt.GetLength(0); i++) { string path = corrupt[i, 0], attribute = corrupt[i, 1], value = corrupt[i, 2]; int n = i; runner.Add("trade XML rejects corruption " + n + " " + attribute, delegate { Reject(Change(Fixture(), path, attribute, value)); }); }
            runner.Add("trade XML rejects duplicated entry", delegate { XmlDocument d = new XmlDocument(); d.LoadXml(Fixture()); d.DocumentElement.AppendChild(d.DocumentElement.FirstChild.CloneNode(true)); Reject(d.OuterXml); });
            runner.Add("trade XML rejects malformed", delegate { Reject("<CultureTradeEconomy>"); });
            runner.Add("trade XML rejects DTD", delegate { Reject("<!DOCTYPE CultureTradeEconomy [<!ENTITY x 'bad'>]><CultureTradeEconomy>&x;</CultureTradeEconomy>"); });
            runner.Add("trade XML rejects unknown element", delegate { Reject(Fixture().Replace("</CultureTradeEconomy>", "<Other /></CultureTradeEconomy>")); });
            runner.Add("trade XML normalizes inter-element whitespace", delegate { string xml = Fixture(); PureAssert.AreEqual(xml, CultureTradeEconomyXmlCodec.Write(CultureTradeEconomyXmlCodec.Read(xml.Replace("<Entry", "\n<Entry")))); });
        }
    }
}
