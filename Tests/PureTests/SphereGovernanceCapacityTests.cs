using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class SphereGovernanceCapacityTests
    {
        private static void Add(TestSuiteRunner runner, string name, Action test)
        { runner.Add("sphere governance " + name, test); }

        private static SphereGovernanceCapacityModel Make(int count, bool relay, int distance)
        {
            SphereGovernanceCapacityModel model = new SphereGovernanceCapacityModel();
            model.AddCity("city");
            if (relay) model.AddRelay("relay", "city");
            for (int i = 0; i < count; i++)
                model.AddSite("site" + i.ToString("D3", CultureInfo.InvariantCulture), "city", relay ? "relay" : null, distance, 10m, 2m);
            return model;
        }

        private static void RejectXml(string xml)
        {
            try { SphereGovernanceXmlCodec.Deserialize(xml); }
            catch (FormatException) { return; }
            catch (XmlException) { return; }
            catch (ArgumentException) { return; }
            catch (OverflowException) { return; }
            throw new Exception("Invalid governance XML was accepted");
        }

        private static string Rehash(XmlDocument doc)
        {
            XmlElement root = doc.DocumentElement;
            root.RemoveAttribute("digest");
            string body = doc.OuterXml;
            StringBuilder digest = new StringBuilder();
            using (SHA256 sha = SHA256.Create())
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(body)))
                    digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            root.SetAttribute("digest", digest.ToString());
            return doc.OuterXml;
        }

        private static void Tamper(TestSuiteRunner runner, string element, string attribute, string value, bool rehash)
        {
            Add(runner, "XML rejects " + element + "." + attribute + "=" + value + (rehash ? " with recomputed digest" : " with stale digest"), delegate {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(SphereGovernanceXmlCodec.Serialize(Make(2, true, 100)));
                XmlElement target = element == "root" ? doc.DocumentElement : (XmlElement)doc.DocumentElement.SelectSingleNode(element);
                PureAssert.IsNotNull(target);
                PureAssert.AreNotEqual(value, target.GetAttribute(attribute));
                target.SetAttribute(attribute, value);
                RejectXml(rehash ? Rehash(doc) : doc.OuterXml);
            });
        }

        private static void RoundTrip(SphereGovernanceCapacityModel model)
        {
            string xml = SphereGovernanceXmlCodec.Serialize(model);
            SphereGovernanceCapacityModel copy = SphereGovernanceXmlCodec.Deserialize(xml);
            PureAssert.AreEqual(xml, SphereGovernanceXmlCodec.Serialize(copy));
            PureAssert.AreEqual(model.StateDigest, copy.StateDigest);
            SphereGovernanceSummary a = model.Summarize(), b = copy.Summarize();
            PureAssert.AreEqual(a.DirectCities, b.DirectCities);
            PureAssert.AreEqual(a.RelayHubs, b.RelayHubs);
            PureAssert.AreEqual(a.DelegatedSites, b.DelegatedSites);
            PureAssert.AreEqual(a.Capacity, b.Capacity);
            PureAssert.AreEqual(a.Load, b.Load);
            PureAssert.AreEqual(a.Efficiency, b.Efficiency);
            PureAssert.AreEqual(a.GrossTax, b.GrossTax);
            PureAssert.AreEqual(a.CollectedTax, b.CollectedTax);
            PureAssert.AreEqual(a.Upkeep, b.Upkeep);
            PureAssert.AreEqual(a.Net, b.Net);
            PureAssert.AreEqual(a.GuidanceEnglish, b.GuidanceEnglish);
            PureAssert.AreEqual(a.GuidanceJapanese, b.GuidanceJapanese);
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int i = 1; i <= 50; i++)
            {
                int count = i;
                Add(runner, "unlimited expansion and accounting " + count, delegate {
                    SphereGovernanceSummary s = Make(count, false, 100).Summarize();
                    decimal load = 2m * count;
                    decimal efficiency = load <= 5m ? 1m : 5m / (5m + (load - 5m) / 10m);
                    PureAssert.AreEqual(count, s.DelegatedSites);
                    PureAssert.AreEqual(1, s.DirectCities);
                    PureAssert.AreEqual(0, s.RelayHubs);
                    PureAssert.AreEqual(5m, s.Capacity);
                    PureAssert.AreEqual(load, s.Load);
                    PureAssert.AreEqual(efficiency, s.Efficiency);
                    PureAssert.AreEqual(count * 10m, s.GrossTax);
                    PureAssert.AreEqual(count * 10m * efficiency, s.CollectedTax);
                    PureAssert.AreEqual(count * 2m, s.Upkeep);
                    PureAssert.AreEqual(s.CollectedTax - s.Upkeep, s.Net);
                    PureAssert.IsTrue(s.Efficiency > 0m && s.Efficiency <= 1m);
                });
            }
            for (int i = 0; i < 50; i++)
            {
                int distance = i * 17;
                Add(runner, "relay benefit and distance " + distance, delegate {
                    SphereGovernanceSummary direct = Make(8, false, distance).Summarize();
                    SphereGovernanceSummary relayed = Make(8, true, distance).Summarize();
                    PureAssert.AreEqual(7m, relayed.Capacity);
                    PureAssert.AreEqual(8m * (1m + distance / 200m), relayed.Load);
                    PureAssert.IsTrue(relayed.Load <= direct.Load);
                    PureAssert.IsTrue(relayed.Efficiency > direct.Efficiency);
                    PureAssert.IsTrue(relayed.CollectedTax > direct.CollectedTax);
                    PureAssert.AreEqual(direct.Upkeep, relayed.Upkeep);
                });
            }
            for (int i = 0; i < 30; i++)
            {
                int count = i;
                Add(runner, "XML round trip " + count, delegate {
                    RoundTrip(Make(count, count % 2 == 0, count * 13));
                });
            }
            Add(runner, "empty round trip and guidance", delegate {
                SphereGovernanceCapacityModel m = new SphereGovernanceCapacityModel();
                SphereGovernanceSummary s = m.Summarize();
                PureAssert.AreEqual(0m, s.Capacity); PureAssert.AreEqual(0m, s.Load); PureAssert.AreEqual(1m, s.Efficiency);
                PureAssert.AreEqual("Add a direct city to coordinate delegated sites.", s.GuidanceEnglish);
                PureAssert.AreEqual("委任拠点を管理するには、直接操作する都市を追加してください。", s.GuidanceJapanese);
                RoundTrip(m);
            });
            Add(runner, "guidance at and above capacity in both languages", delegate {
                SphereGovernanceSummary at = Make(5, false, 0).Summarize();
                SphereGovernanceSummary over = Make(6, false, 0).Summarize();
                PureAssert.AreEqual(1m, at.Efficiency); PureAssert.IsTrue(over.Efficiency < 1m);
                PureAssert.AreEqual("Coordination is within capacity. More sites can still be added.", at.GuidanceEnglish);
                PureAssert.AreEqual("管理負荷は余裕の範囲です。委任拠点は追加できます。", at.GuidanceJapanese);
                PureAssert.AreEqual("Coordination is stretched: tax efficiency falls gradually. Add a relay or direct city, or shorten routes. There is no site cap.", over.GuidanceEnglish);
                PureAssert.AreEqual("管理負荷が高く、税収効率が徐々に下がります。中継拠点や直接都市を増やすか、経路を短くしてください。拠点数の固定上限はありません。", over.GuidanceJapanese);
            });
            Add(runner, "overhead falls smoothly with increasing load", delegate {
                decimal previous = 1m;
                for (int distance = 0; distance <= 1000; distance++) {
                    SphereGovernanceSummary s = Make(5, false, distance).Summarize();
                    PureAssert.IsTrue(s.Efficiency <= previous && s.Efficiency > 0m);
                    if (distance > 0) { PureAssert.IsTrue(s.Efficiency < previous); PureAssert.IsTrue(previous - s.Efficiency < 0.002m); }
                    previous = s.Efficiency;
                }
            });
            Add(runner, "extra city capacity and relay ownership", delegate {
                SphereGovernanceCapacityModel m = Make(10, false, 100);
                SphereGovernanceSummary before = m.Summarize(); m.AddCity("other");
                SphereGovernanceSummary after = m.Summarize();
                PureAssert.AreEqual(10m, after.Capacity); PureAssert.IsTrue(after.Efficiency > before.Efficiency);
                m.AddRelay("other-relay", "other");
                PureAssert.Throws<ArgumentException>(delegate { m.AddSite("bad", "city", "other-relay", 0, 0m, 0m); });
                PureAssert.Throws<ArgumentException>(delegate { m.AddRelay("bad", "missing"); });
                PureAssert.Throws<ArgumentException>(delegate { m.AddSite("bad", "missing", null, 0, 0m, 0m); });
                PureAssert.AreEqual(10, m.Summarize().DelegatedSites);
            });
            Add(runner, "invalid inputs and duplicate ids leave state unchanged", delegate {
                SphereGovernanceCapacityModel m = Make(1, true, 100); string before = m.StateDigest;
                PureAssert.Throws<ArgumentException>(delegate { m.AddCity("city"); });
                PureAssert.Throws<ArgumentException>(delegate { m.AddRelay("relay", "city"); });
                PureAssert.Throws<ArgumentException>(delegate { m.AddSite("site000", "city", null, 0, 0m, 0m); });
                PureAssert.Throws<ArgumentException>(delegate { m.AddCity(" "); });
                PureAssert.Throws<ArgumentException>(delegate { m.AddCity(" city"); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AddSite("x", "city", null, -1, 0m, 0m); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AddSite("x", "city", null, 0, -1m, 0m); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AddSite("x", "city", null, 0, 0m, -1m); });
                PureAssert.AreEqual(before, m.StateDigest);
            });
            Add(runner, "canonical ordering and escaped identifiers", delegate {
                SphereGovernanceCapacityModel a = new SphereGovernanceCapacityModel(), b = new SphereGovernanceCapacityModel();
                a.AddCity("z&"); a.AddCity("a<"); b.AddCity("a<"); b.AddCity("z&");
                a.AddSite("site\"", "z&", null, 1, 1.25m, 0.5m); b.AddSite("site\"", "z&", null, 1, 1.25m, 0.5m);
                PureAssert.AreEqual(SphereGovernanceXmlCodec.Serialize(a), SphereGovernanceXmlCodec.Serialize(b));
                RoundTrip(a);
            });

            string[,] changes = new string[,] {
                { "root", "version", "2" }, { "root", "extra", "x" },
                { "City", "id", "other" }, { "City", "extra", "x" },
                { "Relay", "id", "other" }, { "Relay", "city", "missing" }, { "Relay", "extra", "x" },
                { "Site", "id", "other" }, { "Site", "city", "missing" }, { "Site", "relay", "missing" },
                { "Site", "distance", "101" }, { "Site", "distance", "-1" }, { "Site", "distance", "01" },
                { "Site", "tax", "11" }, { "Site", "tax", "-1" }, { "Site", "tax", "+1" },
                { "Site", "upkeep", "3" }, { "Site", "upkeep", "-1" }, { "Site", "upkeep", "1e2" },
                { "Site", "extra", "x" }
            };
            for (int i = 0; i < changes.GetLength(0); i++) Tamper(runner, changes[i, 0], changes[i, 1], changes[i, 2], false);
            Tamper(runner, "root", "version", "2", true);
            Tamper(runner, "root", "extra", "x", true);
            Tamper(runner, "Relay", "city", "missing", true);
            Tamper(runner, "Site", "relay", "missing", true);
            Tamper(runner, "Site", "distance", "01", true);
            Tamper(runner, "Site", "distance", "-1", true);
            Tamper(runner, "Site", "tax", "+1", true);
            Tamper(runner, "Site", "upkeep", "-1", true);
            Tamper(runner, "Site", "extra", "x", true);
            Add(runner, "XML rejects missing attributes, child content and wrong order", delegate {
                XmlDocument doc = new XmlDocument(); doc.LoadXml(SphereGovernanceXmlCodec.Serialize(Make(1, true, 100)));
                XmlElement site = (XmlElement)doc.DocumentElement.SelectSingleNode("Site");
                site.RemoveAttribute("tax"); RejectXml(Rehash(doc));
                doc.LoadXml(SphereGovernanceXmlCodec.Serialize(Make(1, true, 100)));
                doc.DocumentElement.SelectSingleNode("Site").AppendChild(doc.CreateElement("Injected")); RejectXml(Rehash(doc));
                doc.LoadXml(SphereGovernanceXmlCodec.Serialize(Make(1, true, 100)));
                XmlNode city = doc.DocumentElement.SelectSingleNode("City"); doc.DocumentElement.AppendChild(city); RejectXml(Rehash(doc));
            });
            Add(runner, "XML rejects DTD and altered digest", delegate {
                RejectXml("<!DOCTYPE SphereGovernance [<!ENTITY x 'test'>]><SphereGovernance version='1' digest='x'>&x;</SphereGovernance>");
                XmlDocument doc = new XmlDocument(); doc.LoadXml(SphereGovernanceXmlCodec.Serialize(Make(1, false, 0)));
                doc.DocumentElement.SetAttribute("digest", new string('0', 64)); RejectXml(doc.OuterXml);
            });
        }
    }
}
