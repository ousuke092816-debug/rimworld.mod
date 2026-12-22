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
    // A leg's capacities are totals for the planning horizon, not per-flight values.
    public sealed class DelegatedSiteEmergencyAirBridgeModel
    {
        public sealed class Leg
        {
            public string Id { get; private set; }
            public string From { get; private set; }
            public string To { get; private set; }
            public string Transport { get; private set; }
            public int Seats { get; private set; }
            public int MedicalSeats { get; private set; }
            public Leg(string id, string from, string to, string transport, int seats, int medicalSeats)
            {
                Id = Text(id, "id"); From = Text(from, "from"); To = Text(to, "to");
                if (From == To) throw new ArgumentException("A leg must connect distinct sites.");
                if (transport != "Pod" && transport != "Shuttle") throw new ArgumentException("Invalid transport.");
                if (seats < 0 || medicalSeats < 0 || medicalSeats > seats) throw new ArgumentOutOfRangeException("seats");
                Transport = transport; Seats = seats; MedicalSeats = medicalSeats;
            }
        }
        public sealed class Demand
        {
            public string Id { get; private set; }
            public int Priority { get; private set; }
            public bool Medical { get; private set; }
            public int Count { get; private set; }
            public Demand(string id, int priority, bool medical, int count)
            {
                Id = Text(id, "id");
                if (priority < 0 || count <= 0) throw new ArgumentOutOfRangeException("priority");
                Priority = priority; Medical = medical; Count = count;
            }
        }
        public sealed class Allocation
        {
            public string DemandId { get; private set; }
            public int Evacuated { get; private set; }
            public int Remaining { get; private set; }
            internal Allocation(string id, int evacuated, int remaining) { DemandId = id; Evacuated = evacuated; Remaining = remaining; }
        }
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<Leg> legs;
        private readonly ReadOnlyCollection<Demand> demands;
        public IList<string> Dlcs { get { return dlcs; } }
        public IList<Leg> Legs { get { return legs; } }
        public IList<Demand> Demands { get { return demands; } }

        private static string Text(string value, string name)
        {
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Invalid text.", name);
            XmlConvert.VerifyXmlChars(value);
            return value;
        }
        public DelegatedSiteEmergencyAirBridgeModel(IEnumerable<string> dlcs, IEnumerable<Leg> legs, IEnumerable<Demand> demands)
        {
            if (dlcs == null || legs == null || demands == null) throw new ArgumentNullException("collections");
            List<string> ds = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs)
            {
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC.");
                if (!seen.Add(d)) throw new ArgumentException("Duplicate DLC."); ds.Add(d);
            }
            ds.Sort(StringComparer.Ordinal);
            List<Leg> ls = new List<Leg>(); seen.Clear(); HashSet<string> sites = new HashSet<string>(StringComparer.Ordinal);
            foreach (Leg leg in legs)
            {
                if (leg == null || !seen.Add(leg.Id)) throw new ArgumentException("Invalid or duplicate leg.");
                if (leg.Transport == "Shuttle" && !ds.Contains("Odyssey")) throw new ArgumentException("Shuttle requires Odyssey.");
                if (ls.Count == 0) sites.Add(leg.From);
                else if (ls[ls.Count - 1].To != leg.From) throw new ArgumentException("Legs must form a continuous route.");
                if (!sites.Add(leg.To)) throw new ArgumentException("Route contains a cycle.");
                ls.Add(leg);
            }
            if (ls.Count == 0) throw new ArgumentException("Route is empty.");
            List<Demand> req = new List<Demand>(); seen.Clear();
            foreach (Demand d in demands) { if (d == null || !seen.Add(d.Id)) throw new ArgumentException("Invalid or duplicate demand."); req.Add(d); }
            if (req.Count == 0) throw new ArgumentException("Demand is empty.");
            req.Sort(delegate(Demand a, Demand b) { int c = a.Priority.CompareTo(b.Priority); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Id, b.Id); });
            this.dlcs = ds.AsReadOnly(); this.legs = ls.AsReadOnly(); this.demands = req.AsReadOnly();
        }
        public IList<Allocation> Plan()
        {
            int seats = Int32.MaxValue, medical = Int32.MaxValue;
            foreach (Leg leg in legs) { seats = Math.Min(seats, leg.Seats); medical = Math.Min(medical, leg.MedicalSeats); }
            List<Allocation> result = new List<Allocation>();
            foreach (Demand d in demands)
            {
                int n = Math.Min(d.Count, seats); if (d.Medical) n = Math.Min(n, medical);
                seats -= n; if (d.Medical) medical -= n;
                result.Add(new Allocation(d.Id, n, d.Count - n));
            }
            return result.AsReadOnly();
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("airBridge"); w.WriteAttributeString("version", "1");
                w.WriteStartElement("dlcs"); foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("legs"); foreach (Leg l in legs) { w.WriteStartElement("leg"); w.WriteAttributeString("id", l.Id); w.WriteAttributeString("from", l.From); w.WriteAttributeString("to", l.To); w.WriteAttributeString("transport", l.Transport); w.WriteAttributeString("seats", XmlConvert.ToString(l.Seats)); w.WriteAttributeString("medicalSeats", XmlConvert.ToString(l.MedicalSeats)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("demands"); foreach (Demand d in demands) { w.WriteStartElement("demand"); w.WriteAttributeString("id", d.Id); w.WriteAttributeString("priority", XmlConvert.ToString(d.Priority)); w.WriteAttributeString("medical", XmlConvert.ToString(d.Medical)); w.WriteAttributeString("count", XmlConvert.ToString(d.Count)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        private static void Shape(XmlElement e, string name, string attributes)
        {
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0) throw new FormatException("Unexpected element.");
            string[] names = attributes.Length == 0 ? new string[0] : attributes.Split(',');
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string n in names) if (!e.HasAttribute(n)) throw new FormatException("Missing attribute.");
        }
        private static List<XmlElement> Children(XmlElement e)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode n in e.ChildNodes) { XmlElement child = n as XmlElement; if (child != null) result.Add(child); else if (n.NodeType != XmlNodeType.Whitespace && n.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Unexpected content."); }
            return result;
        }
        public static DelegatedSiteEmergencyAirBridgeModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("Empty XML.");
            XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null; s.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), s)) doc.Load(r);
            XmlElement root = doc.DocumentElement; Shape(root, "snapshot", "digest"); List<XmlElement> outer = Children(root);
            if (outer.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement p = outer[0]; Shape(p, "airBridge", "version"); if (p.GetAttribute("version") != "1") throw new FormatException("Invalid version.");
            List<XmlElement> groups = Children(p); if (groups.Count != 3) throw new FormatException("Invalid groups.");
            Shape(groups[0], "dlcs", ""); Shape(groups[1], "legs", ""); Shape(groups[2], "demands", "");
            List<string> ds = new List<string>(); List<Leg> ls = new List<Leg>(); List<Demand> demands = new List<Demand>();
            foreach (XmlElement e in Children(groups[0])) { Shape(e, "dlc", "name"); if (Children(e).Count != 0) throw new FormatException(); ds.Add(e.GetAttribute("name")); }
            foreach (XmlElement e in Children(groups[1])) { Shape(e, "leg", "id,from,to,transport,seats,medicalSeats"); if (Children(e).Count != 0) throw new FormatException(); ls.Add(new Leg(e.GetAttribute("id"), e.GetAttribute("from"), e.GetAttribute("to"), e.GetAttribute("transport"), XmlConvert.ToInt32(e.GetAttribute("seats")), XmlConvert.ToInt32(e.GetAttribute("medicalSeats")))); }
            foreach (XmlElement e in Children(groups[2])) { Shape(e, "demand", "id,priority,medical,count"); if (Children(e).Count != 0) throw new FormatException(); demands.Add(new Demand(e.GetAttribute("id"), XmlConvert.ToInt32(e.GetAttribute("priority")), XmlConvert.ToBoolean(e.GetAttribute("medical")), XmlConvert.ToInt32(e.GetAttribute("count")))); }
            DelegatedSiteEmergencyAirBridgeModel model = new DelegatedSiteEmergencyAirBridgeModel(ds, ls, demands);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
