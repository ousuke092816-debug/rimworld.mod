using System;
using System.Collections.Generic;
using System.Text;
using Inheritance.World;

internal static class WorkshopPackageAuditModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Mods = { "Inheritance.Core", "Inheritance.World", "Inheritance.Colony" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+ip1sAAAAASUVORK5CYII=");
    private static string Excluded { get { return new string(new char[] { (char)65, (char)110, (char)111, (char)109, (char)97, (char)108, (char)121 }); } }

    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject<T>(Action operation, string name) where T : Exception
    {
        try { operation(); Check(false, name + " accepted"); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " unexpected " + e.GetType().Name); }
    }
    private static byte[] Bytes(string value) { return Encoding.UTF8.GetBytes(value); }
    private static WorkshopAuditFile FileText(string path, string value) { return new WorkshopAuditFile(path, Bytes(value)); }
    private static string Folders(bool gates)
    {
        string result = "<loadFolders><v1.7><li>/</li>";
        if (gates) foreach (string dlc in Dlcs) result += "<li IfModActive=\"Ludeon.RimWorld." + dlc + "\">Compat/" + dlc + "</li>";
        return result + "</v1.7></loadFolders>";
    }
    private static List<WorkshopAuditFile> Inventory()
    {
        List<WorkshopAuditFile> files = new List<WorkshopAuditFile>();
        foreach (string mod in Mods)
        {
            files.Add(FileText(mod + "/About/About.xml", "<ModMetaData><packageId>" + mod.ToLowerInvariant() + "</packageId></ModMetaData>"));
            files.Add(new WorkshopAuditFile(mod + "/About/Preview.png", Png));
            files.Add(FileText(mod + "/LoadFolders.xml", Folders(true)));
            foreach (string lang in new string[] { "English", "Japanese" }) files.Add(FileText(mod + "/Languages/" + lang + "/Keyed/Test.xml", "<LanguageData><key>value</key></LanguageData>"));
            foreach (string dlc in Dlcs) files.Add(FileText(mod + "/Compat/" + dlc + "/Test.xml", "<Defs/>"));
        }
        return files;
    }
    private static WorkshopPackageAuditSnapshot Snapshot(List<WorkshopAuditFile> files) { return new WorkshopPackageAuditSnapshot(files, true); }
    private static List<WorkshopAuditFile> Replace(List<WorkshopAuditFile> files, string path, WorkshopAuditFile replacement)
    {
        List<WorkshopAuditFile> result = new List<WorkshopAuditFile>();
        foreach (WorkshopAuditFile f in files) if (f.Path != path) result.Add(f); else if (replacement != null) result.Add(replacement);
        return result;
    }
    private static bool Fails(List<WorkshopAuditFile> files) { return !WorkshopPackageAudit.Inspect(Snapshot(files)).Passed; }
    private static void Run()
    {
        List<WorkshopAuditFile> files = Inventory();
        WorkshopPackageAuditSnapshot snapshot = Snapshot(files);
        WorkshopPackageAuditResult good = WorkshopPackageAudit.Inspect(snapshot);
        if (!good.Passed) foreach (string issue in good.Issues) Console.WriteLine("Fixture: " + issue);
        Check(good.Passed, "complete inventory");
        Check(good.Issues.Count == 0, "no issues");
        Check(snapshot.Files.Count == 27, "all files retained");
        Check(snapshot.InventoryComplete, "complete flag");
        Check(!WorkshopPackageAudit.Inspect(new WorkshopPackageAuditSnapshot(files, false)).Passed, "incomplete inventory");
        Check(!WorkshopPackageAudit.Inspect(Snapshot(new List<WorkshopAuditFile>())).Passed, "empty inventory");
        for (int i = 1; i < snapshot.Files.Count; i++) Check(StringComparer.Ordinal.Compare(snapshot.Files[i - 1].Path, snapshot.Files[i].Path) < 0, "sort order " + i);
        foreach (string mod in Mods)
        {
            string metadata = mod + "/About/About.xml";
            string preview = mod + "/About/Preview.png";
            string folder = mod + "/LoadFolders.xml";
            Check(Fails(Replace(files, metadata, null)), "missing metadata " + mod);
            Check(Fails(Replace(files, metadata, FileText(metadata, "<ModMetaData><packageId>wrong</packageId></ModMetaData>"))), "wrong ID " + mod);
            Check(Fails(Replace(files, preview, null)), "missing preview " + mod);
            byte[] badPng = (byte[])Png.Clone(); badPng[29] ^= 1;
            Check(Fails(Replace(files, preview, new WorkshopAuditFile(preview, badPng))), "bad PNG CRC " + mod);
            Check(Fails(Replace(files, folder, null)), "missing folder " + mod);
            Check(Fails(Replace(files, folder, FileText(folder, Folders(false)))), "missing gates " + mod);
            foreach (string lang in new string[] { "English", "Japanese" })
                Check(Fails(Replace(files, mod + "/Languages/" + lang + "/Keyed/Test.xml", null)), "missing translation " + mod + " " + lang);
            foreach (string dlc in Dlcs)
            {
                string gate = "<li IfModActive=\"Ludeon.RimWorld." + dlc + "\">Compat/" + dlc + "</li>";
                Check(Fails(Replace(files, folder, FileText(folder, Folders(true).Replace(gate, "")))), "ungated " + mod + " " + dlc);
                Check(Fails(Replace(files, folder, FileText(folder, Folders(true).Replace(gate, gate + gate)))), "duplicate gate " + mod + " " + dlc);
                Check(Fails(Replace(files, folder, FileText(folder, Folders(true).Replace("Ludeon.RimWorld." + dlc, "wrong")))), "wrong gate " + mod + " " + dlc);
            }
        }
        List<WorkshopAuditFile> extra = Inventory(); extra.Add(FileText("Other/test.txt", "x"));
        Check(Fails(extra), "unknown root");
        extra = Inventory(); extra.Add(FileText("Inheritance.Core/Compat/Unknown/test.txt", "x"));
        Check(Fails(extra), "unknown DLC");
        byte[] source = Bytes("abc"); WorkshopAuditFile immutable = new WorkshopAuditFile("Inheritance.Core/x", source); source[0] = 0;
        Check(immutable.Contents[0] == (byte)'a', "constructor clones bytes");
        byte[] returned = immutable.Contents; returned[0] = 0; Check(immutable.Contents[0] == (byte)'a', "getter clones bytes");
        Check(immutable.Sha256 == "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", "known SHA256");
        Check(new WorkshopAuditFile("Inheritance.Core/empty", new byte[0]).Length == 0, "zero bytes");
        Reject<ArgumentNullException>(delegate { new WorkshopAuditFile(null, new byte[0]); }, "null path");
        Reject<ArgumentNullException>(delegate { new WorkshopAuditFile("Inheritance.Core/x", null); }, "null bytes");
        foreach (string path in new string[] { "", "single", "/a", "a/", "a//b", "a/../b", "a/./b", "a/b.", "a/b ", "a/ab:c", "a/a\\b", "a/ab?c", new string('a', 1025) })
        {
            string testPath = path;
            Reject<ArgumentException>(delegate { new WorkshopAuditFile(testPath, new byte[0]); }, "invalid path " + testPath);
        }
        Check(new WorkshopAuditFile("a/" + new string('b', 1022), new byte[0]).Path.Length == 1024, "maximum path length");
        Reject<ArgumentOutOfRangeException>(delegate { new WorkshopAuditFile("a/b", new byte[16 * 1024 * 1024 + 1]); }, "oversize contents");
        Reject<ArgumentException>(delegate { new WorkshopAuditFile("a/" + Excluded.ToLowerInvariant(), new byte[0]); }, "excluded path");
        foreach (Encoding encoding in new Encoding[] { Encoding.UTF8, Encoding.Unicode, Encoding.BigEndianUnicode, Encoding.UTF32 })
        {
            Encoding enc = encoding;
            Reject<ArgumentException>(delegate { new WorkshopAuditFile("a/b", enc.GetBytes(Excluded.ToUpperInvariant())); }, "excluded content " + enc.WebName);
        }
        Reject<System.Xml.XmlException>(delegate { FileText("a/b.xml", "<x>&#65;" + Excluded.Substring(1) + "</x>"); }, "encoded excluded value");
        Reject<System.Xml.XmlException>(delegate { FileText("a/b.xml", "<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///x'>]><x>&e;</x>"); }, "file DTD");
        Reject<System.Xml.XmlException>(delegate { FileText("a/b.xml", "<x>"); }, "malformed file XML");
        Reject<ArgumentNullException>(delegate { new WorkshopPackageAuditSnapshot(null, true); }, "null entries");
        Reject<ArgumentException>(delegate { new WorkshopPackageAuditSnapshot(new WorkshopAuditFile[] { null }, true); }, "null entry");
        Reject<ArgumentException>(delegate { new WorkshopPackageAuditSnapshot(new WorkshopAuditFile[] { files[0], files[0] }, true); }, "duplicate path");
        Reject<ArgumentException>(delegate { new WorkshopPackageAuditSnapshot(new WorkshopAuditFile[] { new WorkshopAuditFile("a/B", new byte[0]), new WorkshopAuditFile("a/b", new byte[0]) }, true); }, "case duplicate");
        Reject<ArgumentNullException>(delegate { WorkshopPackageAudit.Inspect(null); }, "null inspection");
        Dictionary<string, string> manifest = new Dictionary<string, string>();
        foreach (WorkshopAuditFile f in snapshot.Files) manifest.Add(f.Path, f.Sha256);
        Check(WorkshopPackageAudit.VerifyManifest(snapshot, manifest), "valid manifest");
        Dictionary<string, string> altered = new Dictionary<string, string>(manifest); altered[snapshot.Files[0].Path] = new string('0', 64);
        Check(!WorkshopPackageAudit.VerifyManifest(snapshot, altered), "incorrect manifest hash");
        altered = new Dictionary<string, string>(manifest); altered.Remove(snapshot.Files[0].Path);
        Check(!WorkshopPackageAudit.VerifyManifest(snapshot, altered), "missing manifest entry");
        altered = new Dictionary<string, string>(manifest); altered[snapshot.Files[0].Path] = "bad";
        Reject<ArgumentException>(delegate { WorkshopPackageAudit.VerifyManifest(snapshot, altered); }, "malformed manifest hash");
        Reject<ArgumentNullException>(delegate { WorkshopPackageAudit.VerifyManifest(null, manifest); }, "null manifest snapshot");
        Reject<ArgumentNullException>(delegate { WorkshopPackageAudit.VerifyManifest(snapshot, null); }, "null manifest");
        string xml = WorkshopPackageAuditXml.Write(snapshot);
        WorkshopPackageAuditSnapshot restored = WorkshopPackageAuditXml.Read(xml);
        Check(WorkshopPackageAuditXml.Write(restored) == xml, "canonical XML byte equality");
        Check(restored.Files.Count == snapshot.Files.Count && restored.InventoryComplete == snapshot.InventoryComplete, "roundtrip snapshot fields");
        for (int i = 0; i < snapshot.Files.Count; i++)
        {
            WorkshopAuditFile a = snapshot.Files[i], b = restored.Files[i];
            Check(a.Path == b.Path && a.Sha256 == b.Sha256 && Convert.ToBase64String(a.Contents) == Convert.ToBase64String(b.Contents), "roundtrip file " + i);
        }
        string partialXml = WorkshopPackageAuditXml.Write(new WorkshopPackageAuditSnapshot(files, false));
        Check(WorkshopPackageAuditXml.Write(WorkshopPackageAuditXml.Read(partialXml)) == partialXml, "incomplete roundtrip");
        string emptyXml = WorkshopPackageAuditXml.Write(Snapshot(new List<WorkshopAuditFile>()));
        Check(WorkshopPackageAuditXml.Write(WorkshopPackageAuditXml.Read(emptyXml)) == emptyXml, "empty roundtrip");
        Reject<ArgumentNullException>(delegate { WorkshopPackageAuditXml.Write(null); }, "null write");
        Reject<ArgumentNullException>(delegate { WorkshopPackageAuditXml.Read(null); }, "null read");
        Reject<FormatException>(delegate { WorkshopPackageAuditXml.Read(xml.Replace("complete=\"true\"", "complete=\"false\"")); }, "complete tamper");
        Reject<FormatException>(delegate { WorkshopPackageAuditXml.Read(xml.Replace(snapshot.Files[0].Sha256, new string('0', 64))); }, "file digest tamper");
        Reject<FormatException>(delegate { WorkshopPackageAuditXml.Read(" " + xml); }, "noncanonical XML");
        Reject<System.Xml.XmlException>(delegate { WorkshopPackageAuditXml.Read("<!DOCTYPE workshopAudit [<!ENTITY e SYSTEM 'file:///x'>]>" + xml); }, "audit DTD");
        Reject<FormatException>(delegate { WorkshopPackageAuditXml.Read(xml.Replace("complete=\"true\"", "complete=\"invalid\"")); }, "invalid boolean");
    }
    private static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.WriteLine("UNHANDLED: " + e); }
        Console.WriteLine("Passed: " + passed + ", failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
