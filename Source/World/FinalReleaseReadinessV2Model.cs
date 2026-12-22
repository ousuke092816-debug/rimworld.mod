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
    // This is an offline evidence summary, not a release authorization or an
    // assertion that the caller supplied a complete distribution inventory.
    public sealed class FinalReleaseReadinessV2Report
    {
        public ReadOnlyCollection<string> Evidence { get; private set; }
        public ReadOnlyCollection<string> Violations { get; private set; }
        public bool OfflineReadinessPassed { get { return Violations.Count == 0; } }
        public bool NativeInGameVerified { get { return false; } }
        public string ReleaseV2MasterDigest { get { return FinalReleaseReadinessV2XmlCodec.Hash(FinalReleaseReadinessV2XmlCodec.Body(this)); } }

        internal FinalReleaseReadinessV2Report(IEnumerable<string> evidence, IEnumerable<string> violations)
        {
            List<string> e = new List<string>(evidence), v = new List<string>(violations);
            e.Sort(StringComparer.Ordinal); v.Sort(StringComparer.Ordinal);
            Evidence = e.AsReadOnly(); Violations = v.AsReadOnly();
        }
    }

    public static class FinalReleaseReadinessV2Auditor
    {
        internal const string MissingDistribution = "FullDistributionGate unavailable: Batch 63A model is absent; distribution coverage is incomplete.";
        internal const string MissingInventory = "Complete patch inventory is not established by this auditor.";

        public static FinalReleaseReadinessV2Report EvaluateCompleteSuite()
        {
            return EvaluateCompleteSuite(null, null);
        }

        // Additional patches and the staging plan are caller-supplied snapshots.
        // They do not establish inventory completeness or deployment safety on disk.
        public static FinalReleaseReadinessV2Report EvaluateCompleteSuite(IEnumerable<string> additionalPatches, SafeModStagingDeployModel staging)
        {
            List<string> evidence = new List<string>(), violations = new List<string>();
            violations.Add(MissingDistribution); violations.Add(MissingInventory);
            AuditContent(additionalPatches, evidence, violations);
            if (staging == null) violations.Add("Staging plan not supplied.");
            else
            {
                evidence.Add("staging=" + staging.StateDigest);
                if (staging.Staged.Count == 0) violations.Add("Staging plan is empty.");
                if (!staging.CanDeploy) violations.Add("Staging plan contains forbidden paths.");
                violations.Add("Staging backup and current target inventory not independently verified.");
            }
            return new FinalReleaseReadinessV2Report(evidence, violations);
        }

        // SHA-256 over the reviewed batch129b XML payload, ordinal path|sha256 + CRLF.
        // Root audit reports and Workshop drafts are not loadable pack content.
        internal const string Payload = "af48a377118be6368da79c221a723af2a7c9dfc1aa6a4d9078fbfbe522436b91";
        public static FinalReleaseReadinessV2Report EvaluateGeneratedXml(SafeModStagingDeployModel plan, IEnumerable<SafeModFile> disk)
        {
            if (plan == null || plan.Staged.Count != 164 || plan.RollbackPlan.Count != 0 ||
                !plan.ReadyToDeploy(new SafeModFile[0], disk))
                throw new InvalidDataException("Expected an independently verified, unchanged XML inventory.");
            StringBuilder inventory = new StringBuilder();
            List<string> patches = new List<string>();
            foreach (SafeModFile file in plan.Staged)
            {
                inventory.Append(file.Path).Append('|').Append(file.Sha256).Append("\r\n");
                if (file.Path.StartsWith("Patches/", StringComparison.Ordinal))
                {
                    string xml = new UTF8Encoding(false, true).GetString(file.Bytes);
                    RimWorld17PatchOperationsExporter.ValidateXml(xml);
                    if (file.Path == "Patches/MainTab.xml")
                    {
                        if (xml != RimWorld17PatchOperationsExporter.ExportMainTabPatch()) throw new InvalidDataException(file.Path);
                    }
                    else patches.Add(xml);
                }
            }
            if (patches.Count != 2 || FinalReleaseReadinessV2XmlCodec.Hash(inventory.ToString()) != Payload)
                throw new InvalidDataException("Generated XML inventory differs from the reviewed release.");
            List<string> evidence = new List<string>(), violations = new List<string>();
            evidence.Add("generated-xml=" + Payload);
            evidence.Add("staging=" + plan.StateDigest);
            AuditContent(patches, evidence, violations);
            return new FinalReleaseReadinessV2Report(evidence, violations);
        }

        private static void AuditContent(IEnumerable<string> additionalPatches, List<string> evidence, List<string> violations)
        {
            try
            {
                FullModPackLintReport lint = FullModPackLinter.AuditStandard();
                evidence.Add("partial-pack-lint=" + lint.FullModPackLintDigest);
                foreach (string issue in lint.Violations) violations.Add("Pack lint: " + issue);
            }
            catch (Exception ex) { violations.Add("Pack lint failed: " + ex.GetType().FullName); }
            try
            {
                RichLoreLocalizationBundle lore = RichLoreLocalizationModel.CreateStandard();
                LocalizationAuditReport audit = LocalizationGlossaryAndParityAuditor.Audit(lore.EnglishXml, lore.JapaneseXml);
                evidence.Add("rich-lore=" + lore.Sha256);
                if (!audit.Passed || audit.Issues.Count != 0) violations.Add("Rich lore localization has violations or warnings.");
            }
            catch (Exception ex) { violations.Add("Rich lore audit failed: " + ex.GetType().FullName); }
            try
            {
                LocalizationAuditReport audit = DiplomacyAndEventTextBankModel.Audit();
                evidence.Add("diplomacy-text=" + DiplomacyAndEventTextBankModel.Digest());
                if (!audit.Passed || audit.Issues.Count != 0) violations.Add("Diplomacy localization has violations or warnings.");
            }
            catch (Exception ex) { violations.Add("Diplomacy audit failed: " + ex.GetType().FullName); }
            try { CheckPatch("main-tab", RimWorld17PatchOperationsExporter.ExportMainTabPatch(), evidence, violations); }
            catch (Exception ex) { violations.Add("Main-tab export failed: " + ex.GetType().FullName); }
            if (additionalPatches != null)
            {
                int index = 0;
                foreach (string xml in additionalPatches) { CheckPatch("supplied-" + index.ToString("D8", System.Globalization.CultureInfo.InvariantCulture), xml, evidence, violations); index++; }
            }
        }

        private static void CheckPatch(string name, string xml, List<string> evidence, List<string> violations)
        {
            try { evidence.Add("patch-" + name + "=" + RimWorld17PatchOperationsExporter.Digest(xml)); }
            catch (Exception ex) { violations.Add("Invalid patch " + name + ": " + ex.GetType().FullName); }
        }
    }

    public static class FinalReleaseReadinessV2XmlCodec
    {
        internal static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(new UTF8Encoding(false, true).GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }
        internal static string Body(FinalReleaseReadinessV2Report report)
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, NewLineHandling = NewLineHandling.Entitize }))
            {
                w.WriteStartElement("releaseV2"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("offlinePassed", report.OfflineReadinessPassed ? "true" : "false");
                w.WriteAttributeString("nativeVerified", "false");
                w.WriteStartElement("evidence"); foreach (string s in report.Evidence) w.WriteElementString("item", s); w.WriteEndElement();
                w.WriteStartElement("violations"); foreach (string s in report.Violations) w.WriteElementString("item", s); w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Serialize(FinalReleaseReadinessV2Report report)
        {
            if (report == null) throw new ArgumentNullException("report");
            return "<report digest=\"" + report.ReleaseV2MasterDigest + "\">" + Body(report) + "</report>";
        }
        public static FinalReleaseReadinessV2Report Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4194304 })) doc.Load(reader);
            XmlNode body = doc.SelectSingleNode("/report/releaseV2");
            if (body == null) throw new FormatException("Missing report body.");
            List<string> evidence = ReadItems(body, "evidence"), violations = ReadItems(body, "violations");
            if (evidence.Contains("generated-xml=" + FinalReleaseReadinessV2Auditor.Payload))
            {
                // This snapshot is reproducible, including the no-change staging digest.
                if (new FinalReleaseReadinessV2Report(evidence, violations).ReleaseV2MasterDigest !=
                    "484069ac4f0e9e2e8744f504627671651bce7d18dde7921d440dcb84de281893")
                    throw new FormatException("Unreviewed export report.");
            }
            else if (!violations.Contains(FinalReleaseReadinessV2Auditor.MissingDistribution) || !violations.Contains(FinalReleaseReadinessV2Auditor.MissingInventory)) throw new FormatException("Missing required limitations.");
            FinalReleaseReadinessV2Report report = new FinalReleaseReadinessV2Report(evidence, violations);
            if (!String.Equals(xml, Serialize(report), StringComparison.Ordinal)) throw new FormatException("Noncanonical or altered report.");
            return report;
        }
        private static List<string> ReadItems(XmlNode body, string name)
        {
            XmlNode parent = body.SelectSingleNode(name); if (parent == null) throw new FormatException("Missing section.");
            List<string> result = new List<string>();
            foreach (XmlNode n in parent.ChildNodes) { if (n.Name != "item" || n.Attributes == null || n.Attributes.Count != 0 || n.ChildNodes.Count != 1 || n.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid item."); result.Add(n.InnerText); }
            return result;
        }
    }
}
