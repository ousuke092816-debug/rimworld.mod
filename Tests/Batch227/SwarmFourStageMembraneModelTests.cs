using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class SwarmFourStageMembraneModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (InvalidDataException) { Check(true, name); }
        catch (XmlException) { Check(true, name); }
    }

    private static string[] Subset(string[] catalog, int mask)
    {
        List<string> result = new List<string>();
        for (int i = catalog.Length - 1; i >= 0; i--)
            if ((mask & (1 << i)) != 0) result.Add(catalog[i]);
        return result.ToArray();
    }

    private static SwarmFourStageMembraneModel Model(int threat, int membrane, int research)
    {
        return new SwarmFourStageMembraneModel(threat, membrane, research, new string[0], new string[0]);
    }

    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        using (StringReader input = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
        return doc;
    }

    private static string Resign(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        root.RemoveAttribute("sha256");
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(doc.OuterXml));
        StringBuilder digest = new StringBuilder();
        foreach (byte b in hash) digest.Append(b.ToString("x2"));
        root.SetAttribute("sha256", digest.ToString());
        return doc.OuterXml;
    }

    private static void Mutated(string xml, string name, Action<XmlDocument> mutate)
    {
        XmlDocument doc = Parse(xml);
        mutate(doc);
        string signed = Resign(doc);
        Reject(delegate { SwarmFourStageMembraneModel.FromXml(signed); }, name);
    }

    public static int Main()
    {
        for (int threat = 0; threat <= 1000; threat++)
        {
            SwarmFourStageMembraneModel m = Model(threat, 50, 50);
            int expected = threat < 250 ? 1 : threat < 500 ? 2 : threat < 750 ? 3 : 4;
            Check(m.Stage == expected, "stage " + threat);
        }
        int[] thresholds = { 25, 50, 75, 100 };
        for (int research = 0; research <= 100; research++)
        {
            SwarmFourStageMembraneModel m = Model(0, 0, research);
            Check(m.UnlockedEncyclopediaTiers == research / 25, "tier count " + research);
            foreach (int threshold in thresholds)
                Check(m.IsEncyclopediaTierUnlocked(threshold) == (research >= threshold), "tier threshold " + research + "/" + threshold);
        }
        for (int mask = 0; mask < 64; mask++)
        {
            for (int dlcMask = 0; dlcMask < 16; dlcMask++)
            {
                string[] pacts = Subset(Nations, mask);
                string[] dlcs = Subset(Dlcs, dlcMask);
                SwarmFourStageMembraneModel m = new SwarmFourStageMembraneModel(750, 100, 75, pacts, dlcs);
                Check(m.PactBonusPoints == pacts.Length * 20 && m.PlannedJointDefenseSuppression == 140 + pacts.Length * 20, "pact bonus");
                int n = 0;
                for (int i = 0; i < Nations.Length; i++) if ((mask & (1 << i)) != 0) Check(m.PactNations[n++] == Nations[i], "nation ordering");
                n = 0;
                for (int i = 0; i < Dlcs.Length; i++) if ((dlcMask & (1 << i)) != 0) Check(m.EnabledDlcs[n++] == Dlcs[i], "dlc ordering");
                string xml = m.ToXml();
                SwarmFourStageMembraneModel round = SwarmFourStageMembraneModel.FromXml(xml);
                Check(round.ToXml() == xml && round.IntegrityDigest == m.IntegrityDigest && round.ThreatPoints == 750 && round.MembranePercent == 100 && round.ResearchPercent == 75, "complete XML round trip");
                SwarmFourStageMembraneModel defense = m.ExecuteJointDefense();
                Check(defense.ThreatPoints == 750 - (140 + pacts.Length * 20) && defense.MembranePercent == 85 && defense.ResearchPercent == 75 && defense.PactNations.Count == pacts.Length && defense.EnabledDlcs.Count == dlcs.Length, "joint defense");
            }
        }
        SwarmFourStageMembraneModel original = new SwarmFourStageMembraneModel(100, 10, 25, new string[] { "Forge" }, new string[] { "Royalty" });
        SwarmFourStageMembraneModel zero = original.ExecuteJointDefense();
        Check(zero.ThreatPoints == 0 && zero.MembranePercent == 0 && original.ThreatPoints == 100 && original.MembranePercent == 10, "defense clamp and immutability");
        for (int count = 0; count <= Nations.Length; count++)
        {
            string[] selected = new string[count];
            Array.Copy(Nations, selected, count);
            int suppression = 140 + 20 * count;
            for (int delta = -1; delta <= 1; delta++)
            {
                SwarmFourStageMembraneModel boundary = new SwarmFourStageMembraneModel(suppression + delta, 15 + delta, 100, selected, Dlcs).ExecuteJointDefense();
                Check(boundary.ThreatPoints == Math.Max(0, delta) && boundary.MembranePercent == Math.Max(0, delta), "defense boundaries " + count + "/" + delta);
            }
        }
        SwarmFourStageMembraneModel changed = original.WithProgress(1000, 100, 100).WithPacts(new string[] { "Skymark" });
        Check(changed.Stage == 4 && changed.PactNations[0] == "Skymark" && changed.EnabledDlcs[0] == "Royalty" && original.PactNations[0] == "Forge", "updates preserve original and DLC");
        Check(Model(0, 0, 0).ToXml() == SwarmFourStageMembraneModel.FromXml(Model(0, 0, 0).ToXml()).ToXml(), "empty round trip");
        Check(Model(1000, 100, 100).ToXml() == SwarmFourStageMembraneModel.FromXml(Model(1000, 100, 100).ToXml()).ToXml(), "maximum round trip");
        Reject(delegate { Model(-1, 0, 0); }, "negative threat");
        Reject(delegate { Model(1001, 0, 0); }, "high threat");
        Reject(delegate { Model(0, -1, 0); }, "negative membrane");
        Reject(delegate { Model(0, 101, 0); }, "high membrane");
        Reject(delegate { Model(0, 0, -1); }, "negative research");
        Reject(delegate { Model(0, 0, 101); }, "high research");
        Reject(delegate { original.WithProgress(0, 101, 0); }, "invalid update");
        Reject(delegate { original.WithPacts(null); }, "null pacts update");
        Reject(delegate { new SwarmFourStageMembraneModel(0, 0, 0, null, Dlcs); }, "null pacts");
        Reject(delegate { new SwarmFourStageMembraneModel(0, 0, 0, Nations, null); }, "null DLCs");
        Reject(delegate { original.WithPacts(new string[] { "Forge", "Forge" }); }, "duplicate nation");
        Reject(delegate { original.WithPacts(new string[] { "forge" }); }, "nation case");
        Reject(delegate { original.WithPacts(new string[] { null }); }, "null nation");
        Reject(delegate { original.WithPacts(new string[] { " " }); }, "blank nation");
        Reject(delegate { new SwarmFourStageMembraneModel(0, 0, 0, Nations, new string[] { "Anomaly" }); }, "Anomaly forbidden");
        Reject(delegate { new SwarmFourStageMembraneModel(0, 0, 0, Nations, new string[] { "Biotech", "Biotech" }); }, "duplicate DLC");
        Reject(delegate { new SwarmFourStageMembraneModel(0, 0, 0, Nations, new string[] { "royalty" }); }, "DLC case");
        foreach (int invalid in new int[] { -1, 0, 24, 26, 101 }) Reject(delegate { original.IsEncyclopediaTierUnlocked(invalid); }, "invalid tier " + invalid);
        Reject(delegate { SwarmFourStageMembraneModel.FromXml(null); }, "null XML");
        Reject(delegate { SwarmFourStageMembraneModel.FromXml(""); }, "empty XML");
        Reject(delegate { SwarmFourStageMembraneModel.FromXml(new string('x', 16385)); }, "oversize XML");
        string valid = new SwarmFourStageMembraneModel(500, 50, 75, new string[] { "Forge" }, new string[] { "Biotech" }).ToXml();
        Check(SwarmFourStageMembraneModel.FromXml(valid).ToXml() == valid, "mutation baseline");
        Check(Resign(Parse(valid)) == valid, "independent SHA-256 baseline");
        Mutated(valid, "version", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); });
        Mutated(valid, "extra root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); });
        Mutated(valid, "missing root attribute", delegate(XmlDocument d) { d.DocumentElement.RemoveAttribute("research"); });
        Mutated(valid, "threat leading zero", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("threat", "0500"); });
        Mutated(valid, "threat above maximum", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("threat", "1001"); });
        Mutated(valid, "negative membrane", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("membrane", "-1"); });
        Mutated(valid, "research above maximum", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("research", "101"); });
        Mutated(valid, "unknown nation", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.SelectSingleNode("Pact")).SetAttribute("nation", "Unknown"); });
        Mutated(valid, "Anomaly XML", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.SelectSingleNode("Dlc")).SetAttribute("name", "Anomaly"); });
        Mutated(valid, "duplicate pact", delegate(XmlDocument d) { XmlNode p = d.DocumentElement.SelectSingleNode("Pact"); d.DocumentElement.AppendChild(p.CloneNode(true)); });
        Mutated(valid, "duplicate DLC", delegate(XmlDocument d) { XmlNode p = d.DocumentElement.SelectSingleNode("Dlc"); d.DocumentElement.AppendChild(p.CloneNode(true)); });
        Mutated(valid, "extra child attribute", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.SelectSingleNode("Pact")).SetAttribute("extra", "x"); });
        Mutated(valid, "child text", delegate(XmlDocument d) { d.DocumentElement.SelectSingleNode("Pact").InnerText = "x"; });
        Mutated(valid, "unknown element", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("Unknown")); });
        Mutated(valid, "comment", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateComment("x")); });
        Reject(delegate { SwarmFourStageMembraneModel.FromXml(valid.Replace("threat=\"500\"", "threat=\"501\"")); }, "digest mismatch");
        Reject(delegate { SwarmFourStageMembraneModel.FromXml("<!DOCTYPE SwarmFourStageMembrane [<!ENTITY x 'test'>]>" + valid); }, "DTD injection");
        Reject(delegate { SwarmFourStageMembraneModel.FromXml("<!DOCTYPE SwarmFourStageMembrane SYSTEM 'file:///C:/secret'>" + valid); }, "external DTD injection");
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
