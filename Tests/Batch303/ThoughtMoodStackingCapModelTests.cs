using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class ThoughtMoodStackingCapModelTests
{
    private static int passed, failed;
    private static void Check(bool value, string label)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject(Action action, string label)
    {
        try { action(); Check(false, label); }
        catch (ArgumentException) { Check(true, label); }
        catch (FormatException) { Check(true, label); }
        catch (System.Xml.XmlException) { Check(true, label); }
        catch (OverflowException) { Check(true, label); }
    }
    private static ThoughtMoodEntry E(string id, string def, string dlc, string kind, int mood, int age, int duration)
    { return new ThoughtMoodEntry(id, def, dlc, kind, mood, age, duration); }
    private static ThoughtMoodStackingCapModel M(int cap, int min, int max, params ThoughtMoodEntry[] entries)
    { return new ThoughtMoodStackingCapModel(cap, min, max, entries); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        string payload = xml.Substring(start, xml.Length - start - "</snapshot>".Length);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder();
        foreach (byte x in hash) b.Append(x.ToString("x2"));
        return "<snapshot digest=\"" + b.ToString() + "\">" + payload + "</snapshot>";
    }
    public static int Main()
    {
        string[] dlcs = { "Core", "Royalty", "Ideology", "Biotech", "Odyssey" };
        string[] kinds = { "Normal", "Festival", "Treaty" };
        foreach (string dlc in dlcs)
            foreach (string kind in kinds)
            {
                ThoughtMoodEntry e = E("id", "def", dlc, kind, 100, 1, 4);
                Check(e.EffectiveMood == (kind == "Normal" ? 100m : 75m), dlc + kind);
                ThoughtMoodStackingCapModel m = M(1, -1000, 1000, e);
                Check(ThoughtMoodStackingCapModel.FromXml(m.ToXml()).ToXml() == m.ToXml(), "roundtrip " + dlc + kind);
            }
        Check(E("i", "d", "Core", "Normal", -1000, int.MaxValue, 1).EffectiveMood == -1000m, "normal no expiry");
        Check(E("i", "d", "Core", "Festival", -1000, 0, 1).EffectiveMood == -1000m, "start");
        Check(E("i", "d", "Core", "Treaty", 1000, 1, 1).EffectiveMood == 0m, "expiry");
        Check(E("i", "d", "Core", "Treaty", 1000, 2, 1).EffectiveMood == 0m, "past expiry");
        Check(E("i", "d", "Core", "Festival", -1, 1, 2).EffectiveMood == -0.5m, "fraction");
        ThoughtMoodEntry a = E("a", "d", "Core", "Normal", -10, 0, 1);
        ThoughtMoodEntry b1 = E("b", "d", "Core", "Normal", 10, 0, 1);
        ThoughtMoodEntry c = E("c", "other", "Core", "Normal", 3, 0, 1);
        Check(M(1, -100, 100, b1, a, c).TotalMood == -7m, "tie and grouping");
        Check(M(2, -100, 100, b1, a, c).TotalMood == 3m, "cap two");
        Check(M(1, -5, 100, a).TotalMood == -5m, "minimum clamp");
        Check(M(1, -100, 5, b1).TotalMood == 5m, "maximum clamp");
        Check(M(1000, -1000000, 1000000).TotalMood == 0m, "empty boundaries");
        ThoughtMoodStackingCapModel model = M(1, -100, 100, b1, a, c);
        Check(model.Entries[0].Id == "a", "sorted");
        Check(model.ToXml() == M(1, -100, 100, c, a, b1).ToXml(), "deterministic");
        try { model.Entries.Add(a); Check(false, "readonly"); } catch (NotSupportedException) { Check(true, "readonly"); }
        Reject(delegate { E(null, "d", "Core", "Normal", 0, 0, 1); }, "null id");
        Reject(delegate { E(" ", "d", "Core", "Normal", 0, 0, 1); }, "blank id");
        Reject(delegate { E("i", " d", "Core", "Normal", 0, 0, 1); }, "untrimmed def");
        Reject(delegate { E("i", null, "Core", "Normal", 0, 0, 1); }, "null def");
        Reject(delegate { E("i", "d", null, "Normal", 0, 0, 1); }, "null dlc");
        Reject(delegate { E("i", "d", "Anomaly", "Normal", 0, 0, 1); }, "Anomaly");
        Reject(delegate { E("i", "d", "Core", "normal", 0, 0, 1); }, "kind");
        Reject(delegate { E("i", "d", "Core", "Normal", -1001, 0, 1); }, "mood low");
        Reject(delegate { E("i", "d", "Core", "Normal", 1001, 0, 1); }, "mood high");
        Reject(delegate { E("i", "d", "Core", "Normal", 0, -1, 1); }, "age");
        Reject(delegate { E("i", "d", "Core", "Normal", 0, 0, 0); }, "duration");
        Reject(delegate { M(0, -1, 1); }, "cap low");
        Reject(delegate { M(1001, -1, 1); }, "cap high");
        Reject(delegate { M(1, -1000001, 1); }, "min low");
        Reject(delegate { M(1, 1, 1); }, "min high");
        Reject(delegate { M(1, -1, -1); }, "max low");
        Reject(delegate { M(1, -1, 1000001); }, "max high");
        Reject(delegate { new ThoughtMoodStackingCapModel(1, -1, 1, null); }, "null source");
        Reject(delegate { M(1, -1, 1, new ThoughtMoodEntry[] { null }); }, "null entry");
        Reject(delegate { M(1, -1, 1, a, a); }, "duplicate id");
        Reject(delegate { ThoughtMoodStackingCapModel.FromXml(null); }, "null xml");
        string xml = M(1, -100, 100, a).ToXml();
        string[] changes = {
            "cap=\"0\"", "min=\"1\"", "max=\"-1\"", "extra=\"x\" cap=\"1\"",
            "id=\"\"", "def=\"\"", "dlc=\"Anomaly\"", "kind=\"Unknown\"", "mood=\"1001\"", "age=\"-1\"", "duration=\"0\"", "mood=\"-010\""
        };
        string[] originals = {
            "cap=\"1\"", "min=\"-100\"", "max=\"100\"", "cap=\"1\"",
            "id=\"a\"", "def=\"d\"", "dlc=\"Core\"", "kind=\"Normal\"", "mood=\"-10\"", "age=\"0\"", "duration=\"1\"", "mood=\"-10\""
        };
        for (int i = 0; i < changes.Length; i++)
        {
            string altered = Rehash(xml.Replace(originals[i], changes[i]));
            Reject(delegate { ThoughtMoodStackingCapModel.FromXml(altered); }, "rehash attribute " + i);
        }
        string[] elements = { xml.Replace("<entry ", "<other "), xml.Replace("</thoughtMood>", "<extra /></thoughtMood>"), xml.Replace(" />", "><child /></entry>") };
        foreach (string element in elements) { string altered = Rehash(element); Reject(delegate { ThoughtMoodStackingCapModel.FromXml(altered); }, "rehash element"); }
        Reject(delegate { ThoughtMoodStackingCapModel.FromXml(xml.Replace("digest=\"", "digest=\"0")); }, "digest");
        Reject(delegate { ThoughtMoodStackingCapModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'test'>]>" + xml); }, "DTD");
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
