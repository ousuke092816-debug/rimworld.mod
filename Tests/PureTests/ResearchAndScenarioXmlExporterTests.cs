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
    public static class ResearchAndScenarioXmlExporterTests
    {
        private static XmlDocument Parse(string xml)
        {
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }
        private static string Export() { return ResearchAndScenarioXmlExporter.ExportResearchDefsXml(); }
        private static string Digest(string xml)
        {
            using (SHA256 sha = SHA256.Create())
            {
                StringBuilder b = new StringBuilder();
                foreach (byte value in sha.ComputeHash(Encoding.UTF8.GetBytes(xml))) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        private static Dictionary<string, XmlNode> Projects(XmlDocument doc)
        {
            Dictionary<string, XmlNode> projects = new Dictionary<string, XmlNode>(StringComparer.Ordinal);
            foreach (XmlNode node in doc.SelectNodes("/Defs/ResearchProjectDef")) projects.Add(node.SelectSingleNode("defName").InnerText, node);
            return projects;
        }
        private static void Visit(string id, Dictionary<string, XmlNode> projects, Dictionary<string, int> state)
        {
            int previous;
            if (state.TryGetValue(id, out previous)) { if (previous == 1) throw new InvalidOperationException("cycle: " + id); return; }
            XmlNode node;
            if (!projects.TryGetValue(id, out node)) throw new InvalidOperationException("missing prerequisite: " + id);
            state[id] = 1;
            foreach (XmlNode dep in node.SelectNodes("prerequisites/li")) Visit(dep.InnerText, projects, state);
            state[id] = 2;
        }
        // Independent validation of exported XML, including mutations. This is not an exporter API.
        private static void Validate(string xml)
        {
            XmlDocument doc = Parse(xml);
            if (doc.DocumentElement == null || doc.DocumentElement.Name != "Defs") throw new InvalidOperationException("root");
            if (xml.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new InvalidOperationException("anomaly");
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> coords = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in doc.SelectNodes("/Defs/*"))
            {
                XmlNode name = node.SelectSingleNode("defName");
                if (name == null || String.IsNullOrWhiteSpace(name.InnerText) || !names.Add(name.InnerText)) throw new InvalidOperationException("duplicate or missing defName");
                if (node.Name != "ResearchProjectDef") continue;
                decimal cost, x, y;
                if (!Decimal.TryParse(node.SelectSingleNode("baseCost").InnerText, NumberStyles.Float, CultureInfo.InvariantCulture, out cost) || cost <= 0) throw new InvalidOperationException("cost");
                if (!Decimal.TryParse(node.SelectSingleNode("researchViewX").InnerText, NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                    !Decimal.TryParse(node.SelectSingleNode("researchViewY").InnerText, NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
                    !coords.Add(x.ToString("G29", CultureInfo.InvariantCulture) + "," + y.ToString("G29", CultureInfo.InvariantCulture))) throw new InvalidOperationException("coordinate");
            }
            Dictionary<string, XmlNode> projects = Projects(doc);
            Dictionary<string, int> state = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string id in projects.Keys) Visit(id, projects, state);
        }
        private static Dictionary<string, string> Keys(string xml)
        {
            XmlDocument doc = Parse(xml);
            if (doc.DocumentElement.Name != "LanguageData") throw new InvalidOperationException("language root");
            Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (XmlNode node in doc.DocumentElement.ChildNodes)
                if (node.NodeType == XmlNodeType.Element) keys.Add(node.Name, node.InnerText);
            return keys;
        }
        private static string Fixture(string a, string b, string c)
        {
            return "<Defs>" + Project("A", "0", "0", a) + Project("B", "1", "0", b) + Project("C", "2", "0", c) + "</Defs>";
        }
        private static string Project(string id, string x, string y, string dep)
        {
            return "<ResearchProjectDef><defName>" + id + "</defName><baseCost>500</baseCost><researchViewX>" + x + "</researchViewX><researchViewY>" + y + "</researchViewY>" + (dep == null ? "" : "<prerequisites><li>" + dep + "</li></prerequisites>") + "</ResearchProjectDef>";
        }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("FIX02 research identifiers and all references are valid", delegate {
                XmlDocument d = Parse(Export()); Dictionary<string, XmlNode> projects = Projects(d);
                foreach (KeyValuePair<string, XmlNode> p in projects) { PureAssert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(p.Key, "^[A-Za-z0-9_]+$")); foreach (XmlNode dep in p.Value.SelectNodes("prerequisites/li")) { PureAssert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(dep.InnerText, "^[A-Za-z0-9_]+$")); PureAssert.IsTrue(projects.ContainsKey(dep.InnerText)); } }
                PureAssert.AreEqual(60, SixCultureContentCatalogue.CreateStandard60().Count);
                foreach (CultureContentItem item in SixCultureContentCatalogue.CreateStandard60()) PureAssert.IsTrue(projects.ContainsKey(item.RequiredResearchId));
                foreach (CulturalTechItem item in CultureExchangeEngine.CreateStandardTechItems()) PureAssert.IsTrue(projects.ContainsKey(item.RequiresBasicResearchId));
            });
            IList<CultureContentItem> items = SixCultureContentCatalogue.CreateStandard60();
            runner.Add("Research catalogue has 60 items", delegate { PureAssert.AreEqual(60, items.Count); });
            foreach (CultureContentItem value in items)
            {
                CultureContentItem item = value;
                runner.Add("Research reference resolves " + item.DefName, delegate {
                    PureAssert.IsFalse(String.IsNullOrWhiteSpace(item.RequiredResearchId));
                    PureAssert.IsTrue(Projects(Parse(Export())).ContainsKey(item.RequiredResearchId));
                });
            }
            XmlDocument initial = Parse(Export());
            foreach (KeyValuePair<string, XmlNode> pair in Projects(initial))
            {
                string id = pair.Key;
                runner.Add("Research project fields " + id, delegate {
                    XmlNode node = Projects(Parse(Export()))[id]; decimal cost;
                    PureAssert.IsFalse(String.IsNullOrWhiteSpace(node.SelectSingleNode("label").InnerText));
                    PureAssert.IsFalse(String.IsNullOrWhiteSpace(node.SelectSingleNode("description").InnerText));
                    PureAssert.IsTrue(Decimal.TryParse(node.SelectSingleNode("baseCost").InnerText, NumberStyles.Float, CultureInfo.InvariantCulture, out cost) && cost > 0);
                    PureAssert.AreEqual("InheritanceResearchTab", node.SelectSingleNode("tab").InnerText);
                });
                runner.Add("Research project translations " + id, delegate {
                    string prefix = "INH_ResearchText_" + id.Replace('-', '_');
                    foreach (bool japanese in new bool[] { false, true })
                    {
                        Dictionary<string, string> keys = Keys(ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(japanese));
                        PureAssert.IsTrue(keys.ContainsKey(prefix + "_Label"));
                        PureAssert.IsTrue(keys.ContainsKey(prefix + "_Description"));
                        PureAssert.IsFalse(String.IsNullOrWhiteSpace(keys[prefix + "_Label"]));
                        PureAssert.IsFalse(String.IsNullOrWhiteSpace(keys[prefix + "_Description"]));
                    }
                });
            }
            runner.Add("Research XML graph and coordinates", delegate { Validate(Export()); });
            runner.Add("Research project list nonempty", delegate { PureAssert.IsTrue(Projects(Parse(Export())).Count > 0); });
            runner.Add("Research integrity digest", delegate { PureAssert.AreEqual(Digest(Export()), ResearchAndScenarioXmlExporter.VerifyResearchIntegrity()); });
            runner.Add("Research digest deterministic", delegate { PureAssert.AreEqual(Digest(Export()), Digest(Export())); });
            runner.Add("English digest deterministic", delegate { PureAssert.AreEqual(Digest(ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(false)), Digest(ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(false))); });
            runner.Add("Japanese digest deterministic", delegate { PureAssert.AreEqual(Digest(ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(true)), Digest(ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(true))); });
            runner.Add("Research DTD prohibited", delegate { PureAssert.Throws<XmlException>(delegate { Parse("<!DOCTYPE Defs [<!ENTITY x SYSTEM 'file:///secret'>]><Defs>&x;</Defs>"); }); });
            runner.Add("Research translations exact parity", delegate {
                Dictionary<string, string> en = Keys(ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(false));
                Dictionary<string, string> ja = Keys(ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(true));
                PureAssert.AreEqual(en.Count, ja.Count); PureAssert.IsTrue(en.Count > 0);
                foreach (string key in en.Keys) { PureAssert.IsTrue(ja.ContainsKey(key)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(en[key])); PureAssert.IsFalse(String.IsNullOrWhiteSpace(ja[key])); }
            });
            runner.Add("Research fixture valid", delegate { Validate(Fixture("B", "C", null)); });
            runner.Add("Research validator rejects two node cycle", delegate { PureAssert.Throws<InvalidOperationException>(delegate { Validate(Fixture("B", "A", null)); }, "cycle"); });
            runner.Add("Research validator rejects three node cycle", delegate { PureAssert.Throws<InvalidOperationException>(delegate { Validate(Fixture("B", "C", "A")); }, "cycle"); });
            runner.Add("Research validator rejects self dependency", delegate { PureAssert.Throws<InvalidOperationException>(delegate { Validate(Fixture("A", null, null)); }, "cycle"); });
            runner.Add("Research validator rejects dangling dependency", delegate { PureAssert.Throws<InvalidOperationException>(delegate { Validate(Fixture("Missing", null, null)); }, "missing prerequisite"); });
            runner.Add("Research validator rejects duplicate defName", delegate { PureAssert.Throws<InvalidOperationException>(delegate { Validate("<Defs>" + Project("A", "0", "0", null) + Project("A", "1", "0", null) + "</Defs>"); }, "defName"); });
            runner.Add("Research validator rejects negative cost", delegate { PureAssert.Throws<InvalidOperationException>(delegate { Validate(Fixture(null, null, null).Replace("<baseCost>500</baseCost>", "<baseCost>-1</baseCost>")); }, "cost"); });
            runner.Add("Research validator rejects Anomaly", delegate { PureAssert.Throws<InvalidOperationException>(delegate { Validate(Fixture(null, null, null).Replace("<Defs>", "<Defs><!-- Anomaly -->")); }, "anomaly"); });
            runner.Add("Research validator rejects coordinate collision", delegate { PureAssert.Throws<InvalidOperationException>(delegate { Validate("<Defs>" + Project("A", "1.0", "0", null) + Project("B", "1.00", "0.0", null) + "</Defs>"); }, "coordinate"); });
        }
    }
}
