using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class DelegatedSeasonalHazardTests
    {
        private static readonly long[] FuelNeed = { 0, 3, 0, 0, 0, 0 };
        private static readonly long[] FoodNeed = { 0, 1, 1, 1, 3, 4 };
        private static readonly long[] MedicineNeed = { 0, 0, 1, 2, 0, 0 };
        private static readonly string[] English = { "No seasonal hazard", "Cold snap", "Heat wave", "Toxic fallout", "Drought", "Blight" };
        private static readonly string[] Japanese = { "季節災害なし", "寒波", "熱波", "有毒降下物", "干ばつ", "病害" };

        private static void Add(TestSuiteRunner runner, string name, Action test)
        { runner.Add("seasonal hazard " + name, test); }

        private static string Save(DelegatedSeasonalHazardModel model)
        { return DelegatedSeasonalHazardXmlCodec.Serialize(model); }

        private static void EqualState(DelegatedSeasonalHazardModel a, DelegatedSeasonalHazardModel b)
        {
            PureAssert.AreEqual(Save(a), Save(b));
            PureAssert.AreEqual(a.StateDigest, b.StateDigest);
            PureAssert.AreEqual(a.Fuel, b.Fuel); PureAssert.AreEqual(a.Food, b.Food); PureAssert.AreEqual(a.Medicine, b.Medicine);
            PureAssert.AreEqual(a.FuelConsumed, b.FuelConsumed); PureAssert.AreEqual(a.FoodConsumed, b.FoodConsumed); PureAssert.AreEqual(a.MedicineConsumed, b.MedicineConsumed);
            PureAssert.AreEqual(a.FuelShortfall, b.FuelShortfall); PureAssert.AreEqual(a.FoodShortfall, b.FoodShortfall); PureAssert.AreEqual(a.MedicineShortfall, b.MedicineShortfall);
            PureAssert.AreEqual(a.CurrentHazard, b.CurrentHazard); PureAssert.AreEqual(a.ConsecutiveHazardDays, b.ConsecutiveHazardDays); PureAssert.AreEqual(a.HealthRiskLevel, b.HealthRiskLevel);
        }

        private static void CheckSupply(long stock, long delivery, long need, long remaining, long consumed, long shortfall)
        {
            long used = Math.Min(stock + delivery, need);
            PureAssert.AreEqual(used, consumed);
            PureAssert.AreEqual(stock + delivery - used, remaining);
            PureAssert.AreEqual(need - used, shortfall);
            PureAssert.IsTrue(remaining >= 0 && consumed >= 0 && shortfall >= 0);
            PureAssert.AreEqual(stock + delivery, remaining + consumed);
        }

        private static void RejectXml(string xml)
        {
            try { DelegatedSeasonalHazardXmlCodec.Deserialize(xml); }
            catch (FormatException) { return; }
            catch (XmlException) { return; }
            catch (OverflowException) { return; }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            throw new Exception("Invalid XML was accepted");
        }

        private static string Fixture()
        {
            DelegatedSeasonalHazardModel m = new DelegatedSeasonalHazardModel(7, 8, 9);
            m.AdvanceDay(SeasonalHazard.ColdSnap, 1, 2, 3);
            m.AdvanceDay(SeasonalHazard.ToxicFallout, 4, 5, 6);
            return Save(m);
        }

        private static void Tamper(TestSuiteRunner runner, string name, Action<XmlDocument> edit)
        {
            Add(runner, "XML rejects " + name, delegate {
                XmlDocument doc = new XmlDocument(); doc.LoadXml(Fixture()); edit(doc); RejectXml(doc.OuterXml);
            });
        }

        private static void TamperRehashed(TestSuiteRunner runner, string name, Action<XmlDocument> edit)
        {
            Add(runner, "XML rejects rehashed " + name, delegate {
                XmlDocument doc = new XmlDocument(); doc.LoadXml(Fixture()); edit(doc);
                doc.DocumentElement.RemoveAttribute("stateDigest");
                byte[] digest;
                using (SHA256 sha = SHA256.Create()) digest = sha.ComputeHash(Encoding.UTF8.GetBytes(doc.OuterXml));
                StringBuilder hash = new StringBuilder();
                foreach (byte value in digest) hash.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                doc.DocumentElement.SetAttribute("stateDigest", hash.ToString());
                RejectXml(doc.OuterXml);
            });
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int kindValue = 0; kindValue < 6; kindValue++)
            {
                int kind = kindValue;
                for (int stockValue = 0; stockValue <= 7; stockValue++)
                {
                    int stock = stockValue;
                    Add(runner, "supply " + kind + " stock " + stock, delegate {
                        DelegatedSeasonalHazardModel m = new DelegatedSeasonalHazardModel(stock, stock, stock);
                        m.AdvanceDay((SeasonalHazard)kind, 0, 0, 0);
                        CheckSupply(stock, 0, FuelNeed[kind], m.Fuel, m.FuelConsumed, m.FuelShortfall);
                        CheckSupply(stock, 0, FoodNeed[kind], m.Food, m.FoodConsumed, m.FoodShortfall);
                        CheckSupply(stock, 0, MedicineNeed[kind], m.Medicine, m.MedicineConsumed, m.MedicineShortfall);
                    });
                    Add(runner, "delivery before drain " + kind + " amount " + stock, delegate {
                        DelegatedSeasonalHazardModel m = new DelegatedSeasonalHazardModel(0, 0, 0);
                        m.AdvanceDay((SeasonalHazard)kind, stock, stock, stock);
                        CheckSupply(0, stock, FuelNeed[kind], m.Fuel, m.FuelConsumed, m.FuelShortfall);
                        CheckSupply(0, stock, FoodNeed[kind], m.Food, m.FoodConsumed, m.FoodShortfall);
                        CheckSupply(0, stock, MedicineNeed[kind], m.Medicine, m.MedicineConsumed, m.MedicineShortfall);
                        PureAssert.AreEqual((long)stock, m.FuelDelivered); PureAssert.AreEqual((long)stock, m.FoodDelivered); PureAssert.AreEqual((long)stock, m.MedicineDelivered);
                    });
                }
                for (int daysValue = 1; daysValue <= 7; daysValue++)
                {
                    int days = daysValue;
                    Add(runner, "alert " + kind + " day " + days, delegate {
                        DelegatedSeasonalHazardModel m = new DelegatedSeasonalHazardModel(0, 0, 0);
                        for (int i = 0; i < days; i++) m.AdvanceDay((SeasonalHazard)kind, 0, 0, 0);
                        SeasonalHazardAlertCard en = m.GetAlert("en"), ja = m.GetAlert("ja");
                        int duration = kind == 0 ? 0 : days;
                        int risk = Math.Min(3, Math.Max(0, duration - 2));
                        PureAssert.AreEqual(English[kind], en.Title); PureAssert.AreEqual(Japanese[kind], ja.Title);
                        PureAssert.IsTrue(en.Message.Length > 0 && ja.Message.Length > 0); PureAssert.AreNotEqual(en.Message, ja.Message);
                        PureAssert.AreEqual(kind >= 1 && kind <= 3, en.PauseOutdoorLabor);
                        PureAssert.AreEqual(en.PauseOutdoorLabor, ja.PauseOutdoorLabor);
                        PureAssert.AreEqual(kind == 0 ? 0 : Math.Max(0, 2 - days), en.GraceDaysRemaining);
                        PureAssert.AreEqual(en.GraceDaysRemaining, ja.GraceDaysRemaining);
                        PureAssert.AreEqual(risk, en.HealthRiskLevel); PureAssert.AreEqual(risk, ja.HealthRiskLevel);
                        PureAssert.AreEqual(duration, m.ConsecutiveHazardDays); PureAssert.AreEqual(risk, m.HealthRiskLevel);
                    });
                }
                for (int nextValue = 0; nextValue < 6; nextValue++)
                {
                    int next = nextValue;
                    Add(runner, "transition " + kind + " to " + next, delegate {
                        DelegatedSeasonalHazardModel m = new DelegatedSeasonalHazardModel(0, 0, 0);
                        for (int i = 0; i < 4; i++) m.AdvanceDay((SeasonalHazard)kind, 0, 0, 0);
                        m.AdvanceDay((SeasonalHazard)next, 0, 0, 0);
                        int duration = next == 0 ? 0 : (next == kind ? 5 : 1);
                        PureAssert.AreEqual((SeasonalHazard)next, m.CurrentHazard);
                        PureAssert.AreEqual(duration, m.ConsecutiveHazardDays);
                        PureAssert.AreEqual(Math.Min(3, Math.Max(0, duration - 2)), m.HealthRiskLevel);
                    });
                }
            }

            for (int seedValue = 0; seedValue < 30; seedValue++)
            {
                int seed = seedValue;
                Add(runner, "XML round trip and continuation " + seed, delegate {
                    DelegatedSeasonalHazardModel m = new DelegatedSeasonalHazardModel(seed % 7, seed % 5, seed % 3);
                    for (int i = 0; i < seed; i++) m.AdvanceDay((SeasonalHazard)((i + seed) % 6), i % 3, i % 4, i % 2);
                    string xml = Save(m); DelegatedSeasonalHazardModel copy = DelegatedSeasonalHazardXmlCodec.Deserialize(xml);
                    EqualState(m, copy);
                    PureAssert.AreEqual(xml, Save(DelegatedSeasonalHazardXmlCodec.Deserialize(Save(copy))));
                    m.AdvanceDay((SeasonalHazard)(seed % 6), 1, 2, 3); copy.AdvanceDay((SeasonalHazard)(seed % 6), 1, 2, 3);
                    EqualState(m, copy);
                });
            }
            Add(runner, "identical calls each advance a day", delegate {
                DelegatedSeasonalHazardModel m = new DelegatedSeasonalHazardModel(20, 20, 20);
                m.AdvanceDay(SeasonalHazard.ColdSnap, 0, 0, 0); string first = Save(m);
                m.AdvanceDay(SeasonalHazard.ColdSnap, 0, 0, 0);
                PureAssert.AreEqual(2, m.Days.Count); PureAssert.AreEqual(6L, m.FuelConsumed);
                PureAssert.AreNotEqual(first, Save(m));
            });
            Add(runner, "read operations are idempotent", delegate {
                DelegatedSeasonalHazardModel m = DelegatedSeasonalHazardXmlCodec.Deserialize(Fixture()); string before = Save(m);
                for (int i = 0; i < 5; i++) { m.GetAlert("en"); m.GetAlert("ja"); PureAssert.AreEqual(before, Save(m)); }
                PureAssert.AreEqual(2, m.Days.Count);
            });
            Add(runner, "accumulated shortage and conservation", delegate {
                DelegatedSeasonalHazardModel m = new DelegatedSeasonalHazardModel(1, 0, 1);
                m.AdvanceDay(SeasonalHazard.ColdSnap, 0, 0, 0); m.AdvanceDay(SeasonalHazard.ToxicFallout, 2, 3, 4);
                PureAssert.AreEqual(2L, m.FuelShortfall); PureAssert.AreEqual(1L, m.FoodShortfall); PureAssert.AreEqual(0L, m.MedicineShortfall);
                PureAssert.AreEqual(m.InitialFuel + m.FuelDelivered, m.Fuel + m.FuelConsumed);
                PureAssert.AreEqual(m.InitialFood + m.FoodDelivered, m.Food + m.FoodConsumed);
                PureAssert.AreEqual(m.InitialMedicine + m.MedicineDelivered, m.Medicine + m.MedicineConsumed);
            });
            Add(runner, "invalid calls are atomic", delegate {
                DelegatedSeasonalHazardModel m = DelegatedSeasonalHazardXmlCodec.Deserialize(Fixture()); string before = Save(m);
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AdvanceDay((SeasonalHazard)(-1), 0, 0, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AdvanceDay((SeasonalHazard)6, 0, 0, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AdvanceDay(SeasonalHazard.None, -1, 0, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AdvanceDay(SeasonalHazard.None, 0, -1, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AdvanceDay(SeasonalHazard.None, 0, 0, -1); });
                PureAssert.AreEqual(before, Save(m));
            });
            Add(runner, "overflow is atomic", delegate {
                DelegatedSeasonalHazardModel m = new DelegatedSeasonalHazardModel(0, 0, Int64.MaxValue); string before = Save(m);
                PureAssert.Throws<OverflowException>(delegate { m.AdvanceDay(SeasonalHazard.ColdSnap, 1, 2, 1); }); PureAssert.AreEqual(before, Save(m));
            });
            Add(runner, "maximum history boundary", delegate {
                DelegatedSeasonalHazardModel m = new DelegatedSeasonalHazardModel(0, 0, 0);
                for (int i = 0; i < DelegatedSeasonalHazardModel.MaximumDays; i++) m.AdvanceDay(SeasonalHazard.None, 0, 0, 0);
                PureAssert.AreEqual(DelegatedSeasonalHazardModel.MaximumDays, m.Days.Count);
                PureAssert.Throws<InvalidOperationException>(delegate { m.AdvanceDay(SeasonalHazard.None, 0, 0, 0); });
                PureAssert.AreEqual(DelegatedSeasonalHazardModel.MaximumDays, m.Days.Count);
            });
            Add(runner, "invalid construction and alert language", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new DelegatedSeasonalHazardModel(-1, 0, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new DelegatedSeasonalHazardModel(0, -1, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new DelegatedSeasonalHazardModel(0, 0, -1); });
                DelegatedSeasonalHazardModel m = new DelegatedSeasonalHazardModel(0, 0, 0);
                PureAssert.Throws<ArgumentException>(delegate { m.GetAlert(null); }); PureAssert.Throws<ArgumentException>(delegate { m.GetAlert("EN"); });
                PureAssert.Throws<NotSupportedException>(delegate { m.Days.Clear(); });
            });

            Tamper(runner, "wrong root", delegate(XmlDocument d) { XmlElement e = d.CreateElement("other"); d.ReplaceChild(e, d.DocumentElement); });
            Tamper(runner, "version", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); });
            Tamper(runner, "missing version", delegate(XmlDocument d) { d.DocumentElement.RemoveAttribute("version"); });
            Tamper(runner, "missing digest", delegate(XmlDocument d) { d.DocumentElement.RemoveAttribute("stateDigest"); });
            Tamper(runner, "modified digest", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("stateDigest", new string('0', 64)); });
            Tamper(runner, "extra root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); });
            Tamper(runner, "root fuel changed", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("fuel", "8"); });
            Tamper(runner, "root food negative", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("food", "-1"); });
            Tamper(runner, "root medicine overflow", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("medicine", "9223372036854775808"); });
            Tamper(runner, "root missing fuel", delegate(XmlDocument d) { d.DocumentElement.RemoveAttribute("fuel"); });
            Tamper(runner, "root leading zero", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("fuel", "07"); });
            Tamper(runner, "root signed number", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("fuel", "+7"); });
            Tamper(runner, "root whitespace number", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("fuel", " 7"); });
            Tamper(runner, "unknown child", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("unknown")); });
            Tamper(runner, "nested day", delegate(XmlDocument d) { d.DocumentElement.FirstChild.AppendChild(d.CreateElement("nested")); });
            Tamper(runner, "day text", delegate(XmlDocument d) { d.DocumentElement.FirstChild.InnerText = "x"; });
            Tamper(runner, "day comment", delegate(XmlDocument d) { d.DocumentElement.PrependChild(d.CreateComment("x")); });
            Tamper(runner, "extra day attribute", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra", "x"); });
            Tamper(runner, "missing day hazard", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).RemoveAttribute("hazard"); });
            Tamper(runner, "unknown hazard", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("hazard", "Storm"); });
            Tamper(runner, "numeric hazard", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("hazard", "1"); });
            Tamper(runner, "hazard casing", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("hazard", "coldsnap"); });
            Tamper(runner, "valid hazard changed", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("hazard", "Blight"); });
            Tamper(runner, "day fuel changed", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("fuel", "2"); });
            Tamper(runner, "day food negative", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("food", "-1"); });
            Tamper(runner, "day medicine invalid", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("medicine", "1.5"); });
            Tamper(runner, "missing day food", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).RemoveAttribute("food"); });
            Tamper(runner, "duplicate day", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.DocumentElement.FirstChild.CloneNode(true)); });
            Tamper(runner, "removed day", delegate(XmlDocument d) { d.DocumentElement.RemoveChild(d.DocumentElement.FirstChild); });
            Tamper(runner, "reordered days", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.DocumentElement.FirstChild); });
            TamperRehashed(runner, "unknown hazard", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("hazard", "Storm"); });
            TamperRehashed(runner, "numeric hazard", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("hazard", "1"); });
            TamperRehashed(runner, "negative root supply", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("food", "-1"); });
            TamperRehashed(runner, "overflow root supply", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("fuel", "9223372036854775808"); });
            TamperRehashed(runner, "negative delivery", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("food", "-1"); });
            TamperRehashed(runner, "extra day attribute", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra", "x"); });
            TamperRehashed(runner, "nested day", delegate(XmlDocument d) { d.DocumentElement.FirstChild.AppendChild(d.CreateElement("nested")); });
            TamperRehashed(runner, "unknown child", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("unknown")); });
            Add(runner, "XML rejects DTD", delegate { RejectXml("<!DOCTYPE seasonalHazards [<!ENTITY x SYSTEM 'file:///secret'>]>" + Fixture()); });
            Add(runner, "XML rejects malformed", delegate { RejectXml("<seasonalHazards><day></seasonalHazards>"); });
            Add(runner, "XML rejects trailing whitespace", delegate { RejectXml(Fixture() + " "); });
            Add(runner, "XML rejects declaration", delegate { RejectXml("<?xml version=\"1.0\"?>" + Fixture()); });
            Add(runner, "XML rejects oversize", delegate { RejectXml(new string('x', 2000001)); });
            Add(runner, "XML rejects null", delegate { PureAssert.Throws<ArgumentNullException>(delegate { DelegatedSeasonalHazardXmlCodec.Deserialize(null); }); PureAssert.Throws<ArgumentNullException>(delegate { DelegatedSeasonalHazardXmlCodec.Serialize(null); }); });
        }
    }
}
