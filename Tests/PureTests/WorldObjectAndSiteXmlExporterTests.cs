using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class WorldObjectAndSiteXmlExporterTests
    {
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Sites = { "AgriculturalVillage", "MiningOutpost", "TradingPost", "Waystation", "CityDistrictVisit", "RefugeeCamp", "CulturalRelayBeacon", "AncientRelicSite" };
        private static readonly string[] Labels = { "agricultural village", "mining outpost", "trading post", "waystation", "city district visit", "refugee camp", "cultural relay beacon", "ancient relic site" };
        private static readonly string[] Sizes = { "0.8", "1.0", "1.2", "1.4" };
        private static XmlDocument Parse(string xml)
        {
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            return document;
        }
        private static string Hash(string[] parts)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                foreach (string part in parts)
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(part);
                    uint length = (uint)bytes.Length;
                    stream.WriteByte((byte)(length >> 24)); stream.WriteByte((byte)(length >> 16));
                    stream.WriteByte((byte)(length >> 8)); stream.WriteByte((byte)length);
                    stream.Write(bytes, 0, bytes.Length);
                }
                using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }
        private static string RemoveOrDuplicate(string xml, string xpath, bool duplicate)
        {
            XmlDocument document = Parse(xml); XmlNode node = document.SelectSingleNode(xpath);
            if (duplicate) node.ParentNode.AppendChild(node.CloneNode(true)); else node.ParentNode.RemoveChild(node);
            return document.OuterXml;
        }
        public static void Register(TestSuiteRunner runner)
        {
            string defs = WorldObjectAndSiteXmlExporter.ExportDefsXml();
            string en = WorldObjectAndSiteXmlExporter.ExportKeyedXml(false);
            string ja = WorldObjectAndSiteXmlExporter.ExportKeyedXml(true);
            XmlDocument document = Parse(defs), english = Parse(en), japanese = Parse(ja);
            runner.Add("World XML roots and counts", delegate { PureAssert.AreEqual("Defs", document.DocumentElement.Name); PureAssert.AreEqual(28, document.SelectNodes("/Defs/WorldObjectDef[defName]").Count); PureAssert.AreEqual(4, document.SelectNodes("/Defs/SitePartDef").Count); PureAssert.AreEqual(33, document.DocumentElement.ChildNodes.Count); PureAssert.AreEqual("LanguageData", english.DocumentElement.Name); PureAssert.AreEqual("LanguageData", japanese.DocumentElement.Name); });
            runner.Add("World XML own abstract base", delegate { XmlNode n = document.SelectSingleNode("/Defs/WorldObjectDef[@Name='INH_WorldObjectBase' and @Abstract='True']"); PureAssert.IsNotNull(n); PureAssert.IsNull(n.SelectSingleNode("defName")); PureAssert.AreEqual("Settlement", n.SelectSingleNode("worldObjectClass").InnerText); PureAssert.AreEqual("World/WorldObjects/TribalSettlement", n.SelectSingleNode("texture").InnerText); PureAssert.AreEqual("true", n.SelectSingleNode("expandingIcon").InnerText); PureAssert.AreEqual("10", n.SelectSingleNode("expandingIconPriority").InnerText); PureAssert.AreEqual("true", n.SelectSingleNode("canHaveFaction").InnerText); PureAssert.AreEqual(0, document.SelectNodes("//expandingIconDrawSize").Count); });
            runner.Add("World XML unique defNames and keys", delegate {
                HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode n in document.SelectNodes("/Defs/*[defName]")) { PureAssert.AreEqual(1, n.SelectNodes("defName").Count); PureAssert.IsTrue(ids.Add(n.SelectSingleNode("defName").InnerText)); }
                foreach (XmlDocument lang in new XmlDocument[] { english, japanese }) { HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal); foreach (XmlNode n in lang.DocumentElement.ChildNodes) PureAssert.IsTrue(keys.Add(n.Name)); PureAssert.AreEqual(64, keys.Count); }
            });
            runner.Add("World XML exact language parity", delegate {
                HashSet<string> a = new HashSet<string>(StringComparer.Ordinal), b = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode n in english.DocumentElement.ChildNodes) { PureAssert.IsFalse(String.IsNullOrWhiteSpace(n.InnerText)); a.Add(n.Name); }
                foreach (XmlNode n in japanese.DocumentElement.ChildNodes) { PureAssert.IsFalse(String.IsNullOrWhiteSpace(n.InnerText)); b.Add(n.Name); }
                PureAssert.AreEqual(64, a.Count); PureAssert.IsTrue(a.SetEquals(b));
            });
            for (int n = 0; n < Nations.Length; n++) for (int t = 1; t <= 4; t++)
            {
                string nation = Nations[n]; int tier = t; string id = "INH_City_" + nation + "_Tier" + tier;
                AddDefinitionTests(runner, document, english, japanese, id, true, nation + " city (tier " + tier + ")", Sizes[tier - 1], false);
            }
            for (int i = 0; i < Sites.Length; i++)
                AddDefinitionTests(runner, document, english, japanese, "INH_" + Sites[i], i < 4, Labels[i], null, i == 7);
            runner.Add("World XML excludes Anomaly", delegate { foreach (string xml in new string[] { defs, en, ja }) PureAssert.AreEqual(-1, xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase)); });
            runner.Add("World XML validates complete catalog", delegate { WorldObjectAndSiteXmlExporter.Validate(defs, en, ja); });
            runner.Add("World XML independent framed SHA256", delegate { string digest = WorldObjectAndSiteXmlExporter.ComputeDigest(defs, en, ja); PureAssert.AreEqual(64, digest.Length); PureAssert.AreEqual(Hash(new string[] { defs, en, ja }), digest); });
            runner.Add("World XML repeated output and digest", delegate { PureAssert.AreEqual(defs, WorldObjectAndSiteXmlExporter.ExportDefsXml()); PureAssert.AreEqual(en, WorldObjectAndSiteXmlExporter.ExportKeyedXml(false)); PureAssert.AreEqual(ja, WorldObjectAndSiteXmlExporter.ExportKeyedXml(true)); PureAssert.AreEqual(WorldObjectAndSiteXmlExporter.ComputeDigest(defs, en, ja), WorldObjectAndSiteXmlExporter.ComputeDigest(WorldObjectAndSiteXmlExporter.ExportDefsXml(), WorldObjectAndSiteXmlExporter.ExportKeyedXml(false), WorldObjectAndSiteXmlExporter.ExportKeyedXml(true))); });
            string[] paths = { "/Defs/WorldObjectDef", "/Defs/SitePartDef", "/Defs/WorldObjectDef/defName", "/Defs/WorldObjectDef/label", "/Defs/WorldObjectDef/description", "/Defs/WorldObjectDef/expandingIconTexture", "/Defs/WorldObjectDef/worldObjectClass", "/Defs/SitePartDef/siteTexture", "/Defs/SitePartDef/expandingIconTexture", "/Defs/SitePartDef/considerEnteringAsAttack" };
            foreach (string pathValue in paths)
            {
                string path = pathValue;
                foreach (bool dupValue in new bool[] { false, true })
                {
                    bool duplicate = dupValue;
                    runner.Add("World XML rejects " + (duplicate ? "duplicate " : "missing ") + path, delegate { PureAssert.Throws<InvalidDataException>(delegate { WorldObjectAndSiteXmlExporter.Validate(RemoveOrDuplicate(defs, path, duplicate), en, ja); }); });
                }
            }
            runner.Add("World XML rejects null defs", delegate { PureAssert.Throws<ArgumentNullException>(delegate { WorldObjectAndSiteXmlExporter.Validate(null, en, ja); }); });
            runner.Add("World XML rejects null English", delegate { PureAssert.Throws<ArgumentNullException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs, null, ja); }); });
            runner.Add("World XML rejects null Japanese", delegate { PureAssert.Throws<ArgumentNullException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs, en, null); }); });
            runner.Add("World XML rejects malformed defs", delegate { PureAssert.Throws<XmlException>(delegate { WorldObjectAndSiteXmlExporter.Validate("<Defs>", en, ja); }); });
            runner.Add("World XML rejects malformed English", delegate { PureAssert.Throws<XmlException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs, "<LanguageData>", ja); }); });
            runner.Add("World XML rejects malformed Japanese", delegate { PureAssert.Throws<XmlException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs, en, "<LanguageData>"); }); });
            runner.Add("World XML rejects DTD", delegate { PureAssert.Throws<XmlException>(delegate { WorldObjectAndSiteXmlExporter.Validate("<!DOCTYPE Defs [<!ENTITY x SYSTEM 'file:///missing'>]><Defs>&x;</Defs>", en, ja); }); });
            runner.Add("World XML rejects excluded DLC case insensitive", delegate { PureAssert.Throws<InvalidDataException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs, en, ja.Replace("LanguageData", "aNoMaLy")); }); });
            runner.Add("World XML rejects altered DLC gate", delegate { PureAssert.Throws<InvalidDataException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs.Replace("Ludeon.RimWorld.Odyssey", "Ludeon.RimWorld.Biotech"), en, ja); }); });
            runner.Add("World XML rejects changed parent", delegate { PureAssert.Throws<InvalidDataException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs.Replace("INH_WorldObjectBase", "OtherBase"), en, ja); }); });
            runner.Add("World XML rejects extra field", delegate { PureAssert.Throws<InvalidDataException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs.Replace("</Defs>", "<extra /></Defs>"), en, ja); }); });
            runner.Add("World XML rejects comment", delegate { PureAssert.Throws<InvalidDataException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs.Replace("</Defs>", "<!-- tampered --></Defs>"), en, ja); }); });
            runner.Add("World XML rejects processing instruction", delegate { PureAssert.Throws<InvalidDataException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs.Replace("</Defs>", "<?tampered value?></Defs>"), en, ja); }); });
            runner.Add("World XML rejects altered English key", delegate { PureAssert.Throws<InvalidDataException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs, en.Replace("INH_RefugeeCamp_Label", "INH_RefugeeCamp_Broken"), ja); }); });
            runner.Add("World XML rejects altered Japanese value", delegate { PureAssert.Throws<InvalidDataException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs, en, ja.Replace("</INH_RefugeeCamp_Label>", "x</INH_RefugeeCamp_Label>")); }); });
            runner.Add("World XML rejects swapped languages", delegate { PureAssert.Throws<InvalidDataException>(delegate { WorldObjectAndSiteXmlExporter.Validate(defs, ja, en); }); });
            runner.Add("World XML digest rejects tampering", delegate { PureAssert.Throws<InvalidDataException>(delegate { WorldObjectAndSiteXmlExporter.ComputeDigest(defs, en.Replace("agricultural village", "changed"), ja); }); });
        }
        private static void AddDefinitionTests(TestSuiteRunner runner, XmlDocument doc, XmlDocument en, XmlDocument ja, string id, bool world, string label, string size, bool odyssey)
        {
            string path = "/Defs/" + (world ? "WorldObjectDef" : "SitePartDef") + "[defName='" + id + "']";
            runner.Add("World definition identity " + id, delegate { PureAssert.AreEqual(1, doc.SelectNodes(path).Count); XmlNode node = doc.SelectSingleNode(path); PureAssert.AreEqual(label, node.SelectSingleNode("label").InnerText); PureAssert.AreEqual("A " + label + ".", node.SelectSingleNode("description").InnerText); });
            runner.Add("World definition fields " + id, delegate {
                XmlNode node = doc.SelectSingleNode(path); XmlNode gate = node.Attributes["MayRequire"];
                if (odyssey) { PureAssert.IsNotNull(gate); PureAssert.AreEqual("Ludeon.RimWorld.Odyssey", gate.Value); } else PureAssert.IsNull(gate);
                if (world) { PureAssert.AreEqual("INH_WorldObjectBase", node.Attributes["ParentName"].Value); PureAssert.AreEqual("World/WorldObjects/Expanding/Town", node.SelectSingleNode("expandingIconTexture").InnerText); PureAssert.IsNull(node.SelectSingleNode("expandingIconDrawSize")); }
                else { PureAssert.IsNull(node.Attributes["ParentName"]); PureAssert.AreEqual("World/WorldObjects/Sites/Outpost", node.SelectSingleNode("siteTexture").InnerText); PureAssert.AreEqual("World/WorldObjects/Expanding/Sites/Outpost", node.SelectSingleNode("expandingIconTexture").InnerText); PureAssert.AreEqual("false", node.SelectSingleNode("considerEnteringAsAttack").InnerText); }
            });
            runner.Add("World definition bilingual keys " + id, delegate { XmlNode el = en.DocumentElement[id + "_Label"], ed = en.DocumentElement[id + "_Description"], jl = ja.DocumentElement[id + "_Label"], jd = ja.DocumentElement[id + "_Description"]; PureAssert.IsNotNull(el); PureAssert.IsNotNull(ed); PureAssert.IsNotNull(jl); PureAssert.IsNotNull(jd); PureAssert.AreEqual(label, el.InnerText); PureAssert.AreEqual("A " + label + ".", ed.InnerText); PureAssert.IsFalse(String.IsNullOrWhiteSpace(jl.InnerText)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(jd.InnerText)); });
        }
    }
}
