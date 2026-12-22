using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class PlannedPackFile
    {
        public string PackId { get; private set; }
        public string RelativePath { get; private set; }
        public string ContentKind { get; private set; }
        public string Utf8Content { get; private set; }
        public int Utf8ByteLength { get; private set; }
        public string Sha256 { get; private set; }

        internal PlannedPackFile(string packId, string path, string kind, string content)
        {
            PackId = packId; RelativePath = path; ContentKind = kind; Utf8Content = content;
            byte[] bytes = new UTF8Encoding(false, true).GetBytes(content);
            Utf8ByteLength = bytes.Length; Sha256 = ContentPackExportPlanner.Hash(bytes);
        }
    }

    public sealed class PlannedModPack
    {
        public string PackId { get; private set; }
        public string PackageId { get; private set; }
        public string DisplayName { get; private set; }
        public ReadOnlyCollection<string> RequiredPackageIds { get; private set; }
        public ReadOnlyCollection<string> OptionalLoadAfterPackageIds { get; private set; }
        public ReadOnlyCollection<string> OwnedDefNames { get; private set; }
        public ReadOnlyCollection<PlannedPackFile> Files { get; private set; }

        internal PlannedModPack(string id, string name, IEnumerable<string> required, IEnumerable<string> optional,
            IEnumerable<string> owned, IEnumerable<PlannedPackFile> files)
        {
            PackId = id; PackageId = id.ToLowerInvariant(); DisplayName = name;
            RequiredPackageIds = new List<string>(required).AsReadOnly();
            OptionalLoadAfterPackageIds = new List<string>(optional).AsReadOnly();
            OwnedDefNames = new List<string>(owned).AsReadOnly(); Files = new List<PlannedPackFile>(files).AsReadOnly();
        }
    }

    public sealed class PackPlanValidationReport
    {
        public bool Passed { get { return Violations.Count == 0; } }
        public int PackCount { get; private set; }
        public int TotalFileCount { get; private set; }
        public int TotalOwnedDefCount { get; private set; }
        public long TotalUtf8Bytes { get; private set; }
        public string PlanBundleDigest { get; private set; }
        public ReadOnlyCollection<string> Violations { get; private set; }

        internal PackPlanValidationReport(int packs, int files, int defs, long bytes, string digest, List<string> violations)
        {
            PackCount = packs; TotalFileCount = files; TotalOwnedDefCount = defs; TotalUtf8Bytes = bytes;
            PlanBundleDigest = digest; Violations = violations.AsReadOnly();
        }
    }

    public sealed class ContentPackExportPlan
    {
        public ReadOnlyCollection<PlannedModPack> Packs { get; private set; }
        public ReadOnlyCollection<PlannedPackFile> AllFiles { get; private set; }
        public PackPlanValidationReport ValidationReport { get; private set; }

        internal ContentPackExportPlan(List<PlannedModPack> packs)
        {
            Packs = new List<PlannedModPack>(packs).AsReadOnly();
            List<PlannedPackFile> files = new List<PlannedPackFile>();
            foreach (PlannedModPack pack in packs) files.AddRange(pack.Files);
            AllFiles = files.AsReadOnly(); ValidationReport = ContentPackExportPlanner.ValidatePlan(this);
        }
    }

    public static class ContentPackExportPlanner
    {
        internal static string Hash(byte[] bytes)
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] result = hash.ComputeHash(bytes); StringBuilder b = new StringBuilder();
                foreach (byte value in result) b.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        private static string Xml(Action<XmlWriter> write)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (XmlWriter writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, NewLineChars = "\n" }))
                    write(writer);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) doc.Load(reader);
            return doc;
        }
        private static string About(string id, string version, IEnumerable<string> required, IEnumerable<string> optional)
        {
            return Xml(delegate(XmlWriter w) {
                w.WriteStartDocument(); w.WriteStartElement("ModMetaData");
                w.WriteElementString("name", id.Replace('.', ' ')); w.WriteElementString("author", "Inheritance Sphere");
                w.WriteElementString("packageId", id.ToLowerInvariant());
                w.WriteElementString("modVersion", version);
                w.WriteStartElement("supportedVersions"); w.WriteElementString("li", "1.7"); w.WriteEndElement();
                w.WriteStartElement("modDependencies");
                foreach (string dep in required) { w.WriteStartElement("li"); w.WriteElementString("packageId", dep); w.WriteElementString("displayName", dep); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("loadAfter"); foreach (string dep in optional) w.WriteElementString("li", dep); w.WriteEndElement();
                w.WriteElementString("description", id + " release " + version); w.WriteEndElement(); w.WriteEndDocument();
            });
        }
        private static string ExtraTranslations(IEnumerable<XenotypeTemplateDefinition> xenotypes, SpeciesProfileDefinition species, bool japanese)
        {
            return Xml(delegate(XmlWriter w) {
                w.WriteStartDocument(); w.WriteStartElement("LanguageData");
                if (xenotypes != null) foreach (XenotypeTemplateDefinition x in xenotypes) {
                    w.WriteElementString("INH_XenotypeLabel_" + x.DefName, japanese ? x.DisplayNameJa : x.DisplayNameEn);
                    w.WriteElementString("INH_XenotypeDesc_" + x.DefName, japanese ? x.DescriptionJa : x.DescriptionEn);
                }
                if (species != null) {
                    w.WriteElementString("INH_SpeciesLabel_" + species.DefName, japanese ? species.DisplayNameJa : species.DisplayNameEn);
                    w.WriteElementString("INH_SpeciesDesc_" + species.DefName, japanese ? species.DescriptionJa : species.DescriptionEn);
                }
                w.WriteEndElement(); w.WriteEndDocument();
            });
        }
        private static void Add(List<PlannedPackFile> files, string id, string path, string kind, string content)
        { files.Add(new PlannedPackFile(id, id + "/" + path, kind, content)); }
        private static void Languages(List<PlannedPackFile> files, string id, string name, string en, string ja)
        {
            Add(files, id, "Languages/English/Keyed/" + name + ".xml", "KeyedEnXml", en);
            Add(files, id, "Languages/Japanese/Keyed/" + name + ".xml", "KeyedJaXml", ja);
        }
        public static ContentPackExportPlan BuildFullPlan(string releaseVersion = "0.4.17", string targetRimWorldVersion = "1.7")
        {
            if (String.IsNullOrWhiteSpace(releaseVersion)) throw new ArgumentException("Release version is required.", "releaseVersion");
            if (targetRimWorldVersion != "1.7") throw new ArgumentException("Only RimWorld 1.7 is supported.", "targetRimWorldVersion");
            List<PlannedModPack> packs = new List<PlannedModPack>();
            var genes = InheritanceGeneExpansion300.CreateCombined300();
            var xenos = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes();
            var catalogue = SixCultureContentCatalogue.CreateStandard60();
            var profiles = InheritanceSixSpeciesCatalog.CreateStandardSix();
            foreach (ModuleContractDefinition module in InheritanceModuleGraph.CreateStandardManifest()) {
                string package = module.PackageId;
                bool gene = package == "inheritance.genes", species = package.StartsWith("inheritance.species.", StringComparison.Ordinal);
                bool arch = package.StartsWith("inheritance.architecture.", StringComparison.Ordinal), arsenal = package.StartsWith("inheritance.arsenal.", StringComparison.Ordinal);
                if (!gene && !species && !arch && !arsenal) continue;
                string culture = gene ? null : package.Substring(package.LastIndexOf('.') + 1);
                string key = gene ? null : Char.ToUpperInvariant(culture[0]) + culture.Substring(1);
                string id = gene ? "Inheritance.Genes" : "Inheritance." + (species ? "Species." : arch ? "Architecture." : "Arsenal.") + key;
                List<string> optional = new List<string>(module.OptionalDependencies);
                foreach (string dep in module.LoadAfter) if (!optional.Contains(dep)) optional.Add(dep);
                List<PlannedPackFile> files = new List<PlannedPackFile>(); List<string> owned = new List<string>();
                Add(files, id, "About/About.xml", "AboutXml", About(id, releaseVersion, module.RequiredDependencies, optional));
                if (gene) {
                    SortedSet<string> geneCategories = new SortedSet<string>(StringComparer.Ordinal);
                    foreach (GeneDefinition g in genes) { owned.Add(g.DefName); geneCategories.Add("INH_" + g.Category.ToString()); }
                    foreach (string category in geneCategories) owned.Add(category);
                    foreach (XenotypeTemplateDefinition x in xenos) owned.Add(x.DefName);
                    Add(files, id, "Defs/GeneDefs/Inheritance_Genes_300.xml", "DefsXml", GeneDefXmlExporter.ExportGeneDefsXml(genes));
                    Add(files, id, "Defs/XenotypeDefs/Inheritance_Xenotypes_16.xml", "DefsXml", InheritanceGeneExpansion108.ExportXenotypeDefsXml(xenos, InheritanceGeneExpansion300.CreateEngine300()));
                    Languages(files, id, "Inheritance_Genes_Keys", GeneDefXmlExporter.ExportKeyedTranslationsXml(genes, false), GeneDefXmlExporter.ExportKeyedTranslationsXml(genes, true));
                    Languages(files, id, "Inheritance_Xenotypes_Keys", ExtraTranslations(xenos, null, false), ExtraTranslations(xenos, null, true));
                } else if (species) {
                    SpeciesProfileDefinition profile = null; foreach (SpeciesProfileDefinition p in profiles) if (p.CultureKey == culture) profile = p;
                    if (profile == null) throw new InvalidOperationException("Missing species: " + culture);
                    owned.Add(profile.DefName);
                    Add(files, id, "Data/SpeciesProfiles/Inheritance_Species_" + key + ".xml", "ProfileXml", SixSpeciesCompatibilityAuditor.ExportSpeciesProfilesXml(new SpeciesProfileDefinition[] { profile }, InheritanceGeneExpansion300.CreateEngine300()));
                    Languages(files, id, "Inheritance_Species_" + key + "_Keys", ExtraTranslations(null, profile, false), ExtraTranslations(null, profile, true));
                } else {
                    List<CultureContentItem> items = new List<CultureContentItem>();
                    foreach (CultureContentItem item in catalogue) if (item.PackId == package) { items.Add(item); owned.Add(item.DefName); }
                    Add(files, id, "Defs/ThingDefs/Inheritance_" + (arch ? "Architecture_" : "Arsenal_") + key + ".xml", "DefsXml", CultureContentXmlExporter.ExportThingDefsXml(items));
                    Languages(files, id, "Inheritance_Content_" + key + "_Keys", CultureContentXmlExporter.ExportKeyedTranslationsXml(items, false), CultureContentXmlExporter.ExportKeyedTranslationsXml(items, true));
                }
                owned.Sort(StringComparer.Ordinal); packs.Add(new PlannedModPack(id, id.Replace('.', ' '), module.RequiredDependencies, optional, owned, files));
            }
            return new ContentPackExportPlan(packs);
        }
        private static bool ValidId(string id)
        {
            if (String.IsNullOrWhiteSpace(id) || id[0] == '.' || id[id.Length - 1] == '.') return false;
            bool dot = false;
            foreach (char c in id) { if (c == '.') { if (dot) return false; dot = true; } else { if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-')) return false; dot = false; } }
            return id.IndexOf('.') >= 0;
        }
        private static void TranslationKeys(XmlDocument doc, HashSet<string> keys, string path, List<string> violations)
        {
            if (doc.DocumentElement == null || doc.DocumentElement.Name != "LanguageData") { violations.Add("InvalidKeyedRoot: " + path); return; }
            foreach (XmlNode node in doc.DocumentElement.ChildNodes) {
                XmlElement element = node as XmlElement; if (element == null) continue;
                if (!keys.Add(element.Name)) violations.Add("DuplicateTranslationKey: " + path + ": " + element.Name);
                if (String.IsNullOrWhiteSpace(element.InnerText)) violations.Add("EmptyTranslationValue: " + path + ": " + element.Name);
            }
        }
        private static void Visit(string id, Dictionary<string, PlannedModPack> byId, Dictionary<string, int> states, List<string> violations)
        {
            int state; if (states.TryGetValue(id, out state)) { if (state == 1) violations.Add("DependencyCycle: " + id); return; }
            states[id] = 1;
            foreach (string dep in byId[id].RequiredPackageIds) {
                if (String.Equals(dep, id, StringComparison.OrdinalIgnoreCase)) violations.Add("SelfDependency: " + id);
                else if (dep != null && byId.ContainsKey(dep)) Visit(dep, byId, states, violations);
            }
            states[id] = 2;
        }
        public static PackPlanValidationReport ValidatePlan(ContentPackExportPlan plan)
        { if (plan == null) throw new ArgumentNullException("plan"); return ValidatePlan(plan.Packs); }
        public static PackPlanValidationReport ValidatePlan(IEnumerable<PlannedModPack> packs)
        {
            if (packs == null) throw new ArgumentNullException("packs");
            List<PlannedModPack> all = new List<PlannedModPack>(packs); List<string> violations = new List<string>();
            if (all.Count == 0) violations.Add("EmptyPackList");
            Dictionary<string, PlannedModPack> byId = new Dictionary<string, PlannedModPack>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase), defs = new HashSet<string>(StringComparer.Ordinal);
            List<string> digestParts = new List<string>(); int count = 0, defCount = 0; long bytes = 0;
            foreach (PlannedModPack pack in all) {
                if (pack == null) { violations.Add("InvalidPack: null"); continue; }
                digestParts.Add("P\n" + (pack.PackId ?? ""));
                if (!ValidId(pack.PackId) || !ValidId(pack.PackageId)) violations.Add("InvalidPackId: " + pack.PackId);
                if (pack.PackageId != null) { if (byId.ContainsKey(pack.PackageId)) violations.Add("DuplicatePackId: " + pack.PackageId); else byId.Add(pack.PackageId, pack); }
                foreach (string def in pack.OwnedDefNames) { defCount++; if (!defs.Add(def)) violations.Add("DuplicateOwnedDefName: " + def); }
                bool about = false; HashSet<string> en = new HashSet<string>(StringComparer.Ordinal), ja = new HashSet<string>(StringComparer.Ordinal);
                foreach (PlannedPackFile file in pack.Files) {
                    if (file == null) { violations.Add("InvalidFile: null"); continue; }
                    count++; bytes += file.Utf8ByteLength;
                    string path = file.RelativePath ?? "", content = file.Utf8Content ?? "";
                    if (!paths.Add(path)) violations.Add("DuplicateRelativePath: " + path);
                    bool isAbout = path.EndsWith("/About/About.xml", StringComparison.OrdinalIgnoreCase) || String.Equals(path, "About/About.xml", StringComparison.OrdinalIgnoreCase);
                    if (isAbout) about = true;
                    if (!String.Equals(file.PackId, pack.PackId, StringComparison.Ordinal)) violations.Add("FilePackMismatch: " + path);
                    byte[] data = Encoding.UTF8.GetBytes(content); string hash = Hash(data);
                    if (file.Utf8ByteLength != data.Length) violations.Add("Utf8ByteLengthMismatch: " + path);
                    if (!String.Equals(file.Sha256, hash, StringComparison.Ordinal)) violations.Add("Sha256Mismatch: " + path);
                    digestParts.Add("F\n" + (pack.PackId ?? "") + "\n" + path + "\n" + hash);
                    if (content.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0) violations.Add("AnomalyReference: " + path);
                    if (!path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)) continue;
                    try {
                        XmlDocument doc = Parse(content);
                        if (isAbout && (doc.DocumentElement == null || doc.DocumentElement.Name != "ModMetaData" || doc.SelectSingleNode("/ModMetaData/supportedVersions/li[text()='1.7']") == null)) violations.Add("MissingSupportedVersion17: " + path);
                        if (path.IndexOf("/Languages/English/Keyed/", StringComparison.OrdinalIgnoreCase) >= 0) TranslationKeys(doc, en, path, violations);
                        if (path.IndexOf("/Languages/Japanese/Keyed/", StringComparison.OrdinalIgnoreCase) >= 0) TranslationKeys(doc, ja, path, violations);
                    } catch (XmlException ex) { violations.Add("InvalidXml: " + path + ": " + ex.Message); }
                }
                if (!about) violations.Add("MissingAboutXml: " + pack.PackId);
                foreach (string key in en) if (!ja.Contains(key)) violations.Add("MissingJapaneseKey: " + pack.PackId + ": " + key);
                foreach (string key in ja) if (!en.Contains(key)) violations.Add("ExtraJapaneseKey: " + pack.PackId + ": " + key);
            }
            Dictionary<string, int> states = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string id in byId.Keys) Visit(id, byId, states, violations);
            digestParts.Sort(StringComparer.Ordinal); StringBuilder digest = new StringBuilder();
            foreach (string part in digestParts) digest.Append(part.Length).Append(':').Append(part).Append('\n');
            return new PackPlanValidationReport(all.Count, count, defCount, bytes, Hash(Encoding.UTF8.GetBytes(digest.ToString())), violations);
        }
    }
}
