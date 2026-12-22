using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class Batch166Tests
{
    private static int passed, failed;
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static void Check(bool result, string label)
    {
        if (result) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject<T>(Action action, string label) where T : Exception
    {
        try { action(); failed++; Console.WriteLine("FAIL: " + label + " (accepted)"); }
        catch (T) { passed++; }
        catch (Exception ex) { failed++; Console.WriteLine("FAIL: " + label + " (" + ex.GetType().Name + ")"); }
    }
    private static SixNationTreatyAndCouncilBalanceModel New(long silver, int goodwill)
    {
        return new SixNationTreatyAndCouncilBalanceModel(silver, new int[] { goodwill, goodwill, goodwill, goodwill, goodwill, goodwill });
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<balance", StringComparison.Ordinal);
        int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string body = xml.Substring(start, end - start);
        using (SHA256 sha = SHA256.Create())
        {
            StringBuilder hash = new StringBuilder();
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(body))) hash.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return "<snapshot digest=\"" + hash + "\">" + body + "</snapshot>";
        }
    }
    private static string ReplaceOnce(string input, string before, string after)
    {
        int index = input.IndexOf(before, StringComparison.Ordinal);
        if (index < 0) throw new InvalidOperationException("Missing mutation target: " + before);
        return input.Substring(0, index) + after + input.Substring(index + before.Length);
    }
    private static void RejectXml(string xml, string label)
    {
        Reject<Exception>(delegate { SixNationTreatyAndCouncilBalanceModel.FromXml(xml); }, label);
    }
    private static void TestConstructionAndValidation()
    {
        Reject<ArgumentOutOfRangeException>(delegate { New(-1, 0); }, "negative silver");
        Reject<ArgumentNullException>(delegate { new SixNationTreatyAndCouncilBalanceModel(0, null); }, "null goodwill");
        Reject<ArgumentException>(delegate { new SixNationTreatyAndCouncilBalanceModel(0, new int[0]); }, "empty goodwill");
        Reject<ArgumentException>(delegate { new SixNationTreatyAndCouncilBalanceModel(0, new int[5]); }, "five goodwill values");
        Reject<ArgumentException>(delegate { new SixNationTreatyAndCouncilBalanceModel(0, new int[7]); }, "seven goodwill values");
        Reject<ArgumentOutOfRangeException>(delegate { New(0, -101); }, "goodwill below range");
        Reject<ArgumentOutOfRangeException>(delegate { New(0, 101); }, "goodwill above range");
        Check(New(0, -100).Goodwill(Names[0]) == -100, "minimum goodwill");
        Check(New(long.MaxValue, 100).Silver == long.MaxValue, "maximum silver");
        Check(New(0, 100).Goodwill(Names[5]) == 100, "maximum goodwill");
        SixNationTreatyAndCouncilBalanceModel model = New(10000, 0);
        Reject<ArgumentNullException>(delegate { model.Goodwill(null); }, "null nation");
        Reject<ArgumentException>(delegate { model.Goodwill(""); }, "empty nation");
        Reject<ArgumentException>(delegate { model.Sign("Ano" + "maly", BalanceTreaty.Trade, true, 0); }, "excluded DLC input");
        Reject<ArgumentException>(delegate { model.Sign("starmound", BalanceTreaty.Trade, true, 0); }, "case-sensitive nation");
        Reject<ArgumentOutOfRangeException>(delegate { model.Sign(Names[0], (BalanceTreaty)(-1), true, 0); }, "negative treaty");
        Reject<ArgumentOutOfRangeException>(delegate { model.HasTreaty(Names[0], (BalanceTreaty)3); }, "high treaty");
        Reject<ArgumentOutOfRangeException>(delegate { model.Convene((BalanceDecree)(-1), 0); }, "negative decree");
        Reject<ArgumentOutOfRangeException>(delegate { model.Convene((BalanceDecree)4, 0); }, "high decree");
        Reject<ArgumentOutOfRangeException>(delegate { model.Sign(Names[0], BalanceTreaty.Trade, true, -1); }, "negative day");
        Reject<InvalidOperationException>(delegate { model.ClaimDividend(0); }, "dividend without trade");
        Reject<InvalidOperationException>(delegate { model.Sign(Names[0], BalanceTreaty.Trade, false, 0); }, "insufficient goodwill");
        Reject<InvalidOperationException>(delegate { New(119, 0).Sign(Names[0], BalanceTreaty.Trade, true, 0); }, "insufficient silver");
        Check(model.EventCount == 0 && model.Silver == 10000 && model.Day == 0, "failed actions are atomic");
        Reject<NotSupportedException>(delegate { SixNationTreatyAndCouncilBalanceModel.Nations[0] = "bad"; }, "nation list immutable");
        Check(SixNationTreatyAndCouncilBalanceModel.Nations.Count == 6, "six nations");
    }
    private static void TestTreaties()
    {
        int[] thresholds = { 25, 40, 60 }, costs = { 120, 150, 220 }, gains = { 5, 8, 10 };
        for (int t = 0; t < 3; t++)
        {
            int index = t;
            SixNationTreatyAndCouncilBalanceModel below = New(costs[t], thresholds[t] - 1);
            Reject<InvalidOperationException>(delegate { below.Sign(Names[0], (BalanceTreaty)index, false, 0); }, "threshold minus one " + t);
            below.Sign(Names[0], (BalanceTreaty)t, true, 0);
            Check(below.Silver == 0 && below.TotalCharterFees == costs[t], "fee and exact funds " + t);
            Check(below.Goodwill(Names[0]) == thresholds[t] - 1 + gains[t], "treaty goodwill gain " + t);
            SixNationTreatyAndCouncilBalanceModel exact = New(0, thresholds[t]);
            exact.Sign(Names[0], (BalanceTreaty)t, false, 0);
            Check(exact.TotalCharterFees == 0 && exact.Silver == 0, "threshold accepted free " + t);
            SixNationTreatyAndCouncilBalanceModel capped = New(0, 100);
            capped.Sign(Names[0], (BalanceTreaty)t, false, 0);
            Check(capped.Goodwill(Names[0]) == 100, "treaty goodwill cap " + t);
        }
        SixNationTreatyAndCouncilBalanceModel model = New(10000, 0);
        for (int n = 0; n < 6; n++) for (int t = 0; t < 3; t++)
        {
            int nation = n, kind = t;
            model.Sign(Names[n], (BalanceTreaty)t, true, 1);
            Check(model.HasTreaty(Names[n], (BalanceTreaty)t), "signed slot " + n + "/" + t);
            Reject<InvalidOperationException>(delegate { model.Sign(Names[nation], (BalanceTreaty)kind, true, 1); }, "duplicate slot " + n + "/" + t);
        }
        Check(model.SignedTreaties == 18 && model.TradeTreaties == 6 && model.EventCount == 18, "all 18 slots");
        Check(model.TotalCharterFees == 2940 && model.Silver == 7060, "all fees conserved");
        Reject<ArgumentOutOfRangeException>(delegate { model.Convene(BalanceDecree.TradeCharter, 0); }, "day monotonicity");
    }
    private static void TestDividendsAndCouncil()
    {
        for (int count = 1; count <= 6; count++)
        {
            SixNationTreatyAndCouncilBalanceModel model = New(0, 100);
            for (int i = 0; i < count; i++) model.Sign(Names[i], BalanceTreaty.Trade, false, 0);
            BalanceDividend d = model.ClaimDividend(0);
            int sum = 0;
            foreach (int stack in d.Stacks) { sum += stack; Check(stack > 0 && stack <= 500, "stack bounds " + count); }
            Check(d.Amount == count * 140 && sum == d.Amount, "dividend amount " + count);
            Check(d.Stacks.Count == (d.Amount + 499) / 500, "minimal stack count " + count);
            Check(model.Silver == d.Amount && model.TotalDividendSilver == d.Amount && model.LastDividendDay == 0, "dividend accounting " + count);
            Reject<NotSupportedException>(delegate { d.Stacks[0] = 1; }, "stack list immutable " + count);
            Reject<InvalidOperationException>(delegate { model.ClaimDividend(9); }, "dividend cooldown " + count);
            Check(model.ClaimDividend(10).Amount == count * 140 && model.LastDividendDay == 10, "dividend cooldown boundary " + count);
        }
        SixNationTreatyAndCouncilBalanceModel m = New(0, 0);
        BalanceCouncilOutcome a = m.Convene(BalanceDecree.TradeCharter, 0);
        Check(a.Decree == BalanceDecree.TradeCharter && a.Silver == 320 && a.GoodwillPerNation == 3, "trade charter outcome");
        Reject<InvalidOperationException>(delegate { m.Convene(BalanceDecree.SwarmContainment, 14); }, "council cooldown");
        BalanceCouncilOutcome b = m.Convene(BalanceDecree.SwarmContainment, 15);
        Check(b.Steel == 60 && b.Components == 2 && b.SiegeSeverityReduction == 1 && b.Silver == 0, "containment outcome");
        BalanceCouncilOutcome c = m.Convene(BalanceDecree.HeritageCharter, 30);
        Check(c.TreatyHope && c.GoodwillPerNation == 5 && c.Silver == 0, "heritage outcome");
        BalanceCouncilOutcome d2 = m.Convene(BalanceDecree.FrontierRelief, 45);
        Check(d2.Medicine == 8 && d2.Meals == 12 && d2.GoodwillPerNation == 3, "relief outcome");
        Check(m.Silver == 320 && m.TotalCouncilSilver == 320 && m.LastCouncilDay == 45, "council accounting");
        for (int i = 0; i < 6; i++) Check(m.Goodwill(Names[i]) == 11, "council goodwill " + i);
        SixNationTreatyAndCouncilBalanceModel cap = New(0, 99); cap.Convene(BalanceDecree.HeritageCharter, 0);
        Check(cap.Goodwill(Names[0]) == 100, "council cap");
        SixNationTreatyAndCouncilBalanceModel overflow = New(long.MaxValue, 100);
        overflow.Sign(Names[0], BalanceTreaty.Trade, false, 0);
        Reject<OverflowException>(delegate { overflow.ClaimDividend(0); }, "dividend overflow");
        Reject<OverflowException>(delegate { overflow.Convene(BalanceDecree.TradeCharter, 0); }, "council overflow");
        Check(overflow.EventCount == 1 && overflow.Silver == long.MaxValue && overflow.Goodwill(Names[0]) == 100, "overflow atomicity");
    }
    private static void TestXml()
    {
        SixNationTreatyAndCouncilBalanceModel m = New(1000, 0);
        m.Sign(Names[0], BalanceTreaty.Trade, true, 0);
        m.ClaimDividend(0);
        m.Convene(BalanceDecree.TradeCharter, 0);
        m.Convene(BalanceDecree.HeritageCharter, 15);
        string xml = m.ToXml();
        SixNationTreatyAndCouncilBalanceModel copy = SixNationTreatyAndCouncilBalanceModel.FromXml(xml);
        Check(copy.ToXml() == xml && copy.Digest == m.Digest, "exact XML round trip");
        Check(copy.Silver == m.Silver && copy.TotalDividendSilver == m.TotalDividendSilver && copy.TotalCouncilSilver == m.TotalCouncilSilver && copy.TotalCharterFees == m.TotalCharterFees, "round-trip balances");
        Check(copy.Day == m.Day && copy.EventCount == m.EventCount && copy.LastCouncilDay == m.LastCouncilDay && copy.LastDividendDay == m.LastDividendDay, "round-trip timeline");
        for (int n = 0; n < 6; n++)
        {
            Check(copy.Goodwill(Names[n]) == m.Goodwill(Names[n]), "round-trip goodwill " + n);
            for (int t = 0; t < 3; t++) Check(copy.HasTreaty(Names[n], (BalanceTreaty)t) == m.HasTreaty(Names[n], (BalanceTreaty)t), "round-trip treaty " + n + "/" + t);
        }
        Check(SixNationTreatyAndCouncilBalanceModel.FromXml(New(0, -100).ToXml()).ToXml() == New(0, -100).ToXml(), "empty event XML round trip");
        SixNationTreatyAndCouncilBalanceModel full = New(0, 100);
        for (int n = 0; n < 6; n++) for (int t = 0; t < 3; t++) full.Sign(Names[n], (BalanceTreaty)t, false, 0);
        full.ClaimDividend(0);
        for (int i = 0; i < 4; i++) full.Convene((BalanceDecree)i, i * 15);
        full.ClaimDividend(45);
        string fullXml = full.ToXml();
        SixNationTreatyAndCouncilBalanceModel fullCopy = SixNationTreatyAndCouncilBalanceModel.FromXml(fullXml);
        Check(fullCopy.ToXml() == fullXml && fullCopy.Digest == full.Digest, "full history exact XML round trip");
        Check(fullCopy.SignedTreaties == 18 && fullCopy.TradeTreaties == 6 && fullCopy.EventCount == 24, "full history replay");
        Check(fullCopy.Silver == full.Silver && fullCopy.TotalCouncilSilver == full.TotalCouncilSilver && fullCopy.TotalDividendSilver == full.TotalDividendSilver, "full history balances");
        for (int n = 0; n < 6; n++)
        {
            Check(fullCopy.Goodwill(Names[n]) == full.Goodwill(Names[n]), "full history goodwill " + n);
            for (int t = 0; t < 3; t++) Check(fullCopy.HasTreaty(Names[n], (BalanceTreaty)t), "full history treaty " + n + "/" + t);
        }
        full.ClaimDividend(55); fullCopy.ClaimDividend(55);
        Check(fullCopy.ToXml() == full.ToXml(), "round-trip deterministic continuation");
        Reject<ArgumentNullException>(delegate { SixNationTreatyAndCouncilBalanceModel.FromXml(null); }, "null XML");
        Reject<ArgumentException>(delegate { SixNationTreatyAndCouncilBalanceModel.FromXml(""); }, "empty XML");
        Reject<ArgumentException>(delegate { SixNationTreatyAndCouncilBalanceModel.FromXml(new string('x', 16000001)); }, "oversize XML");
        RejectXml(ReplaceOnce(xml, "silver=\"1000\"", "silver=\"1001\""), "stale digest");
        RejectXml(ReplaceOnce(xml, "<snapshot ", "<!DOCTYPE snapshot [<!ENTITY x 'x'>]><snapshot "), "DTD injection");
        RejectXml(ReplaceOnce(xml, "<snapshot ", "<snapshot extra=\"x\" "), "unexpected root attribute");
        RejectXml(Rehash(ReplaceOnce(xml, "version=\"1\"", "version=\"2\"")), "version with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, "silver=\"1000\"", "silver=\"-1\"")), "negative silver with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, "g0=\"0\"", "g0=\"101\"")), "goodwill range with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, "g0=\"0\"", "g0=\"00\"")), "noncanonical number with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, "version=\"1\"", "version=\"1\" extra=\"x\"")), "extra attribute with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, " type=\"sign\"", " type=\"unknown\"")), "unknown event with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, "nation=\"Starmound\"", "nation=\"\"")), "empty nation with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, "nation=\"Starmound\"", "nation=\"Ano" + "maly\"")), "excluded input with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, "treaty=\"0\"", "treaty=\"3\"")), "invalid treaty with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, "pay=\"1\"", "pay=\"2\"")), "invalid payment with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, "pay=\"1\"", "pay=\"0\"")), "unpaid treaty with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, "decree=\"0\"", "decree=\"4\"")), "invalid decree with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, "day=\"15\"", "day=\"14\"")), "council cooldown with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, "day=\"15\"", "day=\"-1\"")), "nonmonotonic event with recalculated digest");
        string sign = "<event type=\"sign\" day=\"0\" nation=\"Starmound\" treaty=\"0\" pay=\"1\" />";
        RejectXml(Rehash(ReplaceOnce(xml, sign, sign + sign)), "duplicate event with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, sign, "<unknown />")), "unknown element with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, sign, sign.Replace(" />", "><nested /></event>"))), "nested element with recalculated digest");
        RejectXml(Rehash(ReplaceOnce(xml, sign, sign.Replace(" />", ">text</event>"))), "event text with recalculated digest");
    }
    public static int Main()
    {
        try { TestConstructionAndValidation(); TestTreaties(); TestDividendsAndCouncil(); TestXml(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 166b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
