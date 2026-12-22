using System;
using System.Collections.Generic;
using Inheritance.World;

internal static class Batch139BTerritoryTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " accepted"); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " wrong exception " + e.GetType().Name); }
    }

    private static List<TerritoryProfile> Profiles()
    {
        List<TerritoryProfile> result = new List<TerritoryProfile>();
        for (int i = 0; i < 6; i++) result.Add(new TerritoryProfile(Names[i], "Forest", i, 100, false, false));
        return result;
    }

    private static List<TerritoryTile> Capitals()
    {
        List<TerritoryTile> result = new List<TerritoryTile>();
        for (int i = 0; i < 6; i++)
        {
            int[] distances = { 100, 100, 100, 100, 100, 100 };
            distances[i] = 0;
            result.Add(new TerritoryTile(i, "Forest", 100, false, false, distances));
        }
        return result;
    }

    private static TerritorySnapshot Make(List<TerritoryProfile> p, List<TerritoryTile> t)
    {
        return TerritoryBiomeClusteringModel.Create(p, t, 100, 0, 10, 20, 30);
    }

    private static TerritoryTile Tile(int id, int winner, int distance)
    {
        int[] d = { 100, 100, 100, 100, 100, 100 };
        d[winner] = distance;
        return new TerritoryTile(id, "Forest", 100, false, false, d);
    }

    private static void Run()
    {
        List<TerritoryProfile> profiles = Profiles();
        List<TerritoryTile> tiles = Capitals();
        for (int i = 0; i < 6; i++) tiles.Add(Tile(10 + i, i, 5));
        tiles.Add(Tile(20, 0, 10));
        tiles.Add(Tile(21, 0, 11));
        tiles.Add(Tile(22, 0, 20));
        tiles.Add(Tile(23, 0, 21));
        tiles.Add(Tile(24, 0, 30));
        tiles.Add(Tile(25, 0, 31));
        tiles.Add(new TerritoryTile(26, "Forest", 100, false, false, new int[] { 5, 5, 100, 100, 100, 100 }));
        TerritorySnapshot s = Make(profiles, tiles);
        Check(s.Profiles.Count == 6 && s.Tiles.Count == 19 && s.Assignments.Count == 19, "snapshot counts");
        for (int i = 0; i < 6; i++)
        {
            Check(s.Profiles[i].Culture == Names[i], "culture order " + i);
            Check(s.Assignments[i].Culture == Names[i] && s.Assignments[i].Safety == TerritorySafety.High, "capital " + i);
            Check(s.Assignments[6 + i].Culture == Names[i] && s.Assignments[6 + i].Safety == TerritorySafety.High, "winner " + i);
            Check(s.Assignments[6 + i].Scores[i] == 1395, "winner score " + i);
        }
        TerritorySafety[] expected = { TerritorySafety.High, TerritorySafety.Moderate, TerritorySafety.Moderate, TerritorySafety.Low, TerritorySafety.Low, TerritorySafety.Unsafe };
        for (int i = 0; i < expected.Length; i++) Check(s.Assignments[12 + i].Safety == expected[i], "safety threshold " + i);
        Check(s.Assignments[18].Culture == null && s.Assignments[18].Safety == TerritorySafety.Unsafe, "neutral tie");
        List<TerritoryTile> marginTiles = Capitals();
        marginTiles.Add(new TerritoryTile(9, "Forest", 100, false, false, new int[] { 5, 7, 100, 100, 100, 100 }));
        Check(TerritoryBiomeClusteringModel.Create(profiles, marginTiles, 100, 2, 10, 20, 30).Assignments[6].Culture == null, "margin inclusive");
        Check(TerritoryBiomeClusteringModel.Create(profiles, marginTiles, 100, 1, 10, 20, 30).Assignments[6].Culture == Names[0], "margin outside");
        List<TerritoryTile> scoreTiles = Capitals();
        scoreTiles.Add(new TerritoryTile(9, "Desert", 250, true, false, new int[] { 5, 6, 7, 8, 9, 10 }));
        Check(Make(profiles, scoreTiles).Assignments[6].Scores[0] == 145, "biome elevation and water score");
        scoreTiles[6] = new TerritoryTile(9, "Forest", 10000, true, true, new int[] { 5, 6, 7, 8, 9, 10 });
        Check(Make(profiles, scoreTiles).Assignments[6].Scores[0] == 995, "altitude floor and water mismatch");
        for (int profileFlags = 0; profileFlags < 4; profileFlags++)
        {
            List<TerritoryProfile> variedProfiles = Profiles();
            variedProfiles[0] = new TerritoryProfile(Names[0], "Forest", 0, 100, (profileFlags & 1) != 0, (profileFlags & 2) != 0);
            for (int tileFlags = 0; tileFlags < 4; tileFlags++)
            {
                List<TerritoryTile> variedTiles = Capitals();
                variedTiles.Add(new TerritoryTile(9, "Forest", 100, (tileFlags & 1) != 0, (tileFlags & 2) != 0, new int[] { 5, 6, 7, 8, 9, 10 }));
                int expectedScore = 1195;
                if ((profileFlags & 1) == (tileFlags & 1)) expectedScore += 100;
                if ((profileFlags & 2) == (tileFlags & 2)) expectedScore += 100;
                Check(Make(variedProfiles, variedTiles).Assignments[6].Scores[0] == expectedScore, "water feature combination " + profileFlags + "/" + tileFlags);
            }
        }
        List<TerritoryProfile> overridden = Profiles();
        overridden[0] = new TerritoryProfile(Names[0], "Desert", 0, -10000, true, true);
        TerritoryAssignment forcedCapital = TerritoryBiomeClusteringModel.Create(overridden, Capitals(), 100, 1000000, 0, 0, 0).Assignments[0];
        Check(forcedCapital.Scores[0] < forcedCapital.Scores[1] && forcedCapital.Culture == Names[0] && forcedCapital.Safety == TerritorySafety.High, "capital ownership overrides score and margin");
        Check(TerritoryBiomeClusteringModel.Create(profiles, Capitals(), 100, 1000000, 0, 0, 1000000).LowDistance == 1000000, "maximum valid thresholds");
        List<TerritoryProfile> reversedProfiles = Profiles(); reversedProfiles.Reverse();
        List<TerritoryTile> reversedTiles = new List<TerritoryTile>(tiles); reversedTiles.Reverse();
        string xml = TerritoryBiomeClusteringModel.Serialize(s);
        Check(xml == TerritoryBiomeClusteringModel.Serialize(Make(reversedProfiles, reversedTiles)), "input permutation canonicalization");
        TerritorySnapshot copy = TerritoryBiomeClusteringModel.Deserialize(xml);
        Check(xml == TerritoryBiomeClusteringModel.Serialize(copy), "XML exact round trip");
        Check(copy.MinimumCapitalDistance == 100 && copy.NeutralMargin == 0 && copy.HighDistance == 10 && copy.ModerateDistance == 20 && copy.LowDistance == 30, "round trip settings");
        for (int i = 0; i < s.Tiles.Count; i++)
        {
            TerritoryTile a = s.Tiles[i]; TerritoryTile b = copy.Tiles[i];
            Check(a.Id == b.Id && a.Biome == b.Biome && a.Elevation == b.Elevation && a.Coast == b.Coast && a.River == b.River, "round trip tile " + i);
            Check(s.Assignments[i].TileId == copy.Assignments[i].TileId && s.Assignments[i].Culture == copy.Assignments[i].Culture && s.Assignments[i].Safety == copy.Assignments[i].Safety, "round trip assignment " + i);
            for (int j = 0; j < 6; j++) Check(a.Distances[j] == b.Distances[j] && s.Assignments[i].Scores[j] == copy.Assignments[i].Scores[j], "round trip distance and score " + i + "/" + j);
        }
        for (int i = 0; i < 6; i++)
        {
            TerritoryProfile a = s.Profiles[i]; TerritoryProfile b = copy.Profiles[i];
            Check(a.Culture == b.Culture && a.Biome == b.Biome && a.CapitalTile == b.CapitalTile && a.Elevation == b.Elevation && a.Coast == b.Coast && a.River == b.River, "round trip profile " + i);
        }
        int[] mutable = { 1, 2, 3, 4, 5, 6 }; TerritoryTile immutable = new TerritoryTile(77, "Forest", 0, false, false, mutable); mutable[0] = 99;
        Check(immutable.Distances[0] == 1, "distance input copied");
        Reject<NotSupportedException>(delegate { immutable.Distances[0] = 3; }, "distance read-only");
        Reject<NotSupportedException>(delegate { s.Profiles[0] = profiles[0]; }, "profile list read-only");
        Reject<NotSupportedException>(delegate { s.Assignments[0].Scores[0] = 0; }, "score list read-only");
        Check(new TerritoryProfile("X", "B", 0, -10000, true, true).Elevation == -10000, "minimum elevation");
        Check(new TerritoryTile(0, "B", 10000, true, true, new int[] { 0, 1, 2, 3, 4, 1000000 }).Distances[5] == 1000000, "maximum elevation and distance");
        Reject<ArgumentNullException>(delegate { new TerritoryProfile(null, "B", 0, 0, false, false); }, "null culture");
        Reject<ArgumentNullException>(delegate { new TerritoryProfile("X", null, 0, 0, false, false); }, "null biome");
        Reject<ArgumentException>(delegate { new TerritoryProfile("", "B", 0, 0, false, false); }, "empty culture");
        Reject<ArgumentException>(delegate { new TerritoryTile(0, "", 0, false, false, new int[6]); }, "empty biome");
        Reject<ArgumentException>(delegate { new TerritoryProfile(" X", "B", 0, 0, false, false); }, "whitespace identifier");
        Reject<ArgumentException>(delegate { new TerritoryProfile(new string('x', 129), "B", 0, 0, false, false); }, "identifier too long");
        Reject<ArgumentException>(delegate { new TerritoryTile(0, "aNO" + "MALY", 0, false, false, new int[6]); }, "excluded identifier");
        Reject<ArgumentOutOfRangeException>(delegate { new TerritoryProfile("X", "B", -1, 0, false, false); }, "negative capital");
        Reject<ArgumentOutOfRangeException>(delegate { new TerritoryProfile("X", "B", 0, -10001, false, false); }, "low elevation");
        Reject<ArgumentOutOfRangeException>(delegate { new TerritoryTile(0, "B", 10001, false, false, new int[6]); }, "high elevation");
        Reject<ArgumentOutOfRangeException>(delegate { new TerritoryTile(-1, "B", 0, false, false, new int[6]); }, "negative tile");
        Reject<ArgumentNullException>(delegate { new TerritoryTile(0, "B", 0, false, false, null); }, "null distances");
        Reject<ArgumentException>(delegate { new TerritoryTile(0, "B", 0, false, false, new int[5]); }, "distance count");
        Reject<ArgumentOutOfRangeException>(delegate { new TerritoryTile(0, "B", 0, false, false, new int[] { -1, 0, 0, 0, 0, 0 }); }, "negative distance");
        Reject<ArgumentOutOfRangeException>(delegate { new TerritoryTile(0, "B", 0, false, false, new int[] { 1000001, 0, 0, 0, 0, 0 }); }, "excess distance");
        Reject<ArgumentNullException>(delegate { Make(null, tiles); }, "null profiles");
        Reject<ArgumentNullException>(delegate { Make(profiles, null); }, "null tiles");
        Reject<ArgumentOutOfRangeException>(delegate { TerritoryBiomeClusteringModel.Create(profiles, tiles, 0, 0, 10, 20, 30); }, "minimum separation zero");
        Reject<ArgumentOutOfRangeException>(delegate { TerritoryBiomeClusteringModel.Create(profiles, tiles, 1000001, 0, 10, 20, 30); }, "minimum separation excess");
        Reject<ArgumentOutOfRangeException>(delegate { TerritoryBiomeClusteringModel.Create(profiles, tiles, 100, -1, 10, 20, 30); }, "negative margin");
        Reject<ArgumentOutOfRangeException>(delegate { TerritoryBiomeClusteringModel.Create(profiles, tiles, 100, 1000001, 10, 20, 30); }, "excess margin");
        Reject<ArgumentOutOfRangeException>(delegate { TerritoryBiomeClusteringModel.Create(profiles, tiles, 100, 0, 21, 20, 30); }, "unordered safety");
        Reject<ArgumentOutOfRangeException>(delegate { TerritoryBiomeClusteringModel.Create(profiles, tiles, 100, 0, 0, 0, 1000001); }, "excess safety");
        List<TerritoryProfile> badProfiles = Profiles(); badProfiles.Add(badProfiles[0]);
        Reject<ArgumentException>(delegate { Make(badProfiles, tiles); }, "duplicate culture");
        badProfiles = Profiles(); badProfiles[1] = new TerritoryProfile(Names[1], "Forest", 0, 100, false, false);
        Reject<ArgumentException>(delegate { Make(badProfiles, tiles); }, "duplicate capital");
        badProfiles = Profiles(); badProfiles.RemoveAt(0);
        Reject<ArgumentException>(delegate { Make(badProfiles, tiles); }, "missing culture");
        badProfiles = Profiles(); badProfiles[0] = null;
        Reject<ArgumentException>(delegate { Make(badProfiles, tiles); }, "null profile element");
        badProfiles = Profiles(); badProfiles[0] = new TerritoryProfile("Other", "Forest", 0, 100, false, false);
        Reject<ArgumentException>(delegate { Make(badProfiles, tiles); }, "unknown culture");
        List<TerritoryTile> badTiles = Capitals(); badTiles.Add(badTiles[0]);
        Reject<ArgumentException>(delegate { Make(profiles, badTiles); }, "duplicate tile");
        badTiles = Capitals(); badTiles.Add(null);
        Reject<ArgumentException>(delegate { Make(profiles, badTiles); }, "null tile element");
        badTiles = Capitals(); badTiles.RemoveAt(0);
        Reject<ArgumentException>(delegate { Make(profiles, badTiles); }, "missing capital tile");
        badTiles = Capitals(); badTiles[0] = new TerritoryTile(0, "Forest", 100, false, false, new int[] { 1, 100, 100, 100, 100, 100 });
        Reject<ArgumentException>(delegate { Make(profiles, badTiles); }, "capital self distance");
        badTiles = Capitals(); badTiles[0] = new TerritoryTile(0, "Forest", 100, false, false, new int[] { 0, 99, 100, 100, 100, 100 });
        Reject<ArgumentException>(delegate { Make(profiles, badTiles); }, "capital too close");
        badTiles = Capitals(); badTiles[0] = new TerritoryTile(0, "Forest", 100, false, false, new int[] { 0, 101, 100, 100, 100, 100 });
        Reject<ArgumentException>(delegate { Make(profiles, badTiles); }, "asymmetric capitals");
        badTiles = Capitals(); badTiles.Add(new TerritoryTile(9, "Forest", 100, false, false, new int[] { 0, 1, 1, 1, 1, 1 }));
        Reject<ArgumentException>(delegate { Make(profiles, badTiles); }, "noncapital zero distance");
        Reject<ArgumentNullException>(delegate { TerritoryBiomeClusteringModel.Serialize(null); }, "serialize null");
        Reject<ArgumentNullException>(delegate { TerritoryBiomeClusteringModel.Deserialize(null); }, "deserialize null");
        Reject<System.Xml.XmlException>(delegate { TerritoryBiomeClusteringModel.Deserialize(""); }, "empty XML");
        Reject<FormatException>(delegate { TerritoryBiomeClusteringModel.Deserialize(xml.Replace("min=\"100\"", "min=\"99\"")); }, "modified payload");
        Reject<FormatException>(delegate { TerritoryBiomeClusteringModel.Deserialize(xml.Replace("sha256=\"", "sha256=\"0")); }, "modified digest");
        Reject<FormatException>(delegate { TerritoryBiomeClusteringModel.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "modified version");
        Reject<FormatException>(delegate { TerritoryBiomeClusteringModel.Deserialize(xml.Replace("<territory ", "<territory extra=\"x\" ")); }, "extra attribute");
        Reject<FormatException>(delegate { TerritoryBiomeClusteringModel.Deserialize(xml + " "); }, "noncanonical XML");
        Reject<System.Xml.XmlException>(delegate { TerritoryBiomeClusteringModel.Deserialize("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD injection");
    }

    private static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Batch 139b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
