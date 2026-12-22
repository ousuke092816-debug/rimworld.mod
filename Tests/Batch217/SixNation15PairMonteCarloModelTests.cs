using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class Batch217Tests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject(Action action, Type expected, string label)
    {
        try { action(); Check(false, label + " accepted"); }
        catch (Exception e) { Check(expected.IsInstanceOfType(e), label + " threw " + e.GetType().Name); }
    }
    private static List<BalanceFaction> MakeFactions(int value)
    {
        List<BalanceFaction> result = new List<BalanceFaction>();
        foreach (string name in Names) result.Add(new BalanceFaction(name, value, value, value, value, value));
        return result;
    }
    private static BalanceFaction Find(IList<BalanceFaction> factions, string name)
    {
        foreach (BalanceFaction faction in factions) if (faction.Name == name) return faction;
        throw new Exception("Missing faction: " + name);
    }
    private static long Power(BalanceFaction f, BalanceScenario scenario, bool attack)
    {
        switch (scenario)
        {
            case BalanceScenario.Field: return 4L * f.Field + f.Supply;
            case BalanceScenario.Defense: return attack ? 4L * f.Field + f.Supply : 3L * f.Defense + f.Field + f.Supply;
            case BalanceScenario.Siege: return attack ? 3L * f.Siege + f.Field + f.Supply : 3L * f.Defense + f.Field + f.Supply;
            case BalanceScenario.Blockade: return attack ? 3L * f.Supply + f.Field + f.Siege : 3L * f.Supply + f.Defense + f.Endurance;
            case BalanceScenario.LongWar: return 2L * f.Endurance + 2L * f.Supply + f.Field;
            default: throw new ArgumentException("Unknown scenario");
        }
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<snapshot sha256=\"" + hash + "\">" + payload + "</snapshot>";
    }
    private static string ReplaceFirst(string input, string oldValue, string newValue)
    {
        int index = input.IndexOf(oldValue, StringComparison.Ordinal);
        if (index < 0) throw new Exception("Mutation target missing: " + oldValue);
        return input.Substring(0, index) + newValue + input.Substring(index + oldValue.Length);
    }
    private static void RejectXml(string xml, string label)
    {
        Reject(delegate { SixNation15PairMonteCarloModel.FromXml(xml); }, typeof(Exception), label);
    }
    private static void TrialCoverage()
    {
        List<BalanceFaction> input = new List<BalanceFaction>();
        for (int i = 0; i < Names.Length; i++) input.Add(new BalanceFaction(Names[i], 31 + i * 17, 91 + i * 11, 46 + i * 13, 81 + i * 7, 61 + i * 19));
        SixNation15PairMonteCarloModel model = new SixNation15PairMonteCarloModel(input, Dlcs);
        IList<BalancePairResult> pairs = model.EvaluatePairs();
        Check(pairs.Count == 15, "15 pairs");
        Dictionary<string, int[]> totals = new Dictionary<string, int[]>();
        foreach (BalanceFaction f in model.Factions) totals.Add(f.Name, new int[4]);
        HashSet<string> keys = new HashSet<string>();
        int[] scenarios = new int[5];
        int trialCount = 0;
        foreach (BalancePairResult pair in pairs)
        {
            HashSet<string> trialKeys = new HashSet<string>();
            Check(StringComparer.Ordinal.Compare(pair.First, pair.Second) < 0, "sorted pair");
            Check(keys.Add(pair.First + "/" + pair.Second), "unique pair");
            Check(pair.Trials.Count == 200, "200 trials per pair");
            foreach (BalanceTrial trial in pair.Trials)
            {
                trialCount++;
                scenarios[(int)trial.Scenario]++;
                Check(trialKeys.Add(trial.Scenario + "/" + trial.Attacker + "/" + trial.Trial), "unique scenario role and trial");
                BalanceFaction attacker = Find(model.Factions, trial.Attacker);
                BalanceFaction defender = Find(model.Factions, trial.Defender);
                Check((trial.Attacker == pair.First && trial.Defender == pair.Second) || (trial.Attacker == pair.Second && trial.Defender == pair.First), "roles in pair");
                Check(trial.Trial >= 0 && trial.Trial < 20, "trial range");
                long a = Power(attacker, trial.Scenario, true) * (90 + trial.Trial);
                long d = Power(defender, trial.Scenario, false) * (109 - trial.Trial);
                Check(a == trial.AttackerPower && d == trial.DefenderPower, "power oracle");
                long tolerance = Math.Max(a, d) / 20;
                int result = a > d + tolerance ? 1 : (d > a + tolerance ? -1 : 0);
                Check(result == trial.Outcome, "outcome oracle");
                bool immediate = trial.Scenario == BalanceScenario.Siege && a >= 2 * d;
                Check(immediate == trial.ImmediateDefeat, "siege threshold oracle");
                if (result > 0) { totals[trial.Attacker][0]++; totals[trial.Defender][1]++; }
                else if (result < 0) { totals[trial.Attacker][1]++; totals[trial.Defender][0]++; }
                else { totals[trial.Attacker][2]++; totals[trial.Defender][2]++; }
                if (immediate) totals[trial.Defender][3]++;
            }
            Check(trialKeys.Count == 200, "complete scenario role and trial matrix");
        }
        Check(trialCount == 3000, "3000 trials");
        foreach (int count in scenarios) Check(count == 600, "scenario count");
        foreach (BalanceFactionResult result in model.EvaluateFactions())
        {
            int[] expected = totals[result.Name];
            Check(result.Wins == expected[0] && result.Losses == expected[1] && result.Draws == expected[2] && result.ImmediateDefeats == expected[3], "aggregate " + result.Name);
            Check(result.Wins + result.Losses + result.Draws == 1000, "faction trial count");
        }
        BalanceTrial tieEdge = new BalanceTrial(BalanceScenario.Field, "a", "b", 0, 100, 95);
        BalanceTrial winEdge = new BalanceTrial(BalanceScenario.Field, "a", "b", 0, 100, 94);
        BalanceTrial lossEdge = new BalanceTrial(BalanceScenario.Field, "a", "b", 0, 94, 100);
        Check(tieEdge.Outcome == 0 && winEdge.Outcome == 1 && lossEdge.Outcome == -1, "draw boundary");
        Check(!new BalanceTrial(BalanceScenario.Siege, "a", "b", 0, 199, 100).ImmediateDefeat, "siege below threshold");
        Check(new BalanceTrial(BalanceScenario.Siege, "a", "b", 0, 200, 100).ImmediateDefeat, "siege at threshold");
        Check(!new BalanceTrial(BalanceScenario.Field, "a", "b", 0, 200, 100).ImmediateDefeat, "threshold only siege");
        SixNation15PairMonteCarloModel equal = new SixNation15PairMonteCarloModel(MakeFactions(100), new string[0]);
        foreach (BalancePairResult pair in equal.EvaluatePairs()) Check(pair.PersistentStalemate, "equal stalemate");
        List<BalanceFaction> extreme = MakeFactions(1);
        extreme[0] = new BalanceFaction(Names[0], 1000, 1000, 1000, 1000, 1000);
        SixNation15PairMonteCarloModel strong = new SixNation15PairMonteCarloModel(extreme, Dlcs);
        foreach (BalanceFactionResult f in strong.EvaluateFactions())
            Check(f.Name == Names[0] ? f.AlwaysWins && !f.ImmediateEliminationRisk : !f.AlwaysWins && f.ImmediateEliminationRisk, "extreme warnings");
        foreach (BalancePairResult pair in strong.EvaluatePairs())
            if (pair.First == Names[0] || pair.Second == Names[0]) Check(!pair.PersistentStalemate, "unequal no stalemate");
        Reject(delegate { model.Factions.Clear(); }, typeof(NotSupportedException), "factions read only");
        Reject(delegate { model.Dlcs.Clear(); }, typeof(NotSupportedException), "DLCs read only");
        Reject(delegate { pairs.Clear(); }, typeof(NotSupportedException), "pairs read only");
        Reject(delegate { pairs[0].Trials.Clear(); }, typeof(NotSupportedException), "trials read only");
    }
    private static void InputCoverage()
    {
        Check(new BalanceFaction(Names[0], 1, 1, 1, 1, 1).Field == 1, "minimum values");
        Check(new BalanceFaction(Names[0], 1000, 1000, 1000, 1000, 1000).Endurance == 1000, "maximum values");
        Reject(delegate { new BalanceFaction(null, 1, 1, 1, 1, 1); }, typeof(ArgumentNullException), "null name");
        foreach (string name in new string[] { "", " ", "starmound", "Other", "An" + "omaly" })
            Reject(delegate { new BalanceFaction(name, 1, 1, 1, 1, 1); }, typeof(ArgumentException), "invalid name");
        for (int field = 0; field < 5; field++)
        {
            foreach (int value in new int[] { Int32.MinValue, 0, 1001, Int32.MaxValue })
            {
                int[] values = { 1, 1, 1, 1, 1 }; values[field] = value;
                Reject(delegate { new BalanceFaction(Names[0], values[0], values[1], values[2], values[3], values[4]); }, typeof(ArgumentOutOfRangeException), "value range");
            }
        }
        Reject(delegate { new SixNation15PairMonteCarloModel(null, Dlcs); }, typeof(ArgumentNullException), "null factions");
        Reject(delegate { new SixNation15PairMonteCarloModel(MakeFactions(1), null); }, typeof(ArgumentNullException), "null DLCs");
        Reject(delegate { new SixNation15PairMonteCarloModel(new BalanceFaction[0], Dlcs); }, typeof(ArgumentException), "empty factions");
        Reject(delegate { List<BalanceFaction> f = MakeFactions(1); f.RemoveAt(0); new SixNation15PairMonteCarloModel(f, Dlcs); }, typeof(ArgumentException), "five factions");
        Reject(delegate { List<BalanceFaction> f = MakeFactions(1); f.Add(f[0]); new SixNation15PairMonteCarloModel(f, Dlcs); }, typeof(ArgumentException), "duplicate faction");
        Reject(delegate { List<BalanceFaction> f = MakeFactions(1); f[0] = null; new SixNation15PairMonteCarloModel(f, Dlcs); }, typeof(ArgumentException), "null faction");
        foreach (string invalid in new string[] { null, "", " ", "royalty", "An" + "omaly" })
            Reject(delegate { new SixNation15PairMonteCarloModel(MakeFactions(1), new string[] { invalid }); }, typeof(ArgumentException), "invalid DLC");
        Reject(delegate { new SixNation15PairMonteCarloModel(MakeFactions(1), new string[] { "Royalty", "Royalty" }); }, typeof(ArgumentException), "duplicate DLC");
    }
    private static void XmlCoverage()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) selected.Add(Dlcs[i]);
            List<BalanceFaction> factions = MakeFactions(mask % 2 == 0 ? 1 : 1000);
            string xml = new SixNation15PairMonteCarloModel(factions, selected).ToXml();
            SixNation15PairMonteCarloModel restored = SixNation15PairMonteCarloModel.FromXml(xml);
            Check(restored.ToXml() == xml, "exact round trip " + mask);
            Check(restored.Dlcs.Count == selected.Count && restored.Factions.Count == 6, "round trip counts");
            factions.Reverse(); selected.Reverse();
            Check(new SixNation15PairMonteCarloModel(factions, selected).ToXml() == xml, "canonical ordering");
        }
        string valid = new SixNation15PairMonteCarloModel(MakeFactions(100), Dlcs).ToXml();
        Reject(delegate { SixNation15PairMonteCarloModel.FromXml(null); }, typeof(ArgumentNullException), "null XML");
        Reject(delegate { SixNation15PairMonteCarloModel.FromXml(""); }, typeof(ArgumentException), "empty XML");
        Reject(delegate { SixNation15PairMonteCarloModel.FromXml(new string('x', 65537)); }, typeof(ArgumentException), "oversized XML");
        RejectXml(ReplaceFirst(valid, "field=\"100\"", "field=\"101\""), "digest mismatch");
        string[] before = { "version=\"1\"", "<dlcs>", "<factions>", "<faction ", "field=\"100\"", "field=\"100\"", "defense=\"100\"", "siege=\"100\"", "supply=\"100\"", "endurance=\"100\"", "name=\"Biotech\"", "<dlc name=\"Biotech\" />", "<factions>", "name=\"Forge\"", "<dlcs>", "</factions>", "<faction " };
        string[] after = { "version=\"2\"", "<dlcs extra=\"x\">", "<factions extra=\"x\">", "<faction extra=\"x\" ", "field=\"0\"", "field=\"0100\"", "defense=\"1001\"", "siege=\"-1\"", "supply=\"\"", "endurance=\"abc\"", "name=\"An" + "omaly\"", "<dlc name=\"Biotech\" /><dlc name=\"Biotech\" />", "<factions><unexpected />", "name=\"Irontree\"", "<dlcs><!--injected-->", "<unexpected /></factions>", "<faction xmlns=\"urn:bad\" " };
        for (int i = 0; i < before.Length; i++) RejectXml(Rehash(ReplaceFirst(valid, before[i], after[i])), "rehashed mutation " + i);
        RejectXml(valid.Replace("<snapshot ", "<snapshot extra=\"x\" "), "unknown root attribute");
        RejectXml(valid + "<!--extra-->", "trailing comment");
        RejectXml("<!DOCTYPE snapshot [<!ENTITY x SYSTEM 'file:///C:/test'>]>" + valid, "external DTD");
        RejectXml("<!DOCTYPE snapshot [<!ENTITY x 'value'>]>" + valid, "internal DTD");
        string changed = Rehash(ReplaceFirst(valid, "field=\"100\"", "field=\"101\""));
        Check(SixNation15PairMonteCarloModel.FromXml(changed).ToXml() == changed, "valid rehashed change is not authenticated");
    }
    public static int Main()
    {
        try { TrialCoverage(); InputCoverage(); XmlCoverage(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Batch 217b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
