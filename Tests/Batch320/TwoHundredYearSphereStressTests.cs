using System;
using System.Collections.Generic;
using Inheritance.World;
using Inheritance.Colony;

// Partial offline scenario: these synthetic transfers are not native gameplay.
public static class TwoHundredYearSphereStressTests
{
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static string[] Run()
    {
        List<ChroniclePacingYear> years = new List<ChroniclePacingYear>();
        for (int i = 1; i <= 10; i++)
            years.Add(new ChroniclePacingYear(i, i % 2 == 0 ? ChroniclePacingPhase.Crisis : ChroniclePacingPhase.Peace, i * 10));
        TenYearChroniclePacingCurveModel chronicle = new TenYearChroniclePacingCurveModel(years, Dlcs);
        string[] snapshots = new string[12000];
        int living = 100, births = 0, deaths = 0;
        decimal food = 10000m;
        for (int day = 1; day <= 12000; day++)
        {
            checked
            {
                if (day % 60 == 0) { living += 2; births += 2; }
                if (day % 120 == 0) { living--; deaths++; }
                if (living != 100 + births - deaths || living < 0) throw new InvalidOperationException("Population ledger " + day);
                ChroniclePacingYear year = chronicle.ForYear(((day - 1) / 60) % 10 + 1);
                decimal need = living / 10m;
                food += 10m + year.EventDensity / 100m - need;
                if (food < 0m) food = 0m;
                WinterFoodStockpileSafetyBufferModel stock = new WinterFoodStockpileSafetyBufferModel(
                    new WinterFoodSite[] { new WinterFoodSite("home", true, food, need) }, Dlcs);
                snapshots[day - 1] = living + "|" + births + "|" + deaths + "|" + stock.ToXml() + "|" + year.EventDensity;
            }
        }
        return snapshots;
    }

    public static int Main()
    {
        try
        {
            bool rejected = false;
            try { new WinterFoodStockpileSafetyBufferModel(new WinterFoodSite[] { new WinterFoodSite("home", true, 1m, 1m) }, new string[] { "Anomaly" }); }
            catch (ArgumentException) { rejected = true; }
            if (!rejected) throw new InvalidOperationException("Excluded DLC accepted");
            string[] first = Run();
            string[] second = Run();
            for (int i = 0; i < first.Length; i++)
                if (!String.Equals(first[i], second[i], StringComparison.Ordinal)) throw new InvalidOperationException("Mismatch day " + (i + 1));
            Console.WriteLine("PARTIAL: 12000/12000 daily snapshots match; ledger balanced; checked arithmetic passed. Two Wave 7 models only; no native gameplay.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
