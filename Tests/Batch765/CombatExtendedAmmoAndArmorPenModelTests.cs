using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Xml;
using Inheritance.Core;

internal static class CombatExtendedAmmoAndArmorPenModelTests
{
    private static int passed, failed;
    private static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); failed++; Console.WriteLine("FAIL: " + name + " (no exception)"); }
        catch (T) { passed++; }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + name + " (" + e.GetType().Name + ")"); }
    }
    private static CombatExtendedAmmoAndArmorPenEntry Entry(string id, string group, string caliber, decimal sharp, decimal blunt, string dlc)
    { return new CombatExtendedAmmoAndArmorPenEntry(id, group, caliber, sharp, blunt, dlc); }
    private static CombatExtendedAmmoAndArmorPenEntry E(string id) { return Entry(id, "Forge", "cal", 1.25m, 2.5m, "Base"); }
    private static CombatExtendedAmmoAndArmorPenModel Model(params CombatExtendedAmmoAndArmorPenEntry[] entries) { return new CombatExtendedAmmoAndArmorPenModel(entries); }
    private static void Run()
    {
        string[] groups = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Reduction Swarm" };
        foreach (string group in groups) Check(Entry("id", group, "cal", 0, 0, "Base").Group == group, "group " + group);
        string[] dlcs = { "Base", "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string dlc in dlcs) Check(Entry("id", "Forge", "cal", 0, 0, dlc).RequiredDlc == dlc, "dlc " + dlc);
        Throws<ArgumentNullException>(delegate { Entry(null, "Forge", "c", 0, 0, "Base"); }, "null id");
        Throws<ArgumentNullException>(delegate { Entry("id", "Forge", null, 0, 0, "Base"); }, "null caliber");
        string[] invalid = { "", " a", "a ", "a\n", "\ud800", new string('a', 129) };
        foreach (string s in invalid) { string v = s; Throws<ArgumentException>(delegate { E(v); }, "bad id"); Throws<ArgumentException>(delegate { Entry("id", "Forge", v, 0, 0, "Base"); }, "bad caliber"); }
        Check(E(new string('a', 128)).Id.Length == 128, "identifier boundary");
        Throws<ArgumentNullException>(delegate { Entry("id", null, "c", 0, 0, "Base"); }, "null group");
        Throws<ArgumentException>(delegate { Entry("id", "forge", "c", 0, 0, "Base"); }, "invalid group");
        Throws<ArgumentNullException>(delegate { Entry("id", "Forge", "c", 0, 0, null); }, "null dlc");
        Throws<ArgumentException>(delegate { Entry("id", "Forge", "c", 0, 0, "Anomaly"); }, "unsupported dlc");
        Throws<ArgumentOutOfRangeException>(delegate { Entry("id", "Forge", "c", -1, 0, "Base"); }, "negative sharp");
        Throws<ArgumentOutOfRangeException>(delegate { Entry("id", "Forge", "c", 100001, 0, "Base"); }, "large sharp");
        Throws<ArgumentOutOfRangeException>(delegate { Entry("id", "Forge", "c", 0, -1, "Base"); }, "negative blunt");
        Throws<ArgumentOutOfRangeException>(delegate { Entry("id", "Forge", "c", 0, 1000001, "Base"); }, "large blunt");
        Check(Entry("id", "Forge", "c", 100000, 1000000, "Base").BluntMpa == 1000000, "upper bounds");
        Throws<ArgumentNullException>(delegate { new CombatExtendedAmmoAndArmorPenModel(null); }, "null source");
        Throws<ArgumentException>(delegate { Model(); }, "empty source");
        Throws<ArgumentException>(delegate { Model(E("a"), null); }, "null entry");
        Throws<ArgumentException>(delegate { Model(E("a"), E("A")); }, "duplicate case");
        List<CombatExtendedAmmoAndArmorPenEntry> many = new List<CombatExtendedAmmoAndArmorPenEntry>();
        for (int i = 0; i < 10001; i++) many.Add(E("id" + i.ToString(CultureInfo.InvariantCulture)));
        Throws<ArgumentException>(delegate { new CombatExtendedAmmoAndArmorPenModel(many); }, "too many");
        many.RemoveAt(10000); Check(new CombatExtendedAmmoAndArmorPenModel(many).Entries.Count == 10000, "limit accepted");
        CombatExtendedAmmoAndArmorPenModel model = Model(E("z"), Entry("a&b", "Starmound", "c\"d", 1.2300m, 4.5m, "Royalty"));
        Check(model.Entries[0].Id == "a&b", "ordinal sort");
        Throws<NotSupportedException>(delegate { ((IList<CombatExtendedAmmoAndArmorPenEntry>)model.Entries).Add(E("x")); }, "read only");
        string xml = model.ToXml();
        Check(xml.Contains("a&amp;b") && xml.Contains("c&quot;d"), "xml escaping");
        Check(model.Digest.Length == 64, "digest length");
        Check(model.Digest == Model(Entry("a&b", "Starmound", "c\"d", 1.23m, 4.5m, "Royalty"), E("z")).Digest, "canonical order and decimal");
        CombatExtendedAmmoAndArmorPenModel round = CombatExtendedAmmoAndArmorPenModel.FromXml(xml);
        Check(round.ToXml() == xml, "round trip");
        Check(round.Entries[0].Caliber == "c\"d", "escaped round trip");
        Check(round.Entries[0].SharpRhaMillimeters == 1.23m, "measurement round trip");
        Check(Model(E("other")).Digest != model.Digest, "digest depends on data");
        CultureInfo previous = Thread.CurrentThread.CurrentCulture;
        try { Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR"); Check(model.ToXml() == xml, "culture invariant"); Check(CombatExtendedAmmoAndArmorPenModel.FromXml(xml).Digest == model.Digest, "culture invariant parse"); }
        finally { Thread.CurrentThread.CurrentCulture = previous; }
        Throws<ArgumentNullException>(delegate { CombatExtendedAmmoAndArmorPenModel.FromXml(null); }, "null xml");
        Throws<XmlException>(delegate { CombatExtendedAmmoAndArmorPenModel.FromXml("<!DOCTYPE Snapshot [<!ENTITY x 'x'>]><Snapshot>&x;</Snapshot>"); }, "DTD prohibited");
        Throws<XmlException>(delegate { CombatExtendedAmmoAndArmorPenModel.FromXml("<Snapshot>"); }, "malformed xml");
        string[] bad = { xml.Replace("<Snapshot ", "<Wrong ").Replace("</Snapshot>", "</Wrong>"), xml.Replace(" digest=", " extra=\"x\" digest="), xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("<Entry ", "<Wrong "), xml.Replace("rhaMm=\"1.23\"", "rhaMm=\"bad\""), xml.Replace("mpa=\"4.5\"", "mpa=\"bad\""), xml.Replace("dlc=\"Royalty\"", "other=\"Royalty\""), xml.Replace("rhaMm=\"1.23\"", "rhaMm=\"1.24\""), xml.Replace("</CombatExtendedMappings>", "text</CombatExtendedMappings>"), xml.Replace("</Snapshot>", "<extra /></Snapshot>"), xml.Replace(model.Digest, new string('0', 64)), xml.Replace(model.Digest, "short") };
        foreach (string s in bad) { string v = s; Throws<FormatException>(delegate { CombatExtendedAmmoAndArmorPenModel.FromXml(v); }, "invalid snapshot"); }
    }
    private static int Main()
    {
        try { Run(); } catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Passed: " + passed + ", Failed: " + failed);
        return failed == 0 && passed >= 40 ? 0 : 1;
    }
}


