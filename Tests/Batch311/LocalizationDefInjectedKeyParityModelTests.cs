using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class LocalizationDefInjectedKeyParityModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static LocalizationParityEntry E(string d, string k, string t) { return new LocalizationParityEntry(d, k, t); }
    static LocalizationDefInjectedKeyParityModel M(LocalizationParityEntry[] a, LocalizationParityEntry[] b) { return new LocalizationDefInjectedKeyParityModel(a, b, "简体"); }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<parity", StringComparison.Ordinal);
        int end = xml.IndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        using (SHA256 sha = SHA256.Create()) {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder sb = new StringBuilder(); foreach (byte b in bytes) sb.Append(b.ToString("x2"));
            return "<snapshot digest=\"" + sb.ToString() + "\">" + payload + "</snapshot>";
        }
    }
    public static int Main() {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string d in dlcs) {
            LocalizationParityEntry[] a = { E(d, "k", "English & <tag>") };
            LocalizationParityEntry[] b = { E(d, "k", "日本語") };
            LocalizationDefInjectedKeyParityModel m = M(a,b);
            Check(m.IsValid, d + " valid"); Check(m.MissingKeys.Count == 0, d + " missing");
            Check(m.OrphanKeys.Count == 0, d + " orphan"); Check(m.SimplifiedKeys.Count == 0, d + " simplified");
            string xml = m.ToXml(); LocalizationDefInjectedKeyParityModel round = LocalizationDefInjectedKeyParityModel.FromXml(xml);
            Check(round.ToXml() == xml, d + " roundtrip"); Check(round.Digest == m.Digest, d + " digest");
            Check(round.English[0].Text == a[0].Text && round.Japanese[0].Text == b[0].Text, d + " text");
        }
        LocalizationParityEntry[] src = { E("Royalty", "z", "one"), E("Biotech", "a", "two"), E("Royalty", "same", "three") };
        LocalizationParityEntry[] dst = { E("Odyssey", "x", "简"), E("Royalty", "same", "体"), E("Biotech", "a", "ok") };
        LocalizationDefInjectedKeyParityModel p = M(src,dst);
        Check(!p.IsValid, "invalid parity"); Check(p.MissingKeys.Count == 1 && p.MissingKeys[0] == "Royalty:z", "missing");
        Check(p.OrphanKeys.Count == 1 && p.OrphanKeys[0] == "Odyssey:x", "orphan");
        Check(p.SimplifiedKeys.Count == 2 && p.SimplifiedKeys[0] == "Odyssey:x" && p.SimplifiedKeys[1] == "Royalty:same", "sorted simplified");
        Check(p.English[0].Dlc == "Biotech", "sorted entries");
        Check(LocalizationDefInjectedKeyParityModel.FromXml(p.ToXml()).ToXml() == p.ToXml(), "invalid report roundtrip");
        Reject(delegate { p.English.Add(src[0]); }, "readonly entries"); Reject(delegate { p.MissingKeys.Add("x"); }, "readonly report");
        string[] badDlc = { null, "", "Anomaly", "royalty", " Royalty", "Core" };
        foreach (string d in badDlc) Reject(delegate { E(d,"k","t"); }, "bad dlc " + d);
        string[] bad = { null, "", " ", " x", "x ", "\u0001", new string('x',65537) };
        foreach (string s in bad) { Reject(delegate { E("Royalty",s,"t"); }, "bad key"); Reject(delegate { E("Royalty","k",s); }, "bad text"); }
        Check(E("Royalty",new string('x',65536),"t").Key.Length == 65536, "max key");
        Check(E("Royalty","k",new string('x',65536)).Text.Length == 65536, "max text");
        LocalizationParityEntry[] one = { E("Royalty","k","t") };
        Reject(delegate { M(null,one); }, "null source"); Reject(delegate { M(one,null); }, "null translation");
        Reject(delegate { M(new LocalizationParityEntry[0],one); }, "empty source"); Reject(delegate { M(one,new LocalizationParityEntry[0]); }, "empty translation");
        Reject(delegate { M(new LocalizationParityEntry[] { null },one); }, "null entry");
        Reject(delegate { M(new LocalizationParityEntry[] { one[0],one[0] },one); }, "duplicate source");
        Reject(delegate { M(one,new LocalizationParityEntry[] { one[0],one[0] }); }, "duplicate translation");
        string[] forbidden = { null, "", " ", "aa", "\ud800", " x" };
        foreach (string f in forbidden) Reject(delegate { new LocalizationDefInjectedKeyParityModel(one,one,f); }, "forbidden invalid");
        string good = M(one,one).ToXml();
        Reject(delegate { LocalizationDefInjectedKeyParityModel.FromXml(null); }, "null xml");
        Reject(delegate { LocalizationDefInjectedKeyParityModel.FromXml(""); }, "empty xml");
        Reject(delegate { LocalizationDefInjectedKeyParityModel.FromXml(new string('x',20000001)); }, "oversize xml");
        Reject(delegate { LocalizationDefInjectedKeyParityModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + good); }, "DTD");
        Reject(delegate { LocalizationDefInjectedKeyParityModel.FromXml(good.Replace("digest=\"", "digest=\"0")); }, "bad digest");
        string[] mutations = {
            good.Replace("<parity ", "<parity extra=\"x\" "),
            good.Replace("forbidden=\"简体\"", "forbidden=\"aa\""),
            good.Replace("dlc=\"Royalty\"", "dlc=\"Anomaly\""),
            good.Replace("key=\"k\"", "key=\"\""),
            good.Replace("<english>", "<english extra=\"x\">"),
            good.Replace("<english>", "<wrong>").Replace("</english>", "</wrong>"),
            good.Replace("<entry ", "<entry extra=\"x\" "),
            good.Replace("<japanese>", "<japanese><unexpected />"),
            good.Replace(">t</entry>", "><b>t</b></entry>"),
            good.Replace("<entry dlc=\"Royalty\" key=\"k\">t</entry>", "<entry key=\"k\" dlc=\"Royalty\">t</entry>")
        };
        foreach (string mutation in mutations) { string changed = Rehash(mutation); Check(changed != good, "mutation effective"); Reject(delegate { LocalizationDefInjectedKeyParityModel.FromXml(changed); }, "rehashed mutation"); }
        Console.WriteLine("passed=" + passed + " failed=" + failed); return failed == 0 ? 0 : 1;
    }
}
