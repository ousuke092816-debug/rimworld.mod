using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;

internal static class CultureThoughtAndMoodXmlExporterTests
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }
    private static XmlDocument Parse(string text)
    {
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(text); return doc;
    }
    public static int Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        try
        {
            string xml = CultureThoughtAndMoodXmlExporter.ExportDefsXml();
            string en = CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(false);
            string ja = CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(true);
            Check(xml == CultureThoughtAndMoodXmlExporter.ExportDefsXml(), "Deterministic defs");
            Check(en == CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(false), "Deterministic EN");
            Check(ja == CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(true), "Deterministic JA");
            XmlDocument defs = Parse(xml), english = Parse(en), japanese = Parse(ja);
            Check(defs.DocumentElement.Name == "Defs", "Defs root");
            Check(english.DocumentElement.Name == "LanguageData" && japanese.DocumentElement.Name == "LanguageData", "Language roots");
            XmlNodeList nodes = defs.SelectNodes("/Defs/ThoughtDef");
            Check(nodes.Count == 30 && defs.DocumentElement.ChildNodes.Count == 30, "30 defs only");
            Check(english.DocumentElement.ChildNodes.Count == 60 && japanese.DocumentElement.ChildNodes.Count == 60, "60 keys per language");
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in nodes)
            {
                string id = node["defName"].InnerText;
                Check(Regex.IsMatch(id, "^INH_Thought_[A-Za-z0-9_]+$"), "Def name: " + id);
                Check(ids.Add(id), "Duplicate def: " + id);
                Check(node.Attributes.Count == 0 && node.ChildNodes.Count == 4, "Unexpected def fields");
                double days = Double.Parse(node["durationDays"].InnerText, CultureInfo.InvariantCulture);
                int limit = Int32.Parse(node["stackLimit"].InnerText, CultureInfo.InvariantCulture);
                XmlNodeList stages = node.SelectNodes("stages/li");
                Check(days >= 0.5 && days <= 15 && limit >= 1 && limit <= 3, "Duration/limit");
                Check(stages.Count == 1 && stages[0].ChildNodes.Count == 3, "One complete stage");
                double mood = Double.Parse(stages[0]["baseMoodEffect"].InnerText, CultureInfo.InvariantCulture);
                Check(mood >= -12 && mood <= 12, "Mood range");
                foreach (string field in new string[] { "label", "description" })
                {
                    string key = id + ".stages.0." + field;
                    XmlNode enNode = english.DocumentElement[key], jaNode = japanese.DocumentElement[key];
                    Check(enNode != null && jaNode != null, "Missing translation " + key);
                    Check(!String.IsNullOrWhiteSpace(enNode.InnerText) && !String.IsNullOrWhiteSpace(jaNode.InnerText), "Empty translation");
                    Check(enNode.InnerText == stages[0][field].InnerText, "English differs from def");
                    Check(enNode.InnerText != jaNode.InnerText, "Japanese not translated");
                }
            }
            string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
            string[] japaneseCultures = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
            string[] kinds = { "FestivalJoy", "AncestralArchitecturePride", "CulturalHospitality", "EvacuationResolve" };
            for (int i = 0; i < cultures.Length; i++)
                foreach (string kind in kinds)
                {
                    string id = "INH_Thought_" + cultures[i] + "_" + kind;
                    Check(ids.Contains(id), "Missing cultural thought " + id);
                    Check(japanese.DocumentElement[id + ".stages.0.label"].InnerText.Contains(japaneseCultures[i]), "Culture terminology");
                }
            foreach (string id in new string[] { "SwarmDread", "SphereSolidarity", "DelegatedSupplyRelief", "EvacueesWelcomed", "SettlementLost", "RebuildingHope" })
                Check(ids.Contains("INH_Thought_" + id), "Missing shared thought");
            Check(japanese.DocumentElement["INH_Thought_SwarmDread.stages.0.label"].InnerText.Contains("還元群"), "Swarm terminology");
            Check(japanese.DocumentElement["INH_Thought_SphereSolidarity.stages.0.label"].InnerText.Contains("継承圏"), "Sphere terminology");
            Check(!xml.Contains("Anomaly") && !en.Contains("Anomaly") && !ja.Contains("Anomaly"), "Excluded DLC");
            timer.Stop();
            Console.WriteLine("PASS: {0} checks in {1} ms", checks, timer.ElapsedMilliseconds);
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
