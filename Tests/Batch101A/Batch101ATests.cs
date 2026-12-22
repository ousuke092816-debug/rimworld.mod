using System;
using System.Diagnostics;
using Inheritance.World;

internal static class Batch101ATests
{
    private static int checks;
    private static void Check(bool ok, string name) { checks++; if (!ok) throw new Exception(name); }
    private static void Reject(Action a, string name) { bool rejected = false; try { a(); } catch (Exception) { rejected = true; } Check(rejected, name); }
    private static WorldMapLayerSnapshot Make()
    {
        return new WorldMapLayerSnapshot(new WorldMapCity[] { new WorldMapCity("city_low", "starmound", 10, 1), new WorldMapCity("city_high", "irontree", 20, 4), new WorldMapCity("city_other", "forge", 20, 3) },
            new WorldMapRoute[] { new WorldMapRoute("route_z", WorldMapRouteKind.Supply, new int[] { 10, 20, 30 }, 1), new WorldMapRoute("route_a", WorldMapRouteKind.Caravan, new int[] { 5, 20 }, -1) },
            new WorldMapThreat[] { new WorldMapThreat("front", 40, 0.25, 350, 30) });
    }
    private static int Main()
    {
        Stopwatch sw = Stopwatch.StartNew(); WorldMapLayerSnapshot s = Make();
        string[] keys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        string[] colors = { "#9980BFFF", "#40A659FF", "#CC612EFF", "#B3BFD9FF", "#268CCCFF", "#D9B340FF" };
        for (int i = 0; i < keys.Length; i++) Check(WorldMapPalette.Color(keys[i]) == colors[i], "palette");
        for (int i = 1; i <= 4; i++) Check(Math.Abs(WorldMapPalette.Radius(i) - i * 0.025) < 1e-12, "radius");
        Check(s.RingAt(1).Radius == 0.1 && s.RingAt(1).ColorRgba == colors[1], "ring");
        Check(!s.CityVisible(0, WorldMapLod.Macro) && s.CityVisible(1, WorldMapLod.Macro), "macro city");
        Check(s.CityVisible(0, WorldMapLod.Regional) && !s.RouteVisible(0, WorldMapLod.Macro) && s.RouteVisible(0, WorldMapLod.Regional), "regional");
        Check(!s.ConvoyVisible(0, WorldMapLod.Regional) && s.ConvoyVisible(0, WorldMapLod.Tactical) && !s.ConvoyVisible(1, WorldMapLod.Tactical), "convoy LOD");
        Check(s.ThreatVisible(0, WorldMapLod.Macro), "threat LOD");
        Reject(delegate { s.CityVisible(-1, WorldMapLod.Regional); }, "city index");
        Reject(delegate { s.ConvoyVisible(-1, WorldMapLod.Macro); }, "convoy index");
        Check(s.HitTest(10, WorldMapLod.Macro).Kind == WorldMapHitKind.None, "hidden hit");
        Check(s.HitTest(20, WorldMapLod.Macro).Id == "city_high", "city tie");
        Check(s.HitTest(20, WorldMapLod.Tactical).Kind == WorldMapHitKind.Convoy, "hit priority");
        Check(s.HitTest(5, WorldMapLod.Regional).Id == "route_a" && s.HitTest(40, WorldMapLod.Macro).Kind == WorldMapHitKind.Threat, "route and threat");
        int[] path = { 1, 2 }; WorldMapRoute route = new WorldMapRoute("copy", WorldMapRouteKind.Caravan, path, 1); path[1] = 9; Check(route.TileAt(1) == 2, "path immutable");
        WorldMapCity[] cities = { new WorldMapCity("a", "forge", 1, 1) }; WorldMapLayerSnapshot copy = new WorldMapLayerSnapshot(cities, new WorldMapRoute[0], new WorldMapThreat[0]); cities[0] = new WorldMapCity(); Check(copy.CityAt(0).Id == "a", "snapshot immutable");
        string a = new string('a', 64), b = new string('b', 64); WorldLayerRevision rev = new WorldLayerRevision();
        Check(rev.IsDirty && rev.Observe(a) && !rev.Observe(a), "initial revision"); long first = rev.Revision; rev.MarkBuilt(first); Check(!rev.IsDirty, "built");
        rev.Observe(b); Check(rev.IsDirty, "changed"); Reject(delegate { rev.MarkBuilt(first); }, "stale build"); rev.Observe(a); Check(!rev.IsDirty, "return to built hash"); Reject(delegate { rev.MarkBuilt(first); }, "stale after revert");
        string xml = WorldMapLayerSnapshotCodec.Serialize(s); WorldMapLayerSnapshot round = WorldMapLayerSnapshotCodec.Deserialize(xml);
        Check(WorldMapLayerSnapshotCodec.Serialize(round) == xml && WorldMapLayerSnapshotCodec.Digest(s).Length == 64, "roundtrip");
        Check(round.RouteAt(0).TileAt(2) == 30 && round.ThreatAt(0).SweepDegrees == 30 && round.HitTest(20, WorldMapLod.Tactical).Id == "route_z", "roundtrip fields");
        Reject(delegate { WorldMapLayerSnapshotCodec.Deserialize(xml.Replace("city_low", "city_lOw")); }, "digest tamper");
        Reject(delegate { WorldMapLayerSnapshotCodec.Deserialize(xml.Replace("<layer ", "<layer unexpected=\"1\" ")); }, "unknown attribute");
        Reject(delegate { WorldMapLayerSnapshotCodec.Deserialize(xml.Replace("<layer ", "<layer xmlns=\"urn:test\" ")); }, "namespace");
        Reject(delegate { WorldMapLayerSnapshotCodec.Deserialize("<!DOCTYPE worldMapSnapshot [<!ENTITY x SYSTEM 'file:///x'>]>" + xml); }, "DTD");
        Reject(delegate { WorldMapLayerSnapshotCodec.Deserialize(xml.Replace("<city ", "<!--x--><city ")); }, "comment");
        Reject(delegate { WorldMapLayerSnapshotCodec.Deserialize(xml.Replace("digest=\"", "digest=\"0")); }, "digest length");
        Reject(delegate { WorldMapLayerSnapshotCodec.Deserialize(xml + " "); }, "trailing whitespace");
        Reject(delegate { WorldMapPalette.Color("unknown"); }, "culture"); Reject(delegate { WorldMapPalette.Radius(0); }, "tier");
        Reject(delegate { new WorldMapRoute("bad", WorldMapRouteKind.Caravan, new int[] { 1, 1 }, 0); }, "adjacent tiles");
        Reject(delegate { new WorldMapRoute("bad", (WorldMapRouteKind)5, new int[] { 1, 2 }, 0); }, "invalid kind");
        Reject(delegate { new WorldMapRoute("bad", WorldMapRouteKind.Caravan, new int[] { 1, 2 }, 2); }, "convoy bounds");
        Reject(delegate { new WorldMapLayerSnapshot(new WorldMapCity[] { new WorldMapCity("x", "forge", 1, 1), new WorldMapCity("x", "forge", 2, 2) }, new WorldMapRoute[0], new WorldMapThreat[0]); }, "duplicate IDs");
        Reject(delegate { new WorldMapLayerSnapshot(new WorldMapCity[0], new WorldMapRoute[0], new WorldMapThreat[] { new WorldMapThreat("x", 0, Double.NaN, 0, 1) }); }, "nonfinite");
        Reject(delegate { s.HitTest(1, (WorldMapLod)3); }, "invalid LOD"); Reject(delegate { rev.Observe("invalid"); }, "invalid hash");
        sw.Stop(); Console.WriteLine("Batch101A: {0} checks passed in {1} ms", checks, sw.ElapsedMilliseconds); if (sw.ElapsedMilliseconds >= 400) throw new Exception("Test runtime exceeded 400 ms"); return 0;
    }
}
