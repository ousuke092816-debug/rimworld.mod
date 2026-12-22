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
    // Scores and metabolic costs are caller-supplied; no game definitions are assumed.
    public sealed class XenotypeMetabolismGene
    {
        public string Id { get; private set; }
        public string Dlc { get; private set; }
        public int Metabolism { get; private set; }
        public int Utility { get; private set; }
        public bool Required { get; private set; }

        public XenotypeMetabolismGene(string id, string dlc, int metabolism, int utility, bool required)
        {
            if (String.IsNullOrEmpty(id) || id.Trim() != id || id.Length > 128) throw new ArgumentException("Invalid gene id.", "id");
            XmlConvert.VerifyXmlChars(id);
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
            if (metabolism < -100 || metabolism > 100) throw new ArgumentOutOfRangeException("metabolism");
            if (utility < 0 || utility > 1000000) throw new ArgumentOutOfRangeException("utility");
            Id = id; Dlc = dlc; Metabolism = metabolism; Utility = utility; Required = required;
        }
    }

    public sealed class XenotypeMetabolismBalanceBudgetModel
    {
        private readonly ReadOnlyCollection<XenotypeMetabolismGene> genes;
        public string XenotypeId { get; private set; }
        public ReadOnlyCollection<XenotypeMetabolismGene> Genes { get { return genes; } }

        public XenotypeMetabolismBalanceBudgetModel(string xenotypeId, IEnumerable<XenotypeMetabolismGene> source)
        {
            if (String.IsNullOrEmpty(xenotypeId) || xenotypeId.Trim() != xenotypeId || xenotypeId.Length > 128) throw new ArgumentException("Invalid xenotype id.", "xenotypeId");
            XmlConvert.VerifyXmlChars(xenotypeId);
            if (source == null) throw new ArgumentNullException("source");
            List<XenotypeMetabolismGene> items = new List<XenotypeMetabolismGene>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (XenotypeMetabolismGene gene in source)
            {
                if (gene == null) throw new ArgumentException("Null gene.", "source");
                if (!ids.Add(gene.Id)) throw new ArgumentException("Duplicate gene id.", "source");
                items.Add(gene);
                if (items.Count > 64) throw new ArgumentException("Too many genes.", "source");
            }
            if (items.Count == 0) throw new ArgumentException("At least one gene is required.", "source");
            items.Sort(delegate(XenotypeMetabolismGene a, XenotypeMetabolismGene b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            XenotypeId = xenotypeId; genes = items.AsReadOnly();
        }

        public int TotalMetabolism { get { int total = 0; foreach (XenotypeMetabolismGene g in genes) total += g.Metabolism; return total; } }
        public bool IsBalanced { get { return TotalMetabolism >= -2 && TotalMetabolism <= 0; } }

        private sealed class Choice
        {
            public int Utility;
            public List<XenotypeMetabolismGene> Genes;
        }

        // Maximize utility, then minimize gene count, then choose the ordinally first id list.
        private static bool Better(Choice a, Choice b)
        {
            if (b == null || a.Utility != b.Utility) return b == null || a.Utility > b.Utility;
            if (a.Genes.Count != b.Genes.Count) return a.Genes.Count < b.Genes.Count;
            for (int i = 0; i < a.Genes.Count; i++)
            {
                int c = StringComparer.Ordinal.Compare(a.Genes[i].Id, b.Genes[i].Id);
                if (c != 0) return c < 0;
            }
            return false;
        }

        // Returns null if no nonempty valid selection exists.
        public XenotypeMetabolismBalanceBudgetModel Optimize()
        {
            Dictionary<int, Choice> states = new Dictionary<int, Choice>();
            states.Add(1, new Choice { Utility = 0, Genes = new List<XenotypeMetabolismGene>() });
            foreach (XenotypeMetabolismGene gene in genes)
            {
                Dictionary<int, Choice> next = new Dictionary<int, Choice>();
                foreach (KeyValuePair<int, Choice> entry in states)
                {
                    int sum = entry.Key / 2;
                    if (!gene.Required) Store(next, sum, entry.Value);
                    List<XenotypeMetabolismGene> selected = new List<XenotypeMetabolismGene>(entry.Value.Genes);
                    selected.Add(gene);
                    Store(next, sum + gene.Metabolism, new Choice { Utility = entry.Value.Utility + gene.Utility, Genes = selected });
                }
                states = next;
            }
            Choice best = null;
            foreach (KeyValuePair<int, Choice> entry in states)
                if (entry.Key / 2 >= -2 && entry.Key / 2 <= 0 && entry.Value.Genes.Count > 0 && Better(entry.Value, best)) best = entry.Value;
            if (best == null) return null;
            return new XenotypeMetabolismBalanceBudgetModel(XenotypeId, best.Genes);
        }

        private static void Store(Dictionary<int, Choice> states, int sum, Choice choice)
        {
            // Keep the empty state separately from nonempty states at sum zero.
            int key = sum * 2 + (choice.Genes.Count == 0 ? 1 : 0);
            Choice previous;
            if (!states.TryGetValue(key, out previous) || Better(choice, previous)) states[key] = choice;
        }

        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("budget"); writer.WriteAttributeString("version", "1"); writer.WriteAttributeString("xenotype", XenotypeId);
                foreach (XenotypeMetabolismGene g in genes)
                {
                    writer.WriteStartElement("gene"); writer.WriteAttributeString("id", g.Id); writer.WriteAttributeString("dlc", g.Dlc);
                    writer.WriteAttributeString("metabolism", g.Metabolism.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("utility", g.Utility.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("required", g.Required ? "true" : "false"); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }

        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string ToXml()
        {
            return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }

        public static XenotypeMetabolismBalanceBudgetModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            foreach (XmlNode node in doc.ChildNodes)
                if (node != root && node.NodeType != XmlNodeType.XmlDeclaration) throw new FormatException("Unexpected document content.");
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement budget = root.FirstChild as XmlElement;
            if (budget == null || budget.Name != "budget" || budget.Attributes.Count != 2 || budget.GetAttribute("version") != "1" || !budget.HasAttribute("xenotype")) throw new FormatException("Invalid budget.");
            List<XenotypeMetabolismGene> entries = new List<XenotypeMetabolismGene>();
            foreach (XmlNode node in budget.ChildNodes)
            {
                XmlElement g = node as XmlElement;
                if (g == null || g.Name != "gene" || g.Attributes.Count != 5 || !g.HasAttribute("id") || !g.HasAttribute("dlc") || !g.HasAttribute("metabolism") || !g.HasAttribute("utility") || !g.HasAttribute("required") || g.HasChildNodes) throw new FormatException("Invalid gene.");
                string required = g.GetAttribute("required");
                if (required != "true" && required != "false") throw new FormatException("Invalid required flag.");
                entries.Add(new XenotypeMetabolismGene(g.GetAttribute("id"), g.GetAttribute("dlc"), Int32.Parse(g.GetAttribute("metabolism"), CultureInfo.InvariantCulture), Int32.Parse(g.GetAttribute("utility"), CultureInfo.InvariantCulture), required == "true"));
            }
            XenotypeMetabolismBalanceBudgetModel model = new XenotypeMetabolismBalanceBudgetModel(budget.GetAttribute("xenotype"), entries);
            if (root.GetAttribute("digest") != model.Digest()) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
