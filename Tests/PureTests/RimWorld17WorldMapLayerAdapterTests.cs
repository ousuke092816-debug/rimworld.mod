using System;
using System.Globalization;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class RimWorld17WorldMapLayerAdapterTests
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Colors = { "#9980BFFF", "#40A659FF", "#CC612EFF", "#B3BFD9FF", "#268CCCFF", "#D9B340FF" };

        private static WorldMapLayerSnapshot Snapshot(WorldMapCity[] cities, WorldMapRoute[] routes, WorldMapThreat[] threats)
        { return new WorldMapLayerSnapshot(cities, routes, threats); }
        private static WorldMapLayerSnapshot Empty()
        { return Snapshot(new WorldMapCity[0], new WorldMapRoute[0], new WorldMapThreat[0]); }
        private static WorldMapLayerSnapshot Arc(double radius, double start, double sweep)
        { return Snapshot(new WorldMapCity[0], new WorldMapRoute[0], new WorldMapThreat[] { new WorldMapThreat("front", 42, radius, start, sweep) }); }
        private static WorldMapLayerSnapshot Example()
        {
            return Snapshot(new WorldMapCity[] { new WorldMapCity("city&one", "starmound", 10, 1), new WorldMapCity("city2", "irontree", 20, 4) },
                new WorldMapRoute[] { new WorldMapRoute("route", WorldMapRouteKind.Supply, new int[] { 10, 20, 30 }, 1) },
                new WorldMapThreat[] { new WorldMapThreat("front", 20, 0.25, 350, 30) });
        }
        private static void Reject(Action action)
        {
            bool rejected = false;
            try { action(); } catch (Exception) { rejected = true; }
            PureAssert.IsTrue(rejected);
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int c = 0; c < Cultures.Length; c++)
            {
                int culture = c;
                runner.Add("map/palette/" + culture, delegate { PureAssert.AreEqual(Colors[culture], WorldMapPalette.Color(Cultures[culture])); });
                for (int t = 1; t <= 4; t++)
                {
                    int tier = t;
                    runner.Add("map/ring/" + culture + "/" + tier, delegate {
                        WorldMapLayerSnapshot s = Snapshot(new WorldMapCity[] { new WorldMapCity("city", Cultures[culture], 17, tier) }, new WorldMapRoute[0], new WorldMapThreat[0]);
                        WorldMapRing ring = s.RingAt(0);
                        PureAssert.AreEqual(Colors[culture], ring.ColorRgba);
                        PureAssert.IsTrue(Math.Abs(ring.Radius - tier * 0.025) < 1e-12);
                        PureAssert.AreEqual(17, ring.City.Tile);
                    });
                    for (int l = 0; l < 3; l++)
                    {
                        WorldMapLod lod = (WorldMapLod)l;
                        runner.Add("map/city-lod/" + culture + "/" + tier + "/" + lod, delegate {
                            WorldMapLayerSnapshot s = Snapshot(new WorldMapCity[] { new WorldMapCity("city", Cultures[culture], 17, tier) }, new WorldMapRoute[0], new WorldMapThreat[0]);
                            bool visible = lod != WorldMapLod.Macro || tier >= 3;
                            PureAssert.AreEqual(visible, s.CityVisible(0, lod));
                            PureAssert.AreEqual(visible ? WorldMapHitKind.City : WorldMapHitKind.None, s.HitTest(17, lod).Kind);
                        });
                    }
                }
            }
            for (int kindValue = 0; kindValue < 2; kindValue++)
                for (int indexValue = -1; indexValue < 4; indexValue++)
                    for (int lodValue = 0; lodValue < 3; lodValue++)
                    {
                        WorldMapRouteKind kind = (WorldMapRouteKind)kindValue;
                        int index = indexValue; WorldMapLod lod = (WorldMapLod)lodValue;
                        runner.Add("map/route/" + kind + "/" + index + "/" + lod, delegate {
                            int[] path = { 2, 7, 12, 19 };
                            WorldMapRoute route = new WorldMapRoute("convoy", kind, path, index);
                            WorldMapLayerSnapshot s = Snapshot(new WorldMapCity[0], new WorldMapRoute[] { route }, new WorldMapThreat[0]);
                            PureAssert.AreEqual(4, route.TileCount); PureAssert.AreEqual(kind, route.Kind);
                            for (int p = 0; p < path.Length; p++) PureAssert.AreEqual(path[p], route.TileAt(p));
                            PureAssert.AreEqual(lod != WorldMapLod.Macro, s.RouteVisible(0, lod));
                            PureAssert.AreEqual(lod == WorldMapLod.Tactical && index >= 0, s.ConvoyVisible(0, lod));
                            for (int p = 0; p < path.Length; p++)
                            {
                                WorldMapHitKind expected = lod == WorldMapLod.Macro ? WorldMapHitKind.None :
                                    lod == WorldMapLod.Tactical && p == index ? WorldMapHitKind.Convoy : WorldMapHitKind.Route;
                                PureAssert.AreEqual(expected, s.HitTest(path[p], lod).Kind);
                            }
                            PureAssert.AreEqual(WorldMapHitKind.None, s.HitTest(3, lod).Kind);
                        });
                    }
            double[] starts = { 0, 90, 180, 359.999 };
            double[] sweeps = { 0.001, 30, 180, 360 };
            for (int a = 0; a < starts.Length; a++) for (int b = 0; b < sweeps.Length; b++)
            {
                double start = starts[a], sweep = sweeps[b];
                runner.Add("map/arc/" + a + "/" + b, delegate {
                    WorldMapLayerSnapshot s = Arc(Math.PI, start, sweep); WorldMapThreat arc = s.ThreatAt(0);
                    PureAssert.AreEqual(Math.PI, arc.Radius); PureAssert.AreEqual(start, arc.StartDegrees); PureAssert.AreEqual(sweep, arc.SweepDegrees);
                    for (int l = 0; l < 3; l++) { WorldMapLod lod = (WorldMapLod)l; PureAssert.IsTrue(s.ThreatVisible(0, lod)); PureAssert.AreEqual(WorldMapHitKind.Threat, s.HitTest(42, lod).Kind); }
                    PureAssert.AreEqual(WorldMapHitKind.None, s.HitTest(43, WorldMapLod.Tactical).Kind);
                });
            }
            double[] badRadius = { -1, 0, Math.PI + 0.01, Double.NaN, Double.PositiveInfinity, Double.NegativeInfinity };
            foreach (double value in badRadius) { double v = value; runner.Add("map/arc-bad-radius/" + v, delegate { PureAssert.Throws<ArgumentException>(delegate { Arc(v, 0, 1); }); }); }
            double[] badStart = { -1, 360, Double.NaN, Double.PositiveInfinity, Double.NegativeInfinity };
            foreach (double value in badStart) { double v = value; runner.Add("map/arc-bad-start/" + v, delegate { PureAssert.Throws<ArgumentException>(delegate { Arc(1, v, 1); }); }); }
            double[] badSweep = { -1, 0, 361, Double.NaN, Double.PositiveInfinity, Double.NegativeInfinity };
            foreach (double value in badSweep) { double v = value; runner.Add("map/arc-bad-sweep/" + v, delegate { PureAssert.Throws<ArgumentException>(delegate { Arc(1, 0, v); }); }); }
            runner.Add("map/hit/priority-and-lod", delegate {
                WorldMapLayerSnapshot s = Example();
                PureAssert.AreEqual(WorldMapHitKind.Convoy, s.HitTest(20, WorldMapLod.Tactical).Kind);
                PureAssert.AreEqual(WorldMapHitKind.City, s.HitTest(20, WorldMapLod.Regional).Kind);
                PureAssert.AreEqual(WorldMapHitKind.City, s.HitTest(20, WorldMapLod.Macro).Kind);
                PureAssert.AreEqual(WorldMapHitKind.City, s.HitTest(10, WorldMapLod.Regional).Kind);
                PureAssert.AreEqual(WorldMapHitKind.Route, s.HitTest(30, WorldMapLod.Regional).Kind);
            });
            for (int l = 0; l < 3; l++)
            {
                WorldMapLod lod = (WorldMapLod)l;
                runner.Add("map/hit/ties/" + lod, delegate {
                    WorldMapCity[] cs = { new WorldMapCity("z", "forge", 5, 4), new WorldMapCity("a", "forge", 5, 4) };
                    WorldMapRoute[] rs = { new WorldMapRoute("z", WorldMapRouteKind.Caravan, new int[] { 5, 6 }, 0), new WorldMapRoute("a", WorldMapRouteKind.Supply, new int[] { 5, 6 }, 0) };
                    WorldMapThreat[] ts = { new WorldMapThreat("z", 5, 1, 0, 1), new WorldMapThreat("a", 5, 1, 0, 1) };
                    PureAssert.AreEqual("a", Snapshot(cs, rs, ts).HitTest(5, lod).Id);
                    PureAssert.AreEqual("a", Snapshot(new WorldMapCity[0], rs, ts).HitTest(5, lod).Id);
                    PureAssert.AreEqual("a", Snapshot(new WorldMapCity[0], new WorldMapRoute[0], ts).HitTest(5, lod).Id);
                    Array.Reverse(cs); Array.Reverse(rs); Array.Reverse(ts);
                    PureAssert.AreEqual("a", Snapshot(cs, rs, ts).HitTest(5, lod).Id);
                });
            }
            runner.Add("map/revision/lifecycle", delegate {
                string a = new string('a', 64), b = new string('b', 64); WorldLayerRevision r = new WorldLayerRevision();
                PureAssert.IsTrue(r.IsDirty); PureAssert.AreEqual(0L, r.Revision);
                PureAssert.Throws<InvalidOperationException>(delegate { r.MarkBuilt(0); });
                PureAssert.IsTrue(r.Observe(a)); PureAssert.IsFalse(r.Observe(a)); PureAssert.AreEqual(1L, r.Revision);
                r.MarkBuilt(1); PureAssert.IsFalse(r.IsDirty); PureAssert.AreEqual(a, r.StateHash);
                PureAssert.IsTrue(r.Observe(b)); PureAssert.IsTrue(r.IsDirty);
                PureAssert.Throws<InvalidOperationException>(delegate { r.MarkBuilt(1); }); PureAssert.IsTrue(r.IsDirty);
                PureAssert.IsTrue(r.Observe(a)); PureAssert.IsFalse(r.IsDirty); PureAssert.AreEqual(3L, r.Revision);
                PureAssert.Throws<InvalidOperationException>(delegate { r.MarkBuilt(1); }); r.MarkBuilt(3); PureAssert.IsFalse(r.IsDirty);
            });
            string[] invalidHashes = { null, "", "x", new string('A', 64), new string('g', 64), new string('a', 63), new string('a', 65) };
            for (int i = 0; i < invalidHashes.Length; i++) { string hash = invalidHashes[i]; runner.Add("map/revision/invalid/" + i, delegate { WorldLayerRevision r = new WorldLayerRevision(); PureAssert.Throws<ArgumentException>(delegate { r.Observe(hash); }); PureAssert.AreEqual(0L, r.Revision); }); }
            runner.Add("map/copy/arrays", delegate {
                int[] path = { 1, 2 }; WorldMapRoute route = new WorldMapRoute("r", WorldMapRouteKind.Caravan, path, 1);
                WorldMapCity[] cities = { new WorldMapCity("c", "forge", 1, 1) }; WorldMapRoute[] routes = { route }; WorldMapThreat[] threats = { new WorldMapThreat("t", 2, 1, 0, 1) };
                WorldMapLayerSnapshot s = Snapshot(cities, routes, threats); path[1] = 99; cities[0] = new WorldMapCity(); routes[0] = null; threats[0] = new WorldMapThreat();
                PureAssert.AreEqual(2, s.RouteAt(0).TileAt(1)); PureAssert.AreEqual("c", s.CityAt(0).Id); PureAssert.AreEqual("t", s.ThreatAt(0).Id);
            });
            runner.Add("map/xml/roundtrip", delegate {
                WorldMapLayerSnapshot original = Example(); string xml = WorldMapLayerSnapshotCodec.Serialize(original); WorldMapLayerSnapshot copy = WorldMapLayerSnapshotCodec.Deserialize(xml);
                PureAssert.AreEqual(xml, WorldMapLayerSnapshotCodec.Serialize(copy)); PureAssert.AreEqual(WorldMapLayerSnapshotCodec.Digest(original), WorldMapLayerSnapshotCodec.Digest(copy));
                PureAssert.AreEqual(64, WorldMapLayerSnapshotCodec.Digest(copy).Length); PureAssert.AreEqual("city&one", copy.CityAt(0).Id);
                PureAssert.AreEqual(30, copy.RouteAt(0).TileAt(2)); PureAssert.AreEqual(1, copy.RouteAt(0).ConvoyIndex); PureAssert.AreEqual(350.0, copy.ThreatAt(0).StartDegrees);
                PureAssert.AreEqual(WorldMapHitKind.Convoy, copy.HitTest(20, WorldMapLod.Tactical).Kind);
            });
            runner.Add("map/xml/empty", delegate { string xml = WorldMapLayerSnapshotCodec.Serialize(Empty()); PureAssert.AreEqual(xml, WorldMapLayerSnapshotCodec.Serialize(WorldMapLayerSnapshotCodec.Deserialize(xml))); });
            runner.Add("map/xml/invariant-culture", delegate {
                CultureInfo before = System.Threading.Thread.CurrentThread.CurrentCulture;
                try { System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR"); string xml = WorldMapLayerSnapshotCodec.Serialize(Arc(0.25, 1.5, 2.5)); PureAssert.IsTrue(xml.Contains("radius=\"0.25\"")); PureAssert.AreEqual(xml, WorldMapLayerSnapshotCodec.Serialize(WorldMapLayerSnapshotCodec.Deserialize(xml))); }
                finally { System.Threading.Thread.CurrentThread.CurrentCulture = before; }
            });
            string originalXml = WorldMapLayerSnapshotCodec.Serialize(Example());
            string[] corrupt = { originalXml.Replace("city&amp;one", "city&amp;two"), originalXml.Replace("tile=\"20\"", "tile=\"21\""), originalXml.Replace("sweep=\"30\"", "sweep=\"31\""), originalXml.Replace("digest=\"", "digest=\"0"), originalXml.Replace("<layer ", "<layer extra=\"1\" "), originalXml.Replace("<city ", "<!--x--><city "), originalXml.Replace("version=\"1\"", "version=\"2\""), originalXml.Replace("<layer ", "<layer xmlns=\"urn:test\" "), originalXml + " ", "<!DOCTYPE worldMapSnapshot [<!ENTITY x SYSTEM 'file:///x'>]>" + originalXml, originalXml.Replace("<tile id=\"10\"", "<other id=\"10\""), originalXml.Replace("kind=\"Supply\"", "kind=\"Other\"") };
            for (int i = 0; i < corrupt.Length; i++) { string xml = corrupt[i]; runner.Add("map/xml/tamper/" + i, delegate { Reject(delegate { WorldMapLayerSnapshotCodec.Deserialize(xml); }); }); }
            runner.Add("map/validation/route", delegate {
                PureAssert.Throws<ArgumentException>(delegate { new WorldMapRoute("r", WorldMapRouteKind.Caravan, new int[] { 1, 1 }, 0); });
                PureAssert.Throws<ArgumentException>(delegate { new WorldMapRoute("r", (WorldMapRouteKind)2, new int[] { 1, 2 }, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new WorldMapRoute("r", WorldMapRouteKind.Caravan, new int[] { 1, 2 }, 2); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new WorldMapRoute("r", WorldMapRouteKind.Caravan, new int[] { -1, 2 }, -1); });
                PureAssert.Throws<ArgumentException>(delegate { new WorldMapRoute("r", WorldMapRouteKind.Caravan, null, -1); });
            });
            runner.Add("map/validation/snapshot", delegate {
                PureAssert.Throws<ArgumentException>(delegate { Snapshot(new WorldMapCity[] { new WorldMapCity("x", "forge", 1, 1), new WorldMapCity("x", "forge", 2, 2) }, new WorldMapRoute[0], new WorldMapThreat[0]); });
                PureAssert.Throws<ArgumentException>(delegate { WorldMapPalette.Color("unknown"); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { WorldMapPalette.Radius(0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { WorldMapPalette.Radius(5); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Empty().HitTest(-1, WorldMapLod.Macro); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Empty().HitTest(0, (WorldMapLod)3); });
            });
        }
    }
}
