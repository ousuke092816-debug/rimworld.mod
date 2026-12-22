using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class Sphere30AchievementsEvaluationModelTests
{
    static int passed, failed;
    static void Check(bool condition, string label) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL " + label); } }
    static void Reject(Action action, string label) { try { action(); Check(false, label); } catch (Exception) { Check(true, label); } }
    static string Rehash(string xml) {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        using (SHA256 sha = SHA256.Create()) {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder b = new StringBuilder();
            foreach (byte x in hash) b.Append(x.ToString("x2"));
            return "<snapshot digest=\"" + b + "\">" + payload + "</snapshot>";
        }
    }
    static Sphere30AchievementsEvaluationModel Observe(int category, int value) {
        int[] v = new int[5];
        if (category == 0 || category == 5) v[1] = value;
        if (category == 1) v[2] = value;
        if (category == 2) v[4] = value;
        if (category == 3) v[3] = value;
        if (category == 4) v[0] = value;
        return Sphere30AchievementsEvaluationModel.Create(new string[0]).Evaluate(v[0], v[1], v[2], v[3], v[4]);
    }
    public static int Main() {
        string[] cats = { "Settlement", "Building", "Culture", "Diplomacy", "Survival", "Inheritance" };
        int[,] limits = { {1,3,5,10,20}, {1,10,25,50,100}, {1,5,10,25,50}, {1,5,10,20,40}, {1,30,60,180,365}, {1,3,5,10,20} };
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> selected = new List<string>();
            for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) selected.Add(packs[i]);
            Sphere30AchievementsEvaluationModel m = Sphere30AchievementsEvaluationModel.Create(selected);
            Check(m.Achievements.Count == 30 && m.Day == 0 && m.Dlcs.Count == selected.Count, "create " + mask);
            int k = 0; for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) Check(m.Dlcs[k++] == packs[i], "DLC order");
            Check(Sphere30AchievementsEvaluationModel.FromXml(m.ToXml()).ToXml() == m.ToXml(), "roundtrip " + mask);
        }
        for (int c = 0; c < 6; c++) for (int n = 0; n < 5; n++) {
            int index = c * 5 + n, threshold = limits[c,n];
            SphereAchievementSnapshot a = Observe(c, threshold - 1).Achievements[index];
            SphereAchievementSnapshot b = Observe(c, threshold).Achievements[index];
            Check(a.Category == cats[c] && a.Level == n + 1 && a.Threshold == threshold && !a.Achieved && a.AchievedDay == -1 && !a.Pinned, "below " + index);
            Check(b.Achieved && b.AchievedDay == (c == 4 ? threshold : 0), "at " + index);
            Check(Observe(c, threshold + 1).Achievements[index].Achieved, "above " + index);
        }
        Sphere30AchievementsEvaluationModel zero = Sphere30AchievementsEvaluationModel.Create(packs);
        Sphere30AchievementsEvaluationModel first = zero.Evaluate(5, 100, 100, 100, 100).SetPinned("Settlement", 1, true);
        Sphere30AchievementsEvaluationModel later = first.Evaluate(6, 0, 0, 0, 0);
        Check(!zero.Achievements[0].Achieved && !zero.Achievements[0].Pinned, "immutable source");
        Check(later.Achievements[0].AchievedDay == 5 && later.Achievements[0].Pinned, "retained");
        Check(!later.SetPinned("Settlement", 1, false).Achievements[0].Pinned && later.Achievements[0].Pinned, "unpin immutable");
        Check(Sphere30AchievementsEvaluationModel.FromXml(later.ToXml()).ToXml() == later.ToXml(), "full roundtrip");
        Reject(delegate { Sphere30AchievementsEvaluationModel.Create(null); }, "null packs");
        Reject(delegate { Sphere30AchievementsEvaluationModel.Create(new string[] { "Anomaly" }); }, "Anomaly");
        Reject(delegate { Sphere30AchievementsEvaluationModel.Create(new string[] { "Royalty", "Royalty" }); }, "duplicate");
        Reject(delegate { Sphere30AchievementsEvaluationModel.Create(new string[] { null }); }, "null pack");
        Reject(delegate { Sphere30AchievementsEvaluationModel.Create(new string[] { "royalty" }); }, "case pack");
        Reject(delegate { first.Evaluate(4, 0, 0, 0, 0); }, "regression");
        Reject(delegate { zero.Evaluate(-1, 0, 0, 0, 0); }, "negative day");
        Reject(delegate { zero.Evaluate(0, -1, 0, 0, 0); }, "negative colonists");
        Reject(delegate { zero.Evaluate(0, 0, -1, 0, 0); }, "negative buildings");
        Reject(delegate { zero.Evaluate(0, 0, 0, -1, 0); }, "negative research");
        Reject(delegate { zero.Evaluate(0, 0, 0, 0, -1); }, "negative items");
        Reject(delegate { zero.SetPinned("Unknown", 1, true); }, "bad category");
        Reject(delegate { zero.SetPinned("Settlement", 0, true); }, "low level");
        Reject(delegate { zero.SetPinned("Settlement", 6, true); }, "high level");
        Reject(delegate { zero.Dlcs.Add("Royalty"); }, "readonly DLC");
        Reject(delegate { zero.Achievements.Clear(); }, "readonly achievements");
        string xml = later.ToXml();
        string[] mutations = { xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("day=\"6\"", "day=\"-1\""), xml.Replace("name=\"Royalty\"", "name=\"Anomaly\""), xml.Replace("category=\"Settlement\"", "category=\"Unknown\""), xml.Replace("level=\"1\"", "level=\"0\""), xml.Replace("pinned=\"true\"", "pinned=\"yes\""), xml.Replace("day=\"5\"", "day=\"7\""), xml.Replace("<sphere30 ", "<sphere30 extra=\"x\" "), xml.Replace("<achievement ", "<achievement extra=\"x\" "), xml.Replace("<dlc ", "<unknown ") };
        for (int i = 0; i < mutations.Length; i++) { string changed = Rehash(mutations[i]); Reject(delegate { Sphere30AchievementsEvaluationModel.FromXml(changed); }, "mutation " + i); }
        Reject(delegate { Sphere30AchievementsEvaluationModel.FromXml(xml.Replace("digest=\"", "digest=\"0")); }, "digest");
        Reject(delegate { Sphere30AchievementsEvaluationModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD");
        Reject(delegate { Sphere30AchievementsEvaluationModel.FromXml(null); }, "null XML");
        Console.WriteLine("passed=" + passed + " failed=" + failed);
        return failed == 0 ? 0 : 1;
    }
}
