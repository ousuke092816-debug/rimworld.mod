using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    // Distribution model tests remain pending until the Batch 63A model is present.
    // These checks cover the existing content and release planners at their boundary.
    public static class FullDistributionVerificationTests
    {
        private static readonly string[] Dlcs = { "royalty", "ideology", "biotech", "odyssey" };

        public static void Register(TestSuiteRunner runner)
        {
            ContentPackExportPlan plan = ContentPackExportPlanner.BuildFullPlan();
            Dictionary<string, ReleasePack> release = new Dictionary<string, ReleasePack>(StringComparer.Ordinal);
            foreach (ReleasePack pack in ReleasePackagingPlannerModel.StandardPacks()) release.Add(pack.Id, pack);
            XmlDocument folders = new XmlDocument();
            folders.XmlResolver = null;
            using (StringReader input = new StringReader(ReleasePackagingPlannerModel.LoadFoldersXml()))
            using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) folders.Load(reader);
            runner.Add("distribution/content plan validation", delegate { PureAssert.IsTrue(plan.ValidationReport.Passed); PureAssert.AreEqual(19, plan.Packs.Count); });
            runner.Add("distribution/release pack count", delegate { PureAssert.AreEqual(22, release.Count); });
            foreach (PlannedModPack item in plan.Packs)
            {
                PlannedModPack pack = item;
                runner.Add("distribution/release identity " + pack.PackId, delegate { PureAssert.IsTrue(release.ContainsKey(pack.PackId)); });
                runner.Add("distribution/package identity " + pack.PackId, delegate { PureAssert.AreEqual(pack.PackId.ToLowerInvariant(), pack.PackageId); });
                runner.Add("distribution/core dependency " + pack.PackId, delegate { PureAssert.IsTrue(pack.RequiredPackageIds.Contains("inheritance.core")); });
                runner.Add("distribution/pack files " + pack.PackId, delegate {
                    PureAssert.IsTrue(pack.Files.Count > 0);
                    foreach (PlannedPackFile file in pack.Files) { PureAssert.AreEqual(pack.PackId, file.PackId); PureAssert.IsTrue(file.RelativePath.StartsWith(pack.PackId + "/", StringComparison.Ordinal)); }
                });
                runner.Add("distribution/pack file hashes " + pack.PackId, delegate {
                    using (SHA256 sha = SHA256.Create()) foreach (PlannedPackFile file in pack.Files) {
                        byte[] bytes = new UTF8Encoding(false, true).GetBytes(file.Utf8Content);
                        string actual = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                        PureAssert.AreEqual(file.Utf8ByteLength, bytes.Length); PureAssert.AreEqual(file.Sha256, actual);
                    }
                });
                runner.Add("distribution/about metadata " + pack.PackId, delegate {
                    int count = 0;
                    foreach (PlannedPackFile file in pack.Files) if (file.RelativePath == pack.PackId + "/About/About.xml") count++;
                    PureAssert.AreEqual(1, count);
                });
                runner.Add("distribution/load folder base " + pack.PackId, delegate {
                    XmlNodeList nodes = folders.SelectNodes("/loadFolders/v1.7/li");
                    PureAssert.AreEqual(6, nodes.Count); PureAssert.AreEqual("/", nodes[0].InnerText); PureAssert.AreEqual("1.7", nodes[1].InnerText);
                });
                foreach (string value in Dlcs)
                {
                    string dlc = value;
                    runner.Add("distribution/load folder " + pack.PackId + " " + dlc, delegate {
                        XmlNodeList nodes = folders.SelectNodes("/loadFolders/v1.7/li[@IfModActive='ludeon.rimworld." + dlc + "']");
                        PureAssert.AreEqual(1, nodes.Count); PureAssert.AreEqual("1.7/DLC/" + dlc, nodes[0].InnerText);
                    });
                }
            }
        }
    }
}
