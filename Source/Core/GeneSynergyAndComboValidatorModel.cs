using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum GeneComboPurpose { Combat, Construction, Farming, Medicine, Diplomacy, Research }

    public sealed class GeneComboEntry
    {
        public string Id { get; private set; }
        public string Lineage { get; private set; }
        public int Metabolism { get; private set; }
        public ReadOnlyCollection<string> ExclusionTags { get; private set; }
        public ReadOnlyCollection<string> SynergyTags { get; private set; }
        public ReadOnlyCollection<int> Scores { get; private set; }

        public GeneComboEntry(string id, string lineage, int metabolism, IEnumerable<string> exclusionTags,
            IEnumerable<string> synergyTags, IEnumerable<int> scores)
        {
            Id = GeneComboModel.Token(id, "id");
            Lineage = GeneComboModel.Token(lineage, "lineage");
            if (Array.IndexOf(GeneComboModel.Lineages, Lineage) < 0) throw new ArgumentException("Unknown lineage.", "lineage");
            if (metabolism < -20 || metabolism > 20) throw new ArgumentOutOfRangeException("metabolism");
            Metabolism = metabolism;
            ExclusionTags = GeneComboModel.Tags(exclusionTags, "exclusionTags");
            SynergyTags = GeneComboModel.Tags(synergyTags, "synergyTags");
            if (scores == null) throw new ArgumentNullException("scores");
            List<int> values = new List<int>(scores);
            if (values.Count != 6) throw new ArgumentException("Exactly six purpose scores are required.", "scores");
            foreach (int value in values) if (value < 0 || value > 100) throw new ArgumentOutOfRangeException("scores");
            Scores = values.AsReadOnly();
        }
    }

    public sealed class GeneComboSnapshot
    {
        public ReadOnlyCollection<GeneComboEntry> Catalog { get; private set; }
        public ReadOnlyCollection<string> SelectedIds { get; private set; }
        public int MetabolismWarningFloor { get; private set; }

        public GeneComboSnapshot(IEnumerable<GeneComboEntry> catalog, IEnumerable<string> selectedIds, int metabolismWarningFloor)
        {
            if (catalog == null) throw new ArgumentNullException("catalog");
            if (selectedIds == null) throw new ArgumentNullException("selectedIds");
            if (metabolismWarningFloor < -20 || metabolismWarningFloor > 20) throw new ArgumentOutOfRangeException("metabolismWarningFloor");
            List<GeneComboEntry> entries = new List<GeneComboEntry>(catalog);
            if (entries.Count != 300) throw new ArgumentException("The catalog must contain exactly 300 genes.", "catalog");
            Dictionary<string, GeneComboEntry> index = new Dictionary<string, GeneComboEntry>(StringComparer.Ordinal);
            foreach (GeneComboEntry entry in entries)
            {
                if (entry == null) throw new ArgumentException("Catalog entries cannot be null.", "catalog");
                if (index.ContainsKey(entry.Id)) throw new ArgumentException("Duplicate gene ID.", "catalog");
                index.Add(entry.Id, entry);
            }
            entries.Sort(delegate(GeneComboEntry a, GeneComboEntry b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> selected = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in selectedIds)
            {
                GeneComboModel.Token(id, "selectedIds");
                if (!index.ContainsKey(id)) throw new ArgumentException("Unknown gene ID.", "selectedIds");
                if (!seen.Add(id)) throw new ArgumentException("Duplicate selected gene ID.", "selectedIds");
                selected.Add(id);
            }
            if (selected.Count == 0) throw new ArgumentException("At least one gene must be selected.", "selectedIds");
            selected.Sort(StringComparer.Ordinal);
            Catalog = entries.AsReadOnly(); SelectedIds = selected.AsReadOnly(); MetabolismWarningFloor = metabolismWarningFloor;
        }
    }

    public sealed class GeneComboResult
    {
        public int TotalMetabolism { get; private set; }
        public bool MetabolismWarning { get; private set; }
        public ReadOnlyCollection<string> Conflicts { get; private set; }
        public ReadOnlyCollection<string> Synergies { get; private set; }
        public bool ConflictFree { get { return Conflicts.Count == 0; } }
        internal GeneComboResult(int metabolism, bool warning, List<string> conflicts, List<string> synergies)
        {
            TotalMetabolism = metabolism; MetabolismWarning = warning;
            Conflicts = conflicts.AsReadOnly(); Synergies = synergies.AsReadOnly();
        }
    }

    public static class GeneComboModel
    {
        internal static readonly string[] Lineages = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        internal static string Token(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Invalid token length.", parameter);
            if (value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported content.", parameter);
            foreach (char c in value)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid token character.", parameter);
            return value;
        }
        internal static ReadOnlyCollection<string> Tags(IEnumerable<string> tags, string parameter)
        {
            if (tags == null) throw new ArgumentNullException(parameter);
            List<string> list = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string tag in tags)
            {
                Token(tag, parameter);
                if (!seen.Add(tag)) throw new ArgumentException("Duplicate tag.", parameter);
                list.Add(tag);
                if (list.Count > 64) throw new ArgumentException("Too many tags.", parameter);
            }
            list.Sort(StringComparer.Ordinal); return list.AsReadOnly();
        }
        public static GeneComboResult Evaluate(GeneComboSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            HashSet<string> selected = new HashSet<string>(snapshot.SelectedIds, StringComparer.Ordinal);
            List<GeneComboEntry> entries = new List<GeneComboEntry>(); int total = 0;
            foreach (GeneComboEntry entry in snapshot.Catalog) if (selected.Contains(entry.Id)) { entries.Add(entry); total += entry.Metabolism; }
            List<string> conflicts = new List<string>(); List<string> synergies = new List<string>();
            for (int i = 0; i < entries.Count; i++) for (int j = i + 1; j < entries.Count; j++)
            {
                GeneComboEntry a = entries[i]; GeneComboEntry b = entries[j];
                foreach (string tag in a.ExclusionTags) if (b.ExclusionTags.Contains(tag)) conflicts.Add(a.Id + "/" + b.Id + "/" + tag);
                if (a.Lineage == b.Lineage) foreach (string tag in a.SynergyTags)
                    if (b.SynergyTags.Contains(tag)) synergies.Add(a.Id + "/" + b.Id + "/" + tag);
            }
            return new GeneComboResult(total, total < snapshot.MetabolismWarningFloor, conflicts, synergies);
        }
        public static ReadOnlyCollection<string> Recommend(GeneComboSnapshot snapshot, GeneComboPurpose purpose, string lineage, int limit)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            if (!Enum.IsDefined(typeof(GeneComboPurpose), purpose)) throw new ArgumentOutOfRangeException("purpose");
            Token(lineage, "lineage");
            if (Array.IndexOf(Lineages, lineage) < 0) throw new ArgumentException("Unknown lineage.", "lineage");
            if (limit < 1 || limit > 300) throw new ArgumentOutOfRangeException("limit");
            List<GeneComboEntry> candidates = new List<GeneComboEntry>();
            foreach (GeneComboEntry entry in snapshot.Catalog) if (entry.Lineage == lineage && entry.Scores[(int)purpose] > 0) candidates.Add(entry);
            candidates.Sort(delegate(GeneComboEntry a, GeneComboEntry b) {
                int order = b.Scores[(int)purpose].CompareTo(a.Scores[(int)purpose]);
                return order != 0 ? order : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });
            HashSet<string> used = new HashSet<string>(StringComparer.Ordinal); List<string> result = new List<string>();
            foreach (GeneComboEntry entry in candidates)
            {
                bool conflict = false; foreach (string tag in entry.ExclusionTags) if (used.Contains(tag)) { conflict = true; break; }
                if (conflict) continue;
                result.Add(entry.Id); foreach (string tag in entry.ExclusionTags) used.Add(tag);
                if (result.Count == limit) break;
            }
            return result.AsReadOnly();
        }
    }

    public static class GeneComboXml
    {
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(GeneComboSnapshot snapshot)
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("snapshot"); writer.WriteAttributeString("floor", Number(snapshot.MetabolismWarningFloor));
                writer.WriteStartElement("catalog");
                foreach (GeneComboEntry gene in snapshot.Catalog)
                {
                    writer.WriteStartElement("gene"); writer.WriteAttributeString("id", gene.Id); writer.WriteAttributeString("lineage", gene.Lineage);
                    writer.WriteAttributeString("metabolism", Number(gene.Metabolism));
                    foreach (string tag in gene.ExclusionTags) { writer.WriteStartElement("exclude"); writer.WriteAttributeString("tag", tag); writer.WriteEndElement(); }
                    foreach (string tag in gene.SynergyTags) { writer.WriteStartElement("synergy"); writer.WriteAttributeString("tag", tag); writer.WriteEndElement(); }
                    foreach (int score in gene.Scores) writer.WriteElementString("score", Number(score));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteStartElement("selected");
                foreach (string id in snapshot.SelectedIds) { writer.WriteStartElement("gene"); writer.WriteAttributeString("id", id); writer.WriteEndElement(); }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return text.ToString();
        }
        public static string Digest(GeneComboSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(snapshot))); StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static string Serialize(GeneComboSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return "<geneCombo digest=\"" + Digest(snapshot) + "\">" + Payload(snapshot) + "</geneCombo>";
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected XML attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing XML attribute.");
        }
        private static List<XmlElement> Children(XmlElement element)
        {
            List<XmlElement> children = new List<XmlElement>();
            foreach (XmlNode node in element.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null) throw new FormatException("Unexpected XML content.");
                children.Add(child);
            }
            return children;
        }
        private static int Integer(string value)
        {
            int result;
            if (!int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out result) || Number(result) != value)
                throw new FormatException("Invalid integer.");
            return result;
        }
        public static GeneComboSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 2000000) throw new ArgumentException("Invalid XML length.", "xml");
            if (xml.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported content.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.IgnoreWhitespace = true; settings.MaxCharactersInDocument = 2000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "geneCombo" || document.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            Attributes(root, "digest"); List<XmlElement> top = Children(root);
            if (top.Count != 1 || top[0].Name != "snapshot") throw new FormatException("Invalid snapshot.");
            XmlElement data = top[0]; Attributes(data, "floor"); List<XmlElement> parts = Children(data);
            if (parts.Count != 2 || parts[0].Name != "catalog" || parts[1].Name != "selected") throw new FormatException("Invalid sections.");
            Attributes(parts[0]); Attributes(parts[1]); List<GeneComboEntry> genes = new List<GeneComboEntry>();
            foreach (XmlElement gene in Children(parts[0]))
            {
                if (gene.Name != "gene") throw new FormatException("Invalid gene."); Attributes(gene, "id", "lineage", "metabolism");
                List<string> exclusions = new List<string>(); List<string> synergies = new List<string>(); List<int> scores = new List<int>();
                foreach (XmlElement child in Children(gene))
                {
                    if (child.Name == "score")
                    {
                        Attributes(child); if (child.ChildNodes.Count != 1 || child.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid score.");
                        scores.Add(Integer(child.InnerText));
                    }
                    else
                    {
                        if (child.Name != "exclude" && child.Name != "synergy") throw new FormatException("Invalid tag.");
                        Attributes(child, "tag"); if (child.HasChildNodes) throw new FormatException("Invalid tag content.");
                        if (child.Name == "exclude") exclusions.Add(child.GetAttribute("tag")); else synergies.Add(child.GetAttribute("tag"));
                    }
                }
                genes.Add(new GeneComboEntry(gene.GetAttribute("id"), gene.GetAttribute("lineage"), Integer(gene.GetAttribute("metabolism")), exclusions, synergies, scores));
            }
            List<string> ids = new List<string>();
            foreach (XmlElement gene in Children(parts[1]))
            {
                if (gene.Name != "gene") throw new FormatException("Invalid selection."); Attributes(gene, "id");
                if (gene.HasChildNodes) throw new FormatException("Invalid selection content."); ids.Add(gene.GetAttribute("id"));
            }
            GeneComboSnapshot result = new GeneComboSnapshot(genes, ids, Integer(data.GetAttribute("floor")));
            if (!String.Equals(root.GetAttribute("digest"), Digest(result), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
