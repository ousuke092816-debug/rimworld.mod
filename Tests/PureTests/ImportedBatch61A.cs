using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Xml;
using System.IO;
using Inheritance.World;

namespace Inheritance.PureTests.Imported
{
internal static class ReleasePackagingTests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch61A", delegate { Inheritance.PureTests.PureAssert.AreEqual(0, RunIsolated()); }); }

    private static int checks;
    private static void Check(bool condition, string name) { checks++; if (!condition) throw new Exception(name); }
    private static void Reject(Action action, string name) { bool rejected = false; try { action(); } catch (ArgumentException) { rejected = true; } catch (FormatException) { rejected = true; } catch (InvalidOperationException) { rejected = true; } catch (XmlException) { rejected = true; } Check(rejected, name); }
    private static byte[] Bytes(string value) { return new UTF8Encoding(false).GetBytes(value); }
    private static string About(ReleasePack p)
    {
        StringBuilder s = new StringBuilder("<ModMetaData><packageId>");
        s.Append(p.Id.ToLowerInvariant()).Append("</packageId><supportedVersions><li>1.7</li></supportedVersions><modVersion>0.4.17</modVersion><modDependencies>");
        foreach (string d in p.LoadAfter) s.Append("<li><packageId>").Append(d.ToLowerInvariant()).Append("</packageId></li>");
        foreach (string d in p.ExternalRequirements) s.Append("<li><packageId>").Append(d).Append("</packageId></li>");
        return s.Append("</modDependencies></ModMetaData>").ToString();
    }
    private static void Add(List<ReleaseFile> files, Dictionary<string, byte[]> data, string pack, string path, byte[] bytes)
    { files.Add(ReleaseFile.FromBytes(pack, path, bytes)); data.Add(pack + "/" + path, bytes); }
    public static int RunIsolated()
    {
        Stopwatch timer = Stopwatch.StartNew();
        List<ReleaseFile> files = new List<ReleaseFile>(); Dictionary<string, byte[]> data = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        IList<ReleasePack> packs = ReleasePackagingPlannerModel.StandardPacks();
        Check(packs.Count == 22, "22 packs");
        XmlDocument folders = new XmlDocument(); folders.LoadXml(ReleasePackagingPlannerModel.LoadFoldersXml());
        XmlNodeList entries = folders.SelectNodes("/loadFolders/v1.7/li");
        Check(entries.Count == 6 && entries[0].InnerText == "/" && entries[1].InnerText == "1.7", "folder roots");
        string[] dlcs = { "royalty", "ideology", "biotech", "odyssey" };
        for (int i = 0; i < dlcs.Length; i++) Check(entries[i + 2].Attributes["IfModActive"].Value == "ludeon.rimworld." + dlcs[i] && entries[i + 2].InnerText == "1.7/DLC/" + dlcs[i], "DLC folder");
        foreach (ReleasePack p in packs)
        {
            Add(files, data, p.Id, "About/About.xml", Bytes(About(p)));
            Add(files, data, p.Id, "LoadFolders.xml", Bytes(ReleasePackagingPlannerModel.LoadFoldersXml()));
            Check(ReleasePackagingPlannerModel.PlannedPaths(p.Id).Contains("1.7/Defs/"), "defs path");
            if (p.Id == "Inheritance.Core" || p.Id == "Inheritance.World" || p.Id == "Inheritance.Colony") Add(files, data, p.Id, "1.7/Assemblies/" + p.Id + ".dll", Bytes(p.Id));
        }
        Add(files, data, "Inheritance.Genes", "1.7/Defs/Genes.xml", Bytes("<Defs/>"));
        ReleasePackagingPlannerModel plan = ReleasePackagingPlannerModel.CreateStandard(files);
        Check(plan.HasRequiredFiles && plan.Files.Count == 48, "complete inventory");
        string manifest = plan.ChecksumManifest(data); Check(manifest.Split('\n').Length == 49 && manifest.Contains("Inheritance.Genes/1.7/Defs/Genes.xml"), "manifest inventory");
        Check(ReleaseFile.FromBytes("Inheritance.Core", "x", Bytes("abc")).Sha256 == "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", "known SHA-256 vector");
        string xml = ReleasePackagingXmlCodec.Write(plan); Check(ReleasePackagingXmlCodec.Read(xml).StateDigest == plan.StateDigest && ReleasePackagingXmlCodec.Write(ReleasePackagingXmlCodec.Read(xml)) == xml, "roundtrip");
        Reject(delegate { ReleasePackagingXmlCodec.Read(xml.Replace("0.4.17", "0.4.16")); }, "version tampering");
        Reject(delegate { ReleasePackagingXmlCodec.Read(xml.Replace("<files>", "<files extra=\"x\">")); }, "unknown attribute");
        Reject(delegate { ReleasePackagingXmlCodec.Read(xml.Replace("<files>", "<files><other/>")); }, "unknown element");
        Reject(delegate { ReleasePackagingXmlCodec.Read("<!DOCTYPE state [<!ENTITY e SYSTEM 'file:///x'>]>" + xml); }, "DTD");
        Reject(delegate { ReleasePackagingXmlCodec.Read(xml.Replace("digest=\"", "digest=\"0")); }, "digest");
        Reject(delegate { new ReleasePackagingPlannerModel("1.6", "0.4.17", packs, files); }, "game version");
        Reject(delegate { new ReleasePackagingPlannerModel("1.7", "0.4.16", packs, files); }, "release version");
        Reject(delegate { ReleasePackagingPlannerModel.ValidateLoadOrder(new ReleasePack[] { new ReleasePack("a", new string[] { "b" }), new ReleasePack("b", new string[] { "a" }) }); }, "cycle");
        Reject(delegate { ReleasePackagingPlannerModel.ValidateLoadOrder(new ReleasePack[] { new ReleasePack("a", new string[] { "missing" }) }); }, "missing dependency");
        Reject(delegate { ReleasePackagingPlannerModel.ValidateLoadOrder(new ReleasePack[] { new ReleasePack("a", null), new ReleasePack("A", null) }); }, "duplicate pack");
        List<ReleaseFile> invalid = new List<ReleaseFile>(files); invalid.Add(files[0]); Reject(delegate { ReleasePackagingPlannerModel.CreateStandard(invalid); }, "duplicate path");
        invalid = new List<ReleaseFile>(files); invalid.Add(new ReleaseFile("Inheritance.Core", "about/about.xml", files[0].Sha256)); Reject(delegate { ReleasePackagingPlannerModel.CreateStandard(invalid); }, "case collision");
        invalid = new List<ReleaseFile>(files); invalid.Add(new ReleaseFile("Inheritance.Core", "About/About.xml/x", files[0].Sha256)); Reject(delegate { ReleasePackagingPlannerModel.CreateStandard(invalid); }, "file directory collision");
        foreach (string path in new string[] { "../x", "a/../x", "C:/x", "x\\y", "CON.txt", "x/", "Anomaly/file.xml" }) { string bad = path; invalid = new List<ReleaseFile>(files); invalid.Add(new ReleaseFile("Inheritance.Core", bad, files[0].Sha256)); Reject(delegate { ReleasePackagingPlannerModel.CreateStandard(invalid); }, "unsafe path " + bad); }
        invalid = new List<ReleaseFile>(files); invalid.Add(new ReleaseFile("Inheritance.Core", "ok", "BAD")); Reject(delegate { ReleasePackagingPlannerModel.CreateStandard(invalid); }, "bad hash");
        Dictionary<string, byte[]> changed = new Dictionary<string, byte[]>(data); changed["Inheritance.Core/About/About.xml"] = Bytes("altered"); Reject(delegate { plan.ChecksumManifest(changed); }, "modified bytes");
        changed = new Dictionary<string, byte[]>(data); changed.Remove("Inheritance.Core/About/About.xml"); Reject(delegate { plan.ChecksumManifest(changed); }, "missing bytes");
        List<ReleaseFile> wrong = new List<ReleaseFile>(files); int idx = wrong.FindIndex(delegate(ReleaseFile f) { return f.PackId == "Inheritance.Core" && f.Path == "About/About.xml"; });
        changed = new Dictionary<string, byte[]>(data); changed["Inheritance.Core/About/About.xml"] = Bytes(About(packs[0]).Replace("0.4.17", "0.4.16")); wrong[idx] = ReleaseFile.FromBytes("Inheritance.Core", "About/About.xml", changed["Inheritance.Core/About/About.xml"]);
        ReleasePackagingPlannerModel invalidVersion = ReleasePackagingPlannerModel.CreateStandard(wrong); Reject(delegate { invalidVersion.ChecksumManifest(changed); }, "wrong About version");
        changed = new Dictionary<string, byte[]>(data); changed["Inheritance.Core/About/About.xml"] = Bytes(About(packs[0]).Replace("</ModMetaData>", "<loadBefore><li>inheritance.world</li></loadBefore></ModMetaData>"));
        wrong = new List<ReleaseFile>(files); wrong[idx] = ReleaseFile.FromBytes("Inheritance.Core", "About/About.xml", changed["Inheritance.Core/About/About.xml"]);
        ReleasePackagingPlannerModel wrongOrder = ReleasePackagingPlannerModel.CreateStandard(wrong); Reject(delegate { wrongOrder.ChecksumManifest(changed); }, "unplanned loadBefore");
        wrong = new List<ReleaseFile>(files); wrong.RemoveAll(delegate(ReleaseFile f) { return f.Path == "1.7/Assemblies/Inheritance.World.dll"; });
        ReleasePackagingPlannerModel incomplete = ReleasePackagingPlannerModel.CreateStandard(wrong); Check(!incomplete.HasRequiredFiles, "missing assembly"); Reject(delegate { incomplete.ChecksumManifest(data); }, "incomplete manifest");
        Check(timer.ElapsedMilliseconds < 500, "runtime budget");
        Console.WriteLine("Batch 61A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms"); return 0;
    }
}

}
