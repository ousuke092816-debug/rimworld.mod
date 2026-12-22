using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Inheritance.Core;

public static class CampaignDifficultyPresetProfileModelTests
{
    private static int passed, failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
        catch (OverflowException) { Check(true, name); }
    }
    private static CampaignDifficultyPresetProfileModel Make(string id, decimal raid, decimal dip, decimal auto, IEnumerable<string> dlcs)
    { return new CampaignDifficultyPresetProfileModel(id, raid, dip, auto, dlcs); }
    private static string Rehash(string xml)
    {
        string raw = Regex.Replace(xml, " sha256=\"[0-9a-f]+\"", "");
        byte[] bytes = Encoding.UTF8.GetBytes(raw);
        StringBuilder digest = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(bytes)) digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return Regex.Replace(xml, "sha256=\"[0-9a-f]+\"", "sha256=\"" + digest + "\"");
    }
    public static int Main()
    {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> input = new List<string>();
            for (int i = 0; i < names.Length; i++) if ((mask & (1 << i)) != 0) input.Add(names[i]);
            CampaignDifficultyPresetProfileModel p = Make("P_1-A", 1.25m, 2.5m, 0.75m, input);
            input.Clear();
            string xml = p.SerializeXml();
            CampaignDifficultyPresetProfileModel q = CampaignDifficultyPresetProfileModel.DeserializeXml(xml);
            Check(q.SerializeXml() == xml, "roundtrip " + mask);
            Check(q.Id == p.Id && q.RaidMultiplier == 1.25m && q.DiplomacySensitivity == 2.5m && q.DelegationAutomation == 0.75m, "fields " + mask);
            Check(q.Dlcs.Count == p.Dlcs.Count && q.Dlcs.Count == CountBits(mask), "copy " + mask);
            for (int i = 0; i < q.Dlcs.Count; i++) Check(q.Dlcs[i] == p.Dlcs[i] && (i == 0 || String.CompareOrdinal(q.Dlcs[i - 1], q.Dlcs[i]) < 0), "dlc order " + mask);
            Check(q.ComputeDigest() == p.ComputeDigest() && p.ComputeDigest().Length == 64, "digest " + mask);
        }
        string[] empty = new string[0];
        CampaignDifficultyPresetProfileModel low = Make("a", 0m, 0m, 0m, empty);
        CampaignDifficultyPresetProfileModel high = Make(new string('Z', 80), 10m, 10m, 1m, names);
        Check(CampaignDifficultyPresetProfileModel.DeserializeXml(low.SerializeXml()).RaidMultiplier == 0m, "minimum");
        Check(CampaignDifficultyPresetProfileModel.DeserializeXml(high.SerializeXml()).DelegationAutomation == 1m, "maximum");
        Reject(delegate { Make(null, 0, 0, 0, empty); }, "null id");
        foreach (string id in new string[] { "", " a", "a ", "a.b", "a/b", "a\n", new string('a', 81), "\u65e5" })
        { string v = id; Reject(delegate { Make(v, 0, 0, 0, empty); }, "id " + v); }
        Reject(delegate { Make("x", -0.0001m, 0, 0, empty); }, "raid low");
        Reject(delegate { Make("x", 10.0001m, 0, 0, empty); }, "raid high");
        Reject(delegate { Make("x", 0, -0.0001m, 0, empty); }, "dip low");
        Reject(delegate { Make("x", 0, 10.0001m, 0, empty); }, "dip high");
        Reject(delegate { Make("x", 0, 0, -0.0001m, empty); }, "auto low");
        Reject(delegate { Make("x", 0, 0, 1.0001m, empty); }, "auto high");
        Reject(delegate { Make("x", 0, 0, 0, null); }, "null dlcs");
        foreach (string dlc in new string[] { null, "", "Anomaly", "royalty", "Core", "Royalty " })
        { string v = dlc; Reject(delegate { Make("x", 0, 0, 0, new string[] { v }); }, "unsupported " + v); }
        Reject(delegate { Make("x", 0, 0, 0, new string[] { "Royalty", "Royalty" }); }, "duplicate");
        Reject(delegate { CampaignDifficultyPresetProfileModel.DeserializeXml(null); }, "null xml");
        Reject(delegate { CampaignDifficultyPresetProfileModel.DeserializeXml(""); }, "empty xml");
        Reject(delegate { CampaignDifficultyPresetProfileModel.DeserializeXml(new string('x', 16385)); }, "long xml");
        string valid = high.SerializeXml();
        string[] mutations = {
            valid.Replace("version=\"1\"", "version=\"2\""),
            valid.Replace("id=\"", "extra=\"x\" id=\""),
            valid.Replace("raidMultiplier=\"10\"", "raidMultiplier=\"10.0\""),
            valid.Replace("diplomacySensitivity=\"10\"", "diplomacySensitivity=\"1e1\""),
            valid.Replace("delegationAutomation=\"1\"", "delegationAutomation=\"2\""),
            valid.Replace("<Dlc>Biotech</Dlc>", "<Dlc>Anomaly</Dlc>"),
            valid.Replace("<Dlc>Biotech</Dlc>", "<Dlc>Biotech</Dlc><Dlc>Biotech</Dlc>"),
            valid.Replace("<Dlc>Biotech</Dlc>", "<Dlc x=\"1\">Biotech</Dlc>"),
            valid.Replace("<Dlc>Biotech</Dlc>", "<Other>Biotech</Other>"),
            valid.Replace("<Dlc>Biotech</Dlc>", "<Dlc><![CDATA[Biotech]]></Dlc>"),
            valid.Replace("<Dlc>Biotech</Dlc><Dlc>Ideology</Dlc>", "<Dlc>Ideology</Dlc><Dlc>Biotech</Dlc>"),
            valid.Replace("<Dlc>Biotech</Dlc>", " <Dlc>Biotech</Dlc>"),
            valid.Replace("CampaignDifficultyPreset", "OtherPreset")
        };
        for (int i = 0; i < mutations.Length; i++)
        { string changed = Rehash(mutations[i]); Check(changed != valid, "mutation applied " + i); Reject(delegate { CampaignDifficultyPresetProfileModel.DeserializeXml(changed); }, "rehash mutation " + i); }
        Reject(delegate { CampaignDifficultyPresetProfileModel.DeserializeXml(valid.Replace("sha256=\"", "sha256=\"0")); }, "bad digest");
        Reject(delegate { CampaignDifficultyPresetProfileModel.DeserializeXml("<!DOCTYPE CampaignDifficultyPreset [<!ENTITY x SYSTEM 'file:///c:/secret'>]>" + valid); }, "DTD");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
    private static int CountBits(int value)
    { int count = 0; while (value != 0) { count += value & 1; value >>= 1; } return count; }
}
