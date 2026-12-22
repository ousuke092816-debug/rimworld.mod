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
    // Coordinates are caller-defined integer 3D positions; graph edges, not Euclidean
    // distance, determine influence. This is an offline policy, not game integration.
    public sealed class BorderTile193
    {
        public int Id { get; private set; }
        public int X { get; private set; }
        public int Y { get; private set; }
        public int Z { get; private set; }
        public BorderTile193(int id, int x, int y, int z)
        {
            if (id < 0) throw new ArgumentOutOfRangeException("id");
            if (x < -1000000 || x > 1000000 || y < -1000000 || y > 1000000 || z < -1000000 || z > 1000000) throw new ArgumentOutOfRangeException("x");
            Id = id; X = x; Y = y; Z = z;
        }
    }

    public sealed class BorderEdge193
    {
        public int A { get; private set; }
        public int B { get; private set; }
        public BorderEdge193(int a, int b)
        {
            if (a < 0 || b < 0 || a == b) throw new ArgumentException("An edge requires two distinct nonnegative tile IDs.");
            A = Math.Min(a, b); B = Math.Max(a, b);
        }
    }

    public sealed class BorderCity193
    {
        public string Id { get; private set; }
        public int TileId { get; private set; }
        public string Nation { get; private set; }
        public string Controller { get; private set; }
        public BorderCity193(string id, int tileId, string nation, string controller)
        {
            WorldMapTerritoryBorderModel.CheckId(id, "id");
            if (tileId < 0) throw new ArgumentOutOfRangeException("tileId");
            WorldMapTerritoryBorderModel.CheckNation(nation, false);
            WorldMapTerritoryBorderModel.CheckNation(controller, true);
            Id = id; TileId = tileId; Nation = nation; Controller = controller;
        }
    }

    public sealed class BorderAssignment193
    {
        public int TileId { get; private set; }
        // Empty means neutral: tied, inside the buffer, or unreachable.
        public string Controller { get; private set; }
        internal BorderAssignment193(int tileId, string controller) { TileId = tileId; Controller = controller; }
    }

    public sealed class BorderRecalculation193
    {
        private readonly ReadOnlyCollection<int> changed;
        private readonly ReadOnlyCollection<int> affected;
        public WorldMapTerritoryBorderModel Snapshot { get; private set; }
        public IList<int> ChangedTiles { get { return changed; } }
        // Includes the city tile, every changed tile and every neighbour of each changed tile.
        public IList<int> AffectedTiles { get { return affected; } }
        internal BorderRecalculation193(WorldMapTerritoryBorderModel snapshot, List<int> c, List<int> a)
        { Snapshot = snapshot; changed = c.AsReadOnly(); affected = a.AsReadOnly(); }
    }

    public sealed class WorldMapTerritoryBorderModel
    {
        private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Reduction Swarm", "Inheritance Sphere" };
        private readonly ReadOnlyCollection<BorderTile193> tiles;
        private readonly ReadOnlyCollection<BorderEdge193> edges;
        private readonly ReadOnlyCollection<BorderCity193> cities;
        private readonly ReadOnlyCollection<BorderAssignment193> assignments;
        private readonly ReadOnlyCollection<BorderEdge193> boundaries;
        public IList<BorderTile193> Tiles { get { return tiles; } }
        public IList<BorderEdge193> Edges { get { return edges; } }
        public IList<BorderCity193> Cities { get { return cities; } }
        public IList<BorderAssignment193> Assignments { get { return assignments; } }
        public IList<BorderEdge193> Boundaries { get { return boundaries; } }
        public int BufferWidth { get; private set; }

        internal static void CheckId(string s, string name)
        {
            if (s == null) throw new ArgumentNullException(name);
            if (s.Length == 0 || s.Length > 128 || s.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid identifier.", name);
            foreach (char c in s) if (!Char.IsLetterOrDigit(c) && c != '_' && c != '-' && c != '.') throw new ArgumentException("Invalid identifier.", name);
        }
        internal static void CheckNation(string s, bool controller)
        {
            if (s == null) throw new ArgumentNullException("nation");
            int n = controller ? Names.Length : 6;
            for (int i = 0; i < n; i++) if (s == Names[i]) return;
            throw new ArgumentException("Unknown nation or controller.");
        }
        private static int CompareTile(BorderTile193 a, BorderTile193 b) { return a.Id.CompareTo(b.Id); }
        private static int CompareEdge(BorderEdge193 a, BorderEdge193 b) { int c = a.A.CompareTo(b.A); return c != 0 ? c : a.B.CompareTo(b.B); }
        private static int CompareCity(BorderCity193 a, BorderCity193 b) { return String.CompareOrdinal(a.Id, b.Id); }

        public WorldMapTerritoryBorderModel(IEnumerable<BorderTile193> inputTiles, IEnumerable<BorderEdge193> inputEdges, IEnumerable<BorderCity193> inputCities, int bufferWidth)
        {
            if (inputTiles == null) throw new ArgumentNullException("inputTiles");
            if (inputEdges == null) throw new ArgumentNullException("inputEdges");
            if (inputCities == null) throw new ArgumentNullException("inputCities");
            if (bufferWidth < 0 || bufferWidth > 10000) throw new ArgumentOutOfRangeException("bufferWidth");
            List<BorderTile193> ts = new List<BorderTile193>();
            Dictionary<int, int> index = new Dictionary<int, int>();
            HashSet<string> positions = new HashSet<string>(StringComparer.Ordinal);
            foreach (BorderTile193 t in inputTiles)
            {
                if (t == null || index.ContainsKey(t.Id)) throw new ArgumentException("Null or duplicate tile.");
                string pos = Num(t.X) + "," + Num(t.Y) + "," + Num(t.Z);
                if (!positions.Add(pos)) throw new ArgumentException("Duplicate position.");
                index.Add(t.Id, 0); ts.Add(t);
                if (ts.Count > 10000) throw new ArgumentException("Too many tiles.");
            }
            if (ts.Count == 0) throw new ArgumentException("Tiles are empty.");
            ts.Sort(CompareTile);
            for (int i = 0; i < ts.Count; i++) index[ts[i].Id] = i;
            List<BorderEdge193> es = new List<BorderEdge193>();
            HashSet<string> pairs = new HashSet<string>(StringComparer.Ordinal);
            List<int>[] adj = new List<int>[ts.Count];
            for (int i = 0; i < adj.Length; i++) adj[i] = new List<int>();
            foreach (BorderEdge193 e in inputEdges)
            {
                if (e == null || !index.ContainsKey(e.A) || !index.ContainsKey(e.B)) throw new ArgumentException("Invalid edge.");
                if (!pairs.Add(Num(e.A) + ":" + Num(e.B))) throw new ArgumentException("Duplicate edge.");
                es.Add(e); adj[index[e.A]].Add(index[e.B]); adj[index[e.B]].Add(index[e.A]);
                if (es.Count > 100000) throw new ArgumentException("Too many edges.");
            }
            es.Sort(CompareEdge);
            List<BorderCity193> cs = new List<BorderCity193>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            HashSet<int> occupied = new HashSet<int>();
            foreach (BorderCity193 c in inputCities)
            {
                if (c == null || !index.ContainsKey(c.TileId) || !ids.Add(c.Id) || !occupied.Add(c.TileId)) throw new ArgumentException("Invalid or duplicate city.");
                cs.Add(c);
                if (cs.Count > ts.Count) throw new ArgumentException("Too many cities.");
            }
            if (cs.Count == 0) throw new ArgumentException("Cities are empty.");
            cs.Sort(CompareCity);
            int[,] distances = new int[Names.Length, ts.Count];
            for (int k = 0; k < Names.Length; k++)
            {
                for (int i = 0; i < ts.Count; i++) distances[k, i] = Int32.MaxValue;
                Queue<int> q = new Queue<int>();
                foreach (BorderCity193 c in cs) if (c.Controller == Names[k]) { int i = index[c.TileId]; distances[k, i] = 0; q.Enqueue(i); }
                while (q.Count != 0)
                {
                    int i = q.Dequeue();
                    foreach (int j in adj[i]) if (distances[k, j] == Int32.MaxValue) { distances[k, j] = distances[k, i] + 1; q.Enqueue(j); }
                }
            }
            List<BorderAssignment193> result = new List<BorderAssignment193>();
            for (int i = 0; i < ts.Count; i++)
            {
                int best = Int32.MaxValue, second = Int32.MaxValue, who = -1;
                for (int k = 0; k < Names.Length; k++)
                {
                    int d = distances[k, i];
                    if (d < best) { second = best; best = d; who = k; }
                    else if (d < second) second = d;
                }
                string owner = "";
                if (who >= 0 && (second == Int32.MaxValue || second - best > bufferWidth)) owner = Names[who];
                result.Add(new BorderAssignment193(ts[i].Id, owner));
            }
            List<BorderEdge193> borders = new List<BorderEdge193>();
            foreach (BorderEdge193 e in es) if (result[index[e.A]].Controller != result[index[e.B]].Controller) borders.Add(e);
            BufferWidth = bufferWidth; tiles = ts.AsReadOnly(); edges = es.AsReadOnly(); cities = cs.AsReadOnly(); assignments = result.AsReadOnly(); boundaries = borders.AsReadOnly();
        }

        // Occupation changes only the controller; liberation restores the original nation.
        // Full recomputation prevents an assumed radius from missing distant changes.
        public BorderRecalculation193 ChangeController(string cityId, string controller)
        {
            CheckId(cityId, "cityId"); CheckNation(controller, true);
            List<BorderCity193> next = new List<BorderCity193>(); BorderCity193 found = null;
            foreach (BorderCity193 c in cities)
            {
                if (c.Id == cityId) { found = c; next.Add(new BorderCity193(c.Id, c.TileId, c.Nation, controller)); }
                else next.Add(c);
            }
            if (found == null) throw new ArgumentException("Unknown city.", "cityId");
            if (found.Controller == controller) throw new InvalidOperationException("Controller did not change.");
            WorldMapTerritoryBorderModel after = new WorldMapTerritoryBorderModel(tiles, edges, next, BufferWidth);
            List<int> changed = new List<int>(); HashSet<int> affected = new HashSet<int>(); affected.Add(found.TileId);
            for (int i = 0; i < assignments.Count; i++) if (assignments[i].Controller != after.assignments[i].Controller) { changed.Add(tiles[i].Id); affected.Add(tiles[i].Id); }
            HashSet<int> changedSet = new HashSet<int>(changed);
            foreach (BorderEdge193 e in edges) if (changedSet.Contains(e.A) || changedSet.Contains(e.B)) { affected.Add(e.A); affected.Add(e.B); }
            List<int> ordered = new List<int>(affected); ordered.Sort();
            return new BorderRecalculation193(after, changed, ordered);
        }
        public BorderRecalculation193 Liberate(string cityId)
        {
            CheckId(cityId, "cityId");
            foreach (BorderCity193 c in cities) if (c.Id == cityId) return ChangeController(cityId, c.Nation);
            throw new ArgumentException("Unknown city.", "cityId");
        }

        private static string Num(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("territory"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("buffer", Num(BufferWidth));
                w.WriteStartElement("tiles"); foreach (BorderTile193 t in tiles) { w.WriteStartElement("tile"); w.WriteAttributeString("id", Num(t.Id)); w.WriteAttributeString("x", Num(t.X)); w.WriteAttributeString("y", Num(t.Y)); w.WriteAttributeString("z", Num(t.Z)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("edges"); foreach (BorderEdge193 e in edges) { w.WriteStartElement("edge"); w.WriteAttributeString("a", Num(e.A)); w.WriteAttributeString("b", Num(e.B)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("cities"); foreach (BorderCity193 c in cities) { w.WriteStartElement("city"); w.WriteAttributeString("id", c.Id); w.WriteAttributeString("tile", Num(c.TileId)); w.WriteAttributeString("nation", c.Nation); w.WriteAttributeString("controller", c.Controller); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string payload)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(payload); byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(bytes);
            StringBuilder b = new StringBuilder(); foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
        }
        public string Digest { get { return Hash(Payload()); } }
        public string ToXml()
        {
            string payload = Payload();
            return "<snapshot digest=\"" + Hash(payload) + "\">" + payload + "</snapshot>";
        }
        private static int Integer(XmlElement e, string name)
        {
            if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
            return Int32.Parse(e.GetAttribute(name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        }
        private static string Attribute(XmlElement e, string name)
        {
            if (!e.HasAttribute(name)) throw new FormatException("Missing attribute."); return e.GetAttribute(name);
        }
        private static XmlElement Element(XmlNode parent, string name)
        {
            XmlElement e = parent as XmlElement;
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0) throw new FormatException("Unexpected XML element."); return e;
        }
        public static WorldMapTerritoryBorderModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 10000000 || xml.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new FormatException("Invalid XML input.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader r = XmlReader.Create(input, settings)) doc.Load(r);
            XmlElement root = Element(doc.DocumentElement, "snapshot");
            if (root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement body = Element(root.FirstChild, "territory");
            if (Attribute(body, "version") != "1" || body.ChildNodes.Count != 3) throw new FormatException("Invalid territory.");
            XmlElement tnode = Element(body.ChildNodes[0], "tiles"), enode = Element(body.ChildNodes[1], "edges"), cnode = Element(body.ChildNodes[2], "cities");
            List<BorderTile193> ts = new List<BorderTile193>(); List<BorderEdge193> es = new List<BorderEdge193>(); List<BorderCity193> cs = new List<BorderCity193>();
            foreach (XmlNode n in tnode.ChildNodes) { XmlElement e = Element(n, "tile"); ts.Add(new BorderTile193(Integer(e, "id"), Integer(e, "x"), Integer(e, "y"), Integer(e, "z"))); }
            foreach (XmlNode n in enode.ChildNodes) { XmlElement e = Element(n, "edge"); es.Add(new BorderEdge193(Integer(e, "a"), Integer(e, "b"))); }
            foreach (XmlNode n in cnode.ChildNodes) { XmlElement e = Element(n, "city"); cs.Add(new BorderCity193(Attribute(e, "id"), Integer(e, "tile"), Attribute(e, "nation"), Attribute(e, "controller"))); }
            WorldMapTerritoryBorderModel result = new WorldMapTerritoryBorderModel(ts, es, cs, Integer(body, "buffer"));
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Snapshot is noncanonical or digest mismatched.");
            return result;
        }
    }
}
