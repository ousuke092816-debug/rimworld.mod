using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class TradeCaravanPriceDriftAndTariffModelTests
{
    static int passed, failed;
    static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static TradeDriftMarket Market(int culture, int supply, int demand, long price, int tariff, bool breaker)
    { return new TradeDriftMarket((TradeDriftCulture)culture, "item", supply, demand, price, tariff, breaker); }
    static List<TradeDriftMarket> Entries(int supply, int demand, long price, int tariff)
    { List<TradeDriftMarket> a = new List<TradeDriftMarket>(); for (int i = 5; i >= 0; i--) a.Add(Market(i, supply, demand, price, tariff, false)); return a; }
    static TradeCaravanPriceDriftAndTariffModel Model(int fall, int supply, int demand, long price, int tariff)
    { return new TradeCaravanPriceDriftAndTariffModel(0, fall, new string[0], Entries(supply, demand, price, tariff)); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1, end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start); StringBuilder hex = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hex.Append(b.ToString("x2"));
        return "<snapshot digest=\"" + hex + "\">" + payload + "</snapshot>";
    }
    public static int Main()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" }; List<string> dlcs = new List<string>();
            for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) dlcs.Add(names[j]);
            TradeCaravanPriceDriftAndTariffModel m = new TradeCaravanPriceDriftAndTariffModel(5, 500, dlcs, Entries(10, 20, 100, 250));
            string xml = m.ToXml(); TradeCaravanPriceDriftAndTariffModel copy = TradeCaravanPriceDriftAndTariffModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest == m.Digest && copy.Day == 5 && copy.MaxFallBasisPoints == 500, "roundtrip " + mask);
            Check(copy.Dlcs.Count == dlcs.Count && copy.Markets.Count == 6, "counts " + mask);
            for (int i = 0; i < 6; i++) { TradeDriftMarket e = copy.Markets[i]; Check((int)e.Culture == i && e.Specialty == "item" && e.Supply == 10 && e.Demand == 20 && e.Price == 100 && e.TariffBasisPoints == 250 && !e.BreakerTriggered, "fields " + mask + ":" + i); }
        }
        Check(Model(10000, 0, 100, 100, 0).Advance(1, 10000).Markets[0].Price == 200, "rise");
        Check(Model(10000, 100, 0, 100, 0).Advance(1, 10000).Markets[0].Price == 1, "minimum price");
        TradeDriftMarket clamped = Model(1000, 100, 0, 101, 0).Advance(1, 10000).Markets[0];
        Check(clamped.Price == 91 && clamped.BreakerTriggered, "breaker rounding");
        Check(!Model(1000, 100, 0, 100, 0).Advance(1, 1000).Markets[0].BreakerTriggered, "breaker equality");
        Check(Model(0, 100, 0, 100, 0).Advance(1, 10000).Markets[0].Price == 100, "zero fall");
        Check(Model(10000, 0, 0, 100, 0).Advance(1, 10000).Markets[0].Price == 100, "zero pressure");
        Check(Model(10000, 0, 1, 1000000000, 0).Advance(1, 10000).Markets[0].Price == 1000000000, "maximum price");
        Check(Market(0, 0, 1000000, 1, 1, false).PriceWithTariff == 2, "tariff ceiling");
        Check(Market(0, 1000000, 0, 1000000000, 10000, true).PriceWithTariff == 2000000000L, "tariff maximum");
        Reject(delegate { Market(6, 0, 0, 1, 0, false); }, "culture");
        foreach (string id in new string[] { null, "", "a b", "x<", new string('x', 65) }) { string v = id; Reject(delegate { new TradeDriftMarket(TradeDriftCulture.Forge, v, 0, 0, 1, 0, false); }, "id"); }
        Check(new TradeDriftMarket(TradeDriftCulture.Forge, new string('a', 64), 0, 0, 1, 0, false).Specialty.Length == 64, "id boundary");
        foreach (int v in new int[] { -1, 1000001 }) { int n = v; Reject(delegate { Market(0, n, 0, 1, 0, false); }, "supply"); Reject(delegate { Market(0, 0, n, 1, 0, false); }, "demand"); }
        foreach (long v in new long[] { 0, 1000000001L }) { long n = v; Reject(delegate { Market(0, 0, 0, n, 0, false); }, "price"); }
        foreach (int v in new int[] { -1, 10001 }) { int n = v; Reject(delegate { Market(0, 0, 0, 1, n, false); }, "tariff"); Reject(delegate { Model(n, 0, 0, 1, 0); }, "fall"); Reject(delegate { Model(0, 0, 0, 1, 0).Advance(1, n); }, "drift"); }
        Reject(delegate { new TradeCaravanPriceDriftAndTariffModel(-1, 0, new string[0], Entries(0, 0, 1, 0)); }, "day");
        Reject(delegate { Model(0, 0, 0, 1, 0).Advance(0, 0); }, "next day");
        Reject(delegate { new TradeCaravanPriceDriftAndTariffModel(0, 0, null, Entries(0, 0, 1, 0)); }, "null dlcs");
        Reject(delegate { new TradeCaravanPriceDriftAndTariffModel(0, 0, new string[0], null); }, "null entries");
        foreach (string d in new string[] { "Anomaly", "royalty", "", null }) { string v = d; Reject(delegate { new TradeCaravanPriceDriftAndTariffModel(0, 0, new string[] { v }, Entries(0, 0, 1, 0)); }, "unsupported dlc"); }
        Reject(delegate { new TradeCaravanPriceDriftAndTariffModel(0, 0, new string[] { "Royalty", "Royalty" }, Entries(0, 0, 1, 0)); }, "duplicate dlc");
        Reject(delegate { new TradeCaravanPriceDriftAndTariffModel(0, 0, new string[0], new TradeDriftMarket[0]); }, "missing cultures");
        List<TradeDriftMarket> dup = Entries(0, 0, 1, 0); dup.Add(dup[0]); Reject(delegate { new TradeCaravanPriceDriftAndTariffModel(0, 0, new string[0], dup); }, "duplicate market");
        List<TradeDriftMarket> nul = Entries(0, 0, 1, 0); nul.Add(null); Reject(delegate { new TradeCaravanPriceDriftAndTariffModel(0, 0, new string[0], nul); }, "null market");
        string valid = Model(500, 10, 20, 100, 0).ToXml();
        string[] mutations = { valid.Replace("version=\"1\"", "version=\"2\""), valid.Replace("day=\"0\"", "day=\"-1\""), valid.Replace("maxFall=\"500\"", "maxFall=\"10001\""), valid.Replace("culture=\"Starmound\"", "culture=\"Unknown\""), valid.Replace("supply=\"10\"", "supply=\"1000001\""), valid.Replace("price=\"100\"", "price=\"0\""), valid.Replace("breaker=\"false\"", "breaker=\"False\""), valid.Replace("<market ", "<market extra=\"x\" "), valid.Replace("<entry ", "<entry extra=\"x\" "), valid.Replace("</market>", "<unknown /></market>"), valid.Replace("</market>", "<dlc name=\"Anomaly\" /></market>") };
        foreach (string mutation in mutations) { string x = Rehash(mutation); Reject(delegate { TradeCaravanPriceDriftAndTariffModel.FromXml(x); }, "rehashed mutation"); }
        Reject(delegate { TradeCaravanPriceDriftAndTariffModel.FromXml(valid.Replace("price=\"100\"", "price=\"101\"")); }, "digest mismatch");
        Reject(delegate { TradeCaravanPriceDriftAndTariffModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Reject(delegate { TradeCaravanPriceDriftAndTariffModel.FromXml(null); }, "null XML");
        Reject(delegate { TradeCaravanPriceDriftAndTariffModel.FromXml(""); }, "empty XML");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
