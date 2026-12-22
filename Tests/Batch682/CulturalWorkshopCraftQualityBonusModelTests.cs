using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

internal static class CulturalWorkshopCraftQualityBonusModelTests
{
    private static int passed, failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
        catch (OverflowException) { Check(true, name); }
    }
    private static CulturalWorkshopCraftQualityBonusEntry Entry(string id, string culture, int percent)
    { return new CulturalWorkshopCraftQualityBonusEntry(id, culture, percent); }
    private static CulturalWorkshopCraftQualityBonusModel Model(IEnumerable<string> dlcs, IEnumerable<CulturalWorkshopCraftQualityBonusEntry> entries, string culture, string master, string apprentice, int mentor, int masterwork, int legendary)
    { return new CulturalWorkshopCraftQualityBonusModel(dlcs, entries, culture, master, apprentice, mentor, masterwork, legendary); }
    private static CulturalWorkshopCraftQualityBonusModel Basic()
    { return Model(new string[0], new CulturalWorkshopCraftQualityBonusEntry[0], "Forge", "m", "a", 0, 0, 0); }
    private static string Hash(string text)
    {
        using (SHA256 hash = SHA256.Create())
        {
            StringBuilder b = new StringBuilder();
            foreach (byte x in hash.ComputeHash(Encoding.UTF8.GetBytes(text))) b.Append(x.ToString("x2"));
            return b.ToString();
        }
    }
    private static void Main()
    {
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string culture in cultures)
        {
            CulturalWorkshopCraftQualityBonusModel m = Model(dlcs, new CulturalWorkshopCraftQualityBonusEntry[] { Entry("w", culture, 25) }, culture, "master", "apprentice", 10, 20, 5);
            Check(m.SynergyPercent == 25 && m.MasterworkPercent == 55 && m.LegendaryPercent == 5, "matching " + culture);
            CulturalWorkshopCraftQualityBonusModel round = CulturalWorkshopCraftQualityBonusModel.FromXml(m.ToXml());
            Check(round.ToXml() == m.ToXml() && round.Digest() == m.Digest(), "roundtrip " + culture);
        }
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) selected.Add(dlcs[i]);
            CulturalWorkshopCraftQualityBonusModel m = Model(selected, new CulturalWorkshopCraftQualityBonusEntry[0], "Forge", "m", "a", 0, 0, 0);
            Check(m.Dlcs.Count == selected.Count && CulturalWorkshopCraftQualityBonusModel.FromXml(m.ToXml()).ToXml() == m.ToXml(), "DLC subset " + mask);
        }
        CulturalWorkshopCraftQualityBonusModel full = Model(dlcs, new CulturalWorkshopCraftQualityBonusEntry[] { Entry("z&\"", "Forge", 100), Entry("a", "Irontree", 10) }, "Forge", "m&", "a<", 100, 0, 40);
        Check(full.SynergyPercent == 100 && full.MasterworkPercent == 60 && full.LegendaryPercent == 40, "cap and priority");
        Check(full.Workshops[0].Id == "a" && full.Dlcs[0] == "Biotech", "sorting");
        CulturalWorkshopCraftQualityBonusModel copy = CulturalWorkshopCraftQualityBonusModel.FromXml(full.ToXml());
        Check(copy.ToXml() == full.ToXml(), "exact XML roundtrip");
        Check(copy.CrafterCulture == full.CrafterCulture && copy.MasterId == full.MasterId && copy.ApprenticeId == full.ApprenticeId && copy.MentorPercent == full.MentorPercent && copy.BaseMasterworkPercent == full.BaseMasterworkPercent && copy.BaseLegendaryPercent == full.BaseLegendaryPercent && copy.SynergyPercent == full.SynergyPercent && copy.MasterworkPercent == full.MasterworkPercent && copy.LegendaryPercent == full.LegendaryPercent, "all scalar fields roundtrip");
        Check(copy.Workshops.Count == 2 && copy.Workshops[1].Id == "z&\"" && copy.Workshops[1].Culture == "Forge" && copy.Workshops[1].SynergyPercent == 100, "entry fields roundtrip");
        Check(copy.Dlcs.Count == 4 && copy.Dlcs[0] == "Biotech" && copy.Dlcs[1] == "Ideology" && copy.Dlcs[2] == "Odyssey" && copy.Dlcs[3] == "Royalty", "all DLCs roundtrip");
        CulturalWorkshopCraftQualityBonusModel unmatched = Model(new string[0], new CulturalWorkshopCraftQualityBonusEntry[] { Entry("x", "Irontree", 100) }, "Forge", "m", "a", 0, 100, 0);
        Check(unmatched.SynergyPercent == 0 && unmatched.MasterworkPercent == 100, "unmatched and maximum base");
        Check(Model(new string[0], new CulturalWorkshopCraftQualityBonusEntry[0], "Forge", "m", "a", 100, 0, 100).MasterworkPercent == 0, "legendary maximum");
        Reject(delegate { Entry(null, "Forge", 0); }, "null id");
        Reject(delegate { Entry("", "Forge", 0); }, "empty id");
        Reject(delegate { Entry(" x", "Forge", 0); }, "whitespace id");
        Reject(delegate { Entry("x\u0001", "Forge", 0); }, "invalid XML id");
        Reject(delegate { Entry("x", null, 0); }, "null culture");
        Reject(delegate { Entry("x", "forge", 0); }, "unknown culture");
        Reject(delegate { Entry("x", "Forge", -1); }, "negative synergy");
        Reject(delegate { Entry("x", "Forge", 101); }, "excess synergy");
        Reject(delegate { Model(null, new CulturalWorkshopCraftQualityBonusEntry[0], "Forge", "m", "a", 0, 0, 0); }, "null DLC list");
        Reject(delegate { Model(new string[0], null, "Forge", "m", "a", 0, 0, 0); }, "null workshop list");
        Reject(delegate { Model(new string[] { "Anomaly" }, new CulturalWorkshopCraftQualityBonusEntry[0], "Forge", "m", "a", 0, 0, 0); }, "excluded DLC");
        Reject(delegate { Model(new string[] { null }, new CulturalWorkshopCraftQualityBonusEntry[0], "Forge", "m", "a", 0, 0, 0); }, "null DLC");
        Reject(delegate { Model(new string[] { "Royalty", "Royalty" }, new CulturalWorkshopCraftQualityBonusEntry[0], "Forge", "m", "a", 0, 0, 0); }, "duplicate DLC");
        Reject(delegate { Model(new string[0], new CulturalWorkshopCraftQualityBonusEntry[] { null }, "Forge", "m", "a", 0, 0, 0); }, "null workshop");
        Reject(delegate { Model(new string[0], new CulturalWorkshopCraftQualityBonusEntry[] { Entry("x", "Forge", 0), Entry("x", "Irontree", 0) }, "Forge", "m", "a", 0, 0, 0); }, "duplicate id");
        Reject(delegate { Model(new string[0], new CulturalWorkshopCraftQualityBonusEntry[] { Entry("x", "Forge", 0), Entry("y", "Forge", 0) }, "Forge", "m", "a", 0, 0, 0); }, "duplicate culture");
        Reject(delegate { Model(new string[0], new CulturalWorkshopCraftQualityBonusEntry[0], "Forge", "m", "m", 0, 0, 0); }, "same people");
        Reject(delegate { Model(new string[0], new CulturalWorkshopCraftQualityBonusEntry[0], "Forge", null, "a", 0, 0, 0); }, "null master");
        Reject(delegate { Model(new string[0], new CulturalWorkshopCraftQualityBonusEntry[0], "Forge", "m", "", 0, 0, 0); }, "empty apprentice");
        Reject(delegate { Model(new string[0], new CulturalWorkshopCraftQualityBonusEntry[0], "bad", "m", "a", 0, 0, 0); }, "bad crafter culture");
        for (int field = 0; field < 3; field++)
        {
            for (int side = 0; side < 2; side++)
            {
                int[] values = { 0, 0, 0 }; values[field] = side == 0 ? -1 : 101;
                Reject(delegate { Model(new string[0], new CulturalWorkshopCraftQualityBonusEntry[0], "Forge", "m", "a", values[0], values[1], values[2]); }, "percent bounds " + field + "/" + side);
            }
        }
        Reject(delegate { Model(new string[0], new CulturalWorkshopCraftQualityBonusEntry[0], "Forge", "m", "a", 0, 50, 51); }, "base sum");
        string xml = Basic().ToXml();
        Reject(delegate { CulturalWorkshopCraftQualityBonusModel.FromXml(null); }, "null XML");
        Reject(delegate { CulturalWorkshopCraftQualityBonusModel.FromXml(xml.Replace("mentor=\"0\"", "mentor=\"1\"")); }, "tampered payload");
        Reject(delegate { CulturalWorkshopCraftQualityBonusModel.FromXml(xml.Replace(Basic().Digest(), new string('0', 64))); }, "tampered digest");
        Reject(delegate { CulturalWorkshopCraftQualityBonusModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'attack'>]>" + xml); }, "DTD injection");
        Reject(delegate { CulturalWorkshopCraftQualityBonusModel.FromXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { CulturalWorkshopCraftQualityBonusModel.FromXml(xml.Replace("<dlcs />", "<dlcs><bad /></dlcs>")); }, "bad DLC node");
        Reject(delegate { CulturalWorkshopCraftQualityBonusModel.FromXml(xml.Replace("<workshops />", "<workshops><bad /></workshops>")); }, "bad workshop node");
        string payload = xml.Substring(xml.IndexOf('>') + 1); payload = payload.Substring(0, payload.Length - "</snapshot>".Length);
        string altered = payload.Replace("mentor=\"0\"", "mentor=\"00\"");
        string rehashed = "<snapshot digest=\"" + Hash(altered) + "\">" + altered + "</snapshot>";
        Reject(delegate { CulturalWorkshopCraftQualityBonusModel.FromXml(rehashed); }, "rehashed noncanonical input");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        if (failed != 0) Environment.Exit(1);
    }
}
