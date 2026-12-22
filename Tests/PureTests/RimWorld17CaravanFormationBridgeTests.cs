using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class RimWorld17CaravanFormationBridgeTests
    {
        private static CaravanBridgeFormation Formation(decimal capacity, decimal mass, decimal food, decimal demand, decimal travel, decimal buffer)
        {
            return new CaravanBridgeFormation(
                new CaravanBridgePawn[] { new CaravanBridgePawn("colonist", false, capacity, 0m, demand) },
                new CaravanBridgeItem[] { new CaravanBridgeItem("supplies", 1, mass, food, null) }, 0m, travel, buffer);
        }

        private static RimWorld17CaravanFormationBridge Bridge()
        {
            CaravanBridgePawn[] pawns = { new CaravanBridgePawn("colonist & one", false, 100m, 0.1m, 1m), new CaravanBridgePawn("muffalo", true, 80m, 0m, 0.5m) };
            CaravanBridgeItem[] items = { new CaravanBridgeItem("meal", 4, 1m, 2m, null), new CaravanBridgeItem("berries", 3, 0.5m, 1m, 5m) };
            return new RimWorld17CaravanFormationBridge(new CaravanBridgeFormation(pawns, items, 0.2m, 2m, 1m), "starmound", 100, 200);
        }

        private static string Rehash(string xml)
        {
            int start = xml.IndexOf('>') + 1;
            string payload = xml.Substring(start, xml.Length - start - "</bridge>".Length);
            using (SHA256 sha = SHA256.Create())
            {
                string digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
                return "<bridge digest=\"" + digest + "\">" + payload + "</bridge>";
            }
        }

        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("caravan-bridge/" + name, test); };
            for (int i = 0; i < 32; i++)
            {
                int n = i;
                add("mass-boundary-" + n, delegate {
                    decimal capacity = n * 3m;
                    CaravanBridgeAssessment exact = Formation(capacity, capacity, 10m, 1m, 1m, 0m).Assess();
                    PureAssert.AreEqual(capacity, exact.CarryCapacity); PureAssert.AreEqual(capacity, exact.CargoMass);
                    PureAssert.IsFalse(exact.Overloaded); PureAssert.IsTrue(exact.CanDepart);
                    CaravanBridgeAssessment heavy = Formation(capacity, capacity + 0.01m, 10m, 1m, 1m, 0m).Assess();
                    PureAssert.IsTrue(heavy.Overloaded); PureAssert.IsFalse(heavy.CanDepart);
                });
                add("food-boundary-" + n, delegate {
                    decimal travel = n + 1m; decimal required = travel + 0.5m;
                    CaravanBridgeAssessment exact = Formation(100m, 0m, required * 2m, 2m, travel, 0.5m).Assess();
                    PureAssert.AreEqual((decimal?)required, exact.FoodDays); PureAssert.AreEqual(required, exact.RequiredFoodDays);
                    PureAssert.IsTrue(exact.FoodSufficient); PureAssert.IsTrue(exact.CanDepart);
                    CaravanBridgeAssessment shortFood = Formation(100m, 0m, required * 2m - 0.01m, 2m, travel, 0.5m).Assess();
                    PureAssert.IsFalse(shortFood.FoodSufficient); PureAssert.IsFalse(shortFood.CanDepart); PureAssert.IsFalse(shortFood.Overloaded);
                });
                add("pack-capacity-" + n, delegate {
                    decimal animalCapacity = n * 2m;
                    CaravanBridgePawn colonist = new CaravanBridgePawn("p", false, 40m, 0.25m, 1m);
                    CaravanBridgePawn animal = new CaravanBridgePawn("a", true, animalCapacity, 0.5m, 0.5m);
                    CaravanBridgeFormation f = new CaravanBridgeFormation(new CaravanBridgePawn[] { colonist, animal }, new CaravanBridgeItem[0], 0.2m, 0m, 0m);
                    CaravanBridgeAssessment a = f.Assess();
                    PureAssert.AreEqual((30m + animalCapacity * 0.5m) * 0.8m, a.CarryCapacity);
                    PureAssert.AreEqual(1.5m, a.NutritionPerDay); PureAssert.IsTrue(f.Pawns[1].PackAnimal);
                    PureAssert.IsFalse(a.FoodDays == null); PureAssert.IsTrue(a.CanDepart);
                });
                add("settlement-replay-" + n, delegate {
                    RimWorld17CaravanFormationBridge b = Bridge(); long delta = n + 1;
                    CaravanSettlementReceipt first = b.Settle("first", "trade", delta);
                    b.Settle("second", "other", -1);
                    CaravanSettlementReceipt replay = b.Settle("first", "trade", delta);
                    PureAssert.IsTrue(Object.ReferenceEquals(first, replay)); PureAssert.AreEqual(delta, replay.CaravanDelta);
                    PureAssert.AreEqual(100L + delta, replay.CaravanBalance); PureAssert.AreEqual(200L - delta, replay.MarketBalance);
                    PureAssert.AreEqual(99L + delta, b.CaravanSilver); PureAssert.AreEqual(201L - delta, b.MarketSilver);
                    PureAssert.AreEqual(2, b.Receipts.Count);
                    RimWorld17CaravanFormationBridge copy = CaravanBridgeXmlCodec.Read(CaravanBridgeXmlCodec.Write(b));
                    CaravanSettlementReceipt loaded = copy.Settle("first", "trade", delta);
                    PureAssert.AreEqual(delta, loaded.CaravanDelta); PureAssert.AreEqual(first.CaravanBalance, loaded.CaravanBalance);
                    PureAssert.AreEqual(b.CaravanSilver, copy.CaravanSilver); PureAssert.AreEqual(2, copy.Receipts.Count);
                });
            }
            add("empty-and-zero-demand", delegate {
                CaravanBridgeAssessment empty = new CaravanBridgeFormation(new CaravanBridgePawn[0], new CaravanBridgeItem[0], 0m, 1m, 0m).Assess();
                PureAssert.IsFalse(empty.CanDepart); PureAssert.IsTrue(empty.FoodSufficient); PureAssert.IsTrue(empty.FoodDays == null);
                CaravanBridgeAssessment noDemand = Formation(10m, 0m, 0m, 0m, 10m, 2m).Assess();
                PureAssert.IsTrue(noDemand.FoodDays == null); PureAssert.IsTrue(noDemand.FoodSufficient); PureAssert.IsTrue(noDemand.CanDepart);
            });
            add("spoilage-strict-horizon", delegate {
                CaravanBridgePawn[] p = { new CaravanBridgePawn("p", false, 50m, 0m, 1m) };
                CaravanBridgeItem[] items = { new CaravanBridgeItem("fresh", 2, 1m, 3m, 3.01m), new CaravanBridgeItem("boundary", 3, 2m, 5m, 3m), new CaravanBridgeItem("never", 1, 1m, 2m, null) };
                CaravanBridgeAssessment a = new CaravanBridgeFormation(p, items, 0m, 2m, 1m).Assess();
                PureAssert.AreEqual(9m, a.CargoMass); PureAssert.AreEqual(8m, a.UsableNutrition); PureAssert.AreEqual((decimal?)8m, a.FoodDays); PureAssert.IsTrue(a.CanDepart);
            });
            add("settlement-conflicts-and-insufficient-funds", delegate {
                RimWorld17CaravanFormationBridge b = Bridge(); b.Settle("one", "trade", 20);
                PureAssert.Throws<InvalidOperationException>(delegate { b.Settle("one", "other", 20); });
                PureAssert.Throws<InvalidOperationException>(delegate { b.Settle("one", "trade", 21); });
                PureAssert.Throws<InvalidOperationException>(delegate { b.Settle("two", "trade", 181); });
                PureAssert.Throws<InvalidOperationException>(delegate { b.Settle("two", "trade", -121); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { b.Settle("two", "trade", 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { b.Settle("two", "trade", Int64.MinValue); });
                PureAssert.AreEqual(120L, b.CaravanSilver); PureAssert.AreEqual(180L, b.MarketSilver); PureAssert.AreEqual(1, b.Receipts.Count);
            });
            add("settlement-overflow-atomic", delegate {
                RimWorld17CaravanFormationBridge b = new RimWorld17CaravanFormationBridge(Formation(1m, 0m, 0m, 0m, 0m, 0m), "forge", Int64.MaxValue, 1);
                PureAssert.Throws<OverflowException>(delegate { b.Settle("one", "trade", 1); });
                PureAssert.AreEqual(Int64.MaxValue, b.CaravanSilver); PureAssert.AreEqual(1L, b.MarketSilver); PureAssert.AreEqual(0, b.Receipts.Count);
            });
            add("defensive-snapshot", delegate {
                List<CaravanBridgePawn> p = new List<CaravanBridgePawn>(); p.Add(new CaravanBridgePawn("p", false, 10m, 0m, 0m));
                List<CaravanBridgeItem> i = new List<CaravanBridgeItem>(); i.Add(new CaravanBridgeItem("i", 1, 1m, 0m, null));
                CaravanBridgeFormation f = new CaravanBridgeFormation(p, i, 0m, 0m, 0m); p.Clear(); i.Clear();
                PureAssert.AreEqual(1, f.Pawns.Count); PureAssert.AreEqual(1, f.Items.Count);
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<CaravanBridgePawn>)f.Pawns).Clear(); });
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<CaravanBridgeItem>)f.Items).Clear(); });
            });
            string[] cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
            for (int c = 0; c < cultures.Length; c++)
            {
                string culture = cultures[c];
                add("roundtrip-culture-" + culture, delegate {
                    RimWorld17CaravanFormationBridge original = Bridge();
                    RimWorld17CaravanFormationBridge b = new RimWorld17CaravanFormationBridge(original.Formation, culture, 100, 200);
                    b.Settle("sale", "trade&1", 25); b.Settle("purchase", "trade2", -10);
                    string xml = CaravanBridgeXmlCodec.Write(b); RimWorld17CaravanFormationBridge copy = CaravanBridgeXmlCodec.Read(xml);
                    PureAssert.AreEqual(xml, CaravanBridgeXmlCodec.Write(copy)); PureAssert.AreEqual(culture, copy.CultureKey);
                    PureAssert.AreEqual(115L, copy.CaravanSilver); PureAssert.AreEqual(185L, copy.MarketSilver); PureAssert.AreEqual(2, copy.Receipts.Count);
                    PureAssert.AreEqual(b.Formation.Assess().CarryCapacity, copy.Formation.Assess().CarryCapacity);
                    PureAssert.AreEqual(b.Formation.Assess().UsableNutrition, copy.Formation.Assess().UsableNutrition);
                    PureAssert.AreEqual("colonist & one", copy.Formation.Pawns[0].Id); PureAssert.AreEqual("trade&1", copy.Receipts[0].TradeKey);
                });
            }
            RimWorld17CaravanFormationBridge fixture = Bridge(); fixture.Settle("sale", "trade", 25);
            string valid = CaravanBridgeXmlCodec.Write(fixture);
            string[,] changes = {
                { "culture=\"starmound\"", "culture=\"forge\"" }, { "caravanSilver=\"100\"", "caravanSilver=\"101\"" },
                { "marketSilver=\"200\"", "marketSilver=\"201\"" }, { "weather=\"0.2\"", "weather=\"0.3\"" },
                { "travel=\"2\"", "travel=\"3\"" }, { "buffer=\"1\"", "buffer=\"2\"" },
                { "animal=\"true\"", "animal=\"false\"" }, { "capacity=\"100\"", "capacity=\"99\"" },
                { "injury=\"0.1\"", "injury=\"0.2\"" }, { "count=\"4\"", "count=\"5\"" },
                { "mass=\"0.5\"", "mass=\"0.6\"" }, { "spoil=\"5\"", "spoil=\"6\"" },
                { "delta=\"25\"", "delta=\"26\"" }, { "cause=\"sale\"", "cause=\"other\"" },
                { "trade=\"trade\"", "trade=\"other\"" }, { "version=\"1\"", "version=\"2\"" },
                { "<pawn ", "<pawn extra=\"x\" " }, { "<caravan ", "<caravan extra=\"x\" " },
                { "<bridge ", "<bridge extra=\"x\" " }, { "</caravan>", "<unknown /></caravan>" },
                { "</caravan>", "<!--comment--></caravan>" }, { "animal=\"true\"", "animal=\"True\"" },
                { "count=\"4\"", "count=\"04\"" }, { "travel=\"2\"", "travel=\"2.0\"" },
                { "spoil=\"never\"", "spoil=\"0\"" }, { "digest=\"", "digest=\"0" },
                { "<bridge", "<?xml version=\"1.0\"?><bridge" },
                { "<bridge", "<!DOCTYPE bridge [<!ENTITY e SYSTEM 'file:///secret'>]><bridge" }
            };
            for (int k = 0; k < changes.GetLength(0); k++)
            {
                int index = k;
                add("xml-tamper-" + index, delegate {
                    PureAssert.IsTrue(valid.Contains(changes[index, 0]));
                    string altered = valid.Replace(changes[index, 0], changes[index, 1]);
                    PureAssert.Throws<Exception>(delegate { CaravanBridgeXmlCodec.Read(altered); });
                });
            }
            add("xml-rehashed-noncanonical", delegate {
                string altered = Rehash(valid.Replace("travel=\"2\"", "travel=\"2.0\""));
                PureAssert.Throws<FormatException>(delegate { CaravanBridgeXmlCodec.Read(altered); });
            });
            add("xml-rehashed-duplicate-receipt", delegate {
                string receipt = "<receipt cause=\"sale\" trade=\"trade\" delta=\"25\" />";
                PureAssert.IsTrue(valid.Contains(receipt));
                string altered = Rehash(valid.Replace(receipt, receipt + receipt));
                PureAssert.Throws<FormatException>(delegate { CaravanBridgeXmlCodec.Read(altered); });
            });
            add("invalid-inputs", delegate {
                PureAssert.Throws<ArgumentException>(delegate { new CaravanBridgePawn(" ", false, 1m, 0m, 0m); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new CaravanBridgePawn("p", false, 1m, 1.01m, 0m); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new CaravanBridgeItem("i", 0, 0m, 0m, null); });
                PureAssert.Throws<ArgumentException>(delegate { new RimWorld17CaravanFormationBridge(Formation(1m, 0m, 0m, 0m, 0m, 0m), "unknown", 0, 0); });
                CaravanBridgePawn p = new CaravanBridgePawn("p", false, 1m, 0m, 0m);
                PureAssert.Throws<ArgumentException>(delegate { new CaravanBridgeFormation(new CaravanBridgePawn[] { p, p }, new CaravanBridgeItem[0], 0m, 0m, 0m); });
            });
        }
    }
}
