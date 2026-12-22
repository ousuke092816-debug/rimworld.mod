using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class ArtifactDigestEntry
    {
        public string ArtifactKey { get; private set; }
        public int ItemCount { get; private set; }
        public int Utf8ByteLength { get; private set; }
        public string Sha256 { get; private set; }
        public ArtifactDigestEntry(string artifactKey, int itemCount, int utf8ByteLength, string sha256)
        {
            ReleaseAuditHelpers.Token(artifactKey, "artifactKey");
            if (itemCount < 0 || utf8ByteLength < 0) throw new ArgumentOutOfRangeException("itemCount");
            if (!ReleaseAuditHelpers.IsHash(sha256)) throw new ArgumentException("Invalid SHA-256.");
            ArtifactKey = artifactKey; ItemCount = itemCount; Utf8ByteLength = utf8ByteLength; Sha256 = sha256;
        }
    }
    public sealed class ContentReleaseManifest
    {
        public string ReleaseLabel { get; private set; }
        public string TargetRimWorldVersion { get; private set; }
        public int FormatVersion { get { return 1; } }
        public int ModuleCount { get; private set; }
        public int GeneCount { get; private set; }
        public int XenotypeCount { get; private set; }
        public int CultureContentCount { get; private set; }
        public int SpeciesCount { get; private set; }
        public int StartRouteCount { get; private set; }
        public int ExchangeRecipeCount { get; private set; }
        public int DlcMilestoneCount { get; private set; }
        public int TotalUniqueIdentifiers { get; private set; }
        public ReadOnlyCollection<ArtifactDigestEntry> Artifacts { get; private set; }
        public string BundleDigest { get; private set; }
        public ContentReleaseManifest(string releaseLabel, string targetRimWorldVersion, int moduleCount, int geneCount, int xenotypeCount, int cultureContentCount, int speciesCount, int startRouteCount, int exchangeRecipeCount, int dlcMilestoneCount, int totalUniqueIdentifiers, IEnumerable<ArtifactDigestEntry> artifacts)
        {
            ReleaseAuditHelpers.Token(releaseLabel, "releaseLabel");
            if (String.IsNullOrWhiteSpace(targetRimWorldVersion)) throw new ArgumentException("Missing target version.");
            int[] counts = { moduleCount, geneCount, xenotypeCount, cultureContentCount, speciesCount, startRouteCount, exchangeRecipeCount, dlcMilestoneCount, totalUniqueIdentifiers };
            if (counts.Any(x => x < 0)) throw new ArgumentOutOfRangeException("counts");
            if (artifacts == null) throw new ArgumentNullException("artifacts");
            List<ArtifactDigestEntry> list = artifacts.ToList();
            if (list.Any(x => x == null)) throw new ArgumentException("Null artifact.");
            list.Sort((a,b) => StringComparer.Ordinal.Compare(a.ArtifactKey, b.ArtifactKey));
            for (int i = 1; i < list.Count; i++) if (list[i-1].ArtifactKey == list[i].ArtifactKey) throw new ArgumentException("Duplicate artifact key.");
            ReleaseLabel = releaseLabel; TargetRimWorldVersion = targetRimWorldVersion; ModuleCount = moduleCount; GeneCount = geneCount; XenotypeCount = xenotypeCount; CultureContentCount = cultureContentCount; SpeciesCount = speciesCount; StartRouteCount = startRouteCount; ExchangeRecipeCount = exchangeRecipeCount; DlcMilestoneCount = dlcMilestoneCount; TotalUniqueIdentifiers = totalUniqueIdentifiers; Artifacts = list.AsReadOnly();
            BundleDigest = InheritanceReleaseAuditor.ComputeManifestBundleDigest(this);
        }
    }
    public sealed class ReleaseAuditReport
    {
        public bool Passed { get { return Violations.Count == 0; } }
        public ContentReleaseManifest Manifest { get; private set; }
        public ReadOnlyCollection<string> Violations { get; private set; }
        internal ReleaseAuditReport(ContentReleaseManifest manifest, List<string> violations) { Manifest = manifest; Violations = new List<string>(violations).AsReadOnly(); }
    }
    internal static class ReleaseAuditHelpers
    {
        internal static void Token(string value, string name) { if (String.IsNullOrWhiteSpace(value) || value.Any(Char.IsWhiteSpace)) throw new ArgumentException("Invalid token: " + name); }
        internal static bool IsHash(string s) { return s != null && s.Length == 64 && s.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')); }
        internal static string Hash(byte[] bytes) { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
        internal static ArtifactDigestEntry Artifact(string key, int count, string value) { byte[] b = Encoding.UTF8.GetBytes(value); return new ArtifactDigestEntry(key, count, b.Length, Hash(b)); }
        internal static void Field(Stream stream, string s) { byte[] b = Encoding.UTF8.GetBytes(s); byte[] n = { (byte)(b.Length >> 24), (byte)(b.Length >> 16), (byte)(b.Length >> 8), (byte)b.Length }; stream.Write(n, 0, 4); stream.Write(b, 0, b.Length); }
        internal static string Num(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        internal static void Check(bool condition, string code, List<string> violations) { if (!condition) violations.Add(code); }
        internal static void Add(HashSet<string> ids, string id, string kind, List<string> violations) { if (String.IsNullOrEmpty(id) || !ids.Add(id)) violations.Add("duplicate-or-empty-" + kind + ":" + id); }
        internal static List<string> Keys(string xml) { XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; using (XmlReader reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) doc.Load(reader); return doc.DocumentElement.ChildNodes.OfType<XmlElement>().Select(x => x.Name).ToList(); }
    }
    public static class InheritanceReleaseAuditor
    {
        public static string ComputeManifestBundleDigest(ContentReleaseManifest manifest)
        {
            if (manifest == null) throw new ArgumentNullException("manifest");
            using (MemoryStream s = new MemoryStream())
            {
                Action<string> f = x => ReleaseAuditHelpers.Field(s, x);
                f(manifest.ReleaseLabel); f(manifest.TargetRimWorldVersion); f(ReleaseAuditHelpers.Num(manifest.FormatVersion));
                foreach (int n in new int[] { manifest.ModuleCount, manifest.GeneCount, manifest.XenotypeCount, manifest.CultureContentCount, manifest.SpeciesCount, manifest.StartRouteCount, manifest.ExchangeRecipeCount, manifest.DlcMilestoneCount, manifest.TotalUniqueIdentifiers, manifest.Artifacts.Count }) f(ReleaseAuditHelpers.Num(n));
                foreach (ArtifactDigestEntry a in manifest.Artifacts) { f(a.ArtifactKey); f(ReleaseAuditHelpers.Num(a.ItemCount)); f(ReleaseAuditHelpers.Num(a.Utf8ByteLength)); f(a.Sha256); }
                return ReleaseAuditHelpers.Hash(s.ToArray());
            }
        }
        internal static void RunAuditSection(string name, Action action, List<string> violations)
        {
            try { action(); }
            catch (Exception ex) { violations.Add(name + "-exception:" + ex.GetType().Name + ": " + ex.Message); }
        }
        public static ReleaseAuditReport AuditStandardCoreSuite(string releaseLabel = "0.4.17-pure-suite", string targetRimWorldVersion = "1.7.5033 rev1153")
        {
            List<string> v = new List<string>(); List<ArtifactDigestEntry> a = new List<ArtifactDigestEntry>(); HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal); HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            ReadOnlyCollection<ModuleContractDefinition> modules = null; RunAuditSection("setup-modules", delegate { modules = InheritanceModuleGraph.CreateStandardManifest(); }, v);
            ReadOnlyCollection<GeneDefinition> genes = null; RunAuditSection("setup-genes", delegate { genes = InheritanceGeneExpansion300.CreateCombined300(); }, v);
            GeneLibraryEngine engine = null; RunAuditSection("setup-engine", delegate { engine = new GeneLibraryEngine(genes); }, v);
            ReadOnlyCollection<XenotypeTemplateDefinition> xenotypes = null; RunAuditSection("setup-xenotypes", delegate { xenotypes = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes(); }, v);
            ReadOnlyCollection<CultureContentItem> content = null; RunAuditSection("setup-content", delegate { content = SixCultureContentCatalogue.CreateStandard60(); }, v);
            ReadOnlyCollection<SpeciesProfileDefinition> species = null; RunAuditSection("setup-species", delegate { species = InheritanceSixSpeciesCatalog.CreateStandardSix(); }, v);
            ReadOnlyCollection<StartRouteDefinition> routes = null; RunAuditSection("setup-routes", delegate { routes = InheritanceStartRoutes.CreateStandardEight(); }, v);
            ReadOnlyCollection<ExchangeRecipeDefinition> recipes = null; RunAuditSection("setup-recipes", delegate { recipes = CultureExchangeEngine.CreateStandardExchangeRecipes(); }, v);
            ReadOnlyCollection<DlcMilestoneDefinition> milestones = null; RunAuditSection("setup-milestones", delegate { milestones = InheritanceDlcMilestones.CreateStandard24(); }, v);
            string gd = null, gj = null, ge = null, xd = null, cd = null, cj = null, ce = null, sp = null; List<string> cjk = new List<string>();
            RunAuditSection("modules", delegate { var graph = InheritanceModuleGraph.Evaluate(modules, new string[] { InheritanceModuleGraph.BiotechPackageId, InheritanceModuleGraph.HarPackageId }); ReleaseAuditHelpers.Check(modules.Count == 25 && graph.LoadOrder.Count == 25 && !graph.HasCycle && graph.MissingRequiredByModule.Count == 0 && graph.BoundaryViolations.Count == 0, "module-graph", v); }, v);
            RunAuditSection("gene-catalogue", delegate { GeneLibraryEngine.ValidateCatalog(genes); }, v);
            RunAuditSection("xenotype-catalogue", delegate { InheritanceGeneExpansion108.ValidateXenotypes(xenotypes, engine); }, v);
            RunAuditSection("culture-catalogue", delegate { CultureContentCatalogueEngine.ValidateCatalogue(content); }, v);
            RunAuditSection("dlc-catalogue", delegate { InheritanceDlcMilestones.ValidateCatalog(milestones); }, v);
            RunAuditSection("genes", delegate { gd = GeneDefXmlExporter.ExportGeneDefsXml(genes); gj = GeneDefXmlExporter.ExportKeyedTranslationsXml(genes, true); ge = GeneDefXmlExporter.ExportKeyedTranslationsXml(genes, false); GeneDefXmlExporter.VerifyTranslationParity(ge, gj); ReleaseAuditHelpers.Check(genes.Count == 300 && GeneDefXmlExporter.ParseAndVerifyGeneDefsXml(gd).Count == 300 && GeneDefXmlExporter.VerifyKeyedTranslationsXml(gj).Count == 600, "genes", v); }, v);
            RunAuditSection("xenotypes", delegate { xd = InheritanceGeneExpansion108.ExportXenotypeDefsXml(xenotypes, engine); ReleaseAuditHelpers.Check(xenotypes.Count == 16 && InheritanceGeneExpansion108.VerifyXenotypeDefsXml(xd).Count == 16, "xenotypes", v); }, v);
            RunAuditSection("culture-content", delegate { cd = CultureContentXmlExporter.ExportThingDefsXml(content); cj = CultureContentXmlExporter.ExportKeyedTranslationsXml(content, true); ce = CultureContentXmlExporter.ExportKeyedTranslationsXml(content, false); cjk = ReleaseAuditHelpers.Keys(cj); var cek = ReleaseAuditHelpers.Keys(ce); ReleaseAuditHelpers.Check(content.Count == 60 && CultureContentXmlExporter.VerifyExportedXmlWellFormed(cd, "Defs") == 60 && CultureContentXmlExporter.VerifyExportedXmlWellFormed(cj, "LanguageData") == 120 && CultureContentXmlExporter.VerifyExportedXmlWellFormed(ce, "LanguageData") == 120 && new HashSet<string>(cjk, StringComparer.Ordinal).SetEquals(cek), "culture-content", v); }, v);
            RunAuditSection("species", delegate { var audit = SixSpeciesCompatibilityAuditor.Audit(species, engine); sp = SixSpeciesCompatibilityAuditor.ExportSpeciesProfilesXml(species, engine); ReleaseAuditHelpers.Check(species.Count == 6 && audit.AllPassed && SixSpeciesCompatibilityAuditor.VerifySpeciesProfilesXml(sp).Count == 6, "species", v); }, v);
            RunAuditSection("routes-recipes", delegate { var availability = InheritanceStartRoutes.Resolve(routes, modules.Select(x => x.PackageId).Concat(new string[] { InheritanceModuleGraph.BiotechPackageId, InheritanceModuleGraph.HarPackageId })); ReleaseAuditHelpers.Check(routes.Count == 8 && availability.Count == 8 && availability.All(x => x.IsAvailable && !x.Route.AllowHumanFallback) && recipes.Count == 6 && recipes.All(x => !String.IsNullOrWhiteSpace(x.BurdenTag)), "routes-recipes", v); }, v);
            RunAuditSection("dlc", delegate { var de = new DlcProgressionEngine("release-audit", milestones); ReleaseAuditHelpers.Check(milestones.Count == 24 && milestones.All(x => Enum.IsDefined(typeof(SupportedDlcKind), x.Dlc)) && de.GetAvailableMilestones(new SupportedDlcKind[0]).Count == 0, "dlc", v); }, v);
            RunAuditSection("identifiers", delegate { foreach (var x in genes) ReleaseAuditHelpers.Add(ids, x.DefName, "id", v); foreach (var x in xenotypes) ReleaseAuditHelpers.Add(ids, x.DefName, "id", v); foreach (var x in content) ReleaseAuditHelpers.Add(ids, x.DefName, "id", v); foreach (var x in species) ReleaseAuditHelpers.Add(ids, x.DefName, "id", v); foreach (var x in routes) ReleaseAuditHelpers.Add(ids, x.Id, "id", v); foreach (var x in recipes) ReleaseAuditHelpers.Add(ids, x.Id, "id", v); foreach (var x in milestones) ReleaseAuditHelpers.Add(ids, x.Id, "id", v); }, v);
            RunAuditSection("translation-keys", delegate { foreach (string k in ReleaseAuditHelpers.Keys(gj)) ReleaseAuditHelpers.Add(keys, k, "translation-key", v); foreach (string k in cjk) ReleaseAuditHelpers.Add(keys, k, "translation-key", v); }, v);
            RunAuditSection("artifacts", delegate { a.Add(ReleaseAuditHelpers.Artifact("genes-300-defs", genes.Count, gd)); a.Add(ReleaseAuditHelpers.Artifact("genes-300-ja", 600, gj)); a.Add(ReleaseAuditHelpers.Artifact("genes-300-en", 600, ge)); a.Add(ReleaseAuditHelpers.Artifact("xenotypes-16-defs", xenotypes.Count, xd)); a.Add(ReleaseAuditHelpers.Artifact("culture-60-defs", content.Count, cd)); a.Add(ReleaseAuditHelpers.Artifact("culture-60-ja", 120, cj)); a.Add(ReleaseAuditHelpers.Artifact("culture-60-en", 120, ce)); a.Add(ReleaseAuditHelpers.Artifact("species-6-profiles", species.Count, sp)); }, v);
            return new ReleaseAuditReport(new ContentReleaseManifest(releaseLabel, targetRimWorldVersion, modules == null ? 0 : modules.Count, genes == null ? 0 : genes.Count, xenotypes == null ? 0 : xenotypes.Count, content == null ? 0 : content.Count, species == null ? 0 : species.Count, routes == null ? 0 : routes.Count, recipes == null ? 0 : recipes.Count, milestones == null ? 0 : milestones.Count, ids.Count, a), v);
        }
    }
    public static class ReleaseManifestXmlCodec
    {
        private static readonly string[] RootFields = { "format", "releaseLabel", "targetRimWorldVersion", "moduleCount", "geneCount", "xenotypeCount", "cultureContentCount", "speciesCount", "startRouteCount", "exchangeRecipeCount", "dlcMilestoneCount", "totalUniqueIdentifiers", "artifactCount", "bundleDigest" };
        private static readonly string[] ArtifactFields = { "artifactKey", "itemCount", "utf8ByteLength", "sha256" };
        public static string Serialize(ContentReleaseManifest manifest)
        {
            if (manifest == null) throw new ArgumentNullException("manifest");
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false }))
            {
                w.WriteStartElement("releaseManifest");
                string[] values = { "1", manifest.ReleaseLabel, manifest.TargetRimWorldVersion, ReleaseAuditHelpers.Num(manifest.ModuleCount), ReleaseAuditHelpers.Num(manifest.GeneCount), ReleaseAuditHelpers.Num(manifest.XenotypeCount), ReleaseAuditHelpers.Num(manifest.CultureContentCount), ReleaseAuditHelpers.Num(manifest.SpeciesCount), ReleaseAuditHelpers.Num(manifest.StartRouteCount), ReleaseAuditHelpers.Num(manifest.ExchangeRecipeCount), ReleaseAuditHelpers.Num(manifest.DlcMilestoneCount), ReleaseAuditHelpers.Num(manifest.TotalUniqueIdentifiers), ReleaseAuditHelpers.Num(manifest.Artifacts.Count), manifest.BundleDigest };
                for (int i = 0; i < values.Length; i++) w.WriteAttributeString(RootFields[i], values[i]);
                foreach (var a in manifest.Artifacts) { w.WriteStartElement("artifact"); w.WriteAttributeString("artifactKey", a.ArtifactKey); w.WriteAttributeString("itemCount", ReleaseAuditHelpers.Num(a.ItemCount)); w.WriteAttributeString("utf8ByteLength", ReleaseAuditHelpers.Num(a.Utf8ByteLength)); w.WriteAttributeString("sha256", a.Sha256); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static void Attributes(XmlElement e, string[] expected)
        {
            if (e.NamespaceURI.Length != 0 || e.Attributes.Count != expected.Length) throw new XmlException("Unexpected or missing attributes.");
            foreach (XmlAttribute a in e.Attributes) if (a.NamespaceURI.Length != 0 || !expected.Contains(a.Name)) throw new XmlException("Unknown attribute.");
            foreach (string name in expected) if (!e.HasAttribute(name)) throw new XmlException("Missing attribute: " + name);
        }
        private static int Integer(XmlElement e, string name)
        {
            int value; string s = e.GetAttribute(name);
            if (!Int32.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value) || value < 0 || s != ReleaseAuditHelpers.Num(value)) throw new XmlException("Invalid integer: " + name);
            return value;
        }
        public static ContentReleaseManifest Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) doc.Load(r);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "releaseManifest") throw new XmlException("Unexpected root."); Attributes(root, RootFields);
            if (Integer(root, "format") != 1) throw new XmlException("Unsupported format.");
            List<ArtifactDigestEntry> list = new List<ArtifactDigestEntry>(); HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement e = node as XmlElement; if (e == null || e.Name != "artifact") throw new XmlException("Unknown element or content."); Attributes(e, ArtifactFields);
                if (e.HasChildNodes) throw new XmlException("Artifact must be empty.");
                if (!keys.Add(e.GetAttribute("artifactKey"))) throw new XmlException("Duplicate artifact key.");
                list.Add(new ArtifactDigestEntry(e.GetAttribute("artifactKey"), Integer(e, "itemCount"), Integer(e, "utf8ByteLength"), e.GetAttribute("sha256")));
            }
            if (list.Count != Integer(root, "artifactCount")) throw new XmlException("Artifact count mismatch.");
            string hash = root.GetAttribute("bundleDigest"); if (!ReleaseAuditHelpers.IsHash(hash)) throw new XmlException("Invalid bundle digest.");
            ContentReleaseManifest m = new ContentReleaseManifest(root.GetAttribute("releaseLabel"), root.GetAttribute("targetRimWorldVersion"), Integer(root,"moduleCount"), Integer(root,"geneCount"), Integer(root,"xenotypeCount"), Integer(root,"cultureContentCount"), Integer(root,"speciesCount"), Integer(root,"startRouteCount"), Integer(root,"exchangeRecipeCount"), Integer(root,"dlcMilestoneCount"), Integer(root,"totalUniqueIdentifiers"), list);
            if (m.BundleDigest != hash) throw new XmlException("Bundle digest mismatch.");
            return m;
        }
    }
    public sealed class PerformanceBudgetThresholds
    {
        public int MaxDirectColonies { get; private set; } public int MinDelegatedSites { get; private set; } public double MaxTickMilliseconds { get; private set; } public double MaxSaveMilliseconds { get; private set; } public double MaxLoadMilliseconds { get; private set; } public int MaxXmlKilobytes { get; private set; } public int MaxTrackedThings { get; private set; }
        public PerformanceBudgetThresholds(int maxDirectColonies, int minDelegatedSites, double maxTickMilliseconds, double maxSaveMilliseconds, double maxLoadMilliseconds, int maxXmlKilobytes, int maxTrackedThings) { MaxDirectColonies = maxDirectColonies; MinDelegatedSites = minDelegatedSites; MaxTickMilliseconds = maxTickMilliseconds; MaxSaveMilliseconds = maxSaveMilliseconds; MaxLoadMilliseconds = maxLoadMilliseconds; MaxXmlKilobytes = maxXmlKilobytes; MaxTrackedThings = maxTrackedThings; }
        public static PerformanceBudgetThresholds CreateDefaultP13() { return new PerformanceBudgetThresholds(3, 5, 16.0, 2500.0, 4000.0, 20480, 25000); }
    }
    public sealed class PerformanceSampleSnapshot
    {
        public string SampleId { get; private set; } public int DirectColonies { get; private set; } public int DelegatedSites { get; private set; } public double TickMilliseconds { get; private set; } public double SaveMilliseconds { get; private set; } public double LoadMilliseconds { get; private set; } public int XmlKilobytes { get; private set; } public int TrackedThings { get; private set; }
        public PerformanceSampleSnapshot(string sampleId, int directColonies, int delegatedSites, double tickMilliseconds, double saveMilliseconds, double loadMilliseconds, int xmlKilobytes, int trackedThings) { SampleId = sampleId; DirectColonies = directColonies; DelegatedSites = delegatedSites; TickMilliseconds = tickMilliseconds; SaveMilliseconds = saveMilliseconds; LoadMilliseconds = loadMilliseconds; XmlKilobytes = xmlKilobytes; TrackedThings = trackedThings; }
    }
    public sealed class PerformanceBudgetEvaluation
    {
        public bool Passed { get { return Breaches.Count == 0; } } public ReadOnlyCollection<string> Breaches { get; private set; } public double MaxUtilizationRatio { get; private set; }
        internal PerformanceBudgetEvaluation(List<string> breaches, double ratio) { Breaches = new List<string>(breaches).AsReadOnly(); MaxUtilizationRatio = ratio; }
    }
    public static class PerformanceBudgetEvaluator
    {
        private static bool Invalid(double n) { return Double.IsNaN(n) || Double.IsInfinity(n) || n < 0; }
        private static void Validate(PerformanceSampleSnapshot s)
        {
            if (s == null) throw new ArgumentNullException("sample"); ReleaseAuditHelpers.Token(s.SampleId, "sampleId");
            if (s.DirectColonies < 0 || s.DelegatedSites < 0 || Invalid(s.TickMilliseconds) || Invalid(s.SaveMilliseconds) || Invalid(s.LoadMilliseconds) || s.XmlKilobytes < 0 || s.TrackedThings < 0) throw new ArgumentOutOfRangeException("sample");
        }
        public static PerformanceBudgetEvaluation Evaluate(PerformanceSampleSnapshot sample, PerformanceBudgetThresholds thresholds)
        {
            Validate(sample); if (thresholds == null) throw new ArgumentNullException("thresholds");
            if (thresholds.MaxDirectColonies <= 0 || thresholds.MinDelegatedSites < 0 || Invalid(thresholds.MaxTickMilliseconds) || thresholds.MaxTickMilliseconds == 0 || Invalid(thresholds.MaxSaveMilliseconds) || thresholds.MaxSaveMilliseconds == 0 || Invalid(thresholds.MaxLoadMilliseconds) || thresholds.MaxLoadMilliseconds == 0 || thresholds.MaxXmlKilobytes <= 0 || thresholds.MaxTrackedThings <= 0) throw new ArgumentOutOfRangeException("thresholds");
            List<string> b = new List<string>();
            if (sample.DirectColonies > thresholds.MaxDirectColonies) b.Add("direct-colonies-exceeded"); if (sample.DelegatedSites < thresholds.MinDelegatedSites) b.Add("delegated-sites-below-minimum"); if (sample.TickMilliseconds > thresholds.MaxTickMilliseconds) b.Add("tick-milliseconds-exceeded"); if (sample.SaveMilliseconds > thresholds.MaxSaveMilliseconds) b.Add("save-milliseconds-exceeded"); if (sample.LoadMilliseconds > thresholds.MaxLoadMilliseconds) b.Add("load-milliseconds-exceeded"); if (sample.XmlKilobytes > thresholds.MaxXmlKilobytes) b.Add("xml-kilobytes-exceeded"); if (sample.TrackedThings > thresholds.MaxTrackedThings) b.Add("tracked-things-exceeded");
            double max = new double[] { (double)sample.DirectColonies / thresholds.MaxDirectColonies, sample.TickMilliseconds / thresholds.MaxTickMilliseconds, sample.SaveMilliseconds / thresholds.MaxSaveMilliseconds, sample.LoadMilliseconds / thresholds.MaxLoadMilliseconds, (double)sample.XmlKilobytes / thresholds.MaxXmlKilobytes, (double)sample.TrackedThings / thresholds.MaxTrackedThings }.Max();
            return new PerformanceBudgetEvaluation(b, max);
        }
        public static bool DetectMonotonicDegradation(IEnumerable<PerformanceSampleSnapshot> samples, double maxGrowthRatio = 1.5)
        {
            if (samples == null) throw new ArgumentNullException("samples"); if (Invalid(maxGrowthRatio) || maxGrowthRatio <= 1.0) throw new ArgumentOutOfRangeException("maxGrowthRatio");
            PerformanceSampleSnapshot first = null, last = null; int count = 0; foreach (var sample in samples) { Validate(sample); if (first == null) first = sample; last = sample; count++; }
            return count >= 2 && (last.TickMilliseconds > first.TickMilliseconds * maxGrowthRatio || last.XmlKilobytes > first.XmlKilobytes * maxGrowthRatio);
        }
    }
}
