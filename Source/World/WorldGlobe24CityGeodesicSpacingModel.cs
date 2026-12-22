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
    // Distances are angular distances in degrees. Suitability is supplied by the caller.
    public sealed class WorldGlobe24CityGeodesicSpacingModel
    {
        public const int SchemaVersion = 9;
        public sealed class City
        {
            public string Id { get; private set; }
            public string Culture { get; private set; }
            public string Biome { get; private set; }
            public double Latitude { get; private set; }
            public double Longitude { get; private set; }
            public bool IsCapital { get; private set; }
            public bool Suitable { get; private set; }
            public City(string id, string culture, string biome, double latitude, double longitude, bool isCapital, bool suitable)
            {
                Id = Key(id); Culture = Key(culture); Biome = Key(biome);
                Range(latitude, -90, 90); Range(longitude, -180, 180);
                Latitude = latitude == 0 ? 0 : latitude;
                Longitude = longitude == 180 ? -180 : (longitude == 0 ? 0 : longitude);
                if (Math.Abs(Latitude) == 90) Longitude = 0;
                IsCapital = isCapital; Suitable = suitable;
            }
        }
        private readonly ReadOnlyCollection<City> cities;
        private readonly ReadOnlyCollection<string> dlcs;
        public IList<City> Cities { get { return cities; } }
        public IList<string> Dlcs { get { return dlcs; } }
        public double MinimumSpacing { get; private set; }
        public double MaximumCapitalDistance { get; private set; }
        public WorldGlobe24CityGeodesicSpacingModel(IEnumerable<City> cities, IEnumerable<string> dlcs, double minimumSpacing, double maximumCapitalDistance)
        {
            if (cities == null || dlcs == null) throw new ArgumentNullException();
            Range(minimumSpacing, 0, 180); Range(maximumCapitalDistance, 0, 180);
            MinimumSpacing = minimumSpacing == 0 ? 0 : minimumSpacing;
            MaximumCapitalDistance = maximumCapitalDistance == 0 ? 0 : maximumCapitalDistance;
            List<City> list = new List<City>(); HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (City c in cities) { if (c == null || !ids.Add(c.Id)) throw new ArgumentException("Null or duplicate city."); list.Add(c); }
            if (list.Count != 24) throw new ArgumentException("Exactly 24 cities are required.");
            list.Sort(delegate(City a, City b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            Dictionary<string, int> capitals = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (City c in list) { if (!capitals.ContainsKey(c.Culture)) capitals.Add(c.Culture, 0); if (c.IsCapital) capitals[c.Culture]++; }
            foreach (int count in capitals.Values) if (count != 1) throw new ArgumentException("Each culture requires exactly one capital.");
            List<string> packs = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs) { if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unknown DLC."); if (!seen.Add(d)) throw new ArgumentException("Duplicate DLC."); packs.Add(d); }
            packs.Sort(StringComparer.Ordinal); this.cities = list.AsReadOnly(); this.dlcs = packs.AsReadOnly();
        }
        private static string Key(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Trim() != value) throw new ArgumentException("Invalid key.");
            XmlConvert.VerifyXmlChars(value); return value;
        }
        private static void Range(double value, double min, double max)
        { if (Double.IsNaN(value) || Double.IsInfinity(value) || value < min || value > max) throw new ArgumentOutOfRangeException("value"); }
        public static double Distance(City a, City b)
        {
            if (a == null || b == null) throw new ArgumentNullException();
            double p = Math.PI / 180.0, lat1 = a.Latitude * p, lat2 = b.Latitude * p;
            double x = Math.Sin((lat2 - lat1) / 2), y = Math.Sin((b.Longitude - a.Longitude) * p / 2);
            double h = x * x + Math.Cos(lat1) * Math.Cos(lat2) * y * y;
            return 2 * Math.Asin(Math.Sqrt(Math.Max(0, Math.Min(1, h)))) / p;
        }
        public bool IsValidPlacement()
        {
            foreach (City a in cities)
            {
                if (!a.Suitable) return false;
                City capital = null;
                foreach (City b in cities) if (b.Culture == a.Culture && b.IsCapital) { capital = b; break; }
                if (Distance(a, capital) > MaximumCapitalDistance) return false;
            }
            for (int i = 0; i < cities.Count; i++) for (int j = i + 1; j < cities.Count; j++) if (Distance(cities[i], cities[j]) < MinimumSpacing) return false;
            return true;
        }
        private static string Number(double d) { return d.ToString("R", CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder s = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(s, settings))
            {
                w.WriteStartElement("placement"); w.WriteAttributeString("schema", "9"); w.WriteAttributeString("minimumSpacing", Number(MinimumSpacing)); w.WriteAttributeString("maximumCapitalDistance", Number(MaximumCapitalDistance));
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (City c in cities) { w.WriteStartElement("city"); w.WriteAttributeString("id", c.Id); w.WriteAttributeString("culture", c.Culture); w.WriteAttributeString("biome", c.Biome); w.WriteAttributeString("latitude", Number(c.Latitude)); w.WriteAttributeString("longitude", Number(c.Longitude)); w.WriteAttributeString("capital", XmlConvert.ToString(c.IsCapital)); w.WriteAttributeString("suitable", XmlConvert.ToString(c.Suitable)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return s.ToString();
        }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value)); StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string Digest { get { return Hash(Payload()); } }
        public string ToXml() { return "<snapshot digest=\"" + Digest + "\">" + Payload() + "</snapshot>"; }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.NamespaceURI.Length != 0 || e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string n in names) if (!e.HasAttribute(n)) throw new FormatException("Missing attribute.");
        }
        private static IEnumerable<XmlElement> Children(XmlElement e)
        {
            foreach (XmlNode n in e.ChildNodes) { XmlElement child = n as XmlElement; if (child == null) throw new FormatException("Unexpected XML node."); yield return child; }
        }
        public static WorldGlobe24CityGeodesicSpacingModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.IgnoreWhitespace = true;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "snapshot") throw new FormatException("Invalid root."); Attributes(root, "digest");
            XmlElement p = null; foreach (XmlElement e in Children(root)) { if (p != null || e.Name != "placement") throw new FormatException("Invalid placement."); p = e; }
            if (p == null) throw new FormatException("Missing placement."); Attributes(p, "schema", "minimumSpacing", "maximumCapitalDistance"); if (p.GetAttribute("schema") != "9") throw new FormatException("Unknown schema.");
            List<City> cities = new List<City>(); List<string> dlcs = new List<string>();
            foreach (XmlElement e in Children(p))
            {
                if (e.Name == "dlc") { Attributes(e, "name"); dlcs.Add(e.GetAttribute("name")); }
                else if (e.Name == "city") { Attributes(e, "id", "culture", "biome", "latitude", "longitude", "capital", "suitable"); cities.Add(new City(e.GetAttribute("id"), e.GetAttribute("culture"), e.GetAttribute("biome"), XmlConvert.ToDouble(e.GetAttribute("latitude")), XmlConvert.ToDouble(e.GetAttribute("longitude")), XmlConvert.ToBoolean(e.GetAttribute("capital")), XmlConvert.ToBoolean(e.GetAttribute("suitable")))); }
                else throw new FormatException("Unknown element.");
                if (e.HasChildNodes) throw new FormatException("Unexpected content.");
            }
            WorldGlobe24CityGeodesicSpacingModel result = new WorldGlobe24CityGeodesicSpacingModel(cities, dlcs, XmlConvert.ToDouble(p.GetAttribute("minimumSpacing")), XmlConvert.ToDouble(p.GetAttribute("maximumCapitalDistance")));
            if (!String.Equals(root.GetAttribute("digest"), result.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch."); return result;
        }
    }
}
