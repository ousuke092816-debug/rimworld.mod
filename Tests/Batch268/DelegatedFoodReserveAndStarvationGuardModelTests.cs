using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Inheritance.Colony;

public static class DelegatedFoodReserveAndStarvationGuardModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static DelegatedFoodReserveAndStarvationGuardModel Make(long home, long reserve, long daily)
    { return new DelegatedFoodReserveAndStarvationGuardModel("site", "home", 0, home, reserve, daily, 0, new string[0], new FoodTransportReceipt[0]); }
    static string Rehash(string xml)
    {
        string payload = Regex.Replace(xml, " sha256=\"[0-9a-f]+\"", "");
        string digest;
        using (SHA256 sha = SHA256.Create()) { StringBuilder b = new StringBuilder(); foreach (byte v in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) b.Append(v.ToString("x2")); digest = b.ToString(); }
        return xml.Replace(Regex.Match(xml, "sha256=\"[0-9a-f]+\"").Value, "sha256=\"" + digest + "\"");
    }
    public static int Main()
    {
        long[] amounts = { 0, 10, 11, 30, 31, 70, 71 };
        FoodReserveWarning[] expected = { FoodReserveWarning.OneDay, FoodReserveWarning.OneDay, FoodReserveWarning.ThreeDays, FoodReserveWarning.ThreeDays, FoodReserveWarning.SevenDays, FoodReserveWarning.SevenDays, FoodReserveWarning.None };
        for (int i = 0; i < amounts.Length; i++) Check(Make(100, amounts[i], 10).Warning == expected[i], "warning " + amounts[i]);
        Check(Make(0, 0, 0).Warning == FoodReserveWarning.None, "zero demand");
        Check(Make(0, long.MaxValue, long.MaxValue).Warning == FoodReserveWarning.OneDay, "large warning");
        DelegatedFoodReserveAndStarvationGuardModel m = Make(100, 25, 10);
        Check(Object.ReferenceEquals(m, m.AdvanceToDay(0)), "same day");
        DelegatedFoodReserveAndStarvationGuardModel a = m.AdvanceToDay(3);
        Check(a.Day == 3 && a.Reserve == 0 && a.TotalUnmetConsumption == 5 && a.HomeFood == 100, "consumption");
        Check(a.AdvanceToDay(4).TotalUnmetConsumption == 15, "unmet accumulates");
        Check(m.Reserve == 25 && m.Day == 0, "immutable");
        Reject(delegate { m.AdvanceToDay(-1); }, "backward day");
        Reject(delegate { Make(0, 0, long.MaxValue).AdvanceToDay(2); }, "unmet overflow");
        DelegatedFoodReserveAndStarvationGuardModel t = m.ApplyTransport("tx", 20);
        Check(t.HomeFood == 80 && t.Reserve == 45 && t.Receipts.Count == 1, "transport");
        Check(Object.ReferenceEquals(t, t.ApplyTransport("tx", 20)), "replay");
        Reject(delegate { t.ApplyTransport("tx", 21); }, "conflicting replay");
        Reject(delegate { m.ApplyTransport("tx", 101); }, "insufficient");
        Reject(delegate { Make(1, long.MaxValue, 0).ApplyTransport("tx", 1); }, "reserve overflow");
        Reject(delegate { m.ApplyTransport("tx", 0); }, "zero transport");
        Reject(delegate { m.ApplyTransport("Anomaly", 1); }, "anomaly id");
        Reject(delegate { Make(-1, 0, 0); }, "negative home");
        Reject(delegate { Make(0, -1, 0); }, "negative reserve");
        Reject(delegate { Make(0, 0, -1); }, "negative demand");
        Reject(delegate { new FoodTransportReceipt("", 1); }, "empty id");
        Reject(delegate { new FoodTransportReceipt(new string('x', 129), 1); }, "long id");
        Reject(delegate { new FoodTransportReceipt("bad id", 1); }, "invalid id");
        Reject(delegate { new FoodTransportReceipt("x", -1); }, "negative receipt");
        Reject(delegate { new DelegatedFoodReserveAndStarvationGuardModel("x", "x", 0, 0, 0, 0, 0, new string[0], new FoodTransportReceipt[0]); }, "same site");
        Reject(delegate { new DelegatedFoodReserveAndStarvationGuardModel("x", "y", 0, 0, 0, 0, 0, new string[] { "Anomaly" }, new FoodTransportReceipt[0]); }, "anomaly dlc");
        Reject(delegate { new DelegatedFoodReserveAndStarvationGuardModel("x", "y", 0, 0, 0, 0, 0, new string[] { "Royalty", "Royalty" }, new FoodTransportReceipt[0]); }, "duplicate dlc");
        Reject(delegate { new DelegatedFoodReserveAndStarvationGuardModel("x", "y", 0, 0, 0, 0, 0, new string[0], new FoodTransportReceipt[] { new FoodTransportReceipt("x", 1), new FoodTransportReceipt("x", 2) }); }, "duplicate receipts");
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(names[i]);
            DelegatedFoodReserveAndStarvationGuardModel x = new DelegatedFoodReserveAndStarvationGuardModel("site", "home", 7, 123, 45, 6, 8, dlcs, new FoodTransportReceipt[] { new FoodTransportReceipt("z", 2), new FoodTransportReceipt("a", 3) });
            string xml = x.ToXml(); DelegatedFoodReserveAndStarvationGuardModel y = DelegatedFoodReserveAndStarvationGuardModel.FromXml(xml);
            Check(y.ToXml() == xml && y.ComputeDigest() == x.ComputeDigest(), "roundtrip " + mask);
            Check(y.SiteId == "site" && y.HomeId == "home" && y.Day == 7 && y.HomeFood == 123 && y.Reserve == 45 && y.DailyConsumption == 6 && y.TotalUnmetConsumption == 8 && y.Dlcs.Count == dlcs.Count && y.Receipts.Count == 2 && y.Receipts[0].TransportId == "a" && y.Receipts[0].Amount == 3 && y.Receipts[1].TransportId == "z" && y.Receipts[1].Amount == 2, "fields " + mask);
        }
        string valid = t.ToXml();
        Reject(delegate { DelegatedFoodReserveAndStarvationGuardModel.FromXml(valid.Replace("reserve=\"45\"", "reserve=\"46\"")); }, "digest mismatch");
        string[] bad = { valid.Replace("version=\"1\"", "version=\"2\""), valid.Replace("day=\"0\"", "day=\"00\""), valid.Replace("home=\"home\"", "home=\"site\""), valid.Replace("amount=\"20\"", "amount=\"0\""), valid.Replace("id=\"tx\"", "id=\"Anomaly\""), valid.Replace("<dlcs />", "<dlcs><dlc name=\"Anomaly\" /></dlcs>"), valid.Replace("<receipts>", "<receipts extra=\"1\">"), valid.Replace("<receipt ", "<receipt extra=\"1\" "), valid.Replace("<dlcs />", "<dlcs><unknown /></dlcs>"), valid.Replace("<receipts>", "<receipts>text") };
        for (int i = 0; i < bad.Length; i++) { string mutated = Rehash(bad[i]); Reject(delegate { DelegatedFoodReserveAndStarvationGuardModel.FromXml(mutated); }, "rehashed mutation " + i); }
        Reject(delegate { DelegatedFoodReserveAndStarvationGuardModel.FromXml("<!DOCTYPE foodReserve [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
