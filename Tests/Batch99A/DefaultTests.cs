using System;
using System.Diagnostics;
using Inheritance.World;

public static class DefaultTests
{
    public static int Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        GrandSuiteAuditV3Report report = GrandSuiteAuditV3.EvaluateAll();
        bool fixture = false, missingAssets = false;
        foreach (string issue in report.Violations) {
            if (issue.IndexOf("synthetic fixtures", StringComparison.Ordinal) >= 0) fixture = true;
            if (issue.IndexOf("inventory were not supplied", StringComparison.Ordinal) >= 0) missingAssets = true;
        }
        if (!fixture || !missingAssets || report.NativeInGameVerified || report.OfflinePassed) throw new Exception("Default evidence must fail closed.");
        string xml = GrandSuiteAuditV3XmlCodec.Serialize(report);
        if (GrandSuiteAuditV3XmlCodec.Serialize(GrandSuiteAuditV3XmlCodec.Deserialize(xml)) != xml) throw new Exception("Default round trip failed.");
        timer.Stop();
        Console.WriteLine("Default: 5 checks, " + timer.ElapsedMilliseconds + " ms, digest=" + report.GrandMasterDigest);
        return 0;
    }
}
