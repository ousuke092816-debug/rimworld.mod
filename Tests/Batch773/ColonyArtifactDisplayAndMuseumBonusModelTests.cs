using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Colony;

internal static class ColonyArtifactDisplayAndMuseumBonusModelTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++; else { failed++; Console.WriteLine("FAIL " + name); }
    }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }
    private static ColonyArtifactDisplayEntry E(string id, string culture, int beauty, int prestige)
    { return new ColonyArtifactDisplayEntry(id, culture, beauty, prestige); }
    private static ColonyArtifactDisplayAndMuseumBonusModel M(IEnumerable<string> d, IEnumerable<ColonyArtifactDisplayEntry> a, int b, int p, int n, int c)
    { return new ColonyArtifactDisplayAndMuseumBonusModel(d, a, b, p, n, c); }
    private static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED " + e); }
        Console.WriteLine("Assertions: " + (passed + failed) + "; passed: " + passed + "; failed: " + failed);
        return failed == 0 && passed >= 40 ? 0 : 1;
    }
    private static void Run()
    {
        string[] ds = { "Odyssey", "Royalty", "Biotech", "Ideology" };
        ColonyArtifactDisplayEntry[] es = { E("z", "Starmound", 8, 11), E("a&\"", "Forge", 12, 17), E("m", "Starmound", 3, 4) };
        ColonyArtifactDisplayAndMuseumBonusModel m = M(ds, es, 5, 20, 7, 10);
        Check(m.BaseBeauty == 5, "base beauty");
        Check(m.PrestigeCap == 20, "prestige cap");
        Check(m.BonusPerCulture == 7, "per culture");
        Check(m.CollectionBonusCap == 10, "bonus cap");
        Check(m.TotalBeauty == 28, "total beauty");
        Check(m.TotalPrestige == 20, "capped prestige");
        Check(m.CultureCount == 2, "distinct cultures");
        Check(m.CollectionBonus == 10, "capped bonus");
        Check(m.Dlcs.Count == 4, "dlc count");
        Check(m.Dlcs[0] == "Biotech" && m.Dlcs[3] == "Royalty", "dlc sort");
        Check(m.Artifacts.Count == 3 && m.Artifacts[0].Id == "a&\"" && m.Artifacts[2].Id == "z", "artifact sort");
        Check(m.Artifacts[0].Culture == "Forge" && m.Artifacts[0].Beauty == 12 && m.Artifacts[0].Prestige == 17, "entry fields");
        ds[0] = "changed"; es[0] = null;
        Check(m.Dlcs.Count == 4 && m.Dlcs[2] == "Odyssey", "dlc copy");
        Check(m.Artifacts[2].Id == "z", "artifact copy");
        Throws<NotSupportedException>(delegate { ((ICollection<string>)m.Dlcs).Add("Royalty"); }, "dlcs read only");
        Throws<NotSupportedException>(delegate { ((ICollection<ColonyArtifactDisplayEntry>)m.Artifacts).Clear(); }, "artifacts read only");
        ColonyArtifactDisplayAndMuseumBonusModel empty = M(new string[0], new ColonyArtifactDisplayEntry[0], 9, 0, 5, 10);
        Check(empty.TotalBeauty == 9 && empty.TotalPrestige == 0 && empty.CultureCount == 0 && empty.CollectionBonus == 0, "empty collection");
        ColonyArtifactDisplayAndMuseumBonusModel uncapped = M(new string[0], new ColonyArtifactDisplayEntry[] { E("x", "Irontree", 2, 3) }, 0, 4, 2, 5);
        Check(uncapped.TotalPrestige == 3 && uncapped.CollectionBonus == 2, "uncapped totals");
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        List<ColonyArtifactDisplayEntry> many = new List<ColonyArtifactDisplayEntry>();
        for (int i = 0; i < 18; i++) many.Add(E("id" + i.ToString("D2"), cultures[i % 6], 1000000, 1000000));
        ColonyArtifactDisplayAndMuseumBonusModel max = M(new string[0], many, 1000000, 1000000, 1000000, 1000000);
        Check(max.Artifacts.Count == 18, "18 artifacts");
        Check(max.TotalBeauty == 19000000, "maximum beauty");
        Check(max.TotalPrestige == 1000000 && max.CollectionBonus == 1000000 && max.CultureCount == 6, "maximum totals");
        many.Add(E("extra", "Forge", 0, 0));
        Throws<ArgumentException>(delegate { M(new string[0], many, 0, 0, 0, 0); }, "19 artifacts");
        Throws<ArgumentNullException>(delegate { E(null, "Forge", 0, 0); }, "null id");
        Throws<ArgumentException>(delegate { E("", "Forge", 0, 0); }, "empty id");
        Throws<ArgumentException>(delegate { E(" x", "Forge", 0, 0); }, "leading whitespace id");
        Throws<ArgumentException>(delegate { E("x ", "Forge", 0, 0); }, "trailing whitespace id");
        Throws<XmlException>(delegate { E("x\u0001", "Forge", 0, 0); }, "invalid XML id");
        Throws<ArgumentException>(delegate { E("x", null, 0, 0); }, "null culture");
        Throws<ArgumentException>(delegate { E("x", "forge", 0, 0); }, "culture case");
        Throws<ArgumentOutOfRangeException>(delegate { E("x", "Forge", -1, 0); }, "negative beauty");
        Throws<ArgumentOutOfRangeException>(delegate { E("x", "Forge", 1000001, 0); }, "high beauty");
        Throws<ArgumentOutOfRangeException>(delegate { E("x", "Forge", 0, -1); }, "negative prestige");
        Throws<ArgumentOutOfRangeException>(delegate { E("x", "Forge", 0, 1000001); }, "high prestige");
        Throws<ArgumentNullException>(delegate { M(null, new ColonyArtifactDisplayEntry[0], 0, 0, 0, 0); }, "null dlcs");
        Throws<ArgumentNullException>(delegate { M(new string[0], null, 0, 0, 0, 0); }, "null artifacts");
        Throws<ArgumentException>(delegate { M(new string[] { null }, new ColonyArtifactDisplayEntry[0], 0, 0, 0, 0); }, "null dlc");
        Throws<ArgumentException>(delegate { M(new string[] { "Anomaly" }, new ColonyArtifactDisplayEntry[0], 0, 0, 0, 0); }, "rejected dlc");
        Throws<ArgumentException>(delegate { M(new string[] { "royalty" }, new ColonyArtifactDisplayEntry[0], 0, 0, 0, 0); }, "dlc case");
        Throws<ArgumentException>(delegate { M(new string[] { "Royalty", "Royalty" }, new ColonyArtifactDisplayEntry[0], 0, 0, 0, 0); }, "duplicate dlc");
        Throws<ArgumentException>(delegate { M(new string[0], new ColonyArtifactDisplayEntry[] { null }, 0, 0, 0, 0); }, "null artifact");
        Throws<ArgumentException>(delegate { M(new string[0], new ColonyArtifactDisplayEntry[] { E("x", "Forge", 0, 0), E("x", "Irontree", 0, 0) }, 0, 0, 0, 0); }, "duplicate id");
        for (int i = 0; i < 4; i++)
        {
            int index = i;
            Throws<ArgumentOutOfRangeException>(delegate { int[] v = { 0, 0, 0, 0 }; v[index] = -1; M(new string[0], new ColonyArtifactDisplayEntry[0], v[0], v[1], v[2], v[3]); }, "negative parameter " + i);
            Throws<ArgumentOutOfRangeException>(delegate { int[] v = { 0, 0, 0, 0 }; v[index] = 1000001; M(new string[0], new ColonyArtifactDisplayEntry[0], v[0], v[1], v[2], v[3]); }, "high parameter " + i);
        }
        string xml = m.ToXml();
        ColonyArtifactDisplayAndMuseumBonusModel round = ColonyArtifactDisplayAndMuseumBonusModel.FromXml(xml);
        Check(round.ToXml() == xml && round.Digest() == m.Digest(), "round trip");
        Check(round.TotalBeauty == 28 && round.TotalPrestige == 20 && round.CollectionBonus == 10, "round trip totals");
        Check(m.Digest().Length == 64, "digest length");
        Check(xml.Contains("&amp;") && xml.Contains("&quot;"), "XML escaping");
        ColonyArtifactDisplayAndMuseumBonusModel reordered = M(new string[] { "Ideology", "Biotech", "Royalty", "Odyssey" }, new ColonyArtifactDisplayEntry[] { E("m", "Starmound", 3, 4), E("z", "Starmound", 8, 11), E("a&\"", "Forge", 12, 17) }, 5, 20, 7, 10);
        Check(reordered.ToXml() == xml && reordered.Digest() == m.Digest(), "canonical order");
        Check(ColonyArtifactDisplayAndMuseumBonusModel.FromXml(empty.ToXml()).ToXml() == empty.ToXml(), "empty round trip");
        Throws<ArgumentNullException>(delegate { ColonyArtifactDisplayAndMuseumBonusModel.FromXml(null); }, "null XML");
        Throws<XmlException>(delegate { ColonyArtifactDisplayAndMuseumBonusModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]><snapshot>&x;</snapshot>"); }, "DTD prohibited");
        Throws<XmlException>(delegate { ColonyArtifactDisplayAndMuseumBonusModel.FromXml("<snapshot>"); }, "malformed XML");
        Throws<FormatException>(delegate { ColonyArtifactDisplayAndMuseumBonusModel.FromXml("<wrong />"); }, "wrong root");
        Throws<FormatException>(delegate { ColonyArtifactDisplayAndMuseumBonusModel.FromXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Throws<FormatException>(delegate { ColonyArtifactDisplayAndMuseumBonusModel.FromXml(xml.Replace("baseBeauty=\"5\"", "baseBeauty=\"6\"")); }, "tampered content");
        Throws<FormatException>(delegate { ColonyArtifactDisplayAndMuseumBonusModel.FromXml(xml.Replace("digest=\"", "digest=\"0")); }, "tampered digest");
        Throws<FormatException>(delegate { ColonyArtifactDisplayAndMuseumBonusModel.FromXml(" " + xml); }, "noncanonical whitespace");
        Throws<FormatException>(delegate { ColonyArtifactDisplayAndMuseumBonusModel.FromXml(xml.Replace("<dlcs>", "<dlcs><other />")); }, "invalid dlc node");
        Throws<FormatException>(delegate { ColonyArtifactDisplayAndMuseumBonusModel.FromXml(xml.Replace("<artifacts>", "<artifacts><other />")); }, "invalid artifact node");
    }
}
