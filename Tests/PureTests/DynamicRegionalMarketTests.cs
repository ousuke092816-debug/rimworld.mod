using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class DynamicRegionalMarketTests
    {
        private static readonly int[] Supply = { 140, 100, 70, 45 };
        private static readonly int[] Demand = { 85, 100, 125, 160 };

        private static string Id(int nation, int condition)
        {
            return "C" + nation.ToString(CultureInfo.InvariantCulture) + "_" + condition.ToString(CultureInfo.InvariantCulture);
        }

        private static List<RegionalMarketCity> Cities(int shift)
        {
            List<RegionalMarketCity> cities = new List<RegionalMarketCity>();
            for (int n = 5; n >= 0; n--)
                for (int c = 3; c >= 0; c--)
                    cities.Add(new RegionalMarketCity(Id(n, c), (RegionalMarketNation)n, (RegionalMarketCondition)((c + shift) % 4)));
            return cities;
        }

        private static DynamicRegionalMarketModel Market(long price, int day, int shift)
        {
            return new DynamicRegionalMarketModel("Steel", price, day, Cities(shift));
        }

        private static void CheckQuote(RegionalMarketPriceSnapshot quote, int nation, int condition, long reference, int day)
        {
            long numerator = reference * Demand[condition];
            long denominator = Supply[condition] * 100L;
            long expectedBuy = Math.Max(reference + 1, (numerator * 115 + denominator - 1) / denominator);
            long expectedSell = Math.Min(reference - 1, numerator * 85 / denominator);
            PureAssert.AreEqual(day, quote.Day);
            PureAssert.AreEqual((RegionalMarketNation)nation, quote.Nation);
            PureAssert.AreEqual((RegionalMarketCondition)condition, quote.Condition);
            PureAssert.AreEqual(Supply[condition], quote.SupplyPercent);
            PureAssert.AreEqual(Demand[condition], quote.DemandPercent);
            PureAssert.AreEqual(expectedBuy, quote.PlayerBuyPrice);
            PureAssert.AreEqual(expectedSell, quote.PlayerSellPrice);
            PureAssert.IsTrue(quote.PlayerBuyPrice > reference);
            PureAssert.IsTrue(quote.PlayerSellPrice < reference);
            PureAssert.IsTrue(quote.PlayerSellPrice >= 0);
        }

        private static string Rehash(string xml)
        {
            int start = xml.IndexOf("<market ", StringComparison.Ordinal);
            int end = xml.LastIndexOf("</market>", StringComparison.Ordinal) + "</market>".Length;
            string payload = xml.Substring(start, end - start);
            byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            return "<dynamicRegionalMarket digest=\"" + BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant() + "\">" + payload + "</dynamicRegionalMarket>";
        }

        private static void Reject(string xml)
        {
            try { DynamicRegionalMarketXmlCodec.Deserialize(xml); }
            catch (ArgumentException) { return; }
            catch (FormatException) { return; }
            catch (OverflowException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Invalid XML was accepted");
        }

        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("regional-market/" + name, test); };
            long[] prices = { 1L, 2L, 7L, 100L, 999999999L, 1000000000L };
            for (int n = 0; n < 6; n++) for (int c = 0; c < 4; c++) for (int p = 0; p < prices.Length; p++)
            {
                int nation = n; int condition = c; long reference = prices[p];
                add("quote-" + n + "-" + c + "-" + reference, delegate {
                    DynamicRegionalMarketModel market = Market(reference, 60, 0);
                    RegionalMarketPriceSnapshot quote = market.Quote(Id(nation, condition));
                    PureAssert.AreEqual(Id(nation, condition), quote.CityId);
                    CheckQuote(quote, nation, condition, reference, 60);
                });
            }
            foreach (long value in prices)
            {
                long reference = value;
                add("all-pairs-" + reference, delegate {
                    DynamicRegionalMarketModel market = Market(reference, 1, 0);
                    IList<RegionalMarketPriceSnapshot> quotes = market.Snapshot();
                    PureAssert.AreEqual(24, quotes.Count);
                    foreach (RegionalMarketPriceSnapshot buy in quotes)
                        foreach (RegionalMarketPriceSnapshot sell in quotes)
                            PureAssert.IsTrue(sell.PlayerSellPrice < buy.PlayerBuyPrice);
                });
            }
            for (int n = 0; n < 6; n++) for (int c = 0; c < 4; c++)
            {
                int nation = n; int slot = c;
                add("seasons-" + n + "-" + c, delegate {
                    DynamicRegionalMarketModel a = Market(137, 0, 0);
                    DynamicRegionalMarketModel b = Market(137, 0, 0);
                    string initial = a.StateDigest;
                    for (int season = 1; season <= 8; season++)
                    {
                        DynamicRegionalMarketModel previous = a;
                        string oldDigest = previous.StateDigest;
                        a = a.Advance(season * 15, Cities(season % 4));
                        b = b.Advance(season * 15, Cities(season % 4));
                        PureAssert.AreEqual(a.StateDigest, b.StateDigest);
                        PureAssert.AreEqual(oldDigest, previous.StateDigest);
                        PureAssert.AreEqual((season - 1) * 15, previous.Day);
                        CheckQuote(a.Quote(Id(nation, slot)), nation, (slot + season) % 4, 137, season * 15);
                        IList<RegionalMarketPriceSnapshot> all = a.Snapshot();
                        foreach (RegionalMarketPriceSnapshot buy in all)
                            foreach (RegionalMarketPriceSnapshot sell in all)
                                PureAssert.IsTrue(sell.PlayerSellPrice < buy.PlayerBuyPrice);
                    }
                    PureAssert.AreNotEqual(initial, a.StateDigest);
                });
            }
            for (int i = 0; i < 24; i++)
            {
                int seed = i;
                add("xml-roundtrip-" + i, delegate {
                    DynamicRegionalMarketModel original = Market(prices[seed % prices.Length], seed * 15, seed % 4);
                    string xml = DynamicRegionalMarketXmlCodec.Serialize(original);
                    DynamicRegionalMarketModel copy = DynamicRegionalMarketXmlCodec.Deserialize(xml);
                    PureAssert.AreEqual(xml, DynamicRegionalMarketXmlCodec.Serialize(copy));
                    PureAssert.AreEqual(original.StateDigest, copy.StateDigest);
                    PureAssert.AreEqual(original.Day, copy.Day);
                    PureAssert.AreEqual(original.ReferencePrice, copy.ReferencePrice);
                    PureAssert.AreEqual(original.CommodityId, copy.CommodityId);
                    for (int n = 0; n < 6; n++) for (int c = 0; c < 4; c++)
                    {
                        RegionalMarketPriceSnapshot q = copy.Quote(Id(n, c));
                        CheckQuote(q, n, (c + seed) % 4, original.ReferencePrice, original.Day);
                    }
                    DynamicRegionalMarketModel nextA = original.Advance(original.Day + 15, Cities((seed + 1) % 4));
                    DynamicRegionalMarketModel nextB = copy.Advance(copy.Day + 15, Cities((seed + 1) % 4));
                    PureAssert.AreEqual(nextA.StateDigest, nextB.StateDigest);
                });
            }
            string sample = DynamicRegionalMarketXmlCodec.Serialize(Market(100, 15, 0));
            string[] tampered = {
                "", "<broken", "<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///secret'>]><x>&e;</x>",
                sample.Replace("dynamicRegionalMarket", "other"),
                sample.Replace("digest=\"", "digest=\"0"),
                sample.Replace("digest=\"", "extra=\"1\" digest=\""),
                sample.Replace("<market ", "<market extra=\"1\" "),
                sample.Replace("version=\"1\"", "version=\"2\""),
                sample.Replace("commodity=\"Steel\"", "commodity=\"Wood\""),
                sample.Replace("reference=\"100\"", "reference=\"101\""),
                sample.Replace("day=\"15\"", "day=\"16\""),
                sample.Replace("id=\"C0_0\"", "id=\"C0_1\""),
                sample.Replace("nation=\"0\"", "nation=\"1\""),
                sample.Replace("condition=\"0\"", "condition=\"1\""),
                sample.Replace("<city ", "<city extra=\"x\" "),
                sample.Replace("<city ", "<town "),
                sample.Replace(" />", "></city>"),
                sample.Replace("</market>", "<unknown /></market>"),
                sample.Replace("</market>", "text</market>"),
                sample.Replace("</market>", "<!-- comment --></market>"),
                sample.Replace("<market ", "\n<market "),
                "<?xml version=\"1.0\"?>" + sample,
                sample + " ",
                sample.Replace("reference=\"100\"", "reference=\"0100\""),
                sample.Replace("day=\"15\"", "day=\"+15\""),
                sample.Replace("day=\"15\"", "day=\"-1\""),
                sample.Replace("day=\"15\"", "day=\"999999999999\""),
                sample.Replace("reference=\"100\"", "reference=\"0\""),
                sample.Replace("reference=\"100\"", "reference=\"1000000001\""),
                sample.Replace("nation=\"0\"", "nation=\"6\""),
                sample.Replace("condition=\"0\"", "condition=\"4\""),
                sample.Replace("id=\"C0_0\"", "id=\"bad id\""),
                sample.Replace("commodity=\"Steel\"", "commodity=\"\""),
                sample.Replace("<city id=\"C0_0\" nation=\"0\" condition=\"0\" />", ""),
                sample.Replace("<city id=\"C0_0\" nation=\"0\" condition=\"0\" />", "<city id=\"C0_0\" nation=\"0\" condition=\"0\" /><city id=\"C0_0\" nation=\"0\" condition=\"0\" />")
            };
            for (int i = 0; i < tampered.Length; i++)
            {
                int index = i; string invalid = tampered[i];
                add("xml-tamper-" + index, delegate { PureAssert.AreNotEqual(sample, invalid); Reject(invalid); });
            }
            string[] forged = {
                sample.Replace("reference=\"100\"", "reference=\"0\""),
                sample.Replace("reference=\"100\"", "reference=\"1000000001\""),
                sample.Replace("day=\"15\"", "day=\"-1\""),
                sample.Replace("nation=\"0\"", "nation=\"6\""),
                sample.Replace("condition=\"0\"", "condition=\"4\""),
                sample.Replace("id=\"C0_0\"", "id=\"C0_1\""),
                sample.Replace("id=\"C0_0\"", "id=\"bad id\""),
                sample.Replace("commodity=\"Steel\"", "commodity=\"\""),
                sample.Replace("<market ", "<market extra=\"1\" "),
                sample.Replace("<city ", "<city extra=\"1\" "),
                sample.Replace("reference=\"100\"", "reference=\"0100\""),
                sample.Replace("</market>", "<unknown /></market>")
            };
            for (int i = 0; i < forged.Length; i++)
            {
                int index = i; string invalid = Rehash(forged[i]);
                add("xml-rehashed-invalid-" + index, delegate { Reject(invalid); });
            }
            add("xml-null-and-size", delegate {
                PureAssert.Throws<ArgumentException>(delegate { DynamicRegionalMarketXmlCodec.Deserialize(null); });
                PureAssert.Throws<ArgumentException>(delegate { DynamicRegionalMarketXmlCodec.Deserialize(new string('x', 100001)); });
            });
            add("curves-and-immutability", delegate {
                DynamicRegionalMarketModel market = Market(100, 5, 0);
                string digest = market.StateDigest;
                RegionalMarketCondition[] states = { RegionalMarketCondition.SiegeScarcity, RegionalMarketCondition.BumperHarvest, RegionalMarketCondition.Normal, RegionalMarketCondition.WinterShortage };
                IList<RegionalMarketPriceSnapshot> curve = market.PriceCurve(Id(3, 0), states);
                for (int i = 0; i < states.Length; i++) CheckQuote(curve[i], 3, (int)states[i], 100, 5);
                PureAssert.AreEqual(digest, market.StateDigest);
                PureAssert.Throws<NotSupportedException>(delegate { market.Cities.Clear(); });
                PureAssert.Throws<NotSupportedException>(delegate { market.Snapshot().Clear(); });
                PureAssert.Throws<NotSupportedException>(delegate { curve.Clear(); });
                PureAssert.Throws<ArgumentNullException>(delegate { market.PriceCurve(Id(0, 0), null); });
                PureAssert.Throws<ArgumentException>(delegate { market.PriceCurve("missing", states); });
                PureAssert.Throws<ArgumentException>(delegate { market.PriceCurve(Id(0, 0), new RegionalMarketCondition[] { (RegionalMarketCondition)4 }); });
                PureAssert.Throws<ArgumentException>(delegate { market.Quote("missing"); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { market.Advance(5, Cities(0)); });
                PureAssert.AreEqual(digest, market.StateDigest);
            });
            add("constructor-validation", delegate {
                PureAssert.Throws<ArgumentException>(delegate { new RegionalMarketCity("bad id", RegionalMarketNation.Forge, RegionalMarketCondition.Normal); });
                PureAssert.Throws<ArgumentException>(delegate { new RegionalMarketCity(new string('x', 65), RegionalMarketNation.Forge, RegionalMarketCondition.Normal); });
                PureAssert.Throws<ArgumentException>(delegate { new RegionalMarketCity("x", (RegionalMarketNation)6, RegionalMarketCondition.Normal); });
                PureAssert.Throws<ArgumentException>(delegate { new RegionalMarketCity("x", RegionalMarketNation.Forge, (RegionalMarketCondition)(-1)); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Market(0, 0, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Market(1000000001L, 0, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Market(1, -1, 0); });
                PureAssert.Throws<ArgumentNullException>(delegate { new DynamicRegionalMarketModel("x", 1, 0, null); });
                PureAssert.Throws<ArgumentException>(delegate { new DynamicRegionalMarketModel("x", 1, 0, new RegionalMarketCity[0]); });
                List<RegionalMarketCity> duplicate = Cities(0); duplicate.Add(duplicate[0]);
                PureAssert.Throws<ArgumentException>(delegate { new DynamicRegionalMarketModel("x", 1, 0, duplicate); });
                List<RegionalMarketCity> missing = Cities(0); missing.RemoveAll(delegate(RegionalMarketCity city) { return city.Nation == RegionalMarketNation.Forge; });
                PureAssert.Throws<ArgumentException>(delegate { new DynamicRegionalMarketModel("x", 1, 0, missing); });
                List<RegionalMarketCity> withNull = Cities(0); withNull.Add(null);
                PureAssert.Throws<ArgumentException>(delegate { new DynamicRegionalMarketModel("x", 1, 0, withNull); });
            });
        }
    }
}
