using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class SixSpeciesCrossCultureInheritanceModelTests
{
    static int passed, failed;
    static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    static readonly string[] Dlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static CrossCultureGene G(string id, int m, bool h) { return new CrossCultureGene(id, m, h); }
    static SixSpeciesCrossCultureInheritanceModel Make(int gen, IEnumerable<string> s, IEnumerable<string> d, params CrossCultureGene[] g) { return new SixSpeciesCrossCultureInheritanceModel(gen, s, d, g); }
    static string Rehash(string xml) {
        int start = xml.IndexOf('>') + 1; int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start); string digest;
        using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2")); digest = b.ToString(); }
        return "<snapshot digest=\"" + digest + "\">" + payload + "</snapshot>";
    }
    public static int Main() {
        try { Run(); } catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Passed: " + passed + ", failed: " + failed); return failed == 0 ? 0 : 1;
    }
    static void Run() {
        for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++) for (int mask = 0; mask < 16; mask++) {
            List<string> d = new List<string>(); for (int k = 0; k < 4; k++) if ((mask & (1 << k)) != 0) d.Add(Dlc[k]);
            SixSpeciesCrossCultureInheritanceModel p = Make(0, new string[] { Names[a] }, d, G("A", -1, true), G("B", 1, false));
            SixSpeciesCrossCultureInheritanceModel q = Make(2, new string[] { Names[b] }, new string[0], G("C", -1, true));
            SixSpeciesCrossCultureInheritanceModel child = SixSpeciesCrossCultureInheritanceModel.Inherit(p, q, new string[] { "C", "A" });
            Check(child.Generation == 3 && child.Metabolism == -2 && child.Species.Count == (a == b ? 1 : 2) && child.Dlcs.Count == d.Count && child.Genes[0].Id == "A" && child.Genes[1].Id == "C", "inherit matrix");
            string xml = child.ToXml(); Check(SixSpeciesCrossCultureInheritanceModel.FromXml(xml).ToXml() == xml, "round trip");
        }
        foreach (int m in new int[] { -2, -1, 0 }) Check(Make(0, new string[] { Names[0] }, new string[0], G("x", m, true)).Metabolism == m, "total boundary");
        Check(G(new string('a', 64), -100, true).Metabolism == -100 && G("z", 100, false).Metabolism == 100, "gene bounds");
        Check(Make(Int32.MaxValue - 1, new string[] { Names[0] }, new string[0], G("x", 0, true)).Generation == Int32.MaxValue - 1, "generation bound");
        Reject(delegate { G("", 0, true); }, "empty id"); Reject(delegate { G(new string('a', 65), 0, true); }, "long id"); Reject(delegate { G("a b", 0, true); }, "bad id");
        Reject(delegate { G("x", -101, true); }, "gene min"); Reject(delegate { G("x", 101, true); }, "gene max");
        Reject(delegate { Make(-1, Names, Dlc, G("x", 0, true)); }, "negative generation"); Reject(delegate { Make(Int32.MaxValue, Names, Dlc, G("x", 0, true)); }, "generation max");
        Reject(delegate { Make(0, null, Dlc, G("x", 0, true)); }, "null species"); Reject(delegate { Make(0, Names, null, G("x", 0, true)); }, "null dlc"); Reject(delegate { Make(0, Names, Dlc, null); }, "null genes");
        Reject(delegate { Make(0, new string[0], Dlc, G("x", 0, true)); }, "empty species"); Reject(delegate { Make(0, new string[] { "unknown" }, Dlc, G("x", 0, true)); }, "unknown species"); Reject(delegate { Make(0, new string[] { Names[0], Names[0] }, Dlc, G("x", 0, true)); }, "duplicate species");
        Reject(delegate { Make(0, Names, new string[] { "Anomaly" }, G("x", 0, true)); }, "excluded dlc"); Reject(delegate { Make(0, Names, new string[] { "Royalty", "Royalty" }, G("x", 0, true)); }, "duplicate dlc");
        Reject(delegate { Make(0, Names, Dlc, new CrossCultureGene[0]); }, "empty genes"); Reject(delegate { Make(0, Names, Dlc, new CrossCultureGene[] { null }); }, "null gene"); Reject(delegate { Make(0, Names, Dlc, G("x", 0, true), G("x", 0, true)); }, "duplicate gene");
        Reject(delegate { Make(0, Names, Dlc, G("x", -3, true)); }, "total low"); Reject(delegate { Make(0, Names, Dlc, G("x", 1, true)); }, "total high");
        List<CrossCultureGene> many = new List<CrossCultureGene>(); for (int i = 0; i < 1025; i++) many.Add(G("g" + i, 0, true));
        Check(new SixSpeciesCrossCultureInheritanceModel(0, Names, Dlc, many.GetRange(0, 1024)).Genes.Count == 1024, "gene count bound"); Reject(delegate { new SixSpeciesCrossCultureInheritanceModel(0, Names, Dlc, many); }, "gene count overflow");
        SixSpeciesCrossCultureInheritanceModel one = Make(0, Names, Dlc, G("x", 0, true), G("y", 0, false));
        Reject(delegate { SixSpeciesCrossCultureInheritanceModel.Inherit(null, one, new string[] { "x" }); }, "null parent"); Reject(delegate { SixSpeciesCrossCultureInheritanceModel.Inherit(one, one, null); }, "null selection");
        Reject(delegate { SixSpeciesCrossCultureInheritanceModel.Inherit(one, one, new string[0]); }, "empty selection"); Reject(delegate { SixSpeciesCrossCultureInheritanceModel.Inherit(one, one, new string[] { "x", "x" }); }, "duplicate selection"); Reject(delegate { SixSpeciesCrossCultureInheritanceModel.Inherit(one, one, new string[] { "z" }); }, "unknown selection"); Reject(delegate { SixSpeciesCrossCultureInheritanceModel.Inherit(one, one, new string[] { "y" }); }, "nonheritable");
        SixSpeciesCrossCultureInheritanceModel conflict = Make(0, Names, Dlc, G("x", -1, true)); Reject(delegate { SixSpeciesCrossCultureInheritanceModel.Inherit(one, conflict, new string[] { "x" }); }, "conflict");
        SixSpeciesCrossCultureInheritanceModel last = Make(Int32.MaxValue - 1, Names, Dlc, G("x", 0, true)); Reject(delegate { SixSpeciesCrossCultureInheritanceModel.Inherit(last, one, new string[] { "x" }); }, "generation overflow");
        Reject(delegate { one.Species.Add("Forge"); }, "readonly species"); Reject(delegate { one.Dlcs.Clear(); }, "readonly dlcs"); Reject(delegate { one.Genes.Clear(); }, "readonly genes");
        string valid = one.ToXml(); Check(SixSpeciesCrossCultureInheritanceModel.FromXml(valid).Digest() == one.Digest(), "digest roundtrip");
        string[] mutations = { valid.Replace("generation=\"0\"", "generation=\"00\""), valid.Replace("<inheritance ", "<inheritance extra=\"1\" "), valid.Replace("<species ", "<species extra=\"1\" "), valid.Replace("<gene ", "<gene extra=\"1\" "), valid.Replace("heritable=\"true\"", "heritable=\"True\""), valid.Replace("<gene ", "<unknown "), valid.Replace("<dlc id=\"Biotech\" />", "<dlc id=\"Anomaly\" />"), valid.Replace("</inheritance>", "<unknown /></inheritance>"), valid.Replace("metabolism=\"0\"", "metabolism=\"+0\"") };
        foreach (string mutation in mutations) { Check(mutation != valid, "mutation applied"); string changed = Rehash(mutation); Reject(delegate { SixSpeciesCrossCultureInheritanceModel.FromXml(changed); }, "rehashed mutation"); }
        Reject(delegate { SixSpeciesCrossCultureInheritanceModel.FromXml(valid.Replace("<snapshot ", "<snapshot extra=\"1\" ")); }, "root attribute");
        Reject(delegate { SixSpeciesCrossCultureInheritanceModel.FromXml(valid.Replace("digest=\"", "digest=\"0")); }, "bad digest");
        Reject(delegate { SixSpeciesCrossCultureInheritanceModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'a'>]>" + valid); }, "DTD");
        Reject(delegate { SixSpeciesCrossCultureInheritanceModel.FromXml(null); }, "null xml"); Reject(delegate { SixSpeciesCrossCultureInheritanceModel.FromXml(new string('x', 1048577)); }, "oversized xml");
    }
}
