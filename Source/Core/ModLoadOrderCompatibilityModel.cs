using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Version and legacy identity are supplied by the caller, not inferred from an ID.
    public sealed class ModLoadOrderEntry
    {
        public string PackageId { get; private set; }
        public string TargetVersion { get; private set; }
        public string LegacyOfPackageId { get; private set; }

        public ModLoadOrderEntry(string packageId) : this(packageId, null, null) { }
        public ModLoadOrderEntry(string packageId, string targetVersion, string legacyOfPackageId)
        {
            PackageId = ModLoadOrderCompatibilityModel.NormalizeId(packageId);
            TargetVersion = targetVersion == null ? "" : targetVersion.Trim();
            if (TargetVersion != "" && TargetVersion != "1.6" && TargetVersion != "1.7")
                throw new ArgumentException("Target version must be 1.6, 1.7, or unknown.", "targetVersion");
            LegacyOfPackageId = String.IsNullOrEmpty(legacyOfPackageId) ? "" : ModLoadOrderCompatibilityModel.NormalizeId(legacyOfPackageId);
            if (LegacyOfPackageId.Length != 0 && TargetVersion != "1.6")
                throw new ArgumentException("Legacy identity requires an explicit 1.6 target.", "legacyOfPackageId");
        }
    }

    public sealed class ModLoadOrderIssue
    {
        public string Code { get; private set; }
        public string PackageId { get; private set; }
        public string RelatedPackageId { get; private set; }
        public int Index { get; private set; }
        public string SuggestionEn { get; private set; }
        public string SuggestionJa { get; private set; }
        internal ModLoadOrderIssue(string code, string id, string related, int index, string en, string ja)
        { Code = code; PackageId = id; RelatedPackageId = related; Index = index; SuggestionEn = en; SuggestionJa = ja; }
    }

    public sealed class ModLoadOrderReport
    {
        public ReadOnlyCollection<ModLoadOrderEntry> Entries { get; private set; }
        public ReadOnlyCollection<ModLoadOrderIssue> Issues { get; private set; }
        public bool IsCompatible { get { return Issues.Count == 0; } }
        internal ModLoadOrderReport(List<ModLoadOrderEntry> entries, List<ModLoadOrderIssue> issues)
        { Entries = entries.AsReadOnly(); Issues = issues.AsReadOnly(); }
    }

    public static class ModLoadOrderCompatibilityModel
    {
        private const string Base = "ludeon.rimworld";
        private const string Harmony = "brrainz.harmony";
        private const string Core = "inheritance.core";
        private const string Biotech = "ludeon.rimworld.biotech";
        private const string Har = "erdelf.humanoidalienraces";
        private const string Excluded = "ludeon.rimworld.anomaly";
        private static readonly string[] Dlcs = { "ludeon.rimworld.royalty", "ludeon.rimworld.ideology", Biotech, "ludeon.rimworld.odyssey" };

        internal static string NormalizeId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            id = id.Trim().ToLowerInvariant();
            if (id.Length == 0 || id.Length > 256 || id[0] == '.' || id[id.Length - 1] == '.' || id.IndexOf('.') < 0)
                throw new ArgumentException("Invalid package ID.", "id");
            bool dot = false;
            foreach (char c in id)
            {
                if (c == '.') { if (dot) throw new ArgumentException("Invalid package ID.", "id"); dot = true; }
                else { if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-')) throw new ArgumentException("Invalid package ID.", "id"); dot = false; }
            }
            return id;
        }
        public static ModLoadOrderReport Evaluate(IEnumerable<string> packageIds)
        {
            if (packageIds == null) throw new ArgumentNullException("packageIds");
            List<ModLoadOrderEntry> entries = new List<ModLoadOrderEntry>();
            foreach (string id in packageIds) entries.Add(new ModLoadOrderEntry(id));
            return EvaluateEntries(entries);
        }
        public static ModLoadOrderReport EvaluateEntries(IEnumerable<ModLoadOrderEntry> activeEntries)
        {
            if (activeEntries == null) throw new ArgumentNullException("activeEntries");
            List<ModLoadOrderEntry> entries = new List<ModLoadOrderEntry>();
            Dictionary<string, int> first = new Dictionary<string, int>(StringComparer.Ordinal);
            List<ModLoadOrderIssue> issues = new List<ModLoadOrderIssue>();
            foreach (ModLoadOrderEntry e in activeEntries)
            {
                if (e == null) throw new ArgumentException("Null entry.", "activeEntries");
                int index = entries.Count; entries.Add(e);
                if (first.ContainsKey(e.PackageId))
                    Add(issues, "DuplicatePackage", e.PackageId, e.PackageId, index, "Disable the extra copy of " + e.PackageId + ".", e.PackageId + " の重複コピーを無効にしてください。");
                else first.Add(e.PackageId, index);
            }
            if (!first.ContainsKey(Base))
                Add(issues, "MissingDependency", Base, "", -1, "Enable the RimWorld Core game before adding mods.", "MOD を追加する前に RimWorld Core を有効にしてください。");
            for (int i = 0; i < entries.Count; i++)
            {
                ModLoadOrderEntry e = entries[i]; string id = e.PackageId;
                if (id == Excluded)
                    Add(issues, "ExcludedDlc", id, "", i, "Disable Anomaly: this project excludes it.", "Anomaly は対象外です。無効にしてください。");
                if (e.TargetVersion == "1.6")
                {
                    Add(issues, "LegacyVersion", id, e.LegacyOfPackageId, i, "Disable the 1.6 pack " + id + " and use a 1.7-compatible version.", "1.6 用の " + id + " を無効にし、1.7 対応版を使用してください。");
                    string identity = e.LegacyOfPackageId.Length == 0 ? id : e.LegacyOfPackageId;
                    for (int j = 0; j < entries.Count; j++)
                        if (j != i && (entries[j].PackageId == identity || (entries[j].LegacyOfPackageId.Length != 0 && entries[j].LegacyOfPackageId == identity)))
                            Add(issues, "LegacyDuplicate", id, entries[j].PackageId, i, "Disable the legacy copy " + id + "; it conflicts with " + entries[j].PackageId + ".", "旧版 " + id + " は " + entries[j].PackageId + " と重複します。旧版を無効にしてください。");
                }
                if (id == Harmony) { if (first.ContainsKey(Base)) BeforeIfPresent(first, issues, id, Base, first[Base]); continue; }
                if (id != Base) Require(first, issues, id, Base, i, false);
                if (id != Base && id != Excluded)
                {
                    BeforeIfPresent(first, issues, Harmony, id, i);
                    bool official = Array.IndexOf(Dlcs, id) >= 0;
                    if (!official) foreach (string dlc in Dlcs) BeforeIfPresent(first, issues, dlc, id, i);
                    else
                    {
                        foreach (string dlc in Dlcs) { if (dlc == id) break; BeforeIfPresent(first, issues, dlc, id, i); }
                    }
                }
                if (id == "inheritance.world" || id == "inheritance.colony" || id == "inheritance.settlement" || id == "inheritance.exchange" || id == "inheritance.genes" || id == "inheritance.starts" || id.StartsWith("inheritance.species.", StringComparison.Ordinal) || id.StartsWith("inheritance.architecture.", StringComparison.Ordinal) || id.StartsWith("inheritance.arsenal.", StringComparison.Ordinal) || id.StartsWith("inheritance.culture.", StringComparison.Ordinal))
                    Require(first, issues, id, Core, i, true);
                if (id == "inheritance.genes" || id == "inheritance.starts" || id.StartsWith("inheritance.species.", StringComparison.Ordinal)) Require(first, issues, id, Biotech, i, true);
                if (id.StartsWith("inheritance.species.", StringComparison.Ordinal)) Require(first, issues, id, Har, i, true);
                if (id == "inheritance.starts") Require(first, issues, id, "inheritance.settlement", i, true);
            }
            return new ModLoadOrderReport(entries, issues);
        }
        private static void Add(List<ModLoadOrderIssue> issues, string code, string id, string related, int index, string en, string ja)
        { issues.Add(new ModLoadOrderIssue(code, id, related, index, en, ja)); }
        private static void BeforeIfPresent(Dictionary<string, int> first, List<ModLoadOrderIssue> issues, string dependency, string id, int index)
        { if (first.ContainsKey(dependency) && first.ContainsKey(id) && first[dependency] >= index) Order(issues, id, dependency, index); }
        private static void Require(Dictionary<string, int> first, List<ModLoadOrderIssue> issues, string id, string dependency, int index, bool reportMissing)
        {
            int position;
            if (!first.TryGetValue(dependency, out position))
            { if (reportMissing) Add(issues, "MissingDependency", id, dependency, index, "Enable " + dependency + " before " + id + ".", dependency + " を有効にし、" + id + " より前に置いてください。"); }
            else if (position >= index) Order(issues, id, dependency, index);
        }
        private static void Order(List<ModLoadOrderIssue> issues, string id, string dependency, int index)
        { Add(issues, "WrongOrder", id, dependency, index, "Move " + dependency + " above " + id + " in the mod list.", "MOD 一覧で " + dependency + " を " + id + " より上に移動してください。"); }
    }

    public static class ModLoadOrderXmlCodec
    {
        public static string Write(ModLoadOrderReport report)
        {
            if (report == null) throw new ArgumentNullException("report");
            StringBuilder buffer = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(buffer, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize }))
            {
                w.WriteStartElement("ModLoadOrderReport"); w.WriteAttributeString("version", "1");
                w.WriteStartElement("Entries");
                foreach (ModLoadOrderEntry e in report.Entries) { w.WriteStartElement("Entry"); w.WriteAttributeString("id", e.PackageId); w.WriteAttributeString("target", e.TargetVersion); w.WriteAttributeString("legacyOf", e.LegacyOfPackageId); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("Issues");
                foreach (ModLoadOrderIssue issue in report.Issues) { w.WriteStartElement("Issue"); w.WriteAttributeString("code", issue.Code); w.WriteAttributeString("id", issue.PackageId); w.WriteAttributeString("related", issue.RelatedPackageId); w.WriteAttributeString("index", issue.Index.ToString(System.Globalization.CultureInfo.InvariantCulture)); w.WriteElementString("En", issue.SuggestionEn); w.WriteElementString("Ja", issue.SuggestionJa); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return buffer.ToString();
        }
        public static ModLoadOrderReport Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 })) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "ModLoadOrderReport") throw new FormatException("Invalid report root.");
            XmlNode entriesNode = root.SelectSingleNode("Entries");
            if (entriesNode == null) throw new FormatException("Missing entries.");
            List<ModLoadOrderEntry> entries = new List<ModLoadOrderEntry>();
            foreach (XmlNode node in entriesNode.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "Entry") throw new FormatException("Invalid entry.");
                entries.Add(new ModLoadOrderEntry(e.GetAttribute("id"), e.GetAttribute("target"), e.GetAttribute("legacyOf")));
            }
            ModLoadOrderReport report = ModLoadOrderCompatibilityModel.EvaluateEntries(entries);
            if (!String.Equals(xml, Write(report), StringComparison.Ordinal)) throw new FormatException("Report is not canonical or does not match its entries.");
            return report;
        }
    }
}
