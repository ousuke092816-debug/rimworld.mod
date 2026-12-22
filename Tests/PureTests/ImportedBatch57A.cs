using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

namespace Inheritance.PureTests.Imported
{
internal static class ReductionSwarmFrontlineTests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch57A", delegate { Inheritance.PureTests.PureAssert.AreEqual(0, RunIsolated()); }); }

    private static int checks;
    private static void Check(bool condition, string name) { checks++; if (!condition) throw new Exception("Failed: " + name); }
    private static void Reject(Action action, string name)
    {
        checks++; try { action(); } catch (Exception) { return; } throw new Exception("Accepted: " + name);
    }
    private static string Rehash(string xml)
    {
        int begin = xml.IndexOf('>') + 1, end = xml.LastIndexOf("</frontline>", StringComparison.Ordinal);
        string hash; using (SHA256 s = SHA256.Create()) hash = BitConverter.ToString(s.ComputeHash(Encoding.UTF8.GetBytes(xml.Substring(begin, end - begin)))).Replace("-", "").ToLowerInvariant();
        int start = xml.IndexOf("digest=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, start) + hash + xml.Substring(start + 64);
    }
    private static void Run()
    {
        ReductionSwarmFrontlineModel m = new ReductionSwarmFrontlineModel();
        Check(m.Phase == FrontlineCampaignPhase.Dormant, "initial phase");
        m.AddNode(1, 20, 30, 10); m.AddNode(2, 0, 0, 0); m.AddNode(3, 0, 0, 0);
        m.AddLink(1, 2); m.AddLink(2, 3);
        Check(m.AdjacentSpreadPressure(2) == 6 && m.AdjacentSpreadPressure(3) == 0, "pressure");
        m.AdvanceSpread();
        Check(m.GetNode(2).Encroachment == 6 && m.GetNode(3).Encroachment == 0, "synchronous spread");
        Check(m.CurrentThreat == 66 && m.PeakThreat == 66 && m.Phase == FrontlineCampaignPhase.Escalating, "escalation");
        string prior = ReductionSwarmFrontlineXmlCodec.Write(m);
        Reject(delegate { m.AddLink(2, 1); }, "duplicate edge");
        Reject(delegate { m.AddLink(1, 1); }, "self edge");
        Reject(delegate { m.AddNode(4, 101, 0, 0); }, "encroachment limit");
        Reject(delegate { m.AddNode(-1, 0, 0, 0); }, "negative tile");
        Reject(delegate { m.PreparePurification("bad", 1, (PurificationForce)3, "fire", 10); }, "unknown force");
        Reject(delegate { m.PreparePurification("bad", 1, PurificationForce.Player, "fire", 0); }, "zero strength");
        Check(ReductionSwarmFrontlineXmlCodec.Write(m) == prior, "rejections do not mutate");
        m.PreparePurification("player", 1, PurificationForce.Player, "fire", 30);
        ReductionSwarmFrontlineModel prepared = ReductionSwarmFrontlineXmlCodec.Read(ReductionSwarmFrontlineXmlCodec.Write(m));
        Check(prepared.GetOperation("player").Status == PurificationStatus.Prepared, "prepared operation round trip");
        Check(prepared.Execute("player").Status == PurificationStatus.Repelled, "prepared operation resumes");
        Reject(delegate { m.PreparePurification("second", 1, PurificationForce.Coalition, "ice", 10); }, "concurrent operation");
        Check(m.Execute("player").Status == PurificationStatus.Repelled, "partial operation repelled");
        Check(m.GetNode(1).Encroachment == 0 && m.GetNode(1).HiveStrength == 20, "purification effects");
        Check(m.Phase == FrontlineCampaignPhase.Containing && m.PeakThreat == 66, "containment");
        Reject(delegate { m.Execute("player"); }, "execute twice");
        m.PreparePurification("coalition", 1, PurificationForce.Coalition, "ice", 30);
        Check(m.Execute("coalition").Status == PurificationStatus.Cleared, "coalition clears");
        m.PreparePurification("last", 2, PurificationForce.Player, "ice", 100);
        Check(m.Execute("last").Status == PurificationStatus.Cleared && m.Phase == FrontlineCampaignPhase.Contained, "global contained");
        Check(m.GetOperation("last").AppliedResistancePercent == 5, "repetition adaptation");
        Reject(delegate { m.PreparePurification("empty", 2, PurificationForce.Player, "ice", 1); }, "clear tile");
        string xml = ReductionSwarmFrontlineXmlCodec.Write(m);
        ReductionSwarmFrontlineModel restored = ReductionSwarmFrontlineXmlCodec.Read(xml);
        Check(ReductionSwarmFrontlineXmlCodec.Write(restored) == xml, "round trip");
        Check(restored.Phase == m.Phase && restored.PeakThreat == m.PeakThreat && restored.GetOperation("last").EffectiveStrength == m.GetOperation("last").EffectiveStrength, "replayed state");
        Check(ReductionSwarmFrontlineXmlCodec.StateDigest(m).Length == 64 && ReductionSwarmFrontlineXmlCodec.StateDigest(m) == ReductionSwarmFrontlineXmlCodec.StateDigest(restored), "digest");
        Reject(delegate { ReductionSwarmFrontlineXmlCodec.Read(xml.Replace("digest=\"", "digest=\"0")); }, "digest forgery");
        Reject(delegate { ReductionSwarmFrontlineXmlCodec.Read(xml.Replace("a=\"player\"", "a=\"altered\"")); }, "event tamper");
        Reject(delegate { ReductionSwarmFrontlineXmlCodec.Read(Rehash(xml.Replace("k=\"node\"", "k=\"fake\""))); }, "unknown event with valid hash");
        Reject(delegate { ReductionSwarmFrontlineXmlCodec.Read(Rehash(xml.Replace("b=\"20\"", "b=\"101\""))); }, "invalid state with valid hash");
        Reject(delegate { ReductionSwarmFrontlineXmlCodec.Read(Rehash(xml.Replace("k=\"spread\" a=\"\"", "k=\"spread\" a=\"unused\""))); }, "extra event data with valid hash");
        Reject(delegate { ReductionSwarmFrontlineXmlCodec.Read("<!DOCTYPE frontline [<!ENTITY x 'x'>]>" + xml); }, "DTD");
        Reject(delegate { ReductionSwarmFrontlineXmlCodec.Read(" " + xml); }, "noncanonical whitespace");
        Reject(delegate { ReductionSwarmFrontlineXmlCodec.Read(new string(' ', 1000001)); }, "size limit");
        Check(ReductionSwarmFrontlineXmlCodec.Write(ReductionSwarmFrontlineXmlCodec.Read(ReductionSwarmFrontlineXmlCodec.Write(new ReductionSwarmFrontlineModel()))) == ReductionSwarmFrontlineXmlCodec.Write(new ReductionSwarmFrontlineModel()), "empty round trip");

        ReductionSwarmFrontlineModel cap = new ReductionSwarmFrontlineModel();
        for (int i = 0; i < 12; i++) cap.AddNode(i, 100, 0, 0);
        for (int i = 0; i < 12; i++)
        {
            string id = "op" + i.ToString(); cap.PreparePurification(id, i, PurificationForce.Player, "single", 100);
            PurificationOperation o = cap.Execute(id);
            Check(o.AppliedResistancePercent == Math.Min(i * 5, 35), "resistance progression");
            Check(o.EffectiveStrength >= 65 && cap.GetNode(i).Encroachment <= 35, "bounded impact");
        }
        Check(cap.ResistanceFor("single") == 35 && cap.ResistanceFor("other") == 0, "cap and variety");
        cap.PreparePurification("finish", 11, PurificationForce.Coalition, "single", 100);
        Check(cap.Execute("finish").Status == PurificationStatus.Cleared, "repeated tactic remains viable");
        string save = ReductionSwarmFrontlineXmlCodec.Write(cap);
        ReductionSwarmFrontlineModel reload = ReductionSwarmFrontlineXmlCodec.Read(save);
        cap.PreparePurification("new", 10, PurificationForce.Player, "other", 100); reload.PreparePurification("new", 10, PurificationForce.Player, "other", 100);
        cap.Execute("new"); reload.Execute("new");
        Check(ReductionSwarmFrontlineXmlCodec.Write(cap) == ReductionSwarmFrontlineXmlCodec.Write(reload), "deterministic continuation");
        Check(cap.ResistanceFor("single") == 0 && cap.ResistanceFor("other") == 5, "adaptation reset");
        ReductionSwarmFrontlineModel pressure = new ReductionSwarmFrontlineModel();
        pressure.AddNode(0, 99, 0, 0);
        for (int i = 1; i <= 4; i++) { pressure.AddNode(i, 100, 100, 100); pressure.AddLink(0, i); }
        Check(pressure.AdjacentSpreadPressure(0) == 100, "pressure cap");
        pressure.AdvanceSpread();
        Check(pressure.GetNode(0).Encroachment == 100, "encroachment cap");
        Check(pressure.GetNode(1).AdjacentTiles.Count == 1 && pressure.GetNode(1).AdjacentTiles[0] == 0, "links symmetric");
        ReductionSwarmFrontlineModel full = new ReductionSwarmFrontlineModel();
        for (int i = 0; i < ReductionSwarmFrontlineModel.MaximumEvents; i++) full.AdvanceSpread();
        Reject(delegate { full.AdvanceSpread(); }, "event limit");
    }
    public static int RunIsolated()
    {
        Stopwatch timer = Stopwatch.StartNew();
        try { Run(); timer.Stop(); Console.WriteLine("Batch 57A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms"); if (timer.ElapsedMilliseconds >= 500) throw new Exception("Runtime limit exceeded."); return 0; }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}

}
