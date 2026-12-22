using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class DelegatedOutpostTier1To3UpgradeModelTests
{
    static int passed, failed;
    static void Check(bool condition, string label) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL " + label); } }
    static void Reject(Action action, string label) { try { action(); Check(false, label); } catch (Exception) { Check(true, label); } }
    static DelegatedOutpostTier1To3UpgradeModel Make(string site, int spec, int tier, long investment, string[] dlc) { return new DelegatedOutpostTier1To3UpgradeModel(site, (OutpostUpgradeSpecialty)spec, tier, investment, dlc); }
    static string Rehash(string xml) {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</upgradeState>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        StringBuilder hashText = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) { foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hashText.Append(b.ToString("x2")); }
        return "<upgradeState digest=\"" + hashText + "\">" + payload + "</upgradeState>";
    }
    public static int Main() {
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) for (int s = 0; s < 5; s++) for (int t = 1; t <= 3; t++) {
            List<string> chosen = new List<string>();
            for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) chosen.Add(all[i]);
            DelegatedOutpostTier1To3UpgradeModel m = Make("A & <B>", s, t, 123, chosen.ToArray());
            int percent = t == 1 ? 100 : t == 2 ? 135 : 175;
            Check(m.OutputPercent == percent && m.CalculateOutput(199) == 199L * percent / 100, "output");
            Check(m.CalculateOutput(0) == 0 && m.Dlc.Count == chosen.Count, "zero and count");
            int k = 0; for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) Check(m.Dlc[k++] == all[i], "dlc order");
            string xml = m.Serialize();
            DelegatedOutpostTier1To3UpgradeModel copy = DelegatedOutpostTier1To3UpgradeModel.Deserialize(xml);
            Check(copy.Serialize() == xml && copy.StateDigest == m.StateDigest && copy.SiteId == m.SiteId && copy.Specialty == m.Specialty && copy.Tier == t && copy.Investment == 123, "roundtrip");
            if (t < 3) { DelegatedOutpostTier1To3UpgradeModel next = m.Upgrade(7); Check(next.Tier == t + 1 && next.Investment == 130 && m.Tier == t && m.Investment == 123, "upgrade immutable"); }
            else Reject(delegate { m.Upgrade(1); }, "max tier");
        }
        string[] none = new string[0];
        DelegatedOutpostTier1To3UpgradeModel basic = Make("x", 0, 1, 0, none);
        Check(Make(new string('a', 128), 4, 3, long.MaxValue, all).Investment == long.MaxValue, "maximum bounds");
        Check(basic.CalculateOutput(long.MaxValue) == long.MaxValue, "output maximum tier1");
        Reject(delegate { Make(null, 0, 1, 0, none); }, "null site");
        foreach (string bad in new string[] { "", " ", " x", "x ", "a\tb", "a\nb", new string('a',129), "a\u0001" }) { string value = bad; Reject(delegate { Make(value, 0, 1, 0, none); }, "site"); }
        Reject(delegate { Make("x", -1, 1, 0, none); }, "negative specialty");
        Reject(delegate { Make("x", 5, 1, 0, none); }, "large specialty");
        Reject(delegate { Make("x", 0, 0, 0, none); }, "tier zero");
        Reject(delegate { Make("x", 0, 4, 0, none); }, "tier four");
        Reject(delegate { Make("x", 0, 1, -1, none); }, "negative investment");
        Reject(delegate { Make("x", 0, 1, 0, null); }, "null dlc list");
        foreach (string bad in new string[] { null, "", "Anomaly", "royalty", "Other" }) { string value = bad; Reject(delegate { Make("x", 0, 1, 0, new string[] { value }); }, "unsupported dlc"); }
        Reject(delegate { Make("x", 0, 1, 0, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { basic.Upgrade(0); }, "zero upgrade");
        Reject(delegate { basic.Upgrade(-1); }, "negative upgrade");
        Reject(delegate { Make("x", 0, 1, long.MaxValue, none).Upgrade(1); }, "upgrade overflow");
        Reject(delegate { basic.CalculateOutput(-1); }, "negative output");
        Reject(delegate { Make("x", 0, 3, 0, none).CalculateOutput(long.MaxValue); }, "output overflow");
        Reject(delegate { DelegatedOutpostTier1To3UpgradeModel.Deserialize(null); }, "null xml");
        string valid = Make("x", 0, 1, 0, new string[] { "Royalty" }).Serialize();
        string[] changed = {
            valid.Replace("version=\"1\"", "version=\"2\""),
            valid.Replace("site=\"x\"", "site=\" \""),
            valid.Replace("specialty=\"Farming\"", "specialty=\"Unknown\""),
            valid.Replace("tier=\"1\"", "tier=\"4\""),
            valid.Replace("investment=\"0\"", "investment=\"-1\""),
            valid.Replace("name=\"Royalty\"", "name=\"Anomaly\""),
            valid.Replace("<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\" /><dlc name=\"Royalty\" />"),
            valid.Replace("<dlc ", "<unknown ").Replace(" />", " />"),
            valid.Replace("version=\"1\"", "version=\"1\" extra=\"x\""),
            valid.Replace("name=\"Royalty\"", "name=\"Royalty\" extra=\"x\""),
            valid.Replace("<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\">x</dlc>")
        };
        foreach (string mutation in changed) { string input = Rehash(mutation); Reject(delegate { DelegatedOutpostTier1To3UpgradeModel.Deserialize(input); }, "rehashed invalid xml"); }
        Reject(delegate { DelegatedOutpostTier1To3UpgradeModel.Deserialize(valid.Replace("site=\"x\"", "site=\"y\"")); }, "digest mismatch");
        Reject(delegate { DelegatedOutpostTier1To3UpgradeModel.Deserialize("<!DOCTYPE upgradeState [<!ENTITY x 'bad'>]>" + valid); }, "DTD");
        Console.WriteLine("passed=" + passed + " failed=" + failed);
        return failed == 0 ? 0 : 1;
    }
}
