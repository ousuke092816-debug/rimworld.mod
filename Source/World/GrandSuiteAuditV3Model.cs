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
    // Offline evidence only. A digest detects changes; it does not authenticate inputs.
    public sealed class GrandSuiteAuditV3Report
    {
        public ReadOnlyCollection<string> Evidence { get; private set; }
        public ReadOnlyCollection<string> Violations { get; private set; }
        public bool OfflinePassed { get { return Violations.Count == 0; } }
        public bool NativeInGameVerified { get { return false; } }
        public string GrandMasterDigest { get { return GrandSuiteAuditV3XmlCodec.Hash(GrandSuiteAuditV3XmlCodec.Body(this)); } }
        internal GrandSuiteAuditV3Report(List<string> evidence, List<string> violations)
        {
            evidence.Sort(StringComparer.Ordinal); violations.Sort(StringComparer.Ordinal);
            Evidence = evidence.AsReadOnly(); Violations = violations.AsReadOnly();
        }
    }

    public static class GrandSuiteAuditV3
    {
        internal const string CoverageLimit = "Complete distribution and all-batch coverage are not established.";
        internal const string NativeLimit = "Native in-game verification is not established.";

        public static GrandSuiteAuditV3Report EvaluateAll()
        { return EvaluateAll(null, null, null, null, null); }

        // Inventories and observations are caller snapshots, not independently verified.
        public static GrandSuiteAuditV3Report EvaluateAll(IEnumerable<FourDlcObservation> observations,
            IEnumerable<string> assetDocuments, IEnumerable<string> availablePaths,
            IEnumerable<string> additionalPatches, SafeModStagingDeployModel staging)
        {
            List<string> evidence = new List<string>(); List<string> violations = new List<string>();
            violations.Add(CoverageLimit); violations.Add(NativeLimit);
            try {
                FinalReleaseReadinessV2Report r = FinalReleaseReadinessV2Auditor.EvaluateCompleteSuite(additionalPatches, staging);
                evidence.Add("release-v2=" + r.ReleaseV2MasterDigest);
                foreach (string v in r.Violations) violations.Add("release-v2: " + v);
            } catch (Exception ex) { Failure(violations, "release-v2", ex); }
            try {
                if (observations == null) {
                    List<FourDlcObservation> fixture = new List<FourDlcObservation>();
                    for (int i = 0; i < 16; i++) fixture.Add(FourDlcSynergyMatrixModel.CreateExpectedObservation(i));
                    observations = fixture;
                    violations.Add("DLC observations are synthetic fixtures, not runtime evidence.");
                } else violations.Add("DLC observations are caller-supplied and not independently verified.");
                FourDlcMatrixReport matrix = FourDlcSynergyMatrixModel.Audit(observations);
                evidence.Add("four-dlc-matrix=" + matrix.StateDigest);
                if (!matrix.Passed) violations.Add("Four-DLC matrix failed.");
            } catch (Exception ex) { Failure(violations, "four-dlc-matrix", ex); }
            try {
                if (assetDocuments == null || availablePaths == null) violations.Add("Asset documents and mounted inventory were not supplied.");
                else {
                    List<string> documents = new List<string>(assetDocuments);
                    AssetPathFallbackRegistryModel registry = AssetPathFallbackRegistryModel.Scan(documents, availablePaths);
                    evidence.Add("asset-registry=" + registry.StateDigest);
                    violations.Add("Asset document and mounted inventory completeness are not independently verified.");
                    foreach (AssetPathFallbackEntry item in registry.Entries)
                        if (!item.Available) violations.Add("Missing asset: " + item.Tag + "=" + item.Path);
                    List<string> rewritten = new List<string>();
                    foreach (string document in documents) rewritten.Add(registry.Rewrite(document, true));
                    List<string> paths = new List<string>();
                    foreach (AssetPathFallbackEntry item in registry.Entries)
                        if (item.Available && !paths.Contains(item.Path)) paths.Add(item.Path);
                    if (!paths.Contains(AssetPathFallbackRegistryModel.CoreFallback)) paths.Add(AssetPathFallbackRegistryModel.CoreFallback);
                    AssetPathFallbackRegistryModel fallback = AssetPathFallbackRegistryModel.Scan(rewritten, paths);
                    foreach (AssetPathFallbackEntry item in fallback.Entries)
                        if (!item.Available) throw new InvalidDataException("Fallback rewrite left an unavailable path.");
                    evidence.Add("asset-fallback-rewrite=" + fallback.StateDigest);
                }
            } catch (Exception ex) { Failure(violations, "asset-registry", ex); }
            try { CheckArt(evidence); } catch (Exception ex) { Failure(violations, "art-tale", ex); }
            try { CheckQuests(evidence); } catch (Exception ex) { Failure(violations, "quests", ex); }
            try { CheckResearch(evidence); } catch (Exception ex) { Failure(violations, "swarm-research", ex); }
            try { CheckDocs(evidence); } catch (Exception ex) { Failure(violations, "release-docs", ex); }
            return new GrandSuiteAuditV3Report(evidence, violations);
        }

        private static void Failure(List<string> violations, string gate, Exception ex)
        { violations.Add(gate + " failed: " + ex.GetType().FullName); }
        private static XmlDocument Parse(string text)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            XmlReaderSettings s = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 };
            using (StringReader input = new StringReader(text)) using (XmlReader reader = XmlReader.Create(input, s)) doc.Load(reader);
            return doc;
        }
        private static void Require(bool ok, string message) { if (!ok) throw new InvalidDataException(message); }
        private static string DigestParts(params string[] parts)
        {
            using (MemoryStream stream = new MemoryStream()) {
                using (BinaryWriter w = new BinaryWriter(stream, Encoding.UTF8, true)) foreach (string part in parts) w.Write(part);
                using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }
        private static void CheckArt(List<string> evidence)
        {
            string defs = CultureArtAndTaleXmlExporter.ExportDefsXml(), en = CultureArtAndTaleXmlExporter.ExportKeyedXml(false), ja = CultureArtAndTaleXmlExporter.ExportKeyedXml(true);
            CultureArtAndTaleXmlExporter.ValidateExport(defs, en, ja);
            XmlDocument d = Parse(defs);
            Require(d.SelectNodes("/Defs/RulePackDef").Count == 6 && d.SelectNodes("/Defs/TaleDef").Count == 8, "Art/tale counts.");
            evidence.Add("art-tale=" + CultureArtAndTaleXmlExporter.ComputeDigest());
        }
        private static void CheckQuests(List<string> evidence)
        {
            string defs = CulturalQuestCatalogExporter.ExportQuestScriptDefs(), en = CulturalQuestCatalogExporter.ExportKeyedXml("en"), ja = CulturalQuestCatalogExporter.ExportKeyedXml("ja");
            XmlDocument d = Parse(defs), e = Parse(en), j = Parse(ja);
            Require(CulturalQuestCatalogExporter.Definitions.Count == 12 && d.SelectNodes("/Defs/QuestScriptDef").Count == 12, "Quest count.");
            Require(e.DocumentElement.Name == "LanguageData" && j.DocumentElement.Name == "LanguageData" && e.DocumentElement.ChildNodes.Count == 24 && j.DocumentElement.ChildNodes.Count == 24, "Quest language counts.");
            foreach (CulturalQuestDefinition q in CulturalQuestCatalogExporter.Definitions) {
                XmlNodeList matches = d.SelectNodes("/Defs/QuestScriptDef[defName='" + q.DefName + "']");
                Require(matches.Count == 1 && matches[0].SelectSingleNode("rootSelectionWeight").InnerText == "0", "Quest definition.");
                Require(e.DocumentElement[q.TitleKey] != null && e.DocumentElement[q.TitleKey].InnerText == q.TitleEn && j.DocumentElement[q.TitleKey] != null && j.DocumentElement[q.TitleKey].InnerText == q.TitleJa && e.DocumentElement[q.DescriptionKey] != null && e.DocumentElement[q.DescriptionKey].InnerText == q.DescriptionEn && j.DocumentElement[q.DescriptionKey] != null && j.DocumentElement[q.DescriptionKey].InnerText == q.DescriptionJa, "Quest text.");
            }
            evidence.Add("quests=" + DigestParts(defs, en, ja));
        }
        private static void CheckResearch(List<string> evidence)
        {
            string defs = SwarmCountermeasureResearchModel.ExportResearchDefsXml(), en = SwarmCountermeasureResearchModel.ExportKeyedXml(false), ja = SwarmCountermeasureResearchModel.ExportKeyedXml(true);
            XmlDocument d = Parse(defs), e = Parse(en), j = Parse(ja);
            Require(SwarmCountermeasureResearchModel.Nodes.Count == 6 && d.SelectNodes("/Defs/ResearchProjectDef").Count == 6 && d.SelectNodes("/Defs/ResearchTabDef").Count == 1, "Research counts.");
            Require(e.DocumentElement.Name == "LanguageData" && j.DocumentElement.Name == "LanguageData" && e.DocumentElement.ChildNodes.Count == 13 && j.DocumentElement.ChildNodes.Count == 13, "Research language counts.");
            foreach (SwarmResearchNode n in SwarmCountermeasureResearchModel.Nodes) {
                XmlNodeList found = d.SelectNodes("/Defs/ResearchProjectDef[defName='" + n.DefName + "']");
                Require(found.Count == 1 && found[0].SelectSingleNode("baseCost").InnerText == n.ResearchCost.ToString(CultureInfo.InvariantCulture), "Research definition.");
                Require(e.DocumentElement[n.DefName + "_Label"] != null && e.DocumentElement[n.DefName + "_Label"].InnerText == n.LabelEn && j.DocumentElement[n.DefName + "_Label"] != null && j.DocumentElement[n.DefName + "_Label"].InnerText == n.LabelJa && e.DocumentElement[n.DefName + "_Description"] != null && j.DocumentElement[n.DefName + "_Description"] != null, "Research text.");
            }
            evidence.Add("swarm-research=" + DigestParts(defs, en, ja));
        }
        private static void CheckDocs(List<string> evidence)
        {
            List<string> docs = new List<string>();
            foreach (ReleaseDocKind kind in Enum.GetValues(typeof(ReleaseDocKind))) foreach (ReleaseDocLanguage language in Enum.GetValues(typeof(ReleaseDocLanguage))) {
                string doc = ReleaseDocsGeneratorModel.Generate(kind, language);
                Require(ReleaseDocsGeneratorModel.Validate(doc, kind, language) && doc.Contains(ReleaseDocsGeneratorModel.TargetGameVersion) && doc.Contains(ReleaseDocsGeneratorModel.ReleaseVersion), "Release docs.");
                Require(doc.Contains(language == ReleaseDocLanguage.English ? "Genes: 300\nXenotypes: 16\nCulture items: 60\nSpecies: 6\nStart routes: 8\nSupported DLCs: 4 (Royalty, Ideology, Biotech, Odyssey)" : "遺伝子: 300\n異種族: 16\n文化アイテム: 60\n種族: 6\n開始ルート: 8\n対象 DLC: 4 (Royalty, Ideology, Biotech, Odyssey)"), "Release catalog facts.");
                docs.Add(doc);
            }
            Require(docs.Count == 6, "Release document count.");
            evidence.Add("release-docs=" + DigestParts(docs.ToArray()));
        }
    }

    public static class GrandSuiteAuditV3XmlCodec
    {
        internal static string Hash(string value)
        { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(new UTF8Encoding(false, true).GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        internal static string Body(GrandSuiteAuditV3Report report)
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, NewLineHandling = NewLineHandling.Entitize })) {
                w.WriteStartElement("grandSuite"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("offlinePassed", report.OfflinePassed ? "true" : "false"); w.WriteAttributeString("nativeVerified", "false");
                w.WriteStartElement("evidence"); foreach (string s in report.Evidence) w.WriteElementString("item", s); w.WriteEndElement();
                w.WriteStartElement("violations"); foreach (string s in report.Violations) w.WriteElementString("item", s); w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Serialize(GrandSuiteAuditV3Report report)
        { if (report == null) throw new ArgumentNullException("report"); return "<report digest=\"" + report.GrandMasterDigest + "\">" + Body(report) + "</report>"; }
        public static GrandSuiteAuditV3Report Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument d = new XmlDocument(); d.XmlResolver = null; d.PreserveWhitespace = true;
            XmlReaderSettings s = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 };
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, s)) d.Load(reader);
            XmlNode body = d.SelectSingleNode("/report/grandSuite"); if (body == null) throw new FormatException("Missing body.");
            List<string> evidence = Items(body, "evidence"), violations = Items(body, "violations");
            if (!violations.Contains(GrandSuiteAuditV3.CoverageLimit) || !violations.Contains(GrandSuiteAuditV3.NativeLimit)) throw new FormatException("Missing limitations.");
            GrandSuiteAuditV3Report report = new GrandSuiteAuditV3Report(evidence, violations);
            if (!String.Equals(xml, Serialize(report), StringComparison.Ordinal)) throw new FormatException("Noncanonical or altered report.");
            return report;
        }
        private static List<string> Items(XmlNode parent, string name)
        {
            XmlNode section = parent.SelectSingleNode(name); if (section == null) throw new FormatException("Missing section.");
            List<string> result = new List<string>(); foreach (XmlNode node in section.ChildNodes) {
                if (node.Name != "item" || node.Attributes == null || node.Attributes.Count != 0 || node.ChildNodes.Count != 1 || node.FirstChild.NodeType != XmlNodeType.Text || node.InnerText.Length == 0) throw new FormatException("Invalid item."); result.Add(node.InnerText);
            }
            return result;
        }
    }
}
