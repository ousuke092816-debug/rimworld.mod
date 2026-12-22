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
    // Scores are model policy, not native game rules. All numeric scores are 0..100.
    public sealed class HospitalityDistrictVisitor
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public string Gift { get; private set; }
        public int Comfort { get; private set; }
        public int Food { get; private set; }
        public int Welcome { get; private set; }
        public int Suspicion { get; private set; }
        public int Security { get; private set; }
        public int Satisfaction { get { return (Comfort + Food + Welcome) / 3; } }
        public int SpyAlert { get { return Math.Max(0, Suspicion - Security / 2); } }

        public HospitalityDistrictVisitor(string id, string culture, string gift, int comfort, int food, int welcome, int suspicion, int security)
        {
            Id = Text(id, "id"); Culture = Text(culture, "culture"); Gift = Text(gift, "gift");
            Comfort = Score(comfort, "comfort"); Food = Score(food, "food"); Welcome = Score(welcome, "welcome");
            Suspicion = Score(suspicion, "suspicion"); Security = Score(security, "security");
        }
        internal static string Text(string value, string name)
        {
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Invalid text", name);
            XmlConvert.VerifyXmlChars(value);
            return value;
        }
        internal static int Score(int value, string name)
        {
            if (value < 0 || value > 100) throw new ArgumentOutOfRangeException(name);
            return value;
        }
    }

    public sealed class HospitalityDistrictVisitorLedgerModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<HospitalityDistrictVisitor> visitors;
        public int Capacity { get; private set; }
        public int AvailableSlots { get { return Capacity - visitors.Count; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<HospitalityDistrictVisitor> Visitors { get { return visitors; } }

        public HospitalityDistrictVisitorLedgerModel(int capacity, IEnumerable<string> dlcs, IEnumerable<HospitalityDistrictVisitor> visitors)
        {
            if (capacity < 0 || capacity > 10000) throw new ArgumentOutOfRangeException("capacity");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (visitors == null) throw new ArgumentNullException("visitors");
            Capacity = capacity;
            List<string> packs = new List<string>();
            HashSet<string> seenPacks = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlcs)
            {
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey") throw new ArgumentException("Unsupported DLC", "dlcs");
                if (!seenPacks.Add(pack)) throw new ArgumentException("Duplicate DLC", "dlcs");
                packs.Add(pack);
            }
            packs.Sort(StringComparer.Ordinal);
            List<HospitalityDistrictVisitor> people = new List<HospitalityDistrictVisitor>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (HospitalityDistrictVisitor visitor in visitors)
            {
                if (visitor == null) throw new ArgumentException("Null visitor", "visitors");
                if (!ids.Add(visitor.Id)) throw new ArgumentException("Duplicate visitor", "visitors");
                people.Add(visitor);
                if (people.Count > capacity) throw new ArgumentException("Capacity exceeded", "visitors");
            }
            people.Sort(delegate(HospitalityDistrictVisitor a, HospitalityDistrictVisitor b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            this.dlcs = packs.AsReadOnly(); this.visitors = people.AsReadOnly();
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string SerializeBody()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(buffer, settings))
            {
                w.WriteStartElement("ledger"); w.WriteAttributeString("capacity", Number(Capacity));
                foreach (string pack in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", pack); w.WriteEndElement(); }
                foreach (HospitalityDistrictVisitor v in visitors)
                {
                    w.WriteStartElement("visitor"); w.WriteAttributeString("id", v.Id); w.WriteAttributeString("culture", v.Culture); w.WriteAttributeString("gift", v.Gift);
                    w.WriteAttributeString("comfort", Number(v.Comfort)); w.WriteAttributeString("food", Number(v.Food)); w.WriteAttributeString("welcome", Number(v.Welcome));
                    w.WriteAttributeString("suspicion", Number(v.Suspicion)); w.WriteAttributeString("security", Number(v.Security)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return buffer.ToString();
        }
        public string Digest()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(SerializeBody()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string ToXml()
        {
            string body = SerializeBody();
            return "<hospitality digest=\"" + Digest() + "\">" + body + "</hospitality>";
        }
        private static string Attribute(XmlElement e, string name)
        {
            if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return e.GetAttribute(name);
        }
        private static int Integer(XmlElement e, string name)
        {
            int value;
            if (!Int32.TryParse(Attribute(e, name), NumberStyles.None, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid number: " + name);
            return value;
        }
        public static HospitalityDistrictVisitorLedgerModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "hospitality") throw new FormatException("Invalid root");
            string digest = Attribute(root, "digest");
            XmlElement ledger = root.FirstChild as XmlElement;
            if (ledger == null || ledger.Name != "ledger") throw new FormatException("Invalid ledger");
            List<string> packs = new List<string>(); List<HospitalityDistrictVisitor> people = new List<HospitalityDistrictVisitor>();
            foreach (XmlNode node in ledger.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) throw new FormatException("Invalid node");
                if (e.Name == "dlc") packs.Add(Attribute(e, "name"));
                else if (e.Name == "visitor") people.Add(new HospitalityDistrictVisitor(Attribute(e, "id"), Attribute(e, "culture"), Attribute(e, "gift"), Integer(e, "comfort"), Integer(e, "food"), Integer(e, "welcome"), Integer(e, "suspicion"), Integer(e, "security")));
                else throw new FormatException("Unknown element");
            }
            HospitalityDistrictVisitorLedgerModel result = new HospitalityDistrictVisitorLedgerModel(Integer(ledger, "capacity"), packs, people);
            if (!String.Equals(digest, result.Digest(), StringComparison.Ordinal) || !String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupted XML");
            return result;
        }
    }
}
