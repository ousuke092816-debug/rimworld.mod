using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum TradeRouteMode172 { Land = 0, Sea = 1, HighlandAir = 2 }
    public enum TradeRouteSeason172 { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }

    public sealed class TradeRouteEdge172
    {
        public string Id { get; private set; }
        public string CityA { get; private set; }
        public string CityB { get; private set; }
        public TradeRouteMode172 Mode { get; private set; }
        public int Distance { get; private set; }
        public int Danger { get; private set; }
        // Bits 0..3 correspond to spring, summer, autumn and winter.
        public int SeasonMask { get; private set; }

        public TradeRouteEdge172(string id, string cityA, string cityB, TradeRouteMode172 mode,
            int distance, int danger, int seasonMask)
        {
            SixNationTradeRouteGraphModel.ValidateId(id, "id");
            SixNationTradeRouteGraphModel.ValidateId(cityA, "cityA");
            SixNationTradeRouteGraphModel.ValidateId(cityB, "cityB");
            if (String.Equals(cityA, cityB, StringComparison.Ordinal)) throw new ArgumentException("An edge needs two distinct cities.");
            if ((int)mode < 0 || (int)mode > 2) throw new ArgumentOutOfRangeException("mode");
            if (distance < 1 || distance > 1000000) throw new ArgumentOutOfRangeException("distance");
            if (danger < 0 || danger > 100) throw new ArgumentOutOfRangeException("danger");
            if (seasonMask < 0 || seasonMask > 15) throw new ArgumentOutOfRangeException("seasonMask");
            Id = id;
            if (String.CompareOrdinal(cityA, cityB) < 0) { CityA = cityA; CityB = cityB; }
            else { CityA = cityB; CityB = cityA; }
            Mode = mode; Distance = distance; Danger = danger; SeasonMask = seasonMask;
        }
    }

    public sealed class TradeRouteResult172
    {
        private readonly string[] cities;
        private readonly string[] edges;
        internal TradeRouteResult172(List<string> cityPath, List<string> edgePath, long distance, long danger, long cost)
        {
            cities = cityPath.ToArray(); edges = edgePath.ToArray();
            TotalDistance = distance; TotalDanger = danger; Cost = cost;
        }
        public IList<string> Cities { get { return Array.AsReadOnly(cities); } }
        public IList<string> Edges { get { return Array.AsReadOnly(edges); } }
        public long TotalDistance { get; private set; }
        public long TotalDanger { get; private set; }
        public long Cost { get; private set; }
    }

    // Caller supplies the 24 city identities and topology; no geography is invented here.
    // Edges are bidirectional. Siege/blockade sets apply to the query, including endpoints.
    public sealed class SixNationTradeRouteGraphModel
    {
        private readonly List<string> cities;
        private readonly List<TradeRouteEdge172> edges;
        private readonly Dictionary<string, int> cityIndex;
        private readonly Dictionary<string, TradeRouteEdge172> edgeIndex;

        internal static void ValidateId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Identifier length must be 1 through 128.", name);
            if (value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported identifier.", name);
            for (int i = 0; i < value.Length; i++)
                if (!Char.IsLetterOrDigit(value[i]) && value[i] != '_' && value[i] != '-' && value[i] != '.')
                    throw new ArgumentException("Identifier contains an invalid character.", name);
        }

        public SixNationTradeRouteGraphModel(IEnumerable<string> cityIds, IEnumerable<TradeRouteEdge172> routes)
        {
            if (cityIds == null) throw new ArgumentNullException("cityIds");
            if (routes == null) throw new ArgumentNullException("routes");
            cities = new List<string>(); edges = new List<TradeRouteEdge172>();
            cityIndex = new Dictionary<string, int>(StringComparer.Ordinal);
            edgeIndex = new Dictionary<string, TradeRouteEdge172>(StringComparer.Ordinal);
            foreach (string city in cityIds)
            {
                ValidateId(city, "cityIds");
                if (cityIndex.ContainsKey(city)) throw new ArgumentException("Duplicate city.", "cityIds");
                cityIndex.Add(city, 0); cities.Add(city);
                if (cities.Count > 24) throw new ArgumentException("Exactly 24 cities are required.", "cityIds");
            }
            if (cities.Count != 24) throw new ArgumentException("Exactly 24 cities are required.", "cityIds");
            cities.Sort(StringComparer.Ordinal);
            for (int i = 0; i < cities.Count; i++) cityIndex[cities[i]] = i;
            HashSet<string> connections = new HashSet<string>(StringComparer.Ordinal);
            foreach (TradeRouteEdge172 edge in routes)
            {
                if (edge == null) throw new ArgumentException("Null edge.", "routes");
                if (!cityIndex.ContainsKey(edge.CityA) || !cityIndex.ContainsKey(edge.CityB)) throw new ArgumentException("Unknown city in edge.", "routes");
                if (edgeIndex.ContainsKey(edge.Id)) throw new ArgumentException("Duplicate edge ID.", "routes");
                string key = edge.CityA + "\n" + edge.CityB + "\n" + ((int)edge.Mode).ToString(CultureInfo.InvariantCulture);
                if (!connections.Add(key)) throw new ArgumentException("Duplicate connection and mode.", "routes");
                edgeIndex.Add(edge.Id, edge); edges.Add(edge);
            }
            edges.Sort(CompareEdges);
        }

        private static int CompareEdges(TradeRouteEdge172 a, TradeRouteEdge172 b) { return String.CompareOrdinal(a.Id, b.Id); }
        public IList<string> Cities { get { return cities.AsReadOnly(); } }
        public IList<TradeRouteEdge172> Routes { get { return edges.AsReadOnly(); } }

        private HashSet<string> Blocked(IEnumerable<string> values, bool citySet, string name)
        {
            if (values == null) throw new ArgumentNullException(name);
            HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in values)
            {
                ValidateId(value, name);
                if (citySet ? !cityIndex.ContainsKey(value) : !edgeIndex.ContainsKey(value)) throw new ArgumentException("Unknown blocked identifier.", name);
                if (!result.Add(value)) throw new ArgumentException("Duplicate blocked identifier.", name);
            }
            return result;
        }

        // Minimizes distance + dangerWeight * danger; danger is an additive caller-defined score.
        // Returns null when no route is available. Equal-cost choices are deterministic.
        public TradeRouteResult172 FindRoute(string from, string to, TradeRouteSeason172 season, int dangerWeight,
            IEnumerable<string> blockedCities, IEnumerable<string> blockedRoutes)
        {
            ValidateId(from, "from"); ValidateId(to, "to");
            if (!cityIndex.ContainsKey(from) || !cityIndex.ContainsKey(to)) throw new ArgumentException("Unknown endpoint.");
            if ((int)season < 0 || (int)season > 3) throw new ArgumentOutOfRangeException("season");
            if (dangerWeight < 0 || dangerWeight > 1000000) throw new ArgumentOutOfRangeException("dangerWeight");
            HashSet<string> closedCities = Blocked(blockedCities, true, "blockedCities");
            HashSet<string> closedRoutes = Blocked(blockedRoutes, false, "blockedRoutes");
            if (closedCities.Contains(from) || closedCities.Contains(to)) return null;
            long[] costs = new long[24]; bool[] visited = new bool[24];
            int[] previous = new int[24]; TradeRouteEdge172[] via = new TradeRouteEdge172[24];
            for (int i = 0; i < 24; i++) { costs[i] = Int64.MaxValue; previous[i] = -1; }
            int start = cityIndex[from], finish = cityIndex[to]; costs[start] = 0;
            for (int step = 0; step < 24; step++)
            {
                int current = -1;
                for (int i = 0; i < 24; i++) if (!visited[i] && costs[i] != Int64.MaxValue && (current < 0 || costs[i] < costs[current])) current = i;
                if (current < 0 || current == finish) break;
                visited[current] = true;
                foreach (TradeRouteEdge172 edge in edges)
                {
                    if ((edge.SeasonMask & (1 << (int)season)) == 0 || closedRoutes.Contains(edge.Id)) continue;
                    string other;
                    if (edge.CityA == cities[current]) other = edge.CityB;
                    else if (edge.CityB == cities[current]) other = edge.CityA;
                    else continue;
                    if (closedCities.Contains(other)) continue;
                    int next = cityIndex[other];
                    long cost = costs[current] + edge.Distance + (long)dangerWeight * edge.Danger;
                    if (!visited[next] && cost < costs[next]) { costs[next] = cost; previous[next] = current; via[next] = edge; }
                }
            }
            if (costs[finish] == Int64.MaxValue) return null;
            List<string> cityPath = new List<string>(); List<string> edgePath = new List<string>();
            long distanceTotal = 0, dangerTotal = 0; int cursor = finish;
            cityPath.Add(cities[cursor]);
            while (cursor != start)
            {
                TradeRouteEdge172 edge = via[cursor]; edgePath.Add(edge.Id);
                distanceTotal += edge.Distance; dangerTotal += edge.Danger;
                cursor = previous[cursor]; cityPath.Add(cities[cursor]);
            }
            cityPath.Reverse(); edgePath.Reverse();
            return new TradeRouteResult172(cityPath, edgePath, distanceTotal, dangerTotal, costs[finish]);
        }

        private string WriteXml(string digest)
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("tradeRoutes"); writer.WriteAttributeString("version", "1");
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                foreach (string city in cities) { writer.WriteStartElement("city"); writer.WriteAttributeString("id", city); writer.WriteEndElement(); }
                foreach (TradeRouteEdge172 edge in edges)
                {
                    writer.WriteStartElement("route"); writer.WriteAttributeString("id", edge.Id);
                    writer.WriteAttributeString("a", edge.CityA); writer.WriteAttributeString("b", edge.CityB);
                    writer.WriteAttributeString("mode", ((int)edge.Mode).ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("distance", edge.Distance.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("danger", edge.Danger.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("seasons", edge.SeasonMask.ToString(CultureInfo.InvariantCulture)); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        public string Digest
        {
            get
            {
                byte[] data = Encoding.UTF8.GetBytes(WriteXml(null));
                using (SHA256 hash = SHA256.Create())
                {
                    byte[] bytes = hash.ComputeHash(data); StringBuilder result = new StringBuilder(64);
                    foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }
        public string ToXml() { return WriteXml(Digest); }

        private static int ReadInt(XmlElement element, string name)
        {
            int value;
            if (!Int32.TryParse(element.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid number: " + name);
            return value;
        }

        // Only the exact canonical representation is accepted, including order and attributes.
        public static SixNationTradeRouteGraphModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "tradeRoutes" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            List<string> cityIds = new List<string>(); List<TradeRouteEdge172> routes = new List<TradeRouteEdge172>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) throw new FormatException("Unexpected XML node.");
                if (element.Name == "city") cityIds.Add(element.GetAttribute("id"));
                else if (element.Name == "route") routes.Add(new TradeRouteEdge172(element.GetAttribute("id"), element.GetAttribute("a"), element.GetAttribute("b"),
                    (TradeRouteMode172)ReadInt(element, "mode"), ReadInt(element, "distance"), ReadInt(element, "danger"), ReadInt(element, "seasons")));
                else throw new FormatException("Unexpected XML element.");
            }
            SixNationTradeRouteGraphModel graph = new SixNationTradeRouteGraphModel(cityIds, routes);
            if (!String.Equals(xml, graph.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return graph;
        }
    }
}
