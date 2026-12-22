using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class WorldProsperity1000ScoreAttributionModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static WorldProsperityLimit[] Limits() { return new WorldProsperityLimit[] { new WorldProsperityLimit((WorldProsperityDomain)0, 200), new WorldProsperityLimit((WorldProsperityDomain)1, 200), new WorldProsperityLimit((WorldProsperityDomain)2, 200), new WorldProsperityLimit((WorldProsperityDomain)3, 200), new WorldProsperityLimit((WorldProsperityDomain)4, 100), new WorldProsperityLimit((WorldProsperityDomain)5, 100) }; }
    static WorldProsperity1000ScoreAttributionModel Model(string[] dlc, params WorldProsperityContribution[] items) { return new WorldProsperity1000ScoreAttributionModel(dlc, Limits(), items); }
    static WorldProsperityContribution Item(string id, int domain, string source, int points) { return new WorldProsperityContribution(id, (WorldProsperityDomain)domain, source, points); }
    static string Rehash(string xml) { int start = xml.IndexOf('>') + 1; int end = xml.LastIndexOf("</Archive>"); string payload = xml.Substring(start, end - start); byte[] bytes; using (SHA256 h = SHA256.Create()) bytes = h.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder digest = new StringBuilder(); foreach (byte b in bytes) digest.Append(b.ToString("x2")); return "<Archive digest=\"" + digest + "\">" + payload + "</Archive>"; }
    public static int Main() {
        string[] packs = { "Odyssey", "Biotech", "Royalty", "Ideology" };
        List<WorldProsperityContribution> entries = new List<WorldProsperityContribution>();
        for (int i = 0; i < 6; i++) { entries.Add(Item("b" + i, i, "Core", 150)); entries.Add(Item("a" + i, i, packs[i % 4], 100)); }
        WorldProsperity1000ScoreAttributionModel m = Model(packs, entries.ToArray());
        Check(m.Score == 1000, "total cap"); Check(m.RawPoints == 1500, "raw"); Check(m.CappedPoints == 500, "capped");
        Check(String.Join(",", new List<string>(m.InstalledDlc).ToArray()) == "Royalty,Ideology,Biotech,Odyssey", "pack order");
        for (int i = 0; i < 6; i++) { int cap = i < 4 ? 200 : 100; Check(m.Domains[i].Score == cap, "domain score"); Check(m.Domains[i].RawPoints == 250, "domain raw"); Check(m.Domains[i].Remaining == 0, "remaining"); Check(m.Domains[i].CappedPoints == 250 - cap, "domain capped"); Check(m.Attributions[2*i].Contribution.Id == "a" + i, "ordinal order"); Check(m.Attributions[2*i].CreditedPoints == 100, "first credit"); Check(m.Attributions[2*i+1].CreditedPoints == cap - 100, "second credit"); Check(m.Attributions[2*i+1].CappedPoints == 250 - cap, "item capped"); }
        WorldProsperity1000ScoreAttributionModel empty = Model(new string[0]); Check(empty.Score == 0 && empty.RawPoints == 0, "empty");
        Check(Model(new string[0], Item("zero", 0, "Core", 0)).Score == 0, "zero points");
        Reject(delegate { Item("", 0, "Core", 0); }, "empty id"); Reject(delegate { Item("a b", 0, "Core", 0); }, "bad id"); Reject(delegate { Item(new string('a', 129), 0, "Core", 0); }, "long id");
        Check(Item(new string('a', 128), 0, "Core", 1000).Points == 1000, "max id and points");
        Reject(delegate { Item("x", -1, "Core", 0); }, "negative domain"); Reject(delegate { Item("x", 6, "Core", 0); }, "high domain");
        Reject(delegate { Item("x", 0, "Core", -1); }, "negative points"); Reject(delegate { Item("x", 0, "Core", 1001); }, "high points");
        Reject(delegate { Item("x", 0, "Anomaly", 1); }, "anomaly source"); Reject(delegate { Model(new string[] { "Anomaly" }); }, "anomaly pack");
        Reject(delegate { Model(new string[] { "Royalty", "Royalty" }); }, "duplicate pack"); Reject(delegate { Model(new string[0], Item("x", 0, "Royalty", 1)); }, "missing pack");
        Reject(delegate { Model(new string[0], Item("x", 0, "Core", 1), Item("x", 1, "Core", 1)); }, "duplicate id");
        Reject(delegate { new WorldProsperityLimit((WorldProsperityDomain)0, -1); }, "negative limit"); Reject(delegate { new WorldProsperityLimit((WorldProsperityDomain)0, 1001); }, "high limit");
        Reject(delegate { new WorldProsperity1000ScoreAttributionModel(new string[0], new WorldProsperityLimit[0], new WorldProsperityContribution[0]); }, "missing limits");
        WorldProsperityLimit[] bad = Limits(); bad[1] = bad[0]; Reject(delegate { new WorldProsperity1000ScoreAttributionModel(new string[0], bad, new WorldProsperityContribution[0]); }, "duplicate limits");
        bad = Limits(); bad[0] = new WorldProsperityLimit((WorldProsperityDomain)0, 199); Reject(delegate { new WorldProsperity1000ScoreAttributionModel(new string[0], bad, new WorldProsperityContribution[0]); }, "limit sum");
        string xml = WorldProsperity1000ScoreAttributionXml.Serialize(m); WorldProsperity1000ScoreAttributionModel round = WorldProsperity1000ScoreAttributionXml.Deserialize(xml);
        Check(WorldProsperity1000ScoreAttributionXml.Serialize(round) == xml, "exact XML roundtrip"); Check(round.Score == m.Score && round.RawPoints == m.RawPoints && round.CappedPoints == m.CappedPoints, "roundtrip totals");
        for (int i = 0; i < m.Attributions.Count; i++) { WorldProsperityAttribution a = m.Attributions[i], b = round.Attributions[i]; Check(a.Contribution.Id == b.Contribution.Id && a.Contribution.Domain == b.Contribution.Domain && a.Contribution.Source == b.Contribution.Source && a.Contribution.Points == b.Contribution.Points && a.CreditedPoints == b.CreditedPoints && a.CappedPoints == b.CappedPoints, "roundtrip attribution"); }
        string[] mutations = { xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("maximum=\"200\"", "maximum=\"0200\""), xml.Replace("domain=\"Diplomacy\"", "domain=\"0\""), xml.Replace("source=\"Core\"", "source=\"Anomaly\""), xml.Replace("<Dlc>", "<Dlc extra=\"x\">"), xml.Replace("<Limits>", "<Limits><Unexpected />"), xml.Replace("points=\"100\"", "points=\"1001\"") };
        foreach (string mutation in mutations) { string input = Rehash(mutation); Reject(delegate { WorldProsperity1000ScoreAttributionXml.Deserialize(input); }, "rehashed mutation"); }
        Reject(delegate { WorldProsperity1000ScoreAttributionXml.Deserialize(xml.Replace("points=\"150\"", "points=\"149\"")); }, "digest mismatch");
        Reject(delegate { WorldProsperity1000ScoreAttributionXml.Deserialize("<!DOCTYPE Archive [<!ENTITY x 'x'>]>" + xml); }, "DTD prohibited");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
