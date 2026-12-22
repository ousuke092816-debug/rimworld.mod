using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class LocalizationCompletenessContractModelTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
    }

    private static LocalizationContractField Field(string key, string path, int mask, string en, string ja)
    { return new LocalizationContractField(key, path, mask, en, ja); }

    private static LocalizationCompletenessContractModel Model(params LocalizationContractField[] fields)
    { return new LocalizationCompletenessContractModel(fields, LocalizationCompletenessContractModel.StandardRules()); }

    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<contract", StringComparison.Ordinal);
        int end = xml.LastIndexOf("</contract>", StringComparison.Ordinal) + "</contract>".Length;
        if (start < 0 || end < start) throw new Exception("Invalid test fixture");
        string payload = xml.Substring(start, end - start);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder digest = new StringBuilder();
        foreach (byte b in hash) digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<snapshot sha256=\"" + digest + "\">" + payload + "</snapshot>";
    }

    private static void MutatedReject(string xml, string before, string after, string name)
    {
        Check(xml.Contains(before), name + " fixture");
        string changed = Rehash(xml.Replace(before, after));
        Reject(delegate { LocalizationCompletenessContractModel.FromXml(changed); }, name);
    }

    private static void TestMasksAndCoverage()
    {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>();
            for (int bit = 0; bit < 4; bit++) if ((mask & (1 << bit)) != 0) selected.Add(dlcs[bit]);
            Check(LocalizationCompletenessContractModel.DlcMask(selected) == mask, "DLC mask " + mask);
        }
        List<LocalizationContractField> fields = new List<LocalizationContractField>();
        for (int i = 0; i < 16; i++) fields.Add(Field("key" + i.ToString("D2"), "label", i, "text", "星墓"));
        LocalizationCompletenessContractModel model = new LocalizationCompletenessContractModel(fields, LocalizationCompletenessContractModel.StandardRules());
        IList<LocalizationContractCoverage> coverage = model.Evaluate();
        string[] names = { "Base", "Royalty", "Ideology", "Biotech", "Odyssey", "All-4-DLC" };
        int[] masks = { 0, 1, 2, 4, 8, 15 };
        Check(coverage.Count == 6, "six configurations");
        for (int i = 0; i < masks.Length; i++)
        {
            int expected = 0;
            for (int j = 0; j < 16; j++) if ((j & masks[i]) == j) expected++;
            Check(coverage[i].Configuration == names[i], "configuration " + i);
            Check(coverage[i].Total == expected, "total " + i);
            Check(coverage[i].EnglishPresent == expected && coverage[i].JapanesePresent == expected, "present " + i);
            Check(coverage[i].EnglishPercent == 100m && coverage[i].JapanesePercent == 100m, "percent " + i);
            Check(coverage[i].Passed && coverage[i].Issues.Count == 0, "pass " + i);
        }
        LocalizationContractCoverage empty = Model(Field("only", "label", 15, "A", "B")).Evaluate()[0];
        Check(empty.Total == 0 && empty.EnglishPercent == 0m && empty.JapanesePercent == 0m && !empty.Passed, "empty configuration");
        LocalizationCompletenessContractModel partial = Model(Field("a", "label", 0, null, "星塚"), Field("b", "description", 0, "ok", null), Field("c", "tools.0.label", 0, "ok", "铁树"));
        LocalizationContractCoverage report = partial.Evaluate()[0];
        Check(report.Total == 3 && report.EnglishPresent == 2 && report.JapanesePresent == 2 && !report.Passed, "partial counts");
        Check(report.EnglishPercent == 200m / 3m && report.JapanesePercent == 200m / 3m, "partial percentages");
        Check(report.Issues.Count == 4, "issue count");
        Check(report.Issues[0].Key == "a" && report.Issues[0].Field == "label" && report.Issues[0].Language == "English" && report.Issues[0].Code == "Missing" && report.Issues[0].Pattern == "", "missing issue fields");
        Check(report.Issues[1].Language == "Japanese" && report.Issues[1].Code == "Terminology" && report.Issues[1].Pattern == "星塚", "terminology issue");
        Check(report.Issues[2].Key == "b" && report.Issues[2].Language == "Japanese" && report.Issues[2].Code == "Missing", "Japanese missing");
        Check(report.Issues[3].Key == "c" && report.Issues[3].Code == "Simplified" && report.Issues[3].Pattern == "铁树", "simplified issue");
        string[] paths = { "label", "description", "stages.0.label", "tools.1.power", "letterLabel", "letterText" };
        foreach (string path in paths) Check(Field("k", path, 0, "a", "b").Field == path, "valid path " + path);
        Check(Field("k", "label", 0, null, null).English == null, "null translations allowed");
        Check(Field("k", "label", 15, "a\r\nb", "c\rd").English == "a\nb", "newline normalization");
        IList<LocalizationContractRule> seeds = LocalizationCompletenessContractModel.StandardRules();
        Check(seeds.Count == 5, "seed rule count");
        for (int i = 0; i < seeds.Count; i++)
        {
            LocalizationContractRule rule = seeds[i];
            LocalizationContractCoverage japanese = Model(Field("k", "label", 0, "ok", rule.Pattern)).Evaluate()[0];
            Check(japanese.Issues.Count == 1 && japanese.Issues[0].Code == rule.Kind && japanese.Issues[0].Pattern == rule.Pattern, "Japanese seed " + i);
            LocalizationContractCoverage english = Model(Field("k", "label", 0, rule.Pattern, "ok")).Evaluate()[0];
            int expectedIssues = rule.Kind == "Terminology" ? 1 : 0;
            Check(english.Issues.Count == expectedIssues && english.Passed == (expectedIssues == 0), "English seed " + i);
            Check(Model(Field("k", "label", 0, "ok", rule.Replacement)).Evaluate()[0].Passed, "canonical replacement " + i);
        }
        Check(model.Fields.IsReadOnly && model.Rules.IsReadOnly && coverage.IsReadOnly && report.Issues.IsReadOnly, "read-only collections");
    }

    private static void TestInvalidInputs()
    {
        Reject(delegate { LocalizationCompletenessContractModel.DlcMask(null); }, "null DLC collection");
        Reject(delegate { LocalizationCompletenessContractModel.DlcMask(new string[] { null }); }, "null DLC name");
        Reject(delegate { LocalizationCompletenessContractModel.DlcMask(new string[] { "" }); }, "empty DLC name");
        Reject(delegate { LocalizationCompletenessContractModel.DlcMask(new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { LocalizationCompletenessContractModel.DlcMask(new string[] { "royalty" }); }, "unsupported DLC");
        Reject(delegate { LocalizationCompletenessContractModel.DlcMask(new string[] { "Ano" + "maly" }); }, "excluded DLC");
        Reject(delegate { Field(null, "label", 0, "a", "b"); }, "null key");
        Reject(delegate { Field("", "label", 0, "a", "b"); }, "empty key");
        Reject(delegate { Field(" k", "label", 0, "a", "b"); }, "untrimmed key");
        Reject(delegate { Field("k\0x", "label", 0, "a", "b"); }, "NUL key");
        Reject(delegate { Field("k", null, 0, "a", "b"); }, "null path");
        Reject(delegate { Field("k", "", 0, "a", "b"); }, "empty path");
        Reject(delegate { Field("k", "unknown", 0, "a", "b"); }, "unsupported path");
        Reject(delegate { Field("k", "stages..label", 0, "a", "b"); }, "empty path segment");
        Reject(delegate { Field("k", "label.", 0, "a", "b"); }, "trailing dot");
        Reject(delegate { Field("k", "label", -1, "a", "b"); }, "mask below minimum");
        Reject(delegate { Field("k", "label", 16, "a", "b"); }, "mask above maximum");
        Reject(delegate { Field("k", "label", 0, "", "b"); }, "empty English");
        Reject(delegate { Field("k", "label", 0, "a", " "); }, "blank Japanese");
        Reject(delegate { Field("k", "label", 0, "a", "Ano" + "maly"); }, "excluded text");
        Reject(delegate { new LocalizationContractRule(null, "x", "y"); }, "null rule kind");
        Reject(delegate { new LocalizationContractRule("Other", "x", "y"); }, "invalid rule kind");
        Reject(delegate { new LocalizationContractRule("Simplified", "", "y"); }, "empty pattern");
        Reject(delegate { new LocalizationContractRule("Terminology", "x", null); }, "null replacement");
        Reject(delegate { new LocalizationContractRule("Terminology", "x", "x"); }, "identical replacement");
        LocalizationContractField f = Field("k", "label", 0, "a", "b");
        IList<LocalizationContractRule> rules = LocalizationCompletenessContractModel.StandardRules();
        Reject(delegate { new LocalizationCompletenessContractModel(null, rules); }, "null inventory");
        Reject(delegate { new LocalizationCompletenessContractModel(new LocalizationContractField[0], rules); }, "empty inventory");
        Reject(delegate { new LocalizationCompletenessContractModel(new LocalizationContractField[] { null }, rules); }, "null inventory item");
        Reject(delegate { new LocalizationCompletenessContractModel(new LocalizationContractField[] { f, f }, rules); }, "duplicate field");
        Reject(delegate { new LocalizationCompletenessContractModel(new LocalizationContractField[] { f }, null); }, "null rules");
        Reject(delegate { new LocalizationCompletenessContractModel(new LocalizationContractField[] { f }, new LocalizationContractRule[0]); }, "empty rules");
        Reject(delegate { new LocalizationCompletenessContractModel(new LocalizationContractField[] { f }, new LocalizationContractRule[] { null }); }, "null rule");
        Reject(delegate { new LocalizationCompletenessContractModel(new LocalizationContractField[] { f }, new LocalizationContractRule[] { rules[0], rules[0], rules[3] }); }, "duplicate rule");
        Reject(delegate { new LocalizationCompletenessContractModel(new LocalizationContractField[] { f }, new LocalizationContractRule[] { rules[0] }); }, "missing rule kind");
        Reject(delegate { LocalizationCompletenessContractModel.FromXml(null); }, "null XML");
        Reject(delegate { LocalizationCompletenessContractModel.FromXml(""); }, "empty XML");
    }

    private static void TestXml()
    {
        LocalizationCompletenessContractModel model = Model(Field("z", "description", 15, "A & B", "星墓"), Field("a", "label", 0, "first", "鉄樹"), Field("a", "tools.0.label", 8, null, "炉"));
        string xml = model.ToXml();
        LocalizationCompletenessContractModel copy = LocalizationCompletenessContractModel.FromXml(xml);
        Check(copy.ToXml() == xml && copy.Sha256 == model.Sha256, "exact XML round trip");
        Check(copy.Fields.Count == model.Fields.Count && copy.Rules.Count == model.Rules.Count, "round trip counts");
        for (int i = 0; i < model.Fields.Count; i++)
        {
            LocalizationContractField a = model.Fields[i]; LocalizationContractField b = copy.Fields[i];
            Check(a.Key == b.Key && a.Field == b.Field && a.RequiredDlcMask == b.RequiredDlcMask && a.English == b.English && a.Japanese == b.Japanese, "round trip field " + i);
        }
        for (int i = 0; i < model.Rules.Count; i++)
            Check(model.Rules[i].Kind == copy.Rules[i].Kind && model.Rules[i].Pattern == copy.Rules[i].Pattern && model.Rules[i].Replacement == copy.Rules[i].Replacement, "round trip rule " + i);
        Check(xml == Model(Field("a", "tools.0.label", 8, null, "炉"), Field("a", "label", 0, "first", "鉄樹"), Field("z", "description", 15, "A & B", "星墓")).ToXml(), "deterministic sorting");
        MutatedReject(xml, "version=\"1\"", "version=\"2\"", "version mutation");
        MutatedReject(xml, "<contract version=\"1\"", "<contract extra=\"1\" version=\"1\"", "extra contract attribute");
        MutatedReject(xml, "key=\"a\"", "key=\"\"", "empty key attribute");
        MutatedReject(xml, "path=\"label\"", "path=\"unsupported\"", "invalid path attribute");
        MutatedReject(xml, "mask=\"15\"", "mask=\"16\"", "out of range mask");
        MutatedReject(xml, "mask=\"15\"", "mask=\"015\"", "noncanonical mask");
        MutatedReject(xml, "<english>first</english>", "<english>first</english><english>second</english>", "duplicate translation element");
        MutatedReject(xml, "<english>first</english>", "<unknown>first</unknown>", "unknown translation element");
        MutatedReject(xml, "<english>first</english>", "<english><nested>first</nested></english>", "nested translation element");
        MutatedReject(xml, "<english>first</english>", "<english extra=\"1\">first</english>", "translation attribute");
        MutatedReject(xml, "<english>first</english>", "<english></english>", "empty translation");
        MutatedReject(xml, "<english>first</english>", "<english>Ano" + "maly</english>", "excluded translation");
        MutatedReject(xml, "kind=\"Simplified\"", "kind=\"Unknown\"", "rule kind");
        MutatedReject(xml, "</contract>", "<unknown /></contract>", "unknown contract element");
        Reject(delegate { LocalizationCompletenessContractModel.FromXml(xml.Replace("first", "changed")); }, "unhashed change");
        Reject(delegate { LocalizationCompletenessContractModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x SYSTEM 'file:///C:/not-read'>]>" + xml); }, "external DTD");
        Reject(delegate { LocalizationCompletenessContractModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'bad'>]>" + xml); }, "internal DTD");
        string validEdit = Rehash(xml.Replace("<english>first</english>", "<english>changed</english>"));
        Check(LocalizationCompletenessContractModel.FromXml(validEdit).ToXml() == validEdit, "valid rehashed edit is accepted");
    }

    public static int Main()
    {
        try { TestMasksAndCoverage(); TestInvalidInputs(); TestXml(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Assertions: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
