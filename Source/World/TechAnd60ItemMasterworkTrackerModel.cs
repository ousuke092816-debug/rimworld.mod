using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // The caller supplies the catalogue: IDs are unique across all three kinds.
    public sealed class TechAnd60ItemMasterworkEntry
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public string Kind { get; private set; }
        public bool Collected { get; private set; }
        public TechAnd60ItemMasterworkEntry(string id, string culture, string kind, bool collected)
        {
            TechAnd60ItemMasterworkTrackerModel.CheckText(id, "id");
            TechAnd60ItemMasterworkTrackerModel.CheckCulture(culture);
            if (kind != "tech" && kind != "item" && kind != "masterwork") throw new ArgumentException("Invalid kind.", "kind");
            Id = id; Culture = culture; Kind = kind; Collected = collected;
        }
    }

    public sealed class TechAnd60ItemMasterworkProgress
    {
        public string Culture { get; private set; }
        public int TechCount { get; private set; }
        public int ItemCount { get; private set; }
        public int MasterworkCount { get; private set; }
        public double ItemRatio { get { return ItemCount / 10.0; } }
        public double OverallRatio { get { return (TechCount + ItemCount + MasterworkCount) / 12.0; } }
        internal TechAnd60ItemMasterworkProgress(string culture, int tech, int item, int masterwork)
        { Culture = culture; TechCount = tech; ItemCount = item; MasterworkCount = masterwork; }
    }

    public sealed class TechAnd60ItemMasterworkTrackerModel
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private readonly ReadOnlyCollection<TechAnd60ItemMasterworkEntry> entries;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<TechAnd60ItemMasterworkEntry> Entries { get { return entries; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public int CollectedCount { get { int n = 0; foreach (TechAnd60ItemMasterworkEntry e in entries) if (e.Collected) n++; return n; } }
        public double CollectionRatio { get { return CollectedCount / 72.0; } }
        public double ItemCollectionRatio { get { int n = 0; foreach (TechAnd60ItemMasterworkEntry e in entries) if (e.Kind == "item" && e.Collected) n++; return n / 60.0; } }

        internal static void CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value != value.Trim()) throw new ArgumentException("Empty or untrimmed value.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        internal static void CheckCulture(string culture)
        {
            CheckText(culture, "culture");
            foreach (string c in Cultures) if (culture == c) return;
            throw new ArgumentException("Invalid culture.", "culture");
        }
        private static void CheckDlc(string dlc)
        {
            CheckText(dlc, "dlc");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Invalid DLC.", "dlc");
        }
        public TechAnd60ItemMasterworkTrackerModel(IEnumerable<TechAnd60ItemMasterworkEntry> catalogue, IEnumerable<string> enabledDlcs)
        {
            if (catalogue == null) throw new ArgumentNullException("catalogue");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            List<string> ds = new List<string>();
            HashSet<string> seenDlc = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in enabledDlcs) { CheckDlc(d); if (!seenDlc.Add(d)) throw new ArgumentException("Duplicate DLC."); ds.Add(d); }
            ds.Sort(StringComparer.Ordinal); dlcs = ds.AsReadOnly();
            List<TechAnd60ItemMasterworkEntry> es = new List<TechAnd60ItemMasterworkEntry>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (TechAnd60ItemMasterworkEntry e in catalogue)
            {
                if (e == null) throw new ArgumentException("Null entry.");
                if (!ids.Add(e.Id)) throw new ArgumentException("Duplicate entry ID.");
                es.Add(e);
            }
            foreach (string culture in Cultures)
            {
                int t = 0, i = 0, m = 0;
                foreach (TechAnd60ItemMasterworkEntry e in es) if (e.Culture == culture) { if (e.Kind == "tech") t++; else if (e.Kind == "item") i++; else m++; }
                if (t != 1 || i != 10 || m != 1) throw new ArgumentException("Each culture requires one tech, ten items and one masterwork.");
            }
            es.Sort(delegate(TechAnd60ItemMasterworkEntry a, TechAnd60ItemMasterworkEntry b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            entries = es.AsReadOnly();
        }
        public TechAnd60ItemMasterworkProgress GetProgress(string culture)
        {
            CheckCulture(culture); int t = 0, i = 0, m = 0;
            foreach (TechAnd60ItemMasterworkEntry e in entries) if (e.Culture == culture && e.Collected) { if (e.Kind == "tech") t++; else if (e.Kind == "item") i++; else m++; }
            return new TechAnd60ItemMasterworkProgress(culture, t, i, m);
        }
        // Repeated collection is idempotent; unknown IDs are rejected.
        public TechAnd60ItemMasterworkTrackerModel WithCollected(string id, bool collected)
        {
            CheckText(id, "id"); bool found = false;
            List<TechAnd60ItemMasterworkEntry> copy = new List<TechAnd60ItemMasterworkEntry>();
            foreach (TechAnd60ItemMasterworkEntry e in entries)
            {
                if (e.Id == id) { found = true; copy.Add(new TechAnd60ItemMasterworkEntry(e.Id, e.Culture, e.Kind, collected)); }
                else copy.Add(e);
            }
            if (!found) throw new ArgumentException("Unknown entry ID.", "id");
            return new TechAnd60ItemMasterworkTrackerModel(copy, dlcs);
        }
        private string WriteXml(bool digest)
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(output, settings))
            {
                w.WriteStartElement("tracker"); w.WriteAttributeString("version", "1");
                if (digest) w.WriteAttributeString("sha256", Digest);
                w.WriteStartElement("dlcs"); foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("entries"); foreach (TechAnd60ItemMasterworkEntry e in entries) { w.WriteStartElement("entry"); w.WriteAttributeString("id", e.Id); w.WriteAttributeString("culture", e.Culture); w.WriteAttributeString("kind", e.Kind); w.WriteAttributeString("collected", e.Collected ? "true" : "false"); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return output.ToString();
        }
        public string Digest
        {
            get { using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(WriteXml(false))); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)); return b.ToString(); } }
        }
        public string ToXml() { return WriteXml(true); }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static List<XmlElement> Children(XmlElement parent, string name)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode n in parent.ChildNodes)
            {
                if (n.NodeType == XmlNodeType.Whitespace || n.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement e = n as XmlElement;
                if (e == null || e.Name != name || e.NamespaceURI.Length != 0) throw new FormatException("Unexpected XML content.");
                result.Add(e);
            }
            return result;
        }
        public static TechAnd60ItemMasterworkTrackerModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "tracker" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, "version", "sha256"); if (root.GetAttribute("version") != "1") throw new FormatException("Invalid version.");
            List<XmlElement> sections = new List<XmlElement>();
            foreach (XmlNode n in root.ChildNodes) { if (n.NodeType == XmlNodeType.Whitespace || n.NodeType == XmlNodeType.SignificantWhitespace) continue; XmlElement e = n as XmlElement; if (e == null || e.NamespaceURI.Length != 0) throw new FormatException("Invalid section."); sections.Add(e); }
            if (sections.Count != 2 || sections[0].Name != "dlcs" || sections[1].Name != "entries") throw new FormatException("Invalid sections.");
            Attributes(sections[0]); Attributes(sections[1]);
            List<string> ds = new List<string>(); foreach (XmlElement e in Children(sections[0], "dlc")) { Attributes(e, "name"); if (e.HasChildNodes) throw new FormatException("Invalid DLC content."); ds.Add(e.GetAttribute("name")); }
            List<TechAnd60ItemMasterworkEntry> es = new List<TechAnd60ItemMasterworkEntry>();
            foreach (XmlElement e in Children(sections[1], "entry")) { Attributes(e, "id", "culture", "kind", "collected"); if (e.HasChildNodes) throw new FormatException("Invalid entry content."); string value = e.GetAttribute("collected"); if (value != "true" && value != "false") throw new FormatException("Invalid collected value."); es.Add(new TechAnd60ItemMasterworkEntry(e.GetAttribute("id"), e.GetAttribute("culture"), e.GetAttribute("kind"), value == "true")); }
            TechAnd60ItemMasterworkTrackerModel model = new TechAnd60ItemMasterworkTrackerModel(es, ds);
            if (!String.Equals(root.GetAttribute("sha256"), model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
