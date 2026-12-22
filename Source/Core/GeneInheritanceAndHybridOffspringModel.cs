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
    // This is a deterministic policy model, not a reproduction of the game's genetics.
    // A shared gene is always proposed; each single-parent gene is independently
    // proposed with the corresponding parent's probability. Shared genes take
    // priority in conflicts, followed by ordinal gene ID. No genes are invented.
    public sealed class HybridGene
    {
        public string Id { get; private set; }
        public int Metabolism { get; private set; }
        public ReadOnlyCollection<string> ExclusionTags { get; private set; }

        public HybridGene(string id, int metabolism, IEnumerable<string> exclusionTags)
        {
            HybridValidation.Id(id, "id");
            if (metabolism < -100 || metabolism > 100) throw new ArgumentOutOfRangeException("metabolism");
            Id = id;
            Metabolism = metabolism;
            ExclusionTags = HybridValidation.Ids(exclusionTags, "exclusionTags", false).AsReadOnly();
        }
    }

    public sealed class HybridParent
    {
        public string Culture { get; private set; }
        public int InheritanceBasisPoints { get; private set; }
        public ReadOnlyCollection<string> GeneIds { get; private set; }

        public HybridParent(string culture, int inheritanceBasisPoints, IEnumerable<string> geneIds)
        {
            HybridValidation.Culture(culture);
            if (inheritanceBasisPoints < 0 || inheritanceBasisPoints > 10000) throw new ArgumentOutOfRangeException("inheritanceBasisPoints");
            Culture = culture;
            InheritanceBasisPoints = inheritanceBasisPoints;
            GeneIds = HybridValidation.Ids(geneIds, "geneIds", true).AsReadOnly();
        }
    }

    public sealed class HybridOffspringSnapshot
    {
        public ReadOnlyCollection<string> EnabledDlc { get; private set; }
        public ReadOnlyCollection<HybridGene> Genes { get; private set; }
        public HybridParent ParentA { get; private set; }
        public HybridParent ParentB { get; private set; }
        public int MinimumMetabolism { get; private set; }
        public int MaximumMetabolism { get; private set; }

        public HybridOffspringSnapshot(IEnumerable<string> enabledDlc, IEnumerable<HybridGene> genes,
            HybridParent parentA, HybridParent parentB, int minimumMetabolism, int maximumMetabolism)
        {
            List<string> dlc = HybridValidation.Ids(enabledDlc, "enabledDlc", true);
            foreach (string name in dlc)
                if (name != "Royalty" && name != "Ideology" && name != "Biotech" && name != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "enabledDlc");
            if (!dlc.Contains("Biotech")) throw new ArgumentException("Biotech is required.", "enabledDlc");
            if (genes == null) throw new ArgumentNullException("genes");
            if (parentA == null) throw new ArgumentNullException("parentA");
            if (parentB == null) throw new ArgumentNullException("parentB");
            if (parentA.Culture == parentB.Culture) throw new ArgumentException("Parents must have different cultures.");
            if (minimumMetabolism < -1600 || maximumMetabolism > 1600 || minimumMetabolism > maximumMetabolism)
                throw new ArgumentOutOfRangeException("minimumMetabolism");
            List<HybridGene> list = new List<HybridGene>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (HybridGene gene in genes)
            {
                if (gene == null) throw new ArgumentException("Null gene.", "genes");
                if (!ids.Add(gene.Id)) throw new ArgumentException("Duplicate gene.", "genes");
                list.Add(gene);
                if (list.Count > 16) throw new ArgumentException("At most 16 genes are supported.", "genes");
            }
            if (list.Count == 0) throw new ArgumentException("Genes are required.", "genes");
            HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in parentA.GeneIds) { if (!ids.Contains(id)) throw new ArgumentException("Unknown parent gene."); used.Add(id); }
            foreach (string id in parentB.GeneIds) { if (!ids.Contains(id)) throw new ArgumentException("Unknown parent gene."); used.Add(id); }
            if (used.Count != list.Count) throw new ArgumentException("Unused catalog gene.", "genes");
            list.Sort(delegate(HybridGene x, HybridGene y) { return StringComparer.Ordinal.Compare(x.Id, y.Id); });
            EnabledDlc = dlc.AsReadOnly(); Genes = list.AsReadOnly(); ParentA = parentA; ParentB = parentB;
            MinimumMetabolism = minimumMetabolism; MaximumMetabolism = maximumMetabolism;
        }
    }

    public sealed class HybridOffspringOutcome
    {
        public ReadOnlyCollection<string> GeneIds { get; private set; }
        public decimal Probability { get; private set; }
        public int Metabolism { get; private set; }
        public bool IsMetabolismBalanced { get; private set; }
        internal HybridOffspringOutcome(List<string> ids, decimal probability, int metabolism, bool balanced)
        { GeneIds = ids.AsReadOnly(); Probability = probability; Metabolism = metabolism; IsMetabolismBalanced = balanced; }
    }

    public sealed class HybridOffspringDistribution
    {
        public ReadOnlyCollection<HybridOffspringOutcome> Outcomes { get; private set; }
        public decimal BalancedProbability { get; private set; }
        internal HybridOffspringDistribution(List<HybridOffspringOutcome> outcomes, decimal balancedProbability)
        { Outcomes = outcomes.AsReadOnly(); BalancedProbability = balancedProbability; }
    }

    public static class GeneInheritanceAndHybridOffspringModel
    {
        // Decimal multiplication may round the last digits for large combinations.
        public static HybridOffspringDistribution Calculate(HybridOffspringSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            HashSet<string> a = new HashSet<string>(snapshot.ParentA.GeneIds, StringComparer.Ordinal);
            HashSet<string> b = new HashSet<string>(snapshot.ParentB.GeneIds, StringComparer.Ordinal);
            List<HybridGene> ordered = new List<HybridGene>(snapshot.Genes);
            ordered.Sort(delegate(HybridGene x, HybridGene y) {
                bool xs = a.Contains(x.Id) && b.Contains(x.Id), ys = a.Contains(y.Id) && b.Contains(y.Id);
                if (xs != ys) return xs ? -1 : 1;
                return StringComparer.Ordinal.Compare(x.Id, y.Id);
            });
            SortedDictionary<string, decimal> probabilities = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
            int count = ordered.Count;
            for (int mask = 0; mask < (1 << count); mask++)
            {
                decimal probability = 1m;
                HashSet<string> tags = new HashSet<string>(StringComparer.Ordinal);
                List<string> selected = new List<string>();
                for (int i = 0; i < count; i++)
                {
                    HybridGene gene = ordered[i];
                    bool inA = a.Contains(gene.Id), inB = b.Contains(gene.Id), chosen = (mask & (1 << i)) != 0;
                    decimal chance = inA && inB ? 1m : (inA ? snapshot.ParentA.InheritanceBasisPoints : snapshot.ParentB.InheritanceBasisPoints) / 10000m;
                    probability *= chosen ? chance : 1m - chance;
                    if (probability == 0m) break;
                    if (!chosen) continue;
                    bool collision = false;
                    foreach (string tag in gene.ExclusionTags) if (tags.Contains(tag)) { collision = true; break; }
                    if (collision) continue;
                    selected.Add(gene.Id);
                    foreach (string tag in gene.ExclusionTags) tags.Add(tag);
                }
                if (probability == 0m) continue;
                selected.Sort(StringComparer.Ordinal);
                string key = String.Join(",", selected.ToArray());
                decimal old;
                probabilities.TryGetValue(key, out old);
                probabilities[key] = old + probability;
            }
            Dictionary<string, HybridGene> catalog = new Dictionary<string, HybridGene>(StringComparer.Ordinal);
            foreach (HybridGene gene in snapshot.Genes) catalog.Add(gene.Id, gene);
            List<HybridOffspringOutcome> outcomes = new List<HybridOffspringOutcome>();
            decimal balancedTotal = 0m;
            foreach (KeyValuePair<string, decimal> item in probabilities)
            {
                List<string> ids = item.Key.Length == 0 ? new List<string>() : new List<string>(item.Key.Split(','));
                int metabolism = 0;
                foreach (string id in ids) metabolism += catalog[id].Metabolism;
                bool balanced = metabolism >= snapshot.MinimumMetabolism && metabolism <= snapshot.MaximumMetabolism;
                if (balanced) balancedTotal += item.Value;
                outcomes.Add(new HybridOffspringOutcome(ids, item.Value, metabolism, balanced));
            }
            return new HybridOffspringDistribution(outcomes, balancedTotal);
        }
    }

    internal static class HybridValidation
    {
        internal static void Id(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Invalid identifier.", parameter);
            foreach (char c in value)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid identifier.", parameter);
        }
        internal static List<string> Ids(IEnumerable<string> values, string parameter, bool requireNonempty)
        {
            if (values == null) throw new ArgumentNullException(parameter);
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in values)
            {
                Id(value, parameter);
                if (!seen.Add(value)) throw new ArgumentException("Duplicate identifier.", parameter);
                result.Add(value);
                if (result.Count > 256) throw new ArgumentException("Too many identifiers.", parameter);
            }
            if (requireNonempty && result.Count == 0) throw new ArgumentException("Empty collection.", parameter);
            result.Sort(StringComparer.Ordinal);
            return result;
        }
        internal static void Culture(string value)
        {
            if (value == null) throw new ArgumentNullException("culture");
            if (value != "Starmound" && value != "Irontree" && value != "Forge" && value != "Whitecrown" && value != "Tidering" && value != "Skymark")
                throw new ArgumentException("Unknown culture.", "culture");
        }
    }

    // The digest is SHA-256 of the canonical UTF-8 payload, excluding the digest
    // envelope itself. It detects accidental changes; it is not an authentication tag.
    public static class HybridOffspringXml
    {
        private static string Payload(HybridOffspringSnapshot s)
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("hybrid"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("min", XmlConvert.ToString(s.MinimumMetabolism));
                w.WriteAttributeString("max", XmlConvert.ToString(s.MaximumMetabolism));
                w.WriteStartElement("dlc"); foreach (string d in s.EnabledDlc) w.WriteElementString("item", d); w.WriteEndElement();
                w.WriteStartElement("genes");
                foreach (HybridGene g in s.Genes)
                {
                    w.WriteStartElement("gene"); w.WriteAttributeString("id", g.Id); w.WriteAttributeString("metabolism", XmlConvert.ToString(g.Metabolism));
                    foreach (string tag in g.ExclusionTags) w.WriteElementString("tag", tag);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                WriteParent(w, "parentA", s.ParentA); WriteParent(w, "parentB", s.ParentB);
                w.WriteEndElement();
            }
            return text.ToString();
        }
        private static void WriteParent(XmlWriter w, string name, HybridParent p)
        {
            w.WriteStartElement(name); w.WriteAttributeString("culture", p.Culture);
            w.WriteAttributeString("basisPoints", XmlConvert.ToString(p.InheritanceBasisPoints));
            foreach (string id in p.GeneIds) w.WriteElementString("gene", id);
            w.WriteEndElement();
        }
        public static string Digest(HybridOffspringSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(snapshot)))).Replace("-", "").ToLowerInvariant();
        }
        public static string Serialize(HybridOffspringSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return "<hybridSnapshot sha256=\"" + Digest(snapshot) + "\">" + Payload(snapshot) + "</hybridSnapshot>";
        }
        public static HybridOffspringSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 1000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "hybridSnapshot" || root.ChildNodes.Count != 1 || root.FirstChild.NodeType != XmlNodeType.Element)
                throw new FormatException("Invalid snapshot envelope.");
            XmlElement payload = (XmlElement)root.FirstChild;
            if (payload.Name != "hybrid" || payload.GetAttribute("version") != "1" || payload.ChildNodes.Count != 4)
                throw new FormatException("Invalid snapshot payload.");
            XmlElement dlc = Element(payload, 0, "dlc"), genes = Element(payload, 1, "genes");
            List<string> dlcNames = Children(dlc, "item");
            List<HybridGene> definitions = new List<HybridGene>();
            foreach (XmlNode node in genes.ChildNodes)
            {
                XmlElement gene = node as XmlElement;
                if (gene == null || gene.Name != "gene") throw new FormatException("Invalid gene.");
                definitions.Add(new HybridGene(gene.GetAttribute("id"), XmlConvert.ToInt32(gene.GetAttribute("metabolism")), Children(gene, "tag")));
            }
            HybridParent a = ReadParent(Element(payload, 2, "parentA")), b = ReadParent(Element(payload, 3, "parentB"));
            HybridOffspringSnapshot snapshot = new HybridOffspringSnapshot(dlcNames, definitions, a, b,
                XmlConvert.ToInt32(payload.GetAttribute("min")), XmlConvert.ToInt32(payload.GetAttribute("max")));
            // Reject unknown fields, duplicate attributes, alternate spellings and digest changes.
            if (!String.Equals(xml, Serialize(snapshot), StringComparison.Ordinal)) throw new FormatException("Noncanonical or altered snapshot.");
            return snapshot;
        }
        private static XmlElement Element(XmlElement parent, int index, string name)
        {
            XmlElement element = parent.ChildNodes[index] as XmlElement;
            if (element == null || element.Name != name) throw new FormatException("Invalid element.");
            return element;
        }
        private static List<string> Children(XmlElement parent, string name)
        {
            List<string> result = new List<string>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != name) throw new FormatException("Invalid child.");
                result.Add(element.InnerText);
            }
            return result;
        }
        private static HybridParent ReadParent(XmlElement element)
        {
            return new HybridParent(element.GetAttribute("culture"), XmlConvert.ToInt32(element.GetAttribute("basisPoints")), Children(element, "gene"));
        }
    }
}
