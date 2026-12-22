using System;
using System.Diagnostics;
using System.Text;
using System.Xml;
using Inheritance.World;

internal static class Batch79ATests
{
    private static int checks;
    private static void Check(bool value) { checks++; if (!value) throw new Exception("Check failed: " + checks); }
    private static void Reject(string xml)
    {
        bool rejected = false;
        try { FinalReleaseReadinessV2XmlCodec.Deserialize(xml); }
        catch (FormatException) { rejected = true; }
        catch (XmlException) { rejected = true; }
        Check(rejected);
    }
    public static int Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        FinalReleaseReadinessV2Report report = FinalReleaseReadinessV2Auditor.EvaluateCompleteSuite();
        Check(!report.OfflineReadinessPassed && !report.NativeInGameVerified);
        Check(report.Violations.Count > 0 && report.Evidence.Count >= 3);
        bool lore = false, diplomacy = false, localizationError = false;
        foreach (string e in report.Evidence) { if (e.StartsWith("rich-lore=", StringComparison.Ordinal)) lore = true; if (e.StartsWith("diplomacy-text=", StringComparison.Ordinal)) diplomacy = true; }
        foreach (string v in report.Violations) if (v.StartsWith("Rich lore", StringComparison.Ordinal) || v.StartsWith("Diplomacy", StringComparison.Ordinal)) localizationError = true;
        Check(lore && diplomacy && !localizationError);
        string xml = FinalReleaseReadinessV2XmlCodec.Serialize(report);
        Check(report.ReleaseV2MasterDigest.Length == 64);
        Check(xml == FinalReleaseReadinessV2XmlCodec.Serialize(FinalReleaseReadinessV2Auditor.EvaluateCompleteSuite()));
        Check(FinalReleaseReadinessV2XmlCodec.Deserialize(xml).ReleaseV2MasterDigest == report.ReleaseV2MasterDigest);
        Reject(xml.Replace("nativeVerified=\"false\"", "nativeVerified=\"true\""));
        Reject(xml.Replace("digest=\"", "digest=\"0"));
        Reject("<!DOCTYPE report [<!ENTITY x 'x'>]>" + xml);
        Reject(xml.Replace("<evidence>", "<evidence extra=\"1\">"));
        byte[] bytes = Encoding.UTF8.GetBytes("test");
        SafeModFile file = new SafeModFile("Inheritance.Core/legacy.xml", bytes, SafeModStagingDeployModel.Hash(bytes));
        SafeModStagingDeployModel plan = new SafeModStagingDeployModel(new SafeModFile[] { file }, new SafeModFile[0], new string[] { file.Path }, new string[0]);
        Check(!plan.CanDeploy);
        FinalReleaseReadinessV2Report bad = FinalReleaseReadinessV2Auditor.EvaluateCompleteSuite(new string[] { "<Patch>an&#111;maly</Patch>", "<Defs />" }, plan);
        Check(!bad.OfflineReadinessPassed && !bad.NativeInGameVerified);
        bool forbidden = false; int invalid = 0;
        foreach (string v in bad.Violations) { if (v.IndexOf("forbidden", StringComparison.Ordinal) >= 0) forbidden = true; if (v.StartsWith("Invalid patch", StringComparison.Ordinal)) invalid++; }
        Check(forbidden && invalid == 2);
        Check(FinalReleaseReadinessV2XmlCodec.Deserialize(FinalReleaseReadinessV2XmlCodec.Serialize(bad)).ReleaseV2MasterDigest == bad.ReleaseV2MasterDigest);
        timer.Stop(); Console.WriteLine("Batch79A: " + checks + " checks in " + timer.ElapsedMilliseconds + " ms");
        return 0;
    }
}
