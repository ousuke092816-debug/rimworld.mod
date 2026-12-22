using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class TradeRouteGraphTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] None = new string[0];

    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
        catch (NotSupportedException) { Check(true, name); }
        catch (Exception ex) { failed++; Console.WriteLine("FAIL: " + name + " unexpected " + ex.GetType().Name); }
    }

    private static List<string> Cities()
    {
        List<string> result = new List<string>();
        for (int i = 0; i < 24; i++) result.Add("C" + i.ToString("D2", CultureInfo.InvariantCulture));
        return result;
    }

    private static TradeRouteEdge172 Edge(string id, string a, string b, TradeRouteMode172 mode, int distance, int danger, int mask)
    {
        return new TradeRouteEdge172(id, a, b, mode, distance, danger, mask);
    }

    private static List<TradeRouteEdge172> Edges()
    {
        return new List<TradeRouteEdge172> {
            Edge("land", "C00", "C01", TradeRouteMode172.Land, 2, 10, 15),
            Edge("sea", "C01", "C03", TradeRouteMode172.Sea, 2, 10, 15),
            Edge("air", "C00", "C02", TradeRouteMode172.HighlandAir, 4, 0, 1),
            Edge("last", "C02", "C03", TradeRouteMode172.Land, 4, 0, 15)
        };
    }

    private static TradeRouteResult172 Find(SixNationTradeRouteGraphModel graph, string a, string b, TradeRouteSeason172 season, int weight, string[] cities, string[] routes)
    {
        return graph.FindRoute(a, b, season, weight, cities, routes);
    }

    private static string Redigest(string xml)
    {
        const string marker = " sha256=\"";
        int start = xml.IndexOf(marker, StringComparison.Ordinal);
        int end = xml.IndexOf('"', start + marker.Length);
        string body = xml.Remove(start, end - start + 1);
        string digest;
        using (SHA256 hash = SHA256.Create())
        {
            byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(body));
            StringBuilder value = new StringBuilder();
            foreach (byte b in bytes) value.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            digest = value.ToString();
        }
        return body.Insert(start, marker + digest + "\"");
    }

    private static void RejectXml(string xml, string name)
    {
        string altered = Redigest(xml);
        Reject(delegate { SixNationTradeRouteGraphModel.FromXml(altered); }, name);
    }

    private static void Run()
    {
        List<string> cities = Cities();
        List<TradeRouteEdge172> edges = Edges();
        SixNationTradeRouteGraphModel graph = new SixNationTradeRouteGraphModel(cities, edges);
        TradeRouteResult172 r = Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 0, None, None);
        Check(r != null && r.Cost == 4 && r.TotalDistance == 4 && r.TotalDanger == 20, "short route totals");
        Check(String.Join(",", r.Cities) == "C00,C01,C03" && String.Join(",", r.Edges) == "land,sea", "short route path");
        r = Find(graph, "C03", "C00", TradeRouteSeason172.Spring, 0, None, None);
        Check(String.Join(",", r.Cities) == "C03,C01,C00" && String.Join(",", r.Edges) == "sea,land", "reverse path");
        r = Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 1, None, None);
        Check(r.Cost == 8 && r.TotalDistance == 8 && r.TotalDanger == 0 && r.Edges[0] == "air", "danger weighted path");
        r = Find(graph, "C00", "C03", TradeRouteSeason172.Winter, 1000000, None, None);
        Check(r.Cost == 20000004L, "maximum danger weight and long arithmetic");
        Check(Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 0, new string[] { "C01" }, None).Edges[0] == "air", "city detour");
        Check(Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 0, None, new string[] { "land" }).Edges[0] == "air", "route detour");
        Check(Find(graph, "C00", "C03", TradeRouteSeason172.Winter, 0, None, new string[] { "land" }) == null, "no detour in winter");
        Check(Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 0, new string[] { "C00" }, None) == null, "blocked start");
        Check(Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 0, new string[] { "C03" }, None) == null, "blocked destination");
        Check(Find(graph, "C00", "C23", TradeRouteSeason172.Spring, 0, None, None) == null, "disconnected city");
        r = Find(graph, "C00", "C00", TradeRouteSeason172.Spring, 0, None, None);
        Check(r != null && r.Cost == 0 && r.Cities.Count == 1 && r.Edges.Count == 0, "same endpoint");
        Reject(delegate { r.Cities[0] = "C01"; }, "result cities immutable");
        Reject(delegate { graph.Cities[0] = "C01"; }, "graph cities immutable");
        Reject(delegate { graph.Routes.Clear(); }, "graph routes immutable");

        for (int mode = 0; mode < 3; mode++)
            for (int mask = 0; mask < 16; mask++)
            {
                SixNationTradeRouteGraphModel single = new SixNationTradeRouteGraphModel(Cities(), new TradeRouteEdge172[] { Edge("e", "C01", "C00", (TradeRouteMode172)mode, 1, 0, mask) });
                for (int season = 0; season < 4; season++)
                    Check((Find(single, "C00", "C01", (TradeRouteSeason172)season, 0, None, None) != null) == ((mask & (1 << season)) != 0), "mode/mask/season " + mode + "/" + mask + "/" + season);
            }
        TradeRouteEdge172 bounds = Edge(new string('x', 128), "C01", "C00", TradeRouteMode172.HighlandAir, 1000000, 100, 15);
        Check(bounds.CityA == "C00" && bounds.CityB == "C01" && bounds.Distance == 1000000 && bounds.Danger == 100, "edge upper bounds and ordering");
        Check(Edge("x", "C00", "C01", TradeRouteMode172.Land, 1, 0, 0).SeasonMask == 0, "edge lower bounds");
        Reject(delegate { Edge(null, "C00", "C01", TradeRouteMode172.Land, 1, 0, 15); }, "null id");
        Reject(delegate { Edge("", "C00", "C01", TradeRouteMode172.Land, 1, 0, 15); }, "empty id");
        Reject(delegate { Edge(new string('x', 129), "C00", "C01", TradeRouteMode172.Land, 1, 0, 15); }, "long id");
        Reject(delegate { Edge("bad id", "C00", "C01", TradeRouteMode172.Land, 1, 0, 15); }, "invalid id character");
        Reject(delegate { Edge("aNo" + "MaLy", "C00", "C01", TradeRouteMode172.Land, 1, 0, 15); }, "excluded identifier case insensitive");
        Reject(delegate { Edge("e", null, "C01", TradeRouteMode172.Land, 1, 0, 15); }, "null city");
        Reject(delegate { Edge("e", "C00", "C00", TradeRouteMode172.Land, 1, 0, 15); }, "self edge");
        Reject(delegate { Edge("e", "C00", "C01", (TradeRouteMode172)(-1), 1, 0, 15); }, "mode below range");
        Reject(delegate { Edge("e", "C00", "C01", (TradeRouteMode172)3, 1, 0, 15); }, "mode above range");
        Reject(delegate { Edge("e", "C00", "C01", TradeRouteMode172.Land, 0, 0, 15); }, "distance below range");
        Reject(delegate { Edge("e", "C00", "C01", TradeRouteMode172.Land, 1000001, 0, 15); }, "distance above range");
        Reject(delegate { Edge("e", "C00", "C01", TradeRouteMode172.Land, 1, -1, 15); }, "danger below range");
        Reject(delegate { Edge("e", "C00", "C01", TradeRouteMode172.Land, 1, 101, 15); }, "danger above range");
        Reject(delegate { Edge("e", "C00", "C01", TradeRouteMode172.Land, 1, 0, -1); }, "mask below range");
        Reject(delegate { Edge("e", "C00", "C01", TradeRouteMode172.Land, 1, 0, 16); }, "mask above range");
        Reject(delegate { new SixNationTradeRouteGraphModel(null, edges); }, "null city list");
        Reject(delegate { new SixNationTradeRouteGraphModel(cities, null); }, "null route list");
        List<string> shortCities = Cities(); shortCities.RemoveAt(0);
        Reject(delegate { new SixNationTradeRouteGraphModel(shortCities, edges); }, "23 cities");
        List<string> longCities = Cities(); longCities.Add("C24");
        Reject(delegate { new SixNationTradeRouteGraphModel(longCities, edges); }, "25 cities");
        List<string> duplicate = Cities(); duplicate[23] = duplicate[0];
        Reject(delegate { new SixNationTradeRouteGraphModel(duplicate, edges); }, "duplicate city");
        Reject(delegate { new SixNationTradeRouteGraphModel(cities, new TradeRouteEdge172[] { null }); }, "null edge");
        Reject(delegate { new SixNationTradeRouteGraphModel(cities, new TradeRouteEdge172[] { Edge("x", "C00", "unknown", TradeRouteMode172.Land, 1, 0, 15) }); }, "unknown edge endpoint");
        Reject(delegate { new SixNationTradeRouteGraphModel(cities, new TradeRouteEdge172[] { edges[0], edges[0] }); }, "duplicate edge id");
        Reject(delegate { new SixNationTradeRouteGraphModel(cities, new TradeRouteEdge172[] { edges[0], Edge("other", "C01", "C00", TradeRouteMode172.Land, 1, 0, 15) }); }, "duplicate undirected connection");
        Check(new SixNationTradeRouteGraphModel(cities, new TradeRouteEdge172[] { edges[0], Edge("other", "C01", "C00", TradeRouteMode172.Sea, 1, 0, 15) }).Routes.Count == 2, "different modes allowed");
        Reject(delegate { Find(graph, null, "C03", TradeRouteSeason172.Spring, 0, None, None); }, "null query endpoint");
        Reject(delegate { Find(graph, "C00", "", TradeRouteSeason172.Spring, 0, None, None); }, "empty query endpoint");
        Reject(delegate { Find(graph, "C00", "unknown", TradeRouteSeason172.Spring, 0, None, None); }, "unknown endpoint");
        Reject(delegate { Find(graph, "C00", "C03", (TradeRouteSeason172)(-1), 0, None, None); }, "negative season");
        Reject(delegate { Find(graph, "C00", "C03", (TradeRouteSeason172)4, 0, None, None); }, "high season");
        Reject(delegate { Find(graph, "C00", "C03", TradeRouteSeason172.Spring, -1, None, None); }, "negative weight");
        Reject(delegate { Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 1000001, None, None); }, "high weight");
        Reject(delegate { Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 0, null, None); }, "null blocked cities");
        Reject(delegate { Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 0, None, null); }, "null blocked routes");
        Reject(delegate { Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 0, new string[] { "C01", "C01" }, None); }, "duplicate blocked city");
        Reject(delegate { Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 0, None, new string[] { "land", "land" }); }, "duplicate blocked route");
        Reject(delegate { Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 0, new string[] { "unknown" }, None); }, "unknown blocked city");
        Reject(delegate { Find(graph, "C00", "C03", TradeRouteSeason172.Spring, 0, None, new string[] { "unknown" }); }, "unknown blocked route");

        string xml = graph.ToXml();
        SixNationTradeRouteGraphModel copy = SixNationTradeRouteGraphModel.FromXml(xml);
        Check(copy.ToXml() == xml && copy.Digest == graph.Digest && copy.Cities.Count == 24 && copy.Routes.Count == 4, "full canonical XML round trip");
        cities.Reverse(); edges.Reverse();
        Check(new SixNationTradeRouteGraphModel(cities, edges).ToXml() == xml, "canonical independent of input ordering");
        Check(Redigest(xml) == xml && graph.Digest.Length == 64, "digest independently computed");
        Reject(delegate { SixNationTradeRouteGraphModel.FromXml(null); }, "null XML");
        Reject(delegate { SixNationTradeRouteGraphModel.FromXml(""); }, "empty XML");
        Reject(delegate { SixNationTradeRouteGraphModel.FromXml(new string('x', 4000001)); }, "XML length bound");
        Reject(delegate { SixNationTradeRouteGraphModel.FromXml(xml.Replace("distance=\"2\"", "distance=\"3\"")); }, "stale digest");
        Reject(delegate { SixNationTradeRouteGraphModel.FromXml("<!DOCTYPE tradeRoutes [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml); }, "DTD injection");
        RejectXml(xml.Replace("version=\"1\"", "version=\"2\""), "redigested version");
        RejectXml(xml.Replace("<tradeRoutes ", "<tradeRoutes extra=\"x\" "), "redigested root attribute");
        RejectXml(xml.Replace("<city id=\"C00\"", "<city extra=\"x\" id=\"C00\""), "redigested city attribute");
        RejectXml(xml.Replace("<route id=\"air\"", "<route extra=\"x\" id=\"air\""), "redigested route attribute");
        RejectXml(xml.Replace("<city id=\"C00\" />", "<unknown id=\"C00\" />"), "redigested unknown element");
        RejectXml(xml.Replace("<city id=\"C00\" />", "<city id=\"C01\" />"), "redigested duplicate city");
        RejectXml(xml.Replace("distance=\"4\"", "distance=\"0\""), "redigested invalid distance");
        RejectXml(xml.Replace("mode=\"2\"", "mode=\"3\""), "redigested invalid mode");
        RejectXml(xml.Replace("seasons=\"1\"", "seasons=\"16\""), "redigested invalid mask");
        RejectXml(xml.Replace("<city id=\"C00\" />", "<city id=\"C00\"><extra /></city>"), "redigested nested element");
        RejectXml(xml.Replace("<city id=\"C00\" />", "<city id=\"C00\" /> <city id=\"C00\" />"), "redigested extra element");
        string validMutation = Redigest(xml.Replace("distance=\"4\"", "distance=\"5\""));
        Check(SixNationTradeRouteGraphModel.FromXml(validMutation).ToXml() == validMutation, "valid redigested data remains accepted");
    }

    public static int Main()
    {
        try { Run(); }
        catch (Exception ex) { failed++; Console.WriteLine("FAIL: unexpected " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
