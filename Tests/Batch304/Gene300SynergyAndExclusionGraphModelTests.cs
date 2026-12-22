using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class Gene300SynergyAndExclusionGraphModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception e) { Check(e is ArgumentException || e is FormatException || e is System.Xml.XmlException, name + ": " + e.GetType().Name); } }
    static string Id(int i) { return "g" + i.ToString("D3"); }
    static List<Gene300Gene> Genes() { List<Gene300Gene> g = new List<Gene300Gene>(); string[] dlc = { "Royalty", "Ideology", "Biotech", "Odyssey" }; for (int i = 0; i < 300; i++) g.Add(new Gene300Gene(Id(i), i % 201 - 100, dlc[i % 4])); return g; }
    static List<Gene300Pair> Pairs() { return new List<Gene300Pair> { new Gene300Pair(Id(1), Id(0), false, 100), new Gene300Pair(Id(2), Id(3), false, -100), new Gene300Pair(Id(4), Id(5), true, 0) }; }
    static List<Gene300Xenotype> Types() { List<Gene300Xenotype> x = new List<Gene300Xenotype>(); for (int i = 0; i < 16; i++) x.Add(new Gene300Xenotype("x" + i.ToString("D2"), new string[] { Id(i), Id(299) })); return x; }
    static Gene300SynergyAndExclusionGraphModel Model() { return new Gene300SynergyAndExclusionGraphModel(Genes(), Pairs(), Types()); }
    static string Redigest(string xml) { int start = xml.IndexOf("<GeneGraph", StringComparison.Ordinal); int end = xml.IndexOf("</GeneGraph>", StringComparison.Ordinal) + 12; string payload = xml.Substring(start, end - start); byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder b = new StringBuilder(); foreach (byte v in hash) b.Append(v.ToString("x2")); return "<Snapshot digest=\"" + b.ToString() + "\">" + payload + "</Snapshot>"; }
    public static int Main() {
        Gene300SynergyAndExclusionGraphModel m = Model();
        Check(m.Genes.Count == 300 && m.Xenotypes.Count == 16 && m.Pairs.Count == 3, "counts");
        Check(m.Pairs[0].First == Id(0) && m.Pairs[0].Second == Id(1), "canonical pair");
        Check(m.SynergyFor(Id(0), Id(1)) == 100 && m.SynergyFor(Id(1), Id(0)) == 100, "symmetry");
        Check(m.SynergyFor(Id(2), Id(3)) == -100, "negative synergy");
        Check(m.SynergyFor(Id(4), Id(5)) == 0 && m.SynergyFor(Id(0), Id(2)) == 0, "zero synergy");
        for (int i = 0; i < 16; i++) { int n = i - 100 + 98 - 100; string id = "x" + i.ToString("D2"); Check(m.Metabolism(id) == n, "metabolism " + id); Check(m.ConvergenceAdjustment(id) == -2 - n, "adjust " + id); }
        foreach (int value in new int[] { -100, -3, -2, -1, 0, 1, 100 }) {
            List<Gene300Gene> g = Genes(); g[0] = new Gene300Gene(Id(0), value, "Royalty");
            List<Gene300Xenotype> x = Types(); x[0] = new Gene300Xenotype("x00", new string[] { Id(0) });
            Gene300SynergyAndExclusionGraphModel b = new Gene300SynergyAndExclusionGraphModel(g, Pairs(), x);
            int expected = value < -2 ? -2 - value : value > 0 ? -value : 0;
            Check(b.Metabolism("x00") == value && b.ConvergenceAdjustment("x00") == expected, "convergence boundary " + value);
        }
        Check(new Gene300Gene("a", -100, "Royalty").Metabolism == -100, "lower gene boundary");
        Check(new Gene300Gene("a", 100, "Odyssey").Metabolism == 100, "upper gene boundary");
        foreach (string d in new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" }) Check(new Gene300Gene("a", 0, d).Dlc == d, "dlc " + d);
        foreach (string id in new string[] { null, "", " a", "a ", "a b", "a\n" }) { string v = id; Reject(delegate { new Gene300Gene(v, 0, "Biotech"); }, "bad id"); }
        Reject(delegate { new Gene300Gene("a", 101, "Biotech"); }, "gene high"); Reject(delegate { new Gene300Gene("a", -101, "Biotech"); }, "gene low");
        foreach (string d in new string[] { null, "", "Anomaly", "biotech" }) { string v = d; Reject(delegate { new Gene300Gene("a", 0, v); }, "bad dlc"); }
        Reject(delegate { new Gene300Pair("a", "a", false, 1); }, "same pair"); Reject(delegate { new Gene300Pair("a", "b", false, 0); }, "empty pair"); Reject(delegate { new Gene300Pair("a", "b", true, 1); }, "excluded synergy"); Reject(delegate { new Gene300Pair("a", "b", false, 101); }, "pair high"); Reject(delegate { new Gene300Pair("a", "b", false, -101); }, "pair low");
        Reject(delegate { new Gene300Xenotype("x", null); }, "null refs"); Reject(delegate { new Gene300Xenotype("x", new string[0]); }, "empty refs"); Reject(delegate { new Gene300Xenotype("x", new string[] { "a", "a" }); }, "duplicate refs");
        Reject(delegate { new Gene300SynergyAndExclusionGraphModel(null, Pairs(), Types()); }, "null genes"); Reject(delegate { List<Gene300Gene> g = Genes(); g.RemoveAt(0); new Gene300SynergyAndExclusionGraphModel(g, Pairs(), Types()); }, "299 genes"); Reject(delegate { List<Gene300Gene> g = Genes(); g.Add(g[0]); new Gene300SynergyAndExclusionGraphModel(g, Pairs(), Types()); }, "duplicate gene");
        Reject(delegate { List<Gene300Pair> p = Pairs(); p.Add(new Gene300Pair(Id(1), Id(0), false, 2)); new Gene300SynergyAndExclusionGraphModel(Genes(), p, Types()); }, "duplicate pair"); Reject(delegate { List<Gene300Pair> p = Pairs(); p.Add(new Gene300Pair("missing", Id(0), false, 1)); new Gene300SynergyAndExclusionGraphModel(Genes(), p, Types()); }, "unknown pair");
        Reject(delegate { List<Gene300Xenotype> x = Types(); x.RemoveAt(0); new Gene300SynergyAndExclusionGraphModel(Genes(), Pairs(), x); }, "15 types"); Reject(delegate { List<Gene300Xenotype> x = Types(); x[1] = x[0]; new Gene300SynergyAndExclusionGraphModel(Genes(), Pairs(), x); }, "duplicate type"); Reject(delegate { List<Gene300Xenotype> x = Types(); x[0] = new Gene300Xenotype("x00", new string[] { "missing" }); new Gene300SynergyAndExclusionGraphModel(Genes(), Pairs(), x); }, "unknown ref"); Reject(delegate { List<Gene300Xenotype> x = Types(); x[0] = new Gene300Xenotype("x00", new string[] { Id(4), Id(5) }); new Gene300SynergyAndExclusionGraphModel(Genes(), Pairs(), x); }, "excluded refs");
        Reject(delegate { m.Metabolism("unknown"); }, "unknown metabolism"); Reject(delegate { m.SynergyFor(Id(0), Id(0)); }, "same synergy"); Reject(delegate { m.SynergyFor(Id(0), "missing"); }, "unknown synergy");
        string xml = m.ToXml(); Gene300SynergyAndExclusionGraphModel round = Gene300SynergyAndExclusionGraphModel.FromXml(xml); Check(round.ToXml() == xml && round.Digest() == m.Digest(), "exact XML roundtrip");
        for (int i = 0; i < 300; i++) Check(round.Genes[i].Id == m.Genes[i].Id && round.Genes[i].Metabolism == m.Genes[i].Metabolism && round.Genes[i].Dlc == m.Genes[i].Dlc, "gene roundtrip");
        for (int i = 0; i < 3; i++) Check(round.Pairs[i].First == m.Pairs[i].First && round.Pairs[i].Second == m.Pairs[i].Second && round.Pairs[i].Excluded == m.Pairs[i].Excluded && round.Pairs[i].Synergy == m.Pairs[i].Synergy, "pair roundtrip");
        for (int i = 0; i < 16; i++) Check(round.Xenotypes[i].Id == m.Xenotypes[i].Id && String.Join(",", new List<string>(round.Xenotypes[i].Genes).ToArray()) == String.Join(",", new List<string>(m.Xenotypes[i].Genes).ToArray()), "type roundtrip");
        string[] mutations = { xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("dlc=\"Royalty\"", "dlc=\"Anomaly\""), xml.Replace("metabolism=\"-100\"", "metabolism=\"-101\""), xml.Replace("excluded=\"true\"", "excluded=\"maybe\""), xml.Replace("<Ref id=\"g000\"", "<Bad id=\"g000\""), xml.Replace("<Gene id=\"g000\"", "<Gene extra=\"1\" id=\"g000\""), xml.Replace("<Ref id=\"g000\"", "<Ref id=\"missing\"") };
        foreach (string mutation in mutations) { string v = Redigest(mutation); Check(v != xml, "mutation applied"); Reject(delegate { Gene300SynergyAndExclusionGraphModel.FromXml(v); }, "redigested invalid XML"); }
        Reject(delegate { Gene300SynergyAndExclusionGraphModel.FromXml(xml.Replace("metabolism=\"-100\"", "metabolism=\"-99\"")); }, "digest mismatch"); Reject(delegate { Gene300SynergyAndExclusionGraphModel.FromXml("<!DOCTYPE Snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD");
        Console.WriteLine(passed + " passed / " + failed + " failed"); return failed == 0 ? 0 : 1;
    }
}

