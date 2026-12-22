using System;
using System.Collections.Generic;
using System.Diagnostics;
using Inheritance.Core;
using Inheritance.World;

public static class InputTests
{
    private static int checks;
    private static void Check(bool ok, string message) { checks++; if (!ok) throw new Exception(message); }
    public static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        List<string> fallback = new List<string>();
        foreach (ArtAssetEntry e in ArtTextureManifestBridgeModel.CreateCanonical()) fallback.Add(e.SafeVanillaFallbackTexPath);
        Dictionary<string, string> docs = new Dictionary<string, string>();
        docs.Add("Example/Defs/Bad.xml", "<Defs><ThingDef><defName>bad-name</defName></ThingDef></Defs>");
        GrandMasterReleaseAuditV4Inputs input = new GrandMasterReleaseAuditV4Inputs();
        input.CustomTexturePaths = new string[0]; input.VanillaTexturePaths = fallback; input.XmlDocuments = docs;
        GrandMasterReleaseAuditV4Report r = GrandMasterReleaseAuditV4.EvaluateAll(input);
        Check(r.ArtCoverageSummary.Contains("132 fallback, 0 unresolved"), "Fallback count");
        Check(r.XmlCrossRefErrorCount > 0, "XML error propagation");
        Check(!r.OfflineGatePassed && !r.AnomalyZeroVerified && !r.NativeSteam175033Verified, "No inflated pass");
        Check(r.LocalizationParityViolations == -1, "Missing localization");
        Check(GrandMasterReleaseAuditV4XmlCodec.Deserialize(GrandMasterReleaseAuditV4XmlCodec.Serialize(r)).GrandMasterV4Digest == r.GrandMasterV4Digest, "Digest round trip");
        watch.Stop(); Console.WriteLine("Inputs: " + checks + " checks, " + watch.ElapsedMilliseconds + " ms");
        return 0;
    }
}
