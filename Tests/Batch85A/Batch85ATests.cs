using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

internal static class Batch85ATests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action) { bool rejected = false; try { action(); } catch (Exception) { rejected = true; } Check(rejected, "Expected rejection"); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf(" StateDigest=\"", StringComparison.Ordinal); int end = xml.IndexOf('"', start + 14);
        string body = xml.Remove(start, end - start + 1); string digest;
        using (SHA256 sha = SHA256.Create()) { StringBuilder b = new StringBuilder(); foreach (byte x in sha.ComputeHash(Encoding.UTF8.GetBytes(body))) b.Append(x.ToString("x2")); digest = b.ToString(); }
        return body.Insert(start, " StateDigest=\"" + digest + "\"");
    }
    private static ConvoyScheduleOptimizerModel Sample(bool winter)
    {
        ConvoySiteStock[] stocks = { new ConvoySiteStock("source", ConvoySiteKind.DirectCity,"meal",25,2,5,2,1), new ConvoySiteStock("alpha", ConvoySiteKind.DelegatedSite,"meal",0,0,12,2,1), new ConvoySiteStock("beta", ConvoySiteKind.DirectCity,"meal",0,0,12,2,1) };
        ConvoyCaravan[] fleet = { new ConvoyCaravan("one","source",8,3,0), new ConvoyCaravan("two","source",100,4,0) };
        ConvoyPeriodicRoute[] routes = { new ConvoyPeriodicRoute("b","source","beta","meal",0,4,2,winter,15000), new ConvoyPeriodicRoute("a","source","alpha","meal",0,4,2,winter,15000) };
        return new ConvoyScheduleOptimizerModel(12,stocks,fleet,routes);
    }
    private static int Main()
    {
        Stopwatch sw = Stopwatch.StartNew(); ConvoyScheduleOptimizerModel m = Sample(false);
        Check(m.Dispatches.Count == 7,"dispatch count");
        Check(m.Dispatches[0].RouteId == "a" && m.Dispatches[0].Quantity == 3 && m.Dispatches[1].Quantity == 4,"priority and capacities");
        Check(m.Dispatches[2].DepartureTick == 4 && m.Dispatches[2].ReturnTick == 8,"caravan reuse");
        int total = 0; Dictionary<string,long> ready = new Dictionary<string,long>();
        foreach (ConvoyDispatch d in m.Dispatches) { long previous; if (ready.TryGetValue(d.CaravanId,out previous)) Check(previous <= d.DepartureTick,"double allocated caravan"); ready[d.CaravanId] = d.ReturnTick; total += d.Quantity; Check(d.Quantity <= (d.CaravanId == "one" ? 3 : 4),"capacity"); }
        Check(total == 20,"stock conservation and target protection");
        Check(m.Bottlenecks.Count == 1 && m.Bottlenecks[0].SiteId == "beta" && m.Bottlenecks[0].UnallocatedDeficit == 4,"remaining deficit");
        ConvoyScheduleOptimizerModel w = Sample(true); Check(w.Dispatches[0].ArrivalTick == 3 && w.Dispatches[0].ReturnTick == 6,"winter duration"); Check(w.Dispatches[2].DepartureTick == 8,"winter blocks reuse at tick four");
        string xml = ConvoyScheduleXmlCodec.Serialize(m); Check(xml == ConvoyScheduleXmlCodec.Serialize(ConvoyScheduleXmlCodec.Deserialize(xml)),"round trip"); Check(m.StateDigest.Length == 64,"digest length");
        Reject(delegate { ConvoyScheduleXmlCodec.Deserialize(xml.Replace("quantity=\"3\"", "quantity=\"2\"")); });
        Reject(delegate { ConvoyScheduleXmlCodec.Deserialize(Rehash(xml.Replace("quantity=\"3\"", "quantity=\"2\""))); });
        Reject(delegate { ConvoyScheduleXmlCodec.Deserialize(xml.Replace("StateDigest=\"", "extra=\"x\" StateDigest=\"")); });
        Reject(delegate { ConvoyScheduleXmlCodec.Deserialize(xml.Replace("<Stock", "<!--x--><Stock")); });
        Reject(delegate { ConvoyScheduleXmlCodec.Deserialize("<!DOCTYPE x [<!ENTITY a SYSTEM 'file:///C:/secret'>]><ConvoySchedule>&a;</ConvoySchedule>"); });
        Reject(delegate { ConvoyScheduleXmlCodec.Deserialize(xml + " "); });
        Reject(delegate { new ConvoyScheduleOptimizerModel(10, new ConvoySiteStock[] { m.Stocks[0],m.Stocks[0] }, new ConvoyCaravan[0], new ConvoyPeriodicRoute[0]); });
        Reject(delegate { new ConvoyScheduleOptimizerModel(10, m.Stocks, new ConvoyCaravan[] { m.Caravans[0],m.Caravans[0] }, m.Routes); });
        Reject(delegate { new ConvoyScheduleOptimizerModel(10, m.Stocks, m.Caravans, new ConvoyPeriodicRoute[] { m.Routes[0],m.Routes[0] }); });
        Reject(delegate { new ConvoyScheduleOptimizerModel(100000, m.Stocks, m.Caravans, new ConvoyPeriodicRoute[] { new ConvoyPeriodicRoute("x","source","alpha","meal",0,1,1,false,10000) }); });
        Reject(delegate { new ConvoyScheduleOptimizerModel(1, new ConvoySiteStock[] { new ConvoySiteStock("a",ConvoySiteKind.DirectCity,"x",1,0,0,1,1), new ConvoySiteStock("b",ConvoySiteKind.DelegatedSite,"x",0,0,1,2,1) }, new ConvoyCaravan[0], new ConvoyPeriodicRoute[0]); });
        ConvoySiteStock[] emptyStocks = { new ConvoySiteStock("a",ConvoySiteKind.DirectCity,"food",10,0,0,2,3), new ConvoySiteStock("b",ConvoySiteKind.DelegatedSite,"food",0,0,5,2,3) };
        ConvoyScheduleOptimizerModel noCapacity = new ConvoyScheduleOptimizerModel(4,emptyStocks,new ConvoyCaravan[] { new ConvoyCaravan("c","a",100,2,0) },new ConvoyPeriodicRoute[] { new ConvoyPeriodicRoute("r","a","b","food",0,2,1,false,10000) });
        Check(noCapacity.Dispatches.Count == 0 && noCapacity.Bottlenecks[0].UnallocatedDeficit == 5,"slot bottleneck");
        ConvoyScheduleOptimizerModel noRoutes = new ConvoyScheduleOptimizerModel(0,emptyStocks,new ConvoyCaravan[0],new ConvoyPeriodicRoute[0]); Check(noRoutes.Bottlenecks.Count == 1,"no route bottleneck");
        Check(ConvoyScheduleXmlCodec.Serialize(Sample(false)) == xml,"determinism");
        List<ConvoySiteStock> shuffledStocks = new List<ConvoySiteStock>(m.Stocks); shuffledStocks.Reverse(); List<ConvoyCaravan> shuffledFleet = new List<ConvoyCaravan>(m.Caravans); shuffledFleet.Reverse(); List<ConvoyPeriodicRoute> shuffledRoutes = new List<ConvoyPeriodicRoute>(m.Routes); shuffledRoutes.Reverse();
        Check(xml == ConvoyScheduleXmlCodec.Serialize(new ConvoyScheduleOptimizerModel(12,shuffledStocks,shuffledFleet,shuffledRoutes)),"input ordering");
        for (int amount = 0; amount < 50; amount++) {
            ConvoySiteStock[] scenario = { new ConvoySiteStock("a",ConvoySiteKind.DirectCity,"x",amount,0,5,2,3), new ConvoySiteStock("b",ConvoySiteKind.DelegatedSite,"x",0,0,40,2,3) };
            ConvoyScheduleOptimizerModel trial = new ConvoyScheduleOptimizerModel(12,scenario,new ConvoyCaravan[] { new ConvoyCaravan("c","a",10,9,0) },new ConvoyPeriodicRoute[] { new ConvoyPeriodicRoute("r","a","b","x",0,2,2,false,10000) });
            int shipped = 0; foreach (ConvoyDispatch d in trial.Dispatches) { shipped += d.Quantity; Check(d.Quantity <= 3,"slot constraint sweep"); }
            Check(shipped == Math.Min(Math.Max(0,amount - 5),12),"stock and period sweep"); int destinationDeficit = -1; foreach (ConvoyBottleneck alert in trial.Bottlenecks) if (alert.SiteId == "b") destinationDeficit = alert.UnallocatedDeficit; Check(destinationDeficit == 40 - shipped,"deficit sweep");
        }
        sw.Stop(); Console.WriteLine("Batch85A: " + checks + " checks passed in " + sw.ElapsedMilliseconds + " ms"); return 0;
    }
}
