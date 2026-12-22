using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class TradeLedgerTariffAndBalanceModelTests
{
    static int passed, failed;
    static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static TradeLedgerTariffAndBalanceModel Model(int discount, string[] dlcs, TradeLedgerTransaction[] entries) { return new TradeLedgerTariffAndBalanceModel(discount, dlcs, entries); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        string digest;
        using (SHA256 h = SHA256.Create()) digest = BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
        return "<snapshot digest=\"" + digest + "\">" + payload + "</snapshot>";
    }
    public static int Main()
    {
        string[] cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        List<TradeLedgerTransaction> entries = new List<TradeLedgerTransaction>();
        for (int i = 0; i < cultures.Length; i++) { entries.Add(new TradeLedgerTransaction("s" + i, cultures[i], true, 100)); entries.Add(new TradeLedgerTransaction("b" + i, cultures[i], false, 40)); }
        TradeLedgerTariffAndBalanceModel m = Model(25, dlcs, entries.ToArray());
        foreach (string culture in cultures) Check(m.Balance(culture) == 60, "balance " + culture);
        Check(m.Dlcs[0] == "Biotech" && m.Dlcs[3] == "Royalty", "dlc sorting");
        Check(m.Transactions.Count == 12 && m.DiscountPercent == 25, "fields");
        Check(m.PlayerBuyPrice(100, 100) == 175, "discount");
        Check(m.PlayerBuyPrice(1, 1) == 2, "round up");
        Check(m.PlayerBuyPrice(100, 0) == 100, "zero tariff");
        Check(Model(0, dlcs, entries.ToArray()).PlayerBuyPrice(100, 100) == 200, "max tariff");
        Check(m.PlayerBuyPrice(1000000000, 100) == 1750000000L, "maximum price");
        Check(m.IsArbitrageFree(100, 100, 175), "equal price");
        Check(!m.IsArbitrageFree(100, 100, 176), "positive profit");
        Check(m.IsArbitrageFree(100, 100, 0), "zero sell");
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> chosen = new List<string>(); for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) chosen.Add(dlcs[j]);
            TradeLedgerTariffAndBalanceModel x = Model(0, chosen.ToArray(), new TradeLedgerTransaction[0]);
            Check(x.Dlcs.Count == chosen.Count && TradeLedgerTariffAndBalanceModel.Deserialize(x.Serialize()).Serialize() == x.Serialize(), "dlc combination " + mask);
        }
        string xml = m.Serialize();
        TradeLedgerTariffAndBalanceModel copy = TradeLedgerTariffAndBalanceModel.Deserialize(xml);
        Check(copy.Serialize() == xml && copy.Digest() == m.Digest(), "exact roundtrip");
        for (int i = 0; i < entries.Count; i++) Check(copy.Transactions[i].Id == entries[i].Id && copy.Transactions[i].Culture == entries[i].Culture && copy.Transactions[i].Amount == entries[i].Amount && copy.Transactions[i].PlayerSells == entries[i].PlayerSells, "transaction roundtrip");
        Reject(delegate { Model(-1, dlcs, entries.ToArray()); }, "negative discount"); Reject(delegate { Model(26, dlcs, entries.ToArray()); }, "discount too high");
        Reject(delegate { Model(0, null, entries.ToArray()); }, "null dlcs"); Reject(delegate { Model(0, dlcs, null); }, "null entries");
        Reject(delegate { Model(0, new string[] { "Anomaly" }, entries.ToArray()); }, "anomaly"); Reject(delegate { Model(0, new string[] { "Royalty", "Royalty" }, entries.ToArray()); }, "duplicate dlc");
        Reject(delegate { Model(0, dlcs, new TradeLedgerTransaction[] { null }); }, "null entry"); Reject(delegate { Model(0, dlcs, new TradeLedgerTransaction[] { entries[0], entries[0] }); }, "duplicate id");
        List<TradeLedgerTransaction> many = new List<TradeLedgerTransaction>(); for (int i = 0; i < 31; i++) many.Add(new TradeLedgerTransaction("id" + i, "forge", true, 1));
        Check(Model(0, dlcs, many.GetRange(0, 30).ToArray()).Transactions.Count == 30, "30 entries"); Reject(delegate { Model(0, dlcs, many.ToArray()); }, "31 entries");
        Reject(delegate { new TradeLedgerTransaction("", "forge", true, 1); }, "empty id"); Reject(delegate { new TradeLedgerTransaction(" x", "forge", true, 1); }, "space id"); Reject(delegate { new TradeLedgerTransaction(new string('x', 129), "forge", true, 1); }, "long id"); Reject(delegate { new TradeLedgerTransaction("x\n", "forge", true, 1); }, "control id");
        Check(new TradeLedgerTransaction(new string('x', 128), "forge", true, 1000000000).Amount == 1000000000, "limits");
        Reject(delegate { new TradeLedgerTransaction("x", "Forge", true, 1); }, "culture"); Reject(delegate { new TradeLedgerTransaction("x", "forge", true, 0); }, "zero amount"); Reject(delegate { new TradeLedgerTransaction("x", "forge", true, 1000000001); }, "large amount");
        Reject(delegate { m.Balance("Anomaly"); }, "invalid balance culture"); Reject(delegate { m.PlayerBuyPrice(0, 1); }, "zero price"); Reject(delegate { m.PlayerBuyPrice(1000000001, 1); }, "large price"); Reject(delegate { m.PlayerBuyPrice(1, -1); }, "negative tariff"); Reject(delegate { m.PlayerBuyPrice(1, 101); }, "large tariff"); Reject(delegate { m.IsArbitrageFree(1, 0, -1); }, "negative sell"); Reject(delegate { m.IsArbitrageFree(1, 0, 1000000001); }, "large sell");
        string[] changes = { xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("discount=\"25\"", "discount=\"26\""), xml.Replace("name=\"Royalty\"", "name=\"Anomaly\""), xml.Replace("direction=\"sell\"", "direction=\"other\""), xml.Replace("amount=\"100\"", "amount=\"0\""), xml.Replace("culture=\"forge\"", "culture=\"unknown\""), xml.Replace("<dlcs>", "<dlcs extra=\"1\">"), xml.Replace("<transactions>", "<transactions><unexpected />"), xml.Replace("id=\"s0\"", "id=\"s0\" extra=\"x\"") };
        for (int i = 0; i < changes.Length; i++) { string changed = Rehash(changes[i]); Reject(delegate { TradeLedgerTariffAndBalanceModel.Deserialize(changed); }, "rehashed mutation " + i); }
        Reject(delegate { TradeLedgerTariffAndBalanceModel.Deserialize(xml.Replace("amount=\"100\"", "amount=\"101\"")); }, "digest mismatch");
        Reject(delegate { TradeLedgerTariffAndBalanceModel.Deserialize("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD");
        Reject(delegate { TradeLedgerTariffAndBalanceModel.Deserialize(null); }, "null xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
