using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class CultureTraderKindXmlExporterTests
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Japanese = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] Types = { "Caravan", "Base", "Orbital" };
        private static readonly string[] EnglishTypes = { "trade caravan", "settlement trader", "orbital trader" };
        private static readonly string[] JapaneseTypes = { "交易隊", "拠点商人", "軌道商人" };
        private static readonly string[] Fields = { "caravanTraderKinds", "baseTraderKinds" };
        private static readonly string[] Vanilla = { "Silver", "MedicineIndustrial", "ComponentIndustrial", "Pemmican", "Cloth" };
        private static readonly string[,] Goods = {
            { "INH_Good_StarmoundTablet", "INH_Wep_StarmoundHammer", "INH_App_StarmoundMantle" },
            { "INH_Good_IrontreeSap", "INH_Wep_IrontreeSpear", "INH_App_IrontreeCoat" },
            { "INH_Good_ForgeIron", "INH_Wep_ForgeMaul", "INH_App_ForgeMask" },
            { "INH_Good_WhitecrownTextile", "INH_Wep_WhitecrownSpear", "INH_App_WhitecrownCoat" },
            { "INH_Good_TideringSalt", "INH_Wep_TideringHarpoon", "INH_App_TideringCoat" },
            { "INH_Good_SkymarkLens", "INH_Wep_SkymarkRifle", "INH_App_SkymarkCoat" }
        };

        private static XmlDocument Parse(string xml)
        {
            XmlDocument result = new XmlDocument();
            result.XmlResolver = null;
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) result.Load(reader);
            return result;
        }

        private static HashSet<string> Keys(XmlDocument document)
        {
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in document.DocumentElement.ChildNodes)
            {
                PureAssert.AreEqual(XmlNodeType.Element, node.NodeType);
                PureAssert.IsTrue(keys.Add(node.Name));
                PureAssert.IsFalse(String.IsNullOrWhiteSpace(node.InnerText));
            }
            return keys;
        }

        public static void Register(TestSuiteRunner runner)
        {
            string defsXml = CultureTraderKindXmlExporter.ExportDefsXml();
            string enXml = CultureTraderKindXmlExporter.ExportDefInjectedXml(false);
            string jaXml = CultureTraderKindXmlExporter.ExportDefInjectedXml(true);
            string patchesXml = CultureTraderKindXmlExporter.ExportFactionPatchesXml();
            XmlDocument defs = Parse(defsXml), en = Parse(enXml), ja = Parse(jaXml), patches = Parse(patchesXml);
            Dictionary<string, CultureContentItem> catalogue = new Dictionary<string, CultureContentItem>(StringComparer.Ordinal);
            foreach (CultureContentItem item in SixCultureContentCatalogue.CreateStandard60()) catalogue.Add(item.DefName, item);

            runner.Add("Trader roots and exact counts", delegate {
                PureAssert.AreEqual("Defs", defs.DocumentElement.Name);
                PureAssert.AreEqual(18, defs.DocumentElement.ChildNodes.Count);
                PureAssert.AreEqual(18, defs.SelectNodes("/Defs/TraderKindDef").Count);
                PureAssert.AreEqual("LanguageData", en.DocumentElement.Name);
                PureAssert.AreEqual("LanguageData", ja.DocumentElement.Name);
                PureAssert.AreEqual("Patch", patches.DocumentElement.Name);
                PureAssert.AreEqual(12, patches.SelectNodes("/Patch/Operation").Count);
                PureAssert.AreEqual(-1, patchesXml.IndexOf("orbitalTraderKinds", StringComparison.Ordinal));
            });
            runner.Add("Trader unique valid names and exact matrix", delegate {
                HashSet<string> expected = new HashSet<string>(StringComparer.Ordinal), actual = new HashSet<string>(StringComparer.Ordinal);
                foreach (string culture in Cultures) foreach (string type in Types) expected.Add("INH_Trader_" + culture + "_" + type);
                foreach (XmlNode node in defs.SelectNodes("/Defs/TraderKindDef")) {
                    PureAssert.AreEqual(1, node.SelectNodes("defName").Count);
                    string name = node["defName"].InnerText;
                    PureAssert.IsTrue(Regex.IsMatch(name, "\\A[A-Za-z0-9_]+\\z"));
                    PureAssert.IsTrue(actual.Add(name));
                }
                PureAssert.IsTrue(expected.SetEquals(actual));
                foreach (string type in Types) PureAssert.AreEqual(6, defs.SelectNodes("/Defs/TraderKindDef[substring(defName, string-length(defName) - " + (type.Length - 1) + ")='" + type + "']").Count);
            });
            runner.Add("Trader language key parity and coverage", delegate {
                HashSet<string> expected = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode node in defs.SelectNodes("/Defs/TraderKindDef")) expected.Add(node["defName"].InnerText + ".label");
                HashSet<string> english = Keys(en), japanese = Keys(ja);
                PureAssert.AreEqual(18, english.Count);
                PureAssert.AreEqual(18, japanese.Count);
                PureAssert.IsTrue(expected.SetEquals(english));
                PureAssert.IsTrue(expected.SetEquals(japanese));
            });
            runner.Add("Trader exported stock is limited to catalogue and known base game items", delegate {
                HashSet<string> vanilla = new HashSet<string>(Vanilla, StringComparer.Ordinal);
                int custom = 0;
                foreach (XmlNode node in defs.SelectNodes("/Defs/TraderKindDef/stockGenerators/li/thingDef")) {
                    string name = node.InnerText;
                    PureAssert.IsTrue(Regex.IsMatch(name, "\\A[A-Za-z0-9_]+\\z"));
                    if (name.StartsWith("INH_", StringComparison.Ordinal)) { PureAssert.IsTrue(catalogue.ContainsKey(name)); custom++; }
                    else PureAssert.IsTrue(vanilla.Contains(name));
                }
                PureAssert.AreEqual(54, custom);
            });
            runner.Add("Trader output excludes Anomaly and DLC-only gates", delegate {
                foreach (string xml in new string[] { defsXml, enXml, jaXml, patchesXml }) PureAssert.AreEqual(-1, xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase));
                PureAssert.AreEqual(0, defs.SelectNodes("//*[@MayRequire or @ParentName]").Count);
            });
            runner.Add("Trader output deterministic", delegate {
                PureAssert.AreEqual(defsXml, CultureTraderKindXmlExporter.ExportDefsXml());
                PureAssert.AreEqual(enXml, CultureTraderKindXmlExporter.ExportDefInjectedXml(false));
                PureAssert.AreEqual(jaXml, CultureTraderKindXmlExporter.ExportDefInjectedXml(true));
                PureAssert.AreEqual(patchesXml, CultureTraderKindXmlExporter.ExportFactionPatchesXml());
            });

            for (int c = 0; c < Cultures.Length; c++) for (int t = 0; t < Types.Length; t++)
            {
                int culture = c, type = t;
                string id = "INH_Trader_" + Cultures[culture] + "_" + Types[type];
                string path = "/Defs/TraderKindDef[defName='" + id + "']";
                string factionPath = "Defs/FactionDef[defName=\"INH_Faction_" + Cultures[culture] + "\"]";
                runner.Add("Trader definition " + id, delegate {
                    PureAssert.AreEqual(1, defs.SelectNodes(path).Count);
                    XmlNode node = defs.SelectSingleNode(path);
                    PureAssert.AreEqual(0, node.Attributes.Count);
                    PureAssert.AreEqual(7, node.ChildNodes.Count);
                    foreach (string field in new string[] { "defName", "label", "commonality", "orbital", "requestable", "faction", "stockGenerators" }) PureAssert.AreEqual(1, node.SelectNodes(field).Count);
                });
                runner.Add("Trader flags and faction " + id, delegate {
                    XmlNode node = defs.SelectSingleNode(path);
                    PureAssert.AreEqual("1", node["commonality"].InnerText);
                    PureAssert.AreEqual(type == 2 ? "true" : "false", node["orbital"].InnerText);
                    PureAssert.AreEqual(type == 0 ? "true" : "false", node["requestable"].InnerText);
                    PureAssert.AreEqual("INH_Faction_" + Cultures[culture], node["faction"].InnerText);
                });
                runner.Add("Trader bilingual label " + id, delegate {
                    string key = id + ".label";
                    PureAssert.IsNotNull(en.DocumentElement[key]); PureAssert.IsNotNull(ja.DocumentElement[key]);
                    PureAssert.AreEqual(Cultures[culture] + " " + EnglishTypes[type], en.DocumentElement[key].InnerText);
                    PureAssert.AreEqual(Japanese[culture] + "の" + JapaneseTypes[type], ja.DocumentElement[key].InnerText);
                    PureAssert.AreEqual(en.DocumentElement[key].InnerText, defs.SelectSingleNode(path + "/label").InnerText);
                });
                runner.Add("Trader stock generators " + id, delegate {
                    XmlNodeList stock = defs.SelectNodes(path + "/stockGenerators/li");
                    PureAssert.AreEqual(8, stock.Count);
                    for (int i = 0; i < stock.Count; i++) {
                        XmlNode generator = stock[i];
                        PureAssert.AreEqual(1, generator.Attributes.Count);
                        PureAssert.AreEqual("StockGenerator_SingleDef", generator.Attributes["Class"].Value);
                        PureAssert.AreEqual(2, generator.ChildNodes.Count);
                        PureAssert.AreEqual(1, generator.SelectNodes("thingDef").Count);
                        PureAssert.AreEqual(1, generator.SelectNodes("countRange").Count);
                        string expected = i < 5 ? Vanilla[i] : Goods[culture, i - 5];
                        PureAssert.AreEqual(expected, generator["thingDef"].InnerText);
                        string range = i == 0 ? (type == 0 ? "750~1200" : type == 1 ? "800~3000" : "2000~4000") : i < 3 ? "10~20" : i == 3 ? "60~120" : i == 4 ? "100~200" : i == 5 ? "2~5" : "1~2";
                        PureAssert.AreEqual(range, generator["countRange"].InnerText);
                    }
                });
                for (int g = 0; g < 3; g++)
                {
                    int good = g;
                    runner.Add("Trader catalogue reference " + id + " slot " + good, delegate {
                        string name = defs.SelectNodes(path + "/stockGenerators/li/thingDef")[5 + good].InnerText;
                        PureAssert.IsTrue(catalogue.ContainsKey(name));
                        CultureContentItem item = catalogue[name];
                        PureAssert.AreEqual(Cultures[culture].ToLowerInvariant(), item.CultureKey);
                        PureAssert.AreEqual(good == 0 ? CultureContentKind.TradeGood : good == 1 ? CultureContentKind.Weapon : CultureContentKind.Apparel, item.Kind);
                        PureAssert.IsTrue(item.AllowTradePurchase);
                    });
                }
                runner.Add("Trader faction patch " + id, delegate {
                    XmlNodeList matching = patches.SelectNodes("/Patch/Operation[match/value/li='" + id + "']");
                    if (type == 2)
                    {
                        PureAssert.AreEqual(0, matching.Count);
                        return;
                    }
                    string field = Fields[type];
                    PureAssert.AreEqual(1, matching.Count);
                    XmlNode operation = matching[0];
                    PureAssert.AreEqual("PatchOperationConditional", operation.Attributes["Class"].Value);
                    PureAssert.AreEqual(factionPath + "/" + field, operation["xpath"].InnerText);
                    PureAssert.AreEqual("PatchOperationAdd", operation["match"].Attributes["Class"].Value);
                    PureAssert.AreEqual(factionPath + "/" + field, operation.SelectSingleNode("match/xpath").InnerText);
                    PureAssert.AreEqual(1, operation.SelectNodes("match/value/li").Count);
                    PureAssert.AreEqual(id, operation.SelectSingleNode("match/value/li").InnerText);
                    PureAssert.AreEqual("PatchOperationAdd", operation["nomatch"].Attributes["Class"].Value);
                    PureAssert.AreEqual(factionPath, operation.SelectSingleNode("nomatch/xpath").InnerText);
                    PureAssert.AreEqual(1, operation.SelectNodes("nomatch/value/" + field + "/li").Count);
                    PureAssert.AreEqual(id, operation.SelectSingleNode("nomatch/value/" + field + "/li").InnerText);
                });
            }
        }
    }
}
