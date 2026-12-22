using System;
using Inheritance.World;

public static class Wave8UltraStressAndFuzzTests
{
    private static int rejected;
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
    private static void Reject(Action action, int index)
    {
        try { action(); }
        catch (ArgumentException) { rejected++; return; }
        catch (System.Xml.XmlException) { rejected++; return; }
        throw new Exception("Accepted invalid input: " + index);
    }
    public static int Main()
    {
        try
        {
            string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
            decimal balance = 1000m;
            for (int year = 0; year < 501; year++)
            {
                SphereCorridor route = new SphereCorridor("route", "Starmound", "Irontree", SphereCorridorMode.Land, year % 101, 10000, year % 31);
                SphereBorderFrictionAndCorridorModel border = new SphereBorderFrictionAndCorridorModel(dlcs, new SphereCorridor[] { route });
                long supply = border.Supply("Starmound", "Irontree");
                Require(supply >= 0 && supply <= 10000, "Supply out of range");
                SphereEconomicCity city = new SphereEconomicCity("Starmound", 1m, 1m + (decimal)(year % 25) / 100m, supply, 0.1m);
                SphereEconomicInflationAndTaxModel economy = new SphereEconomicInflationAndTaxModel(new SphereEconomicCity[] { city }, dlcs, 0m, 0m, balance, 100m, 1m);
                balance = economy.StabilizedCurrencySupply + economy.TotalTaxRevenue;
                Require(balance >= 0m && balance <= 1000000000m, "Balance out of range");
                Require(economy.InflationIndex >= 1m && economy.InflationIndex <= 1.24m, "Index out of range");
                SphereEconomicInflationAndTaxModel copy = SphereEconomicInflationAndTaxModel.FromXml(economy.ToXml());
                Require(copy.Digest() == economy.Digest(), "Snapshot mismatch");
            }
            Random rng = new Random(380);
            for (int i = 0; i < 1000; i++)
            {
                int kind = i % 5;
                int value = rng.Next(1, 1000000);
                Reject(delegate {
                    if (kind == 0) new SphereCorridor(null, "Starmound", "Irontree", SphereCorridorMode.Land, 0, value, 0);
                    else if (kind == 1) new SphereCorridor("r", "Starmound", "Irontree", SphereCorridorMode.Land, -value, 1, 0);
                    else if (kind == 2) new SphereEconomicCity("x", 1m, 1m, Decimal.MaxValue, 0m);
                    else if (kind == 3) new SphereBorderFrictionAndCorridorModel(new string[] { "Anomaly" }, new SphereCorridor[0]);
                    else SphereEconomicInflationAndTaxModel.FromXml("<!DOCTYPE x [<!ENTITY e 'x'>]><x>&e;</x>");
                }, i);
            }
            SphereCorridor duplicate = new SphereCorridor("dup", "Starmound", "Irontree", SphereCorridorMode.Land, 0, 1, 0);
            Reject(delegate { new SphereBorderFrictionAndCorridorModel(dlcs, new SphereCorridor[] { duplicate, duplicate }); }, 1000);
            Console.WriteLine("PARTIAL: 501 annual evaluations; fuzz 1000/1000 rejected; duplicate 1/1 rejected; seed 380");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
