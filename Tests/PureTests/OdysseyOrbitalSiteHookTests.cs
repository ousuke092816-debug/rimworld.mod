using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class OdysseyOrbitalSiteHookTests
    {
        private static readonly string[] Keys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Japanese = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly int[] Fuel = { 120, 150, 180, 135, 160, 110 };
        private static readonly int[] Hazard = { 2, 3, 4, 2, 3, 1 };
        private static readonly int[,] Bonuses = { { 20, 10, 10 }, { 10, 10, 20 }, { 10, 10, 25 }, { 15, 20, 10 }, { 10, 15, 20 }, { 15, 25, 10 } };

        private static OdysseyOrbitalSiteHookModel Fixture()
        {
            OdysseyOrbitalSiteHookModel model = new OdysseyOrbitalSiteHookModel(true);
            for (int i = 0; i < Keys.Length; i++)
                for (int j = 0; j <= i; j++) model.RollInterception(Keys[i], j % 2 == 0 ? 0 : 99);
            return model;
        }

        private static XmlDocument Document(string xml)
        {
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            doc.LoadXml(xml);
            return doc;
        }

        // Re-sign structural mutations so rejection cannot be attributed solely to a stale digest.
        private static string Sign(XmlDocument doc)
        {
            string payload = doc.DocumentElement.FirstChild.OuterXml;
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(payload));
                StringBuilder digest = new StringBuilder();
                foreach (byte value in bytes) digest.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                doc.DocumentElement.SetAttribute("digest", digest.ToString());
            }
            return doc.OuterXml;
        }

        private static void Reject(string xml)
        {
            PureAssert.Throws<FormatException>(delegate { OdysseyOrbitalSiteHookXmlCodec.Read(xml, true); });
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                int index = i;
                string key = Keys[index];
                runner.Add("Orbital identity " + key, delegate {
                    OrbitalRelaySite site = new OdysseyOrbitalSiteHookModel(true).GetSite(key);
                    PureAssert.AreEqual(key, site.CultureKey); PureAssert.AreEqual(Japanese[index], site.JapaneseCulture);
                    PureAssert.IsTrue(site.IsOrbital); PureAssert.AreEqual("INH_OrbitalRelay_" + key, site.DefName);
                });
                runner.Add("Orbital fuel and hazard " + key, delegate {
                    OrbitalRelaySite site = new OdysseyOrbitalSiteHookModel(true).GetSite(key);
                    PureAssert.AreEqual(Fuel[index], site.FuelCost); PureAssert.AreEqual(Hazard[index], site.VacuumHazard);
                });
                runner.Add("Orbital bonuses " + key, delegate {
                    OrbitalRelaySite site = new OdysseyOrbitalSiteHookModel(true).GetSite(key);
                    PureAssert.AreEqual(Bonuses[index, 0], site.BlueprintBonusPercent); PureAssert.AreEqual(Bonuses[index, 1], site.LensBonusPercent); PureAssert.AreEqual(Bonuses[index, 2], site.CeramicBonusPercent);
                });
                runner.Add("Surface fallback " + key, delegate {
                    OrbitalRelaySite site = new OdysseyOrbitalSiteHookModel(false).GetSite(key);
                    PureAssert.IsFalse(site.IsOrbital); PureAssert.AreEqual("INH_SurfaceRelay_" + key, site.DefName);
                    PureAssert.AreEqual(Japanese[index], site.JapaneseCulture); PureAssert.AreEqual(0, site.FuelCost); PureAssert.AreEqual(0, site.VacuumHazard);
                    PureAssert.AreEqual(Bonuses[index, 0], site.BlueprintBonusPercent); PureAssert.AreEqual(Bonuses[index, 1], site.LensBonusPercent); PureAssert.AreEqual(Bonuses[index, 2], site.CeramicBonusPercent);
                });
                int[] rolls = { 0, Hazard[index] * 10 - 1, Hazard[index] * 10, 99 };
                for (int j = 0; j < rolls.Length; j++)
                {
                    int roll = rolls[j];
                    runner.Add("Orbital interception " + key + " roll " + roll, delegate {
                        OdysseyOrbitalSiteHookModel model = new OdysseyOrbitalSiteHookModel(true);
                        OrbitalInterceptionResult result = model.RollInterception(key, roll);
                        bool hit = roll < Hazard[index] * 10;
                        PureAssert.IsTrue(result.EventAvailable); PureAssert.AreEqual(hit, result.Intercepted);
                        PureAssert.AreEqual(Hazard[index] * 10, result.ThresholdPercent);
                        PureAssert.AreEqual("ReductionSwarmOrbitalInterception", result.EventKind); PureAssert.AreEqual("還元群軌道迎撃", result.JapaneseLabel);
                        PureAssert.AreEqual(1, model.Attempts(key)); PureAssert.AreEqual(hit ? 1 : 0, model.Interceptions(key));
                    });
                    runner.Add("Surface no interception " + key + " roll " + roll, delegate {
                        OdysseyOrbitalSiteHookModel model = new OdysseyOrbitalSiteHookModel(false);
                        OrbitalInterceptionResult result = model.RollInterception(key, roll);
                        PureAssert.IsFalse(result.EventAvailable); PureAssert.IsFalse(result.Intercepted); PureAssert.AreEqual(0, result.ThresholdPercent);
                        PureAssert.IsNull(result.EventKind); PureAssert.IsNull(result.JapaneseLabel); PureAssert.AreEqual(0, model.Attempts(key)); PureAssert.AreEqual(0, model.Interceptions(key));
                    });
                }
                runner.Add("Interception counters isolated " + key, delegate {
                    OdysseyOrbitalSiteHookModel model = new OdysseyOrbitalSiteHookModel(true);
                    model.RollInterception(key, 0); model.RollInterception(key, 99);
                    for (int j = 0; j < Keys.Length; j++) { PureAssert.AreEqual(j == index ? 2 : 0, model.Attempts(Keys[j])); PureAssert.AreEqual(j == index ? 1 : 0, model.Interceptions(Keys[j])); }
                });
                foreach (bool enabledValue in new bool[] { false, true })
                {
                    bool enabled = enabledValue;
                    runner.Add("Exported def " + key + " orbital=" + enabled, delegate {
                        XmlDocument doc = Document(OdysseyOrbitalSiteHookModel.ExportWorldObjectDefsXml());
                        string name = "INH_" + (enabled ? "OrbitalRelay_" : "SurfaceRelay_") + key;
                        XmlNodeList matches = doc.SelectNodes("/Defs/WorldObjectDef[defName='" + name + "']");
                        PureAssert.AreEqual(1, matches.Count);
                        XmlElement def = (XmlElement)matches[0];
                        PureAssert.IsTrue(Regex.IsMatch(def.SelectSingleNode("defName").InnerText, "^[A-Za-z0-9_]+$"));
                        PureAssert.AreEqual(enabled ? "SpaceBase" : "StaticWorldObjectBase", def.GetAttribute("ParentName"));
                        PureAssert.AreEqual(enabled ? "Ludeon.RimWorld.Odyssey" : "", def.GetAttribute("MayRequire"));
                        PureAssert.AreEqual(enabled, def.HasAttribute("MayRequire"));
                    });
                }
                runner.Add("XML counter round trip " + key, delegate {
                    OdysseyOrbitalSiteHookModel model = Fixture(); string xml = OdysseyOrbitalSiteHookXmlCodec.Write(model);
                    OdysseyOrbitalSiteHookModel copy = OdysseyOrbitalSiteHookXmlCodec.Read(xml, true);
                    PureAssert.AreEqual(index + 1, copy.Attempts(key)); PureAssert.AreEqual((index + 2) / 2, copy.Interceptions(key));
                    PureAssert.AreEqual(xml, OdysseyOrbitalSiteHookXmlCodec.Write(copy));
                });
                foreach (string attributeValue in new string[] { "culture", "attempts", "interceptions" })
                {
                    string attribute = attributeValue;
                    runner.Add("XML missing " + attribute + " " + key, delegate {
                        XmlDocument doc = Document(OdysseyOrbitalSiteHookXmlCodec.Write(Fixture()));
                        ((XmlElement)doc.SelectSingleNode("/OrbitalSave/OrbitalState/Site[" + (index + 1) + "]")).RemoveAttribute(attribute);
                        Reject(Sign(doc));
                    });
                }
                foreach (string badValue in new string[] { "-1", "+1", "01", " 1", "2147483648", "x" })
                {
                    string bad = badValue;
                    runner.Add("XML invalid attempts " + key + " " + bad, delegate {
                        XmlDocument doc = Document(OdysseyOrbitalSiteHookXmlCodec.Write(Fixture()));
                        ((XmlElement)doc.SelectSingleNode("/OrbitalSave/OrbitalState/Site[" + (index + 1) + "]")).SetAttribute("attempts", bad);
                        Reject(Sign(doc));
                    });
                }
                runner.Add("XML hits exceed attempts " + key, delegate {
                    XmlDocument doc = Document(OdysseyOrbitalSiteHookXmlCodec.Write(Fixture()));
                    XmlElement site = (XmlElement)doc.SelectSingleNode("/OrbitalSave/OrbitalState/Site[" + (index + 1) + "]");
                    site.SetAttribute("attempts", "0"); site.SetAttribute("interceptions", "1"); Reject(Sign(doc));
                });
            }
            runner.Add("Six ordered immutable site snapshots", delegate {
                OdysseyOrbitalSiteHookModel model = new OdysseyOrbitalSiteHookModel(true);
                PureAssert.AreEqual(6, model.Sites.Count);
                for (int i = 0; i < Keys.Length; i++) PureAssert.AreEqual(Keys[i], model.Sites[i].CultureKey);
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<OrbitalRelaySite>)model.Sites).Add(model.GetSite(Keys[0])); });
            });
            runner.Add("Unknown cultures rejected", delegate {
                OdysseyOrbitalSiteHookModel model = new OdysseyOrbitalSiteHookModel(true);
                foreach (string key in new string[] { null, "", "Starmound", "unknown" }) {
                    PureAssert.Throws<ArgumentException>(delegate { model.GetSite(key); });
                    PureAssert.Throws<ArgumentException>(delegate { model.Attempts(key); });
                    PureAssert.Throws<ArgumentException>(delegate { model.Interceptions(key); });
                    PureAssert.Throws<ArgumentException>(delegate { model.RollInterception(key, 0); });
                }
            });
            foreach (bool enabledValue in new bool[] { false, true })
            {
                bool enabled = enabledValue;
                foreach (int invalidValue in new int[] { Int32.MinValue, -1, 100, Int32.MaxValue })
                {
                    int invalid = invalidValue;
                    runner.Add("Invalid roll " + invalid + " enabled=" + enabled, delegate {
                        OdysseyOrbitalSiteHookModel model = new OdysseyOrbitalSiteHookModel(enabled);
                        PureAssert.Throws<ArgumentOutOfRangeException>(delegate { model.RollInterception(Keys[0], invalid); });
                        PureAssert.AreEqual(0, model.Attempts(Keys[0])); PureAssert.AreEqual(0, model.Interceptions(Keys[0]));
                    });
                }
            }
            runner.Add("Export catalog unique and excludes excluded DLC", delegate {
                string xml = OdysseyOrbitalSiteHookModel.ExportWorldObjectDefsXml(); XmlDocument doc = Document(xml);
                PureAssert.AreEqual(-1, xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase));
                PureAssert.AreEqual("Defs", doc.DocumentElement.Name); XmlNodeList defs = doc.SelectNodes("/Defs/WorldObjectDef"); PureAssert.AreEqual(12, defs.Count);
                HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlElement def in defs) PureAssert.IsTrue(names.Add(def.SelectSingleNode("defName").InnerText));
                PureAssert.AreEqual(xml, OdysseyOrbitalSiteHookModel.ExportWorldObjectDefsXml());
            });
            runner.Add("Disabled reload preserves history and resumes", delegate {
                string xml = OdysseyOrbitalSiteHookXmlCodec.Write(Fixture());
                OdysseyOrbitalSiteHookModel off = OdysseyOrbitalSiteHookXmlCodec.Read(xml, false);
                PureAssert.IsFalse(off.HasOdyssey); off.RollInterception(Keys[0], 0); PureAssert.AreEqual(xml, OdysseyOrbitalSiteHookXmlCodec.Write(off));
                OdysseyOrbitalSiteHookModel on = OdysseyOrbitalSiteHookXmlCodec.Read(OdysseyOrbitalSiteHookXmlCodec.Write(off), true);
                PureAssert.IsTrue(on.HasOdyssey); on.RollInterception(Keys[0], 0); PureAssert.AreEqual(2, on.Attempts(Keys[0])); PureAssert.AreEqual(2, on.Interceptions(Keys[0]));
            });
            runner.Add("Save XML excludes excluded DLC", delegate { PureAssert.AreEqual(-1, OdysseyOrbitalSiteHookXmlCodec.Write(Fixture()).IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase)); });
            runner.Add("XML null arguments", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { OdysseyOrbitalSiteHookXmlCodec.Write(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { OdysseyOrbitalSiteHookXmlCodec.Read(null, true); });
            });
            runner.Add("XML stale digest rejected", delegate { string xml = OdysseyOrbitalSiteHookXmlCodec.Write(Fixture()); Reject(xml.Replace("attempts=\"1\"", "attempts=\"2\"")); });
            runner.Add("XML wrong digest rejected", delegate { XmlDocument doc = Document(OdysseyOrbitalSiteHookXmlCodec.Write(Fixture())); doc.DocumentElement.SetAttribute("digest", new string('0', 64)); Reject(doc.OuterXml); });
            runner.Add("XML version rejected", delegate { XmlDocument doc = Document(OdysseyOrbitalSiteHookXmlCodec.Write(Fixture())); ((XmlElement)doc.DocumentElement.FirstChild).SetAttribute("version", "2"); Reject(Sign(doc)); });
            runner.Add("XML extra site rejected", delegate { XmlDocument doc = Document(OdysseyOrbitalSiteHookXmlCodec.Write(Fixture())); XmlNode state = doc.DocumentElement.FirstChild; state.AppendChild(state.FirstChild.CloneNode(true)); Reject(Sign(doc)); });
            runner.Add("XML reordered sites rejected", delegate { XmlDocument doc = Document(OdysseyOrbitalSiteHookXmlCodec.Write(Fixture())); XmlNode state = doc.DocumentElement.FirstChild; state.AppendChild(state.FirstChild); Reject(Sign(doc)); });
            runner.Add("XML extra site attribute rejected", delegate { XmlDocument doc = Document(OdysseyOrbitalSiteHookXmlCodec.Write(Fixture())); ((XmlElement)doc.DocumentElement.FirstChild.FirstChild).SetAttribute("extra", "1"); Reject(Sign(doc)); });
            runner.Add("XML nested site rejected", delegate { XmlDocument doc = Document(OdysseyOrbitalSiteHookXmlCodec.Write(Fixture())); XmlNode site = doc.DocumentElement.FirstChild.FirstChild; site.AppendChild(doc.CreateElement("extra")); Reject(Sign(doc)); });
            runner.Add("XML noncanonical whitespace rejected", delegate { Reject(" " + OdysseyOrbitalSiteHookXmlCodec.Write(Fixture())); });
            runner.Add("XML DTD rejected", delegate { PureAssert.Throws<XmlException>(delegate { OdysseyOrbitalSiteHookXmlCodec.Read("<!DOCTYPE OrbitalSave [<!ENTITY x 'x'>]>" + OdysseyOrbitalSiteHookXmlCodec.Write(Fixture()), true); }); });
            runner.Add("XML malformed rejected", delegate { PureAssert.Throws<XmlException>(delegate { OdysseyOrbitalSiteHookXmlCodec.Read("<OrbitalSave>", true); }); });
        }
    }
}
