using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

internal static class LanguageFallbackAndPluralizationModelTests
{
    private static int passed, failed;
    private static void Check(bool value, string label) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + label); } }
    private static void Throws<T>(Action action, string label) where T : Exception
    {
        try { action(); failed++; Console.WriteLine("FAIL: " + label + " (no exception)"); }
        catch (T) { passed++; }
        catch (Exception ex) { failed++; Console.WriteLine("FAIL: " + label + " (" + ex.GetType().Name + ")"); }
    }
    private static LanguageFallbackEntry E(string tag, LanguagePluralRule rule) { return new LanguageFallbackEntry(tag, rule); }
    private static LanguageFallbackAndPluralizationModel M(string dlc, params LanguageFallbackEntry[] chain) { return new LanguageFallbackAndPluralizationModel(dlc, chain); }
    private static string Hash(string s)
    {
        using (SHA256 h = SHA256.Create()) { byte[] b = h.ComputeHash(Encoding.UTF8.GetBytes(s)); StringBuilder result = new StringBuilder(); foreach (byte x in b) result.Append(x.ToString("x2")); return result.ToString(); }
    }
    private static int Main()
    {
        LanguageFallbackEntry[] entries = { E("en", LanguagePluralRule.English), E("fr", LanguagePluralRule.French), E("ru", LanguagePluralRule.Slavic), E("ja", LanguagePluralRule.Other) };
        LanguageFallbackAndPluralizationModel m = M("Royalty", entries);
        foreach (string dlc in new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" }) Check(M(dlc, entries).Dlc == dlc, "DLC " + dlc);
        Throws<ArgumentException>(delegate { M("Anomaly", entries); }, "excluded DLC");
        Throws<ArgumentException>(delegate { M("royalty", entries); }, "DLC case");
        Throws<ArgumentNullException>(delegate { M(null, entries); }, "null DLC");
        Throws<ArgumentNullException>(delegate { M("Royalty", null); }, "null chain");
        Throws<ArgumentException>(delegate { M("Royalty"); }, "empty chain");
        Throws<ArgumentException>(delegate { M("Royalty", E("en", LanguagePluralRule.Other), E("EN", LanguagePluralRule.Other)); }, "duplicate tags");
        Throws<ArgumentException>(delegate { M("Royalty", new LanguageFallbackEntry[] { null }); }, "null entry");
        Throws<ArgumentOutOfRangeException>(delegate { E("en", (LanguagePluralRule)99); }, "invalid rule");
        foreach (string tag in new string[] { "a", "1a", "en-", "en--US", "abcdefghi", "en-a_b", "en-123456789", "en-aaaa-aaaa-aaaa-aaaa-aaaa-aaaa-aaaa-aaaa" })
        { string t = tag; Throws<ArgumentException>(delegate { E(t, LanguagePluralRule.Other); }, "invalid tag " + t); }
        Throws<ArgumentNullException>(delegate { E(null, LanguagePluralRule.Other); }, "null tag");
        Check(E("ab-12345678", LanguagePluralRule.Other).Language == "ab-12345678", "valid tag boundary");
        List<LanguageFallbackEntry> many = new List<LanguageFallbackEntry>();
        for (int i = 0; i < 129; i++) many.Add(E("en-" + i, LanguagePluralRule.Other));
        Check(new LanguageFallbackAndPluralizationModel("Royalty", many.GetRange(0, 128)).Entries.Count == 128, "128 entries");
        Throws<ArgumentOutOfRangeException>(delegate { new LanguageFallbackAndPluralizationModel("Royalty", many); }, "129 entries");
        Dictionary<string, string> tr = new Dictionary<string, string>(); tr.Add("FR", "second"); tr.Add("EN", "first");
        Check(m.Resolve(tr) == "first", "fallback priority and case"); tr.Remove("EN"); Check(m.Resolve(tr) == "second", "fallback second"); tr.Clear(); Check(m.Resolve(tr) == null, "no translation");
        Throws<ArgumentNullException>(delegate { m.Resolve(null); }, "null translations");
        tr.Add("en", " "); Throws<ArgumentException>(delegate { m.Resolve(tr); }, "blank translation"); tr.Clear(); tr.Add("en", "a"); tr.Add("EN", "b"); Throws<ArgumentException>(delegate { m.Resolve(tr); }, "duplicate translations");
        long[] counts = { 0, 1, 2, 4, 5, 11, 12, 14, 21, 22, 111, 114, long.MaxValue };
        string[] slavic = { "many", "one", "few", "few", "many", "many", "many", "many", "one", "few", "many", "many", "many" };
        for (int i = 0; i < counts.Length; i++) Check(m.PluralCategory("RU", counts[i]) == slavic[i], "Slavic " + counts[i]);
        Check(m.PluralCategory("en", 0) == "other", "English zero"); Check(m.PluralCategory("en", 1) == "one", "English one"); Check(m.PluralCategory("en", 2) == "other", "English two");
        Check(m.PluralCategory("fr", 0) == "one", "French zero"); Check(m.PluralCategory("fr", 1) == "one", "French one"); Check(m.PluralCategory("fr", 2) == "other", "French two"); Check(m.PluralCategory("ja", long.MaxValue) == "other", "other rule");
        Throws<ArgumentOutOfRangeException>(delegate { m.PluralCategory("en", -1); }, "negative count"); Throws<ArgumentException>(delegate { m.PluralCategory("de", 1); }, "unknown language");
        Dictionary<string, string> vals = new Dictionary<string, string>(); vals.Add("name", "{literal}");
        Check(LanguageFallbackAndPluralizationModel.Format("{{{name}}}", vals) == "{{literal}}", "literal substitution and braces");
        Check(LanguageFallbackAndPluralizationModel.Format("plain", vals) == "plain", "plain format");
        foreach (string s in new string[] { "{", "}", "{}", "{bad-name}", "{missing}" }) { string t = s; Throws<FormatException>(delegate { LanguageFallbackAndPluralizationModel.Format(t, vals); }, "invalid template " + t); }
        Throws<ArgumentNullException>(delegate { LanguageFallbackAndPluralizationModel.Format(null, vals); }, "null template"); Throws<ArgumentNullException>(delegate { LanguageFallbackAndPluralizationModel.Format("", null); }, "null values");
        vals.Add("bad-name", "x"); Throws<ArgumentException>(delegate { LanguageFallbackAndPluralizationModel.Format("", vals); }, "invalid placeholder name"); vals.Remove("bad-name"); vals["name"] = null; Throws<ArgumentException>(delegate { LanguageFallbackAndPluralizationModel.Format("", vals); }, "null placeholder value");
        string xml = m.ToXml(); string digest = m.Sha256(); LanguageFallbackAndPluralizationModel round = LanguageFallbackAndPluralizationModel.FromXml(xml);
        Check(round.ToXml() == xml, "exact XML round trip"); Check(round.Dlc == m.Dlc && round.Entries.Count == m.Entries.Count, "round trip properties");
        for (int i = 0; i < entries.Length; i++) Check(round.Entries[i].Language == entries[i].Language && round.Entries[i].Rule == entries[i].Rule, "round trip entry " + i);
        Check(digest == Hash(xml) && digest.Length == 64, "independent SHA256"); Check(round.Sha256() == digest, "round trip digest");
        string altered = xml.Replace("Royalty", "Biotech"); Check(Hash(altered) != digest, "tampering differs from trusted digest"); Check(LanguageFallbackAndPluralizationModel.FromXml(altered).Sha256() != digest, "tampered model digest differs");
        Check(LanguageFallbackAndPluralizationModel.FromXml(altered).Sha256() == Hash(altered), "recomputed digest is not authentication");
        Throws<XmlException>(delegate { LanguageFallbackAndPluralizationModel.FromXml("<!DOCTYPE languageFallback [<!ENTITY x 'en'>]><languageFallback version='1' dlc='Royalty'><language tag='&x;' rule='Other'/></languageFallback>"); }, "DTD prohibited");
        Throws<ArgumentNullException>(delegate { LanguageFallbackAndPluralizationModel.FromXml(null); }, "null XML"); Throws<ArgumentException>(delegate { LanguageFallbackAndPluralizationModel.FromXml(""); }, "empty XML"); Throws<ArgumentException>(delegate { LanguageFallbackAndPluralizationModel.FromXml(new string('x', 100001)); }, "oversized XML");
        foreach (string bad in new string[] { xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("rule=\"English\"", "rule=\"english\""), xml.Replace("rule=\"English\"", "rule=\"1\""), xml.Replace("<language ", "<invalid "), xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\"") })
        { string t = bad; Throws<FormatException>(delegate { LanguageFallbackAndPluralizationModel.FromXml(t); }, "invalid XML structure"); }
        Throws<ArgumentException>(delegate { LanguageFallbackAndPluralizationModel.FromXml(xml.Replace("Royalty", "Anomaly")); }, "excluded DLC in XML");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
