using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Inheritance.World;

public static class PositiveTests
{
    public static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        GrandMasterReleaseAuditV4Inputs input = new GrandMasterReleaseAuditV4Inputs();
        input.XmlDocuments = new Dictionary<string, string> { { "Sample/Defs/Good.xml", "<Defs><ThingDef><defName>Valid_Name</defName></ThingDef></Defs>" } };
        input.ModsRoot = Path.Combine(Environment.CurrentDirectory, "Mods");
        input.CustomTexturePaths = new string[0]; input.VanillaTexturePaths = new string[0];
        GrandMasterReleaseAuditV4Report r = GrandMasterReleaseAuditV4.EvaluateAll(input);
        if (r.XmlCrossRefErrorCount != 0 || r.LocalizationParityViolations != 0) throw new Exception("Expected zero subset and installed localization issues.");
        if (!r.ArtCoverageSummary.Contains("132 unresolved") || r.OfflineGatePassed || r.NativeSteam175033Verified) throw new Exception("Unresolved inputs must fail closed.");
        watch.Stop(); Console.WriteLine("Positive: 2 checks, " + watch.ElapsedMilliseconds + " ms");
        return 0;
    }
}
