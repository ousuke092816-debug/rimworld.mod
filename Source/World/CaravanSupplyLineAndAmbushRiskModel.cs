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
    public enum SupplyRouteSeason { Spring, Summer, Autumn, Winter }

    // Distances and costs use caller-defined consistent units.
    public sealed class CaravanSupplyRouteLeg
    {
        public string Id { get; private set; }
        public int FromTile { get; private set; }
        public int ToTile { get; private set; }
        public int Distance { get; private set; }
        public int TerrainDifficulty { get; private set; }
        public int SeasonalDifficulty { get; private set; }
        public int Threat { get; private set; }
        public int EscapeCostPerDistance { get; private set; }

        public CaravanSupplyRouteLeg(string id, int fromTile, int toTile, int distance,
            int terrainDifficulty, int seasonalDifficulty, int threat, int escapeCostPerDistance)
        {
            if (String.IsNullOrWhiteSpace(id) || id != id.Trim() || id.Length > 128)
                throw new ArgumentException("Invalid route leg ID.", "id");
            XmlConvert.VerifyXmlChars(id);
            if (fromTile < 0 || toTile < 0 || fromTile == toTile) throw new ArgumentException("Invalid route endpoints.");
            Range(distance, 1, 10000, "distance");
            Range(terrainDifficulty, 0, 100, "terrainDifficulty");
            Range(seasonalDifficulty, 0, 100, "seasonalDifficulty");
            Range(threat, 0, 100, "threat");
            Range(escapeCostPerDistance, 0, 1000000, "escapeCostPerDistance");
            Id = id; FromTile = fromTile; ToTile = toTile; Distance = distance;
            TerrainDifficulty = terrainDifficulty; SeasonalDifficulty = seasonalDifficulty;
            Threat = threat; EscapeCostPerDistance = escapeCostPerDistance;
        }
        internal static void Range(int value, int min, int max, string name)
        {
            if (value < min || value > max) throw new ArgumentOutOfRangeException(name);
        }
    }

    // Planning assumptions only. A simple contiguous route cannot revisit a tile.
    // DLC is metadata and never applies hidden modifiers or changes game state.
    public sealed class CaravanSupplyLineAndAmbushRiskModel
    {
        private static readonly string[] DlcNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<CaravanSupplyRouteLeg> legs;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<CaravanSupplyRouteLeg> Legs { get { return legs; } }
        public ReadOnlyCollection<string> EnabledDlcs { get { return dlcs; } }
        public SupplyRouteSeason Season { get; private set; }
        public int EscortStrength { get; private set; }
        public int DailySupplyCost { get; private set; }

        public CaravanSupplyLineAndAmbushRiskModel(IEnumerable<CaravanSupplyRouteLeg> route,
            SupplyRouteSeason season, int escortStrength, int dailySupplyCost, IEnumerable<string> enabledDlcs)
        {
            if (route == null) throw new ArgumentNullException("route");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (!Enum.IsDefined(typeof(SupplyRouteSeason), season)) throw new ArgumentOutOfRangeException("season");
            CaravanSupplyRouteLeg.Range(escortStrength, 0, 1000, "escortStrength");
            CaravanSupplyRouteLeg.Range(dailySupplyCost, 0, 1000000, "dailySupplyCost");
            List<CaravanSupplyRouteLeg> copy = new List<CaravanSupplyRouteLeg>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            HashSet<int> tiles = new HashSet<int>();
            foreach (CaravanSupplyRouteLeg leg in route)
            {
                if (leg == null || copy.Count >= 100) throw new ArgumentException("Invalid or excessive route legs.", "route");
                if (!ids.Add(leg.Id)) throw new ArgumentException("Duplicate route leg ID.", "route");
                if (copy.Count == 0) tiles.Add(leg.FromTile);
                else if (copy[copy.Count - 1].ToTile != leg.FromTile) throw new ArgumentException("Disconnected route.", "route");
                if (!tiles.Add(leg.ToTile)) throw new ArgumentException("Route revisits a tile.", "route");
                copy.Add(leg);
            }
            if (copy.Count == 0) throw new ArgumentException("Empty route.", "route");
            HashSet<string> selected = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in enabledDlcs)
            {
                if (String.IsNullOrWhiteSpace(dlc) || Array.IndexOf(DlcNames, dlc) < 0)
                    throw new ArgumentException("Unknown or empty DLC.", "enabledDlcs");
                if (!selected.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
            }
            List<string> ordered = new List<string>();
            foreach (string dlc in DlcNames) if (selected.Contains(dlc)) ordered.Add(dlc);
            legs = copy.AsReadOnly(); dlcs = ordered.AsReadOnly();
            Season = season; EscortStrength = escortStrength; DailySupplyCost = dailySupplyCost;
        }

        // Difficulty 0..200; seasonal contribution is 25% in summer and 100% in winter.
        public int DifficultyAt(int index)
        {
            CaravanSupplyRouteLeg leg = GetLeg(index);
            int factor = Season == SupplyRouteSeason.Winter ? 100 : Season == SupplyRouteSeason.Summer ? 25 : 50;
            return leg.TerrainDifficulty + (leg.SeasonalDifficulty * factor + 99) / 100;
        }
        // Hundredths of a day: 10 distance units/day before difficulty, rounded upward.
        public long TravelHundredthsAt(int index)
        {
            CaravanSupplyRouteLeg leg = GetLeg(index);
            return ((long)leg.Distance * (100 + DifficultyAt(index)) + 9) / 10;
        }
        // Per-leg probability in basis points, capped at 95%; escort reduces daily risk.
        public int EncounterBasisPointsAt(int index)
        {
            CaravanSupplyRouteLeg leg = GetLeg(index);
            long daily = Math.Max(0, leg.Threat * 80 + DifficultyAt(index) * 10 - EscortStrength * 10);
            long risk = (daily * TravelHundredthsAt(index) + 99) / 100;
            return (int)Math.Min(9500L, risk);
        }
        public long TotalTravelHundredths
        {
            get { long total = 0; for (int i = 0; i < legs.Count; i++) total += TravelHundredthsAt(i); return total; }
        }
        // Expected number of encounters multiplied by 10,000, not a probability.
        public int ExpectedEncounterBasisPoints
        {
            get { int total = 0; for (int i = 0; i < legs.Count; i++) total += EncounterBasisPointsAt(i); return total; }
        }
        // Independent leg opportunities; probability of at least one encounter, in basis points.
        public int AnyEncounterBasisPoints
        {
            get
            {
                decimal survival = 1m;
                for (int i = 0; i < legs.Count; i++) survival *= (10000m - EncounterBasisPointsAt(i)) / 10000m;
                return (int)Decimal.Round((1m - survival) * 10000m, 0, MidpointRounding.AwayFromZero);
            }
        }
        // Retrace the route through this leg; includes return supplies and per-distance charges.
        // This estimates cost only; it does not assert available funds or a guaranteed safe escape.
        public long SafeWithdrawalCostAt(int index)
        {
            GetLeg(index);
            long charges = 0, time = 0;
            for (int i = 0; i <= index; i++)
            {
                charges += (long)legs[i].Distance * legs[i].EscapeCostPerDistance;
                time += TravelHundredthsAt(i);
            }
            return charges + (time * DailySupplyCost + 99) / 100;
        }
        private CaravanSupplyRouteLeg GetLeg(int index)
        {
            if (index < 0 || index >= legs.Count) throw new ArgumentOutOfRangeException("index");
            return legs[index];
        }

        public string IntegrityDigest { get { return Hash(CanonicalXml(null)); } }
        public string ToXml() { return CanonicalXml(IntegrityDigest); }
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string CanonicalXml(string digest)
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("CaravanSupplyLine");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("season", Season.ToString());
                writer.WriteAttributeString("escort", Number(EscortStrength));
                writer.WriteAttributeString("dailySupply", Number(DailySupplyCost));
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                foreach (CaravanSupplyRouteLeg leg in legs)
                {
                    writer.WriteStartElement("Leg");
                    writer.WriteAttributeString("id", leg.Id);
                    writer.WriteAttributeString("from", Number(leg.FromTile));
                    writer.WriteAttributeString("to", Number(leg.ToTile));
                    writer.WriteAttributeString("distance", Number(leg.Distance));
                    writer.WriteAttributeString("terrain", Number(leg.TerrainDifficulty));
                    writer.WriteAttributeString("seasonal", Number(leg.SeasonalDifficulty));
                    writer.WriteAttributeString("threat", Number(leg.Threat));
                    writer.WriteAttributeString("escape", Number(leg.EscapeCostPerDistance));
                    writer.WriteEndElement();
                }
                foreach (string dlc in dlcs) { writer.WriteStartElement("Dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                writer.WriteEndElement();
            }
            return text.ToString();
        }
        private static string Hash(string text)
        {
            byte[] bytes;
            using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            StringBuilder result = new StringBuilder(64);
            foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return result.ToString();
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new InvalidDataException("Unexpected attributes or namespace.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new InvalidDataException("Missing attribute: " + name);
        }
        private static int ParseInt(XmlElement element, string name)
        {
            string text = element.GetAttribute(name);
            int value;
            if (!Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) || Number(value) != text)
                throw new InvalidDataException("Invalid integer: " + name);
            return value;
        }
        public static CaravanSupplyLineAndAmbushRiskModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 1000000) throw new InvalidDataException("Invalid XML length.");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "CaravanSupplyLine") throw new InvalidDataException("Invalid root.");
            Attributes(root, "version", "season", "escort", "dailySupply", "sha256");
            if (root.GetAttribute("version") != "1") throw new InvalidDataException("Invalid version.");
            SupplyRouteSeason season;
            string seasonText = root.GetAttribute("season");
            if (!Enum.TryParse<SupplyRouteSeason>(seasonText, false, out season) || !Enum.IsDefined(typeof(SupplyRouteSeason), season) || season.ToString() != seasonText)
                throw new InvalidDataException("Invalid season.");
            List<CaravanSupplyRouteLeg> route = new List<CaravanSupplyRouteLeg>();
            List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new InvalidDataException("Unexpected XML node or nested content.");
                if (e.Name == "Leg")
                {
                    Attributes(e, "id", "from", "to", "distance", "terrain", "seasonal", "threat", "escape");
                    route.Add(new CaravanSupplyRouteLeg(e.GetAttribute("id"), ParseInt(e, "from"), ParseInt(e, "to"), ParseInt(e, "distance"), ParseInt(e, "terrain"), ParseInt(e, "seasonal"), ParseInt(e, "threat"), ParseInt(e, "escape")));
                }
                else if (e.Name == "Dlc") { Attributes(e, "name"); dlcs.Add(e.GetAttribute("name")); }
                else throw new InvalidDataException("Unknown element.");
            }
            CaravanSupplyLineAndAmbushRiskModel model = new CaravanSupplyLineAndAmbushRiskModel(route, season, ParseInt(root, "escort"), ParseInt(root, "dailySupply"), dlcs);
            if (!String.Equals(root.GetAttribute("sha256"), model.IntegrityDigest, StringComparison.Ordinal)) throw new InvalidDataException("Integrity digest mismatch.");
            return model;
        }
    }
}
