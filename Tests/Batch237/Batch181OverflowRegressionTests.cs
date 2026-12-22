using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Inheritance.World;

public static class Batch181OverflowRegressionTests
{
    private static int checks;
    private static void Check(bool value, string name)
    {
        if (!value) throw new Exception(name);
        checks++;
    }
    private static SiegeRefugeeCohort Cohort(int id, int count)
    {
        return new SiegeRefugeeCohort("c" + id.ToString(CultureInfo.InvariantCulture), "City", "Forge", count, count, 0, 0, 50);
    }
    private static List<SiegeRefugeeCohort> Population(long total)
    {
        List<SiegeRefugeeCohort> result = new List<SiegeRefugeeCohort>();
        while (total > 0)
        {
            int count = (int)Math.Min(total, (long)Int32.MaxValue);
            result.Add(Cohort(result.Count, count));
            total -= count;
        }
        return result;
    }
    private static SiegeRefugeeSnapshot State(long population, int rate, int capacity)
    {
        return new SiegeRefugeeSnapshot(capacity, 0, rate, Population(population));
    }
    public static int Run(bool patched, string fixturePath)
    {
        long limit = Int64.MaxValue / 1000000L;
        SiegeRefugeeSnapshot boundary = State(limit, 1000000, Int32.MaxValue);
        Check(boundary.FoodDemand == 9223372036854000000L, "largest representable population at maximum rate");
        Check(boundary.FoodShortage == 9223372036854000000L - Int32.MaxValue, "boundary shortage");
        string xml = SiegeRefugeeXmlCodec.Serialize(boundary);
        Check(SiegeRefugeeXmlCodec.Deserialize(xml).FoodDemand == boundary.FoodDemand, "boundary XML round trip");
        Check(State(10000L * Int32.MaxValue, 1, 0).FoodDemand == 10000L * Int32.MaxValue, "maximum cohort count at low rate");
        if (!patched)
        {
            SiegeRefugeeSnapshot overflow = State(limit + 1, 1000000, 0);
            Check(overflow.FoodDemand < 0 && overflow.FoodShortage == 0, "first overflowing population hides shortage");
            SiegeRefugeeSnapshot underflow = State(limit + 1, 1000000, Int32.MaxValue);
            Check(underflow.FoodShortage > 0, "capacity subtraction can also wrap");
            SiegeRefugeeSnapshot original = State(4295L * Int32.MaxValue, 1000000, 0);
            Check(original.FoodDemand < 0 && original.FoodShortage == 0, "review reproduction");
            File.WriteAllText(fixturePath, SiegeRefugeeXmlCodec.Serialize(overflow));
            Console.WriteLine("Current: demand={0}, shortage={1}, shortage with max capacity={2}; review demand={3}", overflow.FoodDemand, overflow.FoodShortage, underflow.FoodShortage, original.FoodDemand);
        }
        else
        {
            bool rejected = false;
            try { State(limit + 1, 1000000, 0); } catch (OverflowException) { rejected = true; }
            Check(rejected, "constructor rejects first overflow");
            rejected = false;
            try { boundary.Admit("extra", "City", "Forge", 1, 50); } catch (OverflowException) { rejected = true; }
            Check(rejected && boundary.Residents == limit, "admit rejects without changing original");
            rejected = false;
            try { SiegeRefugeeXmlCodec.Deserialize(File.ReadAllText(fixturePath)); } catch (OverflowException) { rejected = true; }
            Check(rejected, "valid legacy digest with excessive demand rejected");
            SiegeRefugeeSnapshot returned = boundary.Choose("c0", 0, 1, true);
            Check(returned.FoodDemand == (limit - 1) * 1000000L, "return decreases demand");
            Check(boundary.Choose("c0", 1, 0, false).FoodDemand == boundary.FoodDemand, "settlement preserves demand");
            Check(boundary.AssessAdaptation("c0", 10).FoodDemand == boundary.FoodDemand, "assessment preserves demand");
        }
        Console.WriteLine("{0} checks passed", checks);
        return 0;
    }
}
