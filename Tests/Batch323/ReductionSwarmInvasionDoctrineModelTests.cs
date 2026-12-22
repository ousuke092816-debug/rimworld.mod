using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class ReductionSwarmInvasionDoctrineModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception ex) { Check(ex is ArgumentException || ex is FormatException || ex is System.Xml.XmlException, name + " exception " + ex.GetType().Name); } }
    static DoctrineUnit[] Units() { DoctrineUnit[] u = new DoctrineUnit[8]; for (int i = 0; i < 8; i++) u[i] = new DoctrineUnit("u" + i, i + 1, 1); return u; }
    static ReductionSwarmInvasionDoctrineModel Make(int budget, IEnumerable<DoctrineUnit> u, IEnumerable<string> d, int[] s, int[] c, int[] m) { return new ReductionSwarmInvasionDoctrineModel(budget, u, d, s, c, m); }
    static ReductionSwarmInvasionDoctrineModel Model(string[] d) { return Make(36, Units(), d, new int[] { 10, 20, 30 }, new int[] { 1, 2, 3 }, new int[] { 1, 2, 3, -1, -2, -3, 4, 5, 6 }); }
    static string Rehash(string xml) { int start = xml.IndexOf(" digest=\""); int end = xml.IndexOf('"', start + 9); string payload = xml.Remove(start, end - start + 1); byte[] bytes; using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2")); return payload.Insert(start, " digest=\"" + b.ToString() + "\""); }
    static void BadXml(string xml, string label) { Reject(delegate { ReductionSwarmInvasionDoctrineModel.FromXml(xml); }, label); }
    public static int Main() {
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> dlcs = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(packs[i]);
            ReductionSwarmInvasionDoctrineModel model = Model(dlcs.ToArray()); string xml = model.ToXml(); ReductionSwarmInvasionDoctrineModel copy = ReductionSwarmInvasionDoctrineModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest() == model.Digest(), "roundtrip " + mask);
            Check(copy.Dlcs.Count == dlcs.Count && copy.Spent == 36 && copy.Remaining == 0, "formation " + mask);
            Check(copy.Score(DoctrineTactic.Assault) == 1014 && copy.Score(DoctrineTactic.Siege) == 1986 && copy.Score(DoctrineTactic.DropPod) == 3032, "scores " + mask);
            Check(copy.SelectTactic() == DoctrineTactic.DropPod, "selection " + mask);
            for (int i = 0; i < 3; i++) { Check(copy.BaseScore((DoctrineTactic)i) == (i + 1) * 10, "base"); Check(copy.CounterLevel((DoctrineCounter)i) == i + 1, "counter"); for (int j = 0; j < 3; j++) Check(copy.Adaptation((DoctrineTactic)i, (DoctrineCounter)j) == new int[] { 1, 2, 3, -1, -2, -3, 4, 5, 6 }[i * 3 + j], "matrix"); }
        }
        int[] z3 = new int[3], z9 = new int[9];
        for (int winner = 0; winner < 3; winner++) { int[] s = new int[3]; s[winner] = 1; Check(Make(36, Units(), new string[0], s, z3, z9).SelectTactic() == (DoctrineTactic)winner, "winner"); }
        Check(Make(36, Units(), new string[0], z3, z3, z9).SelectTactic() == DoctrineTactic.Assault, "tie");
        DoctrineUnit[] boundary = Units(); boundary[0] = new DoctrineUnit(new string('a', 64), 1000000, 999); for (int i = 1; i < 8; i++) boundary[i] = new DoctrineUnit("b" + i, 1, 0);
        Check(Make(1000000000, boundary, packs, new int[] { 0, 1000, 0 }, new int[] { 0, 100, 0 }, new int[] { -1000, 1000, 0, 0, 0, 0, 0, 0, 0 }).Remaining == 1000000, "bounds");
        Reject(delegate { new DoctrineUnit(null, 1, 1); }, "null id"); Reject(delegate { new DoctrineUnit("", 1, 1); }, "empty id"); Reject(delegate { new DoctrineUnit(new string('a', 65), 1, 1); }, "long id"); Reject(delegate { new DoctrineUnit("a b", 1, 1); }, "invalid id");
        foreach (int n in new int[] { 0, -1, 1000001 }) { int v = n; Reject(delegate { new DoctrineUnit("x", v, 1); }, "cost"); }
        foreach (int n in new int[] { -1, 1000001 }) { int v = n; Reject(delegate { new DoctrineUnit("x", 1, v); }, "count"); }
        foreach (int n in new int[] { 0, -1, 1000000001, 35 }) { int v = n; Reject(delegate { Make(v, Units(), packs, z3, z3, z9); }, "budget"); }
        Reject(delegate { Make(36, null, packs, z3, z3, z9); }, "null units"); Reject(delegate { Make(36, Units(), null, z3, z3, z9); }, "null dlcs");
        DoctrineUnit[] dup = Units(); dup[1] = dup[0]; Reject(delegate { Make(36, dup, packs, z3, z3, z9); }, "duplicate unit");
        DoctrineUnit[] nil = Units(); nil[0] = null; Reject(delegate { Make(36, nil, packs, z3, z3, z9); }, "null unit");
        Reject(delegate { Make(36, new DoctrineUnit[0], packs, z3, z3, z9); }, "unit count");
        foreach (string d in new string[] { "Anomaly", "Core", "royalty", "", null }) { string v = d; Reject(delegate { Model(new string[] { v }); }, "unsupported dlc"); }
        Reject(delegate { Model(new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { Make(36, Units(), packs, null, z3, z9); }, "null scores"); Reject(delegate { Make(36, Units(), packs, new int[2], z3, z9); }, "score length");
        Reject(delegate { Make(36, Units(), packs, new int[] { -1, 0, 0 }, z3, z9); }, "negative score"); Reject(delegate { Make(36, Units(), packs, new int[] { 1001, 0, 0 }, z3, z9); }, "large score");
        Reject(delegate { Make(36, Units(), packs, z3, new int[] { -1, 0, 0 }, z9); }, "negative counter"); Reject(delegate { Make(36, Units(), packs, z3, new int[] { 101, 0, 0 }, z9); }, "large counter");
        Reject(delegate { Make(36, Units(), packs, z3, z3, new int[] { -1001, 0, 0, 0, 0, 0, 0, 0, 0 }); }, "matrix low"); Reject(delegate { Make(36, Units(), packs, z3, z3, new int[] { 1001, 0, 0, 0, 0, 0, 0, 0, 0 }); }, "matrix high");
        ReductionSwarmInvasionDoctrineModel sample = Model(packs); Reject(delegate { sample.Score((DoctrineTactic)3); }, "invalid tactic"); Reject(delegate { sample.CounterLevel((DoctrineCounter)(-1)); }, "invalid counter");
        string x = sample.ToXml(); BadXml(null, "null xml"); BadXml("", "empty xml"); BadXml("<!DOCTYPE doctrine [<!ENTITY x 'x'>]>" + x, "DTD"); BadXml(x.Replace("budget=\"36\"", "budget=\"37\""), "digest mismatch");
        string[] mutations = { x.Replace("version=\"1\"", "version=\"2\""), x.Replace("budget=\"36\"", "budget=\"036\""), x.Replace("name=\"Biotech\"", "name=\"Anomaly\""), x.Replace("cost=\"1\"", "cost=\"0\""), x.Replace("score=\"10\"", "score=\"1001\""), x.Replace("level=\"1\"", "level=\"101\""), x.Replace("m0=\"1\"", "m0=\"1001\""), x.Replace("<unit id=\"u0\"", "<unit extra=\"x\" id=\"u0\""), x.Replace("<counter id=\"0\"", "<counter id=\"3\""), x.Replace("<tactic id=\"0\"", "<tactic id=\"1\""), x.Replace("<dlc name=\"Biotech\" />", "<unknown />") };
        for (int i = 0; i < mutations.Length; i++) { Check(mutations[i] != x, "mutation applied " + i); BadXml(Rehash(mutations[i]), "rehash mutation " + i); }
        Console.WriteLine("Passed: " + passed + ", failed: " + failed); return failed == 0 ? 0 : 1;
    }
}
