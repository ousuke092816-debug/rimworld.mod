using System;
using System.Diagnostics;
using Inheritance.World;

public static class DefaultTests
{
    private static int checks;
    private static void Check(bool ok, string message) { checks++; if (!ok) throw new Exception(message); }
    private static void Reject(string xml) { bool rejected = false; try { GrandMasterReleaseAuditV4XmlCodec.Deserialize(xml); } catch (Exception) { rejected = true; } Check(rejected, "Bad XML accepted"); }
    public static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        GrandMasterReleaseAuditV4Report r = GrandMasterReleaseAuditV4.EvaluateAll();
        Check(!r.OfflineGatePassed && !r.NativeSteam175033Verified && !r.AnomalyZeroVerified && !r.PreWireChecklistReady, "Fail-closed flags");
        Check(r.XmlCrossRefErrorCount == -1 && r.LocalizationParityViolations == -1, "Missing inventories are unknown");
        Check(r.ArtCoverageSummary.Contains("132") && r.ArtCoverageSummary.Contains("unverified"), "Art inventory missing");
        Check(r.InterchangeMigrationFixturePassed && !r.SaveMigrationVerified, "Interchange fixture is not native save verification");
        Check(r.GrandMasterV4Digest.Length == 64, "Digest");
        string xml = GrandMasterReleaseAuditV4XmlCodec.Serialize(r);
        Check(GrandMasterReleaseAuditV4XmlCodec.Serialize(GrandMasterReleaseAuditV4XmlCodec.Deserialize(xml)) == xml, "Canonical round trip");
        Reject(xml.Replace("nativeVerified=\"false\"", "nativeVerified=\"true\""));
        Reject(xml.Replace("anomalyZeroVerified=\"false\"", "anomalyZeroVerified=\"true\""));
        Reject(xml.Replace("offlinePassed=\"false\"", "offlinePassed=\"true\""));
        Reject(xml.Replace("<evidence>", "<evidence><!--extra-->"));
        Reject(xml.Replace("grand-suite-v3=", "grand-suite-v3=x"));
        Reject("<!DOCTYPE report [<!ENTITY x SYSTEM 'file:///test'>]>" + xml);
        Reject(xml + " ");
        watch.Stop(); Console.WriteLine("Default: " + checks + " checks, " + watch.ElapsedMilliseconds + " ms; balance=" + r.BalanceSimulationPassed + "; digest=" + r.GrandMasterV4Digest);
        return 0;
    }
}
