using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class CityReconstructionAndRepopulationModelTests
{
    private static int passed, failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }
    private static CityReconstructionAndRepopulationModel Make(string id, int p, int s, int pop, int cost, IEnumerable<string> dlcs)
    { return new CityReconstructionAndRepopulationModel(id, p, s, pop, cost, dlcs); }
    private static string Signed(string payload)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder digest = new StringBuilder();
            foreach (byte b in bytes) digest.Append(b.ToString("x2"));
            return "<reconstructionSnapshot digest=\"" + digest + "\">" + payload + "</reconstructionSnapshot>";
        }
    }
    private static void Main()
    {
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        string[] none = new string[0];
        var m = Make("City & <A>", 40, 70, 101, 101, all);
        Check(m.CityId == "City & <A>", "id");
        Check(m.Progress == 40 && m.Safety == 70, "initial state");
        Check(m.DisplacedPopulation == 101 && m.BaseCost == 101, "initial inputs");
        Check(m.ReturnRate == 40 && m.ReturnedPopulation == 40, "progress limits returns and rounds down");
        Check(m.Dlcs.Count == 4 && m.Dlcs[0] == "Biotech" && m.Dlcs[1] == "Ideology" && m.Dlcs[2] == "Odyssey" && m.Dlcs[3] == "Royalty", "sorted DLCs");
        Reject<NotSupportedException>(delegate { m.Dlcs.Add("Royalty"); }, "read-only DLCs");
        Check(m.CostTo(40) == 0, "zero cost");
        Check(m.CostTo(41) == 142, "rounded cost");
        Check(m.CostTo(42) == 285, "sum cost");
        var advanced = m.Advance(42, 285);
        Check(advanced.Progress == 42 && advanced.Safety == 70 && advanced.CityId == m.CityId, "advance exact supplies");
        Check(m.Progress == 40, "advance immutable");
        Check(m.Advance(40, 0).Progress == 40, "advance no-op");
        Check(m.Advance(41, 1000).Progress == 41, "advance surplus");
        Reject<InvalidOperationException>(delegate { m.Advance(42, 284); }, "insufficient supplies");
        Reject<ArgumentOutOfRangeException>(delegate { m.Advance(40, -1); }, "negative supplies");
        Reject<ArgumentOutOfRangeException>(delegate { m.CostTo(39); }, "target below progress");
        Reject<ArgumentOutOfRangeException>(delegate { m.CostTo(101); }, "target over max");
        var safer = m.WithSafety(10);
        Check(safer.ReturnRate == 10 && safer.ReturnedPopulation == 10, "safety limits returns");
        Check(m.Safety == 70 && safer.Progress == 40, "safety immutable");
        Reject<ArgumentOutOfRangeException>(delegate { m.WithSafety(101); }, "invalid safety update");
        var low = Make("x", 0, 0, 0, 1, none);
        Check(low.ReturnRate == 0 && low.ReturnedPopulation == 0, "minimum values");
        Check(low.CostTo(1) == 1 && low.CostTo(2) == 3, "cost rounding at minimum");
        var high = Make("x", 100, 100, 100000000, 1000000, all);
        Check(high.ReturnedPopulation == 100000000 && high.CostTo(100) == 0, "maximum values");
        Check(Make("x", 0, 100, 1, 1000000, none).CostTo(100) == 149500000L, "large cost");
        Reject<ArgumentNullException>(delegate { Make(null, 0, 0, 0, 1, none); }, "null id");
        foreach (string id in new string[] { "", " ", " x", "x ", "x\u0001" })
        { string value = id; Reject<ArgumentException>(delegate { Make(value, 0, 0, 0, 1, none); }, "invalid id"); }
        foreach (int p in new int[] { -1, 101 })
        { int value = p; Reject<ArgumentOutOfRangeException>(delegate { Make("x", value, 0, 0, 1, none); }, "invalid progress"); }
        foreach (int s in new int[] { -1, 101 })
        { int value = s; Reject<ArgumentOutOfRangeException>(delegate { Make("x", 0, value, 0, 1, none); }, "invalid safety"); }
        foreach (int pop in new int[] { -1, 100000001 })
        { int value = pop; Reject<ArgumentOutOfRangeException>(delegate { Make("x", 0, 0, value, 1, none); }, "invalid population"); }
        foreach (int cost in new int[] { 0, 1000001 })
        { int value = cost; Reject<ArgumentOutOfRangeException>(delegate { Make("x", 0, 0, 0, value, none); }, "invalid cost"); }
        Reject<ArgumentNullException>(delegate { Make("x", 0, 0, 0, 1, null); }, "null DLC list");
        foreach (string dlc in new string[] { "Anomaly", "royalty", "", null, "Other" })
        { string value = dlc; Reject<ArgumentException>(delegate { Make("x", 0, 0, 0, 1, new string[] { value }); }, "unsupported DLC"); }
        Reject<ArgumentException>(delegate { Make("x", 0, 0, 0, 1, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        foreach (string dlc in all)
        { var single = Make("x", 1, 2, 3, 4, new string[] { dlc }); Check(single.Dlcs.Count == 1 && single.Dlcs[0] == dlc, "supported DLC " + dlc); }
        string xml = m.ToXml();
        var restored = CityReconstructionAndRepopulationModel.FromXml(xml);
        Check(restored.ToXml() == xml, "exact XML round trip");
        Check(restored.CityId == m.CityId && restored.Progress == m.Progress && restored.Safety == m.Safety && restored.DisplacedPopulation == m.DisplacedPopulation && restored.BaseCost == m.BaseCost, "round trip fields");
        Check(restored.Digest() == m.Digest() && restored.Dlcs.Count == 4, "round trip digest and DLC");
        Check(CityReconstructionAndRepopulationModel.FromXml(low.ToXml()).ToXml() == low.ToXml(), "empty DLC round trip");
        Check(CityReconstructionAndRepopulationModel.FromXml(high.ToXml()).ToXml() == high.ToXml(), "maximum round trip");
        Reject<FormatException>(delegate { CityReconstructionAndRepopulationModel.FromXml(xml.Replace("progress=\"40\"", "progress=\"41\"")); }, "tampered payload");
        Reject<FormatException>(delegate { CityReconstructionAndRepopulationModel.FromXml(xml.Replace(m.Digest(), new string('0', 64))); }, "tampered digest");
        string payload = "<cityReconstruction version=\"1\" id=\"x\" progress=\"101\" safety=\"0\" displaced=\"0\" baseCost=\"1\" />";
        Reject<ArgumentOutOfRangeException>(delegate { CityReconstructionAndRepopulationModel.FromXml(Signed(payload)); }, "recomputed digest invalid progress");
        string badDlc = "<cityReconstruction version=\"1\" id=\"x\" progress=\"0\" safety=\"0\" displaced=\"0\" baseCost=\"1\"><dlc name=\"Anomaly\" /></cityReconstruction>";
        Reject<ArgumentException>(delegate { CityReconstructionAndRepopulationModel.FromXml(Signed(badDlc)); }, "recomputed digest unsupported DLC");
        Reject<System.Xml.XmlException>(delegate { CityReconstructionAndRepopulationModel.FromXml("<!DOCTYPE reconstructionSnapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD rejected");
        Reject<ArgumentNullException>(delegate { CityReconstructionAndRepopulationModel.FromXml(null); }, "null XML");
        Reject<ArgumentException>(delegate { CityReconstructionAndRepopulationModel.FromXml(" "); }, "empty XML");
        Reject<FormatException>(delegate { CityReconstructionAndRepopulationModel.FromXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version rejected");
        Reject<FormatException>(delegate { CityReconstructionAndRepopulationModel.FromXml(xml.Replace("<reconstructionSnapshot ", "<reconstructionSnapshot extra=\"1\" ")); }, "extra attribute rejected");
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        Environment.ExitCode = failed == 0 ? 0 : 1;
    }
}
