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
    // Independent audit inputs; supplied genes must already reflect any game-side suppression.
    public sealed class MetabolismGene
    {
        public string Id { get; private set; }
        public int BiostatMet { get; private set; }
        public ReadOnlyCollection<string> ExclusionTags { get; private set; }

        public MetabolismGene(string id, int biostatMet, IEnumerable<string> exclusionTags)
        {
            Id = MetabolismValidation.Identifier(id, "id");
            if (biostatMet < -100 || biostatMet > 100) throw new ArgumentOutOfRangeException("biostatMet");
            if (exclusionTags == null) throw new ArgumentNullException("exclusionTags");
            BiostatMet = biostatMet;
            List<string> tags = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string tag in exclusionTags)
            {
                string value = MetabolismValidation.Identifier(tag, "exclusionTags");
                if (!seen.Add(value)) throw new ArgumentException("Duplicate exclusion tag.", "exclusionTags");
                tags.Add(value);
                if (tags.Count > 100) throw new ArgumentException("Too many exclusion tags.", "exclusionTags");
            }
            tags.Sort(StringComparer.Ordinal);
            ExclusionTags = tags.AsReadOnly();
        }
    }

    public sealed class MetabolismXenotype
    {
        public string Id { get; private set; }
        public bool IsBase { get; private set; }
        public ReadOnlyCollection<MetabolismGene> Genes { get; private set; }

        public MetabolismXenotype(string id, bool isBase, IEnumerable<MetabolismGene> genes)
        {
            Id = MetabolismValidation.Identifier(id, "id");
            IsBase = isBase;
            Genes = MetabolismValidation.Genes(genes, false, "genes");
        }
    }

    public sealed class MetabolismSuggestion
    {
        public MetabolismGene Gene { get; private set; }
        public int ResultingTotal { get; private set; }
        public int ResultingFoodPercent { get; private set; }
        internal MetabolismSuggestion(MetabolismGene gene, int total)
        {
            Gene = gene; ResultingTotal = total;
            ResultingFoodPercent = XenotypeMetabolismBalanceModel.FoodPercent(total);
        }
    }

    public sealed class MetabolismAssessment
    {
        public string XenotypeId { get; private set; }
        public int TotalMet { get; private set; }
        public int EffectiveMet { get; private set; }
        public int FoodPercent { get; private set; }
        public bool ExceedsMetabolicFloor { get { return TotalMet < -5; } }
        public bool HasTagConflicts { get { return ConflictingTags.Count != 0; } }
        public ReadOnlyCollection<string> ConflictingTags { get; private set; }
        public ReadOnlyCollection<MetabolismSuggestion> Suggestions { get; private set; }
        internal MetabolismAssessment(string id, int total, List<string> conflicts, List<MetabolismSuggestion> suggestions)
        {
            XenotypeId = id; TotalMet = total;
            EffectiveMet = Math.Max(-5, Math.Min(5, total));
            FoodPercent = XenotypeMetabolismBalanceModel.FoodPercent(total);
            ConflictingTags = conflicts.AsReadOnly(); Suggestions = suggestions.AsReadOnly();
        }
    }

    public sealed class XenotypeMetabolismBalanceModel
    {
        public ReadOnlyCollection<MetabolismXenotype> Xenotypes { get; private set; }
        public ReadOnlyCollection<MetabolismGene> CompensationGenes { get; private set; }

        public XenotypeMetabolismBalanceModel(IEnumerable<MetabolismXenotype> xenotypes, IEnumerable<MetabolismGene> compensationGenes)
        {
            if (xenotypes == null) throw new ArgumentNullException("xenotypes");
            List<MetabolismXenotype> list = new List<MetabolismXenotype>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            int baseCount = 0;
            foreach (MetabolismXenotype x in xenotypes)
            {
                if (x == null || !ids.Add(x.Id)) throw new ArgumentException("Null or duplicate xenotype.", "xenotypes");
                list.Add(x); if (x.IsBase) baseCount++;
                if (list.Count > 16) throw new ArgumentException("Exactly sixteen xenotypes are required.", "xenotypes");
            }
            if (list.Count != 16 || baseCount != 6) throw new ArgumentException("Six base and ten specialist xenotypes are required.", "xenotypes");
            list.Sort(delegate(MetabolismXenotype a, MetabolismXenotype b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            Xenotypes = list.AsReadOnly();
            CompensationGenes = MetabolismValidation.Genes(compensationGenes, true, "compensationGenes");
            Dictionary<string, MetabolismGene> definitions = new Dictionary<string, MetabolismGene>(StringComparer.Ordinal);
            foreach (MetabolismXenotype x in Xenotypes)
                foreach (MetabolismGene gene in x.Genes) MetabolismValidation.CheckDefinition(definitions, gene);
            foreach (MetabolismGene gene in CompensationGenes)
            {
                if (gene.BiostatMet <= 0) throw new ArgumentException("Compensation genes must have positive metabolism.", "compensationGenes");
                MetabolismValidation.CheckDefinition(definitions, gene);
            }
        }

        public static int FoodPercent(int totalMet)
        {
            int effective = Math.Max(-5, Math.Min(5, totalMet));
            int[] values = { 225, 200, 175, 150, 125, 100, 90, 80, 70, 60, 50 };
            return values[effective + 5];
        }

        public ReadOnlyCollection<MetabolismAssessment> Assess()
        {
            List<MetabolismAssessment> results = new List<MetabolismAssessment>();
            foreach (MetabolismXenotype x in Xenotypes)
            {
                int total = 0;
                HashSet<string> tags = new HashSet<string>(StringComparer.Ordinal);
                HashSet<string> conflicts = new HashSet<string>(StringComparer.Ordinal);
                HashSet<string> geneIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (MetabolismGene gene in x.Genes)
                {
                    total = checked(total + gene.BiostatMet); geneIds.Add(gene.Id);
                    foreach (string tag in gene.ExclusionTags) if (!tags.Add(tag)) conflicts.Add(tag);
                }
                List<string> conflictsList = new List<string>(conflicts); conflictsList.Sort(StringComparer.Ordinal);
                List<MetabolismSuggestion> suggestions = new List<MetabolismSuggestion>();
                // Do not imply that adding another gene resolves an existing conflict.
                if (total < -5 && conflicts.Count == 0)
                {
                    foreach (MetabolismGene candidate in CompensationGenes)
                    {
                        if (geneIds.Contains(candidate.Id)) continue;
                        bool compatible = true;
                        foreach (string tag in candidate.ExclusionTags) if (tags.Contains(tag)) compatible = false;
                        if (compatible) suggestions.Add(new MetabolismSuggestion(candidate, checked(total + candidate.BiostatMet)));
                    }
                }
                results.Add(new MetabolismAssessment(x.Id, total, conflictsList, suggestions));
            }
            return results.AsReadOnly();
        }

        // Digest covers the canonical UTF-8 payload, not the enclosing digest attribute.
        public string Digest() { return MetabolismXml.Hash(MetabolismXml.Payload(this)); }
        public string ToXml() { return MetabolismXml.Envelope(this); }
        public static XenotypeMetabolismBalanceModel FromXml(string xml) { return MetabolismXml.Read(xml); }
    }

    internal static class MetabolismValidation
    {
        internal static string Identifier(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (String.IsNullOrWhiteSpace(value) || value.Length > 200 || value != value.Trim() || value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid identifier.", parameter);
            foreach (char c in value) if (Char.IsControl(c) || Char.IsSurrogate(c)) throw new ArgumentException("Invalid identifier.", parameter);
            return value;
        }
        internal static ReadOnlyCollection<MetabolismGene> Genes(IEnumerable<MetabolismGene> input, bool allowEmpty, string parameter)
        {
            if (input == null) throw new ArgumentNullException(parameter);
            List<MetabolismGene> result = new List<MetabolismGene>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (MetabolismGene gene in input)
            {
                if (gene == null || !ids.Add(gene.Id)) throw new ArgumentException("Null or duplicate gene.", parameter);
                result.Add(gene);
                if (result.Count > 1000) throw new ArgumentException("Too many genes.", parameter);
            }
            if (!allowEmpty && result.Count == 0) throw new ArgumentException("At least one gene is required.", parameter);
            result.Sort(delegate(MetabolismGene a, MetabolismGene b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            return result.AsReadOnly();
        }
        internal static void CheckDefinition(Dictionary<string, MetabolismGene> definitions, MetabolismGene gene)
        {
            MetabolismGene previous;
            if (!definitions.TryGetValue(gene.Id, out previous)) { definitions.Add(gene.Id, gene); return; }
            if (previous.BiostatMet != gene.BiostatMet || previous.ExclusionTags.Count != gene.ExclusionTags.Count)
                throw new ArgumentException("Inconsistent gene definition: " + gene.Id);
            for (int i = 0; i < gene.ExclusionTags.Count; i++)
                if (previous.ExclusionTags[i] != gene.ExclusionTags[i]) throw new ArgumentException("Inconsistent gene definition: " + gene.Id);
        }
    }

    internal static class MetabolismXml
    {
        private static XmlWriter Writer(StringBuilder text)
        {
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            return XmlWriter.Create(text, settings);
        }
        private static void Gene(XmlWriter writer, MetabolismGene gene)
        {
            writer.WriteStartElement("gene"); writer.WriteAttributeString("id", gene.Id);
            writer.WriteAttributeString("met", gene.BiostatMet.ToString(CultureInfo.InvariantCulture));
            foreach (string tag in gene.ExclusionTags) { writer.WriteStartElement("tag"); writer.WriteAttributeString("id", tag); writer.WriteEndElement(); }
            writer.WriteEndElement();
        }
        internal static string Payload(XenotypeMetabolismBalanceModel model)
        {
            StringBuilder text = new StringBuilder();
            using (XmlWriter writer = Writer(text))
            {
                writer.WriteStartElement("balance"); writer.WriteAttributeString("version", "1");
                foreach (MetabolismXenotype x in model.Xenotypes)
                {
                    writer.WriteStartElement("xenotype"); writer.WriteAttributeString("id", x.Id);
                    writer.WriteAttributeString("kind", x.IsBase ? "base" : "specialist");
                    foreach (MetabolismGene gene in x.Genes) Gene(writer, gene);
                    writer.WriteEndElement();
                }
                writer.WriteStartElement("compensation");
                foreach (MetabolismGene gene in model.CompensationGenes) Gene(writer, gene);
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return text.ToString();
        }
        internal static string Hash(string payload)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
        }
        internal static string Envelope(XenotypeMetabolismBalanceModel model)
        {
            string payload = Payload(model);
            return "<metabolism sha256=\"" + Hash(payload) + "\">" + payload + "</metabolism>";
        }
        private static string Attribute(XmlElement element, string name)
        {
            if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return element.GetAttribute(name);
        }
        private static List<MetabolismGene> ReadGenes(XmlElement parent)
        {
            List<MetabolismGene> genes = new List<MetabolismGene>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement gene = node as XmlElement;
                if (gene == null || gene.Name != "gene") throw new FormatException("Expected gene.");
                int met;
                if (!Int32.TryParse(Attribute(gene, "met"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out met)) throw new FormatException("Invalid metabolism.");
                List<string> tags = new List<string>();
                foreach (XmlNode tagNode in gene.ChildNodes)
                {
                    XmlElement tag = tagNode as XmlElement;
                    if (tag == null || tag.Name != "tag" || tag.HasChildNodes) throw new FormatException("Expected empty tag.");
                    tags.Add(Attribute(tag, "id"));
                }
                genes.Add(new MetabolismGene(Attribute(gene, "id"), met, tags));
            }
            return genes;
        }
        internal static XenotypeMetabolismBalanceModel Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "metabolism" || root.ChildNodes.Count != 1) throw new FormatException("Invalid envelope.");
            string digest = Attribute(root, "sha256");
            XmlElement body = root.FirstChild as XmlElement;
            if (body == null || body.Name != "balance" || Attribute(body, "version") != "1") throw new FormatException("Invalid payload.");
            List<MetabolismXenotype> xenotypes = new List<MetabolismXenotype>();
            List<MetabolismGene> candidates = null;
            foreach (XmlNode node in body.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null) throw new FormatException("Invalid payload element.");
                if (item.Name == "xenotype")
                {
                    string kind = Attribute(item, "kind");
                    if (kind != "base" && kind != "specialist") throw new FormatException("Invalid xenotype kind.");
                    xenotypes.Add(new MetabolismXenotype(Attribute(item, "id"), kind == "base", ReadGenes(item)));
                }
                else if (item.Name == "compensation" && candidates == null) candidates = ReadGenes(item);
                else throw new FormatException("Unexpected payload element.");
            }
            if (candidates == null) throw new FormatException("Missing compensation list.");
            XenotypeMetabolismBalanceModel model = new XenotypeMetabolismBalanceModel(xenotypes, candidates);
            if (digest != model.Digest() || xml != model.ToXml()) throw new FormatException("Invalid digest or noncanonical XML.");
            return model;
        }
    }
}
