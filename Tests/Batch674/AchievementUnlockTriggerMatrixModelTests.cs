using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class AchievementUnlockTriggerMatrixModelTests
{
    private static int passed, failed;
    private static readonly string[] Names = { "Settlement", "Building", "Culture", "Diplomacy", "Survival", "Inheritance" };
    private static readonly int[,] Limits = { { 1, 3, 5, 10, 20 }, { 1, 10, 25, 50, 100 }, { 1, 5, 10, 25, 50 }, { 1, 5, 10, 20, 40 }, { 1, 30, 60, 180, 365 }, { 1, 3, 5, 10, 20 } };
    private static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    private static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (ArgumentException) { Check(true, name); } catch (FormatException) { Check(true, name); } catch (System.Xml.XmlException) { Check(true, name); } }
    private static AchievementUnlockTriggerMatrixModel Empty() { return AchievementUnlockTriggerMatrixModel.Create(new string[0]); }
    private static AchievementUnlockTriggerMatrixModel At(int category, int value)
    {
        return Empty().Evaluate(category == 4 ? value : 0, category == 0 || category == 5 ? value : 0, category == 1 ? value : 0, category == 3 ? value : 0, category == 2 ? value : 0);
    }
    private static string Redigest(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        string payload = xml.Substring(start, xml.Length - start - "</snapshot>".Length);
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder b = new StringBuilder();
            foreach (byte x in hash) b.Append(x.ToString("x2"));
            return "<snapshot digest=\"" + b.ToString() + "\">" + payload + "</snapshot>";
        }
    }
    private static void Main()
    {
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> input = new List<string>();
            for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) input.Add(packs[i]);
            AchievementUnlockTriggerMatrixModel m = AchievementUnlockTriggerMatrixModel.Create(input);
            int j = 0;
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) { Check(m.Dlcs[j] == packs[i], "pack order"); j++; }
            Check(m.Dlcs.Count == j && m.Day == 0, "pack subset");
            Check(AchievementUnlockTriggerMatrixModel.FromXml(m.ToXml()).ToXml() == m.ToXml(), "subset roundtrip");
        }
        AchievementUnlockTriggerMatrixModel initial = Empty();
        Check(initial.Achievements.Count == 30, "count");
        for (int c = 0; c < 6; c++) for (int l = 0; l < 5; l++)
        {
            int index = c * 5 + l, threshold = Limits[c, l];
            AchievementTriggerSnapshot a = initial.Achievements[index];
            Check(a.Category == Names[c] && a.Level == l + 1 && a.Threshold == threshold && a.Prerequisite == (l == 0 ? -1 : index - 1) && a.UnlockedDay == -1 && !a.Unlocked, "initial fields " + index);
            AchievementUnlockTriggerMatrixModel below = At(c, threshold - 1), exact = At(c, threshold);
            Check(!below.Achievements[index].Unlocked, "below " + index);
            Check(exact.Achievements[index].Unlocked && exact.Achievements[index].UnlockedDay == (c == 4 ? threshold : 0), "exact " + index);
            Check(At(c, threshold + 1).Achievements[index].Unlocked, "above " + index);
        }
        AchievementUnlockTriggerMatrixModel state = AchievementUnlockTriggerMatrixModel.Create(packs).Evaluate(10, 3, 25, 5, 10).Evaluate(365, 20, 100, 40, 50);
        AchievementUnlockTriggerMatrixModel restored = AchievementUnlockTriggerMatrixModel.FromXml(state.ToXml());
        Check(restored.ToXml() == state.ToXml() && restored.Digest() == state.Digest() && restored.Day == state.Day, "roundtrip xml and digest");
        for (int i = 0; i < 30; i++)
        {
            AchievementTriggerSnapshot a = state.Achievements[i], b = restored.Achievements[i];
            Check(a.Category == b.Category && a.Level == b.Level && a.Threshold == b.Threshold && a.Prerequisite == b.Prerequisite && a.UnlockedDay == b.UnlockedDay && a.Unlocked == b.Unlocked, "roundtrip field " + i);
            Check(b.Unlocked, "all unlocked " + i);
        }
        Check(state.Evaluate(365, 0, 0, 0, 0).ToXml() == state.ToXml(), "replay preserves state");
        Check(initial.Day == 0 && !initial.Achievements[0].Unlocked, "immutable original");
        Check(Empty().Evaluate(Int32.MaxValue, Int32.MaxValue, Int32.MaxValue, Int32.MaxValue, Int32.MaxValue).Achievements[29].Unlocked, "max integers");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.Create(null); }, "null packs");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.Create(new string[] { null }); }, "null pack");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.Create(new string[] { "" }); }, "empty pack");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.Create(new string[] { "Anomaly" }); }, "excluded pack");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.Create(new string[] { "royalty" }); }, "case pack");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.Create(new string[] { "Royalty", "Royalty" }); }, "duplicate pack");
        Reject(delegate { initial.Evaluate(-1, 0, 0, 0, 0); }, "negative day");
        Reject(delegate { state.Evaluate(364, 0, 0, 0, 0); }, "backwards day");
        Reject(delegate { initial.Evaluate(0, -1, 0, 0, 0); }, "negative colonists");
        Reject(delegate { initial.Evaluate(0, 0, -1, 0, 0); }, "negative buildings");
        Reject(delegate { initial.Evaluate(0, 0, 0, -1, 0); }, "negative research");
        Reject(delegate { initial.Evaluate(0, 0, 0, 0, -1); }, "negative items");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.FromXml(null); }, "null xml");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.FromXml(""); }, "empty xml");
        string xml = state.ToXml();
        Reject(delegate { AchievementUnlockTriggerMatrixModel.FromXml(xml.Replace("day=\"365\"", "day=\"364\"")); }, "tampered digest");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.FromXml(Redigest(xml.Replace("category=\"Settlement\"", "category=\"Invalid\""))); }, "redigest category");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.FromXml(Redigest(xml.Replace("version=\"1\"", "version=\"2\""))); }, "redigest version");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.FromXml(Redigest(xml.Replace("name=\"Royalty\"", "name=\"Anomaly\""))); }, "redigest excluded pack");
        string blank = initial.ToXml();
        Reject(delegate { AchievementUnlockTriggerMatrixModel.FromXml(Redigest(blank.Replace("category=\"Settlement\" level=\"2\" day=\"-1\"", "category=\"Settlement\" level=\"2\" day=\"0\""))); }, "redigest prerequisite");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.FromXml(Redigest(blank.Replace("category=\"Survival\" level=\"1\" day=\"-1\"", "category=\"Survival\" level=\"1\" day=\"0\""))); }, "redigest survival");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'injected'>]>" + xml); }, "DTD");
        Reject(delegate { AchievementUnlockTriggerMatrixModel.FromXml(xml + " "); }, "noncanonical");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        Environment.ExitCode = failed == 0 ? 0 : 1;
    }
}
