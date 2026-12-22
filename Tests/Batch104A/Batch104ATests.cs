using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class Batch104ATests
{
    private static int checks;
    private static void Check(bool value, string description) { checks++; if (!value) throw new Exception(description); }
    private static void Reject(Action action, string description) { bool rejected = false; try { action(); } catch (Exception) { rejected = true; } Check(rejected, description); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<caravan", StringComparison.Ordinal); int end = xml.LastIndexOf("</bridge>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start); string hash;
        using (SHA256 sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
        return "<bridge digest=\"" + hash + "\">" + payload + "</bridge>";
    }
    private static CaravanBridgeFormation Formation()
    {
        return new CaravanBridgeFormation(new[] { new CaravanBridgePawn("person", false, 40m, 0.25m, 2m), new CaravanBridgePawn("muffalo", true, 100m, 0m, 1m) },
            new[] { new CaravanBridgeItem("food & meal", 10, 1m, 1m, null), new CaravanBridgeItem("soon", 2, 1m, 100m, 4m) }, 0.2m, 3m, 1m);
    }
    private static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        CaravanBridgeFormation f = Formation(); CaravanBridgeAssessment a = f.Assess();
        Check(a.CarryCapacity == 104m && a.CargoMass == 12m, "capacity, injury, weather and mass");
        Check(a.UsableNutrition == 10m && a.NutritionPerDay == 3m && !a.FoodSufficient && !a.CanDepart, "spoiled food excluded and buffer required");
        CaravanBridgeFormation enough = new CaravanBridgeFormation(f.Pawns, new[] { new CaravanBridgeItem("meal", 12, 1m, 1m, 4.01m) }, 0.2m, 3m, 1m);
        Check(enough.Assess().FoodDays == 4m && enough.Assess().CanDepart, "exact food boundary");
        CaravanBridgeFormation heavy = new CaravanBridgeFormation(f.Pawns, new[] { new CaravanBridgeItem("rock", 105, 1m, 1m, null) }, 0.2m, 3m, 1m);
        Check(heavy.Assess().Overloaded && !heavy.Assess().CanDepart, "overload rejection");
        CaravanBridgeFormation edge = new CaravanBridgeFormation(f.Pawns, new[] { new CaravanBridgeItem("rock", 104, 1m, 1m, null) }, 0.2m, 3m, 1m);
        Check(!edge.Assess().Overloaded && edge.Assess().CanDepart, "exact mass boundary");
        CaravanBridgeFormation empty = new CaravanBridgeFormation(new CaravanBridgePawn[0], new CaravanBridgeItem[0], 0m, 0m, 0m);
        Check(!empty.Assess().CanDepart && !empty.Assess().FoodDays.HasValue, "empty formation and no consumption");
        Reject(delegate { new CaravanBridgeFormation(new[] { f.Pawns[0], f.Pawns[0] }, f.Items, 0m, 1m, 1m); }, "duplicate pawn");
        Reject(delegate { new CaravanBridgeItem("x", 0, 1m, 1m, null); }, "invalid count");
        Reject(delegate { new CaravanBridgePawn("x", false, 1m, 1.01m, 0m); }, "invalid injury");
        Reject(delegate { new CaravanBridgeFormation(f.Pawns, f.Items, -1m, 1m, 0m); }, "invalid weather");
        RimWorld17CaravanFormationBridge state = new RimWorld17CaravanFormationBridge(f, "starmound", 50, 80);
        CaravanSettlementReceipt one = state.Settle("cause1", "tradeA", -20);
        Check(state.CaravanSilver == 30 && state.MarketSilver == 100 && one.CaravanBalance == 30, "debit");
        Check(Object.ReferenceEquals(one, state.Settle("cause1", "tradeA", -20)) && state.Receipts.Count == 1, "idempotent retry");
        Reject(delegate { state.Settle("cause1", "tradeB", -20); }, "conflicting cause");
        Reject(delegate { state.Settle("debit", "trade", -31); }, "overdraw caravan");
        Reject(delegate { state.Settle("credit", "trade", 101); }, "overdraw market");
        Check(state.CaravanSilver == 30 && state.MarketSilver == 100 && state.Receipts.Count == 1, "rejections atomic");
        state.Settle("cause2", "tradeB", 75);
        Check(state.CaravanSilver == 105 && state.MarketSilver == 25, "credit and conservation");
        string xml = CaravanBridgeXmlCodec.Write(state); RimWorld17CaravanFormationBridge loaded = CaravanBridgeXmlCodec.Read(xml);
        Check(CaravanBridgeXmlCodec.Write(loaded) == xml && loaded.CaravanSilver == 105 && loaded.MarketSilver == 25 && loaded.Formation.Items[0].Id == "food & meal", "canonical roundtrip");
        Check(loaded.Settle("cause1", "tradeA", -20).CaravanBalance == 30 && loaded.CaravanSilver == 105 && loaded.Receipts.Count == 2, "replay after reload");
        Reject(delegate { loaded.Settle("cause1", "tradeA", -21); }, "reload conflicting cause");
        Reject(delegate { CaravanBridgeXmlCodec.Read(xml.Replace("tradeA", "tradeX")); }, "digest tampering");
        Reject(delegate { CaravanBridgeXmlCodec.Read("<!DOCTYPE bridge [<!ENTITY x 'bad'>]>" + xml); }, "DTD rejection");
        Reject(delegate { CaravanBridgeXmlCodec.Read(Rehash(xml.Replace("<pawn ", "<pawn extra=\"x\" "))); }, "unknown attribute with valid digest");
        Reject(delegate { CaravanBridgeXmlCodec.Read(Rehash(xml.Replace("</caravan>", "<extra /></caravan>"))); }, "unknown element with valid digest");
        Reject(delegate { CaravanBridgeXmlCodec.Read(Rehash(xml.Replace("delta=\"-20\"", "delta=\"-999\""))); }, "invalid replay with valid digest");
        Reject(delegate { CaravanBridgeXmlCodec.Read(Rehash(xml.Replace("cause2", "cause1"))); }, "duplicate cause with valid digest");
        Reject(delegate { CaravanBridgeXmlCodec.Read(xml.Replace("<bridge ", "<bridge extra=\"x\" ")); }, "extra root attribute");
        CaravanBridgeFormation tiny = new CaravanBridgeFormation(new[] { new CaravanBridgePawn("tiny", false, 0.0000000000000000000000000001m, 0m, 0m) }, new CaravanBridgeItem[0], 0m, 0m, 0m);
        string tinyXml = CaravanBridgeXmlCodec.Write(new RimWorld17CaravanFormationBridge(tiny, "skymark", 0, 0));
        Check(CaravanBridgeXmlCodec.Write(CaravanBridgeXmlCodec.Read(tinyXml)) == tinyXml, "small decimal roundtrip");
        RimWorld17CaravanFormationBridge overflow = new RimWorld17CaravanFormationBridge(f, "forge", Int64.MaxValue, 1);
        Reject(delegate { overflow.Settle("overflow", "trade", 1); }, "overflow rejected");
        Check(overflow.CaravanSilver == Int64.MaxValue && overflow.MarketSilver == 1 && overflow.Receipts.Count == 0, "overflow atomic");
        Reject(delegate { state.Settle("bad", "trade", Int64.MinValue); }, "minimum integer rejected");
        watch.Stop(); Console.WriteLine("Batch 104A: " + checks + " passed, 0 failed (" + watch.ElapsedMilliseconds + " ms)"); return 0;
    }
}
