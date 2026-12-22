using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class GeneSearchFilterModelTests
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

    private static GeneSearchEntry Entry(string id, string label, string description, GeneSearchCulture culture,
        GeneSearchField field, int metabolism, string prerequisite, params string[] tags)
    {
        return new GeneSearchEntry(id, label, description, culture, field, metabolism,
            prerequisite != null, prerequisite, tags);
    }

    private static List<GeneSearchEntry> Catalog()
    {
        List<GeneSearchEntry> entries = new List<GeneSearchEntry>();
        for (int i = 0; i < 300; i++)
        {
            string id = "g" + i.ToString("D3", CultureInfo.InvariantCulture);
            string prerequisite = null;
            if (i == 1) prerequisite = "g000";
            if (i == 2) prerequisite = "g001";
            string tag = "tag" + (i % 7).ToString(CultureInfo.InvariantCulture);
            entries.Add(Entry(id, "Label" + i.ToString(CultureInfo.InvariantCulture),
                "Description" + i.ToString(CultureInfo.InvariantCulture),
                (GeneSearchCulture)(1 + i % 6), (GeneSearchField)(1 + i % 4),
                i % 41 - 20, prerequisite, tag));
        }
        entries.Reverse();
        return entries;
    }

    private static GeneSearchSnapshot Snapshot(params string[] selected)
    {
        return new GeneSearchSnapshot(Catalog(), selected);
    }

    private static string ReplaceOnce(string source, string oldValue, string newValue)
    {
        int position = source.IndexOf(oldValue, StringComparison.Ordinal);
        if (position < 0) throw new InvalidOperationException("Mutation target missing: " + oldValue);
        return source.Substring(0, position) + newValue + source.Substring(position + oldValue.Length);
    }

    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</geneSearch>", StringComparison.Ordinal);
        if (start <= 0 || end < start) throw new InvalidOperationException("Invalid fixture");
        byte[] bytes = Encoding.UTF8.GetBytes(xml.Substring(start, end - start));
        StringBuilder hex = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(bytes)) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<geneSearch digest=\"" + hex.ToString() + "\">" + xml.Substring(start);
    }

    private static void MutatedReject(string xml, string before, string after, string name)
    {
        string changed = Rehash(ReplaceOnce(xml, before, after));
        Reject(delegate { GeneSearchXml.Deserialize(changed); }, name);
    }

    private static void SearchTests(GeneSearchSnapshot snapshot)
    {
        for (int culture = 0; culture <= 6; culture++)
        for (int field = 0; field <= 4; field++)
        for (int minimum = -20; minimum <= 20; minimum++)
        {
            int maximum = Math.Min(20, minimum + 4);
            ReadOnlyCollection<GeneSearchEntry> actual = GeneSearchModel.SearchAll(snapshot,
                (GeneSearchCulture)culture, (GeneSearchField)field, minimum, maximum);
            List<string> expected = new List<string>();
            foreach (GeneSearchEntry gene in snapshot.Catalog)
                if ((culture == 0 || (int)gene.Culture == culture) && (field == 0 || (int)gene.Field == field)
                    && gene.Metabolism >= minimum && gene.Metabolism <= maximum) expected.Add(gene.Id);
            bool equal = actual.Count == expected.Count;
            for (int i = 0; equal && i < expected.Count; i++) equal = actual[i].Id == expected[i];
            Check(equal, "filter combinations");
        }
        string[] keywords = { "G001", "label22", "DESCRIPTION101", "TaG3", "absent" };
        foreach (string keyword in keywords)
        {
            List<string> expected = new List<string>();
            foreach (GeneSearchEntry gene in snapshot.Catalog)
            {
                bool match = gene.Id.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                    || gene.Label.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                    || gene.Description.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
                foreach (string tag in gene.ExclusionTags)
                    if (tag.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0) match = true;
                if (match) expected.Add(gene.Id);
            }
            ReadOnlyCollection<GeneSearchEntry> actual = GeneSearchModel.Search(snapshot, GeneSearchCulture.All,
                GeneSearchField.All, -20, 20, keyword);
            bool equal = actual.Count == expected.Count;
            for (int i = 0; equal && i < expected.Count; i++) equal = actual[i].Id == expected[i];
            Check(equal, "keyword " + keyword);
        }
        Check(GeneSearchModel.SearchAll(snapshot, GeneSearchCulture.All, GeneSearchField.All, -20, 20).Count == 300, "all genes");
        Check(GeneSearchModel.SearchAll(snapshot, GeneSearchCulture.All, GeneSearchField.All, -20, -20).Count == 8, "minimum inclusive");
        Check(GeneSearchModel.SearchAll(snapshot, GeneSearchCulture.All, GeneSearchField.All, 20, 20).Count == 7, "maximum inclusive");
        Reject(delegate { GeneSearchModel.SearchAll(null, GeneSearchCulture.All, GeneSearchField.All, -20, 20); }, "null search snapshot");
        Reject(delegate { GeneSearchModel.SearchAll(snapshot, (GeneSearchCulture)99, GeneSearchField.All, -20, 20); }, "bad search culture");
        Reject(delegate { GeneSearchModel.SearchAll(snapshot, GeneSearchCulture.All, (GeneSearchField)(-1), -20, 20); }, "bad search field");
        Reject(delegate { GeneSearchModel.SearchAll(snapshot, GeneSearchCulture.All, GeneSearchField.All, -21, 20); }, "search below minimum");
        Reject(delegate { GeneSearchModel.SearchAll(snapshot, GeneSearchCulture.All, GeneSearchField.All, -20, 21); }, "search above maximum");
        Reject(delegate { GeneSearchModel.SearchAll(snapshot, GeneSearchCulture.All, GeneSearchField.All, 1, 0); }, "search reversed");
        Reject(delegate { GeneSearchModel.Search(snapshot, GeneSearchCulture.All, GeneSearchField.All, -20, 20, null); }, "null keyword");
        Reject(delegate { GeneSearchModel.Search(snapshot, GeneSearchCulture.All, GeneSearchField.All, -20, 20, ""); }, "empty keyword");
    }

    private static void EvaluationTests()
    {
        int[] expected = { 225, 225, 200, 175, 150, 125, 100, 90, 80, 70, 60, 50, 50 };
        for (int i = -6; i <= 6; i++) Check(GeneSearchModel.FoodPercent(i) == expected[i + 6], "food " + i);
        Check(GeneSearchModel.FoodPercent(Int32.MinValue) == 225, "food min integer");
        Check(GeneSearchModel.FoodPercent(Int32.MaxValue) == 50, "food max integer");
        GeneSearchEvaluation empty = GeneSearchModel.Evaluate(Snapshot());
        Check(empty.IsValid && empty.TotalMetabolism == 0 && empty.FoodPercent == 100, "empty evaluation");
        GeneSearchEvaluation missing = GeneSearchModel.Evaluate(Snapshot("g002"));
        Check(!missing.IsValid && missing.MissingPrerequisites.Count == 1
            && missing.MissingPrerequisites[0].GeneId == "g002" && missing.MissingPrerequisites[0].RequiredId == "g001", "missing immediate prerequisite");
        GeneSearchEvaluation chain = GeneSearchModel.Evaluate(Snapshot("g002", "g001", "g000"));
        Check(chain.IsValid && chain.TotalMetabolism == -57 && chain.FoodPercent == 225, "complete chain");
        GeneSearchEvaluation conflict = GeneSearchModel.Evaluate(Snapshot("g007", "g000"));
        Check(!conflict.IsValid && conflict.Conflicts.Count == 1 && conflict.Conflicts[0].FirstId == "g000"
            && conflict.Conflicts[0].SecondId == "g007" && conflict.Conflicts[0].Tag == "tag0", "conflict details");
        List<GeneSearchEntry> genes = Catalog();
        genes[299] = Entry("g000", "a", "b", GeneSearchCulture.Forge, GeneSearchField.Metabolism, 0, null, "Shared");
        genes[292] = Entry("g007", "a", "b", GeneSearchCulture.Forge, GeneSearchField.Metabolism, 0, null, "shared");
        Check(GeneSearchModel.Evaluate(new GeneSearchSnapshot(genes, new string[] { "g000", "g007" })).Conflicts.Count == 1, "case insensitive conflict");
        Reject(delegate { GeneSearchModel.Evaluate(null); }, "null evaluate");
    }

    private static void InputTests()
    {
        GeneSearchCulture c = GeneSearchCulture.Forge; GeneSearchField f = GeneSearchField.Metabolism;
        Reject(delegate { Entry(null, "a", "b", c, f, 0, null); }, "null id");
        Reject(delegate { Entry("", "a", "b", c, f, 0, null); }, "empty id");
        Reject(delegate { Entry(" a", "a", "b", c, f, 0, null); }, "untrimmed id");
        Reject(delegate { Entry(new string('a', 129), "a", "b", c, f, 0, null); }, "id too long");
        Reject(delegate { Entry("a", null, "b", c, f, 0, null); }, "null label");
        Reject(delegate { Entry("a", " ", "b", c, f, 0, null); }, "blank label");
        Reject(delegate { Entry("a", new string('a', 513), "b", c, f, 0, null); }, "label too long");
        Reject(delegate { Entry("a", "a", "", c, f, 0, null); }, "empty description");
        Reject(delegate { Entry("a", "a", new string('a', 4097), c, f, 0, null); }, "description too long");
        Reject(delegate { Entry("a", "a", "\u0001", c, f, 0, null); }, "invalid XML character");
        Reject(delegate { Entry("a", "a", "b", GeneSearchCulture.All, f, 0, null); }, "all culture entry");
        Reject(delegate { Entry("a", "a", "b", (GeneSearchCulture)7, f, 0, null); }, "invalid culture entry");
        Reject(delegate { Entry("a", "a", "b", c, GeneSearchField.All, 0, null); }, "all field entry");
        Reject(delegate { Entry("a", "a", "b", c, (GeneSearchField)5, 0, null); }, "invalid field entry");
        Reject(delegate { Entry("a", "a", "b", c, f, -21, null); }, "entry metabolism low");
        Reject(delegate { Entry("a", "a", "b", c, f, 21, null); }, "entry metabolism high");
        Reject(delegate { Entry("a", "a", "b", c, f, 0, "a"); }, "self prerequisite");
        Reject(delegate { new GeneSearchEntry("a", "a", "b", c, f, 0, true, null, new string[0]); }, "null required prerequisite");
        Reject(delegate { new GeneSearchEntry("a", "a", "b", c, f, 0, false, "b", new string[0]); }, "unexpected prerequisite");
        Reject(delegate { new GeneSearchEntry("a", "a", "b", c, f, 0, false, null, null); }, "null tags");
        Reject(delegate { Entry("a", "a", "b", c, f, 0, null, "x", "X"); }, "duplicate tags");
        Reject(delegate { Entry("a", "a", "b", c, f, 0, null, ""); }, "empty tag");
        Reject(delegate { Entry("a", "a", "b", c, f, 0, null, new string[65]); }, "too many or invalid tags");
        List<string> tags = new List<string>(); for (int i = 0; i < 65; i++) tags.Add("t" + i.ToString(CultureInfo.InvariantCulture));
        Reject(delegate { Entry("a", "a", "b", c, f, 0, null, tags.ToArray()); }, "too many valid tags");
        tags.RemoveAt(64); Check(Entry(new string('a', 128), new string('b', 512), new string('c', 4096), c, f, -20, null, tags.ToArray()).ExclusionTags.Count == 64, "text and tag upper bounds");
        Check(Entry("a", "b", "c", c, f, 20, null, "z", "A").ExclusionTags[0] == "A", "tags canonical order");
        string unsupported = "Ano" + "maly";
        Reject(delegate { Entry(unsupported, "a", "b", c, f, 0, null); }, "unsupported id");
        Reject(delegate { Entry("a", "a", "b", c, f, 0, null, unsupported); }, "unsupported tag");
        Reject(delegate { new GeneSearchSnapshot(null, new string[0]); }, "null catalog");
        Reject(delegate { new GeneSearchSnapshot(Catalog(), null); }, "null selections");
        List<GeneSearchEntry> shortCatalog = Catalog(); shortCatalog.RemoveAt(0);
        Reject(delegate { new GeneSearchSnapshot(shortCatalog, new string[0]); }, "299 genes");
        List<GeneSearchEntry> longCatalog = Catalog(); longCatalog.Add(Entry("extra", "a", "b", c, f, 0, null));
        Reject(delegate { new GeneSearchSnapshot(longCatalog, new string[0]); }, "301 genes");
        List<GeneSearchEntry> duplicates = Catalog(); duplicates[0] = duplicates[1];
        Reject(delegate { new GeneSearchSnapshot(duplicates, new string[0]); }, "duplicate gene");
        List<GeneSearchEntry> nullGene = Catalog(); nullGene[0] = null;
        Reject(delegate { new GeneSearchSnapshot(nullGene, new string[0]); }, "null gene");
        Reject(delegate { Snapshot("g000", "g000"); }, "duplicate selection");
        Reject(delegate { Snapshot("unknown"); }, "unknown selection");
        Reject(delegate { Snapshot(""); }, "empty selection");
        Reject(delegate { Snapshot((string)null); }, "null selection");
        List<GeneSearchEntry> missing = Catalog(); missing[299] = Entry("g000", "a", "b", c, f, 0, "unknown");
        Reject(delegate { new GeneSearchSnapshot(missing, new string[0]); }, "unknown prerequisite");
        List<GeneSearchEntry> cyclic = Catalog(); cyclic[299] = Entry("g000", "a", "b", c, f, 0, "g002");
        Reject(delegate { new GeneSearchSnapshot(cyclic, new string[0]); }, "cyclic prerequisite");
        Reject(delegate { GeneSearchXml.Serialize(null); }, "null serialize");
        Reject(delegate { GeneSearchXml.Digest(null); }, "null digest");
        Reject(delegate { GeneSearchXml.Deserialize(null); }, "null XML");
        Reject(delegate { GeneSearchXml.Deserialize(""); }, "empty XML");
    }

    private static void XmlTests()
    {
        GeneSearchSnapshot original = Snapshot("g002", "g000", "g007");
        string xml = GeneSearchXml.Serialize(original);
        GeneSearchSnapshot restored = GeneSearchXml.Deserialize(xml);
        Check(xml == GeneSearchXml.Serialize(restored), "exact XML round trip");
        Check(GeneSearchXml.Digest(original) == GeneSearchXml.Digest(restored), "round trip digest");
        Check(original.Catalog.Count == restored.Catalog.Count && original.SelectedIds.Count == restored.SelectedIds.Count, "round trip counts");
        for (int i = 0; i < original.Catalog.Count; i++)
        {
            GeneSearchEntry a = original.Catalog[i]; GeneSearchEntry b = restored.Catalog[i];
            bool equal = a.Id == b.Id && a.Label == b.Label && a.Description == b.Description && a.Culture == b.Culture
                && a.Field == b.Field && a.Metabolism == b.Metabolism && a.PrerequisiteId == b.PrerequisiteId
                && a.ExclusionTags.Count == b.ExclusionTags.Count;
            for (int j = 0; equal && j < a.ExclusionTags.Count; j++) equal = a.ExclusionTags[j] == b.ExclusionTags[j];
            Check(equal, "round trip gene " + i.ToString(CultureInfo.InvariantCulture));
        }
        for (int i = 0; i < original.SelectedIds.Count; i++) Check(original.SelectedIds[i] == restored.SelectedIds[i], "round trip selection");
        Check(Rehash(xml) == xml, "independent digest");
        List<GeneSearchEntry> specialCatalog = Catalog();
        specialCatalog[299] = Entry("g000", "A & <B> \"C\"", "Line\nTwo & more", GeneSearchCulture.Starmound,
            GeneSearchField.BodyFrame, 20, null, "z&z", "A<tag>");
        GeneSearchSnapshot special = new GeneSearchSnapshot(specialCatalog, new string[] { "g002", "g000" });
        string specialXml = GeneSearchXml.Serialize(special);
        GeneSearchSnapshot specialRestored = GeneSearchXml.Deserialize(specialXml);
        Check(specialXml == GeneSearchXml.Serialize(specialRestored), "escaped XML exact round trip");
        Check(specialRestored.Catalog[0].Label == "A & <B> \"C\"" && specialRestored.Catalog[0].Description == "Line\nTwo & more"
            && specialRestored.Catalog[0].ExclusionTags[0] == "A<tag>" && specialRestored.Catalog[0].ExclusionTags[1] == "z&z", "escaped fields restored");
        Reject(delegate { GeneSearchXml.Deserialize(ReplaceOnce(xml, "Label0", "Changed")); }, "digest mismatch");
        string validEdit = Rehash(ReplaceOnce(xml, "Label0", "Changed"));
        Check(GeneSearchXml.Deserialize(validEdit).Catalog[0].Label == "Changed", "valid rehashed edit accepted");
        MutatedReject(xml, "culture=\"1\"", "culture=\"0\"", "rehashed invalid culture");
        MutatedReject(xml, "field=\"1\"", "field=\"99\"", "rehashed invalid field");
        MutatedReject(xml, "metabolism=\"-20\"", "metabolism=\"-21\"", "rehashed invalid metabolism");
        MutatedReject(xml, "metabolism=\"-20\"", "metabolism=\"-020\"", "rehashed noncanonical integer");
        MutatedReject(xml, "id=\"g000\"", "id=\"\"", "rehashed empty id");
        MutatedReject(xml, "label=\"Label0\"", "label=\"\"", "rehashed empty label");
        MutatedReject(xml, "id=\"g000\"", "id=\"g001\"", "rehashed duplicate gene");
        MutatedReject(xml, "prerequisite=\"g000\"", "prerequisite=\"unknown\"", "rehashed missing prerequisite");
        MutatedReject(xml, "prerequisite=\"g000\"", "prerequisite=\"g001\"", "rehashed self prerequisite");
        MutatedReject(xml, "<tag value=\"tag0\" />", "<tag value=\"tag0\" /><tag value=\"TAG0\" />", "rehashed duplicate tags");
        MutatedReject(xml, "<tag value=\"tag0\" />", "<tag value=\"\" />", "rehashed empty tag");
        MutatedReject(xml, "<tag value=\"tag0\" />", "<other value=\"tag0\" />", "rehashed unknown element");
        MutatedReject(xml, "<tag value=\"tag0\" />", "<tag value=\"tag0\" extra=\"1\" />", "rehashed extra attribute");
        MutatedReject(xml, "<catalog>", "<catalog extra=\"1\">", "rehashed extra section attribute");
        string wrongSection = ReplaceOnce(xml, "</catalog><selected>", "</catalog><other>");
        wrongSection = ReplaceOnce(wrongSection, "</selected>", "</other>");
        string rehashedWrongSection = Rehash(wrongSection);
        Reject(delegate { GeneSearchXml.Deserialize(rehashedWrongSection); }, "rehashed wrong section");
        MutatedReject(xml, "<selected><gene id=\"g000\" />", "<selected><gene id=\"missing\" />", "rehashed unknown selection");
        MutatedReject(xml, "<selected><gene id=\"g000\" />", "<selected><gene id=\"g000\" /><gene id=\"g000\" />", "rehashed duplicate selection");
        MutatedReject(xml, "<selected>", "<selected> ", "rehashed unexpected text");
        string unsupported = "Ano" + "maly";
        MutatedReject(xml, "Label0", unsupported, "rehashed unsupported content");
        Reject(delegate { GeneSearchXml.Deserialize("<!DOCTYPE geneSearch [<!ENTITY x 'test'>]>" + xml); }, "DTD injection");
        Reject(delegate { GeneSearchXml.Deserialize("<!DOCTYPE geneSearch SYSTEM 'file:///nonexistent'><geneSearch />"); }, "external DTD injection");
        Reject(delegate { GeneSearchXml.Deserialize("<broken>"); }, "malformed XML");
    }

    public static int Main()
    {
        try { GeneSearchSnapshot snapshot = Snapshot(); SearchTests(snapshot); EvaluationTests(); InputTests(); XmlTests(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("GeneSearchFilterModelTests: " + passed.ToString(CultureInfo.InvariantCulture)
            + " passed, " + failed.ToString(CultureInfo.InvariantCulture) + " failed");
        return failed == 0 ? 0 : 1;
    }
}
