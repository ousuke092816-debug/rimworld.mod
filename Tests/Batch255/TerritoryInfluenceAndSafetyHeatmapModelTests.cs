using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World.Heatmap;

public static class TerritoryInfluenceAndSafetyHeatmapModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject<T>(Action action, string name) where T : Exception
    { try { action(); Check(false, name); } catch (T) { Check(true, name); } catch (Exception e) { Check(false, name + " wrong exception " + e.GetType().Name); } }
    static TerritoryTile Tile(int id, int[] edges, string nation, int strength, int damage, bool siege)
    { return new TerritoryTile(id, edges, nation, strength, damage, siege); }
    static TerritoryInfluenceAndSafetyHeatmapModel Model(TerritoryTile[] tiles, string[] dlcs)
    { return new TerritoryInfluenceAndSafetyHeatmapModel(tiles, dlcs); }
    static string Rehash(string payload)
    {
        byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder(); foreach (byte v in hash) b.Append(v.ToString("x2"));
        return "<Envelope digest=\"" + b.ToString() + "\">" + payload + "</Envelope>";
    }
    public static int Main()
    {
        string[] nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int i = 0; i < nations.Length; i++)
        {
            TerritoryInfluenceAndSafetyHeatmapModel single = Model(new TerritoryTile[] { Tile(0, new int[0], nations[i], 100, 0, false) }, new string[0]);
            TerritoryTileResult r = single.Calculate()[0];
            Check(r.Nation == nations[i] && r.SafetyScore == 100 && r.Safety == TerritorySafety.Safe, "nation " + i);
            for (int j = 0; j < nations.Length; j++) Check(r.Influence[nations[j]] == (i == j ? 100 : 0), "influence " + i + "/" + j);
        }
        TerritoryTile[] graph = { Tile(2, new int[] { 1 }, "Irontree", 80, 0, false), Tile(0, new int[] { 1 }, "Starmound", 100, 0, false), Tile(1, new int[] { 2, 0 }, "", 0, 10, false), Tile(3, new int[0], "", 0, 0, false) };
        TerritoryInfluenceAndSafetyHeatmapModel m = Model(graph, dlcs);
        IList<TerritoryTileResult> results = m.Calculate();
        Check(m.Tiles[0].Id == 0 && m.Tiles[1].Neighbors[0] == 0, "sorted tiles and neighbors");
        Check(results[1].Influence["Starmound"] == 90 && results[1].Influence["Irontree"] == 70, "edge propagation");
        Check(results[1].Nation == "Starmound" && results[1].SafetyScore == 10 && results[1].Safety == TerritorySafety.Warzone, "contested damage");
        Check(results[2].Influence["Starmound"] == 80 && results[2].Nation == "Starmound" && results[2].SafetyScore == 0, "tie ordering");
        Check(results[3].Nation == "" && results[3].SafetyScore == 0, "disconnected");
        foreach (int score in new int[] { 0, 39, 40, 69, 70, 100 })
        {
            TerritoryTileResult r = Model(new TerritoryTile[] { Tile(0, new int[0], "Forge", 100, 100 - score, false) }, new string[0]).Calculate()[0];
            Check(r.SafetyScore == score && r.Safety == (score >= 70 ? TerritorySafety.Safe : score >= 40 ? TerritorySafety.Alert : TerritorySafety.Warzone), "safety " + score);
        }
        TerritoryInfluenceAndSafetyHeatmapModel siege = m.SetSiege(1, true).Advance(1, 100);
        Check(siege.Tiles[1].Damage == 100 && siege.Tiles[1].Besieged, "siege cap");
        Check(m.Tiles[1].Damage == 10 && !m.Tiles[1].Besieged, "immutable original");
        siege = siege.SetSiege(1, false).Advance(1, 100);
        Check(siege.Tiles[1].Damage == 0 && !siege.Tiles[1].Besieged, "recovery floor");
        Reject<ArgumentOutOfRangeException>(delegate { m.Advance(1, 0); }, "advance zero");
        Reject<ArgumentOutOfRangeException>(delegate { m.Advance(1, 101); }, "advance high");
        Reject<ArgumentOutOfRangeException>(delegate { m.SetSiege(99, true); }, "unknown siege");
        Reject<ArgumentOutOfRangeException>(delegate { m.Advance(99, 1); }, "unknown advance");
        Reject<ArgumentOutOfRangeException>(delegate { Tile(-1, new int[0], "", 0, 0, false); }, "negative id");
        Reject<ArgumentNullException>(delegate { Tile(0, null, "", 0, 0, false); }, "null neighbors");
        Reject<ArgumentNullException>(delegate { Tile(0, new int[0], null, 0, 0, false); }, "null nation");
        foreach (int n in new int[] { -1, 101 }) { int v = n; Reject<ArgumentOutOfRangeException>(delegate { Tile(0, new int[0], "Forge", v, 0, false); }, "strength range"); Reject<ArgumentOutOfRangeException>(delegate { Tile(0, new int[0], "", 0, v, false); }, "damage range"); }
        Reject<ArgumentException>(delegate { Tile(0, new int[0], "unknown", 1, 0, false); }, "invalid nation");
        Reject<ArgumentException>(delegate { Tile(0, new int[0], "Forge", 0, 0, false); }, "zero source");
        Reject<ArgumentException>(delegate { Tile(0, new int[0], "", 1, 0, false); }, "missing source");
        foreach (int[] edges in new int[][] { new int[] { -1 }, new int[] { 0 }, new int[] { 1, 1 } }) { int[] e = edges; Reject<ArgumentException>(delegate { Tile(0, e, "", 0, 0, false); }, "invalid edge"); }
        Reject<ArgumentNullException>(delegate { Model(null, dlcs); }, "null tiles");
        Reject<ArgumentNullException>(delegate { Model(graph, null); }, "null dlcs");
        Reject<ArgumentException>(delegate { Model(new TerritoryTile[0], dlcs); }, "empty tiles");
        Reject<ArgumentException>(delegate { Model(new TerritoryTile[] { null }, dlcs); }, "null tile");
        Reject<ArgumentException>(delegate { Model(new TerritoryTile[] { graph[0], graph[0] }, dlcs); }, "duplicate id");
        Reject<ArgumentException>(delegate { Model(new TerritoryTile[] { graph[0] }, dlcs); }, "missing edge");
        Reject<ArgumentException>(delegate { Model(new TerritoryTile[] { Tile(0, new int[] { 1 }, "", 0, 0, false), Tile(1, new int[0], "", 0, 0, false) }, dlcs); }, "nonreciprocal edge");
        Reject<ArgumentException>(delegate { Model(graph, new string[] { "Anomaly" }); }, "excluded dlc");
        Reject<ArgumentException>(delegate { Model(graph, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject<ArgumentException>(delegate { Model(graph, new string[] { null }); }, "null dlc");
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) selected.Add(dlcs[i]);
            TerritoryInfluenceAndSafetyHeatmapModel original = Model(graph, selected.ToArray()); string xml = original.ToXml();
            TerritoryInfluenceAndSafetyHeatmapModel copy = TerritoryInfluenceAndSafetyHeatmapModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest() == original.Digest(), "xml exact " + mask);
            for (int i = 0; i < original.Tiles.Count; i++) { TerritoryTile a = original.Tiles[i], b = copy.Tiles[i]; Check(a.Id == b.Id && a.Nation == b.Nation && a.Strength == b.Strength && a.Damage == b.Damage && a.Besieged == b.Besieged && String.Join(",", a.Neighbors) == String.Join(",", b.Neighbors), "xml fields"); }
        }
        string raw = m.ToXml();
        Reject<FormatException>(delegate { TerritoryInfluenceAndSafetyHeatmapModel.FromXml(raw.Replace("strength=\"100\"", "strength=\"99\"")); }, "tampered payload");
        Reject<FormatException>(delegate { TerritoryInfluenceAndSafetyHeatmapModel.FromXml(raw.Replace("digest=\"", "digest=\"0")); }, "tampered digest");
        int start = raw.IndexOf("<Heatmap", StringComparison.Ordinal); string payload = raw.Substring(start, raw.Length - start - "</Envelope>".Length);
        Reject<FormatException>(delegate { TerritoryInfluenceAndSafetyHeatmapModel.FromXml(Rehash(payload.Replace("schema=\"9\"", "schema=\"8\""))); }, "rehash invalid schema");
        Reject<ArgumentException>(delegate { TerritoryInfluenceAndSafetyHeatmapModel.FromXml(Rehash(payload.Replace("Royalty", "Anomaly"))); }, "rehash excluded dlc");
        Reject<FormatException>(delegate { TerritoryInfluenceAndSafetyHeatmapModel.FromXml(Rehash(payload.Replace("strength=\"100\"", "strength=\"0100\""))); }, "rehash noncanonical integer");
        Reject<System.Xml.XmlException>(delegate { TerritoryInfluenceAndSafetyHeatmapModel.FromXml("<!DOCTYPE Envelope [<!ENTITY x 'attack'>]>" + raw); }, "DTD prohibited");
        Reject<ArgumentNullException>(delegate { TerritoryInfluenceAndSafetyHeatmapModel.FromXml(null); }, "null xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
