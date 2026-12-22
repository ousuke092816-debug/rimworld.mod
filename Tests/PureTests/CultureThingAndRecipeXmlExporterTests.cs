using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class CultureThingAndRecipeXmlExporterTests
    {
        private static XmlDocument Parse(string xml)
        {
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }
        private static HashSet<string> Materials(IList<CultureContentItem> items)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);
            foreach (CultureContentItem item in items)
                foreach (MaterialCostEntry cost in item.Costs) result.Add(cost.MaterialDefName);
            return result;
        }
        private static Dictionary<string, string> Keys(string xml)
        {
            XmlDocument doc = Parse(xml);
            if (doc.DocumentElement == null || doc.DocumentElement.Name != "LanguageData" || doc.DocumentElement.NamespaceURI.Length != 0) throw new InvalidOperationException("root");
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (XmlNode node in doc.DocumentElement.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) continue;
                if (element.NamespaceURI.Length != 0 || element.ChildNodes.Count != 1 || element.FirstChild.NodeType != XmlNodeType.Text || String.IsNullOrWhiteSpace(element.InnerText) || result.ContainsKey(element.Name)) throw new InvalidOperationException("entry");
                result.Add(element.Name, element.InnerText);
            }
            return result;
        }
        private static void ValidateTranslations(string enXml, string jaXml, IList<CultureContentItem> items)
        {
            Dictionary<string, string> en = Keys(enXml);
            Dictionary<string, string> ja = Keys(jaXml);
            if (en.Count != 120 || ja.Count != 120) throw new InvalidOperationException("count");
            foreach (CultureContentItem item in items)
            {
                string label = item.TranslationKeyPrefix + "_Label";
                string description = item.TranslationKeyPrefix + "_Description";
                if (!en.ContainsKey(label) || !ja.ContainsKey(label) || !en.ContainsKey(description) || !ja.ContainsKey(description)) throw new InvalidOperationException("key");
                if (en[label] != item.LabelEn || ja[label] != item.LabelJa || en[description] != item.DescriptionEn || ja[description] != item.DescriptionJa) throw new InvalidOperationException("value");
            }
        }
        private static string Digest(string en, string ja)
        {
            using (SHA256 sha = SHA256.Create())
            {
                StringBuilder result = new StringBuilder();
                foreach (byte value in sha.ComputeHash(Encoding.UTF8.GetBytes(en + "\0" + ja))) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static void Register(TestSuiteRunner runner)
        {
            IList<CultureContentItem> items = SixCultureContentCatalogue.CreateStandard60();
            string en = CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(false);
            string ja = CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(true);
            XmlDocument research = Parse(ResearchAndScenarioXmlExporter.ExportResearchDefsXml());
            HashSet<string> researchIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in research.SelectNodes("/Defs/ResearchProjectDef/defName")) PureAssert.IsTrue(researchIds.Add(node.InnerText));
            XmlDocument things = Parse(CultureContentXmlExporter.ExportThingDefsXml(items));
            Dictionary<string, XmlNode> thingByName = new Dictionary<string, XmlNode>(StringComparer.Ordinal);
            foreach (XmlNode node in things.SelectNodes("/Defs/ThingDef")) thingByName.Add(node.SelectSingleNode("defName").InnerText, node);
            runner.Add("35B catalogue and legacy ThingDef counts", delegate { PureAssert.AreEqual(60, items.Count); PureAssert.AreEqual(60, thingByName.Count); });
            foreach (CultureContentItem entry in items)
            {
                CultureContentItem item = entry;
                runner.Add("35B catalogue research and values " + item.DefName, delegate {
                    PureAssert.IsTrue(researchIds.Contains(item.RequiredResearchId));
                    PureAssert.IsTrue(item.MarketValueSilver > 0 && item.WorkToMake > 0 && item.HitPoints > 0 && item.MassKg > 0 && !Single.IsNaN(item.MassKg) && !Single.IsInfinity(item.MassKg));
                    PureAssert.IsTrue(item.Costs.Count > 0);
                    foreach (MaterialCostEntry cost in item.Costs) { PureAssert.IsTrue(cost.Count > 0); PureAssert.IsFalse(cost.MaterialDefName.ToLowerInvariant().Contains("anomaly")); }
                    PureAssert.IsFalse(item.DefName.ToLowerInvariant().Contains("anomaly"));
                    PureAssert.IsFalse(item.RequiredResearchId.ToLowerInvariant().Contains("anomaly"));
                });
                runner.Add("35B existing ThingDef fields " + item.DefName, delegate {
                    XmlNode node = thingByName[item.DefName];
                    PureAssert.AreEqual(item.LabelEn, node.SelectSingleNode("label").InnerText);
                    PureAssert.AreEqual(item.DescriptionEn, node.SelectSingleNode("description").InnerText);
                    PureAssert.AreEqual(item.HitPoints.ToString(CultureInfo.InvariantCulture), node.SelectSingleNode("statBases/MaxHitPoints").InnerText);
                    PureAssert.AreEqual(item.WorkToMake.ToString(CultureInfo.InvariantCulture), node.SelectSingleNode("statBases/WorkToMake").InnerText);
                    PureAssert.AreEqual(item.MarketValueSilver.ToString(CultureInfo.InvariantCulture), node.SelectSingleNode("statBases/MarketValue").InnerText);
                    PureAssert.AreEqual(item.MassKg, Single.Parse(node.SelectSingleNode("statBases/Mass").InnerText, CultureInfo.InvariantCulture));
                    foreach (MaterialCostEntry cost in item.Costs) PureAssert.AreEqual(cost.Count.ToString(CultureInfo.InvariantCulture), node.SelectSingleNode("costList/" + cost.MaterialDefName).InnerText);
                });
            }
            string[] cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
            foreach (string value in cultures)
            {
                string culture = value;
                foreach (CultureContentKind kindValue in new CultureContentKind[] { CultureContentKind.Architecture, CultureContentKind.Weapon, CultureContentKind.Apparel, CultureContentKind.TradeGood })
                {
                    CultureContentKind kind = kindValue;
                    runner.Add("35B culture kind " + culture + " " + kind, delegate {
                        int count = 0; foreach (CultureContentItem item in items) if (item.CultureKey == culture && item.Kind == kind) count++;
                        PureAssert.AreEqual(kind == CultureContentKind.Architecture ? 4 : 2, count);
                    });
                }
            }
            runner.Add("35B translation values and parity", delegate { ValidateTranslations(en, ja, items); });
            runner.Add("35B deterministic independent digest", delegate {
                string digest = CultureThingAndRecipeXmlExporter.VerifyCatalogueAndTranslations(Materials(items));
                PureAssert.AreEqual(Digest(en, ja), digest);
                PureAssert.AreEqual(digest, CultureThingAndRecipeXmlExporter.VerifyCatalogueAndTranslations(Materials(items)));
                PureAssert.AreEqual(64, digest.Length);
                PureAssert.AreEqual(en, CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(false));
                PureAssert.AreEqual(ja, CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(true));
            });
            runner.Add("35B outputs exclude Anomaly", delegate {
                PureAssert.IsFalse(en.ToLowerInvariant().Contains("anomaly")); PureAssert.IsFalse(ja.ToLowerInvariant().Contains("anomaly"));
                PureAssert.IsFalse(things.OuterXml.ToLowerInvariant().Contains("anomaly")); PureAssert.IsFalse(research.OuterXml.ToLowerInvariant().Contains("anomaly"));
            });
            runner.Add("35B null materials rejected", delegate { PureAssert.Throws<ArgumentNullException>(delegate { CultureThingAndRecipeXmlExporter.VerifyCatalogueAndTranslations(null); }); });
            runner.Add("35B empty materials rejected", delegate { PureAssert.Throws<InvalidOperationException>(delegate { CultureThingAndRecipeXmlExporter.VerifyCatalogueAndTranslations(new string[0]); }); });
            foreach (string value in Materials(items))
            {
                string missing = value;
                runner.Add("35B missing material rejected " + missing, delegate {
                    HashSet<string> materials = Materials(items); materials.Remove(missing);
                    PureAssert.Throws<InvalidOperationException>(delegate { CultureThingAndRecipeXmlExporter.VerifyCatalogueAndTranslations(materials); }, "Missing or excluded material");
                });
            }
            for (int i = 0; i < 24; i++)
            {
                CultureContentItem item = items[i];
                runner.Add("35B translation removal rejected " + item.DefName, delegate {
                    XmlDocument tampered = Parse(ja);
                    XmlNode node = tampered.DocumentElement.SelectSingleNode(item.TranslationKeyPrefix + "_Label");
                    tampered.DocumentElement.RemoveChild(node);
                    PureAssert.Throws<InvalidOperationException>(delegate { ValidateTranslations(en, tampered.OuterXml, items); });
                });
            }
            runner.Add("35B changed translation rejected", delegate {
                XmlDocument tampered = Parse(en); tampered.DocumentElement.FirstChild.InnerText = "tampered";
                PureAssert.Throws<InvalidOperationException>(delegate { ValidateTranslations(tampered.OuterXml, ja, items); });
            });
            runner.Add("35B DTD rejected", delegate { PureAssert.Throws<XmlException>(delegate { Keys("<!DOCTYPE LanguageData [<!ENTITY x 'bad'>]><LanguageData><A>&x;</A></LanguageData>"); }); });
            runner.Add("35B duplicate translation rejected", delegate { PureAssert.Throws<InvalidOperationException>(delegate { Keys("<LanguageData><A>x</A><A>y</A></LanguageData>"); }); });
            runner.Add("35B empty translation rejected", delegate { PureAssert.Throws<InvalidOperationException>(delegate { Keys("<LanguageData><A> </A></LanguageData>"); }); });
            runner.Add("35B nested translation rejected", delegate { PureAssert.Throws<InvalidOperationException>(delegate { Keys("<LanguageData><A><B>x</B></A></LanguageData>"); }); });
        }
    }
}
