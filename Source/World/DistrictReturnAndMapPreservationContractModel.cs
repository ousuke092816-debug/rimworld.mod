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
    public enum DistrictPersonLocation { District = 1, Home = 2, Unknown = 3 }

    public sealed class DistrictReturnPerson
    {
        public string Id { get; private set; }
        public DistrictPersonLocation Location { get; private set; }
        public string CarrierId { get; private set; }
        public DistrictReturnPerson(string id, DistrictPersonLocation location, string carrierId)
        {
            DistrictReturnAndMapPreservationContractModel.ValidateId(id, "id");
            if (!Enum.IsDefined(typeof(DistrictPersonLocation), location)) throw new ArgumentOutOfRangeException("location");
            if (carrierId != null) DistrictReturnAndMapPreservationContractModel.ValidateId(carrierId, "carrierId");
            Id = id; Location = location; CarrierId = carrierId;
        }
    }

    public sealed class DistrictReturnAndMapPreservationContractModel
    {
        private readonly ReadOnlyCollection<DistrictReturnPerson> people;
        private readonly ReadOnlyCollection<string> dlcs;
        public IList<DistrictReturnPerson> People { get { return people; } }
        public IList<string> Dlcs { get { return dlcs; } }
        public bool HomeAvailable { get; private set; }
        public int AvailableTiles { get; private set; }
        public bool MapPresent { get; private set; }
        public bool SitePresent { get; private set; }
        public bool CanEnter { get { return AvailableTiles > 0; } }
        public bool ReturnComplete
        {
            get
            {
                foreach (DistrictReturnPerson person in people)
                    if (person.Location != DistrictPersonLocation.Home) return false;
                return true;
            }
        }
        public bool CanRemoveDistrict { get { return ReturnComplete; } }
        public IList<string> PendingPeople
        {
            get
            {
                List<string> pending = new List<string>();
                foreach (DistrictReturnPerson person in people)
                    if (person.Location != DistrictPersonLocation.Home) pending.Add(person.Id);
                return pending.AsReadOnly();
            }
        }
        internal static void ValidateId(string id, string name)
        {
            if (id == null) throw new ArgumentNullException(name);
            if (id.Length == 0 || id.Trim() != id) throw new ArgumentException("Invalid identifier", name);
            XmlConvert.VerifyXmlChars(id);
        }
        public DistrictReturnAndMapPreservationContractModel(IEnumerable<DistrictReturnPerson> people, IEnumerable<string> dlcs, bool homeAvailable, int availableTiles, bool mapPresent, bool sitePresent)
        {
            if (people == null) throw new ArgumentNullException("people");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (availableTiles < 0) throw new ArgumentOutOfRangeException("availableTiles");
            List<DistrictReturnPerson> persons = new List<DistrictReturnPerson>();
            Dictionary<string, DistrictReturnPerson> ids = new Dictionary<string, DistrictReturnPerson>(StringComparer.Ordinal);
            foreach (DistrictReturnPerson person in people)
            {
                if (person == null) throw new ArgumentException("Null person", "people");
                if (ids.ContainsKey(person.Id)) throw new ArgumentException("Duplicate person", "people");
                ids.Add(person.Id, person); persons.Add(person);
            }
            foreach (DistrictReturnPerson person in persons)
            {
                if (person.CarrierId == null) continue;
                DistrictReturnPerson carrier;
                if (!ids.TryGetValue(person.CarrierId, out carrier) || carrier.Id == person.Id || carrier.CarrierId != null || carrier.Location != person.Location)
                    throw new ArgumentException("Invalid carrier", "people");
            }
            if ((!mapPresent || !sitePresent) && persons.Exists(delegate(DistrictReturnPerson p) { return p.Location != DistrictPersonLocation.Home; }))
                throw new ArgumentException("Incomplete return requires map and site");
            List<string> packs = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlcs)
            {
                if (pack == null) throw new ArgumentNullException("dlcs");
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey") throw new ArgumentException("Unsupported DLC", "dlcs");
                if (!seen.Add(pack)) throw new ArgumentException("Duplicate DLC", "dlcs");
                packs.Add(pack);
            }
            persons.Sort(delegate(DistrictReturnPerson a, DistrictReturnPerson b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            packs.Sort(StringComparer.Ordinal);
            this.people = persons.AsReadOnly(); this.dlcs = packs.AsReadOnly();
            HomeAvailable = homeAvailable; AvailableTiles = availableTiles; MapPresent = mapPresent; SitePresent = sitePresent;
        }
        public string ToXml()
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("districtReturn");
                writer.WriteAttributeString("home", XmlConvert.ToString(HomeAvailable));
                writer.WriteAttributeString("tiles", XmlConvert.ToString(AvailableTiles));
                writer.WriteAttributeString("map", XmlConvert.ToString(MapPresent));
                writer.WriteAttributeString("site", XmlConvert.ToString(SitePresent));
                foreach (string pack in dlcs) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("id", pack); writer.WriteEndElement(); }
                foreach (DistrictReturnPerson person in people)
                {
                    writer.WriteStartElement("person"); writer.WriteAttributeString("id", person.Id);
                    writer.WriteAttributeString("location", person.Location.ToString());
                    if (person.CarrierId != null) writer.WriteAttributeString("carrier", person.CarrierId);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }
        public string Sha256()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(ToXml()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        private static void Attributes(XmlElement element, params string[] allowed)
        {
            foreach (XmlAttribute attribute in element.Attributes)
            {
                bool found = false;
                foreach (string name in allowed) if (attribute.Name == name) found = true;
                if (!found) throw new FormatException("Unexpected attribute");
            }
        }
        private static string Required(XmlElement element, string name)
        {
            if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return element.GetAttribute(name);
        }
        public static DistrictReturnAndMapPreservationContractModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "districtReturn") throw new FormatException("Invalid root");
            Attributes(root, "home", "tiles", "map", "site");
            bool home = XmlConvert.ToBoolean(Required(root, "home")); int tiles = XmlConvert.ToInt32(Required(root, "tiles"));
            bool map = XmlConvert.ToBoolean(Required(root, "map")); bool site = XmlConvert.ToBoolean(Required(root, "site"));
            List<string> packs = new List<string>(); List<DistrictReturnPerson> persons = new List<DistrictReturnPerson>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement element = node as XmlElement;
                if (element == null || element.HasChildNodes) throw new FormatException("Invalid child");
                if (element.Name == "dlc") { Attributes(element, "id"); packs.Add(Required(element, "id")); }
                else if (element.Name == "person")
                {
                    Attributes(element, "id", "location", "carrier");
                    string value = Required(element, "location"); DistrictPersonLocation location;
                    if (!Enum.TryParse<DistrictPersonLocation>(value, false, out location) || !Enum.IsDefined(typeof(DistrictPersonLocation), location) || value != location.ToString()) throw new FormatException("Invalid location");
                    persons.Add(new DistrictReturnPerson(Required(element, "id"), location, element.HasAttribute("carrier") ? element.GetAttribute("carrier") : null));
                }
                else throw new FormatException("Unexpected element");
            }
            return new DistrictReturnAndMapPreservationContractModel(persons, packs, home, tiles, map, site);
        }
    }
}
