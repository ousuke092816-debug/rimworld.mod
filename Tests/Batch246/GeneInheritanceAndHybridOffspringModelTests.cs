using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class GeneInheritanceAndHybridOffspringModelTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
        catch (OverflowException) { Check(true, name); }
    }

    private static HybridGene G(string id, int metabolism, params string[] tags)
    { return new HybridGene(id, metabolism, tags); }

    private static HybridParent P(string culture, int points, params string[] ids)
    { return new HybridParent(culture, points, ids); }

    private static HybridOffspringSnapshot Snapshot(string[] dlc, HybridGene[] genes, HybridParent a, HybridParent b, int min, int max)
    { return new HybridOffspringSnapshot(dlc, genes, a, b, min, max); }

    private static HybridOffspringSnapshot Sample()
    {
        return Snapshot(new string[] { "Royalty", "Biotech", "Odyssey", "Ideology" },
            new HybridGene[] { G("B", -2, "t2"), G("A", 3, "t1") },
            P("Starmound", 5000, "A"), P("Irontree", 2500, "B"), -2, 0);
    }

    private static HybridOffspringOutcome Outcome(HybridOffspringDistribution d, string ids)
    {
        foreach (HybridOffspringOutcome o in d.Outcomes)
            if (String.Join(",", new List<string>(o.GeneIds).ToArray()) == ids) return o;
        return null;
    }

    private static void CheckOutcome(HybridOffspringDistribution d, string ids, decimal probability, int metabolism, bool balanced)
    {
        HybridOffspringOutcome o = Outcome(d, ids);
        Check(o != null, "outcome exists " + ids);
        if (o == null) return;
        Check(o.Probability == probability, "probability " + ids);
        Check(o.Metabolism == metabolism, "metabolism " + ids);
        Check(o.IsMetabolismBalanced == balanced, "balance " + ids);
    }

    private static string Redigest(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</hybridSnapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        using (SHA256 sha = SHA256.Create())
        {
            string digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
            return "<hybridSnapshot sha256=\"" + digest + "\">" + payload + "</hybridSnapshot>";
        }
    }

    private static void RejectXml(string xml, string name)
    { Reject(delegate { HybridOffspringXml.Deserialize(xml); }, name); }

    private static void DistributionTests()
    {
        HybridOffspringDistribution d = GeneInheritanceAndHybridOffspringModel.Calculate(Sample());
        Check(d.Outcomes.Count == 4, "four independent outcomes");
        CheckOutcome(d, "", 0.375m, 0, true);
        CheckOutcome(d, "A", 0.375m, 3, false);
        CheckOutcome(d, "B", 0.125m, -2, true);
        CheckOutcome(d, "A,B", 0.125m, 1, false);
        Check(d.BalancedProbability == 0.5m, "balanced sum inclusive bounds");
        decimal total = 0m;
        foreach (HybridOffspringOutcome o in d.Outcomes) total += o.Probability;
        Check(total == 1m, "probability sum");

        HybridOffspringSnapshot shared = Snapshot(new string[] { "Biotech" },
            new HybridGene[] { G("A", 10, "x"), G("Z", -10, "x") },
            P("Forge", 10000, "A", "Z"), P("Skymark", 0, "Z"), -10, -10);
        d = GeneInheritanceAndHybridOffspringModel.Calculate(shared);
        Check(d.Outcomes.Count == 1, "shared conflict merged");
        CheckOutcome(d, "Z", 1m, -10, true);
        Check(d.BalancedProbability == 1m, "equal balance bounds");

        HybridOffspringSnapshot collision = Snapshot(new string[] { "Biotech" },
            new HybridGene[] { G("B", 1, "x"), G("A", -1, "x") },
            P("Whitecrown", 5000, "A"), P("Tidering", 5000, "B"), 1, 1);
        d = GeneInheritanceAndHybridOffspringModel.Calculate(collision);
        Check(d.Outcomes.Count == 3, "collision merges branches");
        CheckOutcome(d, "", 0.25m, 0, false);
        CheckOutcome(d, "A", 0.5m, -1, false);
        CheckOutcome(d, "B", 0.25m, 1, true);
        Check(d.BalancedProbability == 0.25m, "collision balanced probability");

        HybridOffspringSnapshot endpoints = Snapshot(new string[] { "Biotech" },
            new HybridGene[] { G("A", -100), G("B", 100) },
            P("Starmound", 0, "A"), P("Irontree", 10000, "B"), -1600, 1600);
        d = GeneInheritanceAndHybridOffspringModel.Calculate(endpoints);
        Check(d.Outcomes.Count == 1, "probability endpoints remove zero branches");
        CheckOutcome(d, "B", 1m, 100, true);
        Check(d.BalancedProbability == 1m, "wide bounds");

        List<HybridGene> many = new List<HybridGene>();
        List<string> ids = new List<string>();
        for (int i = 0; i < 16; i++) { string id = "G" + i.ToString("D2"); ids.Add(id); many.Add(G(id, 100)); }
        HybridOffspringSnapshot max = Snapshot(new string[] { "Biotech" }, many.ToArray(),
            new HybridParent("Starmound", 0, ids), new HybridParent("Irontree", 0, ids), 1600, 1600);
        d = GeneInheritanceAndHybridOffspringModel.Calculate(max);
        Check(d.Outcomes.Count == 1 && d.Outcomes[0].GeneIds.Count == 16, "16 genes supported");
        Check(d.Outcomes[0].Metabolism == 1600 && d.BalancedProbability == 1m, "maximum metabolism");
        many.Add(G("G16", 0)); ids.Add("G16");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, many.ToArray(), new HybridParent("Starmound", 0, ids), new HybridParent("Irontree", 0, ids), -1600, 1600); }, "17 genes");
    }

    private static void ValidationTests()
    {
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        foreach (string c in cultures) Check(P(c, 0, "A").Culture == c, "culture " + c);
        foreach (string first in cultures)
            foreach (string second in cultures)
                if (first != second)
                {
                    HybridOffspringSnapshot pair = Snapshot(new string[] { "Biotech" }, new HybridGene[] { G("A", 0) }, P(first, 0, "A"), P(second, 10000, "A"), 0, 0);
                    Check(GeneInheritanceAndHybridOffspringModel.Calculate(pair).Outcomes[0].Probability == 1m, "shared gene in culture pair " + first + "/" + second);
                }
        for (int mask = 0; mask < 8; mask++)
        {
            List<string> dlc = new List<string>(); dlc.Add("Biotech");
            if ((mask & 1) != 0) dlc.Add("Royalty");
            if ((mask & 2) != 0) dlc.Add("Ideology");
            if ((mask & 4) != 0) dlc.Add("Odyssey");
            Check(Snapshot(dlc.ToArray(), new HybridGene[] { G("A", 0) }, P("Forge", 0, "A"), P("Skymark", 0, "A"), 0, 0).EnabledDlc.Count == dlc.Count, "DLC combination " + mask);
        }
        Check(G(new string('x', 128), -100).Id.Length == 128, "ID and metabolism lower boundary");
        Check(G("a_Z-9.0", 100).Metabolism == 100, "allowed ID and metabolism upper boundary");
        Check(P("Forge", 10000, "A").InheritanceBasisPoints == 10000, "upper points");
        Reject(delegate { G(null, 0); }, "null ID");
        Reject(delegate { G("", 0); }, "empty ID");
        Reject(delegate { G(new string('a', 129), 0); }, "long ID");
        Reject(delegate { G("A,B", 0); }, "invalid ID");
        Reject(delegate { G("A", -101); }, "metabolism below");
        Reject(delegate { G("A", 101); }, "metabolism above");
        Reject(delegate { G("A", 0, "x", "x"); }, "duplicate tags");
        Reject(delegate { new HybridGene("A", 0, null); }, "null tags");
        Reject(delegate { P(null, 0, "A"); }, "null culture");
        Reject(delegate { P("Anomaly", 0, "A"); }, "unsupported culture");
        Reject(delegate { P("Forge", -1, "A"); }, "negative points");
        Reject(delegate { P("Forge", 10001, "A"); }, "excess points");
        Reject(delegate { P("Forge", 0); }, "empty genes");
        Reject(delegate { P("Forge", 0, "A", "A"); }, "duplicate parent genes");
        Reject(delegate { new HybridParent("Forge", 0, null); }, "null parent genes");
        HybridGene[] gs = { G("A", 0) };
        HybridParent a = P("Starmound", 0, "A"), b = P("Irontree", 0, "A");
        Reject(delegate { Snapshot(null, gs, a, b, 0, 0); }, "null DLC");
        Reject(delegate { Snapshot(new string[0], gs, a, b, 0, 0); }, "empty DLC");
        Reject(delegate { Snapshot(new string[] { "Royalty" }, gs, a, b, 0, 0); }, "missing Biotech");
        Reject(delegate { Snapshot(new string[] { "Biotech", "Anomaly" }, gs, a, b, 0, 0); }, "Anomaly DLC");
        Reject(delegate { Snapshot(new string[] { "Biotech", "Biotech" }, gs, a, b, 0, 0); }, "duplicate DLC");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, null, a, b, 0, 0); }, "null catalog");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, new HybridGene[0], a, b, 0, 0); }, "empty catalog");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, new HybridGene[] { null }, a, b, 0, 0); }, "null catalog entry");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, new HybridGene[] { G("A", 0), G("A", 1) }, a, b, 0, 0); }, "duplicate catalog ID");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, gs, null, b, 0, 0); }, "null A");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, gs, a, null, 0, 0); }, "null B");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, gs, a, a, 0, 0); }, "same culture");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, gs, P("Forge", 0, "X"), b, 0, 0); }, "unknown parent gene");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, new HybridGene[] { G("A", 0), G("B", 0) }, a, b, 0, 0); }, "unused gene");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, gs, a, b, -1601, 0); }, "minimum below range");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, gs, a, b, 0, 1601); }, "maximum above range");
        Reject(delegate { Snapshot(new string[] { "Biotech" }, gs, a, b, 1, 0); }, "reversed range");
        Reject(delegate { GeneInheritanceAndHybridOffspringModel.Calculate(null); }, "null calculation");
    }

    private static void XmlTests()
    {
        HybridOffspringSnapshot s = Sample();
        string xml = HybridOffspringXml.Serialize(s);
        HybridOffspringSnapshot copy = HybridOffspringXml.Deserialize(xml);
        Check(HybridOffspringXml.Serialize(copy) == xml, "exact XML round trip");
        Check(HybridOffspringXml.Digest(copy) == HybridOffspringXml.Digest(s), "digest round trip");
        Check(String.Join(",", new List<string>(copy.EnabledDlc).ToArray()) == "Biotech,Ideology,Odyssey,Royalty", "DLC round trip");
        Check(copy.Genes.Count == 2 && copy.Genes[0].Id == "A" && copy.Genes[0].Metabolism == 3 && copy.Genes[0].ExclusionTags[0] == "t1" && copy.Genes[1].Id == "B" && copy.Genes[1].Metabolism == -2 && copy.Genes[1].ExclusionTags[0] == "t2", "all catalog fields round trip");
        Check(copy.ParentA.Culture == "Starmound" && copy.ParentA.InheritanceBasisPoints == 5000 && copy.ParentA.GeneIds[0] == "A" && copy.ParentB.Culture == "Irontree" && copy.ParentB.InheritanceBasisPoints == 2500 && copy.ParentB.GeneIds[0] == "B", "all parent fields round trip");
        Check(copy.MinimumMetabolism == -2 && copy.MaximumMetabolism == 0, "bounds round trip");
        Check(GeneInheritanceAndHybridOffspringModel.Calculate(copy).BalancedProbability == 0.5m, "round trip behavior");
        Reject(delegate { HybridOffspringXml.Serialize(null); }, "null serialize");
        Reject(delegate { HybridOffspringXml.Digest(null); }, "null digest");
        Reject(delegate { HybridOffspringXml.Deserialize(null); }, "null XML");
        RejectXml("", "empty XML");
        RejectXml(new string('x', 1000001), "oversize XML");
        RejectXml(xml.Replace("sha256=\"", "sha256=\"0"), "digest tampering");
        RejectXml(Redigest(xml.Replace("version=\"1\"", "version=\"2\"")), "redigested version");
        RejectXml(Redigest(xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\"")), "redigested unknown attribute");
        RejectXml(Redigest(xml.Replace("<dlc>", "<dlc extra=\"x\">")), "redigested DLC attribute");
        RejectXml(Redigest(xml.Replace("<item>Biotech</item>", "<item extra=\"x\">Biotech</item>")), "redigested item attribute");
        RejectXml(Redigest(xml.Replace("<tag>t1</tag>", "<tag extra=\"x\">t1</tag>")), "redigested tag attribute");
        RejectXml(Redigest(xml.Replace("<gene>A</gene>", "<gene extra=\"x\">A</gene>")), "redigested parent gene attribute");
        RejectXml(Redigest(xml.Replace("id=\"A\"", "id=\"A\" extra=\"x\"")), "redigested gene attribute");
        RejectXml(Redigest(xml.Replace("culture=\"Starmound\"", "culture=\"Starmound\" extra=\"x\"")), "redigested parent attribute");
        RejectXml(Redigest(xml.Replace("<tag>t1</tag>", "<tag>t1</tag><extra />")), "redigested extra gene element");
        RejectXml(Redigest(xml.Replace("</dlc>", "<item>Anomaly</item></dlc>")), "redigested Anomaly");
        RejectXml(Redigest(xml.Replace("<gene>A</gene>", "<gene>Unknown</gene>")), "redigested unknown gene");
        RejectXml(Redigest(xml.Replace("basisPoints=\"5000\"", "basisPoints=\"10001\"")), "redigested invalid probability");
        RejectXml(Redigest(xml.Replace("min=\"-2\"", "min=\"-1601\"")), "redigested invalid bounds");
        RejectXml(Redigest(xml.Replace("metabolism=\"3\"", "metabolism=\"101\"")), "redigested invalid metabolism");
        RejectXml(Redigest(xml.Replace("<item>Biotech</item>", "<item>Biotech</item><item>Biotech</item>")), "redigested duplicate DLC");
        RejectXml(Redigest(xml.Replace("<tag>t1</tag>", "<tag>t1</tag><tag>t1</tag>")), "redigested duplicate tag");
        RejectXml(Redigest(xml.Replace("<item>Biotech</item><item>Ideology</item>", "<item>Ideology</item><item>Biotech</item>")), "redigested noncanonical order");
        RejectXml(Redigest(xml.Replace("min=\"-2\"", "min=\"-02\"")), "redigested noncanonical number");
        RejectXml(xml.Replace("<hybridSnapshot", "<hybridSnapshot extra=\"x\""), "unknown envelope attribute");
        RejectXml("<!DOCTYPE hybridSnapshot [<!ENTITY injected 'Biotech'>]>" + xml.Replace("<item>Biotech</item>", "<item>&injected;</item>"), "DTD internal entity");
        RejectXml("<!DOCTYPE hybridSnapshot SYSTEM \"file:///C:/no-such-file.dtd\">" + xml, "DTD external entity");
    }

    public static int Main()
    {
        try { DistributionTests(); ValidationTests(); XmlTests(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
