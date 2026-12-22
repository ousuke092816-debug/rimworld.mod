using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public sealed class SphereGovernanceSite
    {
        public string Id { get; private set; }
        public string CityId { get; private set; }
        public string RelayId { get; private set; }
        public int Distance { get; private set; }
        public decimal Tax { get; private set; }
        public decimal Upkeep { get; private set; }
        internal SphereGovernanceSite(string id, string city, string relay, int distance, decimal tax, decimal upkeep)
        { Id = id; CityId = city; RelayId = relay; Distance = distance; Tax = tax; Upkeep = upkeep; }
    }

    public sealed class SphereGovernanceSummary
    {
        public int DirectCities { get; internal set; }
        public int RelayHubs { get; internal set; }
        public int DelegatedSites { get; internal set; }
        public decimal Capacity { get; internal set; }
        public decimal Load { get; internal set; }
        public decimal Efficiency { get; internal set; }
        public decimal GrossTax { get; internal set; }
        public decimal CollectedTax { get; internal set; }
        public decimal Upkeep { get; internal set; }
        public decimal Net { get { return CollectedTax - Upkeep; } }
        public string GuidanceEnglish { get; internal set; }
        public string GuidanceJapanese { get; internal set; }
    }

    // Planning-only coefficients, not measured balance or a site limit. Each city
    // supplies 5 capacity, each relay 2; each site's load is 1 + distance / 100,
    // with the distance component halved when assigned to a same-city relay.
    // Above capacity, efficiency = capacity / (capacity + 0.1 * excess load).
    // Taxes are multiplied by efficiency; upkeep is paid in full. No resources move.
    public sealed class SphereGovernanceCapacityModel
    {
        private readonly SortedDictionary<string, string> cities = new SortedDictionary<string, string>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, string> relays = new SortedDictionary<string, string>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, SphereGovernanceSite> sites = new SortedDictionary<string, SphereGovernanceSite>(StringComparer.Ordinal);
        internal IEnumerable<KeyValuePair<string, string>> Cities { get { return cities; } }
        internal IEnumerable<KeyValuePair<string, string>> Relays { get { return relays; } }
        public IEnumerable<SphereGovernanceSite> Sites { get { return new List<SphereGovernanceSite>(sites.Values).AsReadOnly(); } }
        public string StateDigest { get { return SphereGovernanceXmlCodec.Digest(this); } }

        internal static void CheckId(string id)
        {
            if (String.IsNullOrWhiteSpace(id) || id != id.Trim()) throw new ArgumentException("Identifier must be nonempty and trimmed.");
            XmlConvert.VerifyXmlChars(id);
        }
        public void AddCity(string id)
        { CheckId(id); cities.Add(id, id); }
        public void AddRelay(string id, string cityId)
        {
            CheckId(id); CheckId(cityId);
            if (!cities.ContainsKey(cityId)) throw new ArgumentException("Unknown direct city.");
            relays.Add(id, cityId);
        }
        public void AddSite(string id, string cityId, string relayId, int distance, decimal tax, decimal upkeep)
        {
            CheckId(id); CheckId(cityId);
            if (!cities.ContainsKey(cityId)) throw new ArgumentException("Unknown direct city.");
            if (relayId != null)
            {
                CheckId(relayId); string owner;
                if (!relays.TryGetValue(relayId, out owner) || owner != cityId) throw new ArgumentException("Relay must belong to the same direct city.");
            }
            if (distance < 0 || tax < 0 || upkeep < 0) throw new ArgumentOutOfRangeException("Site values must be nonnegative.");
            sites.Add(id, new SphereGovernanceSite(id, cityId, relayId, distance, tax, upkeep));
        }
        public SphereGovernanceSummary Summarize()
        {
            decimal capacity = cities.Count * 5m + relays.Count * 2m;
            decimal load = 0m, tax = 0m, upkeep = 0m;
            foreach (SphereGovernanceSite site in sites.Values)
            {
                load += 1m + site.Distance / (site.RelayId == null ? 100m : 200m);
                tax += site.Tax; upkeep += site.Upkeep;
            }
            decimal efficiency = load <= capacity ? 1m : capacity / (capacity + (load - capacity) / 10m);
            SphereGovernanceSummary result = new SphereGovernanceSummary();
            result.DirectCities = cities.Count; result.RelayHubs = relays.Count; result.DelegatedSites = sites.Count;
            result.Capacity = capacity; result.Load = load; result.Efficiency = efficiency;
            result.GrossTax = tax; result.CollectedTax = tax * efficiency; result.Upkeep = upkeep;
            if (capacity == 0m)
            { result.GuidanceEnglish = "Add a direct city to coordinate delegated sites."; result.GuidanceJapanese = "委任拠点を管理するには、直接操作する都市を追加してください。"; }
            else if (load <= capacity)
            { result.GuidanceEnglish = "Coordination is within capacity. More sites can still be added."; result.GuidanceJapanese = "管理負荷は余裕の範囲です。委任拠点は追加できます。"; }
            else
            { result.GuidanceEnglish = "Coordination is stretched: tax efficiency falls gradually. Add a relay or direct city, or shorten routes. There is no site cap."; result.GuidanceJapanese = "管理負荷が高く、税収効率が徐々に下がります。中継拠点や直接都市を増やすか、経路を短くしてください。拠点数の固定上限はありません。"; }
            return result;
        }
    }

    public static class SphereGovernanceXmlCodec
    {
        private static string Number(decimal value) { return XmlConvert.ToString(value); }
        private static void Attr(XmlWriter writer, string name, string value) { writer.WriteAttributeString(name, value); }
        private static string Write(SphereGovernanceCapacityModel model, string digest)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("SphereGovernance"); Attr(writer, "version", "1");
                if (digest != null) Attr(writer, "digest", digest);
                foreach (KeyValuePair<string, string> city in model.Cities)
                { writer.WriteStartElement("City"); Attr(writer, "id", city.Key); writer.WriteEndElement(); }
                foreach (KeyValuePair<string, string> relay in model.Relays)
                { writer.WriteStartElement("Relay"); Attr(writer, "id", relay.Key); Attr(writer, "city", relay.Value); writer.WriteEndElement(); }
                foreach (SphereGovernanceSite site in model.Sites)
                {
                    writer.WriteStartElement("Site"); Attr(writer, "id", site.Id); Attr(writer, "city", site.CityId);
                    if (site.RelayId != null) Attr(writer, "relay", site.RelayId);
                    Attr(writer, "distance", XmlConvert.ToString(site.Distance)); Attr(writer, "tax", Number(site.Tax)); Attr(writer, "upkeep", Number(site.Upkeep)); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }
        public static string Digest(SphereGovernanceCapacityModel model)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Write(model, null));
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes); StringBuilder text = new StringBuilder(64);
                foreach (byte b in hash) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }
        public static string Serialize(SphereGovernanceCapacityModel model) { return Write(model, Digest(model)); }
        private static void Attributes(XmlElement element, string required, string optional)
        {
            string[] names = required.Split(' ');
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            foreach (XmlAttribute attr in element.Attributes)
                if (attr.NamespaceURI.Length != 0 || (Array.IndexOf(names, attr.Name) < 0 && attr.Name != optional)) throw new FormatException("Unknown attribute.");
        }
        private static decimal DecimalValue(string value)
        {
            decimal parsed = XmlConvert.ToDecimal(value);
            if (Number(parsed) != value) throw new FormatException("Noncanonical decimal.");
            return parsed;
        }
        private static int IntValue(string value)
        {
            int parsed = XmlConvert.ToInt32(value);
            if (XmlConvert.ToString(parsed) != value) throw new FormatException("Noncanonical integer.");
            return parsed;
        }
        public static SphereGovernanceCapacityModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            foreach (XmlNode node in document.ChildNodes)
                if (node.NodeType != XmlNodeType.Element && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace) throw new FormatException("Unexpected document content.");
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "SphereGovernance" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, "version digest", null);
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            string digest = root.GetAttribute("digest");
            SphereGovernanceCapacityModel model = new SphereGovernanceCapacityModel(); int phase = 0;
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement element = node as XmlElement;
                if (element == null || element.NamespaceURI.Length != 0 || element.HasChildNodes) throw new FormatException("Unexpected content.");
                if (element.Name == "City" && phase <= 0)
                { Attributes(element, "id", null); model.AddCity(element.GetAttribute("id")); }
                else if (element.Name == "Relay" && phase <= 1)
                { phase = 1; Attributes(element, "id city", null); model.AddRelay(element.GetAttribute("id"), element.GetAttribute("city")); }
                else if (element.Name == "Site")
                {
                    phase = 2; Attributes(element, "id city distance tax upkeep", "relay");
                    model.AddSite(element.GetAttribute("id"), element.GetAttribute("city"), element.HasAttribute("relay") ? element.GetAttribute("relay") : null,
                        IntValue(element.GetAttribute("distance")), DecimalValue(element.GetAttribute("tax")), DecimalValue(element.GetAttribute("upkeep")));
                }
                else throw new FormatException("Unexpected element or order.");
            }
            if (!String.Equals(digest, Digest(model), StringComparison.Ordinal)) throw new FormatException("State digest mismatch.");
            return model;
        }
    }
}
