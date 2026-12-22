using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class XenotypeMetabolismBalanceTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] NoTags = new string[0];

    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " accepted"); }
        catch (T) { Check(true, name); }
        catch (Exception ex) { Check(false, name + " threw " + ex.GetType().Name); }
    }

    private static MetabolismGene Gene(string id, int met, params string[] tags)
    {
        return new MetabolismGene(id, met, tags);
    }

    private static List<MetabolismXenotype> Xenotypes()
    {
        List<MetabolismXenotype> xs = new List<MetabolismXenotype>();
        for (int i = 0; i < 16; i++)
        {
            string id = "x" + i.ToString("D2", CultureInfo.InvariantCulture);
            xs.Add(new MetabolismXenotype(id, i < 6, new MetabolismGene[] { Gene("heavy", -8, "body") }));
        }
        return xs;
    }

    private static XenotypeMetabolismBalanceModel Model()
    {
        return new XenotypeMetabolismBalanceModel(Xenotypes(), new MetabolismGene[] {
            Gene("compatible", 4, "mind"), Gene("blocked", 10, "body"), Gene("small", 1)
        });
    }

    private static string ReplaceOnce(string value, string oldValue, string replacement)
    {
        int index = value.IndexOf(oldValue, StringComparison.Ordinal);
        if (index < 0) throw new InvalidOperationException("Missing mutation target: " + oldValue);
        return value.Substring(0, index) + replacement + value.Substring(index + oldValue.Length);
    }

    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<balance", StringComparison.Ordinal);
        int end = xml.LastIndexOf("</balance>", StringComparison.Ordinal);
        if (start < 0 || end < start) throw new InvalidOperationException("Missing payload");
        string payload = xml.Substring(start, end + "</balance>".Length - start);
        string hash;
        using (SHA256 sha = SHA256.Create())
            hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
        int digestStart = xml.IndexOf("sha256=\"", StringComparison.Ordinal) + 8;
        int digestEnd = xml.IndexOf('"', digestStart);
        return xml.Substring(0, digestStart) + hash + xml.Substring(digestEnd);
    }

    private static void RejectMutation(string xml, string oldValue, string replacement, string name)
    {
        string mutated = Rehash(ReplaceOnce(xml, oldValue, replacement));
        Check(mutated != xml, name + " mutation applied");
        Reject<Exception>(delegate { XenotypeMetabolismBalanceModel.FromXml(mutated); }, name);
    }

    private static void NormalAndBoundaries()
    {
        int[] expected = { 225, 200, 175, 150, 125, 100, 90, 80, 70, 60, 50 };
        for (int i = 0; i < expected.Length; i++)
            Check(XenotypeMetabolismBalanceModel.FoodPercent(i - 5) == expected[i], "food " + (i - 5));
        Check(XenotypeMetabolismBalanceModel.FoodPercent(Int32.MinValue) == 225, "food min int clamp");
        Check(XenotypeMetabolismBalanceModel.FoodPercent(Int32.MaxValue) == 50, "food max int clamp");
        Check(Gene("min", -100).BiostatMet == -100, "gene minimum");
        Check(Gene("max", 100).BiostatMet == 100, "gene maximum");
        Check(Gene(new string('a', 200), 0).Id.Length == 200, "maximum id length");

        XenotypeMetabolismBalanceModel model = Model();
        Check(model.Xenotypes.Count == 16 && model.CompensationGenes.Count == 3, "model counts");
        Check(model.Xenotypes[0].Id == "x00" && model.Xenotypes[5].IsBase && !model.Xenotypes[6].IsBase, "sorted xenotypes and kinds");
        Check(model.CompensationGenes[0].Id == "blocked" && model.CompensationGenes[2].Id == "small", "sorted candidates");
        foreach (MetabolismAssessment result in model.Assess())
        {
            Check(result.TotalMet == -8 && result.EffectiveMet == -5 && result.FoodPercent == 225 && result.ExceedsMetabolicFloor, "assessment " + result.XenotypeId);
            Check(!result.HasTagConflicts && result.ConflictingTags.Count == 0 && result.Suggestions.Count == 2, "compatible candidates " + result.XenotypeId);
            Check(result.Suggestions[0].Gene.Id == "compatible" && result.Suggestions[0].ResultingTotal == -4 && result.Suggestions[0].ResultingFoodPercent == 200, "candidate calculation " + result.XenotypeId);
            Check(result.Suggestions[1].Gene.Id == "small" && result.Suggestions[1].ResultingTotal == -7 && result.Suggestions[1].ResultingFoodPercent == 225, "independent candidate " + result.XenotypeId);
        }
        List<MetabolismXenotype> xs = Xenotypes();
        xs[0] = new MetabolismXenotype("x00", true, new MetabolismGene[] { Gene("a", -6, "z", "a"), Gene("b", 0, "z", "a") });
        xs[1] = new MetabolismXenotype("x01", true, new MetabolismGene[] { Gene("edge", -5) });
        xs[2] = new MetabolismXenotype("x02", true, new MetabolismGene[] { Gene("over", 7) });
        xs[3] = new MetabolismXenotype("x03", true, new MetabolismGene[] { Gene("low", -8), Gene("existing", 1) });
        XenotypeMetabolismBalanceModel mixed = new XenotypeMetabolismBalanceModel(xs, new MetabolismGene[] { Gene("existing", 1), Gene("other", 3) });
        MetabolismAssessment a = mixed.Assess()[0];
        Check(a.HasTagConflicts && a.ConflictingTags.Count == 2 && a.ConflictingTags[0] == "a" && a.ConflictingTags[1] == "z" && a.Suggestions.Count == 0, "sorted conflicts suppress suggestions");
        a = mixed.Assess()[1];
        Check(a.TotalMet == -5 && !a.ExceedsMetabolicFloor && a.Suggestions.Count == 0, "floor inclusive boundary");
        a = mixed.Assess()[2];
        Check(a.EffectiveMet == 5 && a.FoodPercent == 50 && !a.ExceedsMetabolicFloor, "positive clamp");
        a = mixed.Assess()[3];
        Check(a.TotalMet == -7 && a.Suggestions.Count == 1 && a.Suggestions[0].Gene.Id == "other", "existing candidate excluded");
        Check(new XenotypeMetabolismBalanceModel(Xenotypes(), new MetabolismGene[0]).Assess()[0].Suggestions.Count == 0, "empty candidates accepted");
        Check(Gene("sorted", 1, "z", "a").ExclusionTags[0] == "a", "sorted tags");
        xs = Xenotypes();
        xs[0] = new MetabolismXenotype("x00", true, new MetabolismGene[] { Gene("floor", -6) });
        a = new XenotypeMetabolismBalanceModel(xs, new MetabolismGene[] { Gene("large", 100) }).Assess()[0];
        Check(a.ExceedsMetabolicFloor && a.Suggestions[0].ResultingTotal == 94 && a.Suggestions[0].ResultingFoodPercent == 50, "below floor and high candidate clamp");
        xs.Reverse();
        Check(new XenotypeMetabolismBalanceModel(xs, new MetabolismGene[0]).Xenotypes[0].Id == "x00", "input order normalized");
    }

    private static void InvalidInputs()
    {
        Reject<ArgumentNullException>(delegate { new MetabolismGene(null, 0, NoTags); }, "null gene id");
        Reject<ArgumentException>(delegate { Gene("", 0); }, "empty id");
        Reject<ArgumentException>(delegate { Gene(" ", 0); }, "blank id");
        Reject<ArgumentException>(delegate { Gene(" x", 0); }, "untrimmed id");
        Reject<ArgumentException>(delegate { Gene(new string('a', 201), 0); }, "long id");
        Reject<ArgumentException>(delegate { Gene("a\nb", 0); }, "control in id");
        Reject<ArgumentException>(delegate { Gene("\ud800", 0); }, "surrogate in id");
        Reject<ArgumentException>(delegate { Gene("prefixAnOmAlYsuffix", 0); }, "excluded gene id");
        Reject<ArgumentException>(delegate { Gene("g", 0, "anomaly"); }, "excluded tag");
        Reject<ArgumentException>(delegate { new MetabolismXenotype("ANOMALY", true, new MetabolismGene[] { Gene("g", 0) }); }, "excluded xenotype id");
        Reject<ArgumentOutOfRangeException>(delegate { Gene("g", -101); }, "metabolism below minimum");
        Reject<ArgumentOutOfRangeException>(delegate { Gene("g", 101); }, "metabolism above maximum");
        Reject<ArgumentNullException>(delegate { new MetabolismGene("g", 0, null); }, "null tags");
        Reject<ArgumentNullException>(delegate { Gene("g", 0, (string)null); }, "null tag");
        Reject<ArgumentException>(delegate { Gene("g", 0, "a", "a"); }, "duplicate tags");
        List<string> tags = new List<string>();
        for (int i = 0; i < 101; i++) tags.Add("t" + i);
        Check(new MetabolismGene("g", 0, tags.GetRange(0, 100)).ExclusionTags.Count == 100, "100 tags accepted");
        Reject<ArgumentException>(delegate { new MetabolismGene("g", 0, tags); }, "101 tags rejected");
        Reject<ArgumentNullException>(delegate { new MetabolismXenotype("x", true, null); }, "null genes");
        Reject<ArgumentException>(delegate { new MetabolismXenotype("x", true, new MetabolismGene[0]); }, "empty genes");
        Reject<ArgumentException>(delegate { new MetabolismXenotype("x", true, new MetabolismGene[] { null }); }, "null gene");
        Reject<ArgumentException>(delegate { new MetabolismXenotype("x", true, new MetabolismGene[] { Gene("g", 0), Gene("g", 0) }); }, "duplicate genes");
        List<MetabolismGene> genes = new List<MetabolismGene>();
        for (int i = 0; i < 1001; i++) genes.Add(Gene("g" + i, 1));
        Check(new MetabolismXenotype("x", true, genes.GetRange(0, 1000)).Genes.Count == 1000, "1000 genes accepted");
        Reject<ArgumentException>(delegate { new MetabolismXenotype("x", true, genes); }, "1001 genes rejected");
        Reject<ArgumentNullException>(delegate { new XenotypeMetabolismBalanceModel(null, new MetabolismGene[0]); }, "null xenotypes");
        Reject<ArgumentNullException>(delegate { new XenotypeMetabolismBalanceModel(Xenotypes(), null); }, "null candidates");
        Reject<ArgumentException>(delegate { new XenotypeMetabolismBalanceModel(Xenotypes().GetRange(0, 15), new MetabolismGene[0]); }, "15 xenotypes");
        List<MetabolismXenotype> xs = Xenotypes();
        xs.Add(new MetabolismXenotype("extra", false, new MetabolismGene[] { Gene("g", 0) }));
        Reject<ArgumentException>(delegate { new XenotypeMetabolismBalanceModel(xs, new MetabolismGene[0]); }, "17 xenotypes");
        xs = Xenotypes(); xs[0] = null;
        Reject<ArgumentException>(delegate { new XenotypeMetabolismBalanceModel(xs, new MetabolismGene[0]); }, "null xenotype");
        xs = Xenotypes(); xs[0] = xs[1];
        Reject<ArgumentException>(delegate { new XenotypeMetabolismBalanceModel(xs, new MetabolismGene[0]); }, "duplicate xenotype");
        xs = Xenotypes(); xs[0] = new MetabolismXenotype("x00", false, new MetabolismGene[] { Gene("heavy", -8, "body") });
        Reject<ArgumentException>(delegate { new XenotypeMetabolismBalanceModel(xs, new MetabolismGene[0]); }, "wrong base count");
        Reject<ArgumentException>(delegate { new XenotypeMetabolismBalanceModel(Xenotypes(), new MetabolismGene[] { Gene("zero", 0) }); }, "zero candidate");
        Reject<ArgumentException>(delegate { new XenotypeMetabolismBalanceModel(Xenotypes(), new MetabolismGene[] { Gene("neg", -1) }); }, "negative candidate");
        Reject<ArgumentException>(delegate { new XenotypeMetabolismBalanceModel(Xenotypes(), new MetabolismGene[] { Gene("a", 1), Gene("a", 1) }); }, "duplicate candidate");
        Reject<ArgumentException>(delegate { new XenotypeMetabolismBalanceModel(Xenotypes(), new MetabolismGene[] { Gene("heavy", 1, "body") }); }, "inconsistent shared metabolism");
        xs = Xenotypes(); xs[0] = new MetabolismXenotype("x00", true, new MetabolismGene[] { Gene("heavy", -8, "other") });
        Reject<ArgumentException>(delegate { new XenotypeMetabolismBalanceModel(xs, new MetabolismGene[0]); }, "inconsistent shared tags");
    }

    private static void XmlTests()
    {
        XenotypeMetabolismBalanceModel original = Model();
        string xml = original.ToXml();
        XenotypeMetabolismBalanceModel restored = XenotypeMetabolismBalanceModel.FromXml(xml);
        Check(restored.ToXml() == xml, "byte-for-byte XML roundtrip");
        Check(restored.Digest() == original.Digest() && original.Digest().Length == 64, "digest roundtrip");
        Check(restored.Xenotypes.Count == 16 && restored.CompensationGenes.Count == 3, "roundtrip counts");
        List<MetabolismXenotype> escaped = Xenotypes();
        escaped[0] = new MetabolismXenotype("x&<\"", true, new MetabolismGene[] { Gene("escaped&", -1, "tag<") });
        XenotypeMetabolismBalanceModel emptyCandidates = new XenotypeMetabolismBalanceModel(escaped, new MetabolismGene[0]);
        string escapedXml = emptyCandidates.ToXml();
        Check(escapedXml.Contains("&amp;") && escapedXml.Contains("&lt;") && escapedXml.Contains("&quot;"), "XML escapes identifiers");
        Check(XenotypeMetabolismBalanceModel.FromXml(escapedXml).ToXml() == escapedXml, "escaped XML and empty candidates roundtrip");
        for (int i = 0; i < original.Xenotypes.Count; i++)
        {
            MetabolismXenotype a = original.Xenotypes[i]; MetabolismXenotype b = restored.Xenotypes[i];
            Check(a.Id == b.Id && a.IsBase == b.IsBase && a.Genes.Count == b.Genes.Count, "roundtrip xenotype " + i);
            for (int j = 0; j < a.Genes.Count; j++)
                Check(a.Genes[j].Id == b.Genes[j].Id && a.Genes[j].BiostatMet == b.Genes[j].BiostatMet && String.Join("|", a.Genes[j].ExclusionTags) == String.Join("|", b.Genes[j].ExclusionTags), "roundtrip gene " + i);
        }
        for (int i = 0; i < original.CompensationGenes.Count; i++)
        {
            MetabolismGene a = original.CompensationGenes[i]; MetabolismGene b = restored.CompensationGenes[i];
            Check(a.Id == b.Id && a.BiostatMet == b.BiostatMet && String.Join("|", a.ExclusionTags) == String.Join("|", b.ExclusionTags), "roundtrip candidate " + i);
        }
        Reject<ArgumentNullException>(delegate { XenotypeMetabolismBalanceModel.FromXml(null); }, "null XML");
        Reject<ArgumentException>(delegate { XenotypeMetabolismBalanceModel.FromXml(""); }, "empty XML");
        Reject<ArgumentException>(delegate { XenotypeMetabolismBalanceModel.FromXml(new string('x', 4000001)); }, "oversized XML");
        Reject<Exception>(delegate { XenotypeMetabolismBalanceModel.FromXml(ReplaceOnce(xml, "met=\"-8\"", "met=\"-7\"")); }, "stale digest");
        string validChange = Rehash(ReplaceOnce(xml, "id=\"x00\"", "id=\"x00a\""));
        Check(XenotypeMetabolismBalanceModel.FromXml(validChange).ToXml() == validChange, "valid rehashed change is not authenticated");
        Reject<Exception>(delegate { XenotypeMetabolismBalanceModel.FromXml("<!DOCTYPE metabolism [<!ENTITY x SYSTEM 'file:///nonexistent'>]>" + xml); }, "DTD injection");
        RejectMutation(xml, "<balance version=\"1\">", "<balance version=\"2\">", "invalid version");
        RejectMutation(xml, "<balance version=\"1\">", "<balance version=\"1\" extra=\"x\">", "extra payload attribute");
        RejectMutation(xml, "id=\"x00\" kind=\"base\"", "id=\"x00\" kind=\"base\" extra=\"x\"", "extra xenotype attribute");
        RejectMutation(xml, "id=\"x00\" kind=\"base\"", "id=\"x00\" kind=\"other\"", "invalid kind");
        RejectMutation(xml, "id=\"x00\" kind=\"base\"", "id=\"x01\" kind=\"base\"", "duplicate xenotype XML");
        RejectMutation(xml, "id=\"x00\" kind=\"base\"", "id=\"Anomaly\" kind=\"base\"", "excluded xenotype XML");
        RejectMutation(xml, "met=\"-8\"", "met=\"-101\"", "out of range XML");
        RejectMutation(xml, "met=\"-8\"", "met=\"-08\"", "noncanonical number XML");
        RejectMutation(xml, "<tag id=\"body\" />", "<tag id=\"body\" extra=\"x\" />", "extra tag attribute");
        RejectMutation(xml, "<tag id=\"body\" />", "<tag id=\"body\" /><tag id=\"body\" />", "duplicate tag XML");
        RejectMutation(xml, "<tag id=\"body\" />", "<tag id=\"body\">text</tag>", "tag child text");
        RejectMutation(xml, "<tag id=\"body\" />", "<unknown />", "unexpected gene child");
        RejectMutation(xml, "<compensation>", "<unknown /><compensation>", "unexpected payload child");
        RejectMutation(xml, "</compensation>", "</compensation><compensation />", "duplicate compensation");
        RejectMutation(xml, "<gene id=\"compatible\" met=\"4\">", "<gene id=\"compatible\" met=\"0\">", "zero candidate XML");
        RejectMutation(xml, "<gene id=\"compatible\" met=\"4\">", "<gene id=\"compatible\" met=\"4\" extra=\"1\">", "extra gene attribute");
        RejectMutation(xml, "<xenotype id=\"x00\"", " <xenotype id=\"x00\"", "payload whitespace");
        Reject<Exception>(delegate { XenotypeMetabolismBalanceModel.FromXml(xml.Replace("<metabolism ", "<metabolism extra=\"1\" ")); }, "extra envelope attribute");
    }

    public static int Main()
    {
        try { NormalAndBoundaries(); InvalidInputs(); XmlTests(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 146b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
