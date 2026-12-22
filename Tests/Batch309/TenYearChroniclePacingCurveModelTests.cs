using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class TenYearChroniclePacingCurveModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static List<ChroniclePacingYear> Years() { var a = new List<ChroniclePacingYear>(); for (int i = 1; i <= 10; i++) a.Add(new ChroniclePacingYear(i, i % 2 == 0 ? ChroniclePacingPhase.Crisis : ChroniclePacingPhase.Peace, i * 10)); return a; }
    static string Rehash(string xml) { int start = xml.IndexOf(" sha256=\""); int end = xml.IndexOf('"', start + 9); string unsigned = xml.Remove(start, end - start + 1); byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(unsigned)); var b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2")); return unsigned.Insert(start, " sha256=\"" + b.ToString() + "\""); }
    public static int Main() {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            var selected = new List<string>(); for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) selected.Add(dlcs[j]);
            var input = Years(); input.Reverse(); var model = new TenYearChroniclePacingCurveModel(input, selected);
            string xml = model.ToXml(); var copy = TenYearChroniclePacingCurveModel.FromXml(xml);
            Check(xml == copy.ToXml(), "roundtrip " + mask); Check(model.ComputeDigest() == copy.ComputeDigest(), "digest " + mask); Check(copy.Dlcs.Count == selected.Count, "dlcs " + mask);
            for (int i = 1; i <= 10; i++) { var y = copy.ForYear(i); Check(y.Year == i && y.EventDensity == i * 10 && y.Phase == (i % 2 == 0 ? ChroniclePacingPhase.Crisis : ChroniclePacingPhase.Peace), "year " + mask + "/" + i); }
        }
        Check(new ChroniclePacingYear(1, ChroniclePacingPhase.Peace, 0).EventDensity == 0, "minimum");
        Check(new ChroniclePacingYear(10, ChroniclePacingPhase.Crisis, 100).EventDensity == 100, "maximum");
        Reject(delegate { new ChroniclePacingYear(0, ChroniclePacingPhase.Peace, 0); }, "year low"); Reject(delegate { new ChroniclePacingYear(11, ChroniclePacingPhase.Peace, 0); }, "year high");
        Reject(delegate { new ChroniclePacingYear(1, (ChroniclePacingPhase)2, 0); }, "phase"); Reject(delegate { new ChroniclePacingYear(1, ChroniclePacingPhase.Peace, -1); }, "density low"); Reject(delegate { new ChroniclePacingYear(1, ChroniclePacingPhase.Peace, 101); }, "density high");
        Reject(delegate { new TenYearChroniclePacingCurveModel(null, dlcs); }, "null years"); Reject(delegate { new TenYearChroniclePacingCurveModel(Years(), null); }, "null dlcs");
        var missing = Years(); missing.RemoveAt(0); Reject(delegate { new TenYearChroniclePacingCurveModel(missing, dlcs); }, "missing year");
        var duplicate = Years(); duplicate.Add(duplicate[0]); Reject(delegate { new TenYearChroniclePacingCurveModel(duplicate, dlcs); }, "duplicate year");
        var nullYear = Years(); nullYear[0] = null; Reject(delegate { new TenYearChroniclePacingCurveModel(nullYear, dlcs); }, "null year");
        Reject(delegate { new TenYearChroniclePacingCurveModel(Years(), new string[] { "Anomaly" }); }, "Anomaly"); Reject(delegate { new TenYearChroniclePacingCurveModel(Years(), new string[] { "Royalty", "Royalty" }); }, "duplicate dlc"); Reject(delegate { new TenYearChroniclePacingCurveModel(Years(), new string[] { null }); }, "null dlc"); Reject(delegate { new TenYearChroniclePacingCurveModel(Years(), new string[] { "royalty" }); }, "case dlc");
        var m = new TenYearChroniclePacingCurveModel(Years(), dlcs); Reject(delegate { m.ForYear(0); }, "lookup low"); Reject(delegate { m.ForYear(11); }, "lookup high");
        Reject(delegate { TenYearChroniclePacingCurveModel.FromXml(null); }, "null xml"); Reject(delegate { TenYearChroniclePacingCurveModel.FromXml(""); }, "empty xml");
        string original = m.ToXml();
        string[] mutations = { original.Replace("version=\"1\"", "version=\"2\""), original.Replace("version=\"1\"", "version=\"1\" extra=\"x\""), original.Replace("<Dlcs>", "<Dlcs extra=\"x\">"), original.Replace("<Years>", "<Years extra=\"x\">"), original.Replace("<Years>", "<Years><Extra />"), original.Replace("number=\"1\"", "number=\"01\""), original.Replace("phase=\"Peace\"", "phase=\"peace\""), original.Replace("density=\"10\"", "density=\"101\""), original.Replace("<Dlc>Royalty</Dlc>", "<Dlc>Anomaly</Dlc>"), original.Replace("<Dlc>Royalty</Dlc>", "<Dlc>Royalty</Dlc><Dlc>Royalty</Dlc>"), original.Replace("<Year number=\"1\"", "<Year extra=\"x\" number=\"1\""), original.Replace("</Years>", "<Extra /></Years>") };
        foreach (string mutation in mutations) { string altered = Rehash(mutation); Reject(delegate { TenYearChroniclePacingCurveModel.FromXml(altered); }, "rehashed mutation"); }
        Reject(delegate { TenYearChroniclePacingCurveModel.FromXml(original.Replace("density=\"10\"", "density=\"11\"")); }, "digest mismatch");
        Reject(delegate { TenYearChroniclePacingCurveModel.FromXml("<!DOCTYPE x [<!ENTITY e 'x'>]>" + original); }, "DTD");
        Console.WriteLine(passed + " passed / " + failed + " failed"); return failed == 0 ? 0 : 1;
    }
}
