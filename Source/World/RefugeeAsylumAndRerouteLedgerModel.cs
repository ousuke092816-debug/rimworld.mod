using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum RefugeeDisposition { Waiting, Accepted, Rerouted, Returned }

    public sealed class RefugeePerson
    {
        public string Id { get; private set; }
        public bool IsChild { get; private set; }
        public bool IsInjured { get; private set; }
        public RefugeeDisposition Disposition { get; private set; }
        public string Destination { get; private set; }

        public RefugeePerson(string id, bool child, bool injured, RefugeeDisposition disposition, string destination)
        {
            RefugeeAsylumAndRerouteLedgerModel.CheckText(id, "id");
            if (!Enum.IsDefined(typeof(RefugeeDisposition), disposition)) throw new ArgumentOutOfRangeException("disposition");
            if (disposition == RefugeeDisposition.Waiting)
            {
                if (destination != null) throw new ArgumentException("Waiting refugees cannot have a destination.", "destination");
            }
            else RefugeeAsylumAndRerouteLedgerModel.CheckText(destination, "destination");
            Id = id; IsChild = child; IsInjured = injured; Disposition = disposition; Destination = destination;
        }
    }

    public sealed class RefugeeAsylumAndRerouteLedgerModel
    {
        private readonly ReadOnlyCollection<RefugeePerson> people;
        private readonly ReadOnlyCollection<string> dlcs;
        public IList<RefugeePerson> People { get { return people; } }
        public IList<string> Dlcs { get { return dlcs; } }
        public int Population { get { return people.Count; } }

        internal static void CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim() != value) throw new ArgumentException("Value must be nonempty and trimmed.", name);
            XmlConvert.VerifyXmlChars(value);
        }

        public RefugeeAsylumAndRerouteLedgerModel(IEnumerable<RefugeePerson> population, IEnumerable<string> enabledDlcs)
        {
            if (population == null) throw new ArgumentNullException("population");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            List<RefugeePerson> p = new List<RefugeePerson>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (RefugeePerson person in population)
            {
                if (person == null) throw new ArgumentException("Null person.", "population");
                if (!ids.Add(person.Id)) throw new ArgumentException("Duplicate person id.", "population");
                p.Add(person);
            }
            p.Sort(delegate(RefugeePerson a, RefugeePerson b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> d = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in enabledDlcs)
            {
                CheckText(dlc, "enabledDlcs");
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "enabledDlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
                d.Add(dlc);
            }
            d.Sort(StringComparer.Ordinal);
            people = p.AsReadOnly(); dlcs = d.AsReadOnly();
        }

        // Children and injured persons have equal priority; ties are resolved by ID.
        public RefugeeAsylumAndRerouteLedgerModel Assign(RefugeeDisposition disposition, string destination, int count)
        {
            if (disposition != RefugeeDisposition.Accepted && disposition != RefugeeDisposition.Rerouted && disposition != RefugeeDisposition.Returned) throw new ArgumentOutOfRangeException("disposition");
            CheckText(destination, "destination");
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            List<RefugeePerson> waiting = new List<RefugeePerson>();
            foreach (RefugeePerson p in people) if (p.Disposition == RefugeeDisposition.Waiting) waiting.Add(p);
            if (count > waiting.Count) throw new ArgumentOutOfRangeException("count");
            waiting.Sort(delegate(RefugeePerson a, RefugeePerson b) {
                int ap = (a.IsChild || a.IsInjured) ? 1 : 0;
                int bp = (b.IsChild || b.IsInjured) ? 1 : 0;
                int c = bp.CompareTo(ap); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });
            HashSet<string> selected = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < count; i++) selected.Add(waiting[i].Id);
            List<RefugeePerson> result = new List<RefugeePerson>();
            foreach (RefugeePerson p in people)
                result.Add(selected.Contains(p.Id) ? new RefugeePerson(p.Id, p.IsChild, p.IsInjured, disposition, destination) : p);
            return new RefugeeAsylumAndRerouteLedgerModel(result, dlcs);
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("ledger"); w.WriteAttributeString("version", "1");
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (RefugeePerson p in people)
                {
                    w.WriteStartElement("person"); w.WriteAttributeString("id", p.Id);
                    w.WriteAttributeString("child", XmlConvert.ToString(p.IsChild)); w.WriteAttributeString("injured", XmlConvert.ToString(p.IsInjured));
                    w.WriteAttributeString("disposition", p.Disposition.ToString());
                    if (p.Destination != null) w.WriteAttributeString("destination", p.Destination);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder();
                foreach (byte value in bytes) b.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml()
        {
            return "<snapshot sha256=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }
        public static RefugeeAsylumAndRerouteLedgerModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            Attributes(root, "sha256");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid payload.");
            XmlElement ledger = (XmlElement)root.FirstChild;
            if (ledger.Name != "ledger") throw new FormatException("Invalid ledger.");
            Attributes(ledger, "version"); if (ledger.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<string> d = new List<string>(); List<RefugeePerson> p = new List<RefugeePerson>();
            foreach (XmlNode node in ledger.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid entry.");
                if (e.Name == "dlc") { Attributes(e, "name"); d.Add(e.GetAttribute("name")); }
                else if (e.Name == "person")
                {
                    bool dest = e.HasAttribute("destination");
                    if (dest) Attributes(e, "id", "child", "injured", "disposition", "destination");
                    else Attributes(e, "id", "child", "injured", "disposition");
                    RefugeeDisposition disposition;
                    if (!Enum.TryParse<RefugeeDisposition>(e.GetAttribute("disposition"), false, out disposition) || !Enum.IsDefined(typeof(RefugeeDisposition), disposition) || disposition.ToString() != e.GetAttribute("disposition")) throw new FormatException("Invalid disposition.");
                    p.Add(new RefugeePerson(e.GetAttribute("id"), XmlConvert.ToBoolean(e.GetAttribute("child")), XmlConvert.ToBoolean(e.GetAttribute("injured")), disposition, dest ? e.GetAttribute("destination") : null));
                }
                else throw new FormatException("Unknown entry.");
            }
            RefugeeAsylumAndRerouteLedgerModel model = new RefugeeAsylumAndRerouteLedgerModel(p, d);
            if (!String.Equals(root.GetAttribute("sha256"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
