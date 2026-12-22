using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class MultiGenerationDynastySuccessionModelTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); failed++; Console.WriteLine("FAIL: " + name); }
        catch (Exception e) { if (e is OutOfMemoryException || e is StackOverflowException) throw; passed++; }
    }
    private static string Signed(string payload)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder s = new StringBuilder();
            foreach (byte b in hash) s.Append(b.ToString("x2"));
            return "<snapshot digest=\"" + s + "\">" + payload + "</snapshot>";
        }
    }
    private static void Main()
    {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        MultiGenerationDynastySuccessionModel start = new MultiGenerationDynastySuccessionModel("Founder", dlcs);
        Check(start.Founder == "Founder", "founder");
        Check(start.CurrentLeader == "Founder", "initial leader");
        Check(start.DesignatedSuccessor == null, "initial successor");
        Check(start.InheritedMentorshipBonus == 0, "initial bonus");
        Check(start.Generations.Count == 0, "initial generations");
        Check(start.Dlcs.Count == 4, "dlc count");
        Check(start.Dlcs[0] == "Biotech" && start.Dlcs[1] == "Ideology" && start.Dlcs[2] == "Odyssey" && start.Dlcs[3] == "Royalty", "dlc order");
        dlcs[0] = "changed";
        Check(start.Dlcs[3] == "Royalty", "defensive dlc copy");
        Reject(delegate { start.Dlcs.Add("Royalty"); }, "dlcs readonly");
        Reject(delegate { start.Generations.Clear(); }, "generations readonly");
        MultiGenerationDynastySuccessionModel designated = start.Designate("Heir & One");
        Check(start.DesignatedSuccessor == null, "designation immutable");
        Check(designated.DesignatedSuccessor == "Heir & One", "designation");
        Check(designated.Designate("Other").DesignatedSuccessor == "Other", "redesignate");
        MultiGenerationDynastySuccessionModel first = designated.Retire(0, "Memory <one>");
        Check(first.CurrentLeader == "Heir & One", "first leader");
        Check(first.DesignatedSuccessor == null, "designation cleared");
        Check(first.Generations.Count == 1 && designated.Generations.Count == 0, "retire immutable");
        Check(first.Generations[0].Leader == "Founder", "generation leader");
        Check(first.Generations[0].Successor == "Heir & One", "generation successor");
        Check(first.Generations[0].Mentorship == 0 && first.InheritedMentorshipBonus == 0, "minimum mentorship");
        Check(first.Generations[0].Inscription == "Memory <one>", "inscription");
        MultiGenerationDynastySuccessionModel second = first.Designate("Third").Retire(100, "Memory two").Designate("Fourth");
        Check(second.CurrentLeader == "Third", "second leader");
        Check(second.InheritedMentorshipBonus == 100, "maximum mentorship");
        Check(second.Generations.Count == 2, "two generations");
        Check(second.Generations[1].Leader == "Heir & One" && second.Generations[1].Successor == "Third", "generation chain");
        Check(second.DesignatedSuccessor == "Fourth", "pending successor");
        foreach (MultiGenerationDynastySuccessionModel original in new MultiGenerationDynastySuccessionModel[] { start, designated, first, second, new MultiGenerationDynastySuccessionModel("Solo", new string[0]) })
        {
            string xml = original.ToXml();
            MultiGenerationDynastySuccessionModel copy = MultiGenerationDynastySuccessionModel.FromXml(xml);
            Check(copy.ToXml() == xml, "xml exact round trip");
            Check(copy.Digest == original.Digest, "digest round trip");
            Check(copy.Founder == original.Founder && copy.CurrentLeader == original.CurrentLeader && copy.DesignatedSuccessor == original.DesignatedSuccessor && copy.InheritedMentorshipBonus == original.InheritedMentorshipBonus, "state round trip");
            Check(copy.Dlcs.Count == original.Dlcs.Count && copy.Generations.Count == original.Generations.Count, "collection counts round trip");
            for (int i = 0; i < original.Dlcs.Count; i++) Check(copy.Dlcs[i] == original.Dlcs[i], "dlc round trip");
            for (int i = 0; i < original.Generations.Count; i++)
            {
                DynastyGeneration a = original.Generations[i], b = copy.Generations[i];
                Check(a.Leader == b.Leader && a.Successor == b.Successor && a.Mentorship == b.Mentorship && a.Inscription == b.Inscription, "all generation fields round trip");
            }
        }
        Reject(delegate { new MultiGenerationDynastySuccessionModel(null, new string[0]); }, "null founder");
        Reject(delegate { new MultiGenerationDynastySuccessionModel("", new string[0]); }, "empty founder");
        Reject(delegate { new MultiGenerationDynastySuccessionModel(" Founder", new string[0]); }, "untrimmed founder");
        Reject(delegate { new MultiGenerationDynastySuccessionModel("bad\u0001", new string[0]); }, "invalid xml chars");
        Reject(delegate { new MultiGenerationDynastySuccessionModel("Founder", null); }, "null dlcs");
        Reject(delegate { new MultiGenerationDynastySuccessionModel("Founder", new string[] { null }); }, "null dlc");
        Reject(delegate { new MultiGenerationDynastySuccessionModel("Founder", new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { new MultiGenerationDynastySuccessionModel("Founder", new string[] { "Anomaly" }); }, "excluded dlc");
        Reject(delegate { new MultiGenerationDynastySuccessionModel("Founder", new string[] { "royalty" }); }, "unsupported case");
        Reject(delegate { start.Designate(null); }, "null successor");
        Reject(delegate { start.Designate(""); }, "empty successor");
        Reject(delegate { start.Designate("Founder"); }, "self successor");
        Reject(delegate { first.Designate("Founder"); }, "past leader");
        Reject(delegate { first.Designate("Heir & One"); }, "current leader");
        Reject(delegate { start.Retire(1, "text"); }, "retire undesignated");
        Reject(delegate { designated.Retire(-1, "text"); }, "mentorship below min");
        Reject(delegate { designated.Retire(101, "text"); }, "mentorship above max");
        Reject(delegate { designated.Retire(1, null); }, "null inscription");
        Reject(delegate { designated.Retire(1, " "); }, "blank inscription");
        Reject(delegate { new DynastyGeneration("A", "A", 0, "x"); }, "generation self");
        Reject(delegate { MultiGenerationDynastySuccessionModel.FromXml(null); }, "null xml");
        Reject(delegate { MultiGenerationDynastySuccessionModel.FromXml(second.ToXml().Replace("Third", "Thief")); }, "tampered payload");
        Reject(delegate { MultiGenerationDynastySuccessionModel.FromXml(second.ToXml().Replace(second.Digest, new string('0', 64))); }, "tampered digest");
        string[] invalid = {
            "<dynasty version=\"1\" founder=\"A\"><dlc name=\"Anomaly\" /></dynasty>",
            "<dynasty version=\"1\" founder=\"A\"><generation leader=\"X\" successor=\"B\" mentorship=\"1\" inscription=\"x\" /></dynasty>",
            "<dynasty version=\"1\" founder=\"A\"><generation leader=\"A\" successor=\"B\" mentorship=\"1\" inscription=\"x\" /><generation leader=\"B\" successor=\"A\" mentorship=\"1\" inscription=\"x\" /></dynasty>",
            "<dynasty version=\"1\" founder=\"A\" designated=\"A\" />",
            "<dynasty version=\"1\" founder=\"A\"><generation leader=\"A\" successor=\"B\" mentorship=\"101\" inscription=\"x\" /></dynasty>",
            "<dynasty version=\"1\" founder=\"A\"><dlc name=\"Royalty\" /><dlc name=\"Royalty\" /></dynasty>"
        };
        foreach (string payload in invalid) Reject(delegate { MultiGenerationDynastySuccessionModel.FromXml(Signed(payload)); }, "recomputed digest invalid content");
        Reject(delegate { MultiGenerationDynastySuccessionModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'A'>]>" + start.ToXml()); }, "DTD injection");
        Reject(delegate { MultiGenerationDynastySuccessionModel.FromXml("<!DOCTYPE snapshot SYSTEM 'file:///nonexistent'><snapshot digest=\"x\" />"); }, "external DTD");
        Reject(delegate { MultiGenerationDynastySuccessionModel.FromXml(start.ToXml().Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { MultiGenerationDynastySuccessionModel.FromXml(start.ToXml().Replace("<dynasty", "<dynasty extra=\"x\"")); }, "unexpected attribute");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        if (failed != 0) Environment.Exit(1);
    }
}
