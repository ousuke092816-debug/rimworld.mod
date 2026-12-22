using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class ReleasePackagingPlannerTests
    {
        private static readonly string[] Dlcs = { "royalty", "ideology", "biotech", "odyssey" };
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        private sealed class Fixture
        {
            public readonly IList<ReleasePack> Packs = ReleasePackagingPlannerModel.StandardPacks();
            public readonly List<ReleaseFile> Files = new List<ReleaseFile>();
            public readonly Dictionary<string, byte[]> Data = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            public readonly ReleasePackagingPlannerModel Plan;
            public readonly string Manifest;
            public readonly string State;
            public Fixture()
            {
                foreach (ReleasePack pack in Packs)
                {
                    Add(pack.Id, "About/About.xml", About(pack));
                    Add(pack.Id, "LoadFolders.xml", ReleasePackagingPlannerModel.LoadFoldersXml());
                    if (HasAssembly(pack.Id)) Add(pack.Id, "1.7/Assemblies/" + pack.Id + ".dll", pack.Id);
                }
                Add("Inheritance.Genes", "1.7/Defs/Genes.xml", "<Defs />");
                Plan = ReleasePackagingPlannerModel.CreateStandard(Files);
                Manifest = Plan.ChecksumManifest(Data);
                State = ReleasePackagingXmlCodec.Write(Plan);
            }
            private void Add(string pack, string path, string content)
            {
                byte[] bytes = Utf8.GetBytes(content);
                Files.Add(ReleaseFile.FromBytes(pack, path, bytes));
                Data.Add(pack + "/" + path, bytes);
            }
        }
        private static bool HasAssembly(string id)
        { return id == "Inheritance.Core" || id == "Inheritance.World" || id == "Inheritance.Colony"; }
        private static string About(ReleasePack pack)
        {
            StringBuilder text = new StringBuilder("<ModMetaData><packageId>");
            text.Append(pack.Id.ToLowerInvariant()).Append("</packageId><supportedVersions><li>1.7</li></supportedVersions><modVersion>0.4.17</modVersion><modDependencies>");
            foreach (string id in pack.LoadAfter) text.Append("<li><packageId>").Append(id.ToLowerInvariant()).Append("</packageId></li>");
            foreach (string id in pack.ExternalRequirements) text.Append("<li><packageId>").Append(id).Append("</packageId></li>");
            return text.Append("</modDependencies></ModMetaData>").ToString();
        }
        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) doc.Load(reader);
            return doc;
        }
        private static string Hash(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        private static void RejectAbout(Fixture fixture, string packId, string xml)
        {
            string path = packId + "/About/About.xml";
            Dictionary<string, byte[]> bytes = new Dictionary<string, byte[]>(fixture.Data, StringComparer.Ordinal);
            bytes[path] = Utf8.GetBytes(xml);
            List<ReleaseFile> files = new List<ReleaseFile>(fixture.Files);
            int index = files.FindIndex(delegate(ReleaseFile f) { return f.PackId == packId && f.Path == "About/About.xml"; });
            files[index] = ReleaseFile.FromBytes(packId, "About/About.xml", bytes[path]);
            ReleasePackagingPlannerModel.CreateStandard(files).ChecksumManifest(bytes);
        }
        private static void RejectBadFile(Fixture fixture, string path, string hash)
        {
            List<ReleaseFile> files = new List<ReleaseFile>(fixture.Files);
            files.Add(new ReleaseFile("Inheritance.Core", path, hash));
            ReleasePackagingPlannerModel.CreateStandard(files);
        }
        public static void Register(TestSuiteRunner runner)
        {
            Fixture fixture = new Fixture();
            runner.Add("FIX06 release accepts optional load-after", delegate {
                string xml = About(fixture.Packs[0]).Replace("</ModMetaData>", "<loadAfter><li>other.mod</li></loadAfter></ModMetaData>");
                RejectAbout(fixture, "Inheritance.Core", xml);
                PureAssert.Throws<ArgumentException>(delegate { RejectAbout(fixture, "Inheritance.Core", xml.Replace("</loadAfter>", "<li>other.mod</li></loadAfter>")); });
            });
            runner.Add("FIX06 all exported About files pass release validation", delegate {
                foreach (Inheritance.Core.PlannedModPack pack in Inheritance.Core.ContentPackExportPlanner.BuildFullPlan().Packs)
                    foreach (Inheritance.Core.PlannedPackFile file in pack.Files)
                        if (file.ContentKind == "AboutXml") RejectAbout(fixture, pack.PackId, file.Utf8Content);
            });
            string folders = ReleasePackagingPlannerModel.LoadFoldersXml();
            XmlDocument doc = Parse(folders);
            XmlNodeList entries = doc.SelectNodes("/loadFolders/v1.7/li");
            runner.Add("Release folders exact structure", delegate {
                PureAssert.AreEqual("loadFolders", doc.DocumentElement.Name); PureAssert.AreEqual(0, doc.DocumentElement.Attributes.Count);
                PureAssert.AreEqual(1, doc.DocumentElement.ChildNodes.Count); PureAssert.AreEqual(0, doc.DocumentElement.FirstChild.Attributes.Count);
                PureAssert.AreEqual(6, entries.Count); PureAssert.AreEqual("/", entries[0].InnerText); PureAssert.AreEqual("1.7", entries[1].InnerText);
                PureAssert.AreEqual(0, entries[0].Attributes.Count); PureAssert.AreEqual(0, entries[1].Attributes.Count);
                PureAssert.AreEqual(-1, folders.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase));
            });
            for (int i = 0; i < Dlcs.Length; i++)
            {
                int index = i; string dlc = Dlcs[i];
                runner.Add("Release folders conditional " + dlc, delegate {
                    XmlNode node = entries[index + 2]; PureAssert.AreEqual(1, node.Attributes.Count);
                    PureAssert.AreEqual("ludeon.rimworld." + dlc, node.Attributes["IfModActive"].Value);
                    PureAssert.AreEqual("1.7/DLC/" + dlc, node.InnerText); PureAssert.AreEqual(1, node.ChildNodes.Count);
                });
            }
            for (int i = 0; i < 16; i++)
            {
                int mask = i;
                runner.Add("Release folder selection DLC mask " + mask, delegate {
                    List<string> actual = new List<string>();
                    foreach (XmlNode node in entries)
                    {
                        XmlAttribute gate = node.Attributes["IfModActive"];
                        if (gate == null) actual.Add(node.InnerText);
                        else for (int j = 0; j < Dlcs.Length; j++) if ((mask & (1 << j)) != 0 && gate.Value == "ludeon.rimworld." + Dlcs[j]) actual.Add(node.InnerText);
                    }
                    List<string> expected = new List<string>(new string[] { "/", "1.7" });
                    for (int j = 0; j < Dlcs.Length; j++) if ((mask & (1 << j)) != 0) expected.Add("1.7/DLC/" + Dlcs[j]);
                    PureAssert.AreEqual(String.Join("|", expected.ToArray()), String.Join("|", actual.ToArray()));
                });
            }
            runner.Add("Release exact pack count and DAG", delegate {
                PureAssert.AreEqual(22, fixture.Packs.Count); ReleasePackagingPlannerModel.ValidateLoadOrder(fixture.Packs);
                PureAssert.AreEqual("Inheritance.Core", fixture.Packs[0].Id);
            });
            foreach (ReleasePack value in fixture.Packs)
            {
                ReleasePack pack = value;
                runner.Add("Release pack planned paths " + pack.Id, delegate {
                    IList<string> paths = ReleasePackagingPlannerModel.PlannedPaths(pack.Id);
                    PureAssert.AreEqual(HasAssembly(pack.Id) ? 10 : 9, paths.Count);
                    foreach (string path in new string[] { "About/About.xml", "LoadFolders.xml", "1.7/Defs/", "1.7/Languages/", "1.7/Patches/" }) PureAssert.IsTrue(paths.Contains(path));
                    foreach (string dlc in Dlcs) PureAssert.IsTrue(paths.Contains("1.7/DLC/" + dlc + "/"));
                    PureAssert.AreEqual(HasAssembly(pack.Id), paths.Contains("1.7/Assemblies/" + pack.Id + ".dll"));
                    foreach (string path in paths) PureAssert.AreEqual(-1, path.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase));
                });
                runner.Add("Release pack dependencies " + pack.Id, delegate {
                    PureAssert.AreEqual(pack.Id == "Inheritance.Core" ? 0 : 1, pack.LoadAfter.Count);
                    if (pack.LoadAfter.Count != 0) PureAssert.AreEqual("Inheritance.Core", pack.LoadAfter[0]);
                    bool species = pack.Id.StartsWith("Inheritance.Species.", StringComparison.Ordinal);
                    bool genes = pack.Id == "Inheritance.Genes";
                    PureAssert.AreEqual(species ? 2 : genes ? 1 : 0, pack.ExternalRequirements.Count);
                    if (species || genes) PureAssert.AreEqual("ludeon.rimworld.biotech", pack.ExternalRequirements[0]);
                    if (species) PureAssert.AreEqual("erdelf.humanoidalienraces", pack.ExternalRequirements[1]);
                });
                runner.Add("Release pack inventory " + pack.Id, delegate {
                    PureAssert.IsTrue(fixture.Data.ContainsKey(pack.Id + "/About/About.xml"));
                    PureAssert.IsTrue(fixture.Data.ContainsKey(pack.Id + "/LoadFolders.xml"));
                    PureAssert.AreEqual(HasAssembly(pack.Id), fixture.Data.ContainsKey(pack.Id + "/1.7/Assemblies/" + pack.Id + ".dll"));
                });
                runner.Add("Release pack manifest " + pack.Id, delegate {
                    string line = Hash(fixture.Data[pack.Id + "/About/About.xml"]) + "  " + pack.Id + "/About/About.xml\n";
                    PureAssert.IsTrue(fixture.Manifest.Contains(line));
                });
            }
            runner.Add("Release inventory collision free and manifest independently verified", delegate {
                PureAssert.IsTrue(fixture.Plan.HasRequiredFiles); PureAssert.AreEqual(48, fixture.Plan.Files.Count);
                HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                string[] lines = fixture.Manifest.Split('\n'); PureAssert.AreEqual(fixture.Plan.Files.Count + 1, lines.Length);
                string previous = null; int index = 0;
                foreach (ReleaseFile file in fixture.Plan.Files)
                {
                    string path = file.PackId + "/" + file.Path; PureAssert.IsTrue(paths.Add(path));
                    if (previous != null) PureAssert.IsTrue(StringComparer.Ordinal.Compare(previous, path) < 0);
                    PureAssert.AreEqual(Hash(fixture.Data[path]) + "  " + path, lines[index++]); previous = path;
                }
                foreach (string path in paths) { int slash = path.IndexOf('/'); while (slash >= 0) { PureAssert.IsFalse(paths.Contains(path.Substring(0, slash))); slash = path.IndexOf('/', slash + 1); } }
                PureAssert.AreEqual("", lines[index]); PureAssert.AreEqual(-1, fixture.Manifest.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase));
            });
            runner.Add("Release SHA256 known vectors", delegate {
                PureAssert.AreEqual("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", ReleaseFile.FromBytes("x", "x", Utf8.GetBytes("abc")).Sha256);
                PureAssert.AreEqual("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", ReleaseFile.FromBytes("x", "x", new byte[0]).Sha256);
            });
            runner.Add("Release manifest and XML deterministic under inventory permutation", delegate {
                List<ReleaseFile> reversed = new List<ReleaseFile>(fixture.Files); reversed.Reverse();
                ReleasePackagingPlannerModel other = ReleasePackagingPlannerModel.CreateStandard(reversed);
                PureAssert.AreEqual(fixture.Manifest, other.ChecksumManifest(fixture.Data)); PureAssert.AreEqual(fixture.State, ReleasePackagingXmlCodec.Write(other));
                PureAssert.AreEqual(fixture.Plan.StateDigest, other.StateDigest);
            });
            runner.Add("Release canonical state round trip", delegate {
                ReleasePackagingPlannerModel read = ReleasePackagingXmlCodec.Read(fixture.State);
                PureAssert.AreEqual(fixture.State, ReleasePackagingXmlCodec.Write(read)); PureAssert.AreEqual(fixture.Manifest, read.ChecksumManifest(fixture.Data));
                XmlDocument stateDoc = Parse(fixture.State); PureAssert.AreEqual(Hash(Utf8.GetBytes(stateDoc.DocumentElement.FirstChild.OuterXml)), read.StateDigest);
            });
            string[] badPaths = { "", "/x", "../x", "./x", "a/../b", "a//b", "x/", "a\\b", "C:/x", "a?b", "a*b", "a<b", "a>b", "a|b", "a\"b", "trailing.", "trailing ", "CON.txt", "prn", "aux.x", "nul", "COM1.txt", "lpt9", "a/AnOmAlY/x", "a/\u0001", "\u00e9", new string('x', 241) };
            foreach (string value in badPaths)
            {
                string path = value;
                runner.Add("Release rejects unsafe path " + Array.IndexOf(badPaths, value), delegate { PureAssert.Throws<ArgumentException>(delegate { RejectBadFile(fixture, path, new string('a', 64)); }); });
            }
            foreach (string value in new string[] { "", "abc", new string('A', 64), new string('g', 64), new string('0', 63), new string('0', 65) })
            {
                string hash = value;
                runner.Add("Release rejects invalid hash " + hash.Length + ":" + (hash.Length == 0 ? "empty" : hash[0].ToString()), delegate { PureAssert.Throws<ArgumentException>(delegate { RejectBadFile(fixture, "valid.xml", hash); }); });
            }
            foreach (string value in new string[] { "About/About.xml", "about/about.xml", "About/About.xml/child" })
            {
                string path = value;
                runner.Add("Release rejects collision " + path, delegate { PureAssert.Throws<ArgumentException>(delegate { RejectBadFile(fixture, path, new string('a', 64)); }); });
            }
            runner.Add("Release rejects unknown pack file", delegate { PureAssert.Throws<ArgumentException>(delegate { List<ReleaseFile> files = new List<ReleaseFile>(fixture.Files); files.Add(new ReleaseFile("unknown", "x", new string('a', 64))); ReleasePackagingPlannerModel.CreateStandard(files); }); });
            runner.Add("Release rejects missing required inventory", delegate { List<ReleaseFile> files = new List<ReleaseFile>(fixture.Files); files.RemoveAll(delegate(ReleaseFile f) { return f.PackId == "Inheritance.World" && f.Path == "1.7/Assemblies/Inheritance.World.dll"; }); ReleasePackagingPlannerModel plan = ReleasePackagingPlannerModel.CreateStandard(files); PureAssert.IsFalse(plan.HasRequiredFiles); PureAssert.Throws<InvalidOperationException>(delegate { plan.ChecksumManifest(fixture.Data); }); });
            runner.Add("Release rejects altered file bytes", delegate { Dictionary<string, byte[]> data = new Dictionary<string, byte[]>(fixture.Data); data["Inheritance.Core/About/About.xml"] = Utf8.GetBytes("changed"); PureAssert.Throws<ArgumentException>(delegate { fixture.Plan.ChecksumManifest(data); }); });
            runner.Add("Release rejects missing file bytes", delegate { Dictionary<string, byte[]> data = new Dictionary<string, byte[]>(fixture.Data); data.Remove("Inheritance.Core/About/About.xml"); PureAssert.Throws<ArgumentException>(delegate { fixture.Plan.ChecksumManifest(data); }); });
            runner.Add("Release rejects null file bytes", delegate { Dictionary<string, byte[]> data = new Dictionary<string, byte[]>(fixture.Data); data["Inheritance.Core/About/About.xml"] = null; PureAssert.Throws<ArgumentException>(delegate { fixture.Plan.ChecksumManifest(data); }); });
            runner.Add("Release rejects substituted byte key", delegate { Dictionary<string, byte[]> data = new Dictionary<string, byte[]>(fixture.Data); data.Remove("Inheritance.Core/About/About.xml"); data.Add("unknown", new byte[0]); PureAssert.Throws<ArgumentException>(delegate { fixture.Plan.ChecksumManifest(data); }); });
            runner.Add("Release rejects wrong game version", delegate { PureAssert.Throws<ArgumentException>(delegate { new ReleasePackagingPlannerModel("1.6", "0.4.17", fixture.Packs, fixture.Files); }); });
            runner.Add("Release rejects wrong release version", delegate { PureAssert.Throws<ArgumentException>(delegate { new ReleasePackagingPlannerModel("1.7", "0.4.16", fixture.Packs, fixture.Files); }); });
            runner.Add("Release rejects unknown planned pack", delegate { PureAssert.Throws<ArgumentException>(delegate { ReleasePackagingPlannerModel.PlannedPaths("unknown"); }); });
            ReleasePack[][] badOrders = {
                new ReleasePack[] { new ReleasePack("a", new string[] { "missing" }) },
                new ReleasePack[] { new ReleasePack("a", new string[] { "a" }) },
                new ReleasePack[] { new ReleasePack("a", new string[] { "b" }), new ReleasePack("b", new string[] { "a" }) },
                new ReleasePack[] { new ReleasePack("a", null), new ReleasePack("A", null) },
                new ReleasePack[] { new ReleasePack("a", null), new ReleasePack("b", new string[] { "a", "a" }) },
                new ReleasePack[] { new ReleasePack("a", new string[] { "b" }), new ReleasePack("b", null) },
                new ReleasePack[] { null }
            };
            for (int i = 0; i < badOrders.Length; i++) { ReleasePack[] order = badOrders[i]; runner.Add("Release rejects invalid DAG " + i, delegate { PureAssert.Throws<ArgumentException>(delegate { ReleasePackagingPlannerModel.ValidateLoadOrder(order); }); }); }
            string[] stateTamper = {
                fixture.State.Replace("digest=\"", "digest=\"0"), fixture.State.Replace("gameVersion=\"1.7\"", "gameVersion=\"1.6\""),
                fixture.State.Replace("releaseVersion=\"0.4.17\"", "releaseVersion=\"0.4.16\""), fixture.State.Replace("<files>", "<files extra=\"x\">"),
                fixture.State.Replace("<files>", "<files><extra />"), fixture.State.Replace("<packs>", "<packs><pack id=\"extra\" />"),
                fixture.State.Replace("<after id=", "<other id="), fixture.State.Replace("<requires id=", "<other id="),
                fixture.State.Replace("<state ", "<state extra=\"x\" "), fixture.State.Replace("</state>", "<extra /></state>"),
                " " + fixture.State, fixture.State + " ", "<?xml version=\"1.0\"?>" + fixture.State,
                "<!DOCTYPE state [<!ENTITY x SYSTEM 'file:///missing'>]>" + fixture.State, "<state>", "<state />",
                fixture.State.Replace("Inheritance.Core", "Inheritance.C0re"), fixture.State.Replace("sha256=\"", "sha256=\"0")
            };
            for (int i = 0; i < stateTamper.Length; i++) { string altered = stateTamper[i]; runner.Add("Release rejects state tamper " + i, delegate { PureAssert.Throws<FormatException>(delegate { ReleasePackagingXmlCodec.Read(altered); }); }); }
            runner.Add("Release rejects null state", delegate { PureAssert.Throws<ArgumentException>(delegate { ReleasePackagingXmlCodec.Read(null); }); });
            runner.Add("Release rejects oversized state", delegate { PureAssert.Throws<ArgumentException>(delegate { ReleasePackagingXmlCodec.Read(new string('x', 4000001)); }); });
            string coreAbout = About(fixture.Packs[0]);
            string[] badAbout = {
                coreAbout.Replace("inheritance.core", "inheritance.world"), coreAbout.Replace("0.4.17", "0.4.16"), coreAbout.Replace("<li>1.7</li>", "<li>1.6</li>"),
                coreAbout.Replace("<li>1.7</li>", "<li>1.7</li><li>1.7</li>"), coreAbout.Replace("</ModMetaData>", "<packageId>inheritance.core</packageId></ModMetaData>"),
                coreAbout.Replace("</ModMetaData>", "<loadBefore><li>inheritance.world</li></loadBefore></ModMetaData>"),
                coreAbout.Replace("</ModMetaData>", "<description>AnOmAlY</description></ModMetaData>"),
                coreAbout.Replace("</modDependencies>", "<li><packageId>other.mod</packageId></li></modDependencies>"),
                coreAbout.Replace("</ModMetaData>", "<loadAfter><li>bad package</li></loadAfter></ModMetaData>"),
                "<!DOCTYPE ModMetaData [<!ENTITY x SYSTEM 'file:///missing'>]>" + coreAbout, "<ModMetaData>",
                coreAbout.Replace("<ModMetaData>", "<Wrong>" ).Replace("</ModMetaData>", "</Wrong>")
            };
            for (int i = 0; i < badAbout.Length; i++)
            {
                string xml = badAbout[i]; int number = i;
                runner.Add("Release rejects rehashed invalid About " + i, delegate {
                    if (number == 9 || number == 10) PureAssert.Throws<XmlException>(delegate { RejectAbout(fixture, "Inheritance.Core", xml); });
                    else PureAssert.Throws<ArgumentException>(delegate { RejectAbout(fixture, "Inheritance.Core", xml); });
                });
            }
            runner.Add("Release rejects removed required DLC dependency", delegate { string about = About(fixture.Packs[3]).Replace("<li><packageId>ludeon.rimworld.biotech</packageId></li>", ""); PureAssert.Throws<ArgumentException>(delegate { RejectAbout(fixture, "Inheritance.Genes", about); }); });
            runner.Add("Release rejects rehashed altered LoadFolders", delegate {
                Dictionary<string, byte[]> data = new Dictionary<string, byte[]>(fixture.Data); string path = "Inheritance.Core/LoadFolders.xml";
                data[path] = Utf8.GetBytes(folders.Replace("odyssey", "biotech")); List<ReleaseFile> files = new List<ReleaseFile>(fixture.Files);
                int index = files.FindIndex(delegate(ReleaseFile f) { return f.PackId == "Inheritance.Core" && f.Path == "LoadFolders.xml"; });
                files[index] = ReleaseFile.FromBytes("Inheritance.Core", "LoadFolders.xml", data[path]);
                PureAssert.Throws<ArgumentException>(delegate { ReleasePackagingPlannerModel.CreateStandard(files).ChecksumManifest(data); });
            });
        }
    }
}
