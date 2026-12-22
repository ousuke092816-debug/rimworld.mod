using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class DelegatedInfrastructureAndFuelTests
    {
        private static void Add(TestSuiteRunner runner, string name, Action action)
        { runner.Add("infrastructure " + name, action); }

        private static string Save(DelegatedInfrastructureAndFuelModel model)
        { return DelegatedInfrastructureXmlCodec.Serialize(model); }

        private static DelegatedInfrastructureAndFuelModel Load(DelegatedInfrastructureAndFuelModel model)
        { return DelegatedInfrastructureXmlCodec.Deserialize(Save(model)); }

        private static DelegatedInfrastructureAndFuelModel Ready(InfrastructureKind kind, int completedTier)
        {
            DelegatedInfrastructureAndFuelModel model = new DelegatedInfrastructureAndFuelModel("site & <one>");
            model.DeliverLocal("steel", "Steel", 200);
            model.DeliverLocal("wood", "Wood", 100);
            for (int tier = 1; tier <= completedTier; tier++)
            {
                model.SetSharedResearch("r" + tier, tier, true);
                model.StartUpgrade("u" + tier, kind, tier);
                model.WorkUpgrade("w" + tier, kind, tier * 3);
            }
            return model;
        }

        private static void UnchangedAfterInvalid(DelegatedInfrastructureAndFuelModel model, Action action)
        {
            string before = Save(model);
            PureAssert.Throws<InvalidOperationException>(action);
            PureAssert.AreEqual(before, Save(model));
        }

        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder result = new StringBuilder();
                foreach (byte b in bytes) result.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        private static XmlElement Body(XmlDocument doc) { return (XmlElement)doc.DocumentElement.FirstChild; }
        private static XmlElement Event(XmlDocument doc, int index) { return (XmlElement)Body(doc).ChildNodes[index]; }

        private static string Change(string xml, Action<XmlDocument> edit, bool rehash)
        {
            XmlDocument doc = new XmlDocument(); doc.LoadXml(xml); edit(doc);
            if (rehash) doc.DocumentElement.SetAttribute("digest", Hash(Body(doc).OuterXml));
            return doc.OuterXml;
        }

        private static void RejectXml(string xml)
        {
            try { DelegatedInfrastructureXmlCodec.Deserialize(xml); }
            catch (InvalidDataException) { return; }
            catch (InvalidOperationException) { return; }
            catch (ArgumentException) { return; }
            catch (FormatException) { return; }
            catch (OverflowException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Invalid XML was accepted");
        }

        private static string Fixture()
        {
            DelegatedInfrastructureAndFuelModel model = Ready(InfrastructureKind.HeatingPlant, 1);
            model.DeliverLocal("fuel", "Fuel", 20);
            model.AdvanceDay("day", InfrastructureSeason.Winter, -21, 6);
            return Save(model);
        }

        private static void Tamper(TestSuiteRunner runner, string name, Action<XmlDocument> change)
        { Add(runner, "XML rejects " + name, delegate { RejectXml(Change(Fixture(), change, true)); }); }

        public static void Register(TestSuiteRunner runner)
        {
            foreach (InfrastructureKind kindValue in Enum.GetValues(typeof(InfrastructureKind)))
            {
                InfrastructureKind kind = kindValue;
                for (int tierValue = 1; tierValue <= 3; tierValue++)
                {
                    int tier = tierValue;
                    string label = kind + " tier " + tier + " ";
                    Add(runner, label + "research gate", delegate {
                        DelegatedInfrastructureAndFuelModel m = Ready(kind, tier - 1);
                        UnchangedAfterInvalid(m, delegate { m.StartUpgrade("blocked", kind, tier); });
                        m.SetSharedResearch("research", tier, true); m.StartUpgrade("blocked", kind, tier);
                        PureAssert.AreEqual(tier, m.PendingTier(kind));
                    });
                    Add(runner, label + "steel gate", delegate {
                        DelegatedInfrastructureAndFuelModel m = new DelegatedInfrastructureAndFuelModel("steel gate");
                        for (int i = 1; i < tier; i++) { m.SetSharedResearch("r" + i, i, true); m.DeliverLocal("s" + i, "Steel", i * 20); m.DeliverLocal("v" + i, "Wood", i * 10); m.StartUpgrade("u" + i, kind, i); m.WorkUpgrade("w" + i, kind, i * 3); }
                        m.SetSharedResearch("r", tier, true); m.DeliverLocal("s", "Steel", tier * 20 - 1); m.DeliverLocal("v", "Wood", tier * 10);
                        UnchangedAfterInvalid(m, delegate { m.StartUpgrade("u", kind, tier); });
                        m.DeliverLocal("extra", "Steel", 1); m.StartUpgrade("u", kind, tier);
                        PureAssert.AreEqual(0, m.LocalStock("Steel")); PureAssert.AreEqual(0, m.LocalStock("Wood"));
                    });
                    Add(runner, label + "wood gate", delegate {
                        DelegatedInfrastructureAndFuelModel m = new DelegatedInfrastructureAndFuelModel("wood gate");
                        for (int i = 1; i < tier; i++) { m.SetSharedResearch("r" + i, i, true); m.DeliverLocal("s" + i, "Steel", i * 20); m.DeliverLocal("v" + i, "Wood", i * 10); m.StartUpgrade("u" + i, kind, i); m.WorkUpgrade("w" + i, kind, i * 3); }
                        m.SetSharedResearch("r", tier, true); m.DeliverLocal("s", "Steel", tier * 20); m.DeliverLocal("v", "Wood", tier * 10 - 1);
                        UnchangedAfterInvalid(m, delegate { m.StartUpgrade("u", kind, tier); });
                        m.DeliverLocal("extra", "Wood", 1); m.StartUpgrade("u", kind, tier);
                        PureAssert.AreEqual(0, m.LocalStock("Steel")); PureAssert.AreEqual(0, m.LocalStock("Wood"));
                    });
                    Add(runner, label + "exact cost and partial work", delegate {
                        DelegatedInfrastructureAndFuelModel m = Ready(kind, tier - 1);
                        m.SetSharedResearch("r", tier, true); int steel = m.LocalStock("Steel"), wood = m.LocalStock("Wood");
                        m.StartUpgrade("u", kind, tier);
                        PureAssert.AreEqual(steel - tier * 20, m.LocalStock("Steel")); PureAssert.AreEqual(wood - tier * 10, m.LocalStock("Wood"));
                        m.WorkUpgrade("partial", kind, tier * 3 - 1); PureAssert.AreEqual(tier - 1, m.Tier(kind)); PureAssert.AreEqual(1, m.WorkerDaysRemaining(kind));
                        m.WorkUpgrade("finish", kind, 1); PureAssert.AreEqual(tier, m.Tier(kind)); PureAssert.AreEqual(0, m.PendingTier(kind)); PureAssert.AreEqual(0, m.WorkerDaysRemaining(kind));
                    });
                    Add(runner, label + "work overrun rejected", delegate {
                        DelegatedInfrastructureAndFuelModel m = Ready(kind, tier - 1); m.SetSharedResearch("r", tier, true); m.StartUpgrade("u", kind, tier);
                        UnchangedAfterInvalid(m, delegate { m.WorkUpgrade("bad", kind, tier * 3 + 1); });
                    });
                    Add(runner, label + "upgrade replay after reload", delegate {
                        DelegatedInfrastructureAndFuelModel m = Ready(kind, tier - 1); m.SetSharedResearch("r", tier, true); m.StartUpgrade("u", kind, tier); m.WorkUpgrade("work", kind, tier * 3);
                        m = Load(m); string before = Save(m); m.StartUpgrade("u", kind, tier); m.WorkUpgrade("work", kind, tier * 3); m.SetSharedResearch("r", tier, true);
                        PureAssert.AreEqual(before, Save(m));
                    });
                    Add(runner, label + "pending round trip and continuation", delegate {
                        DelegatedInfrastructureAndFuelModel m = Ready(kind, tier - 1); m.SetSharedResearch("r", tier, true); m.StartUpgrade("u", kind, tier); m.WorkUpgrade("partial", kind, 1);
                        DelegatedInfrastructureAndFuelModel copy = Load(m); PureAssert.AreEqual(Save(m), Save(copy)); PureAssert.AreEqual(tier * 3 - 1, copy.WorkerDaysRemaining(kind));
                        m.WorkUpgrade("finish", kind, tier * 3 - 1); copy.WorkUpgrade("finish", kind, tier * 3 - 1); PureAssert.AreEqual(Save(m), Save(copy));
                    });
                    Add(runner, label + "pending blocks second upgrade", delegate {
                        DelegatedInfrastructureAndFuelModel m = Ready(kind, tier - 1); m.SetSharedResearch("r", tier, true); m.StartUpgrade("u", kind, tier);
                        UnchangedAfterInvalid(m, delegate { m.StartUpgrade("other", kind, tier); });
                    });
                }
                Add(runner, kind + " power demand", delegate {
                    DelegatedInfrastructureAndFuelModel m = Ready(kind, 3);
                    int[] perTier = { 1, 2, 2, 0, 2, 1 };
                    InfrastructureDailyBalance b = m.PreviewDay(InfrastructureSeason.Summer, 10, 100);
                    PureAssert.AreEqual(perTier[(int)kind] * 3, b.PowerDemand);
                    PureAssert.AreEqual(kind == InfrastructureKind.HeatingPlant ? 6 : 0, b.FuelDemand);
                });
            }

            foreach (InfrastructureSeason seasonValue in Enum.GetValues(typeof(InfrastructureSeason)))
                foreach (int temperatureValue in new int[] { -100, -21, -20, -1, 0, 100 })
                    for (int tierValue = 1; tierValue <= 3; tierValue++)
                    {
                        InfrastructureSeason season = seasonValue; int temperature = temperatureValue, tier = tierValue;
                        Add(runner, "heating " + season + " " + temperature + " tier " + tier, delegate {
                            DelegatedInfrastructureAndFuelModel m = Ready(InfrastructureKind.HeatingPlant, tier); m.DeliverLocal("fuel", "Fuel", 100);
                            int demand = tier * ((season == InfrastructureSeason.Winter ? 4 : 2) + (temperature < 0 ? 1 : 0) + (temperature < -20 ? 1 : 0));
                            string before = Save(m); InfrastructureDailyBalance b = m.PreviewDay(season, temperature, demand);
                            PureAssert.AreEqual(demand, b.PowerDemand); PureAssert.AreEqual(demand, b.FuelDemand); PureAssert.AreEqual(demand, b.FuelConsumed);
                            PureAssert.AreEqual(100 - demand, b.FuelRemaining); PureAssert.IsTrue(b.HeatingOperational); PureAssert.IsFalse(b.PowerShortage);
                            PureAssert.IsFalse(b.LowFuelAlert); PureAssert.IsFalse(b.HypothermiaAlert); PureAssert.AreEqual(before, Save(m));
                        });
                    }

            for (int amountValue = 0; amountValue <= 20; amountValue++)
            {
                int amount = amountValue;
                Add(runner, "winter fuel conservation " + amount, delegate {
                    DelegatedInfrastructureAndFuelModel m = Ready(InfrastructureKind.HeatingPlant, 1); if (amount > 0) m.DeliverLocal("fuel", "Fuel", amount);
                    InfrastructureDailyBalance b = m.AdvanceDay("day", InfrastructureSeason.Winter, -21, 6); int consumed = Math.Min(amount, 6);
                    PureAssert.AreEqual(6, b.FuelDemand); PureAssert.AreEqual(consumed, b.FuelConsumed); PureAssert.AreEqual(amount - consumed, b.FuelRemaining);
                    PureAssert.AreEqual(amount, b.FuelConsumed + m.LocalStock("Fuel")); PureAssert.AreEqual(amount >= 6, b.HeatingOperational);
                    PureAssert.AreEqual(amount - consumed <= 12, b.LowFuelAlert); PureAssert.AreEqual(!b.HeatingOperational || b.LowFuelAlert, b.HypothermiaAlert);
                    PureAssert.AreEqual(1, m.Day); PureAssert.AreEqual(Save(m), Save(Load(m)));
                });
            }

            Add(runner, "power shortage preserves fuel", delegate { DelegatedInfrastructureAndFuelModel m = Ready(InfrastructureKind.HeatingPlant, 1); m.DeliverLocal("fuel", "Fuel", 40); InfrastructureDailyBalance b = m.AdvanceDay("day", InfrastructureSeason.Winter, -21, 5); PureAssert.IsTrue(b.PowerShortage); PureAssert.IsFalse(b.HeatingOperational); PureAssert.IsTrue(b.HypothermiaAlert); PureAssert.AreEqual(0, b.FuelConsumed); PureAssert.AreEqual(40, m.LocalStock("Fuel")); });
            Add(runner, "no heater in freezing weather", delegate { DelegatedInfrastructureAndFuelModel m = new DelegatedInfrastructureAndFuelModel("site"); InfrastructureDailyBalance b = m.PreviewDay(InfrastructureSeason.Winter, -1, 0); PureAssert.AreEqual(0, b.FuelDemand); PureAssert.IsFalse(b.LowFuelAlert); PureAssert.IsTrue(b.HypothermiaAlert); });
            Add(runner, "fuel exhaustion over multiple days", delegate { DelegatedInfrastructureAndFuelModel m = Ready(InfrastructureKind.HeatingPlant, 1); m.DeliverLocal("fuel", "Fuel", 16); int consumed = 0; for (int i = 0; i < 4; i++) consumed += m.AdvanceDay("day" + i, InfrastructureSeason.Winter, -21, 6).FuelConsumed; PureAssert.AreEqual(16, consumed); PureAssert.AreEqual(0, m.LocalStock("Fuel")); PureAssert.AreEqual(4, m.Day); });
            Add(runner, "day replay rejected without mutation after reload", delegate { DelegatedInfrastructureAndFuelModel m = Ready(InfrastructureKind.HeatingPlant, 1); m.DeliverLocal("fuel", "Fuel", 20); m.AdvanceDay("day", InfrastructureSeason.Winter, -21, 6); m = Load(m); UnchangedAfterInvalid(m, delegate { m.AdvanceDay("day", InfrastructureSeason.Winter, -21, 6); }); });
            Add(runner, "delivery replay and conflict", delegate { DelegatedInfrastructureAndFuelModel m = new DelegatedInfrastructureAndFuelModel("site"); m.DeliverLocal("d", "Fuel", 5); m = Load(m); string before = Save(m); m.DeliverLocal("d", "Fuel", 5); PureAssert.AreEqual(before, Save(m)); UnchangedAfterInvalid(m, delegate { m.DeliverLocal("d", "Fuel", 6); }); });
            Add(runner, "cross operation key collision", delegate { DelegatedInfrastructureAndFuelModel m = new DelegatedInfrastructureAndFuelModel("site"); m.DeliverLocal("key", "Fuel", 1); UnchangedAfterInvalid(m, delegate { m.SetSharedResearch("key", 1, true); }); });
            Add(runner, "local stock does not cross sites", delegate { DelegatedInfrastructureAndFuelModel a = Ready(InfrastructureKind.Warehouse, 0); DelegatedInfrastructureAndFuelModel b = new DelegatedInfrastructureAndFuelModel("other"); b.SetSharedResearch("r", 1, true); UnchangedAfterInvalid(b, delegate { b.StartUpgrade("u", InfrastructureKind.Warehouse, 1); }); PureAssert.AreEqual(200, a.LocalStock("Steel")); });
            Add(runner, "all infrastructure shares exact stock and power", delegate {
                DelegatedInfrastructureAndFuelModel m = new DelegatedInfrastructureAndFuelModel("site"); m.DeliverLocal("steel", "Steel", 720); m.DeliverLocal("wood", "Wood", 360); m.DeliverLocal("fuel", "Fuel", 100);
                for (int tier = 1; tier <= 3; tier++) { m.SetSharedResearch("r" + tier, tier, true); foreach (InfrastructureKind kind in Enum.GetValues(typeof(InfrastructureKind))) { string key = kind + "-" + tier; m.StartUpgrade("u" + key, kind, tier); m.WorkUpgrade("w" + key, kind, 3 * tier); } }
                PureAssert.AreEqual(0, m.LocalStock("Steel")); PureAssert.AreEqual(0, m.LocalStock("Wood"));
                InfrastructureDailyBalance b = m.AdvanceDay("day", InfrastructureSeason.Winter, -21, 36); PureAssert.AreEqual(36, b.PowerDemand); PureAssert.AreEqual(18, b.FuelConsumed); PureAssert.AreEqual(82, m.LocalStock("Fuel")); PureAssert.IsTrue(b.HeatingOperational);
                DelegatedInfrastructureAndFuelModel copy = Load(m); PureAssert.AreEqual(Save(m), Save(copy)); foreach (InfrastructureKind kind in Enum.GetValues(typeof(InfrastructureKind))) PureAssert.AreEqual(3, copy.Tier(kind));
            });
            Add(runner, "stock overflow atomic", delegate { DelegatedInfrastructureAndFuelModel m = new DelegatedInfrastructureAndFuelModel("site"); m.DeliverLocal("max", "Fuel", Int32.MaxValue); string before = Save(m); PureAssert.Throws<OverflowException>(delegate { m.DeliverLocal("extra", "Fuel", 1); }); PureAssert.AreEqual(before, Save(m)); });
            Add(runner, "skip tier rejected", delegate { DelegatedInfrastructureAndFuelModel m = Ready(InfrastructureKind.Warehouse, 0); m.SetSharedResearch("r", 2, true); UnchangedAfterInvalid(m, delegate { m.StartUpgrade("u", InfrastructureKind.Warehouse, 2); }); });
            Add(runner, "invalid environment", delegate { DelegatedInfrastructureAndFuelModel m = Ready(InfrastructureKind.Warehouse, 0); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.PreviewDay((InfrastructureSeason)4, 0, 0); }); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.PreviewDay(InfrastructureSeason.Winter, -101, 0); }); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.PreviewDay(InfrastructureSeason.Winter, 101, 0); }); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.PreviewDay(InfrastructureSeason.Winter, 0, -1); }); });

            Add(runner, "XML empty state round trip", delegate { DelegatedInfrastructureAndFuelModel m = new DelegatedInfrastructureAndFuelModel("empty"); PureAssert.AreEqual(Save(m), Save(Load(m))); });
            Add(runner, "XML rehashed valid site change is readable", delegate { string xml = Change(Fixture(), delegate(XmlDocument d) { Body(d).SetAttribute("site", "changed"); }, true); PureAssert.AreEqual("changed", DelegatedInfrastructureXmlCodec.Deserialize(xml).SiteId); });
            Add(runner, "XML digest tampering", delegate { RejectXml(Fixture().Replace("digest=\"", "digest=\"0")); });
            Add(runner, "XML valid edit fails old digest", delegate { RejectXml(Change(Fixture(), delegate(XmlDocument d) { Body(d).SetAttribute("site", "other"); }, false)); });
            Add(runner, "XML DTD rejected", delegate { RejectXml("<!DOCTYPE snapshot [<!ENTITY x SYSTEM 'file:///secret'>]>" + Fixture()); });
            Add(runner, "XML malformed rejected", delegate { RejectXml("<snapshot><infrastructure></snapshot>"); });
            Tamper(runner, "wrong version", delegate(XmlDocument d) { Body(d).SetAttribute("version", "2"); });
            Tamper(runner, "empty site", delegate(XmlDocument d) { Body(d).SetAttribute("site", " "); });
            Tamper(runner, "extra root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); });
            Add(runner, "XML rejects missing root digest", delegate { RejectXml(Change(Fixture(), delegate(XmlDocument d) { d.DocumentElement.RemoveAttribute("digest"); }, false)); });
            Tamper(runner, "extra body attribute", delegate(XmlDocument d) { Body(d).SetAttribute("extra", "x"); });
            Tamper(runner, "missing body version", delegate(XmlDocument d) { Body(d).RemoveAttribute("version"); });
            Tamper(runner, "unknown event", delegate(XmlDocument d) { Event(d, 0).SetAttribute("op", "unknown"); });
            Tamper(runner, "unknown item", delegate(XmlDocument d) { Event(d, 0).SetAttribute("arg", "unknown"); });
            Tamper(runner, "zero quantity", delegate(XmlDocument d) { Event(d, 0).SetAttribute("a", "0"); });
            Tamper(runner, "negative quantity", delegate(XmlDocument d) { Event(d, 0).SetAttribute("a", "-1"); });
            Tamper(runner, "delivery unused field b", delegate(XmlDocument d) { Event(d, 0).SetAttribute("b", "1"); });
            Tamper(runner, "delivery unused field c", delegate(XmlDocument d) { Event(d, 0).SetAttribute("c", "1"); });
            Tamper(runner, "missing event attribute", delegate(XmlDocument d) { Event(d, 0).RemoveAttribute("key"); });
            Tamper(runner, "extra event attribute", delegate(XmlDocument d) { Event(d, 0).SetAttribute("extra", "1"); });
            Tamper(runner, "empty event key", delegate(XmlDocument d) { Event(d, 0).SetAttribute("key", ""); });
            Tamper(runner, "invalid integer", delegate(XmlDocument d) { Event(d, 0).SetAttribute("a", "1.5"); });
            Tamper(runner, "integer overflow", delegate(XmlDocument d) { Event(d, 0).SetAttribute("a", "2147483648"); });
            Tamper(runner, "nested event", delegate(XmlDocument d) { Event(d, 0).AppendChild(d.CreateElement("nested")); });
            Tamper(runner, "unknown body child", delegate(XmlDocument d) { Body(d).AppendChild(d.CreateElement("unknown")); });
            Tamper(runner, "duplicate event", delegate(XmlDocument d) { Body(d).AppendChild(Event(d, 0).CloneNode(true)); });
            Tamper(runner, "research invalid flag", delegate(XmlDocument d) { Event(d, 2).SetAttribute("b", "2"); });
            Tamper(runner, "research invalid tier", delegate(XmlDocument d) { Event(d, 2).SetAttribute("a", "4"); });
            Tamper(runner, "research disabled before upgrade", delegate(XmlDocument d) { Event(d, 2).SetAttribute("b", "0"); });
            Tamper(runner, "upgrade invalid kind", delegate(XmlDocument d) { Event(d, 3).SetAttribute("a", "6"); });
            Tamper(runner, "upgrade skipped tier", delegate(XmlDocument d) { Event(d, 3).SetAttribute("b", "2"); });
            Tamper(runner, "upgrade insufficient materials", delegate(XmlDocument d) { Event(d, 0).SetAttribute("a", "1"); });
            Tamper(runner, "work exceeds requirement", delegate(XmlDocument d) { Event(d, 4).SetAttribute("b", "4"); });
            Tamper(runner, "work without upgrade", delegate(XmlDocument d) { Event(d, 3).SetAttribute("op", "work"); });
            Tamper(runner, "invalid season", delegate(XmlDocument d) { Event(d, 6).SetAttribute("a", "4"); });
            Tamper(runner, "invalid temperature", delegate(XmlDocument d) { Event(d, 6).SetAttribute("b", "-101"); });
            Tamper(runner, "negative power", delegate(XmlDocument d) { Event(d, 6).SetAttribute("c", "-1"); });
            Tamper(runner, "event order", delegate(XmlDocument d) { XmlNode e = Event(d, 3); Body(d).RemoveChild(e); Body(d).AppendChild(e); });
        }
    }
}
