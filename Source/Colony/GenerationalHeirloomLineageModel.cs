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
    public sealed class HeirloomHolder
    {
        public string Id { get; private set; }
        public int Generation { get; private set; }
        public HeirloomHolder(string id, int generation)
        {
            Id = GenerationalHeirloomLineageModel.RequireText(id, "id");
            if (generation < 1 || generation > 1000000) throw new ArgumentOutOfRangeException("generation");
            Generation = generation;
        }
    }

    public sealed class HeirloomInscription
    {
        public string Id { get; private set; }
        public int Strength { get; private set; }
        public HeirloomInscription(string id, int strength)
        {
            Id = GenerationalHeirloomLineageModel.RequireText(id, "id");
            if (strength < 1 || strength > 100) throw new ArgumentOutOfRangeException("strength");
            Strength = strength;
        }
    }

    // Resonance is a model policy, expressed in basis points, not a native game rule.
    public sealed class GenerationalHeirloomLineageModel
    {
        public string HeirloomId { get; private set; }
        public ReadOnlyCollection<HeirloomHolder> Holders { get; private set; }
        public ReadOnlyCollection<HeirloomInscription> Inscriptions { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get; private set; }

        internal static string RequireText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim() != value || value.Length > 256) throw new ArgumentException("Invalid text", name);
            XmlConvert.VerifyXmlChars(value);
            return value;
        }

        public GenerationalHeirloomLineageModel(string heirloomId, IEnumerable<HeirloomHolder> holders, IEnumerable<HeirloomInscription> inscriptions, IEnumerable<string> dlcs)
        {
            HeirloomId = RequireText(heirloomId, "heirloomId");
            if (holders == null) throw new ArgumentNullException("holders");
            if (inscriptions == null) throw new ArgumentNullException("inscriptions");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<HeirloomHolder> hs = new List<HeirloomHolder>();
            List<HeirloomInscription> ins = new List<HeirloomInscription>();
            List<string> ds = new List<string>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            int previous = 0;
            foreach (HeirloomHolder h in holders)
            {
                if (h == null || !ids.Add(h.Id) || h.Generation <= previous) throw new ArgumentException("Invalid holder history", "holders");
                previous = h.Generation; hs.Add(h);
            }
            if (hs.Count == 0) throw new ArgumentException("Holder history is empty", "holders");
            ids.Clear();
            foreach (HeirloomInscription i in inscriptions)
            {
                if (i == null || !ids.Add(i.Id)) throw new ArgumentException("Invalid inscription", "inscriptions");
                ins.Add(i);
            }
            ids.Clear();
            foreach (string d in dlcs)
            {
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC", "dlcs");
                if (!ids.Add(d)) throw new ArgumentException("Duplicate DLC", "dlcs");
                ds.Add(d);
            }
            ds.Sort(StringComparer.Ordinal);
            Holders = hs.AsReadOnly(); Inscriptions = ins.AsReadOnly(); Dlcs = ds.AsReadOnly();
        }

        public int ResonanceBonusBasisPoints()
        {
            long result = Math.Min(Holders.Count - 1, 100) * 100L;
            foreach (HeirloomInscription i in Inscriptions) result += i.Strength * 10L;
            return (int)Math.Min(result, 20000L);
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("lineage"); w.WriteAttributeString("id", HeirloomId);
                w.WriteStartElement("dlcs"); foreach (string d in Dlcs) { w.WriteElementString("dlc", d); } w.WriteEndElement();
                w.WriteStartElement("holders"); foreach (HeirloomHolder h in Holders) { w.WriteStartElement("holder"); w.WriteAttributeString("id", h.Id); w.WriteAttributeString("generation", h.Generation.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("inscriptions"); foreach (HeirloomInscription i in Inscriptions) { w.WriteStartElement("inscription"); w.WriteAttributeString("id", i.Id); w.WriteAttributeString("strength", i.Strength.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }

        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder(); foreach (byte v in hash) b.Append(v.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }

        public string ToXml() { return "<heirloom sha256=\"" + Digest() + "\">" + Payload() + "</heirloom>"; }

        private static void Shape(XmlElement e, string name, int attributes)
        {
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attributes) throw new FormatException("Unexpected XML structure");
        }
        private static string Attr(XmlElement e, string name)
        {
            if (!e.HasAttribute(name)) throw new FormatException("Missing attribute"); return e.GetAttribute(name);
        }
        private static int Number(string value)
        {
            int n; if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n.ToString(CultureInfo.InvariantCulture) != value) throw new FormatException("Invalid number"); return n;
        }
        public static GenerationalHeirloomLineageModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; Shape(root, "heirloom", 1); string digest = Attr(root, "sha256");
            if (root.ChildNodes.Count != 1) throw new FormatException("Invalid payload");
            XmlElement p = root.FirstChild as XmlElement; Shape(p, "lineage", 1); string id = Attr(p, "id");
            if (p.ChildNodes.Count != 3) throw new FormatException("Invalid sections");
            XmlElement ds = p.ChildNodes[0] as XmlElement; XmlElement hs = p.ChildNodes[1] as XmlElement; XmlElement ins = p.ChildNodes[2] as XmlElement;
            Shape(ds, "dlcs", 0); Shape(hs, "holders", 0); Shape(ins, "inscriptions", 0);
            List<string> dlcs = new List<string>(); List<HeirloomHolder> holders = new List<HeirloomHolder>(); List<HeirloomInscription> inscriptions = new List<HeirloomInscription>();
            foreach (XmlNode n in ds.ChildNodes) { XmlElement e = n as XmlElement; Shape(e, "dlc", 0); if (e.ChildNodes.Count != 1 || e.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid DLC"); dlcs.Add(e.InnerText); }
            foreach (XmlNode n in hs.ChildNodes) { XmlElement e = n as XmlElement; Shape(e, "holder", 2); if (e.HasChildNodes) throw new FormatException("Invalid holder"); holders.Add(new HeirloomHolder(Attr(e, "id"), Number(Attr(e, "generation")))); }
            foreach (XmlNode n in ins.ChildNodes) { XmlElement e = n as XmlElement; Shape(e, "inscription", 2); if (e.HasChildNodes) throw new FormatException("Invalid inscription"); inscriptions.Add(new HeirloomInscription(Attr(e, "id"), Number(Attr(e, "strength")))); }
            GenerationalHeirloomLineageModel model = new GenerationalHeirloomLineageModel(id, holders, inscriptions, dlcs);
            if (!String.Equals(digest, model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch");
            return model;
        }
    }
}
