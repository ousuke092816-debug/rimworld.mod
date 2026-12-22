using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class CanonicalLocalizationTermLockModelTests
{
    static int passed, failed;
    static readonly string[] Ja = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標", "還元群", "継承圏", "リラ・継ぎ手", "この星の家" };
    static readonly string[] En = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Reduction Swarm", "Inheritance Sphere", "Lira, the Inheritor", "Home on This World" };
    static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static LocalizationLockEntry Entry(string id, string dlc, int i, string ja, string en) { return new LocalizationLockEntry(id, dlc, i, ja, en); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</LocalizationLock>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2"));
        return "<LocalizationLock digest=\"" + hash + "\">" + payload + "</LocalizationLock>";
    }
    public static int Main()
    {
        List<LocalizationLockEntry> all = new List<LocalizationLockEntry>();
        for (int i = 0; i < Ja.Length; i++) for (int d = 0; d < Dlcs.Length; d++)
        {
            LocalizationLockEntry e = Entry("id" + i + "_" + d, Dlcs[d], i, Ja[i], En[i]);
            Check(e.TermIndex == i && e.Dlc == Dlcs[d] && e.Japanese == Ja[i] && e.English == En[i], "entry");
            all.Add(e);
            CanonicalLocalizationTermLockModel.ValidateCanonicalTerm(i, Ja[i], En[i]);
            Check(true, "canonical");
        }
        CanonicalLocalizationTermLockModel.ValidateLocale("Japanese"); CanonicalLocalizationTermLockModel.ValidateLocale("English");
        Check(true, "locales");
        foreach (string locale in new string[] { null, "", "japanese", "Chinese", "English " }) { string v = locale; Reject(delegate { CanonicalLocalizationTermLockModel.ValidateLocale(v); }, "locale"); }
        CanonicalLocalizationTermLockModel model = new CanonicalLocalizationTermLockModel(all);
        string xml = model.ToXml();
        CanonicalLocalizationTermLockModel loaded = CanonicalLocalizationTermLockModel.FromXml(xml);
        Check(xml == loaded.ToXml() && loaded.Entries.Count == 40, "roundtrip");
        for (int i = 0; i < model.Entries.Count; i++) { LocalizationLockEntry a = model.Entries[i], b = loaded.Entries[i]; Check(a.Id == b.Id && a.Dlc == b.Dlc && a.TermIndex == b.TermIndex && a.Japanese == b.Japanese && a.English == b.English, "fields"); }
        Check(Entry(new string('a', 128), "Royalty", 0, Ja[0], En[0]).Id.Length == 128, "max id");
        Check(Entry("A_z-9.0", "Odyssey", 9, Ja[9] + " {0} {name}", En[9] + " {name} {0}").TermIndex == 9, "tokens");
        Reject(delegate { Entry(new string('a', 129), "Royalty", 0, Ja[0], En[0]); }, "long id");
        foreach (string id in new string[] { null, "", "a b", "a/", "あ" }) { string v = id; Reject(delegate { Entry(v, "Royalty", 0, Ja[0], En[0]); }, "id"); }
        foreach (string dlc in new string[] { null, "", "Anomaly", "Core", "royalty" }) { string v = dlc; Reject(delegate { Entry("id", v, 0, Ja[0], En[0]); }, "dlc"); }
        foreach (int index in new int[] { -1, 10, Int32.MaxValue, Int32.MinValue }) { int v = index; Reject(delegate { Entry("id", "Royalty", v, Ja[0], En[0]); }, "index"); Reject(delegate { CanonicalLocalizationTermLockModel.ValidateCanonicalTerm(v, Ja[0], En[0]); }, "canonical index"); }
        foreach (string bad in new string[] { null, "", " ", "星墓x", "星墓 {", "星墓 {}", "星墓 {0a}", "星墓 }", "星墓 {x}", new string('x', 4097), "星墓\u0001" }) { string v = bad; Reject(delegate { Entry("id", "Royalty", 0, v, En[0]); }, "text"); }
        Reject(delegate { Entry("id", "Royalty", 0, Ja[0], null); }, "null english");
        Reject(delegate { Entry("id", "Royalty", 0, Ja[0], En[1]); }, "wrong term");
        Reject(delegate { new CanonicalLocalizationTermLockModel(null); }, "null list");
        Reject(delegate { new CanonicalLocalizationTermLockModel(new LocalizationLockEntry[0]); }, "empty list");
        Reject(delegate { new CanonicalLocalizationTermLockModel(new LocalizationLockEntry[] { null }); }, "null entry");
        Reject(delegate { new CanonicalLocalizationTermLockModel(new LocalizationLockEntry[] { all[0], all[0] }); }, "duplicate");
        List<LocalizationLockEntry> many = new List<LocalizationLockEntry>();
        for (int i = 0; i < 10001; i++) many.Add(Entry("x" + i, "Royalty", 0, Ja[0], En[0]));
        Check(new CanonicalLocalizationTermLockModel(many.GetRange(0, 10000)).Entries.Count == 10000, "max entries");
        Reject(delegate { new CanonicalLocalizationTermLockModel(many); }, "too many");
        string single = new CanonicalLocalizationTermLockModel(new LocalizationLockEntry[] { all[0] }).ToXml();
        string[] mutations = { single.Replace("id=\"id0_0\"", "id=\"bad id\""), single.Replace("dlc=\"Royalty\"", "dlc=\"Anomaly\""), single.Replace("term=\"0\"", "term=\"10\""), single.Replace("term=\"0\"", "term=\"00\""), single.Replace("<Japanese>", "<Japanese extra=\"x\">"), single.Replace("<Japanese>", "<Wrong>" ).Replace("</Japanese>", "</Wrong>"), single.Replace(Ja[0], Ja[1]), single.Replace(En[0], En[1]), single.Replace("<Entry ", "<Entry extra=\"x\" "), single.Replace("</Entry>", "<Extra /></Entry>") };
        foreach (string mutation in mutations) { string v = Rehash(mutation); Reject(delegate { CanonicalLocalizationTermLockModel.FromXml(v); }, "rehashed mutation"); }
        Reject(delegate { CanonicalLocalizationTermLockModel.FromXml(single.Replace("digest=\"", "digest=\"0")); }, "digest");
        Reject(delegate { CanonicalLocalizationTermLockModel.FromXml("<!DOCTYPE LocalizationLock [<!ENTITY x 'x'>]>" + single); }, "DTD");
        Reject(delegate { CanonicalLocalizationTermLockModel.FromXml(null); }, "null xml");
        Reject(delegate { CanonicalLocalizationTermLockModel.FromXml(""); }, "empty xml");
        Reject(delegate { CanonicalLocalizationTermLockModel.FromXml(new string('x', 10000001)); }, "large xml");
        Console.WriteLine(passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
