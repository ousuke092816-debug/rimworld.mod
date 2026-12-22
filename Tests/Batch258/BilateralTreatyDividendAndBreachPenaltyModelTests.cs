using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class BilateralTreatyDividendAndBreachPenaltyModelTests
{
    private static int passed, failed;
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Goods = { "INH_Good_StarmoundTablet", "INH_Good_IrontreeSap", "INH_Good_ForgeIron", "INH_Good_WhitecrownTextile", "INH_Good_TideringSalt", "INH_Good_SkymarkLens" };
    private static void Check(bool value, string label)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject<T>(Action action, string label) where T : Exception
    {
        try { action(); Check(false, label + " (accepted)"); }
        catch (T) { Check(true, label); }
        catch (Exception e) { Check(false, label + " (" + e.GetType().Name + ")"); }
    }
    private static BilateralTreatyDividendAndBreachPenaltyModel Empty()
    { return new BilateralTreatyDividendAndBreachPenaltyModel(new string[0]); }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null;
        XmlDocument d = new XmlDocument(); d.XmlResolver = null;
        using (StringReader input = new StringReader(xml)) using (XmlReader r = XmlReader.Create(input, s)) d.Load(r);
        return d;
    }
    private static string Redigest(XmlDocument d)
    {
        string state = d.DocumentElement.FirstChild.OuterXml;
        StringBuilder hex = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(state))) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        d.DocumentElement.SetAttribute("digest", hex.ToString());
        return d.OuterXml;
    }
    private static void Mutate(string xml, Action<XmlDocument> change, string label)
    {
        XmlDocument d = Parse(xml); change(d); string altered = Redigest(d);
        Reject<Exception>(delegate { BilateralTreatyDividendAndBreachPenaltyModel.Deserialize(altered); }, label);
    }
    private static XmlElement Event(XmlDocument d, int i) { return (XmlElement)d.GetElementsByTagName("event")[i]; }
    private static void MainTests()
    {
        BilateralTreatyDividendAndBreachPenaltyModel initial = Empty();
        Check(initial.Day == 0 && initial.LastDividendDay == -1 && initial.DividendClaims == 0, "initial counters");
        Check(initial.ActiveTradeCompacts == 0 && !initial.CanClaimDividend(0), "initial dividend");
        Check(BilateralTreatyDividendAndBreachPenaltyModel.Nations.Count == 6, "nation count");
        for (int n = 0; n < Names.Length; n++)
        {
            Check(BilateralTreatyDividendAndBreachPenaltyModel.Nations[n] == Names[n], "nation order " + n);
            for (int k = 0; k < 3; k++)
            {
                string nation = Names[n]; BilateralTreatyType kind = (BilateralTreatyType)k;
                BilateralTreatyDividendAndBreachPenaltyModel signed = initial.Sign(nation, kind, 0);
                Check(!initial.IsSigned(nation, kind) && signed.IsSigned(nation, kind) && signed.IsActive(nation, kind), "sign immutable " + n + "/" + k);
                BilateralTreatyDividendAndBreachPenaltyModel broken = signed.Breach(nation, kind, 1);
                Check(!signed.AtWar(nation) && broken.AtWar(nation) && broken.IsBreached(nation, kind) && !broken.IsActive(nation, kind), "breach " + n + "/" + k);
                Check(broken.Relation(nation) == -20 && broken.Trust(nation) == -30 && broken.CooldownUntilDay(nation, kind) == 31, "penalty " + n + "/" + k);
                Reject<InvalidOperationException>(delegate { broken.Restore(nation, kind, 31); }, "restore during war");
                BilateralTreatyDividendAndBreachPenaltyModel peace = broken.Ceasefire(nation, 2);
                Reject<InvalidOperationException>(delegate { peace.Restore(nation, kind, 30); }, "restore before cooldown");
                BilateralTreatyDividendAndBreachPenaltyModel restored = peace.Restore(nation, kind, 31);
                Check(restored.IsActive(nation, kind) && !restored.IsBreached(nation, kind) && restored.CooldownUntilDay(nation, kind) == 0 && restored.Relation(nation) == -20 && restored.Trust(nation) == -30, "restore " + n + "/" + k);
                string serialized = restored.Serialize();
                Check(BilateralTreatyDividendAndBreachPenaltyModel.Deserialize(serialized).Serialize() == serialized, "roundtrip " + n + "/" + k);
            }
        }
        BilateralTreatyDividendAndBreachPenaltyModel all = initial;
        for (int i = 0; i < 6; i++)
        {
            all = all.Sign(Names[i], BilateralTreatyType.TradeCompact, 0);
            int total = (i + 1) * 140;
            IList<int> stacks = all.DividendSilverStacks(0);
            Check(stacks.Count == (total + 499) / 500 && stacks[0] == Math.Min(500, total) && (stacks.Count == 1 || stacks[1] == total - 500), "stacks " + (i + 1));
            Check(all.DividendSpecialtyGoods(0).Count == i + 1 && all.DividendSpecialtyGoods(0)[i] == Goods[i], "goods " + i);
        }
        Check(all.ActiveTradeCompacts == 6, "six active");
        BilateralTreatyDividendAndBreachPenaltyModel claimed = all.ClaimDividend(0);
        Check(all.DividendClaims == 0 && claimed.DividendClaims == 1 && claimed.LastDividendDay == 0, "claim immutable");
        Check(!claimed.CanClaimDividend(9) && claimed.CanClaimDividend(10), "dividend interval");
        Reject<InvalidOperationException>(delegate { claimed.ClaimDividend(9); }, "early claim");
        Check(claimed.ClaimDividend(10).DividendClaims == 2, "claim exact interval");
        BilateralTreatyDividendAndBreachPenaltyModel war = all.Sign(Names[0], BilateralTreatyType.MutualDefensePact, 0).Breach(Names[0], BilateralTreatyType.MutualDefensePact, 0);
        Check(war.IsSigned(Names[0], BilateralTreatyType.TradeCompact) && !war.IsActive(Names[0], BilateralTreatyType.TradeCompact) && war.ActiveTradeCompacts == 5 && war.DividendSpecialtyGoods(0)[0] == Goods[1], "war suspends trade");
        Check(war.Ceasefire(Names[0], 0).IsActive(Names[0], BilateralTreatyType.TradeCompact), "ceasefire resumes other treaty");
        BilateralTreatyDividendAndBreachPenaltyModel repeated = initial.Sign(Names[0], BilateralTreatyType.TradeCompact, 0);
        for (int i = 0; i < 6; i++) { int day = i * 30; repeated = repeated.Breach(Names[0], BilateralTreatyType.TradeCompact, day).Ceasefire(Names[0], day).Restore(Names[0], BilateralTreatyType.TradeCompact, day + 30); }
        Check(repeated.Relation(Names[0]) == -100 && repeated.Trust(Names[0]) == -100, "penalty floor");
        Reject<ArgumentNullException>(delegate { new BilateralTreatyDividendAndBreachPenaltyModel(null); }, "null DLC list");
        Reject<ArgumentNullException>(delegate { new BilateralTreatyDividendAndBreachPenaltyModel(new string[] { null }); }, "null DLC");
        Reject<ArgumentException>(delegate { new BilateralTreatyDividendAndBreachPenaltyModel(new string[] { "Anomaly" }); }, "Anomaly");
        Reject<ArgumentException>(delegate { new BilateralTreatyDividendAndBreachPenaltyModel(new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject<ArgumentException>(delegate { new BilateralTreatyDividendAndBreachPenaltyModel(new string[] { "royalty" }); }, "DLC case");
        BilateralTreatyDividendAndBreachPenaltyModel packs = new BilateralTreatyDividendAndBreachPenaltyModel(new string[] { "Royalty", "Odyssey", "Ideology", "Biotech" });
        Check(String.Join(",", new List<string>(packs.Dlc).ToArray()) == "Biotech,Ideology,Odyssey,Royalty", "DLC sorted");
        string[] allowed = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> enabled = new List<string>();
            for (int i = 0; i < allowed.Length; i++) if ((mask & (1 << i)) != 0) enabled.Add(allowed[i]);
            BilateralTreatyDividendAndBreachPenaltyModel combination = new BilateralTreatyDividendAndBreachPenaltyModel(enabled);
            string combinationXml = combination.Serialize();
            Check(combination.Dlc.Count == enabled.Count && BilateralTreatyDividendAndBreachPenaltyModel.Deserialize(combinationXml).Serialize() == combinationXml, "DLC combination " + mask);
        }
        Reject<NotSupportedException>(delegate { ((IList<string>)packs.Dlc).Add("Anomaly"); }, "DLC read only");
        Reject<ArgumentNullException>(delegate { initial.Sign(null, BilateralTreatyType.TradeCompact, 0); }, "null nation");
        Reject<ArgumentException>(delegate { initial.Sign("starmound", BilateralTreatyType.TradeCompact, 0); }, "unknown nation");
        Reject<ArgumentOutOfRangeException>(delegate { initial.Sign(Names[0], (BilateralTreatyType)(-1), 0); }, "negative kind");
        Reject<ArgumentOutOfRangeException>(delegate { initial.Sign(Names[0], (BilateralTreatyType)3, 0); }, "upper kind");
        Reject<ArgumentOutOfRangeException>(delegate { initial.CanClaimDividend(-1); }, "negative day");
        Reject<ArgumentOutOfRangeException>(delegate { claimed.Sign(Names[0], BilateralTreatyType.CulturalFellowship, -1); }, "past day");
        Reject<InvalidOperationException>(delegate { initial.ClaimDividend(0); }, "claim without trade");
        Reject<InvalidOperationException>(delegate { initial.DividendSilverStacks(0); }, "stacks unavailable");
        Reject<InvalidOperationException>(delegate { initial.DividendSpecialtyGoods(0); }, "goods unavailable");
        Reject<InvalidOperationException>(delegate { all.Sign(Names[0], BilateralTreatyType.TradeCompact, 0); }, "duplicate sign");
        Reject<InvalidOperationException>(delegate { initial.Breach(Names[0], BilateralTreatyType.TradeCompact, 0); }, "breach unsigned");
        Reject<InvalidOperationException>(delegate { initial.Ceasefire(Names[0], 0); }, "ceasefire without war");
        Reject<InvalidOperationException>(delegate { initial.Restore(Names[0], BilateralTreatyType.TradeCompact, 30); }, "restore unsigned");
        Reject<InvalidOperationException>(delegate { war.Sign(Names[0], BilateralTreatyType.CulturalFellowship, 0); }, "sign at war");
        Reject<InvalidOperationException>(delegate { war.Breach(Names[0], BilateralTreatyType.TradeCompact, 0); }, "breach at war");
        Reject<OverflowException>(delegate { all.Breach(Names[0], BilateralTreatyType.TradeCompact, Int32.MaxValue); }, "cooldown overflow");
        Check(all.Breach(Names[0], BilateralTreatyType.TradeCompact, Int32.MaxValue - 30).CooldownUntilDay(Names[0], BilateralTreatyType.TradeCompact) == Int32.MaxValue, "maximum cooldown");
        Check(BilateralTreatyDividendAndBreachPenaltyModel.Deserialize(packs.Serialize()).Serialize() == packs.Serialize(), "DLC roundtrip");
        Reject<ArgumentNullException>(delegate { BilateralTreatyDividendAndBreachPenaltyModel.Deserialize(null); }, "null XML");

        BilateralTreatyDividendAndBreachPenaltyModel history = packs.Sign(Names[0], BilateralTreatyType.TradeCompact, 0).ClaimDividend(0).Breach(Names[0], BilateralTreatyType.TradeCompact, 1).Ceasefire(Names[0], 2).Restore(Names[0], BilateralTreatyType.TradeCompact, 31).ClaimDividend(31);
        string xml = history.Serialize();
        BilateralTreatyDividendAndBreachPenaltyModel round = BilateralTreatyDividendAndBreachPenaltyModel.Deserialize(xml);
        Check(round.Serialize() == xml && round.Digest == history.Digest && round.Day == 31 && round.DividendClaims == 2 && round.LastDividendDay == 31 && round.Relation(Names[0]) == -20 && round.Trust(Names[0]) == -30 && round.IsActive(Names[0], BilateralTreatyType.TradeCompact), "full history roundtrip");
        Check(round.ClaimDividend(41).Serialize() == history.ClaimDividend(41).Serialize(), "roundtrip continuation");
        Reject<Exception>(delegate { BilateralTreatyDividendAndBreachPenaltyModel.Deserialize(xml.Replace("digest=\"", "digest=\"0")); }, "wrong digest");
        Mutate(xml, delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); }, "root extra attribute");
        Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("version", "2"); }, "version");
        Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra", "x"); }, "state extra attribute");
        Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("dlc")[0]).SetAttribute("id", "Anomaly"); }, "XML Anomaly");
        Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("dlc")[0]).SetAttribute("id", "Royalty"); }, "duplicate XML DLC");
        Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("dlc")[0]).RemoveAttribute("id"); }, "missing DLC id");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 0).SetAttribute("action", "unknown"); }, "unknown action");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 0).SetAttribute("nation", "6"); }, "nation range");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 0).SetAttribute("kind", "3"); }, "kind range");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 0).SetAttribute("day", "00"); }, "noncanonical day");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 0).SetAttribute("nation", "+0"); }, "noncanonical nation");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 0).SetAttribute("day", "-1"); }, "negative event day");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 0).RemoveAttribute("kind"); }, "missing event attribute");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 0).SetAttribute("extra", "x"); }, "extra event attribute");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 1).SetAttribute("nation", "0"); }, "claim nation");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 3).SetAttribute("kind", "0"); }, "ceasefire kind");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 4).SetAttribute("day", "30"); }, "early restore replay");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 5).SetAttribute("day", "5"); }, "backwards replay");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 0).ParentNode.RemoveChild(Event(d, 0)); }, "claim without sign replay");
        Mutate(xml, delegate(XmlDocument d) { Event(d, 0).AppendChild(d.CreateElement("unexpected")); }, "event child");
        Mutate(xml, delegate(XmlDocument d) { d.DocumentElement.FirstChild.AppendChild(d.CreateElement("unexpected")); }, "unexpected state element");
        Mutate(xml, delegate(XmlDocument d) { XmlNode x = d.GetElementsByTagName("dlc")[0]; x.ParentNode.AppendChild(x); }, "DLC after event");
        Reject<XmlException>(delegate { BilateralTreatyDividendAndBreachPenaltyModel.Deserialize("<!DOCTYPE bilateralTreaties [<!ENTITY x 'bad'>]>" + xml); }, "DTD injection");
        Reject<XmlException>(delegate { BilateralTreatyDividendAndBreachPenaltyModel.Deserialize("<!DOCTYPE bilateralTreaties SYSTEM 'file:///C:/secret'>" + xml); }, "external DTD");
    }
    public static int Main()
    {
        try { MainTests(); } catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Batch 258b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
