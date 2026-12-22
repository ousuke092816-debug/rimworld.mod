using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class CulturalArtisanApprenticeshipModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static CulturalArtisanApprenticeshipEntry E(string culture, string master, string apprentice, int m, int a, int t, int u, int b) { return new CulturalArtisanApprenticeshipEntry(culture, master, apprentice, m, a, t, u, b); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf("<apprenticeship", StringComparison.Ordinal);
        int end = xml.IndexOf("</apprenticeship>", StringComparison.Ordinal) + "</apprenticeship>".Length;
        string payload = xml.Substring(start, end - start);
        StringBuilder digest = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte v in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) digest.Append(v.ToString("x2"));
        return "<snapshot digest=\"" + digest + "\">" + payload + "</snapshot>";
    }
    public static int Main()
    {
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string culture in cultures) Check(E(culture, "m", "a", 60, 20, 30, 50, 15).EffectiveBonusPercent == 15, "culture " + culture);
        CulturalArtisanApprenticeshipEntry capped = E("Forge", "m", "a", 50, 20, 100, 51, 10);
        Check(capped.TransferredSkill == 30 && capped.ResultSkill == 50 && !capped.BonusUnlocked && capped.EffectiveBonusPercent == 0, "cap and locked");
        Check(E("Forge", "m", "a", 10, 20, 100, 20, 0).TransferredSkill == 0, "master below apprentice");
        Check(E("Forge", "m", "a", 0, 0, 0, 1, 100).ResultSkill == 0, "minimums");
        Check(E("Forge", "m", "a", 100, 100, 100, 100, 100).EffectiveBonusPercent == 100, "maximums");
        Check(E("Forge", "m", "a", 100, 0, 100, 100, 100).ResultSkill == 100, "full transfer");
        Reject(delegate { E("Unknown", "m", "a", 1, 1, 1, 1, 1); }, "culture invalid");
        Reject(delegate { E(null, "m", "a", 1, 1, 1, 1, 1); }, "culture null");
        foreach (string id in new string[] { null, "", " m", "m ", "x\u0001" }) { string x = id; Reject(delegate { E("Forge", x, "a", 1, 1, 1, 1, 1); }, "invalid master"); Reject(delegate { E("Forge", "m", x, 1, 1, 1, 1, 1); }, "invalid apprentice"); }
        Reject(delegate { E("Forge", "a", "a", 1, 1, 1, 1, 1); }, "same id");
        for (int field = 0; field < 5; field++) for (int side = 0; side < 2; side++) { int f = field; int v = side == 0 ? (field == 3 ? 0 : -1) : 101; Reject(delegate { int[] n = { 1, 1, 1, 1, 1 }; n[f] = v; E("Forge", "m", "a", n[0], n[1], n[2], n[3], n[4]); }, "range " + field + "/" + side); }
        CulturalArtisanApprenticeshipEntry entry = E("Forge", "m&1", "a<1", 70, 20, 30, 50, 25);
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(packs[i]);
            CulturalArtisanApprenticeshipModel model = new CulturalArtisanApprenticeshipModel(dlcs, new CulturalArtisanApprenticeshipEntry[] { entry });
            string xml = model.ToXml(); CulturalArtisanApprenticeshipModel copy = CulturalArtisanApprenticeshipModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest() == model.Digest(), "round trip " + mask);
            Check(copy.Dlcs.Count == dlcs.Count && copy.Entries.Count == 1 && copy.Entries[0].MasterId == "m&1" && copy.Entries[0].ApprenticeId == "a<1" && copy.Entries[0].ResultSkill == 50, "fields " + mask);
        }
        Reject(delegate { new CulturalArtisanApprenticeshipModel(null, new CulturalArtisanApprenticeshipEntry[0]); }, "null dlcs");
        Reject(delegate { new CulturalArtisanApprenticeshipModel(packs, null); }, "null entries");
        Reject(delegate { new CulturalArtisanApprenticeshipModel(new string[] { "Anomaly" }, new CulturalArtisanApprenticeshipEntry[0]); }, "unsupported dlc");
        Reject(delegate { new CulturalArtisanApprenticeshipModel(new string[] { "Royalty", "Royalty" }, new CulturalArtisanApprenticeshipEntry[0]); }, "duplicate dlc");
        Reject(delegate { new CulturalArtisanApprenticeshipModel(packs, new CulturalArtisanApprenticeshipEntry[] { null }); }, "null entry");
        Reject(delegate { new CulturalArtisanApprenticeshipModel(packs, new CulturalArtisanApprenticeshipEntry[] { entry, entry }); }, "duplicate apprentice");
        string valid = new CulturalArtisanApprenticeshipModel(packs, new CulturalArtisanApprenticeshipEntry[] { entry }).ToXml();
        string[] mutations = { valid.Replace("version=\"1\"", "version=\"2\""), valid.Replace("<dlcs>", "<dlcs extra=\"x\">"), valid.Replace("<entries>", "<entries><extra />"), valid.Replace("culture=\"Forge\"", "culture=\"Unknown\""), valid.Replace("name=\"Biotech\"", "name=\"Anomaly\""), valid.Replace("training=\"30\"", "training=\"101\""), valid.Replace("<entry ", "<entry extra=\"x\" "), valid.Replace("<dlcs>", "<dlcs><dlc name=\"Biotech\" />") };
        foreach (string mutation in mutations) { string x = Rehash(mutation); Reject(delegate { CulturalArtisanApprenticeshipModel.FromXml(x); }, "rehashed mutation"); }
        Reject(delegate { CulturalArtisanApprenticeshipModel.FromXml(valid.Replace("digest=\"", "digest=\"0")); }, "digest corruption");
        Reject(delegate { CulturalArtisanApprenticeshipModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Reject(delegate { CulturalArtisanApprenticeshipModel.FromXml(null); }, "null xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
