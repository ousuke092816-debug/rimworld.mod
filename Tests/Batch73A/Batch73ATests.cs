using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Inheritance.World;

internal static class Batch73ATests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static void Reject(Action action, string message) { checks++; try { action(); } catch (Exception) { return; } throw new Exception(message); }
    private static SafeModFile FileOf(string path, string text) { byte[] bytes = Encoding.UTF8.GetBytes(text); return new SafeModFile(path, bytes, SafeModStagingDeployModel.Hash(bytes)); }
    public static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        SafeModFile add = FileOf("Pack/add.xml", "new"), update = FileOf("Pack/update.xml", "after"), old = FileOf("Pack/update.xml", "before"), same = FileOf("Pack/same.xml", "same"), other = FileOf("Other/keep.xml", "keep");
        SafeModFile[] staged = { update, same, add }, existing = { other, old, same };
        string[] writable = { add.Path, update.Path, same.Path };
        SafeModStagingDeployModel m = new SafeModStagingDeployModel(staged, existing, writable, new string[0]);
        Check(m.CanDeploy && m.DeployPlan.Count == 3, "deployable");
        Check(m.DeployPlan[0].Kind == SafeModDiffKind.Add && m.DeployPlan[1].Kind == SafeModDiffKind.Unchanged && m.DeployPlan[2].Kind == SafeModDiffKind.Update, "diff ordering and classification");
        Check(m.BackupManifest.Count == 1 && m.BackupManifest[0].Sha256 == old.Sha256, "backup manifest");
        Check(m.RollbackPlan.Count == 2 && m.RollbackPlan[0].Kind == SafeModRollbackKind.DeleteAdded && m.RollbackPlan[1].Kind == SafeModRollbackKind.RestoreOriginal, "rollback plan");
        Check(m.ReadyToDeploy(new[] { old }, existing), "verified ready");
        Check(!m.ReadyToDeploy(new SafeModFile[0], existing), "missing backup");
        Check(!m.ReadyToDeploy(new[] { update }, existing), "wrong backup");
        Check(!m.ReadyToDeploy(new[] { old, other }, existing), "extra backup");
        Check(!m.ReadyToDeploy(new[] { old }, new[] { old, same }), "target drift");
        Check(m.VerifyRollback(existing), "exact restored inventory");
        Check(!m.VerifyRollback(new[] { old, same, other, add }), "added file remains");
        Check(!m.VerifyRollback(new[] { update, same, other }), "wrong original");
        Check(!m.VerifyRollback(new[] { old, same }), "unrelated file lost");
        SafeModStagingDeployModel reverse = new SafeModStagingDeployModel(new[] { add, same, update }, new[] { same, old, other }, new[] { same.Path, add.Path, update.Path }, new string[0]);
        string xml = SafeModStagingXmlCodec.Serialize(m);
        Check(xml == SafeModStagingXmlCodec.Serialize(reverse), "deterministic serialization");
        SafeModStagingDeployModel loaded = SafeModStagingXmlCodec.Deserialize(xml);
        Check(SafeModStagingXmlCodec.Serialize(loaded) == xml && loaded.ReadyToDeploy(new[] { old }, existing), "round trip and replay");
        Reject(delegate { SafeModStagingXmlCodec.Deserialize(xml.Replace("before", "changed" ).Replace("StateDigest=\"", "StateDigest=\"0")); }, "digest tampering");
        Reject(delegate { SafeModStagingXmlCodec.Deserialize(xml.Replace("YmVmb3Jl", "YWZ0ZXI=")); }, "content tampering");
        Reject(delegate { SafeModStagingXmlCodec.Deserialize(xml.Replace("<State>", "<State><Extra />")); }, "unknown node");
        Reject(delegate { SafeModStagingXmlCodec.Deserialize("<!DOCTYPE x [<!ENTITY y SYSTEM 'file:///C:/secret'>]>" + xml); }, "DTD");
        Reject(delegate { SafeModStagingXmlCodec.Deserialize(xml + " "); }, "noncanonical trailing whitespace");
        string[] bad = { "../x", "a/../b", "/root", "C:/root", "a\\b", "//server/x", "a//b", "a/./b", "a/name.", "a/name ", "a/CON.txt", "a/file:stream", "a/LPT9.xml" };
        foreach (string path in bad) Reject(delegate { FileOf(path, "x"); }, "unsafe path " + path);
        Reject(delegate { new SafeModFile("Pack/a", new byte[] { 1 }, new string('0', 64)); }, "hash mismatch");
        Reject(delegate { new SafeModStagingDeployModel(new[] { add, FileOf("pack/ADD.xml", "x") }, existing, writable, new string[0]); }, "case duplicate");
        SafeModFile legacy = FileOf("Inheritance.Core/Defs/thing.xml", "x");
        SafeModStagingDeployModel forbidden = new SafeModStagingDeployModel(new[] { legacy, add }, existing, new[] { legacy.Path }, new[] { "Pack" });
        Check(!forbidden.CanDeploy && forbidden.DeployPlan[0].Kind == SafeModDiffKind.ForbiddenOverwrite && forbidden.DeployPlan[1].Kind == SafeModDiffKind.ForbiddenOverwrite, "protected and allowlist");
        Check(!forbidden.ReadyToDeploy(new SafeModFile[0], existing), "forbidden blocks entire deployment");
        SafeModStagingDeployModel deny = new SafeModStagingDeployModel(new[] { add }, existing, new string[0], new string[0]);
        Check(!deny.CanDeploy && deny.DeployPlan[0].Kind == SafeModDiffKind.ForbiddenOverwrite, "explicit allowlist");
        byte[] bytesCopy = old.Bytes; bytesCopy[0] ^= 1;
        Check(m.VerifyBackup(new[] { old }), "immutable input bytes");
        watch.Stop(); Check(watch.ElapsedMilliseconds < 500, "execution time");
        Console.WriteLine("Batch 73A: " + checks + " checks passed in " + watch.ElapsedMilliseconds + " ms");
        return 0;
    }
}
