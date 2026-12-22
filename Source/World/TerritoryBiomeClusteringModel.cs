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
    // Distances are caller-supplied non-negative integer units, not native world distances.
    // All scores and thresholds are explicit planning inputs; no game state is changed.
    public sealed class TerritoryProfile
    {
        public string Culture { get; private set; }
        public string Biome { get; private set; }
        public int CapitalTile { get; private set; }
        public int Elevation { get; private set; }
        public bool Coast { get; private set; }
        public bool River { get; private set; }

        public TerritoryProfile(string culture, string biome, int capitalTile, int elevation, bool coast, bool river)
        {
            TerritoryBiomeClusteringModel.CheckText(culture, "culture");
            TerritoryBiomeClusteringModel.CheckText(biome, "biome");
            if (capitalTile < 0) throw new ArgumentOutOfRangeException("capitalTile");
            if (elevation < -10000 || elevation > 10000) throw new ArgumentOutOfRangeException("elevation");
            Culture = culture; Biome = biome; CapitalTile = capitalTile; Elevation = elevation; Coast = coast; River = river;
        }
    }

    public sealed class TerritoryTile
    {
        private readonly ReadOnlyCollection<int> distances;
        public int Id { get; private set; }
        public string Biome { get; private set; }
        public int Elevation { get; private set; }
        public bool Coast { get; private set; }
        public bool River { get; private set; }
        // Ordered by the model's canonical culture order, not by input order.
        public IList<int> Distances { get { return distances; } }

        public TerritoryTile(int id, string biome, int elevation, bool coast, bool river, IEnumerable<int> capitalDistances)
        {
            TerritoryBiomeClusteringModel.CheckText(biome, "biome");
            if (id < 0) throw new ArgumentOutOfRangeException("id");
            if (elevation < -10000 || elevation > 10000) throw new ArgumentOutOfRangeException("elevation");
            if (capitalDistances == null) throw new ArgumentNullException("capitalDistances");
            List<int> values = new List<int>(capitalDistances);
            if (values.Count != 6) throw new ArgumentException("Exactly six distances are required.", "capitalDistances");
            foreach (int value in values) if (value < 0 || value > 1000000) throw new ArgumentOutOfRangeException("capitalDistances");
            Id = id; Biome = biome; Elevation = elevation; Coast = coast; River = river;
            distances = values.AsReadOnly();
        }
    }

    public enum TerritorySafety { Unsafe = 0, Low = 1, Moderate = 2, High = 3 }

    public sealed class TerritoryAssignment
    {
        private readonly ReadOnlyCollection<int> scores;
        public int TileId { get; private set; }
        // Null denotes a neutral border, never a seventh culture.
        public string Culture { get; private set; }
        public TerritorySafety Safety { get; private set; }
        public IList<int> Scores { get { return scores; } }
        internal TerritoryAssignment(int tileId, string culture, TerritorySafety safety, int[] values)
        {
            TileId = tileId; Culture = culture; Safety = safety;
            scores = new List<int>(values).AsReadOnly();
        }
    }

    public sealed class TerritorySnapshot
    {
        private readonly ReadOnlyCollection<TerritoryProfile> profiles;
        private readonly ReadOnlyCollection<TerritoryTile> tiles;
        private readonly ReadOnlyCollection<TerritoryAssignment> assignments;
        public IList<TerritoryProfile> Profiles { get { return profiles; } }
        public IList<TerritoryTile> Tiles { get { return tiles; } }
        public IList<TerritoryAssignment> Assignments { get { return assignments; } }
        public int MinimumCapitalDistance { get; private set; }
        public int NeutralMargin { get; private set; }
        public int HighDistance { get; private set; }
        public int ModerateDistance { get; private set; }
        public int LowDistance { get; private set; }
        internal TerritorySnapshot(List<TerritoryProfile> p, List<TerritoryTile> t, List<TerritoryAssignment> a, int min, int margin, int high, int moderate, int low)
        {
            profiles = p.AsReadOnly(); tiles = t.AsReadOnly(); assignments = a.AsReadOnly();
            MinimumCapitalDistance = min; NeutralMargin = margin; HighDistance = high; ModerateDistance = moderate; LowDistance = low;
        }
    }

    public static class TerritoryBiomeClusteringModel
    {
        private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        public static IList<string> CultureOrder { get { return Array.AsReadOnly((string[])Names.Clone()); } }

        internal static void CheckText(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.Length == 0 || value.Length > 128 || value.Trim() != value || value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid identifier.", parameter);
            foreach (char c in value)
                if (!(char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid identifier.", parameter);
        }

        // Score = biome match 1000 + altitude proximity 0..200 + each matching water feature 100 - distance.
        // Neutral if the top-two score gap is at most the margin; capitals always belong to their culture.
        public static TerritorySnapshot Create(IEnumerable<TerritoryProfile> profiles, IEnumerable<TerritoryTile> tiles, int minimumCapitalDistance, int neutralMargin, int highDistance, int moderateDistance, int lowDistance)
        {
            if (profiles == null) throw new ArgumentNullException("profiles");
            if (tiles == null) throw new ArgumentNullException("tiles");
            if (minimumCapitalDistance < 1 || minimumCapitalDistance > 1000000) throw new ArgumentOutOfRangeException("minimumCapitalDistance");
            if (neutralMargin < 0 || neutralMargin > 1000000) throw new ArgumentOutOfRangeException("neutralMargin");
            if (highDistance < 0 || moderateDistance < highDistance || lowDistance < moderateDistance || lowDistance > 1000000) throw new ArgumentOutOfRangeException("highDistance");
            TerritoryProfile[] ordered = new TerritoryProfile[6];
            HashSet<int> capitals = new HashSet<int>();
            foreach (TerritoryProfile p in profiles)
            {
                if (p == null) throw new ArgumentException("Null profile.", "profiles");
                int index = Array.IndexOf(Names, p.Culture);
                if (index < 0 || ordered[index] != null || !capitals.Add(p.CapitalTile)) throw new ArgumentException("Unknown or duplicate culture or capital.", "profiles");
                ordered[index] = p;
            }
            for (int i = 0; i < 6; i++) if (ordered[i] == null) throw new ArgumentException("All six cultures are required.", "profiles");
            List<TerritoryTile> sorted = new List<TerritoryTile>();
            Dictionary<int, TerritoryTile> byId = new Dictionary<int, TerritoryTile>();
            foreach (TerritoryTile tile in tiles)
            {
                if (tile == null || byId.ContainsKey(tile.Id)) throw new ArgumentException("Null or duplicate tile.", "tiles");
                sorted.Add(tile); byId.Add(tile.Id, tile);
            }
            sorted.Sort(delegate(TerritoryTile a, TerritoryTile b) { return a.Id.CompareTo(b.Id); });
            for (int i = 0; i < 6; i++)
            {
                TerritoryTile capital;
                if (!byId.TryGetValue(ordered[i].CapitalTile, out capital)) throw new ArgumentException("Capital tile is missing.", "tiles");
                for (int j = 0; j < 6; j++)
                {
                    if (i == j && capital.Distances[j] != 0) throw new ArgumentException("Capital distance to itself must be zero.", "tiles");
                    if (i != j && capital.Distances[j] < minimumCapitalDistance) throw new ArgumentException("Capitals are too close.", "tiles");
                }
            }
            for (int i = 0; i < 6; i++) for (int j = i + 1; j < 6; j++)
                if (byId[ordered[i].CapitalTile].Distances[j] != byId[ordered[j].CapitalTile].Distances[i]) throw new ArgumentException("Capital distances must be symmetric.", "tiles");
            List<TerritoryAssignment> results = new List<TerritoryAssignment>();
            foreach (TerritoryTile tile in sorted)
            {
                int[] scores = new int[6]; int best = 0; int runner = int.MinValue; int capitalIndex = -1;
                for (int i = 0; i < 6; i++)
                {
                    if (tile.Id != ordered[i].CapitalTile && tile.Distances[i] == 0) throw new ArgumentException("Only a capital may have zero distance to itself.", "tiles");
                    int altitude = Math.Max(0, 200 - Math.Abs(tile.Elevation - ordered[i].Elevation));
                    scores[i] = (String.Equals(tile.Biome, ordered[i].Biome, StringComparison.Ordinal) ? 1000 : 0) + altitude + (tile.Coast == ordered[i].Coast ? 100 : 0) + (tile.River == ordered[i].River ? 100 : 0) - tile.Distances[i];
                    if (tile.Id == ordered[i].CapitalTile) capitalIndex = i;
                    if (i > 0 && scores[i] > scores[best]) best = i;
                }
                for (int i = 0; i < 6; i++) if (i != best && scores[i] > runner) runner = scores[i];
                bool neutral = capitalIndex < 0 && scores[best] - runner <= neutralMargin;
                int owner = capitalIndex >= 0 ? capitalIndex : best;
                int distance = tile.Distances[owner];
                TerritorySafety safety = neutral ? TerritorySafety.Unsafe : distance <= highDistance ? TerritorySafety.High : distance <= moderateDistance ? TerritorySafety.Moderate : distance <= lowDistance ? TerritorySafety.Low : TerritorySafety.Unsafe;
                results.Add(new TerritoryAssignment(tile.Id, neutral ? null : Names[owner], safety, scores));
            }
            return new TerritorySnapshot(new List<TerritoryProfile>(ordered), sorted, results, minimumCapitalDistance, neutralMargin, highDistance, moderateDistance, lowDistance);
        }

        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Flag(bool b) { return b ? "1" : "0"; }
        private static void Attribute(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static string Payload(TerritorySnapshot s)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("territory"); Attribute(w, "version", "1"); Attribute(w, "min", Number(s.MinimumCapitalDistance)); Attribute(w, "margin", Number(s.NeutralMargin)); Attribute(w, "high", Number(s.HighDistance)); Attribute(w, "moderate", Number(s.ModerateDistance)); Attribute(w, "low", Number(s.LowDistance));
                foreach (TerritoryProfile p in s.Profiles)
                {
                    w.WriteStartElement("profile"); Attribute(w, "culture", p.Culture); Attribute(w, "biome", p.Biome); Attribute(w, "capital", Number(p.CapitalTile)); Attribute(w, "elevation", Number(p.Elevation)); Attribute(w, "coast", Flag(p.Coast)); Attribute(w, "river", Flag(p.River)); w.WriteEndElement();
                }
                foreach (TerritoryTile t in s.Tiles)
                {
                    w.WriteStartElement("tile"); Attribute(w, "id", Number(t.Id)); Attribute(w, "biome", t.Biome); Attribute(w, "elevation", Number(t.Elevation)); Attribute(w, "coast", Flag(t.Coast)); Attribute(w, "river", Flag(t.River));
                    for (int i = 0; i < 6; i++) Attribute(w, "d" + Number(i), Number(t.Distances[i]));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
        }
        public static string Serialize(TerritorySnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            string payload = Payload(snapshot);
            return "<snapshot sha256=\"" + Hash(payload) + "\">" + payload + "</snapshot>";
        }
        private static int ParseInt(XmlElement e, string name) { return Int32.Parse(e.GetAttribute(name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }
        private static bool ParseBool(XmlElement e, string name)
        {
            string value = e.GetAttribute(name);
            if (value == "1") return true;
            if (value == "0") return false;
            throw new FormatException("Invalid boolean.");
        }
        public static TerritorySnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 16000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader text = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(text, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement payload = (XmlElement)root.FirstChild;
            if (payload.Name != "territory" || payload.GetAttribute("version") != "1") throw new FormatException("Invalid version.");
            List<TerritoryProfile> profiles = new List<TerritoryProfile>(); List<TerritoryTile> tiles = new List<TerritoryTile>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) throw new FormatException("Invalid child.");
                if (e.Name == "profile") profiles.Add(new TerritoryProfile(e.GetAttribute("culture"), e.GetAttribute("biome"), ParseInt(e, "capital"), ParseInt(e, "elevation"), ParseBool(e, "coast"), ParseBool(e, "river")));
                else if (e.Name == "tile")
                {
                    int[] distances = new int[6]; for (int i = 0; i < 6; i++) distances[i] = ParseInt(e, "d" + Number(i));
                    tiles.Add(new TerritoryTile(ParseInt(e, "id"), e.GetAttribute("biome"), ParseInt(e, "elevation"), ParseBool(e, "coast"), ParseBool(e, "river"), distances));
                }
                else throw new FormatException("Unknown child.");
            }
            TerritorySnapshot snapshot = Create(profiles, tiles, ParseInt(payload, "min"), ParseInt(payload, "margin"), ParseInt(payload, "high"), ParseInt(payload, "moderate"), ParseInt(payload, "low"));
            if (!String.Equals(Serialize(snapshot), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return snapshot;
        }
    }
}
