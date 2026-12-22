using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class WorldMapTerritoryBorderModelTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }

    private static void Reject(Action action, string label)
    {
        try { action(); Check(false, label); }
        catch (ArgumentException) { Check(true, label); }
        catch (FormatException) { Check(true, label); }
        catch (InvalidOperationException) { Check(true, label); }
        catch (NotSupportedException) { Check(true, label); }
        catch (System.Xml.XmlException) { Check(true, label); }
        catch (OverflowException) { Check(true, label); }
    }

    private static BorderTile193[] Tiles()
    {
        return new BorderTile193[] { new BorderTile193(4, 4, 0, 0), new BorderTile193(2, 2, 0, 0), new BorderTile193(0, 0, 0, 0), new BorderTile193(3, 3, 0, 0), new BorderTile193(1, 1, 0, 0), new BorderTile193(5, 5, 0, 0) };
    }

    private static BorderEdge193[] Edges()
    {
        return new BorderEdge193[] { new BorderEdge193(3, 4), new BorderEdge193(2, 3), new BorderEdge193(1, 2), new BorderEdge193(1, 0) };
    }

    private static BorderCity193[] Cities()
    {
        return new BorderCity193[] { new BorderCity193("west", 0, "Starmound", "Starmound"), new BorderCity193("east", 4, "Irontree", "Irontree") };
    }

    private static WorldMapTerritoryBorderModel Model(int buffer)
    {
        return new WorldMapTerritoryBorderModel(Tiles(), Edges(), Cities(), buffer);
    }

    private static string Owners(WorldMapTerritoryBorderModel m)
    {
        StringBuilder b = new StringBuilder();
        bool first = true;
        foreach (BorderAssignment193 a in m.Assignments) { if (!first) b.Append("|"); first = false; b.Append(a.Controller); }
        return b.ToString();
    }

    private static string Numbers(IList<int> values)
    {
        StringBuilder b = new StringBuilder();
        foreach (int value in values) { if (b.Length > 0) b.Append(","); b.Append(value.ToString(CultureInfo.InvariantCulture)); }
        return b.ToString();
    }

    private static string Redigest(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder digest = new StringBuilder();
        foreach (byte value in hash) digest.Append(value.ToString("x2", CultureInfo.InvariantCulture));
        return "<snapshot digest=\"" + digest.ToString() + "\">" + payload + "</snapshot>";
    }

    private static void Mutated(string original, string from, string to, string label)
    {
        Check(original.IndexOf(from, StringComparison.Ordinal) >= 0, "mutation fixture " + label);
        string changed = original.Replace(from, to);
        string signed = Redigest(changed);
        Reject(delegate { WorldMapTerritoryBorderModel.FromXml(signed); }, label);
    }

    public static int Main()
    {
        WorldMapTerritoryBorderModel m = Model(0);
        Check(m.Tiles.Count == 6 && m.Tiles[0].Id == 0 && m.Tiles[5].Id == 5, "sorted tiles");
        Check(m.Edges.Count == 4 && m.Edges[0].A == 0 && m.Edges[0].B == 1, "sorted normalized edges");
        Check(m.Cities[0].Id == "east" && m.Cities[1].Id == "west", "sorted cities");
        Check(Owners(m) == "Starmound|Starmound||Irontree|Irontree|", "nearest, tie and unreachable");
        Check(m.Boundaries.Count == 2 && m.Boundaries[0].A == 1 && m.Boundaries[1].A == 2, "neutral boundaries");
        Check(Owners(Model(2)) == "Starmound||||Irontree|", "buffer inclusive boundary");
        Check(Owners(Model(10000)) == "|||||", "maximum buffer");
        BorderRecalculation193 occupied = m.ChangeController("east", "Starmound");
        Check(Owners(occupied.Snapshot) == "Starmound|Starmound|Starmound|Starmound|Starmound|", "occupation recomputation");
        Check(Numbers(occupied.ChangedTiles) == "2,3,4", "occupation changed tiles");
        Check(Numbers(occupied.AffectedTiles) == "1,2,3,4", "occupation affected neighbors");
        Check(Owners(m) == "Starmound|Starmound||Irontree|Irontree|", "original snapshot unchanged");
        BorderRecalculation193 restored = occupied.Snapshot.Liberate("east");
        Check(restored.Snapshot.ToXml() == m.ToXml(), "liberation restores snapshot");
        Check(Numbers(restored.ChangedTiles) == "2,3,4" && Numbers(restored.AffectedTiles) == "1,2,3,4", "liberation affected tiles");
        BorderRecalculation193 neutralChange = Model(10000).ChangeController("east", "Forge");
        Check(neutralChange.ChangedTiles.Count == 0 && Numbers(neutralChange.AffectedTiles) == "4", "unchanged neutral assignments still affect city");
        Check(occupied.Snapshot.Boundaries.Count == 0, "same controller has no boundaries");
        WorldMapTerritoryBorderModel adjacent = new WorldMapTerritoryBorderModel(new BorderTile193[] { new BorderTile193(0, 0, 0, 0), new BorderTile193(1, 0, 1, 0) }, new BorderEdge193[] { new BorderEdge193(0, 1) }, new BorderCity193[] { new BorderCity193("a", 0, "Forge", "Forge"), new BorderCity193("b", 1, "Skymark", "Skymark") }, 0);
        Check(Owners(adjacent) == "Forge|Skymark" && adjacent.Boundaries.Count == 1, "direct faction boundary");
        Check(Owners(new WorldMapTerritoryBorderModel(adjacent.Tiles, adjacent.Edges, adjacent.Cities, 1)) == "|", "buffer includes equal difference");
        string[] factions = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Reduction Swarm", "Inheritance Sphere" };
        for (int i = 0; i < factions.Length; i++)
        {
            BorderCity193 c = new BorderCity193("city", 0, "Starmound", factions[i]);
            WorldMapTerritoryBorderModel one = new WorldMapTerritoryBorderModel(new BorderTile193[] { new BorderTile193(0, -1000000, 1000000, 0) }, new BorderEdge193[0], new BorderCity193[] { c }, 0);
            Check(one.Assignments[0].Controller == factions[i], "controller " + factions[i]);
            Check(WorldMapTerritoryBorderModel.FromXml(one.ToXml()).ToXml() == one.ToXml(), "controller roundtrip " + factions[i]);
            if (i < 6) Check(new BorderCity193("c", 0, factions[i], factions[i]).Nation == factions[i], "nation " + factions[i]);
        }
        Check(new BorderCity193(new string('a', 128), 0, "Forge", "Forge").Id.Length == 128, "maximum identifier");
        Check(new BorderTile193(Int32.MaxValue, 1000000, -1000000, 1000000).Id == Int32.MaxValue, "coordinate and id bounds");
        Reject(delegate { new BorderTile193(-1, 0, 0, 0); }, "negative tile");
        Reject(delegate { new BorderTile193(0, -1000001, 0, 0); }, "low coordinate");
        Reject(delegate { new BorderTile193(0, 0, 1000001, 0); }, "high coordinate");
        Reject(delegate { new BorderTile193(0, 0, 0, 1000001); }, "high z");
        Reject(delegate { new BorderEdge193(0, 0); }, "self edge");
        Reject(delegate { new BorderEdge193(-1, 0); }, "negative edge");
        Reject(delegate { new BorderCity193(null, 0, "Forge", "Forge"); }, "null id");
        Reject(delegate { new BorderCity193("", 0, "Forge", "Forge"); }, "empty id");
        Reject(delegate { new BorderCity193(new string('x', 129), 0, "Forge", "Forge"); }, "long id");
        Reject(delegate { new BorderCity193("bad id", 0, "Forge", "Forge"); }, "invalid id characters");
        Reject(delegate { new BorderCity193("Ano" + "maly", 0, "Forge", "Forge"); }, "excluded id");
        Reject(delegate { new BorderCity193("x", -1, "Forge", "Forge"); }, "negative city tile");
        Reject(delegate { new BorderCity193("x", 0, null, "Forge"); }, "null nation");
        Reject(delegate { new BorderCity193("x", 0, "", "Forge"); }, "empty nation");
        Reject(delegate { new BorderCity193("x", 0, "Reduction Swarm", "Forge"); }, "non-nation");
        Reject(delegate { new BorderCity193("x", 0, "Forge", null); }, "null controller");
        Reject(delegate { new BorderCity193("x", 0, "Forge", ""); }, "empty controller");
        Reject(delegate { new BorderCity193("x", 0, "Forge", "Ano" + "maly"); }, "excluded controller");
        Reject(delegate { new WorldMapTerritoryBorderModel(null, Edges(), Cities(), 0); }, "null tiles");
        Reject(delegate { new WorldMapTerritoryBorderModel(Tiles(), null, Cities(), 0); }, "null edges");
        Reject(delegate { new WorldMapTerritoryBorderModel(Tiles(), Edges(), null, 0); }, "null cities");
        Reject(delegate { new WorldMapTerritoryBorderModel(new BorderTile193[0], Edges(), Cities(), 0); }, "empty tiles");
        Reject(delegate { new WorldMapTerritoryBorderModel(Tiles(), Edges(), new BorderCity193[0], 0); }, "empty cities");
        Reject(delegate { Model(-1); }, "negative buffer");
        Reject(delegate { Model(10001); }, "large buffer");
        Reject(delegate { new WorldMapTerritoryBorderModel(new BorderTile193[] { null }, new BorderEdge193[0], Cities(), 0); }, "null tile");
        Reject(delegate { new WorldMapTerritoryBorderModel(new BorderTile193[] { new BorderTile193(0, 0, 0, 0), new BorderTile193(0, 1, 0, 0) }, new BorderEdge193[0], Cities(), 0); }, "duplicate tile id");
        Reject(delegate { new WorldMapTerritoryBorderModel(new BorderTile193[] { new BorderTile193(0, 0, 0, 0), new BorderTile193(1, 0, 0, 0) }, new BorderEdge193[0], Cities(), 0); }, "duplicate position");
        Reject(delegate { new WorldMapTerritoryBorderModel(Tiles(), new BorderEdge193[] { null }, Cities(), 0); }, "null edge");
        Reject(delegate { new WorldMapTerritoryBorderModel(Tiles(), new BorderEdge193[] { new BorderEdge193(0, 99) }, Cities(), 0); }, "missing edge endpoint");
        Reject(delegate { new WorldMapTerritoryBorderModel(Tiles(), new BorderEdge193[] { new BorderEdge193(0, 1), new BorderEdge193(1, 0) }, Cities(), 0); }, "duplicate edge");
        Reject(delegate { new WorldMapTerritoryBorderModel(Tiles(), Edges(), new BorderCity193[] { null }, 0); }, "null city");
        Reject(delegate { new WorldMapTerritoryBorderModel(Tiles(), Edges(), new BorderCity193[] { new BorderCity193("a", 99, "Forge", "Forge") }, 0); }, "missing city tile");
        Reject(delegate { new WorldMapTerritoryBorderModel(Tiles(), Edges(), new BorderCity193[] { new BorderCity193("a", 0, "Forge", "Forge"), new BorderCity193("a", 1, "Forge", "Forge") }, 0); }, "duplicate city id");
        Reject(delegate { new WorldMapTerritoryBorderModel(Tiles(), Edges(), new BorderCity193[] { new BorderCity193("a", 0, "Forge", "Forge"), new BorderCity193("b", 0, "Forge", "Forge") }, 0); }, "duplicate city tile");
        Reject(delegate { m.ChangeController("east", "Irontree"); }, "unchanged controller");
        Reject(delegate { m.ChangeController("missing", "Forge"); }, "unknown city");
        Reject(delegate { m.ChangeController(null, "Forge"); }, "null city change");
        Reject(delegate { m.Liberate("missing"); }, "unknown liberation");
        Reject(delegate { m.Liberate("east"); }, "already liberated");
        Reject(delegate { m.Assignments.Clear(); }, "immutable assignments");
        Reject(delegate { occupied.AffectedTiles.Add(99); }, "immutable affected list");
        string xml = m.ToXml();
        Check(WorldMapTerritoryBorderModel.FromXml(xml).ToXml() == xml, "exact XML roundtrip");
        Check(WorldMapTerritoryBorderModel.FromXml(xml).Digest == m.Digest, "digest roundtrip");
        Reject(delegate { WorldMapTerritoryBorderModel.FromXml(null); }, "null XML");
        Reject(delegate { WorldMapTerritoryBorderModel.FromXml(""); }, "empty XML");
        Reject(delegate { WorldMapTerritoryBorderModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD injection");
        Reject(delegate { WorldMapTerritoryBorderModel.FromXml(xml.Replace("buffer=\"0\"", "buffer=\"1\"")); }, "digest mismatch");
        Mutated(xml, "version=\"1\"", "version=\"2\"", "wrong version");
        Mutated(xml, "buffer=\"0\"", "buffer=\"-1\"", "invalid buffer");
        Mutated(xml, "buffer=\"0\"", "buffer=\"00\"", "noncanonical buffer");
        Mutated(xml, "<tiles>", "<tiles extra=\"1\">", "extra attribute");
        Mutated(xml, "<tiles>", "<tiles><unexpected />", "extra element");
        Mutated(xml, "<tiles>", "<tiles><!--comment-->", "comment injection");
        Mutated(xml, "<tile id=\"0\"", "<tile id=\"-1\"", "invalid tile id");
        Mutated(xml, "<tile id=\"1\"", "<tile id=\"0\"", "duplicate tile id XML");
        Mutated(xml, "<edge a=\"0\" b=\"1\"", "<edge a=\"1\" b=\"0\"", "noncanonical edge XML");
        Mutated(xml, "nation=\"Irontree\"", "nation=\"Unknown\"", "invalid nation XML");
        Mutated(xml, "controller=\"Irontree\"", "controller=\"Ano" + "maly\"", "excluded XML");
        Mutated(xml, "<cities>", "<cities><city id=\"copy\" tile=\"0\" nation=\"Forge\" controller=\"Forge\" />", "duplicate city tile XML");
        string renamed = xml.Replace("<edges>", "<edge-list>").Replace("</edges>", "</edge-list>");
        Check(renamed != xml, "renamed container fixture");
        Reject(delegate { WorldMapTerritoryBorderModel.FromXml(Redigest(renamed)); }, "incorrect container name");
        Mutated(xml, "<tiles>", "<tiles> ", "noncanonical whitespace");
        Mutated(xml, "id=\"east\"", "id=\"\"", "empty city id XML");
        Mutated(xml, "tile=\"4\"", "tile=\"99\"", "unknown city tile XML");
        Console.WriteLine("Batch 193b: " + passed.ToString(CultureInfo.InvariantCulture) + " passed, " + failed.ToString(CultureInfo.InvariantCulture) + " failed");
        return failed == 0 ? 0 : 1;
    }
}
