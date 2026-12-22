using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;

internal static class CultureBackstoryXmlExporterTests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static XmlDocument Parse(string text)
    {
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(text); return doc;
    }
    public static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        try
        {
            string defsText = CultureBackstoryXmlExporter.ExportDefsXml();
            string enText = CultureBackstoryXmlExporter.ExportDefInjectedXml(false);
            string jaText = CultureBackstoryXmlExporter.ExportDefInjectedXml(true);
            Check(defsText == CultureBackstoryXmlExporter.ExportDefsXml(), "Deterministic defs");
            Check(enText == CultureBackstoryXmlExporter.ExportDefInjectedXml(false), "Deterministic EN");
            Check(jaText == CultureBackstoryXmlExporter.ExportDefInjectedXml(true), "Deterministic JA");
            XmlDocument defs = Parse(defsText), en = Parse(enText), ja = Parse(jaText);
            Check(defs.DocumentElement.Name == "Defs", "Defs root");
            Check(en.DocumentElement.Name == "LanguageData" && ja.DocumentElement.Name == "LanguageData", "Language roots");
            Check(defs.DocumentElement.ChildNodes.Count == 48, "48 defs");
            Check(en.DocumentElement.ChildNodes.Count == 144 && ja.DocumentElement.ChildNodes.Count == 144, "Translation count");
            string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
            string[] culturesJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
            HashSet<string> skills = new HashSet<string>(new string[] { "Shooting", "Melee", "Construction", "Mining", "Cooking", "Plants", "Animals", "Crafting", "Artistic", "Medicine", "Social", "Intellectual" }, StringComparer.Ordinal);
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode key in en.DocumentElement.ChildNodes) Check(keys.Add(key.Name), "duplicate EN key");
            keys.Clear(); foreach (XmlNode key in ja.DocumentElement.ChildNodes) Check(keys.Add(key.Name), "duplicate JA key");
            for (int c = 0; c < cultures.Length; c++)
            {
                XmlNodeList group = defs.SelectNodes("/Defs/BackstoryDef[spawnCategories/li='INH_BackstoryCat_" + cultures[c] + "']");
                Check(group.Count == 8, "Eight per culture");
                int children = 0, adults = 0;
                foreach (XmlNode def in group)
                {
                    string id = def["defName"].InnerText;
                    Check(Regex.IsMatch(id, "^INH_Backstory_[A-Za-z0-9_]+$"), "invalid ID");
                    Check(ids.Add(id), "duplicate ID");
                    Check(id.StartsWith("INH_Backstory_" + cultures[c] + "_", StringComparison.Ordinal), "Culture ID");
                    Check(def.Attributes.Count == 0 && def.SelectNodes("spawnCategories/li").Count == 1, "Base-game category");
                    string slot = def["slot"].InnerText;
                    if (slot == "Childhood") children++; else if (slot == "Adulthood") adults++; else throw new Exception("slot");
                    int sum = 0, count = 0;
                    foreach (XmlNode skill in def["skillGains"].ChildNodes)
                    {
                        Check(skills.Contains(skill.Name), "Vanilla skill");
                        int amount = Int32.Parse(skill.InnerText, System.Globalization.CultureInfo.InvariantCulture);
                        Check(amount >= -3 && amount <= 5, "Skill range"); sum += amount; count++;
                    }
                    Check(count == 3 && sum == (slot == "Childhood" ? 4 : 7), "Balanced skill sum");
                    XmlNodeList disabled = def.SelectNodes("workDisables/li");
                    foreach (XmlNode tag in disabled) Check(tag.InnerText == "Violent", "Vanilla work tag");
                    if (disabled.Count != 0) Check(def["skillGains"]["Shooting"] == null && def["skillGains"]["Melee"] == null, "Disabled work has no skill modifiers");
                    foreach (string field in new string[] { "title", "titleShort", "description" })
                    {
                        XmlNode e = en.DocumentElement[id + "." + field], j = ja.DocumentElement[id + "." + field];
                        Check(e != null && j != null, "translation exists");
                        Check(e.InnerText == def[field].InnerText && j.InnerText.Length != 0 && e.InnerText != j.InnerText, "translation parity");
                        if (field == "description")
                        {
                            Check(e.InnerText.Contains("[PAWN_nameDef]") && j.InnerText.Contains("[PAWN_nameDef]"), "Vanilla pawn token");
                            Check(j.InnerText.Contains(culturesJa[c]), "Canonical Japanese culture");
                            Check(!e.InnerText.Contains("{") && !j.InnerText.Contains("{"), "No unexpanded grammar placeholders");
                        }
                    }
                }
                Check(children == 4 && adults == 4, "Four per slot");
            }
            Check(ids.Count == 48 && !defsText.Contains("Anomaly") && !enText.Contains("Anomaly") && !jaText.Contains("Anomaly"), "Unique and DLC-independent");
            watch.Stop(); Console.WriteLine("PASS: {0} checks in {1} ms", checks, watch.ElapsedMilliseconds); return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
