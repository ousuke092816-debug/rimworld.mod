using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Inheritance.World;

public static class HistoricalChronicleTimelineIndexModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static HistoricalChronicleEvent E(string id, long tick, int gen, string cat, string title, string dlc) { return new HistoricalChronicleEvent(id, tick, gen, cat, title, dlc); }
    static HistoricalChronicleFilter F(long? min, long? max, int? gen, string cat, string dlc, string text) { return new HistoricalChronicleFilter(min, max, gen, cat, dlc, text); }
    static string Rehash(string xml) {
        string raw = Regex.Replace(xml, " sha256=\"[^\"]*\"", "", RegexOptions.None);
        byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
        StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2"));
        return xml.Replace(Regex.Match(xml, "sha256=\"[^\"]*\"").Value, "sha256=\"" + b + "\"");
    }
    public static int Main() {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        List<HistoricalChronicleEvent> list = new List<HistoricalChronicleEvent>();
        for (int i = 0; i < 4; i++) list.Add(E("id" + i, i * 10, i % 2, i % 2 == 0 ? "A" : "B", "Title " + i, dlcs[i]));
        list.Add(E("aa", 10, 1, "B", "Special & <title>", "Royalty"));
        HistoricalChronicleTimelineIndexModel m = new HistoricalChronicleTimelineIndexModel(list);
        Check(m.Events.Count == 5, "count"); Check(m.Events[1].Id == "aa" && m.Events[2].Id == "id1", "tie order");
        list.Clear(); Check(m.Events.Count == 5, "defensive copy");
        Reject(delegate { ((IList<HistoricalChronicleEvent>)m.Events).Add(E("x", 0, 0, "A", "T", "Royalty")); }, "read only");
        Check(m.Search(F(null, null, null, null, null, null)).Count == 5, "all");
        Check(m.Search(F(10, 10, null, null, null, null)).Count == 2, "inclusive ticks");
        Check(m.Search(F(11, null, null, null, null, null)).Count == 2, "min");
        Check(m.Search(F(null, 0, null, null, null, null)).Count == 1, "max");
        Check(m.Search(F(null, null, 1, null, null, null)).Count == 3, "generation");
        Check(m.Search(F(null, null, null, "A", null, null)).Count == 2, "category");
        Check(m.Search(F(null, null, null, "a", null, null)).Count == 0, "category case");
        Check(m.Search(F(null, null, null, null, null, "SPECIAL")).Count == 1, "text case");
        Check(m.Search(F(10, 10, 1, "B", "Royalty", "special")).Count == 1, "combined");
        foreach (string d in dlcs) Check(m.Search(F(null, null, null, null, d, null)).Count == (d == "Royalty" ? 2 : 1), "dlc " + d);
        var sums = m.Summarize(); Check(sums.Count == 2, "summary count"); Check(sums[0].Generation == 0 && sums[0].Count == 2 && sums[0].FirstTick == 0 && sums[0].LastTick == 20, "summary zero");
        Check(sums[1].Generation == 1 && sums[1].Count == 3 && sums[1].FirstTick == 10 && sums[1].LastTick == 30, "summary one");
        HistoricalChronicleTimelineIndexModel empty = new HistoricalChronicleTimelineIndexModel(new HistoricalChronicleEvent[0]);
        Check(empty.Summarize().Count == 0 && empty.Search(F(null,null,null,null,null,null)).Count == 0, "empty");
        Check(HistoricalChronicleTimelineIndexModel.Deserialize(empty.Serialize()).Serialize() == empty.Serialize(), "empty roundtrip");
        HistoricalChronicleEvent bound = E("max", long.MaxValue, int.MaxValue, "A", "T", "Odyssey");
        Check(bound.Tick == long.MaxValue && bound.Generation == int.MaxValue, "max values");
        string xml = m.Serialize(); HistoricalChronicleTimelineIndexModel restored = HistoricalChronicleTimelineIndexModel.Deserialize(xml);
        Check(restored.Serialize() == xml && restored.ComputeDigest() == m.ComputeDigest(), "roundtrip exact");
        for (int i = 0; i < m.Events.Count; i++) { var a = m.Events[i]; var b = restored.Events[i]; Check(a.Id == b.Id && a.Tick == b.Tick && a.Generation == b.Generation && a.Category == b.Category && a.Title == b.Title && a.Dlc == b.Dlc, "roundtrip fields " + i); }
        Reject(delegate { new HistoricalChronicleTimelineIndexModel(null); }, "null source");
        Reject(delegate { new HistoricalChronicleTimelineIndexModel(new HistoricalChronicleEvent[] { null }); }, "null event");
        Reject(delegate { new HistoricalChronicleTimelineIndexModel(new HistoricalChronicleEvent[] { bound, bound }); }, "duplicate");
        Reject(delegate { m.Search(null); }, "null filter");
        Reject(delegate { E(null, 0, 0, "A", "T", "Royalty"); }, "null id");
        Reject(delegate { E(" ", 0, 0, "A", "T", "Royalty"); }, "blank id");
        Reject(delegate { E(" x", 0, 0, "A", "T", "Royalty"); }, "trim id");
        Reject(delegate { E("x", -1, 0, "A", "T", "Royalty"); }, "negative tick");
        Reject(delegate { E("x", 0, -1, "A", "T", "Royalty"); }, "negative gen");
        Reject(delegate { E("x", 0, 0, "", "T", "Royalty"); }, "empty category");
        Reject(delegate { E("x", 0, 0, "A", "\u0001", "Royalty"); }, "invalid xml char");
        foreach (string d in new string[] { "Anomaly", "royalty", "", "Core", " Royalty" }) { string v = d; Reject(delegate { E("x", 0, 0, "A", "T", v); }, "bad dlc " + v); Reject(delegate { F(null,null,null,null,v,null); }, "bad filter dlc " + v); }
        Reject(delegate { F(-1,null,null,null,null,null); }, "negative min"); Reject(delegate { F(null,-1,null,null,null,null); }, "negative max");
        Reject(delegate { F(2,1,null,null,null,null); }, "inverted range"); Reject(delegate { F(null,null,-1,null,null,null); }, "negative filter gen");
        Reject(delegate { F(null,null,null," ",null,null); }, "blank filter category"); Reject(delegate { F(null,null,null,null,null,""); }, "blank text");
        Reject(delegate { HistoricalChronicleTimelineIndexModel.Deserialize(null); }, "null xml");
        Reject(delegate { HistoricalChronicleTimelineIndexModel.Deserialize("<!DOCTYPE chronicle [<!ENTITY x 'x'>]>" + xml); }, "DTD");
        string[] mutations = { xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\""), xml.Replace("<event ", "<other "), xml.Replace("dlc=\"Royalty\"", "dlc=\"Anomaly\""), xml.Replace("tick=\"0\"", "tick=\"-1\""), xml.Replace("generation=\"0\"", "generation=\"-1\""), xml.Replace("id=\"id0\"", "id=\"\""), xml.Replace("id=\"id0\"", "id=\"id1\""), xml.Replace("category=\"A\"", "category=\"A\" extra=\"x\""), xml.Replace(" />", "><child /></event>"), xml.Replace("<chronicle ", "<chronicle xmlns=\"urn:x\" ") };
        foreach (string altered in mutations) { string v = Rehash(altered); Reject(delegate { HistoricalChronicleTimelineIndexModel.Deserialize(v); }, "rehashed mutation"); }
        Reject(delegate { HistoricalChronicleTimelineIndexModel.Deserialize(xml.Replace("Title 0", "Title X")); }, "digest mismatch");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}

