using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class XenotypeMetabolismBalanceBudgetModelTests
{
    private static int passed, failed;
    private static void Check(bool condition, string label) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + label); } }
    private static void Reject(Action action, string label) { try { action(); Check(false, label); } catch (Exception) { Check(true, label); } }
    private static XenotypeMetabolismGene G(string id, string dlc, int m, int u, bool r) { return new XenotypeMetabolismGene(id, dlc, m, u, r); }
    private static XenotypeMetabolismBalanceBudgetModel M(params XenotypeMetabolismGene[] g) { return new XenotypeMetabolismBalanceBudgetModel("X", g); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<budget", StringComparison.Ordinal);
        int end = xml.IndexOf("</budget>", StringComparison.Ordinal) + 9;
        string payload = xml.Substring(start, end - start);
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder hex = new StringBuilder();
            foreach (byte b in hash) hex.Append(b.ToString("x2"));
            return "<snapshot digest=\"" + hex + "\">" + payload + "</snapshot>";
        }
    }
    private static void Main()
    {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string dlc in dlcs) Check(G("a", dlc, 0, 0, false).Dlc == dlc, "DLC " + dlc);
        string[] badDlc = { "Anomaly", "Core", "", "biotech", " Biotech", null };
        foreach (string dlc in badDlc) Reject(delegate { G("a", dlc, 0, 0, false); }, "bad DLC " + dlc);
        string[] badIds = { null, "", " a", "a ", new string('a', 129), "a\u0001" };
        foreach (string id in badIds) { Reject(delegate { G(id, "Biotech", 0, 0, false); }, "bad gene id"); Reject(delegate { new XenotypeMetabolismBalanceBudgetModel(id, new XenotypeMetabolismGene[] { G("a", "Biotech", 0, 0, false) }); }, "bad model id"); }
        Check(G(new string('a', 128), "Biotech", -100, 1000000, true).Metabolism == -100, "lower boundary");
        Check(G("a", "Odyssey", 100, 0, false).Metabolism == 100, "upper boundary");
        Reject(delegate { G("a", "Biotech", -101, 0, false); }, "metabolism low");
        Reject(delegate { G("a", "Biotech", 101, 0, false); }, "metabolism high");
        Reject(delegate { G("a", "Biotech", 0, -1, false); }, "utility low");
        Reject(delegate { G("a", "Biotech", 0, 1000001, false); }, "utility high");
        Reject(delegate { new XenotypeMetabolismBalanceBudgetModel("X", null); }, "null source");
        Reject(delegate { M(); }, "empty source");
        Reject(delegate { M((XenotypeMetabolismGene)null); }, "null entry");
        Reject(delegate { M(G("a", "Biotech", 0, 0, false), G("a", "Odyssey", 0, 0, false)); }, "duplicate");
        List<XenotypeMetabolismGene> many = new List<XenotypeMetabolismGene>();
        for (int i = 0; i < 65; i++) many.Add(G(i.ToString("D2"), "Biotech", 0, 0, false));
        Check(new XenotypeMetabolismBalanceBudgetModel("X", many.GetRange(0, 64)).Genes.Count == 64, "64 genes");
        Reject(delegate { new XenotypeMetabolismBalanceBudgetModel("X", many); }, "65 genes");
        for (int m = -4; m <= 2; m++) Check(M(G("a", "Biotech", m, 0, false)).IsBalanced == (m >= -2 && m <= 0), "balance " + m);
        Check(M(G("a", "Biotech", 1, 1, true)).Optimize() == null, "required infeasible");
        Check(M(G("a", "Biotech", 1, 1, false)).Optimize() == null, "empty excluded");
        Check(M(G("a", "Biotech", 0, 0, false)).Optimize().Genes.Count == 1, "zero utility nonempty");
        XenotypeMetabolismBalanceBudgetModel sorted = M(G("z", "Odyssey", 1, 4, false), G("a", "Royalty", -1, 3, true));
        Check(sorted.Genes[0].Id == "a" && sorted.TotalMetabolism == 0, "sorting and total");
        Check(sorted.Optimize().Genes.Count == 2, "required and utility");
        Check(M(G("a", "Biotech", 0, 4, false), G("b", "Biotech", 0, 0, false)).Optimize().Genes.Count == 1, "count tiebreak");
        Check(M(G("b", "Biotech", -2, 4, false), G("a", "Biotech", -2, 4, false)).Optimize().Genes[0].Id == "a", "ordinal tiebreak");
        for (int config = 0; config < 81; config++)
        {
            for (int required = 0; required < 16; required++)
            {
                XenotypeMetabolismGene[] input = new XenotypeMetabolismGene[4];
                int digits = config;
                for (int j = 0; j < 4; j++) { input[j] = G(((char)('a' + j)).ToString(), dlcs[j], (digits % 3) - 1, j % 2, (required & (1 << j)) != 0); digits /= 3; }
                int bestUtility = -1, bestCount = 5; string bestIds = null;
                for (int mask = 1; mask < 16; mask++)
                {
                    if ((mask & required) != required) continue;
                    int sum = 0, utility = 0, count = 0; string ids = "";
                    for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) { sum += input[j].Metabolism; utility += input[j].Utility; count++; ids += input[j].Id; }
                    if (sum < -2 || sum > 0) continue;
                    if (utility > bestUtility || (utility == bestUtility && (count < bestCount || (count == bestCount && String.CompareOrdinal(ids, bestIds) < 0)))) { bestUtility = utility; bestCount = count; bestIds = ids; }
                }
                XenotypeMetabolismBalanceBudgetModel actual = M(input).Optimize();
                string actualIds = ""; if (actual != null) foreach (XenotypeMetabolismGene gene in actual.Genes) actualIds += gene.Id;
                Check(bestIds == null ? actual == null : actual != null && actualIds == bestIds, "exhaustive " + config + "/" + required);
            }
        }
        string xml = sorted.ToXml();
        XenotypeMetabolismBalanceBudgetModel round = XenotypeMetabolismBalanceBudgetModel.FromXml(xml);
        Check(round.ToXml() == xml && round.Digest() == sorted.Digest(), "complete XML roundtrip");
        Check(round.XenotypeId == sorted.XenotypeId && round.Genes.Count == sorted.Genes.Count, "roundtrip model");
        for (int i = 0; i < sorted.Genes.Count; i++) { XenotypeMetabolismGene a = sorted.Genes[i], b = round.Genes[i]; Check(a.Id == b.Id && a.Dlc == b.Dlc && a.Metabolism == b.Metabolism && a.Utility == b.Utility && a.Required == b.Required, "roundtrip gene"); }
        string[] mutations = { "version=\"2\"", "version=\"1\" extra=\"x\"", "xenotype=\"\"", "dlc=\"Anomaly\"", "metabolism=\"101\"", "utility=\"-1\"", "required=\"TRUE\"", "id=\"\"", "id=\"a\" extra=\"x\"", "<other" };
        string[] originals = { "version=\"1\"", "version=\"1\"", "xenotype=\"X\"", "dlc=\"Royalty\"", "metabolism=\"-1\"", "utility=\"3\"", "required=\"true\"", "id=\"a\"", "id=\"a\"", "<gene" };
        for (int i = 0; i < mutations.Length; i++) { string mutated = Rehash(xml.Replace(originals[i], mutations[i])); Reject(delegate { XenotypeMetabolismBalanceBudgetModel.FromXml(mutated); }, "rehashed mutation " + i); }
        Reject(delegate { XenotypeMetabolismBalanceBudgetModel.FromXml(xml.Replace("digest=\"", "digest=\"0")); }, "digest mismatch");
        Reject(delegate { XenotypeMetabolismBalanceBudgetModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD");
        Reject(delegate { XenotypeMetabolismBalanceBudgetModel.FromXml(null); }, "null XML");
        Reject(delegate { XenotypeMetabolismBalanceBudgetModel.FromXml(""); }, "empty XML");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        if (failed != 0) throw new Exception("Tests failed");
    }
}
