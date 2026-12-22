using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class MasterApprenticeSkillTransferModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static MasterApprenticeSkillTransferModel Empty() { return new MasterApprenticeSkillTransferModel(new string[0], new MasterApprenticePair[0]); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</Envelope>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        StringBuilder digest = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) digest.Append(b.ToString("x2"));
        return "<Envelope digest=\"" + digest + "\">" + payload + "</Envelope>";
    }
    public static int Main()
    {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(names[i]);
            MasterApprenticeSkillTransferModel m = new MasterApprenticeSkillTransferModel(dlcs, new MasterApprenticePair[0]);
            Check(m.Dlcs.Count == dlcs.Count, "DLC count " + mask);
            Check(MasterApprenticeSkillTransferModel.Deserialize(m.Serialize()).Serialize() == m.Serialize(), "DLC XML " + mask);
        }
        MasterApprenticeSkillTransferModel original = Empty();
        MasterApprenticeSkillTransferModel registered = original.Register("master", "student", "Crafting", 42);
        Check(original.Pairs.Count == 0 && registered.Pairs.Count == 1, "register immutable");
        int xp;
        MasterApprenticeSkillTransferModel partial = registered.Train("master", "student", 99, out xp);
        Check(xp == 0 && partial.Pairs[0].Progress == 99 && !partial.Pairs[0].Awarded, "partial");
        Check(registered.Pairs[0].Progress == 0, "train immutable");
        MasterApprenticeSkillTransferModel done = partial.Train("master", "student", 1, out xp);
        Check(xp == 42 && done.Pairs[0].Progress == 100 && done.Pairs[0].Awarded, "completion");
        done = done.Train("master", "student", 100, out xp);
        Check(xp == 0 && done.Pairs[0].Progress == 100, "award once and cap");
        MasterApprenticeSkillTransferModel ready = new MasterApprenticeSkillTransferModel(names, new MasterApprenticePair[] { new MasterApprenticePair("m", "a", "s", 100, 0, false) });
        ready = ready.Train("m", "a", 0, out xp);
        Check(xp == 0 && ready.Pairs[0].Awarded, "zero award at completion");
        MasterApprenticeSkillTransferModel capped = new MasterApprenticeSkillTransferModel(names, new MasterApprenticePair[] { new MasterApprenticePair("m", "a", "s", 99, Int32.MaxValue, false) });
        capped = capped.Train("m", "a", 100, out xp);
        Check(xp == Int32.MaxValue && capped.Pairs[0].Progress == 100, "cap and max award");
        string xml = new MasterApprenticeSkillTransferModel(names, new MasterApprenticePair[] { new MasterApprenticePair("z&", "a\"", "s<", 50, 42, false), new MasterApprenticePair("a", "b", "s", 100, 7, true) }).Serialize();
        MasterApprenticeSkillTransferModel round = MasterApprenticeSkillTransferModel.Deserialize(xml);
        Check(round.Serialize() == xml && round.Digest() == MasterApprenticeSkillTransferModel.Deserialize(xml).Digest(), "complete XML round trip");
        Check(round.Pairs.Count == 2 && round.Pairs[0].MasterId == "a" && round.Pairs[1].MasterId == "z&" && round.Pairs[1].ApprenticeId == "a\"" && round.Pairs[1].SkillId == "s<" && round.Pairs[1].Progress == 50 && round.Pairs[1].AwardExperience == 42 && !round.Pairs[1].Awarded, "round trip fields and ordering");
        Reject(delegate { new MasterApprenticeSkillTransferModel(new string[] { "Anomaly" }, new MasterApprenticePair[0]); }, "Anomaly");
        Reject(delegate { new MasterApprenticeSkillTransferModel(new string[] { "Royalty", "Royalty" }, new MasterApprenticePair[0]); }, "duplicate DLC");
        Reject(delegate { new MasterApprenticeSkillTransferModel(null, new MasterApprenticePair[0]); }, "null DLCs");
        Reject(delegate { new MasterApprenticeSkillTransferModel(names, null); }, "null pairs");
        Reject(delegate { new MasterApprenticeSkillTransferModel(names, new MasterApprenticePair[] { null }); }, "null pair");
        Reject(delegate { new MasterApprenticePair(null, "a", "s", 0, 1, false); }, "null id");
        Reject(delegate { new MasterApprenticePair(" ", "a", "s", 0, 1, false); }, "blank id");
        Reject(delegate { new MasterApprenticePair("m ", "a", "s", 0, 1, false); }, "untrimmed id");
        Reject(delegate { new MasterApprenticePair("m", "m", "s", 0, 1, false); }, "same pawn");
        Reject(delegate { new MasterApprenticePair("m", "a", "s", -1, 1, false); }, "negative progress");
        Reject(delegate { new MasterApprenticePair("m", "a", "s", 101, 1, false); }, "over progress");
        Reject(delegate { new MasterApprenticePair("m", "a", "s", 0, -1, false); }, "negative award");
        Reject(delegate { new MasterApprenticePair("m", "a", "s", 99, 1, true); }, "premature award");
        Reject(delegate { registered.Register("master", "student", "other", 0); }, "duplicate pair");
        Reject(delegate { int x; registered.Train("missing", "student", 0, out x); }, "missing pair");
        Reject(delegate { int x; registered.Train("master", "student", -1, out x); }, "negative increment");
        Reject(delegate { int x; registered.Train("master", "student", 101, out x); }, "large increment");
        Reject(delegate { MasterApprenticeSkillTransferModel.Deserialize(null); }, "null XML");
        Reject(delegate { MasterApprenticeSkillTransferModel.Deserialize("<!DOCTYPE Envelope [<!ENTITY x 'bad'>]>" + xml); }, "DTD");
        Reject(delegate { MasterApprenticeSkillTransferModel.Deserialize(xml.Replace("experience=\"42\"", "experience=\"43\"")); }, "digest mismatch");
        string[] mutations = { xml.Replace("<SkillTransfer version=\"1\"", "<SkillTransfer extra=\"x\" version=\"1\""), xml.Replace("<Pairs>", "<Pairs extra=\"x\">"), xml.Replace("<Pairs>", "<Pairs><Unexpected />"), xml.Replace("<Dlc name=\"Biotech\"", "<Dlc extra=\"x\" name=\"Biotech\""), xml.Replace("skill=\"s&lt;\"", "skill=\"s&lt;\" extra=\"x\""), xml.Replace("name=\"Biotech\"", "name=\"Anomaly\""), xml.Replace("progress=\"50\"", "progress=\"101\""), xml.Replace("awarded=\"false\"", "awarded=\"true\""), xml.Replace("<Pairs>", "<Pairs><Pair />"), xml.Replace("version=\"1\"", "version=\"2\"") };
        for (int i = 0; i < mutations.Length; i++) { string changed = Rehash(mutations[i]); Reject(delegate { MasterApprenticeSkillTransferModel.Deserialize(changed); }, "rehashed mutation " + i); }
        Console.WriteLine("Passed: " + passed + ", failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
