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
    public enum GeneSearchCulture { All, Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark }
    public enum GeneSearchField { All, BodyFrame, Metabolism, Sensory, LaborAndCombat }

    public sealed class GeneSearchEntry
    {
        public string Id { get; private set; }
        public string Label { get; private set; }
        public string Description { get; private set; }
        public GeneSearchCulture Culture { get; private set; }
        public GeneSearchField Field { get; private set; }
        public int Metabolism { get; private set; }
        public string PrerequisiteId { get; private set; }
        public ReadOnlyCollection<string> ExclusionTags { get; private set; }

        // An empty prerequisite is represented by the explicit absence flag, never by a null or empty input.
        public GeneSearchEntry(string id, string label, string description, GeneSearchCulture culture,
            GeneSearchField field, int metabolism, bool hasPrerequisite, string prerequisiteId, IEnumerable<string> exclusionTags)
        {
            Id = GeneSearchRules.Text(id, "id", 128);
            Label = GeneSearchRules.Text(label, "label", 512);
            Description = GeneSearchRules.Text(description, "description", 4096);
            if (!Enum.IsDefined(typeof(GeneSearchCulture), culture) || culture == GeneSearchCulture.All) throw new ArgumentOutOfRangeException("culture");
            if (!Enum.IsDefined(typeof(GeneSearchField), field) || field == GeneSearchField.All) throw new ArgumentOutOfRangeException("field");
            if (metabolism < -20 || metabolism > 20) throw new ArgumentOutOfRangeException("metabolism");
            Culture = culture; Field = field; Metabolism = metabolism;
            if (hasPrerequisite) PrerequisiteId = GeneSearchRules.Text(prerequisiteId, "prerequisiteId", 128);
            else if (prerequisiteId != null) throw new ArgumentException("A prerequisite must be absent when the flag is false.", "prerequisiteId");
            if (String.Equals(Id, PrerequisiteId, StringComparison.Ordinal)) throw new ArgumentException("A gene cannot require itself.");
            ExclusionTags = GeneSearchRules.Tags(exclusionTags);
        }
    }

    internal static class GeneSearchRules
    {
        internal static string Text(string value, string name, int max)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value.Length > max || value != value.Trim()) throw new ArgumentException("Invalid text.", name);
            if (value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported content.", name);
            try { XmlConvert.VerifyXmlChars(value); } catch (XmlException) { throw new ArgumentException("Invalid XML characters.", name); }
            return value;
        }
        internal static ReadOnlyCollection<string> Tags(IEnumerable<string> values)
        {
            if (values == null) throw new ArgumentNullException("exclusionTags");
            List<string> result = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string value in values)
            {
                Text(value, "exclusionTags", 128);
                if (!seen.Add(value)) throw new ArgumentException("Duplicate exclusion tag.");
                result.Add(value); if (result.Count > 64) throw new ArgumentException("Too many exclusion tags.");
            }
            result.Sort(StringComparer.Ordinal); return result.AsReadOnly();
        }
    }

    public sealed class GeneSearchSnapshot
    {
        public ReadOnlyCollection<GeneSearchEntry> Catalog { get; private set; }
        public ReadOnlyCollection<string> SelectedIds { get; private set; }
        public GeneSearchSnapshot(IEnumerable<GeneSearchEntry> catalog, IEnumerable<string> selectedIds)
        {
            if (catalog == null) throw new ArgumentNullException("catalog");
            if (selectedIds == null) throw new ArgumentNullException("selectedIds");
            List<GeneSearchEntry> entries = new List<GeneSearchEntry>();
            Dictionary<string, GeneSearchEntry> index = new Dictionary<string, GeneSearchEntry>(StringComparer.Ordinal);
            foreach (GeneSearchEntry gene in catalog)
            {
                if (gene == null || index.ContainsKey(gene.Id)) throw new ArgumentException("Null or duplicate gene.", "catalog");
                entries.Add(gene); index.Add(gene.Id, gene);
                if (entries.Count > 300) throw new ArgumentException("Exactly 300 genes required.", "catalog");
            }
            if (entries.Count != 300) throw new ArgumentException("Exactly 300 genes required.", "catalog");
            foreach (GeneSearchEntry gene in entries)
            {
                HashSet<string> chain = new HashSet<string>(StringComparer.Ordinal); GeneSearchEntry current = gene;
                while (current.PrerequisiteId != null)
                {
                    if (!chain.Add(current.Id)) throw new ArgumentException("Cyclic prerequisite.", "catalog");
                    if (!index.TryGetValue(current.PrerequisiteId, out current)) throw new ArgumentException("Unknown prerequisite.", "catalog");
                }
            }
            List<string> selected = new List<string>(); HashSet<string> unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in selectedIds)
            {
                GeneSearchRules.Text(id, "selectedIds", 128);
                if (!index.ContainsKey(id) || !unique.Add(id)) throw new ArgumentException("Unknown or duplicate selection.", "selectedIds");
                selected.Add(id);
            }
            entries.Sort(delegate(GeneSearchEntry a, GeneSearchEntry b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            selected.Sort(StringComparer.Ordinal); Catalog = entries.AsReadOnly(); SelectedIds = selected.AsReadOnly();
        }
    }

    public sealed class GeneSearchConflict
    {
        public string FirstId { get; private set; }
        public string SecondId { get; private set; }
        public string Tag { get; private set; }
        internal GeneSearchConflict(string first, string second, string tag) { FirstId = first; SecondId = second; Tag = tag; }
    }
    public sealed class GeneSearchMissingPrerequisite
    {
        public string GeneId { get; private set; }
        public string RequiredId { get; private set; }
        internal GeneSearchMissingPrerequisite(string gene, string required) { GeneId = gene; RequiredId = required; }
    }
    public sealed class GeneSearchEvaluation
    {
        public int TotalMetabolism { get; private set; }
        public int FoodPercent { get; private set; }
        public ReadOnlyCollection<GeneSearchConflict> Conflicts { get; private set; }
        public ReadOnlyCollection<GeneSearchMissingPrerequisite> MissingPrerequisites { get; private set; }
        public bool IsValid { get { return Conflicts.Count == 0 && MissingPrerequisites.Count == 0; } }
        internal GeneSearchEvaluation(int total, List<GeneSearchConflict> conflicts, List<GeneSearchMissingPrerequisite> missing)
        { TotalMetabolism = total; FoodPercent = GeneSearchModel.FoodPercent(total); Conflicts = conflicts.AsReadOnly(); MissingPrerequisites = missing.AsReadOnly(); }
    }
    public static class GeneSearchModel
    {
        // The keyword is required. Use SearchAll for a filter without a keyword.
        public static ReadOnlyCollection<GeneSearchEntry> Search(GeneSearchSnapshot snapshot, GeneSearchCulture culture,
            GeneSearchField field, int minimumMetabolism, int maximumMetabolism, string keyword)
        { return SearchCore(snapshot, culture, field, minimumMetabolism, maximumMetabolism, GeneSearchRules.Text(keyword, "keyword", 512)); }
        public static ReadOnlyCollection<GeneSearchEntry> SearchAll(GeneSearchSnapshot snapshot, GeneSearchCulture culture,
            GeneSearchField field, int minimumMetabolism, int maximumMetabolism)
        { return SearchCore(snapshot, culture, field, minimumMetabolism, maximumMetabolism, null); }
        private static ReadOnlyCollection<GeneSearchEntry> SearchCore(GeneSearchSnapshot snapshot, GeneSearchCulture culture,
            GeneSearchField field, int minimumMetabolism, int maximumMetabolism, string keyword)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            if (!Enum.IsDefined(typeof(GeneSearchCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            if (!Enum.IsDefined(typeof(GeneSearchField), field)) throw new ArgumentOutOfRangeException("field");
            if (minimumMetabolism < -20 || maximumMetabolism > 20 || minimumMetabolism > maximumMetabolism) throw new ArgumentOutOfRangeException("minimumMetabolism");
            List<GeneSearchEntry> result = new List<GeneSearchEntry>();
            foreach (GeneSearchEntry gene in snapshot.Catalog)
            {
                if (culture != GeneSearchCulture.All && culture != gene.Culture) continue;
                if (field != GeneSearchField.All && field != gene.Field) continue;
                if (gene.Metabolism < minimumMetabolism || gene.Metabolism > maximumMetabolism) continue;
                if (keyword != null && gene.Id.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) < 0 &&
                    gene.Label.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) < 0 &&
                    gene.Description.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) < 0 && !HasTag(gene, keyword)) continue;
                result.Add(gene);
            }
            return result.AsReadOnly();
        }
        private static bool HasTag(GeneSearchEntry gene, string keyword)
        { foreach (string tag in gene.ExclusionTags) if (tag.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; }
        public static int FoodPercent(int metabolism)
        {
            if (metabolism <= -5) return 225;
            if (metabolism >= 5) return 50;
            return metabolism < 0 ? 100 - metabolism * 25 : 100 - metabolism * 10;
        }
        public static GeneSearchEvaluation Evaluate(GeneSearchSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            HashSet<string> selected = new HashSet<string>(snapshot.SelectedIds, StringComparer.Ordinal);
            List<GeneSearchEntry> genes = new List<GeneSearchEntry>(); List<GeneSearchMissingPrerequisite> missing = new List<GeneSearchMissingPrerequisite>();
            int total = 0;
            foreach (GeneSearchEntry gene in snapshot.Catalog) if (selected.Contains(gene.Id))
            {
                genes.Add(gene); total += gene.Metabolism;
                if (gene.PrerequisiteId != null && !selected.Contains(gene.PrerequisiteId)) missing.Add(new GeneSearchMissingPrerequisite(gene.Id, gene.PrerequisiteId));
            }
            List<GeneSearchConflict> conflicts = new List<GeneSearchConflict>();
            for (int i = 0; i < genes.Count; i++) for (int j = i + 1; j < genes.Count; j++)
                foreach (string left in genes[i].ExclusionTags) foreach (string right in genes[j].ExclusionTags)
                    if (String.Equals(left, right, StringComparison.OrdinalIgnoreCase)) conflicts.Add(new GeneSearchConflict(genes[i].Id, genes[j].Id, left));
            return new GeneSearchEvaluation(total, conflicts, missing);
        }
    }
    public static class GeneSearchXml
    {
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(GeneSearchSnapshot snapshot)
        {
            StringBuilder text = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("snapshot"); writer.WriteStartElement("catalog");
                foreach (GeneSearchEntry gene in snapshot.Catalog)
                {
                    writer.WriteStartElement("gene"); writer.WriteAttributeString("id", gene.Id); writer.WriteAttributeString("label", gene.Label);
                    writer.WriteAttributeString("description", gene.Description); writer.WriteAttributeString("culture", Number((int)gene.Culture));
                    writer.WriteAttributeString("field", Number((int)gene.Field)); writer.WriteAttributeString("metabolism", Number(gene.Metabolism));
                    if (gene.PrerequisiteId != null) writer.WriteAttributeString("prerequisite", gene.PrerequisiteId);
                    foreach (string tag in gene.ExclusionTags) { writer.WriteStartElement("tag"); writer.WriteAttributeString("value", tag); writer.WriteEndElement(); }
                    writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteStartElement("selected");
                foreach (string id in snapshot.SelectedIds) { writer.WriteStartElement("gene"); writer.WriteAttributeString("id", id); writer.WriteEndElement(); }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return text.ToString();
        }
        public static string Digest(GeneSearchSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(snapshot))); StringBuilder result = new StringBuilder(64);
                foreach (byte value in hash) result.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return result.ToString();
            }
        }
        public static string Serialize(GeneSearchSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return "<geneSearch digest=\"" + Digest(snapshot) + "\">" + Payload(snapshot) + "</geneSearch>";
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static List<XmlElement> Children(XmlElement element)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode child in element.ChildNodes)
            {
                XmlElement item = child as XmlElement; if (item == null) throw new FormatException("Unexpected XML content."); result.Add(item);
            }
            return result;
        }
        private static int Integer(string value)
        {
            int number;
            if (!Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number) || Number(number) != value) throw new FormatException("Invalid integer.");
            return number;
        }
        public static GeneSearchSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 32000000) throw new ArgumentException("Invalid XML length.", "xml");
            if (xml.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported content.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 32000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "geneSearch" || document.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            Attributes(root, "digest"); List<XmlElement> top = Children(root);
            if (top.Count != 1 || top[0].Name != "snapshot") throw new FormatException("Invalid snapshot.");
            Attributes(top[0]); List<XmlElement> sections = Children(top[0]);
            if (sections.Count != 2 || sections[0].Name != "catalog" || sections[1].Name != "selected") throw new FormatException("Invalid sections.");
            Attributes(sections[0]); Attributes(sections[1]); List<GeneSearchEntry> catalog = new List<GeneSearchEntry>();
            foreach (XmlElement gene in Children(sections[0]))
            {
                if (gene.Name != "gene") throw new FormatException("Invalid gene.");
                bool has = gene.HasAttribute("prerequisite");
                if (has) Attributes(gene, "id", "label", "description", "culture", "field", "metabolism", "prerequisite");
                else Attributes(gene, "id", "label", "description", "culture", "field", "metabolism");
                List<string> tags = new List<string>();
                foreach (XmlElement tag in Children(gene))
                { if (tag.Name != "tag" || tag.HasChildNodes) throw new FormatException("Invalid tag."); Attributes(tag, "value"); tags.Add(tag.GetAttribute("value")); }
                catalog.Add(new GeneSearchEntry(gene.GetAttribute("id"), gene.GetAttribute("label"), gene.GetAttribute("description"),
                    (GeneSearchCulture)Integer(gene.GetAttribute("culture")), (GeneSearchField)Integer(gene.GetAttribute("field")), Integer(gene.GetAttribute("metabolism")),
                    has, has ? gene.GetAttribute("prerequisite") : null, tags));
            }
            List<string> selected = new List<string>();
            foreach (XmlElement gene in Children(sections[1]))
            { if (gene.Name != "gene" || gene.HasChildNodes) throw new FormatException("Invalid selection."); Attributes(gene, "id"); selected.Add(gene.GetAttribute("id")); }
            GeneSearchSnapshot result = new GeneSearchSnapshot(catalog, selected);
            if (!String.Equals(xml, Serialize(result), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return result;
        }
    }
}
