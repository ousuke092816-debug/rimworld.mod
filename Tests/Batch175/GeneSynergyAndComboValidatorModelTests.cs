using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

public static class Batch175Tests
{
    private static int passed, failed;
    private static readonly string[] Lines = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
    private static readonly string[] None = new string[0];
    private static readonly int[] Scores = { 10, 20, 30, 40, 50, 60 };
    private static void Check(bool value, string name)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name + " accepted"); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (XmlException) { Check(true, name); }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + name + " unexpected " + e.GetType().Name); }
    }
    private static GeneComboEntry Entry(string id, string line, int metabolism, string[] ex, string[] syn, int[] scores)
    { return new GeneComboEntry(id, line, metabolism, ex, syn, scores); }
    private static List<GeneComboEntry> Catalog()
    {
        List<GeneComboEntry> result = new List<GeneComboEntry>();
        for (int i = 0; i < 300; i++)
        {
            string[] ex = i == 0 || i == 1 || i == 50 ? new string[] { "exclusive" } : None;
            string[] syn = i == 0 || i == 1 || i == 50 ? new string[] { "shared" } : None;
            int[] scores = new int[6];
            for (int p = 0; p < 6; p++) scores[p] = i % 50 == p ? 100 : (i % 50 == 49 ? 0 : 10);
            result.Add(Entry("g" + i.ToString("D3", CultureInfo.InvariantCulture), Lines[i / 50], i == 0 ? -20 : (i == 1 ? 20 : 0), ex, syn, scores));
        }
        return result;
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<snapshot", StringComparison.Ordinal);
        int end = xml.IndexOf("</snapshot>", StringComparison.Ordinal) + "</snapshot>".Length;
        string payload = xml.Substring(start, end - start);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<geneCombo digest=\"" + hex.ToString() + "\">" + payload + "</geneCombo>";
    }
    private static string ReplaceOne(string text, string before, string after)
    {
        int i = text.IndexOf(before, StringComparison.Ordinal);
        if (i < 0) throw new Exception("Missing mutation target: " + before);
        return text.Substring(0, i) + after + text.Substring(i + before.Length);
    }
    private static void MutateReject(string xml, string before, string after, string name)
    {
        string changed = ReplaceOne(xml, before, after);
        Check(changed != xml, name + " mutation applied");
        string rehashed = Rehash(changed);
        Reject(delegate { GeneComboXml.Deserialize(rehashed); }, name);
    }
    public static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Batch 175b: " + passed + " passed, " + failed + " failed");
        return failed == 0 && passed >= 30 ? 0 : 1;
    }
    private static void Run()
    {
        List<GeneComboEntry> genes = Catalog();
        GeneComboSnapshot snap = new GeneComboSnapshot(genes, new string[] { "g050", "g001", "g000" }, 1);
        GeneComboResult result = GeneComboModel.Evaluate(snap);
        Check(result.TotalMetabolism == 0, "sum");
        Check(result.MetabolismWarning, "below floor");
        Check(!result.ConflictFree && result.Conflicts.Count == 3, "cross-lineage exclusions");
        Check(result.Synergies.Count == 1 && result.Synergies[0] == "g000/g001/shared", "same-lineage synergy only");
        Check(result.Conflicts[0] == "g000/g001/exclusive" && result.Conflicts[2] == "g001/g050/exclusive", "conflict ordering");
        Check(!GeneComboModel.Evaluate(new GeneComboSnapshot(genes, new string[] { "g000", "g001" }, 0)).MetabolismWarning, "floor equality");
        Check(!GeneComboModel.Evaluate(new GeneComboSnapshot(genes, new string[] { "g001" }, 20)).MetabolismWarning, "upper floor equality");
        Check(GeneComboModel.Evaluate(new GeneComboSnapshot(genes, new string[] { "g000" }, -19)).MetabolismWarning, "lower floor boundary");
        Check(GeneComboModel.Evaluate(new GeneComboSnapshot(genes, new string[] { "g002" }, -20)).ConflictFree, "single no conflict");
        for (int l = 0; l < 6; l++) for (int p = 0; p < 6; p++)
        {
            IList<string> recommendations = GeneComboModel.Recommend(snap, (GeneComboPurpose)p, Lines[l], 1);
            Check(recommendations.Count == 1 && recommendations[0] == "g" + (l * 50 + p).ToString("D3", CultureInfo.InvariantCulture), "recommend purpose and lineage " + l + "/" + p);
        }
        IList<string> recommended = GeneComboModel.Recommend(snap, GeneComboPurpose.Combat, "starmound", 300);
        Check(recommended.Count == 48, "zero scores and conflict filtered");
        Check(recommended[0] == "g000" && recommended[1] == "g002", "score tie and conflict ordering");
        List<string> all = new List<string>(); foreach (GeneComboEntry g in genes) all.Add(g.Id);
        Check(new GeneComboSnapshot(genes, all, 20).SelectedIds.Count == 300, "all selected");
        GeneComboEntry edge = Entry(new string('x', 128), "forge", 20, None, None, new int[] { 0, 100, 0, 100, 0, 100 });
        Check(edge.Id.Length == 128 && edge.Metabolism == 20 && edge.Scores[1] == 100, "entry upper bounds");
        List<string> tags64 = new List<string>(); for (int i = 0; i < 64; i++) tags64.Add("tag" + i);
        Check(new GeneComboEntry("edge", "forge", -20, tags64, tags64, Scores).ExclusionTags.Count == 64, "tag limit");
        Reject(delegate { Entry(null, "forge", 0, None, None, Scores); }, "null id");
        Reject(delegate { Entry("", "forge", 0, None, None, Scores); }, "empty id");
        Reject(delegate { Entry(new string('x', 129), "forge", 0, None, None, Scores); }, "long id");
        Reject(delegate { Entry("a b", "forge", 0, None, None, Scores); }, "invalid token");
        Reject(delegate { Entry("id", null, 0, None, None, Scores); }, "null lineage");
        Reject(delegate { Entry("id", "", 0, None, None, Scores); }, "empty lineage");
        Reject(delegate { Entry("id", "unknown", 0, None, None, Scores); }, "unknown lineage");
        Reject(delegate { Entry("id", "forge", -21, None, None, Scores); }, "metabolism low");
        Reject(delegate { Entry("id", "forge", 21, None, None, Scores); }, "metabolism high");
        Reject(delegate { Entry("id", "forge", 0, null, None, Scores); }, "null exclusion");
        Reject(delegate { Entry("id", "forge", 0, None, null, Scores); }, "null synergy");
        Reject(delegate { Entry("id", "forge", 0, new string[] { "a", "a" }, None, Scores); }, "duplicate exclusion");
        Reject(delegate { Entry("id", "forge", 0, None, new string[] { "a", "a" }, Scores); }, "duplicate synergy");
        Reject(delegate { Entry("id", "forge", 0, new string[] { null }, None, Scores); }, "null tag");
        Reject(delegate { Entry("id", "forge", 0, new string[] { "" }, None, Scores); }, "empty tag");
        tags64.Add("last");
        Reject(delegate { new GeneComboEntry("id", "forge", 0, tags64, None, Scores); }, "65 tags");
        Reject(delegate { Entry("id", "forge", 0, None, None, null); }, "null scores");
        Reject(delegate { Entry("id", "forge", 0, None, None, new int[5]); }, "five scores");
        Reject(delegate { Entry("id", "forge", 0, None, None, new int[7]); }, "seven scores");
        Reject(delegate { Entry("id", "forge", 0, None, None, new int[] { -1, 0, 0, 0, 0, 0 }); }, "score low");
        Reject(delegate { Entry("id", "forge", 0, None, None, new int[] { 101, 0, 0, 0, 0, 0 }); }, "score high");
        string blocked = "Ano" + "maly";
        Reject(delegate { Entry(blocked, "forge", 0, None, None, Scores); }, "excluded content id");
        Reject(delegate { Entry("id", "forge", 0, new string[] { blocked.ToLowerInvariant() }, None, Scores); }, "excluded content tag");
        Reject(delegate { Entry("id", blocked, 0, None, None, Scores); }, "excluded content lineage");
        Reject(delegate { new GeneComboSnapshot(null, new string[] { "g000" }, 0); }, "null catalog");
        Reject(delegate { new GeneComboSnapshot(genes, null, 0); }, "null selection");
        Reject(delegate { new GeneComboSnapshot(genes, new string[0], 0); }, "empty selection");
        Reject(delegate { new GeneComboSnapshot(genes, new string[] { null }, 0); }, "null selected id");
        Reject(delegate { new GeneComboSnapshot(genes, new string[] { "" }, 0); }, "empty selected id");
        Reject(delegate { new GeneComboSnapshot(genes, new string[] { "missing" }, 0); }, "unknown selected id");
        Reject(delegate { new GeneComboSnapshot(genes, new string[] { "g000", "g000" }, 0); }, "duplicate selection");
        Reject(delegate { new GeneComboSnapshot(genes, new string[] { "g000" }, -21); }, "floor low");
        Reject(delegate { new GeneComboSnapshot(genes, new string[] { "g000" }, 21); }, "floor high");
        Reject(delegate { new GeneComboSnapshot(genes.GetRange(0, 299), new string[] { "g000" }, 0); }, "299 genes");
        List<GeneComboEntry> tooMany = new List<GeneComboEntry>(genes); tooMany.Add(genes[0]);
        Reject(delegate { new GeneComboSnapshot(tooMany, new string[] { "g000" }, 0); }, "301 genes");
        List<GeneComboEntry> duplicate = new List<GeneComboEntry>(genes); duplicate[1] = duplicate[0];
        Reject(delegate { new GeneComboSnapshot(duplicate, new string[] { "g000" }, 0); }, "duplicate catalog id");
        List<GeneComboEntry> nullGene = new List<GeneComboEntry>(genes); nullGene[0] = null;
        Reject(delegate { new GeneComboSnapshot(nullGene, new string[] { "g000" }, 0); }, "null gene");
        Reject(delegate { GeneComboModel.Evaluate(null); }, "null evaluate");
        Reject(delegate { GeneComboModel.Recommend(null, GeneComboPurpose.Combat, "forge", 1); }, "null recommend");
        Reject(delegate { GeneComboModel.Recommend(snap, (GeneComboPurpose)(-1), "forge", 1); }, "purpose low");
        Reject(delegate { GeneComboModel.Recommend(snap, (GeneComboPurpose)6, "forge", 1); }, "purpose high");
        Reject(delegate { GeneComboModel.Recommend(snap, GeneComboPurpose.Combat, null, 1); }, "null recommend lineage");
        Reject(delegate { GeneComboModel.Recommend(snap, GeneComboPurpose.Combat, "", 1); }, "empty recommend lineage");
        Reject(delegate { GeneComboModel.Recommend(snap, GeneComboPurpose.Combat, blocked, 1); }, "excluded recommend lineage");
        Reject(delegate { GeneComboModel.Recommend(snap, GeneComboPurpose.Combat, "forge", 0); }, "limit low");
        Reject(delegate { GeneComboModel.Recommend(snap, GeneComboPurpose.Combat, "forge", 301); }, "limit high");
        Reject(delegate { GeneComboXml.Digest(null); }, "null digest");
        Reject(delegate { GeneComboXml.Serialize(null); }, "null serialize");
        Reject(delegate { GeneComboXml.Deserialize(null); }, "null xml");
        Reject(delegate { GeneComboXml.Deserialize(""); }, "empty xml");
        Reject(delegate { GeneComboXml.Deserialize(new string('x', 2000001)); }, "oversized xml");
        string xml = GeneComboXml.Serialize(snap);
        GeneComboSnapshot round = GeneComboXml.Deserialize(xml);
        Check(GeneComboXml.Serialize(round) == xml, "exact XML round trip");
        Check(GeneComboXml.Digest(round) == GeneComboXml.Digest(snap), "digest round trip");
        Check(round.Catalog.Count == 300 && round.SelectedIds.Count == 3 && round.MetabolismWarningFloor == 1, "snapshot round trip");
        for (int i = 0; i < 300; i++)
        {
            GeneComboEntry a = snap.Catalog[i], b = round.Catalog[i];
            Check(a.Id == b.Id && a.Lineage == b.Lineage && a.Metabolism == b.Metabolism && String.Join(",", a.ExclusionTags) == String.Join(",", b.ExclusionTags) && String.Join(",", a.SynergyTags) == String.Join(",", b.SynergyTags) && String.Join(",", a.Scores) == String.Join(",", b.Scores), "gene round trip " + i);
        }
        List<GeneComboEntry> reversed = new List<GeneComboEntry>(genes); reversed.Reverse();
        Check(xml == GeneComboXml.Serialize(new GeneComboSnapshot(reversed, new string[] { "g000", "g050", "g001" }, 1)), "canonical ordering");
        Check(Rehash(xml) == xml, "independent digest agrees");
        string validEdit = Rehash(ReplaceOne(xml, "floor=\"1\"", "floor=\"2\""));
        Check(GeneComboXml.Deserialize(validEdit).MetabolismWarningFloor == 2, "rehash valid change accepted");
        Reject(delegate { GeneComboXml.Deserialize(ReplaceOne(xml, "floor=\"1\"", "floor=\"2\"")); }, "stale digest");
        MutateReject(xml, "floor=\"1\"", "floor=\"21\"", "floor range");
        MutateReject(xml, "floor=\"1\"", "floor=\"01\"", "noncanonical floor");
        MutateReject(xml, "<catalog>", "<catalog extra=\"x\">", "catalog attribute");
        MutateReject(xml, "<catalog>", "<catalog><unknown />", "unknown catalog element");
        MutateReject(xml, "id=\"g000\" lineage=", "id=\"\" lineage=", "empty gene id");
        MutateReject(xml, "id=\"g001\" lineage=", "id=\"g000\" lineage=", "duplicate gene id");
        MutateReject(xml, "lineage=\"starmound\"", "lineage=\"unknown\"", "invalid lineage");
        MutateReject(xml, "metabolism=\"-20\"", "metabolism=\"-21\"", "invalid metabolism");
        MutateReject(xml, "metabolism=\"-20\"", "metabolism=\"-020\"", "noncanonical metabolism");
        MutateReject(xml, "<exclude tag=\"exclusive\" />", "<exclude tag=\"exclusive\" extra=\"x\" />", "tag attribute");
        MutateReject(xml, "<exclude tag=\"exclusive\" />", "<exclude tag=\"exclusive\"><x /></exclude>", "tag element");
        MutateReject(xml, "<exclude tag=\"exclusive\" />", "<exclude tag=\"exclusive\" /><exclude tag=\"exclusive\" />", "duplicate tag xml");
        MutateReject(xml, "<score>100</score>", "<score>101</score>", "score range xml");
        MutateReject(xml, "<score>100</score>", "<score>0100</score>", "noncanonical score");
        MutateReject(xml, "<score>100</score>", "<score extra=\"x\">100</score>", "score attribute");
        MutateReject(xml, "<score>100</score>", "<score><x /></score>", "score child");
        MutateReject(xml, "<score>100</score>", "", "missing score");
        MutateReject(xml, "<selected>", "<selected><gene id=\"g000\" />", "duplicate selection xml");
        MutateReject(xml, "<selected>", "<selected><gene id=\"missing\" />", "unknown selection xml");
        MutateReject(xml, "<selected>", "<selected><!--unexpected-->", "comment element");
        MutateReject(xml, "<catalog>", "<catalog " + blocked + "=\"x\">", "excluded content xml");
        Reject(delegate { GeneComboXml.Deserialize("<!DOCTYPE geneCombo [<!ENTITY x SYSTEM 'file:///C:/test'>]>" + xml); }, "DTD external entity");
        Reject(delegate { GeneComboXml.Deserialize("<!DOCTYPE geneCombo [<!ENTITY x 'value'>]>" + xml); }, "DTD internal entity");
        Reject(delegate { GeneComboXml.Deserialize(ReplaceOne(xml, "<geneCombo ", "<geneCombo extra=\"x\" ")); }, "root extra attribute");
    }
}
