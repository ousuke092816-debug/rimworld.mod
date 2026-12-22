using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Colony;

public static class ColonistCulturalTraitSynergyModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + name + " threw " + e.GetType().Name); }
    }
    static CulturalSynergyEntry E(string c, string t, string b, int a) { return new CulturalSynergyEntry(c, t, b, a); }
    static ColonistCulturalTraitSynergyModel M(IEnumerable<CulturalSynergyEntry> e, IEnumerable<string> d, int m, int w) { return new ColonistCulturalTraitSynergyModel(e, d, m, w); }
    static void Run()
    {
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        foreach (string c in cultures) { CulturalSynergyEntry x = E(c, "T", "B", 0); Check(x.Culture == c && x.Trait == "T" && x.Backstory == "B" && x.Affinity == 0, "culture " + c); }
        Check(E("Forge", "T", "B", -100).Affinity == -100, "minimum affinity");
        Check(E("Forge", "T", "B", 100).Affinity == 100, "maximum affinity");
        Throws<ArgumentOutOfRangeException>(delegate { E("Forge", "T", "B", -101); }, "low affinity");
        Throws<ArgumentOutOfRangeException>(delegate { E("Forge", "T", "B", 101); }, "high affinity");
        Throws<ArgumentException>(delegate { E(null, "T", "B", 0); }, "null culture");
        Throws<ArgumentException>(delegate { E("forge", "T", "B", 0); }, "unknown culture");
        Throws<ArgumentNullException>(delegate { E("Forge", null, "B", 0); }, "null trait");
        Throws<ArgumentNullException>(delegate { E("Forge", "T", null, 0); }, "null backstory");
        foreach (string s in new string[] { "", " ", " T", "T ", "\tT" })
        {
            string v = s;
            Throws<ArgumentException>(delegate { E("Forge", v, "B", 0); }, "invalid trait");
            Throws<ArgumentException>(delegate { E("Forge", "T", v, 0); }, "invalid backstory");
        }
        Throws<XmlException>(delegate { E("Forge", "x\u0001", "B", 0); }, "invalid xml character");
        CulturalSynergyEntry[] entries = { E("Starmound", "Z", "B", 80), E("Forge", "T", "B", -40), E("Forge", "A", "C", 12), E("Forge", "A", "B", 0) };
        string[] dlcs = { "Royalty", "Odyssey", "Ideology", "Biotech" };
        ColonistCulturalTraitSynergyModel model = M(entries, dlcs, 30, 50);
        Check(model.Entries.Count == 4 && model.Dlcs.Count == 4, "counts");
        Check(model.Entries[0].Trait == "A" && model.Entries[0].Backstory == "B", "sort backstory");
        Check(model.Entries[1].Backstory == "C" && model.Entries[2].Trait == "T" && model.Entries[3].Culture == "Starmound", "sort keys");
        Check(String.Join(",", model.Dlcs) == "Biotech,Ideology,Odyssey,Royalty", "sort dlcs");
        Check(model.MoodCap == 30 && model.WorkCap == 50, "caps");
        Check(model.GetAffinity("Starmound", "Z", "B") == 80, "affinity lookup");
        Check(model.GetMoodBonus("Starmound", "Z", "B") == 30, "mood clamp");
        Check(model.GetWorkBonus("Starmound", "Z", "B") == 50, "work clamp");
        Check(model.GetMoodBonus("Forge", "T", "B") == 0 && model.GetWorkBonus("Forge", "T", "B") == 0, "negative clamp");
        Check(model.GetMoodBonus("Forge", "A", "C") == 12 && model.GetWorkBonus("Forge", "A", "C") == 12, "uncapped bonus");
        Throws<KeyNotFoundException>(delegate { model.GetAffinity("Forge", "missing", "B"); }, "missing lookup");
        Throws<ArgumentException>(delegate { model.GetAffinity("unknown", "T", "B"); }, "lookup culture");
        Throws<ArgumentNullException>(delegate { model.GetAffinity("Forge", null, "B"); }, "lookup trait");
        Throws<NotSupportedException>(delegate { ((IList<CulturalSynergyEntry>)model.Entries).Add(entries[0]); }, "entries immutable");
        Throws<NotSupportedException>(delegate { ((IList<string>)model.Dlcs).Add("Royalty"); }, "dlcs immutable");
        entries[0] = E("Forge", "Changed", "B", 1); dlcs[0] = "invalid";
        Check(model.GetAffinity("Starmound", "Z", "B") == 80 && model.Dlcs.Count == 4, "defensive copies");
        CulturalSynergyEntry[] one = { E("Forge", "T", "B", 1) };
        string[] none = new string[0];
        Throws<ArgumentNullException>(delegate { M(null, none, 0, 0); }, "null entries");
        Throws<ArgumentNullException>(delegate { M(one, null, 0, 0); }, "null dlcs");
        Throws<ArgumentException>(delegate { M(new CulturalSynergyEntry[0], none, 0, 0); }, "empty entries");
        Throws<ArgumentException>(delegate { M(new CulturalSynergyEntry[] { null }, none, 0, 0); }, "null entry");
        Throws<ArgumentException>(delegate { M(new CulturalSynergyEntry[] { one[0], one[0] }, none, 0, 0); }, "duplicate entry");
        Throws<ArgumentException>(delegate { M(one, new string[] { "Royalty", "Royalty" }, 0, 0); }, "duplicate dlc");
        Throws<ArgumentException>(delegate { M(one, new string[] { "Anomaly" }, 0, 0); }, "unsupported dlc");
        Throws<ArgumentException>(delegate { M(one, new string[] { null }, 0, 0); }, "null dlc");
        Throws<ArgumentOutOfRangeException>(delegate { M(one, none, -1, 0); }, "low mood cap");
        Throws<ArgumentOutOfRangeException>(delegate { M(one, none, 101, 0); }, "high mood cap");
        Throws<ArgumentOutOfRangeException>(delegate { M(one, none, 0, -1); }, "low work cap");
        Throws<ArgumentOutOfRangeException>(delegate { M(one, none, 0, 101); }, "high work cap");
        Check(M(one, none, 0, 100).WorkCap == 100, "cap boundaries");
        string xml = model.ToXml();
        ColonistCulturalTraitSynergyModel restored = ColonistCulturalTraitSynergyModel.FromXml(xml);
        Check(restored.ToXml() == xml, "roundtrip");
        Check(restored.Digest == model.Digest && model.Digest.Length == 64, "digest roundtrip");
        Check(restored.GetAffinity("Starmound", "Z", "B") == 80 && restored.MoodCap == 30 && restored.WorkCap == 50, "roundtrip values");
        ColonistCulturalTraitSynergyModel reordered = M(new CulturalSynergyEntry[] { model.Entries[3], model.Entries[2], model.Entries[1], model.Entries[0] }, new string[] { "Ideology", "Royalty", "Biotech", "Odyssey" }, 30, 50);
        Check(reordered.ToXml() == xml, "canonical order");
        Check(M(one, none, 0, 0).Digest != M(one, none, 1, 0).Digest, "digest changes");
        ColonistCulturalTraitSynergyModel escaped = M(new CulturalSynergyEntry[] { E("Forge", "A&\"<", "B\nC", 5) }, none, 10, 10);
        Check(ColonistCulturalTraitSynergyModel.FromXml(escaped.ToXml()).Entries[0].Trait == "A&\"<", "escaped trait");
        Check(ColonistCulturalTraitSynergyModel.FromXml(escaped.ToXml()).Entries[0].Backstory == "B\nC", "escaped newline");
        Throws<ArgumentNullException>(delegate { ColonistCulturalTraitSynergyModel.FromXml(null); }, "null xml");
        Throws<XmlException>(delegate { ColonistCulturalTraitSynergyModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]><snapshot>&x;</snapshot>"); }, "DTD prohibited");
        Throws<XmlException>(delegate { ColonistCulturalTraitSynergyModel.FromXml("<snapshot>"); }, "malformed xml");
        Throws<FormatException>(delegate { ColonistCulturalTraitSynergyModel.FromXml(xml.Replace("affinity=\"80\"", "affinity=\"79\"")); }, "tamper");
        Throws<FormatException>(delegate { ColonistCulturalTraitSynergyModel.FromXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Throws<FormatException>(delegate { ColonistCulturalTraitSynergyModel.FromXml(xml.Replace("moodCap=\"30\"", "moodCap=\"x\"")); }, "number");
        Throws<FormatException>(delegate { ColonistCulturalTraitSynergyModel.FromXml(xml.Replace("<synergy ", "<synergy extra=\"x\" ")); }, "extra attribute");
        Throws<FormatException>(delegate { ColonistCulturalTraitSynergyModel.FromXml(xml.Replace("<dlc ", "<unknown ")); }, "unknown item");
        Throws<FormatException>(delegate { ColonistCulturalTraitSynergyModel.FromXml("<snapshot digest=\"x\"><synergy version=\"1\" moodCap=\"0\" workCap=\"0\"><entry culture=\"Forge\" trait=\"T\" backstory=\"B\" affinity=\"1\">x</entry></synergy></snapshot>"); }, "item content");
        Throws<FormatException>(delegate { ColonistCulturalTraitSynergyModel.FromXml("<wrong digest=\"x\"/>"); }, "root");
    }
    public static int Main()
    {
        try { Run(); } catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
