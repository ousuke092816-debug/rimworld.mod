using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

internal static class GenerationalSuccessionTests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action, string message) { checks++; try { action(); } catch (Exception) { return; } throw new Exception("Accepted: " + message); }
    private static Dictionary<string, int> Skills(params object[] pairs)
    { Dictionary<string, int> d = new Dictionary<string, int>(); for (int i = 0; i < pairs.Length; i += 2) d.Add((string)pairs[i], (int)pairs[i + 1]); return d; }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<events", StringComparison.Ordinal);
        string events = xml.Substring(start, xml.Length - start - "</succession>".Length);
        string hash;
        using (SHA256 sha = SHA256.Create())
        { StringBuilder b = new StringBuilder(); foreach (byte v in sha.ComputeHash(Encoding.UTF8.GetBytes(events))) b.Append(v.ToString("x2")); hash = b.ToString(); }
        int pos = xml.IndexOf("digest=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, pos) + hash + xml.Substring(pos + 64);
    }
    private static void Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        GenerationalSuccessionModel m = new GenerationalSuccessionModel();
        string empty = GenerationalSuccessionXmlCodec.Serialize(m);
        Check(GenerationalSuccessionXmlCodec.Serialize(GenerationalSuccessionXmlCodec.Deserialize(empty)) == empty, "empty round trip");
        Dictionary<string, int> mentorSkills = Skills("craft", 12, "medicine", 5);
        m.AddPawn("grand", "home", 3599, null, null, mentorSkills);
        mentorSkills["craft"] = 0;
        m.AddPawn("parent", "home", 2000, "grand", null, Skills("craft", 2));
        m.AddPawn("child", "home", 500, "parent", null, Skills("craft", 1));
        m.AddPawn("outsider", "away", 100, null, null, Skills());
        m.AddPawn("second-parent", "home", 2000, null, null, Skills());
        m.AddPawn("sibling", "home", 500, "parent", "second-parent", Skills());
        Check(m.GetPawn("sibling").Parent1Id == "parent" && m.GetPawn("sibling").Parent2Id == "second-parent", "two immutable parents");
        SuccessionPawn snapshot = m.GetPawn("parent");
        Reject(delegate { snapshot.Skills["craft"] = 20; }, "snapshot is read-only");
        Reject(delegate { m.AddPawn("bad", "home", 1500, "parent", null, Skills()); }, "underage parent");
        Reject(delegate { m.AddPawn("bad", "home", 0, "parent", "parent", Skills()); }, "duplicate parents");
        Reject(delegate { m.AddPawn("bad", "home", 0, "bad", null, Skills()); }, "self parent");
        Reject(delegate { m.AddPawn("bad", "home", -1, null, null, Skills()); }, "negative age");
        Reject(delegate { m.AddPawn("bad", "home", 0, null, null, Skills("craft", 21)); }, "skill above maximum");
        Reject(delegate { m.AddPawn("bad", "home", 0, "unknown", null, Skills()); }, "unknown parent");
        Reject(delegate { m.AddPawn("parent", "home", 0, null, null, Skills()); }, "duplicate living pawn");
        Reject(delegate { m.PairMentor("grand", "outsider"); }, "different sites");
        Reject(delegate { m.PairMentor("child", "parent"); }, "younger mentor");
        Reject(delegate { m.Retire("grand"); }, "before elder threshold");
        Reject(delegate { m.RecordNaturalDeath("grand", "corpse", "witness"); }, "death before threshold");
        m.PairMentor("grand", "parent");
        Reject(delegate { m.PairMentor("grand", "parent"); }, "second pairing");
        Reject(delegate { m.Teach("parent", "craft", 3); }, "per-action bound");
        Reject(delegate { m.Teach("parent", "unknown", 1); }, "missing mentor skill");
        m.Teach("parent", "craft", 2);
        Check(m.GetPawn("parent").Skills["craft"] == 4 && m.GetPawn("grand").Skills["craft"] == 12, "bounded transfer preserves mentor");
        Check(snapshot.Skills["craft"] == 2, "detached snapshot");
        for (int i = 0; i < 4; i++) m.Teach("parent", "craft", 2);
        Reject(delegate { m.Teach("parent", "craft", 1); }, "mentor cap");
        m.AdvanceDays(1);
        m.Retire("grand");
        Check(m.GetPawn("grand").Retired && m.GetPawn("parent").MentorId == "", "retirement clears pairing");
        Reject(delegate { m.PairMentor("grand", "parent"); }, "retired mentor");
        m.PairMentor("parent", "child");
        m.Teach("child", "craft", 2);
        m.EndMentorship("child");
        Reject(delegate { m.EndMentorship("child"); }, "already ended");
        m.PairMentor("parent", "child");
        m.RecordNaturalDeath("grand", "corpse-grand", "natural-observation");
        Check(m.GetPawn("grand").Dead && m.GetPawn("grand").CorpseId == "corpse-grand", "death recorded");
        Reject(delegate { m.RecordNaturalDeath("grand", "corpse2", "witness"); }, "dead pawn cannot die twice");
        Reject(delegate { m.AddPawn("grand", "home", 0, null, null, Skills()); }, "dead id cannot be reused");
        Reject(delegate { m.AddPawn("corpse-grand", "home", 0, null, null, Skills()); }, "corpse id cannot become pawn");
        int deadAge = m.GetPawn("grand").BiologicalAgeDays;
        m.AdvanceDays(1600);
        Check(m.GetPawn("grand").BiologicalAgeDays == deadAge, "dead age frozen");
        Reject(delegate { m.RecordNaturalDeath("parent", "corpse-grand", "witness"); }, "corpse exclusive");
        Reject(delegate { m.RecordNaturalDeath("parent", "child", "witness"); }, "pawn id is not corpse id");
        m.RecordNaturalDeath("parent", "corpse-parent", "witness");
        Check(m.GetPawn("child").MentorId == "", "death clears mentoring");
        Check(m.GetPawn("parent").Parent1Id == "grand" && m.GetPawn("child").Parent1Id == "parent", "lineage survives death");
        Reject(delegate { m.Teach("parent", "craft", 1); }, "dead cannot learn");
        Reject(delegate { m.Retire("parent"); }, "dead cannot retire");
        Reject(delegate { m.PairMentor("parent", "child"); }, "dead cannot mentor");
        string xml = GenerationalSuccessionXmlCodec.Serialize(m);
        string digest = GenerationalSuccessionXmlCodec.StateDigest(m);
        Check(digest.Length == 64 && xml.Contains(digest), "SHA-256 digest present");
        GenerationalSuccessionModel loaded = GenerationalSuccessionXmlCodec.Deserialize(xml);
        Check(GenerationalSuccessionXmlCodec.Serialize(loaded) == xml, "complete round trip");
        Check(loaded.GetPawn("child").Parent1Id == "parent" && loaded.GetPawn("parent").Dead, "lineage after reload");
        m.AdvanceDays(5); loaded.AdvanceDays(5);
        Check(GenerationalSuccessionXmlCodec.Serialize(m) == GenerationalSuccessionXmlCodec.Serialize(loaded), "deterministic continuation");
        Reject(delegate { GenerationalSuccessionXmlCodec.Deserialize(xml.Replace("corpse-grand", "corpse-fake")); }, "digest mismatch");
        Reject(delegate { GenerationalSuccessionXmlCodec.Deserialize(Rehash(xml.Replace("corpse-parent", "corpse-grand"))); }, "valid digest with duplicate corpse");
        Reject(delegate { GenerationalSuccessionXmlCodec.Deserialize(Rehash(xml.Replace("kind=\"retire\"", "kind=\"unknown\""))); }, "unknown event");
        Reject(delegate { GenerationalSuccessionXmlCodec.Deserialize(Rehash(xml.Replace("kind=\"age\" a=\"\"", "kind=\"age\" a=\"extra\""))); }, "unused event field");
        Reject(delegate { GenerationalSuccessionXmlCodec.Deserialize("<!DOCTYPE succession [<!ENTITY x 'x'>]>" + xml); }, "DTD prohibited");
        Reject(delegate { GenerationalSuccessionXmlCodec.Deserialize(xml.Replace("<events>", "<events extra=\"1\">")); }, "extra attribute");
        Reject(delegate { GenerationalSuccessionXmlCodec.Deserialize(xml.Replace("<events>", "<events>\n")); }, "whitespace rejected");
        Reject(delegate { GenerationalSuccessionXmlCodec.Deserialize(xml.Replace("<event ", "<event extra=\"1\" ")); }, "event extra attribute");
        Reject(delegate { GenerationalSuccessionXmlCodec.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "unknown version");
        string before = GenerationalSuccessionXmlCodec.Serialize(m);
        Reject(delegate { m.AdvanceDays(Int32.MaxValue); }, "age overflow");
        Check(before == GenerationalSuccessionXmlCodec.Serialize(m), "rejected action is atomic");
        timer.Stop();
        Console.WriteLine("Batch 80A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms");
        if (timer.ElapsedMilliseconds >= 400) throw new Exception("Test time exceeded 400 ms.");
    }
}
