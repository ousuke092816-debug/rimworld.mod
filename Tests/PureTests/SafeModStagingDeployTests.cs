using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class SafeModStagingDeployTests
    {
        private static long elapsedTicks;

        private static void Add(TestSuiteRunner runner, string name, Action action)
        {
            runner.Add("73B " + name, delegate {
                long start = Stopwatch.GetTimestamp();
                try { action(); }
                finally { elapsedTicks += Stopwatch.GetTimestamp() - start; }
            });
        }

        private static SafeModFile FileOf(string path, string content)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(content);
            return new SafeModFile(path, bytes, SafeModStagingDeployModel.Hash(bytes));
        }

        private static SafeModStagingDeployModel Model(SafeModFile[] staged, SafeModFile[] originals, string[] writable, string[] protectedPaths)
        {
            return new SafeModStagingDeployModel(staged, originals, writable, protectedPaths);
        }

        private static SafeModStagingDeployModel Sample()
        {
            return Model(new[] { FileOf("Pack/update.xml", "after"), FileOf("Pack/same.xml", "same"), FileOf("Pack/add.xml", "new") },
                new[] { FileOf("Other/keep.xml", "keep"), FileOf("Pack/update.xml", "before"), FileOf("Pack/same.xml", "same") },
                new[] { "Pack/update.xml", "Pack/same.xml", "Pack/add.xml" }, new[] { "Private" });
        }

        // Length-framed, independently calculated digest of a full inventory, including bytes.
        private static string InventoryDigest(IEnumerable<SafeModFile> files)
        {
            List<SafeModFile> sorted = new List<SafeModFile>(files);
            sorted.Sort(delegate(SafeModFile a, SafeModFile b) { return StringComparer.Ordinal.Compare(a.Path, b.Path); });
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                foreach (SafeModFile file in sorted)
                {
                    byte[] path = Encoding.UTF8.GetBytes(file.Path), bytes = file.Bytes;
                    writer.Write(path.Length); writer.Write(path); writer.Write(bytes.Length); writer.Write(bytes);
                }
                writer.Flush();
                using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray()));
            }
        }

        private static void RejectXml(string xml)
        {
            try { SafeModStagingXmlCodec.Deserialize(xml); }
            catch (FormatException) { return; }
            catch (ArgumentException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Tampered XML was accepted");
        }

        private static string RehashXml(string xml)
        {
            int stateStart = xml.IndexOf("<State>", StringComparison.Ordinal);
            int stateEnd = xml.IndexOf("</State>", StringComparison.Ordinal) + "</State>".Length;
            string digest = SafeModStagingDeployModel.Hash(Encoding.UTF8.GetBytes(xml.Substring(stateStart, stateEnd - stateStart)));
            int digestStart = xml.IndexOf("StateDigest=\"", StringComparison.Ordinal) + "StateDigest=\"".Length;
            int digestEnd = xml.IndexOf('"', digestStart);
            return xml.Substring(0, digestStart) + digest + xml.Substring(digestEnd);
        }

        public static void Register(TestSuiteRunner runner)
        {
            Add(runner, "diff ordering and references", delegate {
                SafeModStagingDeployModel m = Sample();
                PureAssert.IsTrue(m.CanDeploy); PureAssert.AreEqual(3, m.DeployPlan.Count);
                PureAssert.AreEqual("Pack/add.xml", m.DeployPlan[0].Path); PureAssert.AreEqual(SafeModDiffKind.Add, m.DeployPlan[0].Kind);
                PureAssert.IsNull(m.DeployPlan[0].Original); PureAssert.AreEqual("Pack/same.xml", m.DeployPlan[1].Path);
                PureAssert.AreEqual(SafeModDiffKind.Unchanged, m.DeployPlan[1].Kind);
                PureAssert.AreEqual("Pack/update.xml", m.DeployPlan[2].Path); PureAssert.AreEqual(SafeModDiffKind.Update, m.DeployPlan[2].Kind);
                PureAssert.AreEqual(FileOf("Pack/update.xml", "before").Sha256, m.DeployPlan[2].Original.Sha256);
                PureAssert.AreEqual(FileOf("Pack/update.xml", "after").Sha256, m.DeployPlan[2].Staged.Sha256);
            });
            Add(runner, "rollback restores independently hashed baseline", delegate {
                SafeModStagingDeployModel m = Sample();
                Dictionary<string, SafeModFile> target = new Dictionary<string, SafeModFile>(StringComparer.OrdinalIgnoreCase);
                foreach (SafeModFile f in m.Originals) target.Add(f.Path, f);
                string baseline = InventoryDigest(target.Values);
                foreach (SafeModPlanEntry e in m.DeployPlan) if (e.Kind == SafeModDiffKind.Add || e.Kind == SafeModDiffKind.Update) target[e.Path] = e.Staged;
                PureAssert.AreNotEqual(baseline, InventoryDigest(target.Values));
                foreach (SafeModRollbackEntry e in m.RollbackPlan)
                    if (e.Kind == SafeModRollbackKind.DeleteAdded) target.Remove(e.Path); else target[e.Path] = e.Original;
                PureAssert.IsTrue(m.VerifyRollback(target.Values)); PureAssert.AreEqual(baseline, InventoryDigest(target.Values));
                PureAssert.AreEqual(2, m.RollbackPlan.Count); PureAssert.AreEqual(1, m.BackupManifest.Count);
            });
            Add(runner, "backup and readiness correct", delegate {
                SafeModStagingDeployModel m = Sample();
                PureAssert.IsTrue(m.VerifyBackup(m.BackupManifest)); PureAssert.IsTrue(m.ReadyToDeploy(m.BackupManifest, m.Originals));
                PureAssert.AreEqual(SafeModRollbackKind.DeleteAdded, m.RollbackPlan[0].Kind);
                PureAssert.AreEqual(SafeModRollbackKind.RestoreOriginal, m.RollbackPlan[1].Kind);
                PureAssert.AreEqual(m.BackupManifest[0].Sha256, m.RollbackPlan[1].Original.Sha256);
            });
            Add(runner, "empty model", delegate {
                SafeModStagingDeployModel m = Model(new SafeModFile[0], new SafeModFile[0], new string[0], new string[0]);
                PureAssert.IsTrue(m.CanDeploy); PureAssert.IsTrue(m.ReadyToDeploy(new SafeModFile[0], new SafeModFile[0]));
                PureAssert.AreEqual(0, m.DeployPlan.Count); PureAssert.AreEqual(0, m.RollbackPlan.Count);
            });
            Add(runner, "snapshots clone input and output bytes", delegate {
                byte[] b = Encoding.UTF8.GetBytes("before"); string hash = SafeModStagingDeployModel.Hash(b);
                SafeModFile f = new SafeModFile("Pack/a", b, hash); b[0] = 0; byte[] copy = f.Bytes; copy[0] = 0;
                PureAssert.AreEqual(hash, SafeModStagingDeployModel.Hash(f.Bytes)); PureAssert.AreEqual((byte)'b', f.Bytes[0]);
            });
            Add(runner, "sha256 known answer", delegate {
                PureAssert.AreEqual("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", SafeModStagingDeployModel.Hash(Encoding.ASCII.GetBytes("abc")));
            });
            Add(runner, "sha256 mismatch blocks snapshot", delegate {
                PureAssert.Throws<ArgumentException>(delegate { new SafeModFile("Pack/x", new byte[] { 1 }, new string('0', 64)); });
                PureAssert.Throws<ArgumentException>(delegate { new SafeModFile("Pack/x", new byte[] { 1 }, null); });
                PureAssert.Throws<ArgumentException>(delegate { new SafeModFile("Pack/x", new byte[] { 1 }, SafeModStagingDeployModel.Hash(new byte[] { 1 }).ToUpperInvariant()); });
            });
            Add(runner, "null input rejection", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { SafeModStagingDeployModel.Hash(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { new SafeModFile("a", null, "x"); });
                PureAssert.Throws<ArgumentNullException>(delegate { Model(null, new SafeModFile[0], new string[0], new string[0]); });
                PureAssert.Throws<ArgumentNullException>(delegate { Model(new SafeModFile[0], null, new string[0], new string[0]); });
                PureAssert.Throws<ArgumentNullException>(delegate { Model(new SafeModFile[0], new SafeModFile[0], null, new string[0]); });
                PureAssert.Throws<ArgumentNullException>(delegate { Model(new SafeModFile[0], new SafeModFile[0], new string[0], null); });
            });

            string[] badPaths = { null, "", "/x", "\\x", "//server/x", "C:/x", "a\\b", "../x", "a/../b", "a/..", "./a", "a/./b", "a/.", "a//b", "a/", "a/x.", "a/x ", "a/:x", "a/x:y", "a/x*", "a/x?", "a/x\"", "a/x<", "a/x>", "a/x|", "a/\u0000x", "a/\u001fx", "CON", "con.txt", "a/PRN", "AUX.xml", "nul", "CONIN$", "conout$.txt", "COM1", "com9.x", "LPT1", "lpt9.txt", new string('a', 1025) };
            foreach (string item in badPaths) {
                string path = item;
                Add(runner, "reject unsafe path " + (path == null ? "null" : Array.IndexOf(badPaths, path).ToString()), delegate {
                    PureAssert.Throws<ArgumentException>(delegate { SafeModStagingDeployModel.ValidatePath(path); });
                    PureAssert.Throws<ArgumentException>(delegate { FileOf(path, "x"); });
                });
            }
            string[] goodPaths = { "a", "a/b.xml", "COM0.txt", "COM10.txt", "LPT0", "NULx", "a/..x", "a/x y", "日本語/名称.xml" };
            for (int i = 0; i < goodPaths.Length; i++) {
                string path = goodPaths[i];
                Add(runner, "accept canonical path " + i, delegate { PureAssert.AreEqual(path, SafeModStagingDeployModel.ValidatePath(path)); });
            }
            string[] prefixes = { "Inheritance.Core", "Inheritance.World", "Inheritance.Colony", "Private" };
            foreach (string prefixValue in prefixes) {
                string prefix = prefixValue;
                for (int i = 0; i < 3; i++) {
                    string path = i == 0 ? prefix : i == 1 ? prefix + "/Defs/a.xml" : prefix.ToLowerInvariant() + "/a";
                    Add(runner, "protected path " + path, delegate {
                        SafeModFile f = FileOf(path, "new");
                        SafeModStagingDeployModel m = Model(new[] { f }, new[] { FileOf(path, "old") }, new[] { path }, new[] { "Private" });
                        PureAssert.IsFalse(m.CanDeploy); PureAssert.AreEqual(SafeModDiffKind.ForbiddenOverwrite, m.DeployPlan[0].Kind);
                        PureAssert.AreEqual(0, m.BackupManifest.Count); PureAssert.AreEqual(0, m.RollbackPlan.Count);
                        PureAssert.IsFalse(m.ReadyToDeploy(new SafeModFile[0], m.Originals));
                    });
                }
                Add(runner, "protected prefix boundary " + prefix, delegate {
                    string path = prefix + "Extra/a"; SafeModFile f = FileOf(path, "x");
                    PureAssert.IsTrue(Model(new[] { f }, new SafeModFile[0], new[] { path }, new[] { "Private" }).CanDeploy);
                });
            }
            Add(runner, "unlisted and mixed plan fail closed", delegate {
                SafeModFile a = FileOf("Pack/a", "a"), b = FileOf("Pack/b", "b");
                SafeModStagingDeployModel m = Model(new[] { a, b }, new SafeModFile[0], new[] { "pack/A" }, new string[0]);
                PureAssert.AreEqual(SafeModDiffKind.Add, m.DeployPlan[0].Kind); PureAssert.AreEqual(SafeModDiffKind.ForbiddenOverwrite, m.DeployPlan[1].Kind);
                PureAssert.IsFalse(m.CanDeploy); PureAssert.IsFalse(m.ReadyToDeploy(m.BackupManifest, m.Originals));
            });
            Add(runner, "unchanged protected file is forbidden", delegate {
                SafeModFile f = FileOf("Inheritance.World/a", "same");
                SafeModStagingDeployModel m = Model(new[] { f }, new[] { f }, new[] { f.Path }, new string[0]);
                PureAssert.AreEqual(SafeModDiffKind.ForbiddenOverwrite, m.DeployPlan[0].Kind); PureAssert.IsFalse(m.CanDeploy);
            });
            Add(runner, "duplicate file and path inputs rejected", delegate {
                SafeModFile a = FileOf("Pack/a", "a"), b = FileOf("pack/A", "b");
                PureAssert.Throws<ArgumentException>(delegate { Model(new[] { a, b }, new SafeModFile[0], new string[0], new string[0]); });
                PureAssert.Throws<ArgumentException>(delegate { Model(new SafeModFile[0], new[] { a, b }, new string[0], new string[0]); });
                PureAssert.Throws<ArgumentException>(delegate { Model(new SafeModFile[0], new SafeModFile[0], new[] { "Pack/a", "pack/A" }, new string[0]); });
                PureAssert.Throws<ArgumentException>(delegate { Model(new SafeModFile[0], new SafeModFile[0], new string[0], new[] { "Pack", "pack" }); });
                PureAssert.Throws<ArgumentException>(delegate { Model(new SafeModFile[] { null }, new SafeModFile[0], new string[0], new string[0]); });
            });
            Add(runner, "drift and invalid inventories fail verification", delegate {
                SafeModStagingDeployModel m = Sample(); SafeModFile old = FileOf("Pack/update.xml", "before");
                PureAssert.IsFalse(m.VerifyBackup(new SafeModFile[0])); PureAssert.IsFalse(m.VerifyBackup(new[] { FileOf(old.Path, "after") }));
                PureAssert.IsFalse(m.VerifyBackup(new[] { old, old })); PureAssert.IsFalse(m.VerifyBackup(null));
                PureAssert.IsFalse(m.VerifyRollback(null)); PureAssert.IsFalse(m.VerifyRollback(new SafeModFile[0]));
                PureAssert.IsFalse(m.VerifyRollback(new[] { old, FileOf("Pack/same.xml", "same"), FileOf("Other/keep.xml", "changed") }));
                PureAssert.IsFalse(m.VerifyRollback(new[] { old, FileOf("Pack/same.xml", "same"), FileOf("Other/keep.xml", "keep"), FileOf("Pack/add.xml", "new") }));
                PureAssert.IsFalse(m.ReadyToDeploy(m.BackupManifest, new SafeModFile[0]));
            });

            for (int i = 0; i < 30; i++) {
                int n = i;
                Add(runner, "xml round trip variant " + n, delegate {
                    string path = "Pack/variant" + n + "&.xml", content = "value " + n + " <&> 日本語";
                    SafeModFile staged = FileOf(path, content), old = FileOf(path, "old " + n);
                    SafeModStagingDeployModel m = Model(new[] { staged }, n % 2 == 0 ? new[] { old } : new SafeModFile[0], new[] { path }, new string[0]);
                    string xml = SafeModStagingXmlCodec.Serialize(m); SafeModStagingDeployModel restored = SafeModStagingXmlCodec.Deserialize(xml);
                    PureAssert.AreEqual(xml, SafeModStagingXmlCodec.Serialize(restored)); PureAssert.AreEqual(m.StateDigest, restored.StateDigest);
                    PureAssert.AreEqual(m.DeployPlan[0].Kind, restored.DeployPlan[0].Kind);
                    PureAssert.IsTrue(restored.VerifyRollback(m.Originals)); PureAssert.IsTrue(restored.ReadyToDeploy(m.BackupManifest, m.Originals));
                });
            }
            string sampleXml = SafeModStagingXmlCodec.Serialize(Sample());
            string[][] mutations = {
                new[] { "version=\"1\"", "version=\"2\"" }, new[] { "version=\"1\"", "version=\"01\"" },
                new[] { "StateDigest=\"", "StateDigest=\"0" }, new[] { "SafeModStaging", "WrongRoot" },
                new[] { "<State>", "<State extra=\"x\">" }, new[] { "<State>", "<State><Extra />" },
                new[] { "</State>", "<Extra /></State>" }, new[] { "<Writable>", "<Writable extra=\"x\">" },
                new[] { "<Writable>", "<Writable><Path>Other/x</Path>" }, new[] { "<Protected>", "<Protected><Path>Other</Path>" },
                new[] { "<Path>Private</Path>", "<Path>private</Path>" }, new[] { "<Path>Private</Path>", "<Path>../escape</Path>" },
                new[] { "<Staged>", "<Staged><Unknown />" }, new[] { "<Originals>", "<Originals><Unknown />" },
                new[] { "path=\"Pack/add.xml\"", "path=\"../escape\"" }, new[] { "path=\"Pack/add.xml\"", "path=\"Pack/other.xml\"" },
                new[] { "path=\"Pack/add.xml\"", "path=\"Pack/same.xml\"" }, new[] { "sha256=\"", "sha256=\"0" },
                new[] { ">bmV3</File>", ">b2xk</File>" }, new[] { ">bmV3</File>", ">!</File>" },
                new[] { "<File path=", "<File extra=\"x\" path=" }, new[] { "</Staged>", "</Staged><Staged />" },
                new[] { "<Writable>", "<Writable> " }, new[] { "<State>", "<State><!-- comment -->" },
                new[] { "<State>", "<State><?pi x?>" }, new[] { "<State>", "<State xmlns=\"urn:test\">" },
                new[] { "</SafeModStaging>", "</SafeModStaging> " }, new[] { "<SafeModStaging", "<SafeModStaging extra=\"x\"" },
                new[] { "<Protected>", "<Protected><Path>Private</Path>" }, new[] { "<Path>Pack/add.xml</Path>", "<Path>Pack/changed.xml</Path>" }
            };
            for (int i = 0; i < mutations.Length; i++) {
                string from = mutations[i][0], to = mutations[i][1]; int number = i;
                Add(runner, "xml rejects tamper " + number, delegate {
                    PureAssert.IsTrue(sampleXml.Contains(from)); string altered = sampleXml.Replace(from, to);
                    PureAssert.AreNotEqual(sampleXml, altered); RejectXml(altered);
                });
            }
            int[] rehashedCases = { 5, 11, 12, 14, 16, 18, 19, 20, 28 };
            foreach (int value in rehashedCases) {
                int index = value;
                Add(runner, "xml rejects rehashed invalid payload " + index, delegate {
                    string from = mutations[index][0], to = mutations[index][1];
                    PureAssert.IsTrue(sampleXml.Contains(from));
                    string changed = sampleXml.Replace(from, to);
                    PureAssert.AreNotEqual(sampleXml, changed); RejectXml(RehashXml(changed));
                });
            }
            Add(runner, "xml rejects DTD", delegate { RejectXml("<!DOCTYPE SafeModStaging [<!ENTITY x SYSTEM 'file:///secret'>]>" + sampleXml); });
            Add(runner, "xml rejects null and empty", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { SafeModStagingXmlCodec.Deserialize(null); }); RejectXml("");
                PureAssert.Throws<ArgumentNullException>(delegate { SafeModStagingXmlCodec.Serialize(null); });
            });
            Add(runner, "xml canonical sorting independent of input order", delegate {
                SafeModStagingDeployModel a = Sample();
                SafeModStagingDeployModel b = Model(new[] { a.Staged[2], a.Staged[1], a.Staged[0] },
                    new[] { a.Originals[2], a.Originals[1], a.Originals[0] },
                    new[] { a.WritablePaths[2], a.WritablePaths[1], a.WritablePaths[0] }, new[] { "Private" });
                PureAssert.AreEqual(SafeModStagingXmlCodec.Serialize(a), SafeModStagingXmlCodec.Serialize(b));
            });
            runner.Add("73B total test execution under 500 ms", delegate {
                PureAssert.IsTrue(elapsedTicks * 1000.0 / Stopwatch.Frequency < 500.0);
            });
        }
    }
}
