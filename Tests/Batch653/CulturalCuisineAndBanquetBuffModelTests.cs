using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Inheritance.Colony;

internal static class CulturalCuisineAndBanquetBuffModelTests
{
    private static int passed, failed;
    private static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    private static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (ArgumentException) { Check(true, name); } catch (FormatException) { Check(true, name); } catch (System.Xml.XmlException) { Check(true, name); } }
    private static CulturalCuisineEntry Entry(int culture, int required, int primary, int substitute, int freshness, int resistance)
    { return new CulturalCuisineEntry((CuisineCulture)culture, "dish" + culture, "grain", "root", required, primary, substitute, freshness, resistance); }
    private static CulturalCuisineEntry[] Entries(int freshness)
    { CulturalCuisineEntry[] a = new CulturalCuisineEntry[6]; for (int i = 0; i < 6; i++) a[i] = Entry(i, 100, 100, 0, freshness, 0); return a; }
    private static CulturalCuisineAndBanquetBuffModel Model(string[] dlc, int freshness)
    { return new CulturalCuisineAndBanquetBuffModel("region & home", dlc, Entries(freshness)); }
    private static string Rehash(string xml)
    {
        string unsigned = Regex.Replace(xml, " sha256=\"[0-9a-f]{64}\"", "");
        string digest; using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(unsigned)); StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2")); digest = b.ToString(); }
        return Regex.Replace(xml, "sha256=\"[0-9a-f]{64}\"", "sha256=\"" + digest + "\"");
    }
    public static int Main()
    {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>(); for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) selected.Add(names[i]);
            CulturalCuisineAndBanquetBuffModel m = Model(selected.ToArray(), 100); string xml = m.ToXml(); CulturalCuisineAndBanquetBuffModel copy = CulturalCuisineAndBanquetBuffModel.FromXml(xml);
            Check(copy.ToXml() == xml, "xml round trip " + mask); Check(copy.ComputeDigest() == m.ComputeDigest(), "digest " + mask);
            Check(copy.Region == m.Region && copy.Dlc.Count == selected.Count && copy.BanquetScore == 100 && copy.BanquetTier == BanquetMoodTier.Excellent, "model " + mask);
            int k = 0; for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) Check(copy.Dlc[k++] == names[i], "dlc order");
            for (int i = 0; i < 6; i++) { CulturalCuisineEntry a = m.GetCuisine((CuisineCulture)i), b = copy.Entries[i]; Check(a.Culture == b.Culture && a.Dish == b.Dish && a.PrimaryIngredient == b.PrimaryIngredient && a.SubstituteIngredient == b.SubstituteIngredient && a.RequiredPortions == b.RequiredPortions && a.PrimaryPortions == b.PrimaryPortions && a.SubstitutePortions == b.SubstitutePortions && a.Freshness == b.Freshness && a.SpoilageResistance == b.SpoilageResistance, "all fields"); }
        }
        int[] scores = { 0, 24, 25, 49, 50, 79, 80, 100 }; BanquetMoodTier[] tiers = { BanquetMoodTier.None, BanquetMoodTier.None, BanquetMoodTier.Modest, BanquetMoodTier.Modest, BanquetMoodTier.Good, BanquetMoodTier.Good, BanquetMoodTier.Excellent, BanquetMoodTier.Excellent };
        for (int i = 0; i < scores.Length; i++) { CulturalCuisineAndBanquetBuffModel m = Model(new string[0], scores[i]); Check(m.BanquetScore == scores[i] && m.BanquetTier == tiers[i], "tier " + scores[i]); Check(m.Entries[0].MoodTier == tiers[i], "entry tier " + scores[i]); }
        CulturalCuisineEntry e = Entry(0, 10, 6, 9, 50, 50); Check(e.PrimaryUsed == 6 && e.SubstituteUsed == 4 && e.EffectiveFreshness == 75 && e.MoodScore == 69, "mixed calculation");
        e = Entry(0, 1000000, 1000000, 1000000, 100, 100); Check(e.PrimaryUsed == 1000000 && e.SubstituteUsed == 0 && e.MoodScore == 100, "maximum");
        e = Entry(0, 1, 0, 1, 0, 100); Check(e.EffectiveFreshness == 100 && e.MoodScore == 80, "substitute and recovery");
        e = Entry(0, 1, 0, 0, 0, 0); Check(e.MoodScore == 0, "empty");
        Reject(delegate { Entry(-1, 1, 0, 0, 0, 0); }, "culture low"); Reject(delegate { Entry(6, 1, 0, 0, 0, 0); }, "culture high");
        int[] invalid = { -1, 1000001 }; foreach (int n in invalid) { int x = n; Reject(delegate { Entry(0, 1, x, 0, 0, 0); }, "primary range"); Reject(delegate { Entry(0, 1, 0, x, 0, 0); }, "substitute range"); }
        foreach (int n in new int[] { 0, 1000001 }) { int x = n; Reject(delegate { Entry(0, x, 0, 0, 0, 0); }, "required range"); }
        foreach (int n in new int[] { -1, 101 }) { int x = n; Reject(delegate { Entry(0, 1, 0, 0, x, 0); }, "freshness range"); Reject(delegate { Entry(0, 1, 0, 0, 0, x); }, "resistance range"); }
        foreach (string s in new string[] { null, "", " ", " x", "x ", "x\u0001" }) { string x = s; Reject(delegate { new CulturalCuisineEntry(CuisineCulture.Forge, x, "a", "b", 1, 0, 0, 0, 0); }, "dish text"); Reject(delegate { new CulturalCuisineEntry(CuisineCulture.Forge, "d", x, "b", 1, 0, 0, 0, 0); }, "primary text"); Reject(delegate { new CulturalCuisineEntry(CuisineCulture.Forge, "d", "a", x, 1, 0, 0, 0, 0); }, "substitute text"); }
        Reject(delegate { new CulturalCuisineEntry(CuisineCulture.Forge, "d", "a", "a", 1, 0, 0, 0, 0); }, "same ingredients");
        Reject(delegate { Model(new string[] { "Anomaly" }, 100); }, "excluded dlc"); Reject(delegate { Model(new string[] { "royalty" }, 100); }, "unknown dlc"); Reject(delegate { Model(new string[] { null }, 100); }, "null dlc item"); Reject(delegate { Model(new string[] { "Royalty", "Royalty" }, 100); }, "duplicate dlc");
        Reject(delegate { new CulturalCuisineAndBanquetBuffModel(null, names, Entries(100)); }, "null region"); Reject(delegate { new CulturalCuisineAndBanquetBuffModel("x", null, Entries(100)); }, "null dlcs"); Reject(delegate { new CulturalCuisineAndBanquetBuffModel("x", names, null); }, "null entries");
        Reject(delegate { new CulturalCuisineAndBanquetBuffModel("x", names, new CulturalCuisineEntry[0]); }, "missing entries");
        CulturalCuisineEntry[] dup = Entries(100); dup[1] = dup[0]; Reject(delegate { new CulturalCuisineAndBanquetBuffModel("x", names, dup); }, "duplicate culture");
        CulturalCuisineEntry[] nullEntry = Entries(100); nullEntry[1] = null; Reject(delegate { new CulturalCuisineAndBanquetBuffModel("x", names, nullEntry); }, "null entry");
        CulturalCuisineEntry[] duplicateDish = Entries(100); duplicateDish[1] = new CulturalCuisineEntry(CuisineCulture.Irontree, "dish0", "a", "b", 1, 0, 0, 0, 0); Reject(delegate { new CulturalCuisineAndBanquetBuffModel("x", names, duplicateDish); }, "duplicate dish");
        CulturalCuisineAndBanquetBuffModel original = Model(names, 100); Reject(delegate { original.GetCuisine((CuisineCulture)6); }, "lookup invalid");
        string valid = original.ToXml(); Reject(delegate { CulturalCuisineAndBanquetBuffModel.FromXml(null); }, "null xml");
        Reject(delegate { CulturalCuisineAndBanquetBuffModel.FromXml(valid.Replace("dish0", "dishX")); }, "tamper");
        Reject(delegate { CulturalCuisineAndBanquetBuffModel.FromXml(Rehash(valid.Replace("required=\"100\"", "required=\"0100\""))); }, "rehashed invalid integer");
        Reject(delegate { CulturalCuisineAndBanquetBuffModel.FromXml(Rehash(valid.Replace("version=\"1\"", "version=\"1\" extra=\"x\""))); }, "rehashed unknown attribute");
        Reject(delegate { CulturalCuisineAndBanquetBuffModel.FromXml(Rehash(valid.Replace("Royalty", "Anomaly"))); }, "rehashed excluded dlc");
        Reject(delegate { CulturalCuisineAndBanquetBuffModel.FromXml("<!DOCTYPE cuisines [<!ENTITY x 'test'>]>" + valid); }, "dtd");
        string changed = Rehash(valid.Replace("dish0", "dishX")); Check(CulturalCuisineAndBanquetBuffModel.FromXml(changed).Entries[0].Dish == "dishX", "digest is not authentication");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
