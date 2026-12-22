using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // Probabilities are independent: cargo is delivered only if it survives and hits.
    public sealed class EmergencyReliefAirDropPlannerModel
    {
        public sealed class Drop
        {
            public string Id { get; private set; }
            public string City { get; private set; }
            public string Transport { get; private set; }
            public int Cargo { get; private set; }
            public decimal Accuracy { get; private set; }
            public decimal LossRate { get; private set; }
            public decimal ExpectedDelivered { get { return Cargo * (1m - LossRate) * Accuracy; } }
            public decimal ExpectedLost { get { return Cargo * LossRate; } }
            public decimal ExpectedMissed { get { return Cargo * (1m - LossRate) * (1m - Accuracy); } }

            public Drop(string id, string city, string transport, int cargo, decimal accuracy, decimal lossRate)
            {
                Id = Required(id, "id"); City = Required(city, "city");
                if (transport != "Pod" && transport != "Shuttle") throw new ArgumentException("Transport must be Pod or Shuttle.", "transport");
                if (cargo <= 0) throw new ArgumentOutOfRangeException("cargo");
                if (accuracy < 0m || accuracy > 1m) throw new ArgumentOutOfRangeException("accuracy");
                if (lossRate < 0m || lossRate > 1m) throw new ArgumentOutOfRangeException("lossRate");
                Transport = transport; Cargo = cargo; Accuracy = accuracy; LossRate = lossRate;
            }
        }

        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<Drop> drops;
        public IList<string> Dlcs { get { return dlcs; } }
        public IList<Drop> Drops { get { return drops; } }
        public decimal ExpectedDelivered { get { decimal n = 0m; foreach (Drop d in drops) n += d.ExpectedDelivered; return n; } }
        public decimal ExpectedLost { get { decimal n = 0m; foreach (Drop d in drops) n += d.ExpectedLost; return n; } }
        public decimal ExpectedMissed { get { decimal n = 0m; foreach (Drop d in drops) n += d.ExpectedMissed; return n; } }

        public EmergencyReliefAirDropPlannerModel(IEnumerable<string> dlcs, IEnumerable<Drop> drops)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (drops == null) throw new ArgumentNullException("drops");
            List<string> ds = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs)
            {
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(d)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                ds.Add(d);
            }
            ds.Sort(StringComparer.Ordinal);
            List<Drop> items = new List<Drop>(); seen.Clear();
            foreach (Drop d in drops)
            {
                if (d == null) throw new ArgumentException("Null drop.", "drops");
                if (!seen.Add(d.Id)) throw new ArgumentException("Duplicate drop ID.", "drops");
                items.Add(d);
            }
            if (items.Count == 0) throw new ArgumentException("At least one drop is required.", "drops");
            items.Sort(delegate(Drop a, Drop b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            this.dlcs = ds.AsReadOnly(); this.drops = items.AsReadOnly();
        }

        private static string Required(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Value must be nonempty and trimmed.", name);
            XmlConvert.VerifyXmlChars(value);
            return value;
        }
        private static string Number(decimal n) { return n.ToString("0.############################", CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("plan"); w.WriteAttributeString("version", "1");
                w.WriteStartElement("dlcs"); foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("drops"); foreach (Drop d in drops)
                {
                    w.WriteStartElement("drop"); w.WriteAttributeString("id", d.Id); w.WriteAttributeString("city", d.City); w.WriteAttributeString("transport", d.Transport);
                    w.WriteAttributeString("cargo", d.Cargo.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("accuracy", Number(d.Accuracy)); w.WriteAttributeString("lossRate", Number(d.LossRate)); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder();
                foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }
        public string ToXml() { return "<relief digest=\"" + Digest() + "\">" + Payload() + "</relief>"; }
        private static void Shape(XmlElement e, string name, int attributes, int children)
        {
            if (e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attributes || e.ChildNodes.Count != children) throw new FormatException("Invalid " + name + " structure.");
        }
        private static string Attr(XmlElement e, string name)
        {
            if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return e.GetAttribute(name);
        }
        private static XmlElement Element(XmlNode node)
        {
            XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Unexpected XML node."); return e;
        }
        public static EmergencyReliefAirDropPlannerModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, s)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null) throw new FormatException("Missing root.");
            Shape(root, "relief", 1, 1); string digest = Attr(root, "digest");
            XmlElement plan = Element(root.FirstChild); Shape(plan, "plan", 1, 2); if (Attr(plan, "version") != "1") throw new FormatException("Unsupported version.");
            XmlElement ds = Element(plan.ChildNodes[0]); XmlElement items = Element(plan.ChildNodes[1]);
            if (ds.Name != "dlcs" || ds.NamespaceURI.Length != 0 || ds.Attributes.Count != 0 || items.Name != "drops" || items.NamespaceURI.Length != 0 || items.Attributes.Count != 0) throw new FormatException("Invalid collections.");
            List<string> dlcs = new List<string>(); foreach (XmlNode n in ds.ChildNodes) { XmlElement e = Element(n); Shape(e, "dlc", 1, 0); dlcs.Add(Attr(e, "name")); }
            List<Drop> drops = new List<Drop>(); foreach (XmlNode n in items.ChildNodes)
            {
                XmlElement e = Element(n); Shape(e, "drop", 6, 0);
                drops.Add(new Drop(Attr(e, "id"), Attr(e, "city"), Attr(e, "transport"), Int32.Parse(Attr(e, "cargo"), NumberStyles.None, CultureInfo.InvariantCulture), Decimal.Parse(Attr(e, "accuracy"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture), Decimal.Parse(Attr(e, "lossRate"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture)));
            }
            EmergencyReliefAirDropPlannerModel result = new EmergencyReliefAirDropPlannerModel(dlcs, drops);
            if (!String.Equals(digest, result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
