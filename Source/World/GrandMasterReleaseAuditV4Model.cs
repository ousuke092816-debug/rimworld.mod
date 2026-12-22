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
    // Inputs are observations, not independently authenticated evidence.
    public sealed class GrandMasterReleaseAuditV4Inputs
    {
        public IDictionary<string, string> XmlDocuments { get; set; }
        public string ModsRoot { get; set; }
        public IEnumerable<string> CustomTexturePaths { get; set; }
        public IEnumerable<string> VanillaTexturePaths { get; set; }
        public NativeWiringObservation Wiring { get; set; }
    }

    public sealed class GrandMasterReleaseAuditV4Report
    {
        public bool OfflineGatePassed { get { return Violations.Count == 0; } }
        public string ArtCoverageSummary { get; private set; }
        // -1 means not evaluated, not zero errors.
        public int XmlCrossRefErrorCount { get; private set; }
        public int LocalizationParityViolations { get; private set; }
        public bool SaveMigrationVerified { get { return false; } }
        public bool InterchangeMigrationFixturePassed { get; private set; }
        public bool BalanceSimulationPassed { get; private set; }
        public bool AnomalyZeroVerified { get { return false; } }
        public bool PreWireChecklistReady { get; private set; }
        public bool NativeSteam175033Verified { get { return false; } }
        public ReadOnlyCollection<string> Evidence { get; private set; }
        public ReadOnlyCollection<string> Violations { get; private set; }
        public string GrandMasterV4Digest { get { return GrandMasterReleaseAuditV4XmlCodec.Hash(GrandMasterReleaseAuditV4XmlCodec.Body(this)); } }

        internal GrandMasterReleaseAuditV4Report(string art, int cross, int localization, bool migration, bool balance, bool wiring, List<string> evidence, List<string> violations)
        {
            if (String.IsNullOrEmpty(art) || cross < -1 || localization < -1) throw new FormatException("Invalid report values.");
            ArtCoverageSummary = art; XmlCrossRefErrorCount = cross; LocalizationParityViolations = localization;
            InterchangeMigrationFixturePassed = migration; BalanceSimulationPassed = balance; PreWireChecklistReady = wiring;
            evidence.Sort(StringComparer.Ordinal); violations.Sort(StringComparer.Ordinal);
            Evidence = evidence.AsReadOnly(); Violations = violations.AsReadOnly();
        }
    }

    public static class GrandMasterReleaseAuditV4
    {
        internal const string CoverageLimit = "All-batch distribution and complete excluded-DLC coverage are not established.";
        public static GrandMasterReleaseAuditV4Report EvaluateAll() { return EvaluateAll(new GrandMasterReleaseAuditV4Inputs()); }

        public static GrandMasterReleaseAuditV4Report EvaluateAll(GrandMasterReleaseAuditV4Inputs input)
        {
            if (input == null) throw new ArgumentNullException("input");
            List<string> evidence = new List<string>(); List<string> violations = new List<string>();
            violations.Add(CoverageLimit);
            string art = "132 catalog assets; inventories not supplied; fallback safety unverified";
            int cross = -1, localization = -1; bool migration = false, balance = false, wiring = false;
            try {
                GrandSuiteAuditV3Report v3 = GrandSuiteAuditV3.EvaluateAll();
                evidence.Add("grand-suite-v3=" + v3.GrandMasterDigest);
                foreach (string issue in v3.Violations) violations.Add("v3: " + issue);
            } catch (Exception ex) { Failure(violations, "v3", ex); }
            try {
                ReadOnlyCollection<ArtAssetEntry> catalog = ArtTextureManifestBridgeModel.CreateCanonical();
                if (catalog.Count != 132) throw new InvalidDataException("Unexpected art catalog size.");
                evidence.Add("art-manifest=" + ArtTextureManifestXmlCodec.StateDigest(catalog));
                if (input.CustomTexturePaths == null || input.VanillaTexturePaths == null) violations.Add("Art inventories not supplied.");
                else {
                    ArtTextureReadinessReport a = ArtTextureManifestBridgeModel.Evaluate(catalog, input.CustomTexturePaths, input.VanillaTexturePaths);
                    int custom = a.Resolutions.Count - a.MissingCustom.Count;
                    art = String.Format(CultureInfo.InvariantCulture, "{0} catalog assets; {1} custom, {2} fallback, {3} unresolved (caller-attested)", catalog.Count, custom, a.MissingCustom.Count - a.Unresolved.Count, a.Unresolved.Count);
                    if (!a.AllPathsResolved) violations.Add("Art paths unresolved.");
                    violations.Add("Texture inventory and fallback compatibility are not independently verified.");
                    foreach (ArtTextureResolution item in a.Resolutions) evidence.Add("art:" + item.Entry.AssetId + "=" + (item.ResolvedTexPath ?? "<unresolved>"));
                }
            } catch (Exception ex) { Failure(violations, "art", ex); }
            try {
                if (input.XmlDocuments == null || input.XmlDocuments.Count == 0) violations.Add("XML inventory not supplied.");
                else {
                    XmlCrossRefAuditReport x = RimWorld17DefCrossReferenceValidator.Audit(input.XmlDocuments);
                    cross = x.Errors.Count; evidence.Add("xml-cross-ref=" + x.Sha256Digest);
                    if (cross != 0) violations.Add("XML cross-reference errors: " + cross.ToString(CultureInfo.InvariantCulture));
                    violations.Add("XML inventory completeness and full Def validation are not established.");
                }
            } catch (Exception ex) { cross = -1; Failure(violations, "xml-cross-ref", ex); }
            try {
                if (String.IsNullOrEmpty(input.ModsRoot)) violations.Add("Localization inventory not supplied.");
                else {
                    LocalizationGateReport l = LocalizationKeyCoverageGateModel.Audit(input.ModsRoot);
                    localization = l.Issues.Count; evidence.Add("localization=" + l.Sha256);
                    if (!l.Passed) violations.Add("Localization violations: " + localization.ToString(CultureInfo.InvariantCulture));
                }
            } catch (Exception ex) { localization = -1; Failure(violations, "localization", ex); }
            try {
                const string fixture = "<InheritanceSnapshot schemaVersion=\"9\"><entities><e id=\"1\" /></entities><pawns /><cities /><goodwill /><silver><s amount=\"42.5\" /></silver><inventory><i count=\"2\" /></inventory><researchIds><li>INH_Research_Test-basics</li></researchIds></InheritanceSnapshot>";
                SaveSchemaV10MigrationResult m = SaveSchemaV10MigrationModel.Migrate(fixture, true);
                SaveSchemaV10MigrationResult again = SaveSchemaV10MigrationModel.Migrate(m.Xml, false);
                migration = m.Changed && m.BeforeCount == m.AfterCount && m.BeforeSilver == m.AfterSilver && !again.Changed && again.Xml == m.Xml;
                evidence.Add("interchange-migration-fixture=" + GrandMasterReleaseAuditV4XmlCodec.Hash(m.Xml));
                if (!migration) violations.Add("Interchange migration fixture failed.");
                violations.Add("Native save migration is not verified by the interchange fixture.");
            } catch (Exception ex) { Failure(violations, "interchange-migration", ex); }
            try {
                BalanceAuditReport b = EndgameCrisisBalanceSimulatorModel.Run();
                balance = b.Cultures.Count == 18;
                foreach (BalanceCultureKpi k in b.Cultures) {
                    if (k.Warnings.Count != 0 || k.Days.Count != 601) balance = false;
                    foreach (string warning in k.Warnings) evidence.Add("balance-warning:" + k.Culture + "/" + k.Difficulty.ToString() + "=" + warning);
                }
                evidence.Add("balance-simulation=" + BalanceDigest(b));
                if (!balance) violations.Add("Balance simulation has warnings or incomplete scenarios.");
                violations.Add("Balance simulation uses synthetic assumptions, not native gameplay.");
            } catch (Exception ex) { Failure(violations, "balance", ex); }
            try {
                NativeWiringChecklistReport p = PreWireLegacyCompatibilityAuditModel.Audit(input.Wiring ?? new NativeWiringObservation());
                wiring = p.Passed; evidence.Add("pre-wire=" + GrandMasterReleaseAuditV4XmlCodec.Hash(NativeWiringChecklistXmlCodec.Serialize(p)));
                if (!wiring) violations.Add("Pre-wire checklist is incomplete.");
                else violations.Add("Pre-wire observations are caller-attested.");
            } catch (Exception ex) { Failure(violations, "pre-wire", ex); }
            try {
                NativeSmokeTestScenarioMatrixModel plan = new NativeSmokeTestScenarioMatrixModel();
                evidence.Add("native-smoke-plan=" + NativeSmokeTestScenarioMatrixXmlCodec.Digest(plan));
                if (plan.Scenarios.Count != 8) violations.Add("Native smoke plan is incomplete.");
                violations.Add("Native Steam 1.7.5033 verification has not been performed.");
            } catch (Exception ex) { Failure(violations, "native-smoke-plan", ex); }
            return new GrandMasterReleaseAuditV4Report(art, cross, localization, migration, balance, wiring, evidence, violations);
        }
        private static void Failure(List<string> violations, string gate, Exception ex) { violations.Add(gate + " failed: " + ex.GetType().FullName); }
        private static string BalanceDigest(BalanceAuditReport report)
        {
            using (MemoryStream stream = new MemoryStream()) {
                using (BinaryWriter w = new BinaryWriter(stream, Encoding.UTF8, true)) {
                    w.Write("balance-v1"); w.Write(report.ProductionPercent); w.Write(report.CrisisPercent); w.Write(report.Cultures.Count);
                    foreach (BalanceCultureKpi k in report.Cultures) {
                        w.Write(k.Culture); w.Write(k.JapaneseName); w.Write((int)k.Difficulty); w.Write(k.FoodShortageDays); w.Write(k.MedicineShortageDays);
                        w.Write(k.SiegeCount); w.Write(k.RecoveredSieges); w.Write(k.TotalRecoveryDays); w.Write(k.MinimumDefenseParityPercent); w.Write(k.ArbitrageProfit); w.Write(k.VictoryDay);
                        w.Write(k.Warnings.Count); foreach (string warning in k.Warnings) w.Write(warning);
                        w.Write(k.Days.Count); foreach (BalanceDay day in k.Days) {
                            w.Write(day.Day); w.Write(day.Silver); w.Write(day.Food); w.Write(day.Medicine); w.Write(day.CityIntegrity); w.Write(day.Swarm); w.Write(day.Defense); w.Write(day.Progress);
                        }
                    }
                }
                using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }
    }

    // Canonical snapshot codec: integrity check only, not evidence authentication or replay.
    public static class GrandMasterReleaseAuditV4XmlCodec
    {
        internal static string Hash(string value)
        { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(new UTF8Encoding(false, true).GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        private static string B(bool value) { return value ? "true" : "false"; }
        internal static string Body(GrandMasterReleaseAuditV4Report r)
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, NewLineHandling = NewLineHandling.Entitize })) {
                w.WriteStartElement("grandMasterV4"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("offlinePassed", B(r.OfflineGatePassed)); w.WriteAttributeString("nativeVerified", "false"); w.WriteAttributeString("anomalyZeroVerified", "false"); w.WriteAttributeString("saveMigrationVerified", "false");
                w.WriteElementString("art", r.ArtCoverageSummary); w.WriteElementString("xmlErrors", r.XmlCrossRefErrorCount.ToString(CultureInfo.InvariantCulture));
                w.WriteElementString("localizationViolations", r.LocalizationParityViolations.ToString(CultureInfo.InvariantCulture));
                w.WriteElementString("migrationFixtureVerified", B(r.InterchangeMigrationFixturePassed)); w.WriteElementString("balancePassed", B(r.BalanceSimulationPassed)); w.WriteElementString("preWireReady", B(r.PreWireChecklistReady));
                w.WriteStartElement("evidence"); foreach (string s in r.Evidence) w.WriteElementString("item", s); w.WriteEndElement();
                w.WriteStartElement("violations"); foreach (string s in r.Violations) w.WriteElementString("item", s); w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Serialize(GrandMasterReleaseAuditV4Report r)
        { if (r == null) throw new ArgumentNullException("r"); return "<report digest=\"" + r.GrandMasterV4Digest + "\">" + Body(r) + "</report>"; }
        public static GrandMasterReleaseAuditV4Report Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument d = new XmlDocument(); d.XmlResolver = null; d.PreserveWhitespace = true;
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 };
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) d.Load(reader);
            XmlNode body = d.SelectSingleNode("/report/grandMasterV4"); if (body == null) throw new FormatException("Missing report body.");
            List<string> evidence = Items(body, "evidence"), violations = Items(body, "violations");
            if (!violations.Contains(GrandMasterReleaseAuditV4.CoverageLimit)) throw new FormatException("Missing coverage limitation.");
            GrandMasterReleaseAuditV4Report r = new GrandMasterReleaseAuditV4Report(Value(body, "art"), Number(body, "xmlErrors"), Number(body, "localizationViolations"), Boolean(body, "migrationFixtureVerified"), Boolean(body, "balancePassed"), Boolean(body, "preWireReady"), evidence, violations);
            if (!String.Equals(xml, Serialize(r), StringComparison.Ordinal)) throw new FormatException("Noncanonical or altered report.");
            return r;
        }
        private static string Value(XmlNode parent, string name)
        { XmlNode node = parent.SelectSingleNode(name); if (node == null || node.Attributes == null || node.Attributes.Count != 0 || node.ChildNodes.Count != 1 || node.FirstChild.NodeType != XmlNodeType.Text || node.InnerText.Length == 0) throw new FormatException("Invalid " + name); return node.InnerText; }
        private static int Number(XmlNode parent, string name)
        { int n; if (!Int32.TryParse(Value(parent, name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || n < -1) throw new FormatException("Invalid " + name); return n; }
        private static bool Boolean(XmlNode parent, string name)
        { string s = Value(parent, name); if (s != "true" && s != "false") throw new FormatException("Invalid " + name); return s == "true"; }
        private static List<string> Items(XmlNode parent, string name)
        {
            XmlNode section = parent.SelectSingleNode(name); if (section == null || section.Attributes == null || section.Attributes.Count != 0) throw new FormatException("Invalid " + name);
            List<string> result = new List<string>(); foreach (XmlNode node in section.ChildNodes) {
                if (node.Name != "item" || node.Attributes == null || node.Attributes.Count != 0 || node.ChildNodes.Count != 1 || node.FirstChild.NodeType != XmlNodeType.Text || node.InnerText.Length == 0) throw new FormatException("Invalid item."); result.Add(node.InnerText);
            }
            return result;
        }
    }
}
