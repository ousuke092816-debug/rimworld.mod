using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

internal static class Tests
{
    private static int passed, failed;
    private static void Check(bool value, string label)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject<T>(Action action, string label) where T : Exception
    {
        try { action(); Check(false, label); }
        catch (T) { Check(true, label); }
        catch (Exception e) { Check(false, label + " (" + e.GetType().Name + ")"); }
    }
    private static ColonistMemorialAndLegacyScoreModel Make(string name, int years, int percent, IEnumerable<MemorialAchievement> a, IEnumerable<string> d)
    {
        return new ColonistMemorialAndLegacyScoreModel(name, years, percent, a, d);
    }
    private static string Rehash(string payload)
    {
        using (SHA256 hash = SHA256.Create())
        {
            byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder hex = new StringBuilder();
            foreach (byte b in bytes) hex.Append(b.ToString("x2"));
            return "<memorialRecord digest=\"" + hex + "\">" + payload + "</memorialRecord>";
        }
    }
    private static int Main()
    {
        MemorialAchievement[] entries = { new MemorialAchievement("z", "End & <end>", 101), new MemorialAchievement("a", "First", 100000) };
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        ColonistMemorialAndLegacyScoreModel model = Make("A & B", 10, 33, entries, all);
        Check(model.ColonistName == "A & B", "name");
        Check(model.YearsOfService == 10, "years");
        Check(model.InheritancePercent == 33, "percent");
        Check(model.LifetimeScore == 100101, "sum");
        Check(model.InheritedPrestige == 33033, "floor");
        Check(model.Epitaph == "A & B \u2014 10 years of service; 100101 legacy points.", "epitaph");
        Check(model.Achievements[0].Id == "a" && model.Achievements[1].Id == "z", "achievement ordering");
        Check(model.Dlcs[0] == "Biotech" && model.Dlcs[3] == "Royalty", "dlc ordering");
        Check(model.Digest.Length == 64, "digest length");
        Reject<NotSupportedException>(delegate { ((IList<string>)model.Dlcs).Add("Royalty"); }, "dlcs readonly");
        Reject<NotSupportedException>(delegate { ((IList<MemorialAchievement>)model.Achievements).Clear(); }, "achievements readonly");
        entries[0] = new MemorialAchievement("other", "other", 0);
        all[0] = "other";
        Check(model.Achievements[1].Id == "z" && model.Dlcs[3] == "Royalty", "input copied");
        string xml = model.ToXml();
        ColonistMemorialAndLegacyScoreModel copy = ColonistMemorialAndLegacyScoreModel.FromXml(xml);
        Check(copy.ToXml() == xml, "xml exact roundtrip");
        Check(copy.Digest == model.Digest && copy.Epitaph == model.Epitaph, "derived roundtrip");
        Check(copy.ColonistName == model.ColonistName && copy.YearsOfService == model.YearsOfService && copy.InheritancePercent == model.InheritancePercent, "fields roundtrip");
        for (int i = 0; i < model.Achievements.Count; i++)
            Check(copy.Achievements[i].Id == model.Achievements[i].Id && copy.Achievements[i].Description == model.Achievements[i].Description && copy.Achievements[i].Points == model.Achievements[i].Points, "achievement roundtrip");
        for (int i = 0; i < model.Dlcs.Count; i++) Check(copy.Dlcs[i] == model.Dlcs[i], "dlc roundtrip");
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) dlcs.Add(names[j]);
            ColonistMemorialAndLegacyScoreModel m = Make("X", 0, 0, new MemorialAchievement[0], dlcs);
            Check(m.Dlcs.Count == dlcs.Count && m.LifetimeScore == 0 && m.InheritedPrestige == 0, "combination " + mask);
            Check(ColonistMemorialAndLegacyScoreModel.FromXml(m.ToXml()).ToXml() == m.ToXml(), "combination xml " + mask);
        }
        MemorialAchievement max = new MemorialAchievement(new string('x', 1024), new string('y', 1024), 100000);
        Check(max.Points == 100000 && max.Id.Length == 1024 && max.Description.Length == 1024, "achievement upper bounds");
        Check(new MemorialAchievement("x", "y", 0).Points == 0, "achievement zero");
        ColonistMemorialAndLegacyScoreModel upper = Make(new string('n', 1024), 10000, 100, new MemorialAchievement[] { max }, names);
        Check(upper.InheritedPrestige == 100000 && upper.YearsOfService == 10000, "upper bounds");
        Check(ColonistMemorialAndLegacyScoreModel.FromXml(upper.ToXml()).ToXml() == upper.ToXml(), "upper roundtrip");
        List<MemorialAchievement> many = new List<MemorialAchievement>();
        for (int i = 0; i < 10000; i++) many.Add(new MemorialAchievement(i.ToString(), "x", 100000));
        Check(Make("X", 0, 100, many, names).LifetimeScore == 1000000000L, "maximum entries");
        many.Add(new MemorialAchievement("extra", "x", 0));
        Reject<ArgumentException>(delegate { Make("X", 0, 0, many, names); }, "too many entries");
        Reject<ArgumentOutOfRangeException>(delegate { new MemorialAchievement("x", "y", -1); }, "negative points");
        Reject<ArgumentOutOfRangeException>(delegate { new MemorialAchievement("x", "y", 100001); }, "excess points");
        Reject<ArgumentNullException>(delegate { new MemorialAchievement(null, "y", 0); }, "null id");
        Reject<ArgumentNullException>(delegate { new MemorialAchievement("x", null, 0); }, "null description");
        string[] invalid = { "", " ", " x", "x ", new string('x', 1025), "x\u0001" };
        foreach (string text in invalid)
        {
            string value = text;
            Reject<ArgumentException>(delegate { new MemorialAchievement(value, "y", 0); }, "invalid id");
            Reject<ArgumentException>(delegate { new MemorialAchievement("x", value, 0); }, "invalid description");
            Reject<ArgumentException>(delegate { Make(value, 0, 0, new MemorialAchievement[0], names); }, "invalid name");
        }
        Reject<ArgumentNullException>(delegate { Make(null, 0, 0, new MemorialAchievement[0], names); }, "null name");
        Reject<ArgumentOutOfRangeException>(delegate { Make("x", -1, 0, new MemorialAchievement[0], names); }, "negative years");
        Reject<ArgumentOutOfRangeException>(delegate { Make("x", 10001, 0, new MemorialAchievement[0], names); }, "excess years");
        Reject<ArgumentOutOfRangeException>(delegate { Make("x", 0, -1, new MemorialAchievement[0], names); }, "negative percent");
        Reject<ArgumentOutOfRangeException>(delegate { Make("x", 0, 101, new MemorialAchievement[0], names); }, "excess percent");
        Reject<ArgumentNullException>(delegate { Make("x", 0, 0, null, names); }, "null entries");
        Reject<ArgumentNullException>(delegate { Make("x", 0, 0, new MemorialAchievement[0], null); }, "null dlcs");
        Reject<ArgumentException>(delegate { Make("x", 0, 0, new MemorialAchievement[] { null }, names); }, "null entry");
        Reject<ArgumentException>(delegate { Make("x", 0, 0, new MemorialAchievement[] { max, max }, names); }, "duplicate id");
        Reject<ArgumentException>(delegate { Make("x", 0, 0, new MemorialAchievement[0], new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject<ArgumentException>(delegate { Make("x", 0, 0, new MemorialAchievement[0], new string[] { "Anomaly" }); }, "unsupported dlc");
        Reject<ArgumentException>(delegate { Make("x", 0, 0, new MemorialAchievement[0], new string[] { "royalty" }); }, "case sensitive dlc");
        Reject<ArgumentNullException>(delegate { Make("x", 0, 0, new MemorialAchievement[0], new string[] { null }); }, "null dlc");
        Reject<ArgumentNullException>(delegate { ColonistMemorialAndLegacyScoreModel.FromXml(null); }, "null xml");
        Reject<FormatException>(delegate { ColonistMemorialAndLegacyScoreModel.FromXml(xml.Replace("years=\"10\"", "years=\"11\"")); }, "tampered data");
        Reject<FormatException>(delegate { ColonistMemorialAndLegacyScoreModel.FromXml(xml.Replace(model.Digest, new string('0', 64))); }, "tampered digest");
        string payload = "<memorial version=\"1\" name=\"X\" years=\"01\" inheritancePercent=\"0\"><dlcs /><achievements /></memorial>";
        Reject<FormatException>(delegate { ColonistMemorialAndLegacyScoreModel.FromXml(Rehash(payload)); }, "rehashed invalid integer");
        Reject<ArgumentException>(delegate { ColonistMemorialAndLegacyScoreModel.FromXml(Rehash(payload.Replace("years=\"01\"", "years=\"0\"").Replace("<dlcs />", "<dlcs><dlc>Anomaly</dlc></dlcs>"))); }, "rehashed unsupported dlc");
        Reject<System.Xml.XmlException>(delegate { ColonistMemorialAndLegacyScoreModel.FromXml("<!DOCTYPE memorialRecord [<!ENTITY x 'x'>]>" + xml); }, "DTD");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
