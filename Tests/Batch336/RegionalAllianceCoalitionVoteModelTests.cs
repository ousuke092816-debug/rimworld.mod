using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class RegionalAllianceCoalitionVoteModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static RegionalAllianceCoalitionMember Member(string id, int vote, int cost, long basis) { return new RegionalAllianceCoalitionMember(id, vote, cost, basis); }
    static RegionalAllianceCoalitionVoteModel Model(IEnumerable<string> dlcs, int approval, int rate)
    {
        return new RegionalAllianceCoalitionVoteModel(new RegionalAllianceCoalitionMember[] { Member("b", 2, 1, 101), Member("a", 1, 1, 100) }, dlcs, approval, rate);
    }
    static string Redigest(string xml)
    {
        int begin = xml.IndexOf("<alliance", StringComparison.Ordinal);
        int end = xml.IndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(begin, end - begin);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder();
        foreach (byte v in hash) b.Append(v.ToString("x2"));
        return "<snapshot digest=\"" + b.ToString() + "\">" + payload + "</snapshot>";
    }
    static void RejectXml(string xml, string name) { Reject(delegate { RegionalAllianceCoalitionVoteModel.FromXml(xml); }, name); }
    public static int Main()
    {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(names[i]);
            RegionalAllianceCoalitionVoteModel m = Model(dlcs, 5000, 5000);
            Check(!m.IsApproved(new string[0]), "empty vote " + mask);
            Check(!m.IsApproved(new string[] { "a" }), "minority " + mask);
            Check(m.IsApproved(new string[] { "b" }), "majority " + mask);
            Check(m.IsApproved(new string[] { "a", "b" }), "unanimous " + mask);
            string xml = m.ToXml();
            RegionalAllianceCoalitionVoteModel restored = RegionalAllianceCoalitionVoteModel.FromXml(xml);
            Check(restored.ToXml() == xml && restored.Digest() == m.Digest(), "roundtrip " + mask);
            Check(restored.Members.Count == 2 && restored.Dlcs.Count == dlcs.Count && restored.Members[0].Id == "a" && restored.Members[1].VoteWeight == 2 && restored.Members[1].CostWeight == 1 && restored.Members[1].ExitBasis == 101 && restored.ApprovalBasisPoints == 5000 && restored.ExitPenaltyBasisPoints == 5000, "fields " + mask);
        }
        RegionalAllianceCoalitionVoteModel model = Model(names, 5000, 5000);
        Check(Model(names, 10000, 0).IsApproved(new string[] { "a", "b" }), "100 percent");
        Check(!Model(names, 10000, 0).IsApproved(new string[] { "b" }), "below 100 percent");
        Check(Model(names, 1, 10000).IsApproved(new string[] { "a" }), "minimum threshold");
        Check(model.CalculateExitPenalty("a") == 50 && model.CalculateExitPenalty("b") == 50, "penalty floor");
        Check(Model(names, 1, 0).CalculateExitPenalty("a") == 0 && Model(names, 1, 10000).CalculateExitPenalty("b") == 101, "penalty boundaries");
        IDictionary<string, long> zero = model.AllocateDeploymentCost(0), odd = model.AllocateDeploymentCost(3), max = model.AllocateDeploymentCost(1000000000);
        Check(zero["a"] == 0 && zero["b"] == 0, "zero allocation");
        Check(odd["a"] == 2 && odd["b"] == 1, "tie allocation");
        Check(max["a"] == 500000000 && max["b"] == 500000000, "max allocation");
        RegionalAllianceCoalitionVoteModel equal = new RegionalAllianceCoalitionVoteModel(new RegionalAllianceCoalitionMember[] { Member("a", 1, 1, 0), Member("b", 1, 2, 0) }, new string[0], 5000, 0);
        Check(equal.IsApproved(new string[] { "a" }), "inclusive threshold");
        Check(equal.AllocateDeploymentCost(2)["b"] == 1 && equal.AllocateDeploymentCost(2)["a"] == 1, "largest remainder");
        Check(Member("x", 1000000, 1000000, 1000000000).ExitBasis == 1000000000, "member maxima");
        Reject(delegate { Member(null, 1, 1, 0); }, "null id");
        Reject(delegate { Member(" x", 1, 1, 0); }, "trim id");
        Reject(delegate { Member("x", 0, 1, 0); }, "vote zero");
        Reject(delegate { Member("x", 1000001, 1, 0); }, "vote high");
        Reject(delegate { Member("x", 1, 0, 0); }, "cost zero");
        Reject(delegate { Member("x", 1, 1000001, 0); }, "cost high");
        Reject(delegate { Member("x", 1, 1, -1); }, "basis negative");
        Reject(delegate { Member("x", 1, 1, 1000000001); }, "basis high");
        Reject(delegate { Model(names, 0, 0); }, "approval low");
        Reject(delegate { Model(names, 10001, 0); }, "approval high");
        Reject(delegate { Model(names, 1, -1); }, "rate low");
        Reject(delegate { Model(names, 1, 10001); }, "rate high");
        Reject(delegate { Model(new string[] { "Anomaly" }, 1, 0); }, "unsupported DLC");
        Reject(delegate { Model(new string[] { "Royalty", "Royalty" }, 1, 0); }, "duplicate DLC");
        Reject(delegate { Model(null, 1, 0); }, "null DLCs");
        Reject(delegate { new RegionalAllianceCoalitionVoteModel(null, names, 1, 0); }, "null members");
        Reject(delegate { new RegionalAllianceCoalitionVoteModel(new RegionalAllianceCoalitionMember[] { Member("a", 1, 1, 0) }, names, 1, 0); }, "one member");
        Reject(delegate { new RegionalAllianceCoalitionVoteModel(new RegionalAllianceCoalitionMember[] { Member("a", 1, 1, 0), Member("a", 1, 1, 0) }, names, 1, 0); }, "duplicate member");
        Reject(delegate { model.IsApproved(null); }, "null votes");
        Reject(delegate { model.IsApproved(new string[] { "a", "a" }); }, "duplicate vote");
        Reject(delegate { model.IsApproved(new string[] { "unknown" }); }, "unknown vote");
        Reject(delegate { model.CalculateExitPenalty("unknown"); }, "unknown member");
        Reject(delegate { model.AllocateDeploymentCost(-1); }, "negative cost");
        Reject(delegate { model.AllocateDeploymentCost(1000000001); }, "excess cost");
        string valid = model.ToXml();
        RejectXml(valid.Replace("approval=\"5000\"", "approval=\"5001\""), "digest mismatch");
        string[] changes = { valid.Replace("approval=\"5000\"", "approval=\"0\""), valid.Replace("exitRate=\"5000\"", "exitRate=\"10001\""), valid.Replace("vote=\"1\"", "vote=\"0\""), valid.Replace("cost=\"1\"", "cost=\"0\""), valid.Replace("exitBasis=\"100\"", "exitBasis=\"-1\""), valid.Replace("name=\"Royalty\"", "name=\"Anomaly\""), valid.Replace("<member ", "<unknown "), valid.Replace("<alliance ", "<alliance extra=\"x\" "), valid.Replace("id=\"a\"", "id=\"b\""), valid.Replace("<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\">x</dlc>") };
        for (int i = 0; i < changes.Length; i++) { Check(changes[i] != valid, "mutation applied " + i); RejectXml(Redigest(changes[i]), "redigested mutation " + i); }
        RejectXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + valid, "DTD");
        RejectXml(valid.Replace("<snapshot ", "<snapshot extra=\"x\" "), "snapshot attribute");
        RejectXml(null, "null XML");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
