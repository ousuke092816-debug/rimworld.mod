using System;
using System.Diagnostics;
using System.Text;
using System.Security.Cryptography;
using Inheritance.World;

namespace Inheritance.PureTests.Imported
{
public static class CampaignVictoryTests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch68A", delegate { Inheritance.PureTests.PureAssert.AreEqual(0, RunIsolated()); }); }

    private static int checks;
    private static void Check(bool condition, string label) { checks++; if (!condition) throw new Exception(label); }
    private static void Reject(Action action, string label) { bool failed = false; try { action(); } catch (Exception) { failed = true; } Check(failed, label); }
    private static CampaignVictoryObservation O(int day, int a, int p, bool council, int nodes, int remaining, bool contained,
        int cultures, int relics, int research, int direct, int delegated, bool tier, bool stable)
    { return new CampaignVictoryObservation(day,a,p,council,nodes,remaining,contained,cultures,relics,research,direct,delegated,tier,stable); }
    private static CampaignVictoryObservation Full(int day)
    { return O(day,63,63,true,2,0,true,63,1,1,1,1,true,true); }
    private static string Hash(string text)
    {
        using (SHA256 s = SHA256.Create()) { StringBuilder b = new StringBuilder(); foreach (byte x in s.ComputeHash(Encoding.UTF8.GetBytes(text))) b.Append(x.ToString("x2")); return b.ToString(); }
    }
    private static string Wrap(string payload)
    { return "<CampaignVictory version=\"1\" StateDigest=\"" + Hash(payload) + "\">" + payload + "</CampaignVictory>"; }
    private static void Run()
    {
        CampaignVictoryArcModel m = new CampaignVictoryArcModel();
        CampaignVictoryPath[] paths = (CampaignVictoryPath[])Enum.GetValues(typeof(CampaignVictoryPath));
        string empty = CampaignVictoryXmlCodec.Serialize(m);
        Check(CampaignVictoryXmlCodec.Serialize(CampaignVictoryXmlCodec.Deserialize(empty)) == empty, "empty round trip");
        foreach (CampaignVictoryPath p in paths) { Check(!m.CanClaim(p), "initial claim"); Reject(delegate { m.Claim(p); }, "premature claim"); Reject(delegate { m.CreateEpilogue(p, "en"); }, "premature card"); }
        Reject(delegate { m.GetStage((CampaignVictoryPath)9); }, "invalid path");
        Reject(delegate { m.Observe(null); }, "null observation");
        Reject(delegate { Full(-1); }, "negative day");
        Reject(delegate { O(0,64,0,false,0,0,false,0,0,0,0,0,false,false); }, "mask range");
        Reject(delegate { O(0,0,0,false,1,2,false,0,0,0,0,0,false,false); }, "node counts");
        Reject(delegate { O(0,0,0,false,0,0,true,0,0,0,0,0,false,false); }, "empty containment");
        Reject(delegate { O(0,0,0,false,0,0,false,0,0,0,1,0,true,true); }, "no delegated network");
        m.Observe(Full(0));
        foreach (CampaignVictoryPath p in paths) { Check(m.GetStage(p) == 1, "foundation"); Check(!m.CanClaim(p), "stage separation"); }
        m.Observe(Full(1));
        for (int i = 0; i < 3; i++) Check(m.CanClaim(paths[i]), "complete prerequisites");
        Check(!m.CanClaim(paths[3]), "stability threshold");
        Reject(delegate { m.Observe(Full(1)); }, "duplicate day");
        m.Observe(O(2,63,62,true,2,1,false,63,0,1,1,1,true,true));
        for (int i = 0; i < 3; i++) { Check(!m.CanClaim(paths[i]), "prerequisite regression"); Reject(delegate { m.Claim(paths[i]); }, "regressed claim"); }
        m.Observe(Full(3));
        foreach (CampaignVictoryPath p in paths) if (p != paths[3]) m.Claim(p);
        for (int day = 4; day <= 28; day++) m.Observe(Full(day));
        Check(m.StableDays == 29 && !m.CanClaim(paths[3]), "29 days insufficient");
        m.Observe(Full(29)); Check(m.StableDays == 30 && m.CanClaim(paths[3]), "30 days sufficient");
        m.Claim(paths[3]);
        foreach (CampaignVictoryPath p in paths) {
            Check(m.GetStage(p) == 3 && !m.CanClaim(p), "claimed once");
            CampaignVictoryCard en = m.CreateEpilogue(p,"en"), ja = m.CreateEpilogue(p,"ja");
            Check(en.Path == p && ja.Path == p && en.Day == ja.Day && en.Title.Length > 0 && ja.Summary.Length > 0 && en.Title != ja.Title, "bilingual card");
            Reject(delegate { m.Claim(p); }, "duplicate claim");
        }
        Reject(delegate { m.CreateEpilogue(paths[0],"fr"); }, "unsupported language");
        string xml = CampaignVictoryXmlCodec.Serialize(m); string digest = CampaignVictoryXmlCodec.StateDigest(m);
        Check(digest.Length == 64 && xml.Contains(digest), "digest");
        CampaignVictoryArcModel copy = CampaignVictoryXmlCodec.Deserialize(xml);
        Check(CampaignVictoryXmlCodec.Serialize(copy) == xml && copy.StableDays == 30, "canonical round trip");
        foreach (CampaignVictoryPath p in paths) Check(copy.GetClaimDay(p) == m.GetClaimDay(p) && copy.GetStage(p) == 3, "claim replay");
        Reject(delegate { CampaignVictoryXmlCodec.Deserialize(xml.Replace("day=\"1\"", "day=\"7\"")); }, "tampering");
        Reject(delegate { CampaignVictoryXmlCodec.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { CampaignVictoryXmlCodec.Deserialize(xml.Replace("<Events>", "<Events extra=\"x\">")); }, "unknown attribute");
        Reject(delegate { CampaignVictoryXmlCodec.Deserialize(xml.Replace("<Events>", "<Events><!-- comment -->")); }, "comment");
        Reject(delegate { CampaignVictoryXmlCodec.Deserialize("<!DOCTYPE x [<!ENTITY a SYSTEM 'file:///C:/x'>]><x>&a;</x>"); }, "DTD");
        Reject(delegate { CampaignVictoryXmlCodec.Deserialize(Wrap("<Events><Claim path=\"SixNationCoalitionUnity\" /></Events>")); }, "forged replay even with recomputed hash");
        Reject(delegate { CampaignVictoryXmlCodec.Deserialize(Wrap("<Events><Claim path=\"0\" /></Events>")); }, "numeric enum");
        CampaignVictoryArcModel gap = new CampaignVictoryArcModel();
        for (int day = 0; day < 29; day++) gap.Observe(Full(day));
        gap.Observe(Full(30)); Check(gap.StableDays == 1 && !gap.CanClaim(paths[3]), "gap resets stability");
        gap.Observe(O(31,63,63,true,2,0,true,63,1,1,1,1,true,false)); Check(gap.StableDays == 0, "instability resets");
        gap.Observe(Full(32)); Check(gap.StableDays == 1, "stability restarts");
        CampaignVictoryArcModel masks = new CampaignVictoryArcModel();
        masks.Observe(O(0,1,2,false,1,1,false,1,0,0,1,1,false,false));
        Check(masks.GetStage(paths[0]) == 0, "distinct nation masks");
        masks.Observe(O(1,63,63,false,1,0,false,63,1,0,1,1,false,false));
        masks.Observe(O(2,63,63,false,1,0,false,63,1,0,1,1,false,false));
        for (int i = 0; i < 4; i++) Check(!masks.CanClaim(paths[i]), "each missing prerequisite");
        CampaignVictoryObservation[] missing = {
            O(2,62,63,true,2,0,true,63,1,1,1,1,true,true),
            O(2,63,62,true,2,0,true,63,1,1,1,1,true,true),
            O(2,63,63,false,2,0,true,63,1,1,1,1,true,true),
            O(2,63,63,true,0,0,false,63,1,1,1,1,true,true),
            O(2,63,63,true,2,1,false,63,1,1,1,1,true,true),
            O(2,63,63,true,2,0,false,63,1,1,1,1,true,true),
            O(2,63,63,true,2,0,true,62,1,1,1,1,true,true),
            O(2,63,63,true,2,0,true,63,0,1,1,1,true,true),
            O(2,63,63,true,2,0,true,63,1,0,1,1,true,true)
        };
        int[] affected = { 0,0,0,1,1,1,2,2,2 };
        for (int i = 0; i < missing.Length; i++) {
            CampaignVictoryArcModel one = new CampaignVictoryArcModel(); one.Observe(Full(0)); one.Observe(Full(1));
            one.Observe(missing[i]); Check(!one.CanClaim(paths[affected[i]]), "individually missing prerequisite " + i);
        }
        CampaignVictoryArcModel metro = new CampaignVictoryArcModel();
        for (int day = 0; day < 30; day++) metro.Observe(Full(day));
        metro.Observe(O(30,63,63,true,2,0,true,63,1,1,0,1,false,true));
        Check(!metro.CanClaim(paths[3]) && metro.StableDays == 0, "direct city required");
        for (int day = 31; day < 61; day++) metro.Observe(Full(day));
        metro.Observe(O(61,63,63,true,2,0,true,63,1,1,1,0,false,true));
        Check(!metro.CanClaim(paths[3]) && metro.StableDays == 0, "delegated network required");
        for (int day = 62; day < 92; day++) metro.Observe(Full(day));
        metro.Observe(O(92,63,63,true,2,0,true,63,1,1,1,1,false,true));
        Check(!metro.CanClaim(paths[3]) && metro.StableDays == 0, "tier four required");
    }
    public static int RunIsolated()
    {
        Stopwatch watch = Stopwatch.StartNew();
        try { Run(); watch.Stop(); Console.WriteLine("Batch 68A: " + checks + " checks passed in " + watch.ElapsedMilliseconds + " ms"); return 0; }
        catch (Exception ex) { Console.WriteLine(ex.ToString()); return 1; }
    }
}

}
