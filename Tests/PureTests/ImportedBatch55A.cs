using System;
using System.Diagnostics;
using Inheritance.Colony;

namespace Inheritance.PureTests.Imported
{
internal static class ResidentPolicyAndMoraleTests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch55A", delegate { RunIsolated(); }); }

    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static void Reject(Action action, string message)
    { bool failed = false; try { action(); } catch (Exception) { failed = true; } Check(failed, message); }
    private static ResidentPolicyPreset Preset(string tag) { return new ResidentPolicyPreset(tag + "food", tag + "apparel", tag + "medical", tag + "work"); }
    public static void RunIsolated()
    {
        Stopwatch timer = Stopwatch.StartNew();
        ResidentPolicyAndMoraleModel m = new ResidentPolicyAndMoraleModel();
        m.SetSitePolicy("A<&\r", Preset("a")); m.CloneSitePolicy("A<&\r", "B");
        m.SetSitePolicy("A<&\r", Preset("new"));
        ResidentPolicyPreset copied = m.SitePolicy("B");
        Check(copied.FoodPolicy == "afood" && copied.ApparelPolicy == "aapparel" && copied.MedicalPolicy == "amedical" && copied.WorkSchedulePolicy == "awork", "clone all axes");
        Check(!Object.ReferenceEquals(copied, m.SitePolicy("B")), "defensive clone");
        m.AddResident("p", "culture1", "A<&\r", 50, 0); m.AddResident("c", "culture2", "A<&\r", 50, 0); m.AddResident("s", "culture1", "B", 50, 0);
        m.SetResidentPolicy("p", Preset("resident"));
        Check(m.EffectivePolicy("p").MedicalPolicy == "residentmedical", "resident override");
        m.AddKinship(new KinshipEdge("p", "c", KinshipKind.Parent)); m.AddKinship(new KinshipEdge("c", "p", KinshipKind.Child));
        m.AddKinship(new KinshipEdge("p", "s", KinshipKind.Spouse)); m.AddKinship(new KinshipEdge("p", "outside", KinshipKind.Sibling));
        Reject(delegate { m.AddKinship(new KinshipEdge("p", "c", KinshipKind.Parent)); }, "duplicate edge");
        Reject(delegate { new KinshipEdge("p", "p", KinshipKind.Spouse); }, "self edge");
        Check(m.KinshipLinks().Count == 4, "all edges");
        m.AdvanceDay("p", 1, 100, true, 100, 8);
        Check(m.Resident("p").Morale == 61, "food festival multicultural family calculation");
        string beforeReject = m.StateDigest;
        Reject(delegate { m.AdvanceDay("p", 1, 100, true, 100, 8); }, "duplicate day");
        Reject(delegate { m.AdvanceDay("p", 3, 100, true, 100, 8); }, "gap");
        Reject(delegate { m.AdvanceDay("p", 2, 101, true, 100, 8); }, "food range");
        Reject(delegate { m.AdvanceDay("p", 2, 50, false, -1, 8); }, "harmony range");
        Reject(delegate { m.AdvanceDay("p", 2, 50, false, 0, 25); }, "work range");
        Check(beforeReject == m.StateDigest, "failed ticks are atomic");
        m.MoveResident("c", "B", true); m.UseSitePolicy("p"); m.CloneSitePolicy("B", "A<&\r");
        Check(m.EffectivePolicy("p").WorkSchedulePolicy == "awork", "site default restored");
        m.AdvanceDay("p", 2, 0, false, 100, 12);
        Check(m.Resident("p").Morale == 49, "separation and overwork");
        m.MoveResident("s", "A<&\r", false); m.AdvanceDay("p", 3, 50, false, 0, 8);
        Check(m.Resident("p").Morale == 48, "reunion bonus and separated relatives");
        Check(m.KinshipLinks().Count == 4, "custody and updates preserve edges");
        string xml = ResidentPolicyMoraleXmlCodec.Serialize(m); string digest = m.StateDigest;
        ResidentPolicyAndMoraleModel n = ResidentPolicyMoraleXmlCodec.Deserialize(xml);
        Check(n.StateDigest == digest && ResidentPolicyMoraleXmlCodec.Serialize(n) == xml, "round trip");
        Check(n.KinshipLinks().Count == 4 && n.Resident("c").InCustody, "round trip kinship and custody");
        for (int i = 0; i < m.KinshipLinks().Count; i++)
        {
            KinshipEdge a = m.KinshipLinks()[i], b = n.KinshipLinks()[i];
            Check(a.FromId == b.FromId && a.ToId == b.ToId && a.Kind == b.Kind, "kinship identity and direction");
        }
        Check(n.EffectivePolicy("p").FoodPolicy == "afood" && n.SitePolicy("B").MedicalPolicy == "amedical", "policy round trip");
        m.AdvanceDay("p", 4, 70, true, 50, 9); n.AdvanceDay("p", 4, 70, true, 50, 9);
        Check(m.StateDigest == n.StateDigest, "deterministic continuation");
        Reject(delegate { ResidentPolicyMoraleXmlCodec.Deserialize(xml.Replace("morale=\"48\"", "morale=\"49\"")); }, "tamper");
        Reject(delegate { ResidentPolicyMoraleXmlCodec.Deserialize(xml.Replace("<sites>", "<sites extra=\"1\">")); }, "unknown field");
        Reject(delegate { ResidentPolicyMoraleXmlCodec.Deserialize(xml.Replace("<kinship>", "<kinship extra=\"x\">")); }, "unknown kinship field");
        Reject(delegate { ResidentPolicyMoraleXmlCodec.Deserialize("<!DOCTYPE a [<!ENTITY x SYSTEM 'file:///c:/secret'>]>" + xml); }, "DTD prohibited");
        Reject(delegate { ResidentPolicyMoraleXmlCodec.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { ResidentPolicyMoraleXmlCodec.Deserialize(xml.Replace("kind=\"Parent\"", "kind=\"Unknown\"")); }, "edge kind");
        Reject(delegate { m.MoveResident("p", "missing", false); }, "unknown site");
        Check(m.KinshipLinks().Count == 4, "failed operations preserve kinship");
        ResidentPolicyAndMoraleModel limits = new ResidentPolicyAndMoraleModel(); limits.SetSitePolicy("x", Preset("x")); limits.AddResident("low", "one", "x", 0, 0); limits.AddResident("high", "two", "x", 100, 0);
        limits.AdvanceDay("low", 1, 0, false, 0, 24); limits.AdvanceDay("high", 1, 100, true, 100, 0);
        Check(limits.Resident("low").Morale == 0 && limits.Resident("high").Morale == 100, "morale clamps");
        timer.Stop(); Console.WriteLine("Batch 55A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms");
        if (timer.ElapsedMilliseconds >= 500) throw new Exception("Test time exceeded 500 ms");
    }
}

}
