using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Inheritance.World;

internal static class Batch73ASafetyTests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static SafeModFile FileOf(string path, string content)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        return new SafeModFile(path, bytes, SafeModStagingDeployModel.Hash(bytes));
    }
    private static SafeModStagingDeployModel Plan(SafeModFile[] staged, SafeModFile[] original, string[] protect)
    {
        List<string> paths = new List<string>();
        foreach (SafeModFile file in staged) paths.Add(file.Path);
        return new SafeModStagingDeployModel(staged, original, paths, protect);
    }
    private static void RejectPath(string path)
    {
        bool rejected = false;
        try { SafeModStagingDeployModel.ValidatePath(path); }
        catch (ArgumentException) { rejected = true; }
        Check(rejected, "unsafe path: " + path);
    }
    public static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        SafeModFile a = FileOf("Pack/file", "new"), descendant = FileOf("Pack/file/child", "child");
        SafeModStagingDeployModel conflict = Plan(new[] { a, descendant }, new SafeModFile[0], new string[0]);
        Check(!conflict.CanDeploy && conflict.DeployPlan[0].Kind == SafeModDiffKind.ForbiddenOverwrite && conflict.DeployPlan[1].Kind == SafeModDiffKind.ForbiddenOverwrite, "staged file tree collision");
        Check(!Plan(new[] { descendant }, new[] { a }, new string[0]).CanDeploy, "original file is ancestor");
        Check(!Plan(new[] { a }, new[] { descendant }, new string[0]).CanDeploy, "original file is descendant");
        Check(!Plan(new[] { FileOf("Private", "x") }, new SafeModFile[0], new[] { "Private/old" }).CanDeploy, "protected ancestor");
        Check(!Plan(new[] { FileOf("inheritance.core", "x") }, new SafeModFile[0], new string[0]).CanDeploy, "built-in protected tree");
        SafeModFile original = FileOf("Pack/File", "old");
        Check(!Plan(new[] { a }, new[] { original }, new string[0]).CanDeploy, "case-only name drift");
        SafeModStagingDeployModel baseline = Plan(new[] { FileOf("Pack/File", "new"), FileOf("Pack/new", "created") }, new[] { original, FileOf("Other/keep", "keep") }, new string[0]);
        Check(!baseline.VerifyRollback(new[] { FileOf("pack/File", "old"), FileOf("Other/keep", "keep") }), "rollback path spelling");
        Check(!baseline.VerifyBackup(new[] { FileOf("pack/File", "old") }), "backup path spelling");
        for (int count = 0; count <= baseline.DeployPlan.Count; count++)
        {
            Dictionary<string, SafeModFile> target = new Dictionary<string, SafeModFile>(StringComparer.OrdinalIgnoreCase);
            foreach (SafeModFile file in baseline.Originals) target.Add(file.Path, file);
            for (int i = 0; i < count; i++) target[baseline.DeployPlan[i].Path] = baseline.DeployPlan[i].Staged;
            foreach (SafeModRollbackEntry entry in baseline.RollbackPlan)
                if (entry.Kind == SafeModRollbackKind.DeleteAdded) target.Remove(entry.Path); else target[entry.Path] = entry.Original;
            Check(baseline.VerifyRollback(target.Values), "partial deployment rollback " + count);
        }
        RejectPath("Pack/COM\u00b9.txt"); RejectPath("Pack/lpt\u00b2"); RejectPath("Pack/com\u00b3.x");
        RejectPath("Pack/\ud800"); RejectPath("Pack/\uffff");
        string xml = SafeModStagingXmlCodec.Serialize(conflict);
        Check(!SafeModStagingXmlCodec.Deserialize(xml).CanDeploy, "conflicts survive replay");
        watch.Stop(); Check(watch.ElapsedMilliseconds < 500, "test time");
        Console.WriteLine("Batch 73A safety: " + checks + " checks passed in " + watch.ElapsedMilliseconds + " ms");
        return 0;
    }
}
