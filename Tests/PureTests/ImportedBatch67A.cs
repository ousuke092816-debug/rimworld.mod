using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

namespace Inheritance.PureTests.Imported
{
internal static class Batch67ATests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch67A", delegate { Inheritance.PureTests.PureAssert.AreEqual(0, RunIsolated()); }); }

    private static int checks;
    private static void Check(bool condition, string name) { checks++; if (!condition) throw new Exception("Failed: " + name); }
    private static void Reject(Action action, string name) { bool failed = false; try { action(); } catch (Exception) { failed = true; } Check(failed, name); }
    private static ResidentSkillProfile Person(string id, string site, bool starving, bool injured, bool deceased, int[] skills, ResidentPassion[] passions)
    { return new ResidentSkillProfile(id, site, starving, injured, deceased, skills, passions); }
    private static string Hash(string s) { using (SHA256 sha = SHA256.Create()) { StringBuilder b = new StringBuilder(); foreach (byte x in sha.ComputeHash(Encoding.UTF8.GetBytes(s))) b.Append(x.ToString("x2")); return b.ToString(); } }
    public static int RunIsolated()
    {
        Stopwatch watch = Stopwatch.StartNew();
        int[] demands = { 2, 1, 1, 1, 1, 1 }; int[] skills = { 10, 4, 2, 3, 5, 6 }; ResidentPassion[] passions = { ResidentPassion.Major, ResidentPassion.None, ResidentPassion.Minor, ResidentPassion.None, ResidentPassion.None, ResidentPassion.None };
        ResidentWorkSite site = new ResidentWorkSite("s&1", ResidentWorkRole.Farming, demands);
        ResidentWorkSite other = new ResidentWorkSite("other", ResidentWorkRole.Trading, new int[] { 1, 0, 0, 0, 0, 0 });
        ResidentSkillProfile original = Person("a", "s&1", false, false, false, skills, passions);
        skills[0] = 0; passions[0] = ResidentPassion.None; demands[0] = 0;
        Check(original.Skill(ResidentWorkRole.Farming) == 10 && original.Passion(ResidentWorkRole.Farming) == ResidentPassion.Major && site.Demand(ResidentWorkRole.Farming) == 2, "input arrays copied");
        List<ResidentSkillProfile> workers = new List<ResidentSkillProfile>(); workers.Add(original);
        workers.Add(Person("b", "s&1", false, false, false, new int[] { 10, 0, 0, 10, 0, 0 }, new ResidentPassion[6]));
        workers.Add(Person("c", "s&1", false, false, false, new int[] { 10, 0, 0, 0, 0, 10 }, new ResidentPassion[6]));
        workers.Add(Person("d", "s&1", false, false, false, new int[] { 10, 0, 0, 0, 0, 0 }, new ResidentPassion[6]));
        workers.Add(Person("away", "other", false, false, false, new int[] { 20, 20, 20, 20, 20, 20 }, new ResidentPassion[6]));
        for (int mask = 1; mask < 8; mask++) workers.Add(Person("excluded" + mask, "s&1", (mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, new int[] { 20, 20, 20, 20, 20, 20 }, new ResidentPassion[6]));
        ResidentSkillAssignmentModel model = new ResidentSkillAssignmentModel(8, new ResidentWorkSite[] { site, other }, workers);
        Check(model.Assignments.Count == 5, "eligible assignments only");
        foreach (ResidentWorkAssignment a in model.Assignments) { Check(!a.ResidentId.StartsWith("excluded"), "health gate " + a.ResidentId); Check((a.SiteId == "other") == (a.ResidentId == "away"), "site isolation"); }
        Check(model.Assignments[1].Role == ResidentWorkRole.Medical && model.Assignments[1].ResidentId == "b", "medical first and matched");
        Check(model.Assignments[2].Role == ResidentWorkRole.Guarding && model.Assignments[2].ResidentId == "c", "guard second and matched");
        Check(model.Assignments[3].ResidentId == "a" && model.Assignments[3].Role == ResidentWorkRole.Farming, "passion tie break");
        Check(model.Throughput("s&1", ResidentWorkRole.Farming) == 176, "throughput");
        Check(!model.CriticalUnderstaffed("s&1") && model.Understaffed("s&1", ResidentWorkRole.Mining), "staffing alerts");
        Check(model.Residents[0].Skill(ResidentWorkRole.Farming) == 10, "skill remains unchanged");
        string xml = ResidentSkillAssignmentXmlCodec.Serialize(model); string digest = model.StateDigest;
        Check(digest.Length == 64, "sha256 length");
        ResidentSkillAssignmentModel roundtrip = ResidentSkillAssignmentXmlCodec.Deserialize(xml);
        Check(ResidentSkillAssignmentXmlCodec.Serialize(roundtrip) == xml && roundtrip.StateDigest == digest, "canonical roundtrip");
        Check(roundtrip.Throughput("s&1", ResidentWorkRole.Farming) == 176, "recomputed throughput");
        workers.Reverse(); ResidentSkillAssignmentModel reversed = new ResidentSkillAssignmentModel(8, new ResidentWorkSite[] { other, site }, workers);
        Check(ResidentSkillAssignmentXmlCodec.Serialize(reversed) == xml, "input order independence");
        Check(ResidentSkillAssignmentXmlCodec.Serialize(model) == xml, "stable serialization");
        Reject(delegate { ResidentSkillAssignmentXmlCodec.Deserialize(xml.Replace("s0=\"10\"", "s0=\"11\"")); }, "tamper");
        Reject(delegate { ResidentSkillAssignmentXmlCodec.Deserialize("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///none'>]>" + xml); }, "DTD");
        Reject(delegate { ResidentSkillAssignmentXmlCodec.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { ResidentSkillAssignmentXmlCodec.Deserialize(xml.Replace("<Site ", "<Site unexpected=\"x\" ")); }, "unknown attribute");
        Reject(delegate { ResidentSkillAssignmentXmlCodec.Deserialize(xml.Replace("</ResidentSkillAssignment>", "<Unknown /></ResidentSkillAssignment>")); }, "unknown element");
        Reject(delegate { ResidentSkillAssignmentXmlCodec.Deserialize(xml + " "); }, "canonical trailing space");
        string invalid = xml.Replace("s0=\"10\"", "s0=\"21\""); string payload = invalid.Replace(" digest=\"" + digest + "\"", ""); invalid = invalid.Replace(digest, Hash(payload));
        string forged = invalid; Reject(delegate { ResidentSkillAssignmentXmlCodec.Deserialize(forged); }, "invalid skill with recomputed digest");
        Reject(delegate { new ResidentSkillAssignmentModel(0, new ResidentWorkSite[] { site }, workers); }, "shift bounds");
        Reject(delegate { new ResidentWorkSite("bad", (ResidentWorkRole)99, new int[6]); }, "invalid role");
        Reject(delegate { Person("bad", "s&1", false, false, false, new int[] { 21, 0, 0, 0, 0, 0 }, new ResidentPassion[6]); }, "skill bounds");
        Reject(delegate { Person("bad", "s&1", false, false, false, new int[6], new ResidentPassion[] { (ResidentPassion)4, 0, 0, 0, 0, 0 }); }, "invalid passion");
        Reject(delegate { new ResidentSkillAssignmentModel(8, new ResidentWorkSite[] { site, site }, new ResidentSkillProfile[0]); }, "duplicate site");
        Reject(delegate { new ResidentSkillAssignmentModel(8, new ResidentWorkSite[] { site }, new ResidentSkillProfile[] { original, original }); }, "duplicate resident");
        Reject(delegate { new ResidentSkillAssignmentModel(8, new ResidentWorkSite[] { site }, new ResidentSkillProfile[] { Person("z", "unknown", false, false, false, new int[6], new ResidentPassion[6]) }); }, "unknown site");
        ResidentSkillAssignmentModel empty = new ResidentSkillAssignmentModel(1, new ResidentWorkSite[] { site }, new ResidentSkillProfile[0]);
        Check(empty.CriticalUnderstaffed("s&1") && empty.Assignments.Count == 0 && empty.Throughput("s&1", ResidentWorkRole.Medical) == 0, "empty staffing alerts");
        Check(ResidentSkillAssignmentXmlCodec.Deserialize(ResidentSkillAssignmentXmlCodec.Serialize(empty)).CriticalUnderstaffed("s&1"), "empty roundtrip");
        Check(watch.ElapsedMilliseconds < 500, "time budget");
        Console.WriteLine("Batch 67A: {0} checks passed in {1} ms", checks, watch.ElapsedMilliseconds); return 0;
    }
}

}
