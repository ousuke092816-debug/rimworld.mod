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
    // Offline evidence over generated inputs only. The current exporter and release
    // inventories are incomplete; this model cannot certify a distribution on disk.
    public sealed class FullDistributionGateReport
    {
        public ReadOnlyCollection<string> GateStatuses { get; private set; }
        public ReadOnlyCollection<string> Evidence { get; private set; }
        public int TotalVerifiedDefs { get; private set; }
        public int TotalVerifiedXmlFiles { get; private set; }
        public int TotalVerifiedTranslationKeys { get; private set; }
        public bool ZeroAnomalyProven { get { return false; } }
        public bool Passed { get { return false; } }
        public string DistributionMasterDigest { get { return FullDistributionGateXmlCodec.Hash(FullDistributionGateXmlCodec.Body(this)); } }
        internal FullDistributionGateReport(List<string> statuses, List<string> evidence, int defs, int files, int keys)
        {
            statuses.Sort(StringComparer.Ordinal); evidence.Sort(StringComparer.Ordinal);
            GateStatuses = new List<string>(statuses).AsReadOnly(); Evidence = new List<string>(evidence).AsReadOnly();
            TotalVerifiedDefs = defs; TotalVerifiedXmlFiles = files; TotalVerifiedTranslationKeys = keys;
        }
    }

    public static class FullDistributionGate
    {
        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 8000000 })) doc.Load(reader);
            return doc;
        }
        private static void Failure(List<string> statuses, string gate, Exception ex)
        { statuses.Add(gate + ": FAILED (" + ex.GetType().FullName + ")"); }

        public static FullDistributionGateReport EvaluateAll()
        {
            List<string> statuses = new List<string>(), evidence = new List<string>();
            int defs = 0, xmlFiles = 0, keys = 0;
            statuses.Add("coverage: INCOMPLETE (complete exporter, patch and distribution inventories unavailable)");
            statuses.Add("anomaly: UNPROVEN (complete distribution inventory unavailable)");
            try
            {
                FullModPackLintReport lint = FullModPackLinter.AuditStandard();
                evidence.Add("pack-lint=" + lint.FullModPackLintDigest);
                statuses.Add("pack-lint: " + (lint.Passed ? "PASS" : "FAILED"));
                foreach (string issue in lint.Violations) evidence.Add("pack-lint-issue=" + issue);
            }
            catch (Exception ex) { Failure(statuses, "pack-lint", ex); }
            try
            {
                ContentPackExportPlan plan = ContentPackExportPlanner.BuildFullPlan();
                statuses.Add("content-plan: " + (plan.ValidationReport.Passed ? "PASS" : "FAILED"));
                evidence.Add("content-plan=" + plan.ValidationReport.PlanBundleDigest);
                Dictionary<string, string> en = new Dictionary<string, string>(StringComparer.Ordinal);
                Dictionary<string, string> ja = new Dictionary<string, string>(StringComparer.Ordinal);
                List<ReleaseFile> files = new List<ReleaseFile>();
                bool excluded = false;
                foreach (PlannedPackFile file in plan.AllFiles)
                {
                    byte[] bytes = new UTF8Encoding(false, true).GetBytes(file.Utf8Content);
                    files.Add(ReleaseFile.FromBytes(file.PackId, file.RelativePath.Substring(file.PackId.Length + 1), bytes));
                    evidence.Add("file=" + file.RelativePath + "|" + FullDistributionGateXmlCodec.Hash(file.Utf8Content));
                    if (file.RelativePath.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0 || file.Utf8Content.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0) excluded = true;
                    XmlDocument doc = Parse(file.Utf8Content); xmlFiles++;
                    if (doc.DocumentElement.Name == "Defs") foreach (XmlNode node in doc.DocumentElement.ChildNodes)
                        if (node is XmlElement && node.SelectSingleNode("defName") != null) defs++;
                    if (file.RelativePath.Contains("/Languages/English/")) en.Add(file.RelativePath.Replace("/Languages/English/", "/Languages/{lang}/"), file.Utf8Content);
                    if (file.RelativePath.Contains("/Languages/Japanese/")) ja.Add(file.RelativePath.Replace("/Languages/Japanese/", "/Languages/{lang}/"), file.Utf8Content);
                }
                bool parity = en.Count == ja.Count;
                foreach (KeyValuePair<string, string> pair in en)
                {
                    string translated;
                    if (!ja.TryGetValue(pair.Key, out translated)) { parity = false; continue; }
                    LocalizationAuditReport audit = LocalizationGlossaryAndParityAuditor.Audit(pair.Value, translated);
                    if (!audit.Passed) parity = false;
                    else keys += Parse(pair.Value).DocumentElement.ChildNodes.Count;
                }
                statuses.Add("content-localization: " + (parity ? "PASS" : "FAILED"));
                statuses.Add("generated-content-exclusion-scan: " + (excluded ? "FAILED" : "PASS"));
                ReleasePackagingPlannerModel package = ReleasePackagingPlannerModel.CreateStandard(files);
                evidence.Add("packaging=" + package.StateDigest);
                statuses.Add("packaging: " + (package.HasRequiredFiles ? "INCOMPLETE (file bytes and metadata not checked)" : "INCOMPLETE (required release files missing)"));
            }
            catch (Exception ex) { Failure(statuses, "content-plan-and-packaging", ex); }
            try
            {
                string folder = ReleasePackagingPlannerModel.LoadFoldersXml(); XmlDocument d = Parse(folder);
                string[] dlcs = { "royalty", "ideology", "biotech", "odyssey" };
                XmlNodeList nodes = d.SelectNodes("/loadFolders/v1.7/li");
                bool ok = d.DocumentElement.Name == "loadFolders" && nodes.Count == 6 && nodes[0].InnerText == "/" && nodes[1].InnerText == "1.7";
                for (int i = 0; i < dlcs.Length && ok; i++) ok = nodes[i + 2].Attributes.Count == 1 && nodes[i + 2].Attributes["IfModActive"] != null && nodes[i + 2].Attributes["IfModActive"].Value == "ludeon.rimworld." + dlcs[i] && nodes[i + 2].InnerText == "1.7/DLC/" + dlcs[i];
                statuses.Add("load-folders-template: " + (ok ? "PASS" : "FAILED")); evidence.Add("load-folders=" + FullDistributionGateXmlCodec.Hash(folder)); xmlFiles++;
            }
            catch (Exception ex) { Failure(statuses, "load-folders-template", ex); }
            try
            {
                string d = WorldObjectAndSiteXmlExporter.ExportDefsXml(), e = WorldObjectAndSiteXmlExporter.ExportKeyedXml(false), j = WorldObjectAndSiteXmlExporter.ExportKeyedXml(true);
                WorldObjectAndSiteXmlExporter.Validate(d, e, j);
                LocalizationAuditReport audit = LocalizationGlossaryAndParityAuditor.Audit(e, j);
                XmlDocument doc = Parse(d); int count = doc.SelectNodes("/Defs/*[defName]").Count;
                defs += count; xmlFiles += 3; if (audit.Passed) keys += Parse(e).DocumentElement.ChildNodes.Count;
                statuses.Add("world-objects: PASS"); statuses.Add("world-localization: " + (audit.Passed ? "PASS" : "FAILED"));
                evidence.Add("world-objects=" + WorldObjectAndSiteXmlExporter.ComputeDigest(d, e, j));
            }
            catch (Exception ex) { Failure(statuses, "world-objects", ex); }
            try
            {
                Inheritance.Core.BalanceAuditReport balance = CombatAndBuildingBalanceModel.Audit(SixCultureContentCatalogue.CreateStandard60(), new BalanceMeasurement[0], new BalanceEnvelope[0]);
                statuses.Add("combat-building-balance: " + (balance.Passed ? "PASS" : "INCOMPLETE (reviewed measurements and envelopes unavailable)"));
                evidence.Add("balance=" + balance.StateDigest);
            }
            catch (Exception ex) { Failure(statuses, "combat-building-balance", ex); }
            try
            {
                BiomeAdaptationMatrixReport biome = BiomeAndGeneAdaptationModel.CreateStandardReport();
                statuses.Add("biome-planning-model: " + (biome.Entries.Count == 576 ? "PASS" : "FAILED")); evidence.Add("biome=" + biome.StateDigest);
            }
            catch (Exception ex) { Failure(statuses, "biome-planning-model", ex); }
            return new FullDistributionGateReport(statuses, evidence, defs, xmlFiles, keys);
        }
    }

    public static class FullDistributionGateXmlCodec
    {
        internal static string Hash(string text)
        { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(new UTF8Encoding(false, true).GetBytes(text))).Replace("-", "").ToLowerInvariant(); }
        internal static string Body(FullDistributionGateReport report)
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, NewLineHandling = NewLineHandling.Entitize }))
            {
                w.WriteStartElement("distribution"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("passed", "false"); w.WriteAttributeString("zeroAnomalyProven", "false");
                w.WriteAttributeString("defs", report.TotalVerifiedDefs.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("xmlFiles", report.TotalVerifiedXmlFiles.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("translationKeys", report.TotalVerifiedTranslationKeys.ToString(CultureInfo.InvariantCulture));
                w.WriteStartElement("gates"); foreach (string s in report.GateStatuses) w.WriteElementString("item", s); w.WriteEndElement();
                w.WriteStartElement("evidence"); foreach (string s in report.Evidence) w.WriteElementString("item", s); w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Serialize(FullDistributionGateReport report)
        { if (report == null) throw new ArgumentNullException("report"); return "<report digest=\"" + report.DistributionMasterDigest + "\">" + Body(report) + "</report>"; }
        // Re-evaluation rejects self-consistent forged reports as well as XML tampering.
        public static FullDistributionGateReport Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 8000000 })) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "report" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1 || root.FirstChild.NodeType != XmlNodeType.Element || root.GetAttribute("digest") != Hash(root.FirstChild.OuterXml)) throw new FormatException("Invalid report digest or structure.");
            FullDistributionGateReport current = FullDistributionGate.EvaluateAll();
            if (!String.Equals(xml, Serialize(current), StringComparison.Ordinal)) throw new FormatException("Report is noncanonical, altered or no longer matches current inputs.");
            return current;
        }
    }
}
