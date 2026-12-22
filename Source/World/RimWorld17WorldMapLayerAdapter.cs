using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum WorldMapLod { Macro, Regional, Tactical }
    public enum WorldMapRouteKind { Caravan, Supply }
    public enum WorldMapHitKind { None, City, Route, Convoy, Threat }

    // Tile indices refer to the host's surface grid. Radius is an angular distance
    // in radians, not a count of tiles. Geometry and spherical tessellation belong
    // to the host, which resolves tile centers and draws the resulting primitives.
    public struct WorldMapCity
    {
        public readonly string Id, Culture;
        public readonly int Tile, Tier;
        public WorldMapCity(string id, string culture, int tile, int tier)
        { Id = id; Culture = culture; Tile = tile; Tier = tier; }
    }
    public sealed class WorldMapRoute
    {
        private readonly int[] tiles;
        public string Id { get; private set; }
        public WorldMapRouteKind Kind { get; private set; }
        // -1 means no active convoy; otherwise it is an index into this route.
        public int ConvoyIndex { get; private set; }
        public int TileCount { get { return tiles.Length; } }
        public int TileAt(int index) { return tiles[index]; }
        public WorldMapRoute(string id, WorldMapRouteKind kind, int[] path, int convoyIndex)
        {
            WorldMapValidation.Id(id); if (kind != WorldMapRouteKind.Caravan && kind != WorldMapRouteKind.Supply) throw new ArgumentException("route kind");
            if (path == null || path.Length < 2 || path.Length > 4096) throw new ArgumentException("route path");
            if (convoyIndex < -1 || convoyIndex >= path.Length) throw new ArgumentOutOfRangeException("convoyIndex");
            tiles = (int[])path.Clone(); for (int i = 0; i < tiles.Length; i++) { WorldMapValidation.Tile(tiles[i]); if (i > 0 && tiles[i] == tiles[i - 1]) throw new ArgumentException("repeated adjacent tile"); }
            Id = id; Kind = kind; ConvoyIndex = convoyIndex;
        }
    }
    public struct WorldMapThreat
    {
        public readonly string Id;
        public readonly int CenterTile;
        public readonly double Radius, StartDegrees, SweepDegrees;
        public WorldMapThreat(string id, int centerTile, double radius, double startDegrees, double sweepDegrees)
        { Id = id; CenterTile = centerTile; Radius = radius; StartDegrees = startDegrees; SweepDegrees = sweepDegrees; }
    }
    public struct WorldMapRing
    {
        public readonly WorldMapCity City;
        public readonly double Radius;
        public readonly string ColorRgba;
        internal WorldMapRing(WorldMapCity city) { City = city; Radius = WorldMapPalette.Radius(city.Tier); ColorRgba = WorldMapPalette.Color(city.Culture); }
    }
    public struct WorldMapHit
    {
        public readonly WorldMapHitKind Kind;
        public readonly string Id;
        internal WorldMapHit(WorldMapHitKind kind, string id) { Kind = kind; Id = id; }
    }
    public static class WorldMapPalette
    {
        // Rounded to the nearest 8-bit channel from OverviewWindow's palette.
        public static string Color(string culture)
        {
            switch (culture) {
                case "starmound": return "#9980BFFF"; case "irontree": return "#40A659FF";
                case "forge": return "#CC612EFF"; case "whitecrown": return "#B3BFD9FF";
                case "tidering": return "#268CCCFF"; case "skymark": return "#D9B340FF";
                default: throw new ArgumentException("Unknown culture", "culture");
            }
        }
        // Presentation policy, not an assertion about RimWorld territory rules.
        public static double Radius(int tier)
        { switch (tier) { case 1: return 0.025; case 2: return 0.05; case 3: return 0.075; case 4: return 0.1; default: throw new ArgumentOutOfRangeException("tier"); } }
    }
    internal static class WorldMapValidation
    {
        internal static void Id(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Length > 128) throw new ArgumentException("Invalid identifier");
            for (int i = 0; i < value.Length; i++) if (Char.IsControl(value[i]) || Char.IsSurrogate(value[i]) || !XmlConvert.IsXmlChar(value[i])) throw new ArgumentException("Invalid identifier");
        }
        internal static void Tile(int tile) { if (tile < 0) throw new ArgumentOutOfRangeException("tile"); }
        internal static void Lod(WorldMapLod lod) { if (lod < WorldMapLod.Macro || lod > WorldMapLod.Tactical) throw new ArgumentOutOfRangeException("lod"); }
        internal static bool Finite(double n) { return !Double.IsNaN(n) && !Double.IsInfinity(n); }
        internal static void Hash(string value)
        { if (value == null || value.Length != 64) throw new ArgumentException("Expected lowercase SHA-256"); for (int i = 0; i < value.Length; i++) if (!((value[i] >= '0' && value[i] <= '9') || (value[i] >= 'a' && value[i] <= 'f'))) throw new ArgumentException("Expected lowercase SHA-256"); }
    }
    public sealed class WorldMapLayerSnapshot
    {
        private readonly WorldMapCity[] cities;
        private readonly WorldMapRoute[] routes;
        private readonly WorldMapThreat[] threats;
        public int CityCount { get { return cities.Length; } }
        public int RouteCount { get { return routes.Length; } }
        public int ThreatCount { get { return threats.Length; } }
        public WorldMapCity CityAt(int index) { return cities[index]; }
        public WorldMapRoute RouteAt(int index) { return routes[index]; }
        public WorldMapThreat ThreatAt(int index) { return threats[index]; }
        public WorldMapRing RingAt(int index) { return new WorldMapRing(cities[index]); }
        public WorldMapLayerSnapshot(WorldMapCity[] cityItems, WorldMapRoute[] routeItems, WorldMapThreat[] threatItems)
        {
            if (cityItems == null || routeItems == null || threatItems == null) throw new ArgumentNullException("items");
            if (cityItems.Length > 4096 || routeItems.Length > 4096 || threatItems.Length > 4096) throw new ArgumentException("Too many items");
            cities = (WorldMapCity[])cityItems.Clone(); routes = (WorldMapRoute[])routeItems.Clone(); threats = (WorldMapThreat[])threatItems.Clone();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (WorldMapCity c in cities) { WorldMapValidation.Id(c.Id); WorldMapValidation.Tile(c.Tile); WorldMapPalette.Color(c.Culture); WorldMapPalette.Radius(c.Tier); if (!ids.Add(c.Id)) throw new ArgumentException("Duplicate city ID"); }
            int totalTiles = 0;
            ids.Clear(); foreach (WorldMapRoute r in routes) { if (r == null || !ids.Add(r.Id)) throw new ArgumentException("Invalid or duplicate route"); totalTiles += r.TileCount; if (totalTiles > 100000) throw new ArgumentException("Too many route tiles"); }
            ids.Clear(); foreach (WorldMapThreat t in threats) {
                WorldMapValidation.Id(t.Id); WorldMapValidation.Tile(t.CenterTile);
                if (!ids.Add(t.Id) || !WorldMapValidation.Finite(t.Radius) || t.Radius <= 0 || t.Radius > Math.PI || !WorldMapValidation.Finite(t.StartDegrees) || t.StartDegrees < 0 || t.StartDegrees >= 360 || !WorldMapValidation.Finite(t.SweepDegrees) || t.SweepDegrees <= 0 || t.SweepDegrees > 360) throw new ArgumentException("Invalid threat arc");
            }
        }
        public bool CityVisible(int index, WorldMapLod lod) { WorldMapValidation.Lod(lod); WorldMapCity city = cities[index]; return lod != WorldMapLod.Macro || city.Tier >= 3; }
        public bool RouteVisible(int index, WorldMapLod lod) { WorldMapValidation.Lod(lod); WorldMapRoute ignored = routes[index]; return ignored != null && lod != WorldMapLod.Macro; }
        public bool ConvoyVisible(int index, WorldMapLod lod) { WorldMapValidation.Lod(lod); WorldMapRoute route = routes[index]; return lod == WorldMapLod.Tactical && route.ConvoyIndex >= 0; }
        public bool ThreatVisible(int index, WorldMapLod lod) { WorldMapValidation.Lod(lod); WorldMapThreat ignored = threats[index]; return ignored.Id != null; }
        // Deterministic exact-tile handles: convoy, city, route, then threat center;
        // ties use ordinal ID, regardless of snapshot insertion order. The rendered
        // ring/arc perimeter and route segments are not screen-space hit targets.
        public WorldMapHit HitTest(int tile, WorldMapLod lod)
        {
            WorldMapValidation.Tile(tile); WorldMapValidation.Lod(lod); string best = null;
            for (int i = 0; i < routes.Length; i++) if (ConvoyVisible(i, lod) && routes[i].TileAt(routes[i].ConvoyIndex) == tile && (best == null || String.CompareOrdinal(routes[i].Id, best) < 0)) best = routes[i].Id;
            if (best != null) return new WorldMapHit(WorldMapHitKind.Convoy, best);
            for (int i = 0; i < cities.Length; i++) if (CityVisible(i, lod) && cities[i].Tile == tile && (best == null || String.CompareOrdinal(cities[i].Id, best) < 0)) best = cities[i].Id;
            if (best != null) return new WorldMapHit(WorldMapHitKind.City, best);
            for (int i = 0; i < routes.Length; i++) if (RouteVisible(i, lod)) for (int j = 0; j < routes[i].TileCount; j++) if (routes[i].TileAt(j) == tile && (best == null || String.CompareOrdinal(routes[i].Id, best) < 0)) best = routes[i].Id;
            if (best != null) return new WorldMapHit(WorldMapHitKind.Route, best);
            for (int i = 0; i < threats.Length; i++) if (threats[i].CenterTile == tile && (best == null || String.CompareOrdinal(threats[i].Id, best) < 0)) best = threats[i].Id;
            return best == null ? new WorldMapHit(WorldMapHitKind.None, null) : new WorldMapHit(WorldMapHitKind.Threat, best);
        }
    }
    // One revision covers geometry at all LODs; filtering is performed at use time.
    // MarkBuilt accepts the captured revision so a stale asynchronous build cannot clear dirtiness.
    public sealed class WorldLayerRevision
    {
        private string currentHash, builtHash;
        private long revision;
        public long Revision { get { return revision; } }
        public bool IsDirty { get { return builtHash == null || currentHash != builtHash; } }
        public string StateHash { get { return currentHash; } }
        public bool Observe(string campaignStateHash)
        {
            WorldMapValidation.Hash(campaignStateHash); if (currentHash == campaignStateHash) return false;
            if (revision == Int64.MaxValue) throw new InvalidOperationException("Revision exhausted");
            currentHash = campaignStateHash; revision++; return true;
        }
        public void MarkBuilt(long observedRevision)
        { if (currentHash == null || observedRevision != revision) throw new InvalidOperationException("Stale or missing revision"); builtHash = currentHash; }
    }
    public static class WorldMapLayerSnapshotCodec
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static string Number(double n) { return n.ToString("R", Inv); }
        private static string Hash(string data)
        { using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(data)); StringBuilder b = new StringBuilder(64); foreach (byte x in bytes) b.Append(x.ToString("x2", Inv)); return b.ToString(); } }
        public static string Digest(WorldMapLayerSnapshot snapshot) { return Hash(Payload(snapshot)); }
        private static void Attr(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static string Payload(WorldMapLayerSnapshot s)
        {
            if (s == null) throw new ArgumentNullException("snapshot"); StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize })) {
                w.WriteStartElement("layer"); Attr(w, "version", "1");
                for (int i = 0; i < s.CityCount; i++) { WorldMapCity c = s.CityAt(i); w.WriteStartElement("city"); Attr(w, "id", c.Id); Attr(w, "culture", c.Culture); Attr(w, "tile", c.Tile.ToString(Inv)); Attr(w, "tier", c.Tier.ToString(Inv)); w.WriteEndElement(); }
                for (int i = 0; i < s.RouteCount; i++) { WorldMapRoute r = s.RouteAt(i); w.WriteStartElement("route"); Attr(w, "id", r.Id); Attr(w, "kind", r.Kind.ToString()); Attr(w, "convoy", r.ConvoyIndex.ToString(Inv)); for (int j = 0; j < r.TileCount; j++) { w.WriteStartElement("tile"); Attr(w, "id", r.TileAt(j).ToString(Inv)); w.WriteEndElement(); } w.WriteEndElement(); }
                for (int i = 0; i < s.ThreatCount; i++) { WorldMapThreat t = s.ThreatAt(i); w.WriteStartElement("threat"); Attr(w, "id", t.Id); Attr(w, "tile", t.CenterTile.ToString(Inv)); Attr(w, "radius", Number(t.Radius)); Attr(w, "start", Number(t.StartDegrees)); Attr(w, "sweep", Number(t.SweepDegrees)); w.WriteEndElement(); }
                w.WriteEndElement();
            } return b.ToString();
        }
        public static string Serialize(WorldMapLayerSnapshot snapshot)
        { string payload = Payload(snapshot); string xml = "<worldMapSnapshot digest=\"" + Hash(payload) + "\">" + payload + "</worldMapSnapshot>"; if (xml.Length > 4000000) throw new InvalidOperationException("Snapshot too large"); return xml; }
        private static int IntAttr(XmlElement e, string name) { return Int32.Parse(e.GetAttribute(name), NumberStyles.Integer, Inv); }
        private static double DoubleAttr(XmlElement e, string name) { return Double.Parse(e.GetAttribute(name), NumberStyles.Float, Inv); }
        public static WorldMapLayerSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml"); if (xml.Length > 4000000) throw new FormatException("Snapshot too large");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader r = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 })) doc.Load(r);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "worldMapSnapshot" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid root");
            XmlElement layer = (XmlElement)root.FirstChild; if (layer.Name != "layer" || layer.GetAttribute("version") != "1") throw new FormatException("Invalid layer");
            List<WorldMapCity> cities = new List<WorldMapCity>(); List<WorldMapRoute> routes = new List<WorldMapRoute>(); List<WorldMapThreat> threats = new List<WorldMapThreat>();
            foreach (XmlNode node in layer.ChildNodes) {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Invalid node");
                if (e.Name == "city") cities.Add(new WorldMapCity(e.GetAttribute("id"), e.GetAttribute("culture"), IntAttr(e, "tile"), IntAttr(e, "tier")));
                else if (e.Name == "route") { List<int> path = new List<int>(); foreach (XmlNode child in e.ChildNodes) { XmlElement t = child as XmlElement; if (t == null || t.Name != "tile") throw new FormatException("Invalid route tile"); path.Add(IntAttr(t, "id")); if (path.Count > 4096) throw new FormatException("Route too long"); } WorldMapRouteKind kind; if (!Enum.TryParse<WorldMapRouteKind>(e.GetAttribute("kind"), false, out kind)) throw new FormatException("Invalid route kind"); routes.Add(new WorldMapRoute(e.GetAttribute("id"), kind, path.ToArray(), IntAttr(e, "convoy"))); }
                else if (e.Name == "threat") threats.Add(new WorldMapThreat(e.GetAttribute("id"), IntAttr(e, "tile"), DoubleAttr(e, "radius"), DoubleAttr(e, "start"), DoubleAttr(e, "sweep")));
                else throw new FormatException("Unknown layer element");
                if (cities.Count > 4096 || routes.Count > 4096 || threats.Count > 4096) throw new FormatException("Too many items");
            }
            WorldMapLayerSnapshot snapshot = new WorldMapLayerSnapshot(cities.ToArray(), routes.ToArray(), threats.ToArray());
            if (!String.Equals(xml, Serialize(snapshot), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt snapshot");
            return snapshot;
        }
    }
}
