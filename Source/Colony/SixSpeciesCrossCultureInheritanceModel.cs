using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    // Detached model policy: selected heritable genes pass to the next generation.
    // The caller chooses genes; this model does not simulate biological probabilities.
    public sealed class CrossCultureGene
    {
        public string Id { get; private set; }
        public int Metabolism { get; private set; }
        public bool Heritable { get; private set; }
        public CrossCultureGene(string id, int metabolism, bool heritable)
        {
            SixSpeciesCrossCultureInheritanceModel.CheckId(id);
            if (metabolism < -100 || metabolism > 100) throw new ArgumentOutOfRangeException("metabolism");
            Id = id; Metabolism = metabolism; Heritable = heritable;
        }
    }

    public sealed class SixSpeciesCrossCultureInheritanceModel
    {
        private readonly ReadOnlyCollection<string> species;
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<CrossCultureGene> genes;
        public int Generation { get; private set; }
        public int Metabolism { get; private set; }
        public IList<string> Species { get { return species; } }
        public IList<string> Dlcs { get { return dlcs; } }
        public IList<CrossCultureGene> Genes { get { return genes; } }

        internal static void CheckId(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Length > 64) throw new ArgumentException("Invalid identifier.");
            foreach (char c in value)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid identifier.");
        }
        private static bool IsSpecies(string s)
        { return s == "Starmound" || s == "Irontree" || s == "Forge" || s == "Whitecrown" || s == "Tidering" || s == "Skymark"; }
        private static bool IsDlc(string s)
        { return s == "Royalty" || s == "Ideology" || s == "Biotech" || s == "Odyssey"; }
        public SixSpeciesCrossCultureInheritanceModel(int generation, IEnumerable<string> species, IEnumerable<string> dlcs, IEnumerable<CrossCultureGene> genes)
        {
            if (generation < 0 || generation == Int32.MaxValue) throw new ArgumentOutOfRangeException("generation");
            if (species == null || dlcs == null || genes == null) throw new ArgumentNullException("collections");
            SortedSet<string> ss = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string s in species) { if (!IsSpecies(s) || !ss.Add(s)) throw new ArgumentException("Invalid or duplicate species."); }
            if (ss.Count == 0) throw new ArgumentException("At least one species is required.");
            SortedSet<string> ds = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs) { if (!IsDlc(d) || !ds.Add(d)) throw new ArgumentException("Invalid or duplicate DLC."); }
            SortedDictionary<string, CrossCultureGene> gs = new SortedDictionary<string, CrossCultureGene>(StringComparer.Ordinal);
            int total = 0;
            foreach (CrossCultureGene g in genes)
            {
                if (g == null || gs.ContainsKey(g.Id)) throw new ArgumentException("Invalid or duplicate gene.");
                gs.Add(g.Id, g); total = checked(total + g.Metabolism);
                if (gs.Count > 1024) throw new ArgumentException("Too many genes.");
            }
            if (gs.Count == 0) throw new ArgumentException("At least one gene is required.");
            if (total < -2 || total > 0) throw new ArgumentOutOfRangeException("genes", "Metabolism must be between -2 and 0.");
            Generation = generation; Metabolism = total;
            this.species = new List<string>(ss).AsReadOnly(); this.dlcs = new List<string>(ds).AsReadOnly();
            this.genes = new List<CrossCultureGene>(gs.Values).AsReadOnly();
        }
        public static SixSpeciesCrossCultureInheritanceModel Inherit(SixSpeciesCrossCultureInheritanceModel first, SixSpeciesCrossCultureInheritanceModel second, IEnumerable<string> selectedGeneIds)
        {
            if (first == null || second == null || selectedGeneIds == null) throw new ArgumentNullException("parents or selection");
            SortedDictionary<string, CrossCultureGene> available = new SortedDictionary<string, CrossCultureGene>(StringComparer.Ordinal);
            foreach (SixSpeciesCrossCultureInheritanceModel parent in new SixSpeciesCrossCultureInheritanceModel[] { first, second })
                foreach (CrossCultureGene g in parent.Genes)
                {
                    CrossCultureGene existing;
                    if (available.TryGetValue(g.Id, out existing))
                    { if (existing.Metabolism != g.Metabolism || existing.Heritable != g.Heritable) throw new ArgumentException("Conflicting gene definitions."); }
                    else available.Add(g.Id, g);
                }
            List<CrossCultureGene> inherited = new List<CrossCultureGene>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in selectedGeneIds)
            {
                CheckId(id); CrossCultureGene gene;
                if (!seen.Add(id) || !available.TryGetValue(id, out gene) || !gene.Heritable) throw new ArgumentException("Invalid inherited gene selection.");
                inherited.Add(gene);
            }
            SortedSet<string> ancestry = new SortedSet<string>(first.Species, StringComparer.Ordinal); ancestry.UnionWith(second.Species);
            SortedSet<string> enabled = new SortedSet<string>(first.Dlcs, StringComparer.Ordinal); enabled.UnionWith(second.Dlcs);
            return new SixSpeciesCrossCultureInheritanceModel(checked(Math.Max(first.Generation, second.Generation) + 1), ancestry, enabled, inherited);
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("inheritance"); w.WriteAttributeString("generation", Generation.ToString(CultureInfo.InvariantCulture));
                foreach (string s in species) { w.WriteStartElement("species"); w.WriteAttributeString("id", s); w.WriteEndElement(); }
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("id", d); w.WriteEndElement(); }
                foreach (CrossCultureGene g in genes) { w.WriteStartElement("gene"); w.WriteAttributeString("id", g.Id); w.WriteAttributeString("metabolism", g.Metabolism.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("heritable", g.Heritable ? "true" : "false"); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 hash = SHA256.Create())
            { byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string ToXml()
        { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        public static SixSpeciesCrossCultureInheritanceModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml) || xml.Length > 1048576) throw new ArgumentException("Invalid XML.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1048576;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement data = (XmlElement)root.FirstChild;
            if (data.Name != "inheritance") throw new FormatException("Invalid payload.");
            int generation = Int32.Parse(data.GetAttribute("generation"), NumberStyles.None, CultureInfo.InvariantCulture);
            List<string> species = new List<string>(); List<string> dlcs = new List<string>(); List<CrossCultureGene> genes = new List<CrossCultureGene>();
            foreach (XmlNode node in data.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Invalid entry.");
                if (e.Name == "species") species.Add(e.GetAttribute("id"));
                else if (e.Name == "dlc") dlcs.Add(e.GetAttribute("id"));
                else if (e.Name == "gene")
                {
                    string h = e.GetAttribute("heritable"); if (h != "true" && h != "false") throw new FormatException("Invalid inheritance flag.");
                    genes.Add(new CrossCultureGene(e.GetAttribute("id"), Int32.Parse(e.GetAttribute("metabolism"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture), h == "true"));
                }
                else throw new FormatException("Unknown entry.");
            }
            SixSpeciesCrossCultureInheritanceModel result = new SixSpeciesCrossCultureInheritanceModel(generation, species, dlcs, genes);
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or invalid digest.");
            return result;
        }
    }
}
