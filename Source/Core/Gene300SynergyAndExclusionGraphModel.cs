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
    // Data-driven model: no claim is made that the shipped presets already converge.
    public sealed class Gene300Gene
    {
        public string Id { get; private set; }
        public int Metabolism { get; private set; }
        public string Dlc { get; private set; }
        public Gene300Gene(string id, int metabolism, string dlc)
        {
            Gene300SynergyAndExclusionGraphModel.CheckId(id);
            if (metabolism < -100 || metabolism > 100) throw new ArgumentOutOfRangeException("metabolism");
            Gene300SynergyAndExclusionGraphModel.CheckDlc(dlc);
            Id = id; Metabolism = metabolism; Dlc = dlc;
        }
    }

    public sealed class Gene300Pair
    {
        public string First { get; private set; }
        public string Second { get; private set; }
        public int Synergy { get; private set; }
        public bool Excluded { get; private set; }
        public Gene300Pair(string first, string second, bool excluded, int synergy)
        {
            Gene300SynergyAndExclusionGraphModel.CheckId(first);
            Gene300SynergyAndExclusionGraphModel.CheckId(second);
            if (StringComparer.Ordinal.Equals(first, second)) throw new ArgumentException("A pair must contain distinct genes.");
            if (synergy < -100 || synergy > 100) throw new ArgumentOutOfRangeException("synergy");
            if (excluded && synergy != 0) throw new ArgumentException("Excluded genes cannot have synergy.");
            if (!excluded && synergy == 0) throw new ArgumentException("A pair must describe an exclusion or synergy.");
            if (StringComparer.Ordinal.Compare(first, second) > 0) { string t = first; first = second; second = t; }
            First = first; Second = second; Excluded = excluded; Synergy = synergy;
        }
    }

    public sealed class Gene300Xenotype
    {
        private readonly ReadOnlyCollection<string> genes;
        public string Id { get; private set; }
        public ReadOnlyCollection<string> Genes { get { return genes; } }
        public Gene300Xenotype(string id, IEnumerable<string> geneIds)
        {
            Gene300SynergyAndExclusionGraphModel.CheckId(id);
            if (geneIds == null) throw new ArgumentNullException("geneIds");
            List<string> copy = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string gene in geneIds) { Gene300SynergyAndExclusionGraphModel.CheckId(gene); if (!seen.Add(gene)) throw new ArgumentException("Duplicate gene."); copy.Add(gene); }
            if (copy.Count == 0) throw new ArgumentException("A xenotype requires genes.");
            copy.Sort(StringComparer.Ordinal); genes = copy.AsReadOnly(); Id = id;
        }
    }

    public sealed class Gene300SynergyAndExclusionGraphModel
    {
        private readonly ReadOnlyCollection<Gene300Gene> genes;
        private readonly ReadOnlyCollection<Gene300Pair> pairs;
        private readonly ReadOnlyCollection<Gene300Xenotype> xenotypes;
        public ReadOnlyCollection<Gene300Gene> Genes { get { return genes; } }
        public ReadOnlyCollection<Gene300Pair> Pairs { get { return pairs; } }
        public ReadOnlyCollection<Gene300Xenotype> Xenotypes { get { return xenotypes; } }
        internal static void CheckId(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Trim() != value) throw new ArgumentException("An identifier must be nonempty and trimmed.");
            foreach (char c in value) if (Char.IsControl(c) || Char.IsWhiteSpace(c)) throw new ArgumentException("Invalid identifier.");
            XmlConvert.VerifyXmlChars(value);
        }
        internal static void CheckDlc(string dlc)
        {
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
        }
        public Gene300SynergyAndExclusionGraphModel(IEnumerable<Gene300Gene> geneInput, IEnumerable<Gene300Pair> pairInput, IEnumerable<Gene300Xenotype> xenotypeInput)
        {
            if (geneInput == null || pairInput == null || xenotypeInput == null) throw new ArgumentNullException("input");
            List<Gene300Gene> g = new List<Gene300Gene>(); Dictionary<string, Gene300Gene> byId = new Dictionary<string, Gene300Gene>(StringComparer.Ordinal);
            foreach (Gene300Gene item in geneInput) { if (item == null || byId.ContainsKey(item.Id)) throw new ArgumentException("Null or duplicate gene."); byId.Add(item.Id, item); g.Add(item); }
            if (g.Count != 300) throw new ArgumentException("Exactly 300 genes are required.");
            List<Gene300Pair> p = new List<Gene300Pair>(); HashSet<string> pairKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (Gene300Pair item in pairInput) { if (item == null || !byId.ContainsKey(item.First) || !byId.ContainsKey(item.Second)) throw new ArgumentException("Invalid pair."); if (!pairKeys.Add(item.First.Length.ToString(CultureInfo.InvariantCulture) + ":" + item.First + item.Second)) throw new ArgumentException("Duplicate pair."); p.Add(item); }
            List<Gene300Xenotype> x = new List<Gene300Xenotype>(); HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Gene300Xenotype item in xenotypeInput)
            {
                if (item == null || !ids.Add(item.Id)) throw new ArgumentException("Null or duplicate xenotype.");
                HashSet<string> selected = new HashSet<string>(item.Genes, StringComparer.Ordinal);
                foreach (string id in selected) if (!byId.ContainsKey(id)) throw new ArgumentException("Unknown gene.");
                foreach (Gene300Pair pair in p) if (pair.Excluded && selected.Contains(pair.First) && selected.Contains(pair.Second)) throw new ArgumentException("Xenotype contains an excluded pair.");
                x.Add(item);
            }
            if (x.Count != 16) throw new ArgumentException("Exactly 16 xenotypes are required.");
            g.Sort(delegate(Gene300Gene a, Gene300Gene b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            p.Sort(delegate(Gene300Pair a, Gene300Pair b) { int n = StringComparer.Ordinal.Compare(a.First, b.First); return n != 0 ? n : StringComparer.Ordinal.Compare(a.Second, b.Second); });
            x.Sort(delegate(Gene300Xenotype a, Gene300Xenotype b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            genes = g.AsReadOnly(); pairs = p.AsReadOnly(); xenotypes = x.AsReadOnly();
        }
        public int Metabolism(string xenotypeId)
        {
            CheckId(xenotypeId);
            foreach (Gene300Xenotype x in xenotypes) if (x.Id == xenotypeId) { int sum = 0; foreach (Gene300Gene g in genes) if (x.Genes.Contains(g.Id)) sum += g.Metabolism; return sum; }
            throw new ArgumentException("Unknown xenotype.", "xenotypeId");
        }
        // Minimum additive adjustment to reach [-2, 0], not a mutation of gene data.
        public int ConvergenceAdjustment(string xenotypeId) { int n = Metabolism(xenotypeId); return n < -2 ? -2 - n : n > 0 ? -n : 0; }
        public int SynergyFor(string first, string second)
        {
            CheckId(first); CheckId(second);
            bool a = false, b = false; foreach (Gene300Gene g in genes) { if (g.Id == first) a = true; if (g.Id == second) b = true; }
            if (!a || !b || first == second) throw new ArgumentException("Unknown or repeated gene.");
            foreach (Gene300Pair p in pairs) if ((p.First == first && p.Second == second) || (p.First == second && p.Second == first)) return p.Synergy;
            return 0;
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("GeneGraph"); w.WriteAttributeString("version", "1");
                foreach (Gene300Gene g in genes) { w.WriteStartElement("Gene"); w.WriteAttributeString("id", g.Id); w.WriteAttributeString("metabolism", g.Metabolism.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("dlc", g.Dlc); w.WriteEndElement(); }
                foreach (Gene300Pair p in pairs) { w.WriteStartElement("Pair"); w.WriteAttributeString("first", p.First); w.WriteAttributeString("second", p.Second); w.WriteAttributeString("excluded", p.Excluded ? "true" : "false"); w.WriteAttributeString("synergy", p.Synergy.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                foreach (Gene300Xenotype x in xenotypes) { w.WriteStartElement("Xenotype"); w.WriteAttributeString("id", x.Id); foreach (string id in x.Genes) { w.WriteStartElement("Ref"); w.WriteAttributeString("id", id); w.WriteEndElement(); } w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest() { using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte v in hash) b.Append(v.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); } }
        public string ToXml() { return "<Snapshot digest=\"" + Digest() + "\">" + Payload() + "</Snapshot>"; }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static int Number(string value) { int n; if (!Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid number."); return n; }
        private static IEnumerable<XmlElement> Children(XmlElement parent)
        {
            foreach (XmlNode node in parent.ChildNodes) { XmlElement e = node as XmlElement; if (e == null) { if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue; throw new FormatException("Unexpected XML node."); } yield return e; }
        }
        public static Gene300SynergyAndExclusionGraphModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "Snapshot") throw new FormatException("Invalid root."); Attributes(root, "digest");
            XmlElement graph = null; foreach (XmlElement e in Children(root)) { if (graph != null || e.Name != "GeneGraph") throw new FormatException("Invalid graph."); graph = e; }
            if (graph == null) throw new FormatException("Missing graph."); Attributes(graph, "version"); if (graph.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<Gene300Gene> g = new List<Gene300Gene>(); List<Gene300Pair> p = new List<Gene300Pair>(); List<Gene300Xenotype> x = new List<Gene300Xenotype>();
            foreach (XmlElement e in Children(graph))
            {
                if (e.Name == "Gene") { Attributes(e, "id", "metabolism", "dlc"); foreach (XmlElement unused in Children(e)) throw new FormatException("Unexpected child."); g.Add(new Gene300Gene(e.GetAttribute("id"), Number(e.GetAttribute("metabolism")), e.GetAttribute("dlc"))); }
                else if (e.Name == "Pair") { Attributes(e, "first", "second", "excluded", "synergy"); foreach (XmlElement unused in Children(e)) throw new FormatException("Unexpected child."); string flag = e.GetAttribute("excluded"); if (flag != "true" && flag != "false") throw new FormatException("Invalid boolean."); p.Add(new Gene300Pair(e.GetAttribute("first"), e.GetAttribute("second"), flag == "true", Number(e.GetAttribute("synergy")))); }
                else if (e.Name == "Xenotype") { Attributes(e, "id"); List<string> refs = new List<string>(); foreach (XmlElement child in Children(e)) { if (child.Name != "Ref") throw new FormatException("Invalid reference."); Attributes(child, "id"); foreach (XmlElement unused in Children(child)) throw new FormatException("Unexpected child."); refs.Add(child.GetAttribute("id")); } x.Add(new Gene300Xenotype(e.GetAttribute("id"), refs)); }
                else throw new FormatException("Unexpected element.");
            }
            Gene300SynergyAndExclusionGraphModel result = new Gene300SynergyAndExclusionGraphModel(g, p, x);
            if (!String.Equals(root.GetAttribute("digest"), result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch."); return result;
        }
    }
}
