using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class ReductionSwarmInvasionFrontTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " accepted"); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " threw " + e.GetType().Name); }
    }

    private static InvasionFrontForce[] Forces(int[] weights, int bed)
    {
        InvasionFrontForce[] result = new InvasionFrontForce[8];
        for (int i = 0; i < 8; i++) result[i] = new InvasionFrontForce("unit" + i, i == bed, weights[i]);
        return result;
    }

    private static InvasionFrontForce[] EqualForces()
    {
        return Forces(new int[] { 1, 1, 1, 1, 1, 1, 1, 1 }, 7);
    }

    private static ReductionSwarmInvasionFrontModel Model(InvasionFrontPhase phase, int budget)
    {
        return new ReductionSwarmInvasionFrontModel(phase, budget, new int[] { 9, 0, 4 }, EqualForces());
    }

    // Rehash the actual mutated front bytes, independently of the production digest method.
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<front", StringComparison.Ordinal);
        int end = xml.IndexOf("</front>", StringComparison.Ordinal) + "</front>".Length;
        string body = xml.Substring(start, end - start);
        string hash;
        using (SHA256 sha = SHA256.Create())
            hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(body))).Replace("-", "").ToLowerInvariant();
        int hashStart = xml.IndexOf("sha256=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, hashStart) + hash + xml.Substring(hashStart + 64);
    }

    private static void RejectMutated(string xml, string before, string after, string name)
    {
        Check(xml.Contains(before), name + " fixture");
        string mutated = Rehash(xml.Replace(before, after));
        Reject<Exception>(delegate { ReductionSwarmInvasionFrontXml.Deserialize(mutated); }, name);
    }

    private static void Run()
    {
        for (int p = 0; p < 4; p++)
        {
            InvasionFrontPhase phase = (InvasionFrontPhase)p;
            ReductionSwarmInvasionFrontModel m = Model(phase, 11);
            Check(m.Phase == phase && m.Budget == 11, "phase and budget " + p);
            Check(m.Tiles.Count == 3 && m.Tiles[0] == 0 && m.Tiles[1] == 4 && m.Tiles[2] == 9, "sorted tiles " + p);
            Check(m.Forces.Count == 8 && m.Forces[7].IsBed, "seven units and bed " + p);
            int sum = 0;
            for (int i = 0; i < 8; i++)
            {
                InvasionFrontAllocation a = m.Allocate()[i];
                Check(a.Id == "unit" + i && a.Amount == (i < 3 ? 2 : 1) && a.IsBed == (i == 7), "equal allocation " + p + "/" + i);
                sum += a.Amount;
            }
            Check(sum == 11, "allocation conservation " + p);
            string xml = ReductionSwarmInvasionFrontXml.Serialize(m);
            ReductionSwarmInvasionFrontModel roundtrip = ReductionSwarmInvasionFrontXml.Deserialize(xml);
            Check(ReductionSwarmInvasionFrontXml.Serialize(roundtrip) == xml, "exact XML round trip " + p);
            Check(ReductionSwarmInvasionFrontXml.Digest(roundtrip) == ReductionSwarmInvasionFrontXml.Digest(m), "round trip digest " + p);
            Reject<InvalidOperationException>(delegate { m.AdvancePhase(false); }, "not ready " + p);
            if (p < 3)
            {
                Check(m.AdvancePhase(true).Phase == (InvasionFrontPhase)(p + 1), "phase transition " + p);
                ReductionSwarmInvasionFrontModel expanded = m.Expand(new InvasionFrontExpansion[] { new InvasionFrontExpansion(9, 12), new InvasionFrontExpansion(0, 3) });
                Check(expanded.Tiles.Count == 5 && expanded.Tiles[1] == 3 && expanded.Tiles[4] == 12, "expansion " + p);
                Check(m.Tiles.Count == 3 && m.Phase == phase, "original unchanged " + p);
            }
            else
            {
                Reject<InvalidOperationException>(delegate { m.AdvancePhase(true); }, "final phase");
                Reject<InvalidOperationException>(delegate { m.Expand(new InvasionFrontExpansion[] { new InvasionFrontExpansion(0, 1) }); }, "final expansion");
            }
        }

        ReductionSwarmInvasionFrontModel weighted = new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 10, new int[] { 0 }, Forces(new int[] { 5, 3, 2, 0, 0, 0, 0, 0 }, 7));
        Check(weighted.Allocate()[0].Amount == 5 && weighted.Allocate()[1].Amount == 3 && weighted.Allocate()[2].Amount == 2 && weighted.Allocate()[7].Amount == 0, "weighted allocation");
        ReductionSwarmInvasionFrontModel uneven = new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 7, new int[] { 0 }, Forces(new int[] { 5, 3, 2, 0, 0, 0, 0, 0 }, 7));
        Check(uneven.Allocate()[0].Amount == 4 && uneven.Allocate()[1].Amount == 2 && uneven.Allocate()[2].Amount == 1, "largest remainder allocation");
        for (int bed = 0; bed < 8; bed++)
        {
            ReductionSwarmInvasionFrontModel placed = new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 1, new int[] { 0 }, Forces(new int[] { 1, 1, 1, 1, 1, 1, 1, 1 }, bed));
            string placedXml = ReductionSwarmInvasionFrontXml.Serialize(placed);
            Check(ReductionSwarmInvasionFrontXml.Deserialize(placedXml).Forces[bed].IsBed, "bed position " + bed);
            Check(ReductionSwarmInvasionFrontXml.Serialize(ReductionSwarmInvasionFrontXml.Deserialize(placedXml)) == placedXml, "bed position round trip " + bed);
        }
        Check(Model(InvasionFrontPhase.Reconnaissance, 0).Allocate()[0].Amount == 0, "zero budget");
        ReductionSwarmInvasionFrontModel max = new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 1000000000, new int[] { Int32.MaxValue }, Forces(new int[] { 1000000, 0, 0, 0, 0, 0, 0, 0 }, 0));
        Check(max.Allocate()[0].Amount == 1000000000 && max.Tiles[0] == Int32.MaxValue, "upper numeric bounds");
        List<int> many = new List<int>();
        for (int i = 0; i < 4096; i++) many.Add(i);
        ReductionSwarmInvasionFrontModel full = new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, many, EqualForces());
        Check(full.Tiles.Count == 4096, "maximum tile count");
        Reject<ArgumentException>(delegate { full.Expand(new InvasionFrontExpansion[] { new InvasionFrontExpansion(0, 4096) }); }, "expansion exceeds tile limit");
        many.Add(4096);
        Reject<ArgumentException>(delegate { new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, many, EqualForces()); }, "tile count exceeds limit");
        Check(new InvasionFrontForce(new string('x', 128), false, 0).Id.Length == 128, "maximum identifier length");
        Reject<ArgumentException>(delegate { new InvasionFrontForce(new string('x', 129), false, 0); }, "identifier too long");
        Reject<ArgumentNullException>(delegate { new InvasionFrontForce(null, false, 1); }, "null identifier");
        Reject<ArgumentException>(delegate { new InvasionFrontForce("", false, 1); }, "empty identifier");
        Reject<ArgumentException>(delegate { new InvasionFrontForce(" x", false, 1); }, "identifier whitespace");
        Reject<ArgumentException>(delegate { new InvasionFrontForce("x\u0001", false, 1); }, "invalid XML character");
        Reject<ArgumentException>(delegate { new InvasionFrontForce("ano" + "maly", false, 1); }, "excluded DLC identifier");
        Reject<ArgumentOutOfRangeException>(delegate { new InvasionFrontForce("a", false, -1); }, "negative weight");
        Reject<ArgumentOutOfRangeException>(delegate { new InvasionFrontForce("a", false, 1000001); }, "weight too large");
        Reject<ArgumentOutOfRangeException>(delegate { new InvasionFrontExpansion(-1, 0); }, "negative source");
        Reject<ArgumentOutOfRangeException>(delegate { new InvasionFrontExpansion(0, -1); }, "negative target");
        Reject<ArgumentOutOfRangeException>(delegate { new InvasionFrontExpansion(0, 0); }, "self edge");
        Reject<ArgumentOutOfRangeException>(delegate { Model((InvasionFrontPhase)4, 0); }, "invalid phase");
        Reject<ArgumentOutOfRangeException>(delegate { Model(InvasionFrontPhase.Reconnaissance, -1); }, "negative budget");
        Reject<ArgumentOutOfRangeException>(delegate { Model(InvasionFrontPhase.Reconnaissance, 1000000001); }, "budget too large");
        Reject<ArgumentNullException>(delegate { new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, null, EqualForces()); }, "null tiles");
        Reject<ArgumentNullException>(delegate { new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, new int[] { 0 }, null); }, "null forces");
        Reject<ArgumentException>(delegate { new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, new int[0], EqualForces()); }, "empty tiles");
        Reject<ArgumentOutOfRangeException>(delegate { new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, new int[] { -1 }, EqualForces()); }, "negative tile");
        Reject<ArgumentException>(delegate { new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, new int[] { 1, 1 }, EqualForces()); }, "duplicate tiles");
        Reject<ArgumentException>(delegate { new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, new int[] { 0 }, new InvasionFrontForce[0]); }, "empty forces");
        InvasionFrontForce[] duplicate = EqualForces(); duplicate[1] = new InvasionFrontForce("UNIT0", false, 1);
        Reject<ArgumentException>(delegate { new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, new int[] { 0 }, duplicate); }, "duplicate identifier ignoring case");
        InvasionFrontForce[] missing = EqualForces(); missing[1] = null;
        Reject<ArgumentException>(delegate { new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, new int[] { 0 }, missing); }, "null force");
        Reject<ArgumentException>(delegate { new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, new int[] { 0 }, Forces(new int[8], 7)); }, "zero total weight");
        Reject<ArgumentException>(delegate { new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, new int[] { 0 }, Forces(new int[] { 1, 1, 1, 1, 1, 1, 1, 1 }, -1)); }, "missing bed");
        InvasionFrontForce[] twoBeds = EqualForces(); twoBeds[0] = new InvasionFrontForce("unit0", true, 1);
        Reject<ArgumentException>(delegate { new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 0, new int[] { 0 }, twoBeds); }, "multiple beds");
        ReductionSwarmInvasionFrontModel front = Model(InvasionFrontPhase.Reconnaissance, 11);
        Reject<ArgumentNullException>(delegate { front.Expand(null); }, "null proposals");
        Reject<ArgumentException>(delegate { front.Expand(new InvasionFrontExpansion[0]); }, "empty proposals");
        Reject<ArgumentException>(delegate { front.Expand(new InvasionFrontExpansion[] { null }); }, "null proposal");
        Reject<ArgumentException>(delegate { front.Expand(new InvasionFrontExpansion[] { new InvasionFrontExpansion(2, 3) }); }, "unknown source");
        Reject<ArgumentException>(delegate { front.Expand(new InvasionFrontExpansion[] { new InvasionFrontExpansion(0, 4) }); }, "occupied target");
        Reject<ArgumentException>(delegate { front.Expand(new InvasionFrontExpansion[] { new InvasionFrontExpansion(0, 3), new InvasionFrontExpansion(4, 3) }); }, "duplicate targets");
        Reject<ArgumentException>(delegate { front.Expand(new InvasionFrontExpansion[] { new InvasionFrontExpansion(0, 3), new InvasionFrontExpansion(3, 5) }); }, "new tile cannot be source in same step");
        Reject<ArgumentNullException>(delegate { ReductionSwarmInvasionFrontXml.Serialize(null); }, "serialize null");
        Reject<ArgumentNullException>(delegate { ReductionSwarmInvasionFrontXml.Digest(null); }, "digest null");
        Reject<ArgumentNullException>(delegate { ReductionSwarmInvasionFrontXml.Deserialize(null); }, "deserialize null");
        Reject<FormatException>(delegate { ReductionSwarmInvasionFrontXml.Deserialize(""); }, "empty XML");
        Reject<FormatException>(delegate { ReductionSwarmInvasionFrontXml.Deserialize(new string('x', 1000001)); }, "oversize XML");
        string valid = ReductionSwarmInvasionFrontXml.Serialize(front);
        Check(Rehash(valid) == valid, "independent digest agrees");
        string validChange = Rehash(valid.Replace("budget=\"11\"", "budget=\"12\""));
        Check(ReductionSwarmInvasionFrontXml.Deserialize(validChange).Budget == 12, "rehashed valid change is accepted");
        RejectMutated(valid, "phase=\"0\"", "phase=\"4\"", "invalid phase XML");
        RejectMutated(valid, "budget=\"11\"", "budget=\"1000000001\"", "invalid budget XML");
        RejectMutated(valid, "budget=\"11\"", "budget=\"011\"", "noncanonical number");
        RejectMutated(valid, "<front ", "<front extra=\"x\" ", "extra front attribute");
        RejectMutated(valid, "<tile id=\"0\" />", "<tile id=\"0\" extra=\"x\" />", "extra tile attribute");
        RejectMutated(valid, "<tile id=\"0\" />", "<tile id=\"0\" /><tile id=\"0\" />", "duplicate tile XML");
        RejectMutated(valid, "<tile id=\"0\" />", "<unknown id=\"0\" />", "unknown element");
        RejectMutated(valid, "<tile id=\"0\" />", "<tile id=\"0\">x</tile>", "element text");
        RejectMutated(valid, "id=\"unit0\" bed=\"0\"", "id=\"unit1\" bed=\"0\"", "duplicate force XML");
        RejectMutated(valid, "id=\"unit0\" bed=\"0\"", "id=\"unit0\" bed=\"2\"", "invalid bed XML");
        RejectMutated(valid, "id=\"unit0\" bed=\"0\"", "id=\"unit0\" bed=\"1\"", "multiple beds XML");
        RejectMutated(valid, "weight=\"1\"", "weight=\"1000001\"", "weight out of range XML");
        RejectMutated(valid, "id=\"unit0\"", "id=\"ano" + "maly\"", "excluded DLC XML");
        Reject<FormatException>(delegate { ReductionSwarmInvasionFrontXml.Deserialize(valid.Replace("version=\"1\"", "version=\"2\"")); }, "snapshot version");
        Reject<FormatException>(delegate { ReductionSwarmInvasionFrontXml.Deserialize(valid.Replace("sha256=\"", "sha256=\"0")); }, "bad digest");
        Reject<System.Xml.XmlException>(delegate { ReductionSwarmInvasionFrontXml.Deserialize("<!DOCTYPE snapshot [<!ENTITY x 'injected'>]>" + valid); }, "DTD injection");
    }

    public static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
