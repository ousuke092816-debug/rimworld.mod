using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class HospitalityDistrictVisitorLedgerModelTests
{
    static int passed, failed;
    static void Check(bool value, string label) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + label); } }
    static void Reject(Action action, string label) { try { action(); Check(false, label); } catch (Exception) { Check(true, label); } }
    static HospitalityDistrictVisitor V(string id, int a, int b, int c, int d, int e) { return new HospitalityDistrictVisitor(id, "Starmound", "gift & <token>", a, b, c, d, e); }
    static HospitalityDistrictVisitorLedgerModel M(int cap, string[] packs, params HospitalityDistrictVisitor[] people) { return new HospitalityDistrictVisitorLedgerModel(cap, packs, people); }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<ledger", StringComparison.Ordinal);
        int end = xml.IndexOf("</hospitality>", StringComparison.Ordinal);
        string body = xml.Substring(start, end - start);
        byte[] bytes;
        using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(body));
        StringBuilder hash = new StringBuilder(); foreach (byte b in bytes) hash.Append(b.ToString("x2"));
        return "<hospitality digest=\"" + hash + "\">" + body + "</hospitality>";
    }
    public static int Main() {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        HospitalityDistrictVisitor a = V("a", 0, 50, 100, 100, 51);
        Check(a.Satisfaction == 50, "average"); Check(a.SpyAlert == 75, "spy rounding");
        Check(V("z", 100, 100, 100, 0, 100).SpyAlert == 0, "spy clamp");
        Check(V("z", 0, 0, 1, 0, 0).Satisfaction == 0, "average rounding");
        for (int mask = 0; mask < 16; mask++) {
            List<string> packs = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) packs.Add(names[i]);
            HospitalityDistrictVisitorLedgerModel m = M(2, packs.ToArray(), V("b", 100, 0, 0, 0, 100), a);
            string xml = m.ToXml(); HospitalityDistrictVisitorLedgerModel copy = HospitalityDistrictVisitorLedgerModel.FromXml(xml);
            Check(copy.ToXml() == xml, "round trip " + mask); Check(copy.Digest() == m.Digest(), "digest " + mask);
            Check(copy.Visitors.Count == 2 && copy.Visitors[0].Id == "a" && copy.Visitors[0].Gift == a.Gift && copy.AvailableSlots == 0, "fields " + mask);
            Check(copy.Dlcs.Count == packs.Count, "packs " + mask);
        }
        Check(M(0, new string[0]).AvailableSlots == 0, "zero capacity");
        Check(M(10000, new string[0]).AvailableSlots == 10000, "max capacity");
        Reject(delegate { M(-1, names); }, "negative capacity"); Reject(delegate { M(10001, names); }, "large capacity");
        Reject(delegate { M(1, null); }, "null packs"); Reject(delegate { new HospitalityDistrictVisitorLedgerModel(1, names, null); }, "null people");
        Reject(delegate { M(0, names, a); }, "overflow"); Reject(delegate { M(2, names, a, a); }, "duplicate visitor");
        Reject(delegate { M(1, names, (HospitalityDistrictVisitor)null); }, "null visitor");
        Reject(delegate { M(0, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        foreach (string pack in new string[] { "Anomaly", "royalty", "", null, "Unknown" }) { string p = pack; Reject(delegate { M(0, new string[] { p }); }, "unsupported dlc"); }
        foreach (string s in new string[] { null, "", " ", " x", "x ", "x\u0001" }) { string t = s; Reject(delegate { new HospitalityDistrictVisitor(t, "c", "g", 0, 0, 0, 0, 0); }, "bad id"); Reject(delegate { new HospitalityDistrictVisitor("i", t, "g", 0, 0, 0, 0, 0); }, "bad culture"); Reject(delegate { new HospitalityDistrictVisitor("i", "c", t, 0, 0, 0, 0, 0); }, "bad gift"); }
        for (int i = 0; i < 5; i++) { for (int j = 0; j < 2; j++) { int[] x = { 0, 0, 0, 0, 0 }; x[i] = j == 0 ? -1 : 101; Reject(delegate { V("x", x[0], x[1], x[2], x[3], x[4]); }, "bad score"); } }
        string good = M(2, new string[] { "Royalty" }, a).ToXml();
        string[] mutations = { good.Replace("capacity=\"2\"", "capacity=\"2\" extra=\"x\""), good.Replace("id=\"a\"", "id=\"a\" extra=\"x\""), good.Replace("<visitor ", "<unknown "), good.Replace("<dlc name=\"Royalty\" />", "<dlc name=\"Anomaly\" />"), good.Replace("comfort=\"0\"", "comfort=\"101\""), good.Replace("<visitor ", "<visitor><nested /></visitor><visitor "), good.Replace("capacity=\"2\"", "capacity=\"02\"") };
        foreach (string mutation in mutations) { string x = Rehash(mutation); Check(x != good, "mutation applied"); Reject(delegate { HospitalityDistrictVisitorLedgerModel.FromXml(x); }, "rehashed mutation"); }
        Reject(delegate { HospitalityDistrictVisitorLedgerModel.FromXml("<!DOCTYPE hospitality [<!ENTITY x 'x'>]>" + good); }, "DTD");
        Reject(delegate { HospitalityDistrictVisitorLedgerModel.FromXml(good.Replace("comfort=\"0\"", "comfort=\"1\"")); }, "stale digest");
        Reject(delegate { HospitalityDistrictVisitorLedgerModel.FromXml(null); }, "null xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
