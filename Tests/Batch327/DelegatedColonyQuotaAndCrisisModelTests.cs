using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class DelegatedColonyQuotaAndCrisisModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action a, string name) { try { a(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static DelegatedQuota Q(string id, int target, int delivered, int due) { return new DelegatedQuota(id, "food", target, delivered, due); }
    static DelegatedColonyQuotaAndCrisisModel M(int day, int level, int delay, string[] dlcs, params DelegatedQuota[] q) { return new DelegatedColonyQuotaAndCrisisModel("colony", day, level, delay, dlcs, q); }
    static string Rehash(string xml)
    {
        int p = xml.IndexOf(" sha256=\"", StringComparison.Ordinal);
        int end = xml.IndexOf('"', p + 9);
        string unsigned = xml.Remove(p, end - p + 1);
        byte[] bytes;
        using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(unsigned));
        StringBuilder h = new StringBuilder();
        foreach (byte b in bytes) h.Append(b.ToString("x2"));
        return unsigned.Insert(p, " sha256=\"" + h.ToString() + "\"");
    }
    public static int Main()
    {
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> dlcs = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(all[i]);
            DelegatedColonyQuotaAndCrisisModel x = M(3, 2, 2, dlcs.ToArray(), Q("b", 10, 2, 2), Q("a", 1, 1, 0));
            string xml = x.ToXml();
            DelegatedColonyQuotaAndCrisisModel y = DelegatedColonyQuotaAndCrisisModel.FromXml(xml);
            Check(y.ToXml() == xml && y.Digest() == x.Digest(), "roundtrip " + mask);
            Check(y.Dlcs.Count == dlcs.Count && y.Quotas.Count == 2 && y.Quotas[0].Id == "a" && y.Quotas[1].Delivered == 2, "fields " + mask);
        }
        DelegatedQuota q = Q("q", 10, 2, 5);
        DelegatedColonyQuotaAndCrisisModel m = M(5, 1, 2, all, q);
        Check(m.DelayDays(q) == 0, "due day");
        DelegatedColonyQuotaAndCrisisModel n = m.AdvanceDay();
        Check(n.Day == 6 && n.CrisisLevel == 0 && n.DelayDays(n.Quotas[0]) == 1, "below threshold");
        n = n.AdvanceDay(); Check(n.CrisisLevel == 1 && n.DelayDays(n.Quotas[0]) == 2, "threshold");
        n = n.AdvanceDay().AdvanceDay().AdvanceDay(); Check(n.CrisisLevel == 3, "cap");
        DelegatedColonyQuotaAndCrisisModel delivered = n.Deliver("q", 8);
        Check(delivered.Quotas[0].Delivered == 10 && n.Quotas[0].Delivered == 2 && delivered.DelayDays(delivered.Quotas[0]) == 0, "delivery immutable");
        Check(delivered.AdvanceDay().CrisisLevel == 2, "recovery");
        Check(M(0, 0, 1, new string[0]).AdvanceDay().CrisisLevel == 0, "floor empty");
        Check(M(0, 0, 1, new string[0], Q("x", 1, 0, 0)).AdvanceDay().CrisisLevel == 1, "one day escalation");
        Reject(delegate { M(Int32.MaxValue, 0, 1, all).AdvanceDay(); }, "overflow");
        Reject(delegate { new DelegatedQuota(null, "x", 1, 0, 0); }, "null id");
        Reject(delegate { Q(" ", 1, 0, 0); }, "blank id");
        Reject(delegate { new DelegatedQuota("x", " x", 1, 0, 0); }, "trim product");
        Reject(delegate { Q("x", 0, 0, 0); }, "target zero");
        Reject(delegate { Q("x", 1, -1, 0); }, "negative delivery");
        Reject(delegate { Q("x", 1, 2, 0); }, "excess delivery");
        Reject(delegate { Q("x", 1, 0, -1); }, "negative due");
        Reject(delegate { M(-1, 0, 1, all); }, "negative day");
        Reject(delegate { M(0, -1, 1, all); }, "negative crisis");
        Reject(delegate { M(0, 4, 1, all); }, "crisis high");
        Reject(delegate { M(0, 0, 0, all); }, "zero threshold");
        Reject(delegate { M(0, 0, 1, new string[] { "Anomaly" }); }, "unsupported DLC");
        Reject(delegate { M(0, 0, 1, new string[] { "royalty" }); }, "DLC case");
        Reject(delegate { M(0, 0, 1, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { M(0, 0, 1, all, Q("x", 1, 0, 0), Q("x", 1, 0, 0)); }, "duplicate quota");
        Reject(delegate { M(0, 0, 1, all, (DelegatedQuota)null); }, "null quota");
        Reject(delegate { m.DelayDays(null); }, "null delay");
        Reject(delegate { m.DelayDays(Q("q", 10, 2, 5)); }, "foreign quota");
        Reject(delegate { m.Deliver("q", 0); }, "zero delivery");
        Reject(delegate { m.Deliver("q", 9); }, "overdelivery");
        Reject(delegate { m.Deliver("missing", 1); }, "unknown delivery");
        string valid = M(3, 2, 2, new string[] { "Royalty" }, Q("x", 10, 2, 1)).ToXml();
        string[] mutations = {
            valid.Replace("version=\"1\"", "version=\"2\""),
            valid.Replace("day=\"3\"", "day=\"03\""),
            valid.Replace("crisis=\"2\"", "crisis=\"4\""),
            valid.Replace("delay=\"2\"", "delay=\"0\""),
            valid.Replace("name=\"Royalty\"", "name=\"Anomaly\""),
            valid.Replace("target=\"10\"", "target=\"0\""),
            valid.Replace("delivered=\"2\"", "delivered=\"11\""),
            valid.Replace("<quota ", "<unknown "),
            valid.Replace("<dlc ", "<dlc extra=\"x\" "),
            valid.Replace("<quota ", "<quota extra=\"x\" ")
        };
        for (int i = 0; i < mutations.Length; i++) { string mutated = Rehash(mutations[i]); Reject(delegate { DelegatedColonyQuotaAndCrisisModel.FromXml(mutated); }, "rehashed mutation " + i); }
        Reject(delegate { DelegatedColonyQuotaAndCrisisModel.FromXml("<!DOCTYPE delegatedColony [<!ENTITY e 'x'>]>" + valid); }, "DTD");
        Reject(delegate { DelegatedColonyQuotaAndCrisisModel.FromXml(valid.Replace("day=\"3\"", "day=\"4\"")); }, "digest mismatch");
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
