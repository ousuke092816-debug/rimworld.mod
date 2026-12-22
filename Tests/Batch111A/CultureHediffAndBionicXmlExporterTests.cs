using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;
using Inheritance.Core;

internal static class CultureHediffAndBionicXmlExporterTests
{
    private static int checks;
    private static void Check(bool value, string message)
    {
        checks++;
        if (!value) throw new Exception(message);
    }
    private static XmlDocument Parse(string xml)
    {
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(xml); return doc;
    }
    private static string Text(XmlNode node, string name)
    {
        XmlNode child = node.SelectSingleNode(name);
        Check(child != null, "Missing " + name);
        return child.InnerText;
    }
    public static int Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        try
        {
            string defsText = CultureHediffAndBionicXmlExporter.ExportDefsXml();
            string enText = CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(false);
            string jaText = CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(true);
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                Check(defsText == CultureHediffAndBionicXmlExporter.ExportDefsXml(), "Locale-independent defs");
                Check(enText == CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(false), "Deterministic English");
                Check(jaText == CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(true), "Deterministic Japanese");
            }
            finally { Thread.CurrentThread.CurrentCulture = previous; }
            XmlDocument defs = Parse(defsText), en = Parse(enText), ja = Parse(jaText);
            Check(defs.DocumentElement.Name == "Defs" && defs.DocumentElement.ChildNodes.Count == 18, "18 defs");
            Check(en.DocumentElement.Name == "LanguageData" && en.DocumentElement.ChildNodes.Count == 36, "36 English keys");
            Check(ja.DocumentElement.Name == "LanguageData" && ja.DocumentElement.ChildNodes.Count == 36, "36 Japanese keys");
            string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
            string[] japaneseNames = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
            int[] counts = new int[cultures.Length];
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in defs.DocumentElement.ChildNodes)
            {
                Check(node.Name == "HediffDef" && node.Attributes.Count == 0, "Core HediffDef without parent or DLC dependency");
                string id = Text(node, "defName");
                Check(Regex.IsMatch(id, "^INH_Hediff_[A-Za-z0-9_]+$"), "Invalid defName " + id);
                Check(ids.Add(id), "Duplicate defName " + id);
                int culture = -1;
                for (int i = 0; i < cultures.Length; i++) if (id.StartsWith("INH_Hediff_" + cultures[i] + "_", StringComparison.Ordinal)) culture = i;
                Check(culture >= 0, "Unknown culture " + id); counts[culture]++;
                Check(Text(node, "hediffClass") == "HediffWithComps", "Class");
                Check(Text(node, "isBad") == "false", "Beneficial hediff");
                Check(Text(node, "initialSeverity") == "1" && Text(node, "maxSeverity") == "1", "Active stable stage");
                XmlNodeList stages = node.SelectNodes("stages/li");
                Check(stages.Count == 1 && stages[0].ChildNodes.Count == 1, "Exactly one clean stage");
                XmlNode effect = stages[0].FirstChild;
                if (effect.Name == "capMods")
                {
                    Check(effect.ChildNodes.Count == 1 && effect.FirstChild.Name == "li" && effect.FirstChild.ChildNodes.Count == 2, "Capacity shape");
                    string capacity = Text(effect.FirstChild, "capacity");
                    Check(capacity == "Manipulation" || capacity == "Moving" || capacity == "Sight" || capacity == "Breathing", "Core capacity");
                    double amount = Double.Parse(Text(effect.FirstChild, "offset"), CultureInfo.InvariantCulture);
                    Check(amount > 0 && amount <= 0.05, "Capacity bounds");
                }
                else
                {
                    Check(effect.Name == "statOffsets" && effect.ChildNodes.Count == 1, "Stat shape");
                    XmlNode stat = effect.FirstChild;
                    double amount = Double.Parse(stat.InnerText, CultureInfo.InvariantCulture);
                    if (stat.Name == "ComfyTemperatureMin") Check(amount >= -4 && amount < 0, "Cold bound");
                    else if (stat.Name == "ComfyTemperatureMax") Check(amount > 0 && amount <= 4, "Heat bound");
                    else
                    {
                        Check(stat.Name == "ArmorRating_Sharp" || stat.Name == "ArmorRating_Blunt" || stat.Name == "ImmunityGainSpeed", "Core stat");
                        Check(amount > 0 && amount <= 0.08, "Stat bound");
                    }
                }
                foreach (string field in new string[] { "label", "description" })
                {
                    string key = id + "." + field;
                    keys.Add(key);
                    XmlNode english = en.DocumentElement.SelectSingleNode(key), japanese = ja.DocumentElement.SelectSingleNode(key);
                    Check(english != null && japanese != null, "Missing localization " + key);
                    Check(english.InnerText == Text(node, field), "English mismatch " + key);
                    Check(!String.IsNullOrWhiteSpace(japanese.InnerText), "Empty Japanese " + key);
                    if (field == "label") Check(japanese.InnerText.Contains(japaneseNames[culture]), "Culture terminology " + key);
                }
            }
            for (int i = 0; i < counts.Length; i++) Check(counts[i] == 3, "Culture count " + cultures[i]);
            foreach (XmlNode node in en.DocumentElement.ChildNodes) Check(keys.Remove(node.Name), "Unexpected/duplicate English key " + node.Name);
            Check(keys.Count == 0, "English keys complete");
            HashSet<string> japaneseKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in ja.DocumentElement.ChildNodes)
            {
                Check(japaneseKeys.Add(node.Name), "Duplicate Japanese key " + node.Name);
                Check(en.DocumentElement.SelectSingleNode(node.Name) != null, "Unexpected Japanese key " + node.Name);
            }
            Check(!jaText.Contains("星塚") && !defsText.Contains("Ludeon.RimWorld."), "Canonical terminology and core dependencies");
            timer.Stop();
            Check(timer.ElapsedMilliseconds < 400, "Test runtime exceeded 400 ms");
            Console.WriteLine("Batch 111A: {0} checks passed, 0 failed ({1} ms)", checks, timer.ElapsedMilliseconds);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("Batch 111A failed: " + ex); return 1; }
    }
}
