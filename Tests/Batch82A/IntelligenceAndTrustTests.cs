using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class IntelligenceAndTrustTests
{
    private static int checks;
    private static void Check(bool condition, string message)
    { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action)
    { bool failed = false; try { action(); } catch (Exception) { failed = true; } Check(failed, "Expected rejection"); }
    private static string Resign(string xml)
    {
        int start = xml.IndexOf(" digest=\"", StringComparison.Ordinal);
        int end = xml.IndexOf('"', start + 9);
        string payload = xml.Remove(start, end - start + 1);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2"));
        return payload.Insert(start, " digest=\"" + hash + "\"");
    }
    private static void Main()
    {
        Stopwatch sw = Stopwatch.StartNew();
        IntelligenceAndTrustModel m = new IntelligenceAndTrustModel();
        for (int i = 0; i < 6; i++) for (int j = i + 1; j < 6; j++)
            Check(m.Trust((IntelligenceNation)i, (IntelligenceNation)j) == 50, "initial trust");
        m.RecordTreatyOutcome("ok", IntelligenceNation.Forge, IntelligenceNation.Starmound, true, 0);
        Check(m.Trust(IntelligenceNation.Starmound, IntelligenceNation.Forge) == 55, "fulfillment symmetric");
        m.AdvanceTo(3);
        Check(m.Trust(IntelligenceNation.Forge, IntelligenceNation.Starmound) == 52, "decay");
        m.RecordTreatyOutcome("broken", IntelligenceNation.Starmound, IntelligenceNation.Forge, false, 3);
        Check(m.Trust(IntelligenceNation.Forge, IntelligenceNation.Starmound) == 37, "breach");
        m.AdvanceTo(8);
        Check(m.Trust(IntelligenceNation.Forge, IntelligenceNation.Starmound) == 42, "recovery");
        for (int i = 0; i < 15; i++) m.RecordTreatyOutcome("b" + i, IntelligenceNation.Starmound, IntelligenceNation.Forge, false, 8);
        Check(m.Trust(IntelligenceNation.Starmound, IntelligenceNation.Forge) == 0, "lower bound");
        for (int i = 0; i < 25; i++) m.RecordTreatyOutcome("f" + i, IntelligenceNation.Starmound, IntelligenceNation.Forge, true, 8);
        Check(m.Trust(IntelligenceNation.Starmound, IntelligenceNation.Forge) == 100, "upper bound");
        Check(m.RunRecon("miss", IntelligenceNation.Forge, IntelligenceNation.Irontree, IntelligenceThreat.TroopMovement, 49, 10, 8) == null, "detection threshold miss");
        IntelligenceWarning w = m.RunRecon("s", IntelligenceNation.Forge, IntelligenceNation.Forge, IntelligenceThreat.SwarmWave, 50, 12, 8);
        Check(w != null && w.ExpectedDay == 12 && w.ReportDay == 8, "swarm early warning");
        w = m.RunRecon("t", IntelligenceNation.Forge, IntelligenceNation.Irontree, IntelligenceThreat.TroopMovement, 100, 13, 8);
        Check(w != null && w.Subject == IntelligenceNation.Irontree && m.Warnings.Count == 2, "movement warning");
        string before = IntelligenceTrustXmlCodec.Write(m);
        Reject(delegate { m.RecordTreatyOutcome("s", IntelligenceNation.Forge, IntelligenceNation.Irontree, true, 9); });
        Reject(delegate { m.AdvanceTo(7); });
        Reject(delegate { m.RunRecon("x", IntelligenceNation.Forge, IntelligenceNation.Forge, IntelligenceThreat.TroopMovement, 50, 10, 9); });
        Reject(delegate { m.RunRecon("x", IntelligenceNation.Forge, IntelligenceNation.Forge, IntelligenceThreat.SwarmWave, 50, 9, 9); });
        Reject(delegate { m.RunRecon("x", IntelligenceNation.Forge, IntelligenceNation.Forge, IntelligenceThreat.SwarmWave, 101, 10, 9); });
        Reject(delegate { m.RecordTreatyOutcome("x", (IntelligenceNation)6, IntelligenceNation.Forge, true, 9); });
        Check(IntelligenceTrustXmlCodec.Write(m) == before, "failed commands must not mutate");
        IntelligenceAndTrustModel copy = IntelligenceTrustXmlCodec.Read(before);
        Check(copy.StateDigest == m.StateDigest && copy.Warnings.Count == 2, "replay digest and warnings");
        Check(IntelligenceTrustXmlCodec.Write(copy) == before, "canonical roundtrip");
        copy.AdvanceTo(1000); m.AdvanceTo(1000);
        Check(copy.Trust(IntelligenceNation.Forge, IntelligenceNation.Starmound) == 50 && copy.StateDigest == m.StateDigest, "continuation");
        Reject(delegate { IntelligenceTrustXmlCodec.Read(before.Replace("kind=\"treaty\"", "kind=\"invalid\"")); });
        Reject(delegate { IntelligenceTrustXmlCodec.Read(before.Replace("digest=\"", "digest=\"0")); });
        Reject(delegate { IntelligenceTrustXmlCodec.Read(before.Replace("version=\"1\"", "version=\"1\" extra=\"x\"")); });
        Reject(delegate { IntelligenceTrustXmlCodec.Read(before.Replace("day=\"8\"", "day=\"08\"")); });
        Reject(delegate { IntelligenceTrustXmlCodec.Read("<!DOCTYPE intelligenceTrust [<!ENTITY x 'x'>]>" + before); });
        Reject(delegate { IntelligenceTrustXmlCodec.Read(before.Replace("<event", "<!--x--><event")); });
        Reject(delegate { IntelligenceTrustXmlCodec.Read(Resign(before.Replace("id=\"broken\"", "id=\"ok\""))); });
        Reject(delegate { IntelligenceTrustXmlCodec.Read(Resign(before.Replace("id=\"s\" a=\"2\" b=\"2\" c=\"50\"", "id=\"s\" a=\"2\" b=\"2\" c=\"151\""))); });
        sw.Stop();
        Console.WriteLine("Batch 82A: " + checks + " checks passed in " + sw.ElapsedMilliseconds + " ms.");
    }
}
