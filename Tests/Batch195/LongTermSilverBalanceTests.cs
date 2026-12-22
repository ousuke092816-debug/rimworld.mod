using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class LongTermSilverBalanceTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool value, string name)
    {
        if (value) { passed++; }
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
    private static SilverYear Year(int year, long t, long d, long ci, long cc, long s, long p, long oi, long oc)
    { return new SilverYear(year, t, d, ci, cc, s, p, oi, oc); }
    private static List<SilverYear> Years(int count)
    {
        List<SilverYear> result = new List<SilverYear>();
        for (int i = 1; i <= count; i++) result.Add(Year(i, 0, 0, 0, 0, 0, 0, 0, 0));
        return result;
    }
    private static LongTermSilverBalanceModel Model(long initial, decimal growth, long limit, IEnumerable<string> dlcs, IEnumerable<SilverYear> years)
    { return new LongTermSilverBalanceModel(initial, growth, limit, dlcs, years); }
    private static string[] AllDlcs() { return new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" }; }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf(" sha256=\"", StringComparison.Ordinal);
        int end = xml.IndexOf('"', start + 9);
        string plain = xml.Remove(start, end - start + 1);
        byte[] bytes;
        using (SHA256 hash = SHA256.Create()) bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(plain));
        StringBuilder digest = new StringBuilder();
        foreach (byte b in bytes) digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return plain.Insert(start, " sha256=\"" + digest.ToString() + "\"");
    }
    private static void RejectMutation(string xml, string before, string after, string name)
    {
        Check(xml.Contains(before), name + " fixture");
        string changed = xml.Replace(before, after);
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        using (StringReader input = new StringReader(changed))
        using (XmlReader reader = XmlReader.Create(input, settings))
        {
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            document.Load(reader);
        }
        Check(true, name + " well-formed XML");
        Reject(delegate { LongTermSilverBalanceModel.FromXml(Rehash(changed)); }, name);
    }
    public static int Main()
    {
        List<SilverYear> ledger = Years(10);
        ledger[0] = Year(1, 10, 20, 30, 4, 40, 6, 5, 3);
        ledger[1] = Year(2, 7, 0, 0, 0, 0, 0, 0, 0);
        string[] dlcs = AllDlcs();
        LongTermSilverBalanceModel model = Model(100, 20m, 150, dlcs, ledger);
        Check(ledger[0].Income == 95 && ledger[0].Expense == 23, "annual flow components");
        Check(model.TotalIncome == 95 && model.TotalExpense == 30 && model.FinalBalance == 165, "ledger totals");
        Check(model.Diagnostics[0].OpeningBalance == 100 && model.Diagnostics[0].ClosingBalance == 172 && model.Diagnostics[0].NetFlow == 72, "first diagnostic");
        Check(model.Diagnostics[0].GrowthRateDefined && model.Diagnostics[0].GrowthPercent == 72m && model.Diagnostics[0].GrowthLimitExceeded && model.Diagnostics[0].BalanceLimitExceeded, "positive growth signals");
        Check(model.Diagnostics[1].OpeningBalance == 172 && model.Diagnostics[1].ClosingBalance == 165 && model.Diagnostics[1].NetFlow == -7 && !model.Diagnostics[1].GrowthLimitExceeded, "negative growth");
        Check(model.Diagnostics[9].NetFlow == 0 && !model.Diagnostics[9].GrowthLimitExceeded, "zero flow");
        Check(model.Expansions.Count == 4 && model.Expansions[0] == "Biotech" && model.Expansions[1] == "Ideology" && model.Expansions[2] == "Odyssey" && model.Expansions[3] == "Royalty", "expansion order");
        dlcs[0] = "changed"; ledger.Clear();
        Check(model.Expansions.Count == 4 && model.Years.Count == 10 && model.FinalBalance == 165, "defensive copies");
        try { ((IList<SilverYear>)model.Years).Add(Year(11, 0, 0, 0, 0, 0, 0, 0, 0)); Check(false, "readonly years"); }
        catch (NotSupportedException) { Check(true, "readonly years"); }
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> subset = new List<string>(); string[] names = AllDlcs();
            for (int i = 0; i < names.Length; i++) if ((mask & (1 << i)) != 0) subset.Add(names[i]);
            LongTermSilverBalanceModel item = Model(0, 0, 0, subset, Years(10));
            Check(item.Expansions.Count == subset.Count && LongTermSilverBalanceModel.FromXml(item.ToXml()).ToXml() == item.ToXml(), "DLC subset " + mask);
        }
        for (int n = 10; n <= 30; n++) Check(Model(0, 0, 0, new string[0], Years(n)).Years.Count == n, "duration " + n);
        List<SilverYear> zero = Years(10); zero[0] = Year(1, 0, 1, 0, 0, 0, 0, 0, 0);
        LongTermSilverBalanceModel z = Model(0, 10000, 1, new string[0], zero);
        Check(!z.Diagnostics[0].GrowthRateDefined && z.Diagnostics[0].GrowthPercent == 0 && z.Diagnostics[0].GrowthLimitExceeded && !z.Diagnostics[0].BalanceLimitExceeded, "zero opening positive closing");
        LongTermSilverBalanceModel empty = Model(0, 0, 0, new string[0], Years(10));
        Check(!empty.Diagnostics[0].GrowthRateDefined && !empty.Diagnostics[0].GrowthLimitExceeded && !empty.Diagnostics[0].BalanceLimitExceeded, "zero opening zero closing");
        List<SilverYear> threshold = Years(10); threshold[0] = Year(1, 0, 20, 0, 0, 0, 0, 0, 0);
        LongTermSilverBalanceModel equal = Model(100, 20, 120, new string[0], threshold);
        Check(equal.Diagnostics[0].GrowthPercent == 20 && !equal.Diagnostics[0].GrowthLimitExceeded && !equal.Diagnostics[0].BalanceLimitExceeded, "equal thresholds");
        Check(Model(LongTermSilverBalanceModel.MaximumAmount, 10000, LongTermSilverBalanceModel.MaximumAmount, new string[0], Years(30)).FinalBalance == LongTermSilverBalanceModel.MaximumAmount, "upper boundaries");
        Check(Year(30, LongTermSilverBalanceModel.MaximumAmount, 0, 0, 0, 0, 0, 0, 0).Expense == LongTermSilverBalanceModel.MaximumAmount, "upper annual amount");
        Reject(delegate { Year(0, 0, 0, 0, 0, 0, 0, 0, 0); }, "year zero");
        Reject(delegate { Year(31, 0, 0, 0, 0, 0, 0, 0, 0); }, "year 31");
        for (int i = 0; i < 8; i++)
        {
            int index = i;
            foreach (long invalid in new long[] { -1, LongTermSilverBalanceModel.MaximumAmount + 1 })
            {
                long bad = invalid;
                Reject(delegate { long[] a = new long[8]; a[index] = bad; Year(1, a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7]); }, "annual amount " + index + ":" + bad);
            }
        }
        Reject(delegate { Model(-1, 0, 0, AllDlcs(), Years(10)); }, "negative initial");
        Reject(delegate { Model(LongTermSilverBalanceModel.MaximumAmount + 1, 0, 0, AllDlcs(), Years(10)); }, "large initial");
        Reject(delegate { Model(0, -0.01m, 0, AllDlcs(), Years(10)); }, "negative growth limit");
        Reject(delegate { Model(0, 10000.01m, 0, AllDlcs(), Years(10)); }, "large growth limit");
        Reject(delegate { Model(0, 0, -1, AllDlcs(), Years(10)); }, "negative balance limit");
        Reject(delegate { Model(0, 0, LongTermSilverBalanceModel.MaximumAmount + 1, AllDlcs(), Years(10)); }, "large balance limit");
        Reject(delegate { Model(0, 0, 0, null, Years(10)); }, "null expansions");
        Reject(delegate { Model(0, 0, 0, AllDlcs(), null); }, "null years");
        foreach (string invalid in new string[] { null, "", " ", "royalty", "An" + "omaly" })
        { string value = invalid; Reject(delegate { Model(0, 0, 0, new string[] { value }, Years(10)); }, "invalid expansion"); }
        Reject(delegate { Model(0, 0, 0, new string[] { "Royalty", "Royalty" }, Years(10)); }, "duplicate expansion");
        Reject(delegate { Model(0, 0, 0, AllDlcs(), Years(0)); }, "empty years");
        Reject(delegate { Model(0, 0, 0, AllDlcs(), Years(9)); }, "nine years");
        List<SilverYear> tooMany = Years(30); tooMany.Add(tooMany[29]);
        Reject(delegate { Model(0, 0, 0, AllDlcs(), tooMany); }, "31 years");
        List<SilverYear> dup = Years(10); dup[1] = dup[0];
        Reject(delegate { Model(0, 0, 0, AllDlcs(), dup); }, "duplicate year");
        List<SilverYear> gap = Years(10); gap[1] = Year(3, 0, 0, 0, 0, 0, 0, 0, 0);
        Reject(delegate { Model(0, 0, 0, AllDlcs(), gap); }, "missing year");
        List<SilverYear> missing = Years(10); missing[3] = null;
        Reject(delegate { Model(0, 0, 0, AllDlcs(), missing); }, "null year");
        List<SilverYear> below = Years(10); below[0] = Year(1, 1, 0, 0, 0, 0, 0, 0, 0);
        Reject(delegate { Model(0, 0, 0, AllDlcs(), below); }, "negative closing");
        Reject(delegate { Model(LongTermSilverBalanceModel.MaximumAmount, 0, 0, AllDlcs(), zero); }, "excess closing");
        string xml = model.ToXml();
        Check(Rehash(xml) == xml, "independently recalculated digest matches valid XML");
        LongTermSilverBalanceModel parsed = LongTermSilverBalanceModel.FromXml(xml);
        Check(parsed.ToXml() == xml && parsed.Digest == model.Digest, "exact XML and digest roundtrip");
        Check(parsed.InitialBalance == model.InitialBalance && parsed.AnnualGrowthLimitPercent == model.AnnualGrowthLimitPercent && parsed.BalanceLimit == model.BalanceLimit && parsed.TotalIncome == model.TotalIncome && parsed.TotalExpense == model.TotalExpense && parsed.FinalBalance == model.FinalBalance, "roundtrip ledger fields");
        for (int i = 0; i < model.Years.Count; i++)
        {
            SilverYear a = model.Years[i], b = parsed.Years[i];
            SilverYearDiagnostic x = model.Diagnostics[i], y = parsed.Diagnostics[i];
            Check(a.Year == b.Year && a.TerminalCost == b.TerminalCost && a.DividendIncome == b.DividendIncome && a.CultureIncome == b.CultureIncome && a.CultureCost == b.CultureCost && a.TradeSales == b.TradeSales && a.TradePurchases == b.TradePurchases && a.OtherIncome == b.OtherIncome && a.OtherCost == b.OtherCost, "roundtrip year " + i);
            Check(x.Year == y.Year && x.OpeningBalance == y.OpeningBalance && x.ClosingBalance == y.ClosingBalance && x.NetFlow == y.NetFlow && x.GrowthRateDefined == y.GrowthRateDefined && x.GrowthPercent == y.GrowthPercent && x.GrowthLimitExceeded == y.GrowthLimitExceeded && x.BalanceLimitExceeded == y.BalanceLimitExceeded, "roundtrip diagnostic " + i);
        }
        for (int i = 0; i < model.Expansions.Count; i++) Check(model.Expansions[i] == parsed.Expansions[i], "roundtrip expansion " + i);
        Reject(delegate { LongTermSilverBalanceModel.FromXml(null); }, "null XML");
        Reject(delegate { LongTermSilverBalanceModel.FromXml(""); }, "empty XML");
        Reject(delegate { LongTermSilverBalanceModel.FromXml(new string(' ', 100001)); }, "oversized XML");
        Reject(delegate { LongTermSilverBalanceModel.FromXml(xml.Replace("initial=\"100\"", "initial=\"101\"")); }, "digest mismatch");
        Reject(delegate { LongTermSilverBalanceModel.FromXml("<!DOCTYPE silverLedger [<!ENTITY x 'bad'>]>" + xml); }, "DTD injection");
        RejectMutation(xml, "version=\"1\"", "version=\"2\"", "unsupported version");
        RejectMutation(xml, "initial=\"100\"", "initial=\"-1\"", "invalid integer");
        RejectMutation(xml, "growthLimit=\"20\"", "growthLimit=\"10001\"", "invalid growth");
        RejectMutation(xml, "balanceLimit=\"150\"", "balanceLimit=\"1000000000001\"", "invalid balance limit");
        RejectMutation(xml, "version=\"1\"", "version=\"1\" extra=\"x\"", "extra root attribute");
        RejectMutation(xml, " terminalCost=\"10\"", "", "missing year attribute");
        RejectMutation(xml, "terminalCost=\"10\"", "terminalCost=\"1000000000001\"", "invalid year amount");
        RejectMutation(xml, "number=\"2\"", "number=\"1\"", "duplicate XML year");
        RejectMutation(xml, "name=\"Biotech\"", "name=\"Royalty\"", "duplicate XML expansion");
        RejectMutation(xml, "name=\"Biotech\"", "name=\"An" + "omaly\"", "unsupported XML expansion");
        RejectMutation(xml, "<expansions>", "<expansions extra=\"x\">", "section attribute");
        RejectMutation(xml, "<years>", "<other /><years>", "extra section");
        RejectMutation(xml, "<year number=\"1\"", "<bad number=\"1\"", "year element name");
        RejectMutation(xml, "name=\"Biotech\" />", "name=\"Biotech\">text</expansion>", "expansion text");
        RejectMutation(xml, "</years>", "<extra /></years>", "extra element");
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
