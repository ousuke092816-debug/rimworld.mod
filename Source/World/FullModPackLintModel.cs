using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.World
{
    // Offline export audit only; it cannot establish runtime or native Def validity.
    public sealed class FullModPackLintReport
    {
        public ReadOnlyCollection<string> Artifacts { get; private set; }
        public ReadOnlyCollection<string> Violations { get; private set; }
        public bool Passed { get { return Violations.Count == 0; } }
        public string FullModPackLintDigest { get; private set; }
        internal FullModPackLintReport(List<string> artifacts, List<string> violations)
        {
            artifacts.Sort(StringComparer.Ordinal); violations.Sort(StringComparer.Ordinal);
            Artifacts = artifacts.AsReadOnly(); Violations = violations.AsReadOnly();
            FullModPackLintDigest = FullModPackLintXmlCodec.Hash(FullModPackLintXmlCodec.Body(Artifacts, Violations));
        }
    }

    public static class FullModPackLinter
    {
        private static void Add(Dictionary<string, string> files, string path, string xml)
        { files.Add(path, xml); }
        private static void Pair(Dictionary<string, string> files, string prefix, string en, string ja)
        { Add(files, prefix + "/English.xml", en); Add(files, prefix + "/Japanese.xml", ja); }
        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) doc.Load(reader);
            return doc;
        }
        public static FullModPackLintReport AuditStandard()
        {
            Dictionary<string, string> files = new Dictionary<string, string>(StringComparer.Ordinal);
            ContentPackExportPlan plan = ContentPackExportPlanner.BuildFullPlan();
            foreach (PlannedPackFile file in plan.AllFiles) Add(files, file.RelativePath, file.Utf8Content);
            Add(files, "Research/Defs.xml", ResearchAndScenarioXmlExporter.ExportResearchDefsXml());
            Pair(files, "Research/Languages", ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(false), ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(true));
            Add(files, "Research/Scenarios.xml", ResearchAndScenarioXmlExporter.ExportScenarioDefsXml());
            Pair(files, "Research/ScenarioLanguages", ResearchAndScenarioXmlExporter.ExportScenarioKeyedTranslationsXml(false), ResearchAndScenarioXmlExporter.ExportScenarioKeyedTranslationsXml(true));
            Add(files, "Faction/Defs.xml", FactionAndIncidentXmlExporter.ExportDefsXml());
            Pair(files, "Faction/Languages", FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(false), FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(true));
            Add(files, "WorldObjects/Defs.xml", WorldObjectAndSiteXmlExporter.ExportDefsXml());
            Pair(files, "WorldObjects/Languages", WorldObjectAndSiteXmlExporter.ExportKeyedXml(false), WorldObjectAndSiteXmlExporter.ExportKeyedXml(true));
            Add(files, "CultureCatalogue/Recipes.xml", CultureThingAndRecipeXmlExporter.ExportRecipeDefsXml());
            Pair(files, "CultureCatalogue/Languages", CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(false), CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(true));
            var entries = SpeciesAppearanceManifestExporter.CreateStandardManifest();
            var modules = InheritanceModuleGraph.CreateStandardManifest();
            Add(files, "Appearance/Manifest.xml", SpeciesAppearanceManifestExporter.ExportManifestXml(entries, modules));
            Add(files, "Appearance/Defs.xml", SpeciesAppearanceManifestExporter.ExportAlienRaceDefsXml(entries, modules));
            Pair(files, "Appearance/Languages", SpeciesAppearanceManifestExporter.ExportKeyedXml(entries, modules, false), SpeciesAppearanceManifestExporter.ExportKeyedXml(entries, modules, true));
            Add(files, "Ideology/Defs.xml", CultureIdeologyXmlExporter.ExportDefsXml());
            Pair(files, "Ideology/Keyed", CultureIdeologyXmlExporter.ExportKeyedXml(false), CultureIdeologyXmlExporter.ExportKeyedXml(true));
            Pair(files, "Ideology/MemeDefInjected", CultureIdeologyXmlExporter.ExportDefInjectedXml(false, true), CultureIdeologyXmlExporter.ExportDefInjectedXml(true, true));
            Pair(files, "Ideology/PreceptDefInjected", CultureIdeologyXmlExporter.ExportDefInjectedXml(false, false), CultureIdeologyXmlExporter.ExportDefInjectedXml(true, false));
            Add(files, "Royalty/Defs.xml", CultureTitleXmlExporter.ExportRoyalTitleDefs());
            Pair(files, "Royalty/Languages", CultureTitleXmlExporter.ExportKeyed(false), CultureTitleXmlExporter.ExportKeyed(true));
            List<string> artifacts = new List<string>(), errors = new List<string>();
            foreach (string v in plan.ValidationReport.Violations) errors.Add("Plan: " + v);
            Dictionary<string, string> defs = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, HashSet<string>> languages = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            List<KeyValuePair<string, string>> references = new List<KeyValuePair<string, string>>();
            int scenarioCount = 0, recipeCount = 0, incidentCount = 0;
            HashSet<string> vanillaExternalDefs = new HashSet<string>(new string[] {
                "Silver", "Steel", "MedicineIndustrial", "ComponentIndustrial", "MealSurvivalPack", "WoodLog", "Cloth",
                "Gun_BoltActionRifle", "Apparel_Duster", "Apparel_Parka",
                "PsychoidBrewing", "TreeSowing", "Brewing", "ComplexFurniture", "PassiveCooler", "Stonecutting", "ComplexClothing",
                "DrugProduction", "Cocoa", "Devilstrand", "CarpetMaking", "Pemmican", "Smithing", "RecurveBow", "PsychiteRefining",
                "WakeUpProduction", "GoJuiceProduction", "PenoxycylineProduction", "LongBlades", "PlateArmor", "Greatbow",
                "Electricity", "Batteries", "BiofuelRefining", "WatermillGenerator"
            }, StringComparer.Ordinal);
            List<string> paths = new List<string>(files.Keys); paths.Sort(StringComparer.Ordinal);
            foreach (string path in paths)
            {
                string xml = files[path]; artifacts.Add(path + "|" + FullModPackLintXmlCodec.Hash(xml));
                if (path.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0 || xml.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0) errors.Add("Excluded content: " + path);
                XmlDocument doc;
                try { doc = Parse(xml); } catch (XmlException e) { errors.Add("Invalid XML: " + path + ": " + e.Message); continue; }
                XmlElement root = doc.DocumentElement;
                if (root == null) { errors.Add("Missing root: " + path); continue; }
                if (root.Name == "Defs") foreach (XmlNode node in root.ChildNodes)
                {
                    XmlElement el = node as XmlElement; if (el == null) continue;
                    XmlNodeList ids = el.SelectNodes("defName");
                    bool isAbstract = String.Equals(el.GetAttribute("Abstract"), "true", StringComparison.OrdinalIgnoreCase);
                    if (ids.Count == 0 && isAbstract) continue;
                    if (ids.Count != 1 || String.IsNullOrWhiteSpace(ids[0].InnerText)) { errors.Add("Missing defName: " + path); continue; }
                    string id = ids[0].InnerText, previous;
                    if (isAbstract) errors.Add("Abstract def declares defName: " + id + " in " + path);
                    if (!IsValidDefName(id)) errors.Add("Invalid defName: " + id + " in " + path);
                    if (defs.TryGetValue(id, out previous)) errors.Add("Duplicate defName: " + id + " in " + previous + " and " + path); else defs.Add(id, path);
                    if (el.Name == "ScenarioDef") scenarioCount++;
                    else if (el.Name == "RecipeDef")
                    {
                        recipeCount++;
                        XmlNode products = el.SelectSingleNode("products");
                        if (products != null) foreach (XmlNode prod in products.ChildNodes) if (prod is XmlElement) references.Add(new KeyValuePair<string, string>(path, prod.Name));
                    }
                    else if (el.Name == "IncidentDef")
                    {
                        incidentCount++;
                        XmlNode worker = el.SelectSingleNode("workerClass");
                        if (worker == null || worker.InnerText != "Inheritance.World.RimWorld17CulturalIncidentWorker")
                            errors.Add("IncidentDef requires RimWorld17CulturalIncidentWorker: " + id);
                    }
                }
                // Species profiles describe race definitions; they do not declare new Defs.
                if (root.Name == "LanguageData")
                {
                    string group = path.Replace("/English/", "/{language}/").Replace("/Japanese/", "/{language}/").Replace("/English.xml", "/{language}.xml").Replace("/Japanese.xml", "/{language}.xml");
                    bool en = path.Contains("/English/") || path.EndsWith("/English.xml", StringComparison.Ordinal);
                    bool ja = path.Contains("/Japanese/") || path.EndsWith("/Japanese.xml", StringComparison.Ordinal);
                    if (en == ja) { errors.Add("Unknown translation language: " + path); continue; }
                    HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal); languages.Add(group + (en ? "|en" : "|ja"), keys);
                    foreach (XmlNode node in root.ChildNodes) { XmlElement el = node as XmlElement; if (el == null) continue; if (!keys.Add(el.Name) || String.IsNullOrWhiteSpace(el.InnerText)) errors.Add("Invalid translation: " + path + ": " + el.Name); }
                }
                foreach (XmlNode node in doc.SelectNodes("/Defs/ResearchProjectDef/prerequisites/li | /Defs/ResearchProjectDef/tab | /Defs/PawnKindDef/defaultFactionDef | /Defs/PreceptDef/associatedMemes/li | /Defs/ScenarioDef/scenario/parts/li/thingDef")) references.Add(new KeyValuePair<string, string>(path, node.InnerText));
            }
            foreach (KeyValuePair<string, HashSet<string>> item in languages)
            {
                if (!item.Key.EndsWith("|en", StringComparison.Ordinal)) continue;
                string pair = item.Key.Substring(0, item.Key.Length - 3) + "|ja"; HashSet<string> other;
                if (!languages.TryGetValue(pair, out other)) errors.Add("Missing Japanese file: " + pair);
                else { foreach (string key in item.Value) if (!other.Contains(key)) errors.Add("Missing Japanese key: " + pair + ": " + key); foreach (string key in other) if (!item.Value.Contains(key)) errors.Add("Missing English key: " + pair + ": " + key); }
            }
            foreach (string key in languages.Keys) if (key.EndsWith("|ja", StringComparison.Ordinal) && !languages.ContainsKey(key.Substring(0, key.Length - 3) + "|en")) errors.Add("Missing English file: " + key);
            foreach (KeyValuePair<string, string> reference in references) if (!defs.ContainsKey(reference.Value) && !vanillaExternalDefs.Contains(reference.Value)) errors.Add("Dangling reference: " + reference.Key + ": " + reference.Value);
            if (scenarioCount < 8) errors.Add("Missing required eight ScenarioDefs: found " + scenarioCount);
            if (recipeCount < 36) errors.Add("Missing RecipeDefs: found " + recipeCount);
            if (incidentCount < 8) errors.Add("Missing required eight IncidentDefs: found " + incidentCount);
            return new FullModPackLintReport(artifacts, errors);
        }

        private static bool IsValidDefName(string value)
        {
            if (String.IsNullOrEmpty(value)) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')) return false;
            }
            return true;
        }
    }

    public static class FullModPackLintXmlCodec
    {
        internal static string Hash(string text)
        { using (SHA256 hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(new UTF8Encoding(false, true).GetBytes(text))).Replace("-", "").ToLowerInvariant(); }
        internal static string Body(IEnumerable<string> artifacts, IEnumerable<string> violations)
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None }))
            { w.WriteStartElement("fullModPackLint"); w.WriteAttributeString("format", "1"); w.WriteStartElement("artifacts"); foreach (string s in artifacts) w.WriteElementString("item", s); w.WriteEndElement(); w.WriteStartElement("violations"); foreach (string s in violations) w.WriteElementString("item", s); w.WriteEndElement(); w.WriteEndElement(); }
            return b.ToString();
        }
        public static string Serialize(FullModPackLintReport report)
        { if (report == null) throw new ArgumentNullException("report"); return Body(report.Artifacts, report.Violations).Replace("<fullModPackLint format=\"1\">", "<fullModPackLint format=\"1\" digest=\"" + report.FullModPackLintDigest + "\">"); }
        public static FullModPackLintReport Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "fullModPackLint" || root.GetAttribute("format") != "1" || root.Attributes.Count != 2 || !root.HasAttribute("digest") || root.ChildNodes.Count != 2 || root.ChildNodes[0].Name != "artifacts" || root.ChildNodes[1].Name != "violations") throw new FormatException("Invalid report structure");
            List<string> artifacts = new List<string>(), violations = new List<string>();
            for (int i = 0; i < 2; i++) { XmlElement group = root.ChildNodes[i] as XmlElement; if (group == null || group.Attributes.Count != 0) throw new FormatException("Invalid report group"); foreach (XmlNode node in group.ChildNodes) { XmlElement item = node as XmlElement; if (item == null || item.Name != "item" || item.Attributes.Count != 0 || item.ChildNodes.Count != 1 || item.FirstChild.NodeType != XmlNodeType.Text || String.IsNullOrWhiteSpace(item.InnerText)) throw new FormatException("Invalid report item"); (i == 0 ? artifacts : violations).Add(item.InnerText); } }
            if (artifacts.Count == 0) throw new FormatException("Empty report");
            FullModPackLintReport report = new FullModPackLintReport(artifacts, violations);
            if (root.GetAttribute("digest") != report.FullModPackLintDigest || Serialize(report) != xml) throw new FormatException("Invalid digest or noncanonical report");
            return report;
        }
    }
}
