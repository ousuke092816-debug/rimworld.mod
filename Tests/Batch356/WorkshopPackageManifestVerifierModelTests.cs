using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using Inheritance.Core;

public static class WorkshopPackageManifestVerifierModelTests
{
    static int passed, failed;
    static string H = new string('a', 64);
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static WorkshopPackageFile F(string path, long size) { return new WorkshopPackageFile(path, size, H); }
    static WorkshopPackageManifestVerifierModel M(WorkshopPackageFile[] files, string[] dlcs) { return new WorkshopPackageManifestVerifierModel(files, dlcs); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf(" digest=\"") + 9;
        string payload = xml.Remove(start - 9, 74);
        byte[] bytes;
        using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder hash = new StringBuilder();
        foreach (byte b in bytes) hash.Append(b.ToString("x2"));
        return xml.Substring(0, start) + hash + xml.Substring(start + 64);
    }
    public static int Main()
    {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        WorkshopPackageFile a = F("a.txt", 0), b = F("dir/b.txt", long.MaxValue), sums = F("SHA256SUMS.txt", 10);
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(names[i]);
            WorkshopPackageManifestVerifierModel m = M(new WorkshopPackageFile[] { b, a }, dlcs.ToArray());
            string xml = m.ToXml(); WorkshopPackageManifestVerifierModel copy = WorkshopPackageManifestVerifierModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest == m.Digest, "roundtrip " + mask);
            Check(copy.ListedFileCount == 2 && copy.ZipFileCount == 3 && copy.Dlcs.Count == dlcs.Count, "counts " + mask);
            dlcs.Sort(StringComparer.Ordinal); for (int j = 0; j < dlcs.Count; j++) Check(copy.Dlcs[j] == dlcs[j], "dlc field " + mask);
            Check(copy.Files[0].Path == a.Path && copy.Files[0].Bytes == 0 && copy.Files[0].Sha256 == H && copy.Files[1].Path == b.Path && copy.Files[1].Bytes == long.MaxValue && copy.Files[1].Sha256 == H, "fields " + mask);
            Check(copy.VerifyFiles(new WorkshopPackageFile[] { sums, b, a }), "files " + mask);
            Check(copy.VerifySums(H.ToUpperInvariant() + "  dir/b.txt\r\n" + H + "  a.txt\n"), "sums " + mask);
        }
        WorkshopPackageManifestVerifierModel model = M(new WorkshopPackageFile[] { a, b }, names);
        Check(WorkshopPackageFile.FromBytes("empty", new byte[0]).Sha256 == "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", "empty hash");
        Check(F("x", 1).Sha256 == H, "hash");
        Check(new WorkshopPackageFile("x", 0, H.ToUpperInvariant()).Sha256 == H, "hash case");
        Check(!model.VerifyFiles(new WorkshopPackageFile[] { a, sums }), "missing");
        Check(!model.VerifyFiles(new WorkshopPackageFile[] { a, b, sums, F("extra", 0) }), "extra");
        Check(!model.VerifyFiles(new WorkshopPackageFile[] { a, F("dir/b.txt", 1), sums }), "size");
        Check(!model.VerifyFiles(new WorkshopPackageFile[] { a, new WorkshopPackageFile("dir/b.txt", long.MaxValue, new string('b', 64)), sums }), "hash mismatch");
        Check(!model.VerifyFiles(new WorkshopPackageFile[] { a, b, F("sha256sums.txt", 0) }), "sums case");
        Reject(delegate { model.VerifyFiles(null); }, "null actual");
        Reject(delegate { model.VerifyFiles(new WorkshopPackageFile[] { a, a }); }, "duplicate actual");
        Reject(delegate { model.VerifyFiles(new WorkshopPackageFile[] { null }); }, "null actual row");
        string[] badSums = { "", H + " a.txt", H + "  a.txt\n" + H + "  a.txt", H + "  SHA256SUMS.txt", new string('z', 64) + "  a.txt", H + "  ../x", H + "  A.txt\n" + H + "  dir/b.txt", H + "  a.txt\n" + H + "  dir/b.txt\n\n" };
        foreach (string s in badSums) Check(!model.VerifySums(s), "invalid sums " + s.Length);
        Reject(delegate { model.VerifySums(null); }, "null sums");
        string[] paths = { null, "", " ", "/a", "a/", "a//b", "a/../b", "./a", "a/ b", "a\\b", "C:a", "a\nb" };
        foreach (string p in paths) Reject(delegate { F(p, 0); }, "path");
        Reject(delegate { F("x", -1); }, "negative size");
        foreach (string h in new string[] { null, "", new string('a', 63), new string('z', 64) }) Reject(delegate { new WorkshopPackageFile("x", 0, h); }, "hash invalid");
        Reject(delegate { WorkshopPackageFile.FromBytes("x", null); }, "null bytes");
        Reject(delegate { M(null, names); }, "null files");
        Reject(delegate { M(new WorkshopPackageFile[0], null); }, "null dlcs");
        Reject(delegate { M(new WorkshopPackageFile[] { null }, names); }, "null row");
        Reject(delegate { M(new WorkshopPackageFile[] { a, F("A.TXT", 0) }, names); }, "duplicate path");
        Reject(delegate { M(new WorkshopPackageFile[] { sums }, names); }, "self excluded");
        foreach (string d in new string[] { "Anomaly", "royalty", "", null, "Unknown" }) Reject(delegate { M(new WorkshopPackageFile[0], new string[] { d }); }, "unsupported dlc");
        Reject(delegate { M(new WorkshopPackageFile[0], new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        WorkshopPackageManifestVerifierModel empty = M(new WorkshopPackageFile[0], new string[0]);
        Check(empty.VerifySums("") && empty.VerifyFiles(new WorkshopPackageFile[] { sums }), "empty manifest");
        Check(WorkshopPackageManifestVerifierModel.FromXml(empty.ToXml()).ToXml() == empty.ToXml(), "empty roundtrip");
        string xml0 = model.ToXml();
        string[] mutations = {
            xml0.Replace("listedFiles=\"2\"", "listedFiles=\"3\""),
            xml0.Replace("zipFiles=\"3\"", "zipFiles=\"4\""),
            xml0.Replace("name=\"Royalty\"", "name=\"Anomaly\""),
            xml0.Replace("name=\"Royalty\"", "name=\"Royalty\" extra=\"x\""),
            xml0.Replace("<Dlc ", "<Unknown "),
            xml0.Replace("path=\"a.txt\"", "path=\"../x\""),
            xml0.Replace("bytes=\"0\"", "bytes=\"-1\""),
            xml0.Replace("sha256=\"" + H + "\"", "sha256=\"bad\""),
            xml0.Replace("<File ", "<File extra=\"x\" "),
            xml0.Replace("<WorkshopManifest ", "<WorkshopManifest extra=\"x\" ")
        };
        foreach (string x in mutations) { Reject(delegate { WorkshopPackageManifestVerifierModel.FromXml(x); }, "mutation"); Reject(delegate { WorkshopPackageManifestVerifierModel.FromXml(Rehash(x)); }, "rehashed mutation"); }
        Reject(delegate { WorkshopPackageManifestVerifierModel.FromXml(xml0.Replace("a.txt", "c.txt")); }, "stale digest");
        Reject(delegate { WorkshopPackageManifestVerifierModel.FromXml("<!DOCTYPE WorkshopManifest [<!ENTITY x 'evil'>]>" + xml0); }, "DTD");
        Reject(delegate { WorkshopPackageManifestVerifierModel.FromXml(null); }, "null xml");
        Reject(delegate { WorkshopPackageManifestVerifierModel.FromXml("<x/>"); }, "root");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
