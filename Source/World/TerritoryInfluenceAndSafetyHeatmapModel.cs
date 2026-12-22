using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World.Heatmap
{
    public enum TerritorySafety { Warzone, Alert, Safe }

    public sealed class TerritoryTile
    {
        private readonly ReadOnlyCollection<int> neighbors;
        public int Id { get; private set; }
        public IList<int> Neighbors { get { return neighbors; } }
        public string Nation { get; private set; }
        public int Strength { get; private set; }
        public int Damage { get; private set; }
        public bool Besieged { get; private set; }
        public TerritoryTile(int id, IEnumerable<int> neighbors, string nation, int strength, int damage, bool besieged)
        {
            if (id < 0) throw new ArgumentOutOfRangeException("id");
            if (neighbors == null) throw new ArgumentNullException("neighbors");
            if (strength < 0 || strength > 100) throw new ArgumentOutOfRangeException("strength");
            if (damage < 0 || damage > 100) throw new ArgumentOutOfRangeException("damage");
            if (nation == null) throw new ArgumentNullException("nation");
            if (nation.Length != 0 && !TerritoryInfluenceAndSafetyHeatmapModel.IsNation(nation)) throw new ArgumentException("Invalid nation.", "nation");
            if ((nation.Length == 0) != (strength == 0)) throw new ArgumentException("A source needs a nation and positive strength.");
            List<int> n = new List<int>(); HashSet<int> seen = new HashSet<int>();
            foreach (int v in neighbors) { if (v < 0 || v == id || !seen.Add(v)) throw new ArgumentException("Invalid neighbor.", "neighbors"); n.Add(v); }
            n.Sort(); Id = id; this.neighbors = n.AsReadOnly(); Nation = nation; Strength = strength; Damage = damage; Besieged = besieged;
        }
    }

    public sealed class TerritoryTileResult
    {
        private readonly ReadOnlyDictionary<string, int> influence;
        public int Id { get; private set; }
        public IDictionary<string, int> Influence { get { return influence; } }
        public string Nation { get; private set; }
        public int SafetyScore { get; private set; }
        public TerritorySafety Safety { get; private set; }
        internal TerritoryTileResult(int id, IDictionary<string, int> values, string nation, int score)
        { Id = id; influence = new ReadOnlyDictionary<string, int>(values); Nation = nation; SafetyScore = score; Safety = score >= 70 ? TerritorySafety.Safe : score >= 40 ? TerritorySafety.Alert : TerritorySafety.Warzone; }
    }

    // Influence loses 10 per edge. Siege adds damage; recovery removes it after liberation.
    public sealed class TerritoryInfluenceAndSafetyHeatmapModel
    {
        public const int SchemaVersion = 9;
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private readonly ReadOnlyCollection<TerritoryTile> tiles;
        private readonly ReadOnlyCollection<string> dlcs;
        public IList<TerritoryTile> Tiles { get { return tiles; } }
        public IList<string> Dlcs { get { return dlcs; } }
        internal static bool IsNation(string value) { return Array.IndexOf(Nations, value) >= 0; }
        public TerritoryInfluenceAndSafetyHeatmapModel(IEnumerable<TerritoryTile> tiles, IEnumerable<string> dlcs)
        {
            if (tiles == null) throw new ArgumentNullException("tiles");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<TerritoryTile> t = new List<TerritoryTile>(); Dictionary<int, TerritoryTile> ids = new Dictionary<int, TerritoryTile>();
            foreach (TerritoryTile tile in tiles) { if (tile == null || ids.ContainsKey(tile.Id)) throw new ArgumentException("Null or duplicate tile.", "tiles"); ids.Add(tile.Id, tile); t.Add(tile); }
            if (t.Count == 0) throw new ArgumentException("Tiles cannot be empty.", "tiles");
            foreach (TerritoryTile tile in t) foreach (int n in tile.Neighbors) { if (!ids.ContainsKey(n) || !ids[n].Neighbors.Contains(tile.Id)) throw new ArgumentException("Edges must exist and be reciprocal.", "tiles"); }
            t.Sort(delegate(TerritoryTile a, TerritoryTile b) { return a.Id.CompareTo(b.Id); });
            List<string> d = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string v in dlcs) { if (v != "Royalty" && v != "Ideology" && v != "Biotech" && v != "Odyssey") throw new ArgumentException("Invalid DLC.", "dlcs"); if (!seen.Add(v)) throw new ArgumentException("Duplicate DLC.", "dlcs"); d.Add(v); }
            d.Sort(StringComparer.Ordinal); this.tiles = t.AsReadOnly(); this.dlcs = d.AsReadOnly();
        }
        public IList<TerritoryTileResult> Calculate()
        {
            Dictionary<int, int[]> values = new Dictionary<int, int[]>(); Dictionary<int, TerritoryTile> byId = new Dictionary<int, TerritoryTile>();
            foreach (TerritoryTile t in tiles) { values.Add(t.Id, new int[6]); byId.Add(t.Id, t); }
            for (int i = 0; i < 6; i++) {
                Queue<int> q = new Queue<int>();
                foreach (TerritoryTile t in tiles) if (t.Nation == Nations[i]) { values[t.Id][i] = t.Strength; q.Enqueue(t.Id); }
                while (q.Count > 0) { int id = q.Dequeue(); int next = values[id][i] - 10; if (next <= 0) continue; foreach (int n in byId[id].Neighbors) if (next > values[n][i]) { values[n][i] = next; q.Enqueue(n); } }
            }
            List<TerritoryTileResult> result = new List<TerritoryTileResult>();
            foreach (TerritoryTile t in tiles) { int best = 0, second = 0; string owner = ""; Dictionary<string, int> v = new Dictionary<string, int>(StringComparer.Ordinal);
                for (int i = 0; i < 6; i++) { int x = values[t.Id][i]; v.Add(Nations[i], x); if (x > best) { second = best; best = x; owner = Nations[i]; } else if (x > second) second = x; }
                int score = Math.Max(0, best - second - t.Damage); result.Add(new TerritoryTileResult(t.Id, v, owner, score)); }
            return result.AsReadOnly();
        }
        public TerritoryInfluenceAndSafetyHeatmapModel SetSiege(int id, bool besieged)
        { return Change(id, besieged, 0, false); }
        public TerritoryInfluenceAndSafetyHeatmapModel Advance(int id, int amount)
        { if (amount < 1 || amount > 100) throw new ArgumentOutOfRangeException("amount"); return Change(id, false, amount, true); }
        private TerritoryInfluenceAndSafetyHeatmapModel Change(int id, bool siege, int amount, bool advance)
        {
            bool found = false; List<TerritoryTile> updated = new List<TerritoryTile>();
            foreach (TerritoryTile t in tiles) { if (t.Id != id) { updated.Add(t); continue; } found = true; bool s = advance ? t.Besieged : siege; int damage = advance ? (s ? Math.Min(100, t.Damage + amount) : Math.Max(0, t.Damage - amount)) : t.Damage; updated.Add(new TerritoryTile(t.Id, t.Neighbors, t.Nation, t.Strength, damage, s)); }
            if (!found) throw new ArgumentOutOfRangeException("id"); return new TerritoryInfluenceAndSafetyHeatmapModel(updated, dlcs);
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings)) { w.WriteStartElement("Heatmap"); w.WriteAttributeString("schema", "9");
                foreach (string d in dlcs) { w.WriteStartElement("Dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (TerritoryTile t in tiles) { w.WriteStartElement("Tile"); w.WriteAttributeString("id", XmlConvert.ToString(t.Id)); w.WriteAttributeString("nation", t.Nation); w.WriteAttributeString("strength", XmlConvert.ToString(t.Strength)); w.WriteAttributeString("damage", XmlConvert.ToString(t.Damage)); w.WriteAttributeString("besieged", XmlConvert.ToString(t.Besieged)); foreach (int n in t.Neighbors) { w.WriteStartElement("Neighbor"); w.WriteAttributeString("id", XmlConvert.ToString(n)); w.WriteEndElement(); } w.WriteEndElement(); } w.WriteEndElement(); }
            return b.ToString();
        }
        public string Digest() { using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte v in bytes) b.Append(v.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); } }
        public string ToXml() { return "<Envelope digest=\"" + Digest() + "\">" + Payload() + "</Envelope>"; }
        private static void Attributes(XmlElement e, params string[] names)
        { if (e.NamespaceURI.Length != 0 || e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes."); foreach (string n in names) if (!e.HasAttribute(n)) throw new FormatException("Missing attribute."); }
        private static IEnumerable<XmlElement> Children(XmlElement e)
        { foreach (XmlNode n in e.ChildNodes) { XmlElement child = n as XmlElement; if (child == null) throw new FormatException("Unexpected XML node."); yield return child; } }
        private static int Number(string s) { int n; if (!Int32.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n.ToString(CultureInfo.InvariantCulture) != s) throw new FormatException("Invalid integer."); return n; }
        public static TerritoryInfluenceAndSafetyHeatmapModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "Envelope") throw new FormatException("Invalid envelope."); Attributes(root, "digest");
            XmlElement payload = null; foreach (XmlElement e in Children(root)) { if (payload != null || e.Name != "Heatmap") throw new FormatException("Invalid payload."); payload = e; }
            if (payload == null) throw new FormatException("Missing payload."); Attributes(payload, "schema"); if (payload.GetAttribute("schema") != "9") throw new FormatException("Invalid schema.");
            List<string> d = new List<string>(); List<TerritoryTile> t = new List<TerritoryTile>();
            foreach (XmlElement e in Children(payload)) { if (e.Name == "Dlc") { Attributes(e, "name"); foreach (XmlElement ignored in Children(e)) throw new FormatException("Unexpected child."); d.Add(e.GetAttribute("name")); }
                else if (e.Name == "Tile") { Attributes(e, "id", "nation", "strength", "damage", "besieged"); List<int> n = new List<int>(); foreach (XmlElement c in Children(e)) { if (c.Name != "Neighbor") throw new FormatException("Unexpected child."); Attributes(c, "id"); foreach (XmlElement ignored in Children(c)) throw new FormatException("Unexpected child."); n.Add(Number(c.GetAttribute("id"))); } string s = e.GetAttribute("besieged"); if (s != "true" && s != "false") throw new FormatException("Invalid boolean."); t.Add(new TerritoryTile(Number(e.GetAttribute("id")), n, e.GetAttribute("nation"), Number(e.GetAttribute("strength")), Number(e.GetAttribute("damage")), s == "true")); }
                else throw new FormatException("Unknown key."); }
            TerritoryInfluenceAndSafetyHeatmapModel model = new TerritoryInfluenceAndSafetyHeatmapModel(t, d); if (root.GetAttribute("digest") != model.Digest()) throw new FormatException("Digest mismatch."); return model;
        }
    }
}
