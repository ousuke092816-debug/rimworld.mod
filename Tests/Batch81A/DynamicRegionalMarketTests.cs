using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Inheritance.World;

public static class DynamicRegionalMarketTests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static void Reject(Action action) { bool rejected = false; try { action(); } catch (Exception) { rejected = true; } Check(rejected, "Expected rejection"); }
    private static List<RegionalMarketCity> Cities(int mask)
    {
        List<RegionalMarketCity> result = new List<RegionalMarketCity>();
        for (int i = 0; i < 6; i++) result.Add(new RegionalMarketCity("city" + i, (RegionalMarketNation)i, (RegionalMarketCondition)((mask >> (2 * i)) & 3)));
        return result;
    }
    public static int Main()
    {
        Stopwatch sw = Stopwatch.StartNew();
        try
        {
            long[] references = { 1, 2, 99, 1000, 1000000000L };
            foreach (long reference in references)
                for (int mask = 0; mask < 4096; mask++)
                {
                    DynamicRegionalMarketModel m = new DynamicRegionalMarketModel("grain", reference, 0, Cities(mask));
                    long maxSell = -1, minBuy = Int64.MaxValue;
                    foreach (RegionalMarketPriceSnapshot s in m.Snapshot()) { maxSell = Math.Max(maxSell, s.PlayerSellPrice); minBuy = Math.Min(minBuy, s.PlayerBuyPrice); }
                    Check(maxSell < minBuy && maxSell >= 0, "Cross-city arbitrage");
                }
            DynamicRegionalMarketModel model = new DynamicRegionalMarketModel("grain", 100, 5, Cities(0));
            IList<RegionalMarketPriceSnapshot> curve = model.PriceCurve("city0", new RegionalMarketCondition[] { RegionalMarketCondition.BumperHarvest, RegionalMarketCondition.Normal, RegionalMarketCondition.WinterShortage, RegionalMarketCondition.SiegeScarcity });
            long[] buys = { 101, 115, 206, 409 }, sells = { 51, 85, 99, 99 };
            for (int i = 0; i < 4; i++) { Check(curve[i].PlayerBuyPrice == buys[i] && curve[i].PlayerSellPrice == sells[i], "Curve value"); if (i > 0) Check(curve[i].SupplyPercent < curve[i - 1].SupplyPercent && curve[i].DemandPercent > curve[i - 1].DemandPercent, "Supply/demand ordering"); }
            Check(model.Quote("city0").Condition == RegionalMarketCondition.BumperHarvest && curve[3].Day == 5, "Curve must not mutate state");
            List<RegionalMarketCity> reversed = Cities(0); reversed.Reverse();
            DynamicRegionalMarketModel reordered = new DynamicRegionalMarketModel("grain", 100, 5, reversed);
            string xml = DynamicRegionalMarketXmlCodec.Serialize(model);
            Check(xml == DynamicRegionalMarketXmlCodec.Serialize(reordered) && model.StateDigest == reordered.StateDigest, "Canonical order");
            Check(model.StateDigest.Length == 64 && model.StateDigest == DynamicRegionalMarketXmlCodec.Deserialize(xml).StateDigest, "Digest roundtrip");
            Check(xml == DynamicRegionalMarketXmlCodec.Serialize(DynamicRegionalMarketXmlCodec.Deserialize(xml)), "XML roundtrip");
            CultureInfo original = CultureInfo.CurrentCulture;
            try { System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR"); Check(xml == DynamicRegionalMarketXmlCodec.Serialize(model), "Culture independence"); } finally { System.Threading.Thread.CurrentThread.CurrentCulture = original; }
            DynamicRegionalMarketModel next = model.Advance(6, Cities(4095));
            Check(next.Day == 6 && model.Day == 5 && next.StateDigest != model.StateDigest && next.Quote("city0").PlayerSellPrice < model.Quote("city1").PlayerBuyPrice, "Advance and cross-day bounds");
            Reject(delegate { model.Advance(5, Cities(0)); });
            Reject(delegate { model.Quote("missing"); });
            Reject(delegate { model.PriceCurve("city0", new RegionalMarketCondition[] { (RegionalMarketCondition)99 }); });
            Reject(delegate { new DynamicRegionalMarketModel("grain", 0, 0, Cities(0)); });
            Reject(delegate { new DynamicRegionalMarketModel("grain", 1000000001, 0, Cities(0)); });
            Reject(delegate { new DynamicRegionalMarketModel("grain", 1, -1, Cities(0)); });
            Reject(delegate { new RegionalMarketCity("bad id", RegionalMarketNation.Forge, RegionalMarketCondition.Normal); });
            Reject(delegate { new RegionalMarketCity("a", (RegionalMarketNation)6, RegionalMarketCondition.Normal); });
            Reject(delegate { List<RegionalMarketCity> a = Cities(0); a.RemoveAt(0); new DynamicRegionalMarketModel("grain", 1, 0, a); });
            Reject(delegate { List<RegionalMarketCity> a = Cities(0); a.Add(a[0]); new DynamicRegionalMarketModel("grain", 1, 0, a); });
            Reject(delegate { DynamicRegionalMarketXmlCodec.Deserialize(xml.Replace("reference=\"100\"", "reference=\"101\"")); });
            Reject(delegate { DynamicRegionalMarketXmlCodec.Deserialize(xml.Replace("<city ", "<city extra=\"x\" ")); });
            Reject(delegate { DynamicRegionalMarketXmlCodec.Deserialize(xml.Replace("nation=\"0\"", "nation=\"6\"")); });
            Reject(delegate { DynamicRegionalMarketXmlCodec.Deserialize("<!DOCTYPE a [<!ENTITY x SYSTEM 'file:///etc/passwd'>]>" + xml); });
            Reject(delegate { DynamicRegionalMarketXmlCodec.Deserialize(xml + " "); });
            sw.Stop(); Console.WriteLine("Batch 81A: " + checks + " checks passed in " + sw.ElapsedMilliseconds + " ms."); return 0;
        }
        catch (Exception e) { Console.WriteLine(e); return 1; }
    }
}
