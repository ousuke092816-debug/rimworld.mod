using System;
using System.Collections.Generic;
using System.Globalization;
using Inheritance.Core;

internal static class HarAlienRaceGraphicsCompatModelTests
{
    private static int passed, failed;
    private static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    private static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    private static HarGraphicsProfile P(string id, string dlc, string crown, double w, double h, double hx, double hy, double bx, double by, double fit) { return new HarGraphicsProfile(id, dlc, crown, w, h, hx, hy, bx, by, fit); }
    private static HarGraphicsRange R(double a, double b) { return new HarGraphicsRange(a, b); }
    private static HarAlienRaceGraphicsCompatModel Make(IEnumerable<string> crowns, IEnumerable<HarGraphicsProfile> profiles) { return new HarAlienRaceGraphicsCompatModel(crowns, profiles, R(1, 2), R(1, 2), R(-1, 1), R(-1, 1), R(-1, 1), R(-1, 1), R(0, 1)); }
    private static HarGraphicsProfile Good(string id, string dlc) { return P(id, dlc, "C", 1, 2, -1, 1, -1, 1, 0); }
    private static int Main()
    {
        try { Run(); } catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Passed: " + passed + ", Failed: " + failed);
        return failed == 0 && passed >= 40 ? 0 : 1;
    }
    private static void Run()
    {
        HarGraphicsRange r = R(-1, 1);
        Check(r.Min == -1 && r.Max == 1, "range properties");
        Check(r.Contains(-1) && r.Contains(1) && r.Contains(0), "inclusive bounds");
        Check(!r.Contains(-1.01) && !r.Contains(1.01) && !r.Contains(Double.NaN), "outside range");
        Reject(delegate { R(2, 1); }, "inverted range");
        Reject(delegate { R(Double.NaN, 1); }, "nan minimum");
        Reject(delegate { R(0, Double.PositiveInfinity); }, "infinite maximum");
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        List<HarGraphicsProfile> profiles = new List<HarGraphicsProfile>();
        for (int i = 0; i < dlcs.Length; i++) { HarGraphicsProfile p = Good("P" + i, dlcs[i]); profiles.Add(p); Check(p.Dlc == dlcs[i], "DLC " + dlcs[i]); }
        HarGraphicsProfile g = profiles[0];
        Check(g.Id == "P0" && g.CrownType == "C", "identity properties");
        Check(g.DrawWidth == 1 && g.DrawHeight == 2 && g.HeadX == -1 && g.HeadY == 1 && g.BodyX == -1 && g.BodyY == 1 && g.ApparelFit == 0, "numeric properties");
        Reject(delegate { Good("", "Royalty"); }, "empty id");
        Reject(delegate { Good(" x", "Royalty"); }, "padded id");
        Reject(delegate { Good("x\n", "Royalty"); }, "control id");
        Reject(delegate { P("x", "Royalty", "", 1, 1, 0, 0, 0, 0, 0); }, "empty crown");
        Reject(delegate { Good("x", "Anomaly"); }, "excluded DLC");
        Reject(delegate { Good("x", "royalty"); }, "DLC case");
        Reject(delegate { P("x", "Royalty", "C", 0, 1, 0, 0, 0, 0, 0); }, "zero width");
        Reject(delegate { P("x", "Royalty", "C", 1, -1, 0, 0, 0, 0, 0); }, "negative height");
        Reject(delegate { P("x", "Royalty", "C", 1, 1, 0, 0, 0, 0, -1); }, "negative fit");
        for (int i = 0; i < 7; i++) { int n = i; Reject(delegate { double[] v = { 1, 1, 0, 0, 0, 0, 0 }; v[n] = Double.NaN; P("x", "Royalty", "C", v[0], v[1], v[2], v[3], v[4], v[5], v[6]); }, "nonfinite field " + i); }
        string[] crowns = { "Z", "C" };
        HarAlienRaceGraphicsCompatModel m = Make(crowns, profiles);
        Check(m.CrownTypes.Count == 2 && m.CrownTypes[0] == "C", "sorted crowns");
        Check(m.Profiles.Count == 4 && m.Profiles[0].Id == "P0", "sorted profiles");
        Reject(delegate { m.CrownTypes.Add("X"); }, "immutable crowns");
        Reject(delegate { m.Profiles.Clear(); }, "immutable profiles");
        crowns[1] = "changed"; profiles.Clear();
        Check(m.CrownTypes[0] == "C" && m.Profiles.Count == 4, "defensive copies");
        Reject(delegate { Make(null, new[] { g }); }, "null crowns");
        Reject(delegate { Make(new[] { "C" }, null); }, "null profiles");
        Reject(delegate { Make(new string[0], new[] { g }); }, "no crowns");
        Reject(delegate { Make(new[] { "C" }, new HarGraphicsProfile[0]); }, "no profiles");
        Reject(delegate { Make(new[] { "C", "C" }, new[] { g }); }, "duplicate crowns");
        Reject(delegate { Make(new[] { "C" }, new[] { g, g }); }, "duplicate profiles");
        Reject(delegate { Make(new[] { "C" }, new HarGraphicsProfile[] { null }); }, "null profile");
        Reject(delegate { Make(new[] { "other" }, new[] { g }); }, "unknown crown");
        for (int i = 0; i < 7; i++) { int n = i; Reject(delegate { double[] v = { 1, 1, 0, 0, 0, 0, 0 }; v[n] = 3; Make(new[] { "C" }, new[] { P("x", "Royalty", "C", v[0], v[1], v[2], v[3], v[4], v[5], v[6]) }); }, "outside policy " + i); }
        string xml = m.ToXml();
        HarAlienRaceGraphicsCompatModel round = HarAlienRaceGraphicsCompatModel.FromXml(xml);
        Check(round.ToXml() == xml, "XML roundtrip");
        Check(round.Sha256Digest() == m.Sha256Digest() && m.Sha256Digest().Length == 64, "digest roundtrip");
        Check(round.Profiles.Count == 4 && round.CrownTypes.Count == 2, "roundtrip counts");
        CultureInfo old = System.Threading.Thread.CurrentThread.CurrentCulture;
        try { System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR"); Check(m.ToXml() == xml, "invariant culture"); Check(HarAlienRaceGraphicsCompatModel.FromXml(xml).ToXml() == xml, "invariant parsing"); } finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }
        string[] bad = { "", "<bad/>", xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("<crown", "<unknown"), xml.Replace("name=\"headX\"", "name=\"headY\""), xml.Replace("name=\"headX\"", "name=\"unknown\""), xml.Replace("min=\"1\"", "min=\"NaN\""), xml.Replace("<harGraphics", "<harGraphics extra=\"x\""), xml.Replace("<crown id=\"C\"", "<crown extra=\"x\" id=\"C\""), "<!DOCTYPE harGraphics [<!ENTITY x 'x'>]>" + xml, xml.Replace("<harGraphics version=\"1\">", "<harGraphics version=\"1\"><!-- comment -->"), xml.Replace("dlc=\"Royalty\"", "dlc=\"invalid\"") };
        for (int i = 0; i < bad.Length; i++) { string value = bad[i]; Reject(delegate { HarAlienRaceGraphicsCompatModel.FromXml(value); }, "bad XML " + i); }
        HarAlienRaceGraphicsCompatModel special = Make(new[] { "C" }, new[] { Good("a&b", "Royalty") });
        Check(special.ToXml().Contains("a&amp;b"), "escaped XML");
        Check(HarAlienRaceGraphicsCompatModel.FromXml(special.ToXml()).Profiles[0].Id == "a&b", "escaped roundtrip");
    }
}
