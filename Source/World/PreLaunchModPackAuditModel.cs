using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.World
{
    // This is an offline model audit, not a game launch or a native save test.
    public sealed class PreLaunchAuditReport
    {
        public bool Passed { get { return Violations.Count == 0; } }
        public string GlobalPreLaunchDigest { get; private set; }
        public ReadOnlyCollection<string> Artifacts { get; private set; }
        public ReadOnlyCollection<string> Violations { get; private set; }
        internal PreLaunchAuditReport(List<string> artifacts, List<string> violations)
        {
            artifacts.Sort(StringComparer.Ordinal); violations.Sort(StringComparer.Ordinal);
            Artifacts = new List<string>(artifacts).AsReadOnly();
            Violations = new List<string>(violations).AsReadOnly();
            GlobalPreLaunchDigest = PreLaunchAuditXmlCodec.Digest(Artifacts, Violations);
        }
    }

    public static class PreLaunchModPackAuditor
    {
        private static XmlDocument Parse(string text)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(text))
            using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) doc.Load(reader);
            return doc;
        }
        private static void AddFile(string name, string content, List<string> artifacts, List<string> errors,
            Dictionary<string, string> defs, HashSet<string> en, HashSet<string> ja, HashSet<string> research)
        {
            artifacts.Add(name + "|" + PreLaunchAuditXmlCodec.Hash(content));
            if (name.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0 || content.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                errors.Add("Excluded content in artifact: " + name);
            XmlDocument doc;
            try { doc = Parse(content); } catch (XmlException e) { errors.Add("Invalid XML: " + name + ": " + e.Message); return; }
            XmlElement root = doc.DocumentElement;
            if (root == null) { errors.Add("Missing XML root: " + name); return; }
            if (root.Name == "InheritanceSpeciesProfiles") foreach (XmlNode node in root.SelectNodes("species/defName"))
            {
                string previous, id = node.InnerText;
                if (String.IsNullOrWhiteSpace(id)) errors.Add("Missing species defName: " + name);
                else if (defs.TryGetValue(id, out previous)) errors.Add("Duplicate defName: " + id + " in " + previous + " and " + name);
                else defs.Add(id, name);
            }
            if (root.Name == "Defs") foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement; if (element == null) continue;
                XmlNodeList ids = element.SelectNodes("defName");
                if (ids.Count != 1 || String.IsNullOrWhiteSpace(ids[0].InnerText)) { errors.Add("Missing or ambiguous defName: " + name); continue; }
                string id = ids[0].InnerText; string previous;
                if (defs.TryGetValue(id, out previous)) errors.Add("Duplicate defName: " + id + " in " + previous + " and " + name);
                else defs.Add(id, name);
                if (element.Name == "ResearchProjectDef") research.Add(id);
            }
            if (root.Name == "LanguageData")
            {
                bool english = name.IndexOf("/English/", StringComparison.OrdinalIgnoreCase) >= 0;
                bool japanese = name.IndexOf("/Japanese/", StringComparison.OrdinalIgnoreCase) >= 0;
                if (english == japanese) { errors.Add("Unknown translation language: " + name); return; }
                HashSet<string> keys = english ? en : ja;
                foreach (XmlNode node in root.ChildNodes)
                {
                    XmlElement element = node as XmlElement; if (element == null) continue;
                    if (!keys.Add(element.Name)) errors.Add("Duplicate translation key: " + name + ": " + element.Name);
                    if (String.IsNullOrWhiteSpace(element.InnerText)) errors.Add("Empty translation: " + name + ": " + element.Name);
                }
            }
        }
        private static SaveSchemaDescriptor Schema(int core, int colony, int world)
        {
            SaveSchemaDescriptor d = new SaveSchemaDescriptor { CoreVersion = core, ColonyVersion = colony, WorldVersion = world, RimWorldVersion = "1.7.5033", EntityCounter = 7, OperationCounter = 6, ProofCounter = 5 };
            d.ActiveModPackageIds.Add("ludeon.rimworld");
            foreach (string table in new string[] { "entities", "reservations", "operations", "pawnCustody", "rationDebits", "colonyState", "worldState" }) d.KnownTables.Add(table, 0);
            if (core >= 8) d.KnownTables.Add("supplyIntents", 0);
            if (core >= 9) d.KnownTables.Add("supplyTransfers", 0);
            if (core >= 10) d.KnownTables.Add("deliveryProofs", 0);
            if (colony == 2) d.KnownTables.Add("colonyV2", 0);
            if (world == 2) d.KnownTables.Add("worldV2", 0);
            d.HeaderDigest = d.ComputeHeaderDigest(); return d;
        }
        public static PreLaunchAuditReport AuditStandard()
        {
            List<string> artifacts = new List<string>(), errors = new List<string>();
            Dictionary<string, string> defs = new Dictionary<string, string>(StringComparer.Ordinal);
            HashSet<string> en = new HashSet<string>(StringComparer.Ordinal), ja = new HashSet<string>(StringComparer.Ordinal), research = new HashSet<string>(StringComparer.Ordinal);
            ContentPackExportPlan plan = ContentPackExportPlanner.BuildFullPlan();
            foreach (string violation in plan.ValidationReport.Violations) errors.Add("Pack plan: " + violation);
            foreach (PlannedPackFile file in plan.AllFiles) AddFile(file.RelativePath, file.Utf8Content, artifacts, errors, defs, en, ja, research);
            string r = ResearchAndScenarioXmlExporter.ExportResearchDefsXml();
            string f = FactionAndIncidentXmlExporter.ExportDefsXml(), fe = FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(false), fj = FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(true);
            AddFile("Research/Defs.xml", r, artifacts, errors, defs, en, ja, research);
            AddFile("Research/Languages/English/Keys.xml", ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(false), artifacts, errors, defs, en, ja, research);
            AddFile("Research/Languages/Japanese/Keys.xml", ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(true), artifacts, errors, defs, en, ja, research);
            AddFile("Faction/Defs.xml", f, artifacts, errors, defs, en, ja, research);
            AddFile("Faction/Languages/English/Keys.xml", fe, artifacts, errors, defs, en, ja, research);
            AddFile("Faction/Languages/Japanese/Keys.xml", fj, artifacts, errors, defs, en, ja, research);
            foreach (string key in en) if (!ja.Contains(key)) errors.Add("Missing Japanese key: " + key);
            foreach (string key in ja) if (!en.Contains(key)) errors.Add("Missing English key: " + key);
            HashSet<string> packages = new HashSet<string>(StringComparer.OrdinalIgnoreCase), cultures = new HashSet<string>(StringComparer.Ordinal);
            foreach (ModuleContractDefinition module in InheritanceModuleGraph.CreateStandardManifest()) packages.Add(module.PackageId);
            packages.Add(InheritanceModuleGraph.BiotechPackageId); packages.Add(InheritanceModuleGraph.HarPackageId);
            foreach (PlannedModPack pack in plan.Packs) foreach (string dependency in pack.RequiredPackageIds)
                if (!packages.Contains(dependency)) errors.Add("Unknown required package: " + pack.PackId + ": " + dependency);
            foreach (SpeciesProfileDefinition profile in InheritanceSixSpeciesCatalog.CreateStandardSix()) cultures.Add(profile.CultureKey);
            foreach (StartRouteDefinition route in InheritanceStartRoutes.CreateStandardEight())
            {
                foreach (string package in route.RequiredModules) if (!packages.Contains(package)) errors.Add("Unknown start package: " + route.Id + ": " + package);
                foreach (StartRosterSlot slot in route.Roster) if (!cultures.Contains(slot.SpeciesCultureKey)) errors.Add("Unknown start culture: " + route.Id + ": " + slot.SpeciesCultureKey);
            }
            foreach (CultureContentItem item in SixCultureContentCatalogue.CreateStandard60())
            {
                if (!research.Contains(item.RequiredResearchId)) errors.Add("Missing culture research: " + item.DefName + ": " + item.RequiredResearchId);
                if (!packages.Contains(item.PackId)) errors.Add("Missing culture pack: " + item.DefName + ": " + item.PackId);
                if (!cultures.Contains(item.CultureKey)) errors.Add("Missing culture: " + item.DefName + ": " + item.CultureKey);
            }
            foreach (XmlNode node in Parse(r).SelectNodes("/Defs/ResearchProjectDef/prerequisites/li")) if (!research.Contains(node.InnerText)) errors.Add("Missing research prerequisite: " + node.InnerText);
            foreach (XmlNode node in Parse(f).SelectNodes("/Defs/PawnKindDef/defaultFactionDef")) if (!defs.ContainsKey(node.InnerText)) errors.Add("Missing faction: " + node.InnerText);
            try { ResearchAndScenarioXmlExporter.VerifyResearchIntegrity(); FactionAndIncidentXmlExporter.Validate(f, fe, fj); }
            catch (Exception e) { errors.Add("Exporter validation failed: " + e.Message); }
            ReleaseAuditReport release = InheritanceReleaseAuditor.AuditStandardCoreSuite();
            artifacts.Add("ReleaseManifest|" + release.Manifest.BundleDigest);
            foreach (string violation in release.Violations) errors.Add("Release audit: " + violation);
            SaveSchemaMigrationAuditor migration = new SaveSchemaMigrationAuditor();
            for (int from = 7; from <= 10; from++) for (int to = from; to <= 10; to++) for (int colony = 1; colony <= 2; colony++) for (int world = 1; world <= 2; world++)
            {
                SaveMigrationAuditReceipt receipt = migration.EvaluateMigration(Schema(from, colony, world), to, 2, 2);
                string label = "Migration/" + from + "-" + to + "-" + colony + "-" + world;
                artifacts.Add(label + "|" + receipt.ReceiptDigest);
                MigrationDecisionKind expected = from == to && colony == 2 && world == 2 ? MigrationDecisionKind.AcceptedNoChange : MigrationDecisionKind.AcceptedCleanUpgrade;
                if (receipt.Decision != expected || !receipt.PreservedCountersVerified || receipt.Violations.Count != 0) errors.Add("Migration failed: " + label);
            }
            SaveSchemaDescriptor excluded = Schema(7, 1, 1); excluded.ActiveModPackageIds.Add("ludeon.rimworld.anomaly"); excluded.HeaderDigest = excluded.ComputeHeaderDigest();
            SaveMigrationAuditReceipt rejection = migration.EvaluateMigration(excluded, 10, 2, 2);
            artifacts.Add("Migration/ExcludedDlcRejection|" + rejection.ReceiptDigest);
            if (rejection.Decision != MigrationDecisionKind.RejectedAnomalyPresent) errors.Add("Excluded DLC migration rejection failed");
            // The current exporter explicitly does not generate scenarios; never certify them by inference.
            errors.Add("Missing required eight ScenarioDefs: scenario exporter is not implemented");
            errors.Add("IncidentDefs are abstract and require an IncidentWorker adapter");
            return new PreLaunchAuditReport(artifacts, errors);
        }
    }

    public static class PreLaunchAuditXmlCodec
    {
        internal static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(new UTF8Encoding(false, true).GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }
        private static string Body(IEnumerable<string> artifacts, IEnumerable<string> violations)
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None }))
            {
                w.WriteStartElement("preLaunchAudit"); w.WriteAttributeString("format", "1");
                w.WriteStartElement("artifacts"); foreach (string s in artifacts) w.WriteElementString("item", s); w.WriteEndElement();
                w.WriteStartElement("violations"); foreach (string s in violations) w.WriteElementString("item", s); w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        internal static string Digest(IEnumerable<string> artifacts, IEnumerable<string> violations) { return Hash(Body(artifacts, violations)); }
        public static string Serialize(PreLaunchAuditReport report)
        {
            if (report == null) throw new ArgumentNullException("report");
            string body = Body(report.Artifacts, report.Violations);
            return body.Replace("<preLaunchAudit format=\"1\">", "<preLaunchAudit format=\"1\" digest=\"" + report.GlobalPreLaunchDigest + "\">");
        }
        public static PreLaunchAuditReport Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "preLaunchAudit" || root.GetAttribute("format") != "1" || root.Attributes.Count != 2 || !root.HasAttribute("digest") || root.ChildNodes.Count != 2 || root.ChildNodes[0].Name != "artifacts" || root.ChildNodes[1].Name != "violations") throw new FormatException("Invalid audit structure");
            List<string> artifacts = new List<string>(), violations = new List<string>();
            for (int i = 0; i < 2; i++)
            {
                XmlElement group = root.ChildNodes[i] as XmlElement;
                if (group == null || group.Attributes.Count != 0) throw new FormatException("Invalid audit group");
                foreach (XmlNode n in group.ChildNodes)
                {
                    XmlElement item = n as XmlElement;
                    if (item == null || item.Name != "item" || item.Attributes.Count != 0 || item.ChildNodes.Count != 1 || item.FirstChild.NodeType != XmlNodeType.Text || String.IsNullOrWhiteSpace(item.InnerText)) throw new FormatException("Invalid audit item");
                    (i == 0 ? artifacts : violations).Add(item.InnerText);
                }
            }
            if (artifacts.Count == 0) throw new FormatException("Empty audit");
            PreLaunchAuditReport report = new PreLaunchAuditReport(artifacts, violations);
            if (root.GetAttribute("digest") != report.GlobalPreLaunchDigest || Serialize(report) != xml) throw new FormatException("Invalid digest or noncanonical audit");
            return report;
        }
    }
}
