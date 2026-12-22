using System;
using System.Diagnostics;
using Inheritance.World;

public static class FullDistributionGateTests
{
    private static int checks;
    private static void Check(bool condition, string message)
    { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(string xml)
    {
        try { FullDistributionGateXmlCodec.Deserialize(xml); }
        catch (System.Xml.XmlException) { checks++; return; }
        catch (FormatException) { checks++; return; }
        throw new Exception("Altered XML accepted");
    }
    public static void Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        FullDistributionGateReport first = FullDistributionGate.EvaluateAll();
        string xml = FullDistributionGateXmlCodec.Serialize(first);
        FullDistributionGateReport second = FullDistributionGateXmlCodec.Deserialize(xml);
        Check(!first.Passed && !first.ZeroAnomalyProven, "Unproven distribution passed");
        Check(first.DistributionMasterDigest == second.DistributionMasterDigest, "Digest changed");
        Check(first.GateStatuses.Count >= 8 && first.Evidence.Count > 20, "Missing evidence");
        Check(first.TotalVerifiedDefs > 0 && first.TotalVerifiedXmlFiles > 0 && first.TotalVerifiedTranslationKeys > 0, "Empty counts");
        Reject("<!DOCTYPE report [<!ENTITY x 'x'>]>" + xml);
        Reject(xml.Replace("passed=\"false\"", "passed=\"true\""));
        Reject(xml + " ");
        watch.Stop();
        Console.WriteLine("Checks: " + checks + "; elapsed ms: " + watch.ElapsedMilliseconds);
        Console.WriteLine("Counts: " + first.TotalVerifiedDefs + " defs, " + first.TotalVerifiedXmlFiles + " XML files, " + first.TotalVerifiedTranslationKeys + " translation keys");
        foreach (string status in first.GateStatuses) Console.WriteLine(status);
        Console.WriteLine("Digest: " + first.DistributionMasterDigest);
    }
}
