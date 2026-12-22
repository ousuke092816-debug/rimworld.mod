using System;
using System.Collections.Generic;
using System.Diagnostics;
using Inheritance.Core;
using Inheritance.World;

public static class Batch99ATests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static bool Contains(IEnumerable<string> strings, string text) { foreach (string s in strings) if (s.IndexOf(text, StringComparison.Ordinal) >= 0) return true; return false; }
    private static void Reject(string xml) { bool rejected = false; try { GrandSuiteAuditV3XmlCodec.Deserialize(xml); } catch (Exception) { rejected = true; } Check(rejected, "Malformed XML was accepted."); }
    public static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        List<FourDlcObservation> observations = new List<FourDlcObservation>();
        for (int i = 0; i < 16; i++) observations.Add(FourDlcSynergyMatrixModel.CreateExpectedObservation(i));
        observations[0] = new FourDlcObservation(0, false, true, 0, 0, new string[0], new string[0], new string[0]);
        GrandSuiteAuditV3Report report = GrandSuiteAuditV3.EvaluateAll(observations, new string[] { "<Defs><texPath>Missing/Art</texPath></Defs>" }, new string[] { AssetPathFallbackRegistryModel.CoreFallback }, null, null);
        Check(!report.OfflinePassed && !report.NativeInGameVerified, "Honesty flags");
        Check(report.GrandMasterDigest.Length == 64, "Digest length");
        foreach (string name in new string[] { "release-v2=", "four-dlc-matrix=", "asset-registry=", "asset-fallback-rewrite=", "art-tale=", "quests=", "swarm-research=", "release-docs=" }) Check(Contains(report.Evidence, name), "Missing gate " + name);
        Check(Contains(report.Violations, "not independently verified") && Contains(report.Violations, "FullDistributionGate"), "Missing limitations");
        Check(Contains(report.Violations, "Missing asset: texPath=Missing/Art") && Contains(report.Violations, "Four-DLC matrix failed"), "Failure propagation");
        string xml = GrandSuiteAuditV3XmlCodec.Serialize(report);
        Check(xml == GrandSuiteAuditV3XmlCodec.Serialize(GrandSuiteAuditV3XmlCodec.Deserialize(xml)), "Round trip");
        Reject(xml.Replace("nativeVerified=\"false\"", "nativeVerified=\"true\""));
        Reject(xml.Replace("offlinePassed=\"false\"", "offlinePassed=\"true\""));
        Reject(xml.Replace("<grandSuite", "<grandSuite unexpected=\"x\""));
        Reject(xml.Replace("art-tale=", "art-tale=x"));
        Reject(xml.Replace("<evidence>", "<evidence><!-- injected -->"));
        Reject("<!DOCTYPE report [<!ENTITY x SYSTEM 'file:///test'>]>" + xml);
        watch.Stop(); Console.WriteLine("Batch 99A: " + checks + " checks, " + watch.ElapsedMilliseconds + " ms");
        return 0;
    }
}
