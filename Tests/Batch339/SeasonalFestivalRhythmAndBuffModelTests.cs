using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Inheritance.Colony;

public static class SeasonalFestivalRhythmAndBuffModelTests
{
    static int passed, failed;
    static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static List<SeasonalFestivalEntry> Grid() {
        List<SeasonalFestivalEntry> result = new List<SeasonalFestivalEntry>();
        for (int c = 5; c >= 0; c--) for (int s = 3; s >= 0; s--) result.Add(new SeasonalFestivalEntry((FestivalCulture)c, (FestivalSeason)s, (c * 4 + s) % 15, (c * 17 + s * 7) % 101));
        return result;
    }
    static string Rehash(string xml) {
        string unsigned = Regex.Replace(xml, " sha256=\"[0-9a-f]{64}\"", "", RegexOptions.None);
        byte[] bytes; using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(unsigned));
        StringBuilder h = new StringBuilder(); foreach (byte b in bytes) h.Append(b.ToString("x2"));
        return Regex.Replace(xml, "sha256=\"[0-9a-f]{64}\"", "sha256=\"" + h.ToString() + "\"", RegexOptions.None);
    }
    public static int Main() {
        int[] scores = { 0, 24, 25, 49, 50, 79, 80, 100 };
        FestivalResultTier[] tiers = { FestivalResultTier.Cancelled, FestivalResultTier.Cancelled, FestivalResultTier.Modest, FestivalResultTier.Modest, FestivalResultTier.Successful, FestivalResultTier.Successful, FestivalResultTier.Outstanding, FestivalResultTier.Outstanding };
        int[] buffs = { 0, 0, 10, 10, 20, 20, 30, 30 };
        for (int i = 0; i < scores.Length; i++) { SeasonalFestivalEntry e = new SeasonalFestivalEntry(FestivalCulture.Starmound, FestivalSeason.Spring, i % 2 == 0 ? 0 : 14, scores[i]); Check(e.Result == tiers[i], "tier " + scores[i]); Check(e.RegionalBuff == buffs[i], "buff " + scores[i]); }
        Reject(delegate { new SeasonalFestivalEntry((FestivalCulture)(-1), FestivalSeason.Spring, 0, 0); }, "culture low");
        Reject(delegate { new SeasonalFestivalEntry((FestivalCulture)6, FestivalSeason.Spring, 0, 0); }, "culture high");
        Reject(delegate { new SeasonalFestivalEntry(FestivalCulture.Forge, (FestivalSeason)4, 0, 0); }, "season high");
        Reject(delegate { new SeasonalFestivalEntry(FestivalCulture.Forge, (FestivalSeason)(-1), 0, 0); }, "season low");
        Reject(delegate { new SeasonalFestivalEntry(FestivalCulture.Forge, FestivalSeason.Spring, -1, 0); }, "day low");
        Reject(delegate { new SeasonalFestivalEntry(FestivalCulture.Forge, FestivalSeason.Spring, 15, 0); }, "day high");
        Reject(delegate { new SeasonalFestivalEntry(FestivalCulture.Forge, FestivalSeason.Spring, 0, -1); }, "score low");
        Reject(delegate { new SeasonalFestivalEntry(FestivalCulture.Forge, FestivalSeason.Spring, 0, 101); }, "score high");
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> active = new List<string>(); for (int n = 3; n >= 0; n--) if ((mask & (1 << n)) != 0) active.Add(names[n]);
            SeasonalFestivalRhythmAndBuffModel m = new SeasonalFestivalRhythmAndBuffModel("R & <zone>", active, Grid());
            string xml = m.ToXml(); SeasonalFestivalRhythmAndBuffModel copy = SeasonalFestivalRhythmAndBuffModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest == m.Digest && copy.Region == m.Region, "roundtrip " + mask);
            int index = 0; for (int n = 0; n < 4; n++) if ((mask & (1 << n)) != 0) { Check(copy.Dlc[index] == names[n], "dlc order"); index++; }
            for (int c = 0; c < 6; c++) for (int s = 0; s < 4; s++) { SeasonalFestivalEntry e = copy.GetFestival((FestivalCulture)c, (FestivalSeason)s); Check(e.Culture == (FestivalCulture)c && e.Season == (FestivalSeason)s && e.Day == (c * 4 + s) % 15 && e.Readiness == (c * 17 + s * 7) % 101 && copy.Entries[c * 4 + s] == e, "entry fields"); }
        }
        Reject(delegate { new SeasonalFestivalRhythmAndBuffModel(null, names, Grid()); }, "null region");
        Reject(delegate { new SeasonalFestivalRhythmAndBuffModel(" ", names, Grid()); }, "blank region");
        Reject(delegate { new SeasonalFestivalRhythmAndBuffModel(" x", names, Grid()); }, "region whitespace");
        Reject(delegate { new SeasonalFestivalRhythmAndBuffModel("x\u0001", names, Grid()); }, "region xml char");
        Reject(delegate { new SeasonalFestivalRhythmAndBuffModel("x", null, Grid()); }, "null dlc");
        Reject(delegate { new SeasonalFestivalRhythmAndBuffModel("x", names, null); }, "null entries");
        Reject(delegate { new SeasonalFestivalRhythmAndBuffModel("x", new string[] { "Anomaly" }, Grid()); }, "excluded dlc");
        Reject(delegate { new SeasonalFestivalRhythmAndBuffModel("x", new string[] { "royalty" }, Grid()); }, "dlc case");
        Reject(delegate { new SeasonalFestivalRhythmAndBuffModel("x", new string[] { null }, Grid()); }, "null dlc item");
        Reject(delegate { new SeasonalFestivalRhythmAndBuffModel("x", new string[] { "Royalty", "Royalty" }, Grid()); }, "duplicate dlc");
        Reject(delegate { List<SeasonalFestivalEntry> g = Grid(); g.RemoveAt(0); new SeasonalFestivalRhythmAndBuffModel("x", names, g); }, "missing entry");
        Reject(delegate { List<SeasonalFestivalEntry> g = Grid(); g.Add(g[0]); new SeasonalFestivalRhythmAndBuffModel("x", names, g); }, "duplicate entry");
        Reject(delegate { List<SeasonalFestivalEntry> g = Grid(); g.Add(null); new SeasonalFestivalRhythmAndBuffModel("x", names, g); }, "null entry");
        SeasonalFestivalRhythmAndBuffModel model = new SeasonalFestivalRhythmAndBuffModel("x", names, Grid());
        Reject(delegate { model.GetFestival((FestivalCulture)6, FestivalSeason.Spring); }, "lookup culture");
        Reject(delegate { model.GetFestival(FestivalCulture.Forge, (FestivalSeason)4); }, "lookup season");
        Reject(delegate { ((IList<string>)model.Dlc).Add("Royalty"); }, "readonly dlc");
        Reject(delegate { ((IList<SeasonalFestivalEntry>)model.Entries).Clear(); }, "readonly entries");
        Reject(delegate { SeasonalFestivalRhythmAndBuffModel.FromXml(null); }, "null xml");
        Reject(delegate { SeasonalFestivalRhythmAndBuffModel.FromXml(" "); }, "empty xml");
        string valid = model.ToXml();
        string[] mutations = { valid.Replace("version=\"1\"", "version=\"2\""), valid.Replace("<festivals ", "<festivals extra=\"1\" "), valid.Replace("<dlc>", "<dlc extra=\"1\">"), valid.Replace("<item name=\"Royalty\"", "<item extra=\"1\" name=\"Royalty\""), valid.Replace("<festival culture=", "<festival extra=\"1\" culture="), valid.Replace("</dlc>", "<unknown /></dlc>"), valid.Replace("</festivals>", "<unknown /></festivals>"), valid.Replace("name=\"Royalty\"", "name=\"Anomaly\""), valid.Replace("culture=\"Starmound\"", "culture=\"Unknown\""), valid.Replace("day=\"0\"", "day=\"15\""), valid.Replace("readiness=\"0\"", "readiness=\"101\"") };
        for (int i = 0; i < mutations.Length; i++) { string changed = Rehash(mutations[i]); Check(changed != valid, "mutation made " + i); Reject(delegate { SeasonalFestivalRhythmAndBuffModel.FromXml(changed); }, "rehashed mutation " + i); }
        Reject(delegate { SeasonalFestivalRhythmAndBuffModel.FromXml(valid.Replace("region=\"x\"", "region=\"y\"")); }, "digest mismatch");
        Reject(delegate { SeasonalFestivalRhythmAndBuffModel.FromXml("<!DOCTYPE festivals [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Console.WriteLine("passed=" + passed + " failed=" + failed); return failed == 0 ? 0 : 1;
    }
}

