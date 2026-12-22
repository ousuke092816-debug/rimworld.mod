using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class SixNationGrandCouncilVotingSimulationModelTests
{
    private static int assertions;
    private static int failures;
    private static readonly string[] Nations = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
    private static readonly string[] Decrees = { "trade_charter", "swarm_containment", "heritage_charter", "frontier_relief" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool condition, string label)
    {
        assertions++;
        if (!condition) { failures++; Console.WriteLine("FAIL: " + label); }
    }

    private static void Reject<T>(Action action, string label) where T : Exception
    {
        assertions++;
        try { action(); failures++; Console.WriteLine("FAIL: " + label + " (accepted)"); }
        catch (T) { }
        catch (Exception e) { failures++; Console.WriteLine("FAIL: " + label + " (" + e.GetType().Name + ")"); }
    }

    private static List<GrandCouncilMember> Votes(int mask, int noScore)
    {
        List<GrandCouncilMember> result = new List<GrandCouncilMember>();
        for (int i = 5; i >= 0; i--) result.Add(new GrandCouncilMember(Nations[i], (mask & (1 << i)) != 0 ? 0 : noScore, 0, 0));
        return result;
    }

    private static string Rehash(string xml)
    {
        int begin = xml.IndexOf("<council", StringComparison.Ordinal);
        int end = xml.IndexOf("</council>", StringComparison.Ordinal) + "</council>".Length;
        string payload = xml.Substring(begin, end - begin);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2"));
        return "<snapshot digest=\"" + hash.ToString() + "\">" + payload + "</snapshot>";
    }

    private static void Main()
    {
        Check(SixNationGrandCouncilVotingSimulationModel.SchemaVersion == 9, "schema version");
        for (int mask = 0; mask < 64; mask++)
        {
            int count = 0;
            for (int i = 0; i < 6; i++) if ((mask & (1 << i)) != 0) count++;
            foreach (string decree in Decrees)
            {
                for (int dlcMask = 0; dlcMask < 16; dlcMask++)
                {
                    List<string> enabled = new List<string>();
                    for (int i = 3; i >= 0; i--) if ((dlcMask & (1 << i)) != 0) enabled.Add(Dlcs[i]);
                    SixNationGrandCouncilVotingSimulationModel model = new SixNationGrandCouncilVotingSimulationModel(decree, Votes(mask, -21), enabled);
                    Check(model.YesCount == count && model.Passed == (count >= 4), "vote outcome");
                    Check(model.CompromiseProposed == (count < 4) && model.CompromiseYesCount == (count < 4 ? count : 0) && !model.CompromisePassed, "compromise outcome");
                    string xml = model.ToXml();
                    SixNationGrandCouncilVotingSimulationModel copy = SixNationGrandCouncilVotingSimulationModel.FromXml(xml);
                    Check(copy.ToXml() == xml && copy.Digest == model.Digest && copy.Decree == decree, "XML exact round trip");
                    Check(copy.Members.Count == 6 && copy.Dlcs.Count == enabled.Count, "round trip counts");
                    for (int i = 0; i < 6; i++) Check(copy.Members[i].Nation == Nations[i] && copy.Members[i].Goodwill == ((mask & (1 << i)) != 0 ? 0 : -21) && copy.Members[i].Treaties == 0 && copy.Members[i].Preference == 0, "member fields and order");
                    int index = 0;
                    for (int i = 0; i < 4; i++) if ((dlcMask & (1 << i)) != 0) Check(copy.Dlcs[index++] == Dlcs[i], "DLC order");
                }
            }
        }
        SixNationGrandCouncilVotingSimulationModel compromise = new SixNationGrandCouncilVotingSimulationModel(Decrees[0], Votes(0, -20), new string[0]);
        Check(compromise.CompromiseYesCount == 6 && compromise.CompromisePassed, "compromise threshold inclusive");
        compromise = new SixNationGrandCouncilVotingSimulationModel(Decrees[0], Votes(7, -20), new string[0]);
        Check(compromise.YesCount == 3 && compromise.CompromiseYesCount == 6 && compromise.CompromisePassed, "three votes and compromise");
        GrandCouncilMember low = new GrandCouncilMember(Nations[0], -100, 0, -100);
        GrandCouncilMember high = new GrandCouncilMember(Nations[0], 100, 3, 100);
        Check(low.Score == -200 && !low.Supports && high.Score == 260 && high.Supports, "score extremes");
        Check(new GrandCouncilMember(Nations[0], -20, 1, 0).Supports, "zero supports");
        Check(!new GrandCouncilMember(Nations[0], -21, 1, 0).Supports, "negative rejects");
        Reject<ArgumentNullException>(delegate { new GrandCouncilMember(null, 0, 0, 0); }, "null nation");
        Reject<ArgumentException>(delegate { new GrandCouncilMember("unknown", 0, 0, 0); }, "unknown nation");
        Reject<ArgumentException>(delegate { new GrandCouncilMember("Starmound", 0, 0, 0); }, "nation case");
        Reject<ArgumentOutOfRangeException>(delegate { new GrandCouncilMember(Nations[0], -101, 0, 0); }, "goodwill below");
        Reject<ArgumentOutOfRangeException>(delegate { new GrandCouncilMember(Nations[0], 101, 0, 0); }, "goodwill above");
        Reject<ArgumentOutOfRangeException>(delegate { new GrandCouncilMember(Nations[0], 0, -1, 0); }, "treaties below");
        Reject<ArgumentOutOfRangeException>(delegate { new GrandCouncilMember(Nations[0], 0, 4, 0); }, "treaties above");
        Reject<ArgumentOutOfRangeException>(delegate { new GrandCouncilMember(Nations[0], 0, 0, -101); }, "preference below");
        Reject<ArgumentOutOfRangeException>(delegate { new GrandCouncilMember(Nations[0], 0, 0, 101); }, "preference above");
        Reject<ArgumentNullException>(delegate { new SixNationGrandCouncilVotingSimulationModel(null, Votes(0, -1), new string[0]); }, "null decree");
        Reject<ArgumentException>(delegate { new SixNationGrandCouncilVotingSimulationModel("unknown", Votes(0, -1), new string[0]); }, "unknown decree");
        Reject<ArgumentNullException>(delegate { new SixNationGrandCouncilVotingSimulationModel(Decrees[0], null, new string[0]); }, "null votes");
        Reject<ArgumentNullException>(delegate { new SixNationGrandCouncilVotingSimulationModel(Decrees[0], Votes(0, -1), null); }, "null DLC collection");
        Reject<ArgumentException>(delegate { new SixNationGrandCouncilVotingSimulationModel(Decrees[0], new GrandCouncilMember[0], new string[0]); }, "missing members");
        List<GrandCouncilMember> duplicate = Votes(0, -1); duplicate[0] = duplicate[1];
        Reject<ArgumentException>(delegate { new SixNationGrandCouncilVotingSimulationModel(Decrees[0], duplicate, new string[0]); }, "duplicate member");
        List<GrandCouncilMember> missing = Votes(0, -1); missing[0] = null;
        Reject<ArgumentException>(delegate { new SixNationGrandCouncilVotingSimulationModel(Decrees[0], missing, new string[0]); }, "null member");
        Reject<ArgumentException>(delegate { new SixNationGrandCouncilVotingSimulationModel(Decrees[0], Votes(0, -1), new string[] { "Anomaly" }); }, "excluded DLC");
        Reject<ArgumentException>(delegate { new SixNationGrandCouncilVotingSimulationModel(Decrees[0], Votes(0, -1), new string[] { "royalty" }); }, "DLC case");
        Reject<ArgumentException>(delegate { new SixNationGrandCouncilVotingSimulationModel(Decrees[0], Votes(0, -1), new string[] { null }); }, "null DLC");
        Reject<ArgumentException>(delegate { new SixNationGrandCouncilVotingSimulationModel(Decrees[0], Votes(0, -1), new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject<NotSupportedException>(delegate { compromise.Members.Add(low); }, "members read only");
        Reject<NotSupportedException>(delegate { compromise.Dlcs.Add("Royalty"); }, "DLCs read only");
        string original = new SixNationGrandCouncilVotingSimulationModel(Decrees[0], Votes(0, -21), new string[] { "Royalty" }).ToXml();
        Reject<ArgumentNullException>(delegate { SixNationGrandCouncilVotingSimulationModel.FromXml(null); }, "null XML");
        Reject<FormatException>(delegate { SixNationGrandCouncilVotingSimulationModel.FromXml(original.Replace("goodwill=\"-21\"", "goodwill=\"-20\"")); }, "modified payload digest");
        Reject<FormatException>(delegate { SixNationGrandCouncilVotingSimulationModel.FromXml(original.Replace("digest=\"", "digest=\"0")); }, "modified digest");
        Reject<ArgumentException>(delegate { SixNationGrandCouncilVotingSimulationModel.FromXml(Rehash(original.Replace("Royalty", "Anomaly"))); }, "rehashed excluded DLC");
        Reject<ArgumentOutOfRangeException>(delegate { SixNationGrandCouncilVotingSimulationModel.FromXml(Rehash(original.Replace("goodwill=\"-21\"", "goodwill=\"-101\""))); }, "rehashed invalid score");
        Reject<FormatException>(delegate { SixNationGrandCouncilVotingSimulationModel.FromXml(Rehash(original.Replace("goodwill=\"-21\"", "goodwill=\"-021\""))); }, "rehashed noncanonical integer");
        Reject<FormatException>(delegate { SixNationGrandCouncilVotingSimulationModel.FromXml(Rehash(original.Replace("schema=\"9\"", "schema=\"8\""))); }, "rehashed schema");
        Reject<FormatException>(delegate { SixNationGrandCouncilVotingSimulationModel.FromXml(Rehash(original.Replace("<council ", "<council extra=\"x\" "))); }, "rehashed extra attribute");
        Reject<System.Xml.XmlException>(delegate { SixNationGrandCouncilVotingSimulationModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'injected'>]>" + original); }, "DTD injection");
        Console.WriteLine("Assertions: " + assertions + ", failed: " + failures);
        if (failures != 0) Environment.Exit(1);
    }
}
