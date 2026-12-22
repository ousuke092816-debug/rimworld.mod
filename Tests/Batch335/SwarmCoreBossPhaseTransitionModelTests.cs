using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class SwarmCoreBossPhaseTransitionModelTests
{
    static int passed, failed;
    static readonly string[] Catalog = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static SwarmCoreBossPhaseTransitionModel Make(int p, int d, int t, int delay, IEnumerable<string> dlcs) { return new SwarmCoreBossPhaseTransitionModel(p, d, t, delay, dlcs); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf(" digest=\"", StringComparison.Ordinal);
        int end = xml.IndexOf('"', start + 9);
        string raw = xml.Remove(start, end - start + 1);
        byte[] bytes;
        using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
        StringBuilder hash = new StringBuilder();
        foreach (byte b in bytes) hash.Append(b.ToString("x2"));
        return raw.Insert(start, " digest=\"" + hash + "\"");
    }
    public static int Main()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) dlcs.Add(Catalog[i]);
            SwarmCoreBossPhaseTransitionModel m = Make(1, 0, 0, 10, dlcs);
            Check(m.EnabledDlcs.Count == dlcs.Count, "DLC count " + mask);
            int index = 0;
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) Check(m.EnabledDlcs[index++] == Catalog[i], "DLC order");
            for (int n = 1; n <= 4; n++)
            {
                m = m.DestroyPart();
                Check(m.DestroyedParts == n && m.Phase == Math.Min(4, n + 1) && m.ReconstructionTicks == 0, "destroy " + n);
                Check(m.Victory == (n == 4), "victory " + n);
                Check(m.Reward == (n == 4 ? 1000 + 250 * dlcs.Count : 0), "reward");
                string xml = m.ToXml();
                SwarmCoreBossPhaseTransitionModel copy = SwarmCoreBossPhaseTransitionModel.FromXml(xml);
                Check(copy.ToXml() == xml && copy.IntegrityDigest == m.IntegrityDigest && copy.Phase == m.Phase && copy.DestroyedParts == m.DestroyedParts && copy.ReconstructionTicks == m.ReconstructionTicks && copy.ReconstructionDelay == m.ReconstructionDelay && copy.Reward == m.Reward, "round trip");
            }
            Reject(delegate { m.DestroyPart(); }, "victory destroy");
            Check(Object.ReferenceEquals(m, m.AdvanceTicks(Int32.MaxValue)), "victory ticks");
        }
        for (int p = 1; p <= 4; p++) for (int d = 0; d <= p; d++)
        {
            int ticks = d > 0 && d < 4 ? 9 : 0;
            SwarmCoreBossPhaseTransitionModel m = Make(p, d, ticks, 10, Catalog);
            SwarmCoreBossPhaseTransitionModel next = m.AdvanceTicks(1);
            int expected = d > 0 && d < 4 ? d - 1 : d;
            Check(next.Phase == p && next.DestroyedParts == expected && next.ReconstructionTicks == 0, "rebuild boundary");
            Check(m.DestroyedParts == d && m.ReconstructionTicks == ticks, "immutable");
            Check(SwarmCoreBossPhaseTransitionModel.FromXml(m.ToXml()).ToXml() == m.ToXml(), "state round trip");
        }
        SwarmCoreBossPhaseTransitionModel a = Make(4, 3, 2, 10, Catalog);
        Check(a.AdvanceTicks(7).ReconstructionTicks == 9, "before boundary");
        Check(a.AdvanceTicks(18).DestroyedParts == 1 && a.AdvanceTicks(18).ReconstructionTicks == 0, "multiple rebuild");
        Check(a.AdvanceTicks(Int32.MaxValue).DestroyedParts == 0 && a.AdvanceTicks(Int32.MaxValue).ReconstructionTicks == 0, "overflow safe");
        Check(Object.ReferenceEquals(a, a.AdvanceTicks(0)), "zero ticks");
        Reject(delegate { a.AdvanceTicks(-1); }, "negative ticks");
        Check(Make(1, 0, 0, 1, Catalog).ReconstructionDelay == 1, "minimum delay");
        Check(Make(4, 3, 9999999, 10000000, Catalog).ReconstructionTicks == 9999999, "maximum delay");
        int[][] invalid = { new int[]{0,0,0,1}, new int[]{5,0,0,1}, new int[]{1,-1,0,1}, new int[]{1,2,0,1}, new int[]{4,5,0,1}, new int[]{1,0,0,0}, new int[]{1,0,0,10000001}, new int[]{2,1,-1,10}, new int[]{2,1,10,10}, new int[]{1,0,1,10}, new int[]{4,4,1,10} };
        foreach (int[] x in invalid) Reject(delegate { Make(x[0], x[1], x[2], x[3], Catalog); }, "invalid state");
        Reject(delegate { Make(1, 0, 0, 1, null); }, "null DLC list");
        foreach (string s in new string[] { null, "", " ", "Anomaly", "royalty", "Other" }) Reject(delegate { Make(1, 0, 0, 1, new string[] { s }); }, "invalid DLC");
        Reject(delegate { Make(1, 0, 0, 1, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { ((IList<string>)a.EnabledDlcs).Add("Royalty"); }, "read-only DLC");
        string good = a.ToXml();
        string[] mutations = { good.Replace("phase=\"4\"", "phase=\"5\""), good.Replace("destroyed=\"3\"", "destroyed=\"5\""), good.Replace("ticks=\"2\"", "ticks=\"10\""), good.Replace("delay=\"10\"", "delay=\"0\""), good.Replace("version=\"1\"", "version=\"2\""), good.Replace("<Dlc>Royalty</Dlc>", "<Dlc>Anomaly</Dlc>"), good.Replace("<Dlc>Royalty</Dlc>", "<Dlc bad=\"1\">Royalty</Dlc>"), good.Replace("<Dlc>Royalty</Dlc>", "<Other>Royalty</Other>"), good.Replace("<Dlc>Royalty</Dlc>", "<Dlc>Royalty</Dlc><Dlc>Royalty</Dlc>"), good.Replace("<Dlc>Royalty</Dlc>", "<Dlc><![CDATA[Royalty]]></Dlc>"), good.Replace(" version=\"1\"", " extra=\"1\" version=\"1\"") };
        foreach (string s in mutations) { string changed = Rehash(s); Reject(delegate { SwarmCoreBossPhaseTransitionModel.FromXml(changed); }, "rehashed invalid mutation"); }
        Reject(delegate { SwarmCoreBossPhaseTransitionModel.FromXml(good.Replace("ticks=\"2\"", "ticks=\"3\"")); }, "stale digest");
        Reject(delegate { SwarmCoreBossPhaseTransitionModel.FromXml("<!DOCTYPE SwarmCoreBoss [<!ENTITY x 'x'>]>" + good); }, "DTD");
        Reject(delegate { SwarmCoreBossPhaseTransitionModel.FromXml(null); }, "null XML");
        Reject(delegate { SwarmCoreBossPhaseTransitionModel.FromXml(""); }, "empty XML");
        string validChange = Rehash(good.Replace("ticks=\"2\"", "ticks=\"3\""));
        Check(SwarmCoreBossPhaseTransitionModel.FromXml(validChange).ReconstructionTicks == 3, "valid rehashed state");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}

