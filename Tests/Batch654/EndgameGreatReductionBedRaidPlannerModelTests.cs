using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class EndgameGreatReductionBedRaidPlannerModelTests
{
    static int passed, failed;
    static readonly string[] names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    static readonly string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool value, string label) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + label); } }
    static void Reject<T>(Action action, string label) where T : Exception
    {
        try { action(); Check(false, label); }
        catch (T) { Check(true, label); }
        catch (Exception e) { Check(false, label + " unexpected " + e.GetType().Name); }
    }
    static List<EndgameRaidReinforcement> Forces(int arrival)
    {
        List<EndgameRaidReinforcement> list = new List<EndgameRaidReinforcement>();
        foreach (string name in names) list.Add(new EndgameRaidReinforcement(name, 2, arrival));
        return list;
    }
    static EndgameGreatReductionBedRaidPlannerModel Make(int[] n, IEnumerable<EndgameRaidReinforcement> forces, IEnumerable<string> addons, string id)
    { return new EndgameGreatReductionBedRaidPlannerModel(id, n[0], n[1], n[2], n[3], n[4], n[5], n[6], n[7], n[8], forces, addons); }
    static string Hash(string s)
    {
        using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(s)); StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2")); return b.ToString(); }
    }
    public static int Main()
    {
        int[] n = { 10, 20, 30, 10, 20, 30, 100, 90, 11 };
        List<EndgameRaidReinforcement> f = Forces(100);
        EndgameGreatReductionBedRaidPlannerModel p = Make(n, f, dlcs, "Base & <A>\"\nZ");
        Check(p.Ready && p.SuppliesReady && p.SuppressionActiveAtAssault && p.AllSixNationsPresent, "ready equality boundaries");
        Check(p.FightersAtAssault == 12, "arrival inclusive");
        Check(p.SuppressionEndTick == 101, "end tick");
        for (int i = 0; i < 3; i++) { int[] v = (int[])n.Clone(); v[i]--; EndgameGreatReductionBedRaidPlannerModel q = Make(v, f, dlcs, "base"); Check(!q.SuppliesReady && !q.Ready, "short supply " + i); }
        for (int i = 0; i < 9; i++) { int[] v = (int[])n.Clone(); v[i] = -1; Reject<ArgumentOutOfRangeException>(delegate { Make(v, f, dlcs, "base"); }, "negative " + i); }
        int[] zero = new int[9]; zero[8] = 1;
        Check(Make(zero, new EndgameRaidReinforcement[0], new string[0], "x").SuppliesReady, "zero supplies");
        Check(!Make(zero, new EndgameRaidReinforcement[0], new string[0], "x").Ready, "empty forces");
        int[] v0 = (int[])n.Clone(); v0[8] = 0; Reject<ArgumentOutOfRangeException>(delegate { Make(v0, f, dlcs, "x"); }, "zero duration");
        int[] before = (int[])n.Clone(); before[6] = 89; Check(!Make(before, f, dlcs, "x").SuppressionActiveAtAssault, "before suppression");
        int[] start = (int[])n.Clone(); start[6] = 90; Check(Make(start, f, dlcs, "x").SuppressionActiveAtAssault, "suppression start");
        int[] end = (int[])n.Clone(); end[6] = 101; Check(!Make(end, f, dlcs, "x").SuppressionActiveAtAssault, "suppression end exclusive");
        int[] max = (int[])n.Clone(); max[6] = int.MaxValue; max[7] = int.MaxValue; max[8] = int.MaxValue;
        EndgameGreatReductionBedRaidPlannerModel big = Make(max, f, dlcs, "x"); Check(big.SuppressionEndTick == 4294967294L && big.SuppressionActiveAtAssault, "long end");
        Check(!Make(n, Forces(101), dlcs, "x").AllSixNationsPresent, "late forces");
        Check(Make(n, Forces(101), dlcs, "x").FightersAtAssault == 0, "late fighters");
        f.RemoveAt(0); Check(!Make(n, f, dlcs, "x").AllSixNationsPresent, "five nations"); f = Forces(100);
        foreach (string name in names) { EndgameRaidReinforcement r = new EndgameRaidReinforcement(name, 100000, 0); Check(r.Nation == name && r.Fighters == 100000 && r.ArrivalTick == 0, "nation " + name); }
        Reject<ArgumentNullException>(delegate { new EndgameRaidReinforcement(null, 1, 0); }, "null nation");
        Reject<ArgumentException>(delegate { new EndgameRaidReinforcement("unknown", 1, 0); }, "unknown nation");
        Reject<ArgumentOutOfRangeException>(delegate { new EndgameRaidReinforcement(names[0], 0, 0); }, "zero fighters");
        Reject<ArgumentOutOfRangeException>(delegate { new EndgameRaidReinforcement(names[0], 100001, 0); }, "too many fighters");
        Reject<ArgumentOutOfRangeException>(delegate { new EndgameRaidReinforcement(names[0], 1, -1); }, "negative arrival");
        Reject<ArgumentNullException>(delegate { Make(n, f, dlcs, null); }, "null base");
        Reject<ArgumentException>(delegate { Make(n, f, dlcs, " "); }, "empty base");
        Reject<ArgumentException>(delegate { Make(n, f, dlcs, " x"); }, "trim base");
        Reject<Exception>(delegate { Make(n, f, dlcs, "x\u0001"); }, "invalid XML char");
        Reject<ArgumentNullException>(delegate { Make(n, null, dlcs, "x"); }, "null forces");
        Reject<ArgumentNullException>(delegate { Make(n, f, null, "x"); }, "null dlcs");
        List<EndgameRaidReinforcement> duplicate = Forces(0); duplicate.Add(duplicate[0]);
        Reject<ArgumentException>(delegate { Make(n, duplicate, dlcs, "x"); }, "duplicate nation");
        Reject<ArgumentException>(delegate { Make(n, new EndgameRaidReinforcement[] { null }, dlcs, "x"); }, "null force");
        foreach (string d in dlcs) Check(Make(n, f, new string[] { d }, "x").Dlcs[0] == d, "allowed " + d);
        Reject<ArgumentException>(delegate { Make(n, f, new string[] { "Anomaly" }, "x"); }, "excluded dlc");
        Reject<ArgumentException>(delegate { Make(n, f, new string[] { null }, "x"); }, "null dlc");
        Reject<ArgumentException>(delegate { Make(n, f, new string[] { "Royalty", "Royalty" }, "x"); }, "duplicate dlc");
        Reject<ArgumentException>(delegate { Make(n, f, new string[] { "royalty" }, "x"); }, "case sensitive dlc");
        string xml = p.ToXml(), digest = p.Digest();
        EndgameGreatReductionBedRaidPlannerModel round = EndgameGreatReductionBedRaidPlannerModel.FromXml(xml, digest);
        Check(round.ToXml() == xml && round.Digest() == digest, "exact XML round trip");
        Check(round.BaseId == p.BaseId && round.Food == 10 && round.Medicine == 20 && round.Ammunition == 30, "round trip fields");
        Check(round.RequiredFood == 10 && round.RequiredMedicine == 20 && round.RequiredAmmunition == 30, "round trip requirements");
        Check(round.AssaultTick == 100 && round.SuppressionStartTick == 90 && round.SuppressionDurationTicks == 11, "round trip ticks");
        Check(round.Reinforcements.Count == 6 && round.Dlcs.Count == 4, "round trip collections");
        for (int i = 0; i < 6; i++) Check(round.Reinforcements[i].Nation == p.Reinforcements[i].Nation && round.Reinforcements[i].Fighters == p.Reinforcements[i].Fighters && round.Reinforcements[i].ArrivalTick == p.Reinforcements[i].ArrivalTick, "round force " + i);
        for (int i = 0; i < 4; i++) Check(round.Dlcs[i] == p.Dlcs[i], "round dlc " + i);
        Reject<NotSupportedException>(delegate { p.Dlcs.Add("Royalty"); }, "read only dlcs");
        Reject<NotSupportedException>(delegate { p.Reinforcements.Clear(); }, "read only forces");
        Reject<ArgumentNullException>(delegate { EndgameGreatReductionBedRaidPlannerModel.FromXml(null, digest); }, "null xml");
        Reject<ArgumentNullException>(delegate { EndgameGreatReductionBedRaidPlannerModel.FromXml(xml, null); }, "null digest");
        Reject<FormatException>(delegate { EndgameGreatReductionBedRaidPlannerModel.FromXml(xml, new string('0', 64)); }, "wrong digest");
        string changed = xml.Replace("food=\"10\"", "food=\"11\"");
        Reject<FormatException>(delegate { EndgameGreatReductionBedRaidPlannerModel.FromXml(changed, digest); }, "changed data old digest");
        Check(EndgameGreatReductionBedRaidPlannerModel.FromXml(changed, Hash(changed)).Food == 11, "recomputed digest is not authentication");
        string extra = xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\"");
        Reject<FormatException>(delegate { EndgameGreatReductionBedRaidPlannerModel.FromXml(extra, Hash(extra)); }, "extra attribute recomputed");
        string space = xml.Replace("food=\"10\"", "food=\"010\"");
        Reject<FormatException>(delegate { EndgameGreatReductionBedRaidPlannerModel.FromXml(space, Hash(space)); }, "noncanonical number recomputed");
        string wrong = xml.Replace("version=\"1\"", "version=\"2\"");
        Reject<FormatException>(delegate { EndgameGreatReductionBedRaidPlannerModel.FromXml(wrong, Hash(wrong)); }, "version recomputed");
        string injected = "<!DOCTYPE raidPlan [<!ENTITY x 'test'>]>" + xml;
        Reject<System.Xml.XmlException>(delegate { EndgameGreatReductionBedRaidPlannerModel.FromXml(injected, Hash(injected)); }, "DTD prohibited");
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 && passed >= 40 ? 0 : 1;
    }
}
