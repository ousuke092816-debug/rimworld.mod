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
    public enum WeatherBiome { Tundra = 1, BorealForest, TemperateForest, TropicalForest, AridShrubland, Desert }
    public enum WeatherSeason { Spring = 1, Summer, Autumn, Winter }
    public enum CaravanHazard { Blizzard = 1, Heatwave, Storm }

    // Values are dimensionless multipliers; distances are km, speeds km/day and food kg.
    public sealed class WeatherRoute
    {
        public string Id { get; private set; }
        public WeatherBiome Biome { get; private set; }
        public WeatherSeason Season { get; private set; }
        public CaravanHazard Hazard { get; private set; }
        public decimal Severity { get; private set; }
        public decimal DistanceKm { get; private set; }
        public decimal ShelterHours { get; private set; }
        public WeatherRoute(string id, WeatherBiome biome, WeatherSeason season, CaravanHazard hazard, decimal severity, decimal distanceKm, decimal shelterHours)
        {
            if (String.IsNullOrWhiteSpace(id) || id != id.Trim() || id.Length > 100) throw new ArgumentException("Invalid route id.", "id");
            XmlConvert.VerifyXmlChars(id);
            if (!Enum.IsDefined(typeof(WeatherBiome), biome)) throw new ArgumentOutOfRangeException("biome");
            if (!Enum.IsDefined(typeof(WeatherSeason), season)) throw new ArgumentOutOfRangeException("season");
            if (!Enum.IsDefined(typeof(CaravanHazard), hazard)) throw new ArgumentOutOfRangeException("hazard");
            if (severity < 0m || severity > 1m) throw new ArgumentOutOfRangeException("severity");
            if (distanceKm <= 0m || distanceKm > 100000m) throw new ArgumentOutOfRangeException("distanceKm");
            if (shelterHours < 0m || shelterHours > 100000m) throw new ArgumentOutOfRangeException("shelterHours");
            Id = id; Biome = biome; Season = season; Hazard = hazard; Severity = severity; DistanceKm = distanceKm; ShelterHours = shelterHours;
        }
    }
    public sealed class WeatherRouteResult
    {
        public string RouteId { get; private set; }
        public decimal SpeedKmPerDay { get; private set; }
        public decimal TravelDays { get; private set; }
        public decimal FoodSpoiledKg { get; private set; }
        internal WeatherRouteResult(string id, decimal speed, decimal days, decimal spoiled) { RouteId = id; SpeedKmPerDay = speed; TravelDays = days; FoodSpoiledKg = spoiled; }
    }
    public sealed class WorldMapCaravanWeatherHazardModel
    {
        private readonly ReadOnlyCollection<WeatherRoute> routes;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<WeatherRoute> Routes { get { return routes; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public decimal BaseSpeedKmPerDay { get; private set; }
        public decimal FoodKg { get; private set; }
        public decimal BaseSpoilagePerDay { get; private set; }
        public WorldMapCaravanWeatherHazardModel(decimal baseSpeedKmPerDay, decimal foodKg, decimal baseSpoilagePerDay, IEnumerable<string> dlcs, IEnumerable<WeatherRoute> routes)
        {
            if (baseSpeedKmPerDay <= 0m || baseSpeedKmPerDay > 10000m) throw new ArgumentOutOfRangeException("baseSpeedKmPerDay");
            if (foodKg < 0m || foodKg > 100000000m) throw new ArgumentOutOfRangeException("foodKg");
            if (baseSpoilagePerDay < 0m || baseSpoilagePerDay > 1m) throw new ArgumentOutOfRangeException("baseSpoilagePerDay");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (routes == null) throw new ArgumentNullException("routes");
            List<string> ds = new List<string>(); HashSet<string> seenDlc = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs) {
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seenDlc.Add(d)) throw new ArgumentException("Duplicate DLC.", "dlcs"); ds.Add(d);
            }
            ds.Sort(StringComparer.Ordinal);
            List<WeatherRoute> rs = new List<WeatherRoute>(); HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (WeatherRoute route in routes) { if (route == null) throw new ArgumentException("Null route.", "routes"); if (!ids.Add(route.Id)) throw new ArgumentException("Duplicate route id.", "routes"); rs.Add(route); }
            if (rs.Count == 0) throw new ArgumentException("At least one route is required.", "routes");
            rs.Sort(delegate(WeatherRoute a, WeatherRoute b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            this.dlcs = ds.AsReadOnly(); this.routes = rs.AsReadOnly(); BaseSpeedKmPerDay = baseSpeedKmPerDay; FoodKg = foodKg; BaseSpoilagePerDay = baseSpoilagePerDay;
        }
        public WeatherRouteResult Calculate(string routeId)
        {
            if (String.IsNullOrWhiteSpace(routeId)) throw new ArgumentException("Invalid route id.", "routeId");
            WeatherRoute r = null; foreach (WeatherRoute candidate in routes) if (candidate.Id == routeId) { r = candidate; break; }
            if (r == null) throw new ArgumentException("Unknown route.", "routeId");
            decimal[] biome = { 0m, 1.25m, 1.10m, 1m, 1.15m, 1.10m, 1.25m };
            decimal seasonal = 1m;
            if ((r.Hazard == CaravanHazard.Blizzard && r.Season == WeatherSeason.Winter) || (r.Hazard == CaravanHazard.Heatwave && r.Season == WeatherSeason.Summer) || (r.Hazard == CaravanHazard.Storm && r.Season == WeatherSeason.Spring)) seasonal = 1.25m;
            decimal intensity = Math.Min(1m, r.Severity * biome[(int)r.Biome] * seasonal);
            decimal speed = BaseSpeedKmPerDay * (1m - 0.65m * intensity);
            decimal days = r.DistanceKm / speed + r.ShelterHours / 24m;
            decimal spoilFactor = r.Hazard == CaravanHazard.Heatwave ? 2m : (r.Hazard == CaravanHazard.Storm ? 0.75m : 0.25m);
            decimal spoiled = Math.Min(FoodKg, FoodKg * Math.Min(1m, BaseSpoilagePerDay * days * (1m + spoilFactor * intensity)));
            return new WeatherRouteResult(r.Id, speed, days, spoiled);
        }
        // Select the fastest shelter/detour option; ordinal id resolves equal times.
        public WeatherRouteResult FastestRoute()
        {
            WeatherRouteResult best = null;
            foreach (WeatherRoute route in routes) { WeatherRouteResult current = Calculate(route.Id); if (best == null || current.TravelDays < best.TravelDays) best = current; }
            return best;
        }
        private static string Number(decimal value) { return value.ToString("G29", CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings)) {
                w.WriteStartElement("weather"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("speed", Number(BaseSpeedKmPerDay)); w.WriteAttributeString("food", Number(FoodKg)); w.WriteAttributeString("spoilage", Number(BaseSpoilagePerDay));
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (WeatherRoute r in routes) { w.WriteStartElement("route"); w.WriteAttributeString("id", r.Id); w.WriteAttributeString("biome", r.Biome.ToString()); w.WriteAttributeString("season", r.Season.ToString()); w.WriteAttributeString("hazard", r.Hazard.ToString()); w.WriteAttributeString("severity", Number(r.Severity)); w.WriteAttributeString("distance", Number(r.DistanceKm)); w.WriteAttributeString("shelter", Number(r.ShelterHours)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest() { using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); } }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        private static void Attributes(XmlElement e, params string[] names) { if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes."); foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name); }
        private static decimal ParseNumber(string s) { decimal n; if (!decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid number."); return n; }
        private static T ParseEnum<T>(string value) where T : struct { T result; if (!Enum.TryParse<T>(value, false, out result) || !Enum.IsDefined(typeof(T), result) || result.ToString() != value) throw new FormatException("Invalid enum."); return result; }
        public static WorldMapCaravanWeatherHazardModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "snapshot") throw new FormatException("Invalid root."); Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid payload.");
            XmlElement p = (XmlElement)root.FirstChild; if (p.Name != "weather") throw new FormatException("Invalid payload."); Attributes(p, "version", "speed", "food", "spoilage"); if (p.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<string> ds = new List<string>(); List<WeatherRoute> rs = new List<WeatherRoute>();
            foreach (XmlNode node in p.ChildNodes) {
                XmlElement e = node as XmlElement; if (e == null || e.HasChildNodes) throw new FormatException("Invalid entry.");
                if (e.Name == "dlc") { Attributes(e, "name"); ds.Add(e.GetAttribute("name")); }
                else if (e.Name == "route") { Attributes(e, "id", "biome", "season", "hazard", "severity", "distance", "shelter"); rs.Add(new WeatherRoute(e.GetAttribute("id"), ParseEnum<WeatherBiome>(e.GetAttribute("biome")), ParseEnum<WeatherSeason>(e.GetAttribute("season")), ParseEnum<CaravanHazard>(e.GetAttribute("hazard")), ParseNumber(e.GetAttribute("severity")), ParseNumber(e.GetAttribute("distance")), ParseNumber(e.GetAttribute("shelter")))); }
                else throw new FormatException("Unknown entry.");
            }
            WorldMapCaravanWeatherHazardModel model = new WorldMapCaravanWeatherHazardModel(ParseNumber(p.GetAttribute("speed")), ParseNumber(p.GetAttribute("food")), ParseNumber(p.GetAttribute("spoilage")), ds, rs);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch."); return model;
        }
    }
}
