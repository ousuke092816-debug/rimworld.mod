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
    // All prices and durations are caller-supplied planning assumptions, not game constants.
    public sealed class ExtractionCycleGene
    {
        public string Id { get; private set; }
        public decimal MarketValue { get; private set; }
        public ExtractionCycleGene(string id, decimal marketValue)
        {
            Id = ExtractionCycleValidation.Id(id, "id");
            if (marketValue < 0m) throw new ArgumentOutOfRangeException("marketValue");
            MarketValue = marketValue;
        }
    }

    public sealed class ExtractionCycleDonor
    {
        public string Id { get; private set; }
        public int NextAvailableDay { get; private set; }
        public ExtractionCycleDonor(string id, int nextAvailableDay)
        {
            Id = ExtractionCycleValidation.Id(id, "id");
            if (nextAvailableDay < 0) throw new ArgumentOutOfRangeException("nextAvailableDay");
            NextAvailableDay = nextAvailableDay;
        }
        public bool IsReady(int day)
        {
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            return day >= NextAvailableDay;
        }
        public int RemainingDays(int day)
        {
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            return day >= NextAvailableDay ? 0 : NextAvailableDay - day;
        }
    }

    public sealed class ExtractionCyclePack
    {
        public string Id { get; private set; }
        public ReadOnlyCollection<string> GeneIds { get; private set; }
        public ExtractionCyclePack(string id, IEnumerable<string> geneIds)
        {
            Id = ExtractionCycleValidation.Id(id, "id");
            if (geneIds == null) throw new ArgumentNullException("geneIds");
            List<string> items = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in geneIds)
            {
                string gene = ExtractionCycleValidation.Id(value, "geneIds");
                if (!seen.Add(gene)) throw new ArgumentException("Duplicate gene in pack.", "geneIds");
                items.Add(gene);
            }
            if (items.Count == 0 || items.Count > 300) throw new ArgumentException("A pack must contain between 1 and 300 genes.", "geneIds");
            items.Sort(StringComparer.Ordinal);
            GeneIds = items.AsReadOnly();
        }
    }

    internal static class ExtractionCycleValidation
    {
        internal static string Id(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Identifier must be nonempty and have no surrounding whitespace.", parameter);
            XmlConvert.VerifyXmlChars(value);
            return value;
        }
        internal static bool IsDlc(string value)
        {
            return value == "Royalty" || value == "Ideology" || value == "Biotech" || value == "Odyssey";
        }
    }

    // One stored pack occupies one bank slot; bank size and gene prices are explicit inputs.
    public sealed class GenePackExtractionAndRegrowthCycleModel
    {
        public ReadOnlyCollection<string> Dlcs { get; private set; }
        public ReadOnlyCollection<ExtractionCycleGene> Genes { get; private set; }
        public ReadOnlyCollection<ExtractionCycleDonor> Donors { get; private set; }
        public ReadOnlyCollection<ExtractionCyclePack> Packs { get; private set; }
        public int BankCapacity { get; private set; }
        public int FreeSlots { get { return BankCapacity - Packs.Count; } }

        public GenePackExtractionAndRegrowthCycleModel(IEnumerable<string> dlcs, IEnumerable<ExtractionCycleGene> genes,
            IEnumerable<ExtractionCycleDonor> donors, IEnumerable<ExtractionCyclePack> packs, int bankCapacity)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (genes == null) throw new ArgumentNullException("genes");
            if (donors == null) throw new ArgumentNullException("donors");
            if (packs == null) throw new ArgumentNullException("packs");
            if (bankCapacity < 0) throw new ArgumentOutOfRangeException("bankCapacity");
            List<string> d = new List<string>();
            HashSet<string> ds = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in dlcs)
            {
                string name = ExtractionCycleValidation.Id(item, "dlcs");
                if (!ExtractionCycleValidation.IsDlc(name) || !ds.Add(name)) throw new ArgumentException("Unsupported or duplicate DLC.", "dlcs");
                d.Add(name);
            }
            d.Sort(StringComparer.Ordinal);
            List<ExtractionCycleGene> g = new List<ExtractionCycleGene>();
            HashSet<string> gs = new HashSet<string>(StringComparer.Ordinal);
            foreach (ExtractionCycleGene item in genes)
            {
                if (item == null || !gs.Add(item.Id)) throw new ArgumentException("Null or duplicate gene.", "genes");
                g.Add(item);
            }
            if (g.Count == 0 || g.Count > 300) throw new ArgumentException("The catalog must contain 1 to 300 genes.", "genes");
            g.Sort(delegate(ExtractionCycleGene a, ExtractionCycleGene b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<ExtractionCycleDonor> n = new List<ExtractionCycleDonor>();
            HashSet<string> ns = new HashSet<string>(StringComparer.Ordinal);
            foreach (ExtractionCycleDonor item in donors)
            {
                if (item == null || !ns.Add(item.Id)) throw new ArgumentException("Null or duplicate donor.", "donors");
                n.Add(item);
            }
            n.Sort(delegate(ExtractionCycleDonor a, ExtractionCycleDonor b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<ExtractionCyclePack> p = new List<ExtractionCyclePack>();
            HashSet<string> ps = new HashSet<string>(StringComparer.Ordinal);
            foreach (ExtractionCyclePack item in packs)
            {
                if (item == null || !ps.Add(item.Id)) throw new ArgumentException("Null or duplicate pack.", "packs");
                foreach (string gene in item.GeneIds) if (!gs.Contains(gene)) throw new ArgumentException("Pack refers to an unknown gene.", "packs");
                p.Add(item);
            }
            if (p.Count > bankCapacity) throw new ArgumentException("Packs exceed bank capacity.", "packs");
            p.Sort(delegate(ExtractionCyclePack a, ExtractionCyclePack b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            Dlcs = d.AsReadOnly(); Genes = g.AsReadOnly(); Donors = n.AsReadOnly(); Packs = p.AsReadOnly(); BankCapacity = bankCapacity;
        }

        public decimal MarketValue(string packId)
        {
            ExtractionCycleValidation.Id(packId, "packId");
            ExtractionCyclePack pack = null;
            foreach (ExtractionCyclePack item in Packs) if (item.Id == packId) { pack = item; break; }
            if (pack == null) throw new ArgumentException("Unknown pack.", "packId");
            decimal total = 0m;
            foreach (string id in pack.GeneIds)
                foreach (ExtractionCycleGene gene in Genes) if (gene.Id == id) { total = checked(total + gene.MarketValue); break; }
            return total;
        }

        public GenePackExtractionAndRegrowthCycleModel Extract(string donorId, string packId, IEnumerable<string> geneIds, int day, int cooldownDays)
        {
            ExtractionCycleValidation.Id(donorId, "donorId");
            ExtractionCyclePack pack = new ExtractionCyclePack(packId, geneIds);
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (cooldownDays < 0) throw new ArgumentOutOfRangeException("cooldownDays");
            if (!Dlcs.Contains("Biotech")) throw new InvalidOperationException("Extraction requires Biotech.");
            if (FreeSlots == 0) throw new InvalidOperationException("Gene bank is full.");
            List<ExtractionCycleDonor> donors = new List<ExtractionCycleDonor>(Donors);
            int index = donors.FindIndex(delegate(ExtractionCycleDonor x) { return x.Id == donorId; });
            if (index < 0) throw new ArgumentException("Unknown donor.", "donorId");
            if (!donors[index].IsReady(day)) throw new InvalidOperationException("Donor is regrowing.");
            donors[index] = new ExtractionCycleDonor(donorId, checked(day + cooldownDays));
            List<ExtractionCyclePack> packs = new List<ExtractionCyclePack>(Packs); packs.Add(pack);
            return new GenePackExtractionAndRegrowthCycleModel(Dlcs, Genes, donors, packs, BankCapacity);
        }

        public string ToXml() { return WriteXml(true); }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(WriteXml(false)));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string WriteXml(bool includeDigest)
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("cycle"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("capacity", Number(BankCapacity));
                if (includeDigest) w.WriteAttributeString("sha256", Digest());
                w.WriteStartElement("dlcs"); foreach (string d in Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("genes"); foreach (ExtractionCycleGene g in Genes) { w.WriteStartElement("gene"); w.WriteAttributeString("id", g.Id); w.WriteAttributeString("value", g.MarketValue.ToString("0.############################", CultureInfo.InvariantCulture)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("donors"); foreach (ExtractionCycleDonor d in Donors) { w.WriteStartElement("donor"); w.WriteAttributeString("id", d.Id); w.WriteAttributeString("next", Number(d.NextAvailableDay)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("packs"); foreach (ExtractionCyclePack p in Packs) { w.WriteStartElement("pack"); w.WriteAttributeString("id", p.Id); foreach (string g in p.GeneIds) { w.WriteStartElement("gene"); w.WriteAttributeString("id", g); w.WriteEndElement(); } w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return text.ToString();
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected XML attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing XML attribute: " + name);
        }
        private static List<XmlElement> Children(XmlElement e, string expected)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in e.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null || child.Name != expected || child.NamespaceURI.Length != 0) throw new FormatException("Unexpected XML content in " + e.Name);
                result.Add(child);
            }
            return result;
        }
        private static void Empty(XmlElement e) { if (e.HasChildNodes) throw new FormatException("Unexpected XML content in " + e.Name); }
        private static int ParseInt(string s)
        {
            int value;
            if (!Int32.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value) || value < 0) throw new FormatException("Invalid nonnegative integer.");
            return value;
        }
        public static GenePackExtractionAndRegrowthCycleModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is empty.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.IgnoreWhitespace = true;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            foreach (XmlNode node in doc.ChildNodes) if (node != doc.DocumentElement && node.NodeType != XmlNodeType.XmlDeclaration) throw new FormatException("Unexpected document content.");
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "cycle" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, "version", "capacity", "sha256");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<XmlElement> sections = new List<XmlElement>();
            foreach (XmlNode node in root.ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.NamespaceURI.Length != 0) throw new FormatException("Invalid section."); sections.Add(e); }
            if (sections.Count != 4 || sections[0].Name != "dlcs" || sections[1].Name != "genes" || sections[2].Name != "donors" || sections[3].Name != "packs") throw new FormatException("Invalid sections.");
            foreach (XmlElement section in sections) Attributes(section);
            List<string> dlcs = new List<string>(); foreach (XmlElement e in Children(sections[0], "dlc")) { Attributes(e, "name"); Empty(e); dlcs.Add(e.GetAttribute("name")); }
            List<ExtractionCycleGene> genes = new List<ExtractionCycleGene>(); foreach (XmlElement e in Children(sections[1], "gene")) { Attributes(e, "id", "value"); Empty(e); decimal value; if (!Decimal.TryParse(e.GetAttribute("value"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid market value."); genes.Add(new ExtractionCycleGene(e.GetAttribute("id"), value)); }
            List<ExtractionCycleDonor> donors = new List<ExtractionCycleDonor>(); foreach (XmlElement e in Children(sections[2], "donor")) { Attributes(e, "id", "next"); Empty(e); donors.Add(new ExtractionCycleDonor(e.GetAttribute("id"), ParseInt(e.GetAttribute("next")))); }
            List<ExtractionCyclePack> packs = new List<ExtractionCyclePack>(); foreach (XmlElement e in Children(sections[3], "pack")) { Attributes(e, "id"); List<string> ids = new List<string>(); foreach (XmlElement g in Children(e, "gene")) { Attributes(g, "id"); Empty(g); ids.Add(g.GetAttribute("id")); } packs.Add(new ExtractionCyclePack(e.GetAttribute("id"), ids)); }
            GenePackExtractionAndRegrowthCycleModel result = new GenePackExtractionAndRegrowthCycleModel(dlcs, genes, donors, packs, ParseInt(root.GetAttribute("capacity")));
            if (!String.Equals(result.Digest(), root.GetAttribute("sha256"), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
