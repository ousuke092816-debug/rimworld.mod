using System;
using System.Collections.Generic;
using System.Diagnostics;
using Inheritance.World;

namespace Inheritance.PureTests.Imported
{
internal static class CulturalChronicleTests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch58A", delegate { Inheritance.PureTests.PureAssert.AreEqual(0, RunIsolated()); }); }

    private static int checks;
    private static void Check(bool value, string name) { checks++; if (!value) throw new Exception("Failed: " + name); }
    private static void Reject(Action action, string name)
    {
        bool rejected = false;
        try { action(); } catch (ArgumentException) { rejected = true; } catch (FormatException) { rejected = true; }
        Check(rejected, name);
    }
    private static void BadXml(string xml) { CulturalChronicleXmlCodec.Read(xml); }
    public static int RunIsolated()
    {
        Stopwatch watch = Stopwatch.StartNew();
        CulturalChronicleAndLegacyModel a = new CulturalChronicleAndLegacyModel();
        CulturalChronicleAndLegacyModel b = new CulturalChronicleAndLegacyModel();
        string empty = CulturalChronicleXmlCodec.Write(a);
        Check(CulturalChronicleXmlCodec.Read(empty).StateDigest == a.StateDigest, "empty roundtrip");
        for (int i = 0; i < 9; i++)
        {
            string nation = i % 2 == 0 ? "Nation & <b>" : "Other";
            string culture = i % 3 == 0 ? "文化" : "Culture";
            ChronicleEntry entry = a.Append(i / 2, (ChronicleCategory)i, nation, culture, "City <tag> " + i, "detail & \"quote\"\r\n");
            ChronicleEntry copy = b.Append(i / 2, (ChronicleCategory)i, nation, culture, "City <tag> " + i, "detail & \"quote\"\r\n");
            Check(entry.EntryHash == copy.EntryHash && entry.EntryHash.Length == 64, "deterministic hash");
            Check(entry.PreviousHash == (i == 0 ? CulturalChronicleAndLegacyModel.GenesisHash : a.Entries[i - 1].EntryHash), "chain");
            string en = CulturalChronicleNarrative.RenderEnglish(entry);
            string ja = CulturalChronicleNarrative.RenderJapanese(entry);
            Check(en.Contains("City &lt;tag&gt; " + i) && ja.Contains("City &lt;tag&gt; " + i), "bilingual subject and escaping");
            Check(en.Contains("detail &amp;") && ja.Contains("detail &amp;"), "bilingual detail");
            Check(a.Memorialize(i + 1).RenderEnglish() == en && a.Memorialize(i + 1).RenderJapanese() == ja, "monument parity");
        }
        Check(a.StateDigest == b.StateDigest, "deterministic state");
        Check(a.Query("Other", null, null, 1, 2).Count == 2 && a.Query("Other", null, null, 1, 2)[0].Sequence == 4, "filtered paging");
        Check(a.Query(null, "文化", null, 0, 100).Count == 3, "culture filter");
        Check(a.Query(null, null, ChronicleCategory.RelicRecovered, 0, 10)[0].Sequence == 6, "category filter");
        Check(a.Query(null, null, null, Int32.MaxValue, 10).Count == 0 && a.Query(null, null, null, 0, 0).Count == 0, "page boundaries");
        bool immutable = false;
        try { a.Entries.Clear(); } catch (NotSupportedException) { immutable = true; }
        Check(immutable && a.Entries.Count == 9, "read only entries");
        Reject(delegate { a.Append(0, ChronicleCategory.Founding, "N", "C", "S", ""); }, "tick order");
        Reject(delegate { a.Append(5, (ChronicleCategory)99, "N", "C", "S", ""); }, "invalid category");
        Reject(delegate { a.Append(5, ChronicleCategory.Founding, "N", "C", "S", "\u0001"); }, "invalid characters");
        Reject(delegate { a.Append(5, ChronicleCategory.Founding, " ", "C", "S", ""); }, "empty nation");
        Reject(delegate { a.Query(null, null, null, -1, 1); }, "invalid page");
        Reject(delegate { a.Memorialize(0); }, "unknown monument");
        Check(a.Entries.Count == 9, "failed append is atomic");
        string xml = CulturalChronicleXmlCodec.Write(a);
        CulturalChronicleAndLegacyModel loaded = CulturalChronicleXmlCodec.Read(xml);
        Check(CulturalChronicleXmlCodec.Write(loaded) == xml && loaded.StateDigest == a.StateDigest, "xml roundtrip");
        Check(loaded.Entries[0].Detail == a.Entries[0].Detail, "attribute newlines");
        Check(loaded.Append(5, ChronicleCategory.Founding, "N", "C", "S", "").PreviousHash == a.Entries[8].EntryHash, "continuation");
        Reject(delegate { BadXml(xml.Replace("Nation &amp;", "Changed &amp;")); }, "field tampering");
        Reject(delegate { BadXml(xml.Replace("sequence=\"1\"", "sequence=\"01\"")); }, "noncanonical number");
        Reject(delegate { BadXml(xml.Replace("category=\"Founding\"", "category=\"0\"")); }, "numeric category");
        Reject(delegate { BadXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { BadXml(xml.Replace("<entry ", "<entry extra=\"x\" ")); }, "unknown attribute");
        Reject(delegate { BadXml(xml.Replace("<entry ", "<!-- comment --><entry ")); }, "comment");
        Reject(delegate { BadXml("<!DOCTYPE chronicle [<!ENTITY x SYSTEM 'file:///missing'>]>" + xml); }, "dtd");
        Reject(delegate { BadXml(xml.Replace("<entry ", "<other ")); }, "unknown element");
        Reject(delegate { BadXml(xml.Replace("digest=\"", "digest=\"a")); }, "state digest");
        Reject(delegate { BadXml(xml.Replace("previousHash=\"", "previousHash=\"a")); }, "chain corruption");
        Reject(delegate { BadXml(xml.Replace("entryHash=\"", "entryHash=\"a")); }, "entry hash corruption");
        watch.Stop();
        Console.WriteLine("Batch 58A: {0} checks passed in {1} ms", checks, watch.ElapsedMilliseconds);
        return 0;
    }
}

}
