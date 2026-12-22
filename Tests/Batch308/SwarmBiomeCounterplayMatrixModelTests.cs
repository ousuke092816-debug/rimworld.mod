using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class SwarmBiomeCounterplayMatrixModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static string[] Names(string prefix, int count) { string[] a = new string[count]; for (int i = 0; i < count; i++) a[i] = prefix + i; return a; }
    static decimal[] Values(int count) { decimal[] a = new decimal[count]; for (int i = 0; i < count; i++) a[i] = (i % 101) / 10m; return a; }
    static SwarmBiomeCounterplayMatrixModel Make(string[] s, string[] b, string[] e, string[] d, decimal[] v) { return new SwarmBiomeCounterplayMatrixModel(s, b, e, d, v); }
    static string Rehash(string body) { using (SHA256 h = SHA256.Create()) { byte[] hash = h.ComputeHash(Encoding.UTF8.GetBytes(body)); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return "<snapshot sha256=\"" + b + "\">" + body + "</snapshot>"; } }
    public static int Main()
    {
        string[] s = Names("s", 8), b = Names("b", 6), e = Names("e", 6), d = { "Royalty", "Ideology", "Biotech", "Odyssey" }; decimal[] v = Values(288);
        SwarmBiomeCounterplayMatrixModel m = Make(s, b, e, d, v);
        for (int i = 0; i < 8; i++) for (int j = 0; j < 6; j++) for (int k = 0; k < 6; k++) { int index = (i * 6 + j) * 6 + k; Check(m.Coefficient(i, j, k) == v[index], "cell " + index); Check(m.PredictDamage(i, j, k, 3m) == Decimal.Round(v[index] * 3m, 2, MidpointRounding.AwayFromZero), "damage " + index); }
        for (int mask = 0; mask < 16; mask++) { List<string> selected = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) selected.Add(d[i]); SwarmBiomeCounterplayMatrixModel x = Make(s, b, e, selected.ToArray(), v); Check(x.Dlcs.Count == selected.Count, "dlc count " + mask); Check(SwarmBiomeCounterplayMatrixModel.FromXml(x.ToXml()).ToXml() == x.ToXml(), "dlc roundtrip " + mask); }
        string xml = m.ToXml(); SwarmBiomeCounterplayMatrixModel copy = SwarmBiomeCounterplayMatrixModel.FromXml(xml); Check(copy.ToXml() == xml && copy.Digest() == m.Digest(), "xml exact");
        for (int i = 0; i < 8; i++) for (int j = 0; j < 6; j++) for (int k = 0; k < 6; k++) Check(copy.Coefficient(i,j,k) == m.Coefficient(i,j,k), "roundtrip cell");
        Check(m.PredictDamage(0,0,1,0.05m) == 0.01m, "round away"); Check(m.PredictDamage(0,0,0,1000000000m) == 0m, "damage maximum");
        Reject(delegate { m.Coefficient(-1,0,0); }, "swarm low"); Reject(delegate { m.Coefficient(8,0,0); }, "swarm high"); Reject(delegate { m.Coefficient(0,-1,0); }, "biome low"); Reject(delegate { m.Coefficient(0,6,0); }, "biome high"); Reject(delegate { m.Coefficient(0,0,-1); }, "gear low"); Reject(delegate { m.Coefficient(0,0,6); }, "gear high"); Reject(delegate { m.PredictDamage(0,0,0,-1m); }, "damage low"); Reject(delegate { m.PredictDamage(0,0,0,1000000001m); }, "damage high");
        Reject(delegate { Make(null,b,e,d,v); }, "null swarms"); Reject(delegate { Make(s,null,e,d,v); }, "null biomes"); Reject(delegate { Make(s,b,null,d,v); }, "null equipment"); Reject(delegate { Make(s,b,e,null,v); }, "null dlcs"); Reject(delegate { Make(s,b,e,d,null); }, "null coefficients");
        Reject(delegate { Make(Names("s",7),b,e,d,v); }, "short names"); Reject(delegate { Make(s,Names("b",7),e,d,v); }, "long names"); Reject(delegate { Make(s,b,e,d,Values(287)); }, "short values"); Reject(delegate { Make(s,b,e,d,Values(289)); }, "long values");
        decimal[] bad = Values(288); bad[0] = -0.01m; Reject(delegate { Make(s,b,e,d,bad); }, "negative coefficient"); bad[0] = 10.01m; Reject(delegate { Make(s,b,e,d,bad); }, "high coefficient");
        Reject(delegate { Make(s,b,e,new string[] { "Anomaly" },v); }, "anomaly dlc"); Reject(delegate { Make(s,b,e,new string[] { "Royalty", "Royalty" },v); }, "duplicate dlc");
        foreach (string name in new string[] { "", " ", " x", "x ", "anOMALY", new string('x',101), "\u0001" }) { string[] a = Names("s",8); a[0] = name; Reject(delegate { Make(a,b,e,d,v); }, "invalid name"); }
        string[] dup = Names("s",8); dup[1] = dup[0]; Reject(delegate { Make(dup,b,e,d,v); }, "duplicate name");
        string body = xml.Substring(xml.IndexOf('>') + 1); body = body.Substring(0, body.Length - "</snapshot>".Length);
        string[] changes = { body.Replace("version=\"1\"", "version=\"2\""), body.Replace("<matrix ", "<matrix extra=\"x\" "), body.Replace("<swarms>", "<swarms extra=\"x\">"), body.Replace("<item>s0</item>", "<item extra=\"x\">s0</item>"), body.Replace("</swarms>", "<extra /></swarms>"), body.Replace("</matrix>", "<extra /></matrix>"), body.Replace("</matrix>", "<swarms /></matrix>"), body.Replace("<item>s0</item>", "<item><nested>s0</nested></item>"), body.Replace("<item>0.1</item>", "<item>0.10</item>") };
        foreach (string change in changes) { Check(change != body, "mutation applied"); string forged = Rehash(change); Reject(delegate { SwarmBiomeCounterplayMatrixModel.FromXml(forged); }, "rehashed mutation"); }
        Reject(delegate { SwarmBiomeCounterplayMatrixModel.FromXml(xml.Replace("<snapshot ", "<snapshot extra=\"x\" ")); }, "root attribute"); Reject(delegate { SwarmBiomeCounterplayMatrixModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD"); Reject(delegate { SwarmBiomeCounterplayMatrixModel.FromXml(xml.Replace("s0", "Anomaly")); }, "xml anomaly"); Reject(delegate { SwarmBiomeCounterplayMatrixModel.FromXml(null); }, "null xml"); Reject(delegate { SwarmBiomeCounterplayMatrixModel.FromXml(""); }, "empty xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
