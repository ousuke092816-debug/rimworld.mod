using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

internal static class CultureTraderKindXmlExporterTests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static XmlDocument Parse(string value) { XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(value); return doc; }
    public static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        try
        {
            string defsText = CultureTraderKindXmlExporter.ExportDefsXml();
            string enText = CultureTraderKindXmlExporter.ExportDefInjectedXml(false);
            string jaText = CultureTraderKindXmlExporter.ExportDefInjectedXml(true);
            string patchText = CultureTraderKindXmlExporter.ExportFactionPatchesXml();
            Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR");
            Check(defsText == CultureTraderKindXmlExporter.ExportDefsXml(), "Culture-independent defs");
            Check(enText == CultureTraderKindXmlExporter.ExportDefInjectedXml(false), "Deterministic EN");
            Check(jaText == CultureTraderKindXmlExporter.ExportDefInjectedXml(true), "Deterministic JA");
            Check(patchText == CultureTraderKindXmlExporter.ExportFactionPatchesXml(), "Deterministic patches");
            Check((defsText + enText + jaText + patchText).IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) < 0, "Excluded DLC");
            XmlDocument defs = Parse(defsText), en = Parse(enText), ja = Parse(jaText), patches = Parse(patchText);
            Check(defs.DocumentElement.Name == "Defs" && defs.DocumentElement.ChildNodes.Count == 18, "18 defs");
            Check(en.DocumentElement.Name == "LanguageData" && en.DocumentElement.ChildNodes.Count == 18, "18 EN translations");
            Check(ja.DocumentElement.Name == "LanguageData" && ja.DocumentElement.ChildNodes.Count == 18, "18 JA translations");
            Check(patches.DocumentElement.Name == "Patch" && patches.DocumentElement.ChildNodes.Count == 18, "18 patches");
            string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
            string[] japanese = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
            string[] types = { "Caravan", "Base", "Orbital" };
            string[] fields = { "caravanTraderKinds", "baseTraderKinds", "orbitalTraderKinds" };
            Dictionary<string, CultureContentItem> catalogue = new Dictionary<string, CultureContentItem>(StringComparer.Ordinal);
            foreach (CultureContentItem item in SixCultureContentCatalogue.CreateStandard60()) catalogue.Add(item.DefName, item);
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string culture in cultures)
            {
                int c = Array.IndexOf(cultures, culture);
                for (int i = 0; i < types.Length; i++)
                {
                    string id = "INH_Trader_" + culture + "_" + types[i];
                    XmlNode node = defs.SelectSingleNode("/Defs/TraderKindDef[defName='" + id + "']");
                    Check(node != null && ids.Add(id) && Regex.IsMatch(id, "^[A-Za-z0-9_]+$"), "Unique ID " + id);
                    Check(node.Attributes.Count == 0 && node.ChildNodes.Count == 7, "Known fields");
                    Check(node["faction"].InnerText == "INH_Faction_" + culture, "Faction");
                    Check(node["orbital"].InnerText == (i == 2 ? "true" : "false"), "Orbital");
                    Check(node["requestable"].InnerText == (i == 0 ? "true" : "false"), "Requestable");
                    Check(node["commonality"].InnerText == "1", "Commonality");
                    Check(en.DocumentElement[id + ".label"].InnerText == node["label"].InnerText, "EN label");
                    Check(ja.DocumentElement[id + ".label"].InnerText.StartsWith(japanese[c], StringComparison.Ordinal), "JA label");
                    XmlNodeList stocks = node.SelectNodes("stockGenerators/li");
                    Check(stocks.Count == 8, "Stock count");
                    HashSet<string> stockIds = new HashSet<string>(StringComparer.Ordinal);
                    foreach (XmlNode stock in stocks)
                    {
                        Check(stock.Attributes["Class"].Value == "StockGenerator_SingleDef" && stock.ChildNodes.Count == 2, "Stock generator shape");
                        Check(stockIds.Add(stock["thingDef"].InnerText), "Duplicate stock");
                        string[] range = stock["countRange"].InnerText.Split('~');
                        int min = Int32.Parse(range[0], CultureInfo.InvariantCulture), max = Int32.Parse(range[1], CultureInfo.InvariantCulture);
                        Check(range.Length == 2 && min > 0 && max >= min, "Stock range");
                    }
                    foreach (string staple in new string[] { "Silver", "MedicineIndustrial", "ComponentIndustrial", "Pemmican", "Cloth" }) Check(stockIds.Contains(staple), "Staple " + staple);
                    foreach (string prefix in new string[] { "INH_Good_", "INH_Wep_", "INH_App_" })
                    {
                        int matches = 0; foreach (string item in stockIds) if (item.StartsWith(prefix + culture, StringComparison.Ordinal))
                        {
                            matches++;
                            CultureContentItem known;
                            Check(catalogue.TryGetValue(item, out known), "Unknown catalogue item " + item);
                            CultureContentKind kind = prefix == "INH_Good_" ? CultureContentKind.TradeGood : prefix == "INH_Wep_" ? CultureContentKind.Weapon : CultureContentKind.Apparel;
                            Check(known.Kind == kind && known.CultureKey == culture.ToLowerInvariant() && known.AllowTradePurchase, "Catalogue classification " + item);
                        }
                        Check(matches == 1, "Culture stock " + prefix);
                    }
                    string path = "Defs/FactionDef[defName=\"INH_Faction_" + culture + "\"]";
                    XmlNode op = patches.SelectSingleNode("/Patch/Operation[xpath='" + path + "/" + fields[i] + "']");
                    Check(op != null && op.Attributes["Class"].Value == "PatchOperationConditional", "Conditional patch");
                    Check(op["match"].Attributes["Class"].Value == "PatchOperationAdd" && op["match"]["xpath"].InnerText == path + "/" + fields[i] && op["match"]["value"]["li"].InnerText == id, "Append branch");
                    Check(op["nomatch"].Attributes["Class"].Value == "PatchOperationAdd" && op["nomatch"]["xpath"].InnerText == path && op["nomatch"]["value"][fields[i]]["li"].InnerText == id, "Create branch");
                }
            }
            Console.WriteLine("PASS: " + checks + " checks in " + watch.ElapsedMilliseconds + " ms"); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
