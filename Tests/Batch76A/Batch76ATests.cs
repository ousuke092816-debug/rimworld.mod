using System;
using System.Diagnostics;
using System.IO;
using Inheritance.Colony;

internal static class Batch76ATests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action, string message) { checks++; try { action(); } catch (Exception) { return; } throw new Exception(message); }
    private static void Build(DelegatedInfrastructureAndFuelModel m, InfrastructureKind kind, int tier)
    {
        string prefix = kind.ToString() + tier;
        m.SetSharedResearch(prefix + "r", tier, true);
        m.DeliverLocal(prefix + "s", "Steel", DelegatedInfrastructureAndFuelModel.SteelCost(tier));
        m.DeliverLocal(prefix + "w", "Wood", DelegatedInfrastructureAndFuelModel.WoodCost(tier));
        m.StartUpgrade(prefix + "u", kind, tier);
        m.WorkUpgrade(prefix + "d", kind, DelegatedInfrastructureAndFuelModel.WorkCost(tier));
    }
    private static void Tests()
    {
        DelegatedInfrastructureAndFuelModel a = new DelegatedInfrastructureAndFuelModel("site A");
        DelegatedInfrastructureAndFuelModel b = new DelegatedInfrastructureAndFuelModel("site B");
        a.DeliverLocal("as", "Steel", 100); a.DeliverLocal("aw", "Wood", 100);
        b.SetSharedResearch("br", 1, true);
        Reject(delegate { b.StartUpgrade("no-remote", InfrastructureKind.Warehouse, 1); }, "remote materials were used");
        Reject(delegate { a.StartUpgrade("no-research", InfrastructureKind.Warehouse, 1); }, "research bypassed");
        a.SetSharedResearch("research1", 1, true);
        Reject(delegate { a.StartUpgrade("skip", InfrastructureKind.Warehouse, 2); }, "tier skipped");
        a.StartUpgrade("upgrade", InfrastructureKind.Warehouse, 1);
        Check(a.LocalStock("Steel") == 80 && a.LocalStock("Wood") == 90, "cost debit");
        a.StartUpgrade("upgrade", InfrastructureKind.Warehouse, 1);
        Check(a.LocalStock("Steel") == 80 && a.WorkerDaysRemaining(InfrastructureKind.Warehouse) == 3, "upgrade retry");
        Reject(delegate { a.StartUpgrade("upgrade", InfrastructureKind.Workshop, 1); }, "cause collision");
        Reject(delegate { a.WorkUpgrade("excess", InfrastructureKind.Warehouse, 4); }, "excess worker days");
        a.WorkUpgrade("work1", InfrastructureKind.Warehouse, 2);
        Check(a.Tier(InfrastructureKind.Warehouse) == 0 && a.WorkerDaysRemaining(InfrastructureKind.Warehouse) == 1, "premature completion");
        DelegatedInfrastructureAndFuelModel pending = DelegatedInfrastructureXmlCodec.Deserialize(DelegatedInfrastructureXmlCodec.Serialize(a));
        pending.WorkUpgrade("work2", InfrastructureKind.Warehouse, 1);
        a.WorkUpgrade("work2", InfrastructureKind.Warehouse, 1);
        Check(pending.StateDigest == a.StateDigest, "pending work continuation");
        a.StartUpgrade("upgrade", InfrastructureKind.Warehouse, 1);
        Check(a.Tier(InfrastructureKind.Warehouse) == 1 && a.PendingTier(InfrastructureKind.Warehouse) == 0, "completion/retry");
        Reject(delegate { a.DeliverLocal("bad", "Fuel", -1); }, "negative delivery");
        Reject(delegate { a.DeliverLocal("bad", "remote steel", 1); }, "invalid material");
        foreach (InfrastructureKind kind in Enum.GetValues(typeof(InfrastructureKind)))
        {
            DelegatedInfrastructureAndFuelModel m = new DelegatedInfrastructureAndFuelModel(kind.ToString());
            for (int tier = 1; tier <= 3; tier++)
            {
                Build(m, kind, tier);
                Check(m.Tier(kind) == tier && m.LocalStock("Steel") == 0 && m.LocalStock("Wood") == 0, "tier or material conservation");
            }
            Check(DelegatedInfrastructureXmlCodec.Deserialize(DelegatedInfrastructureXmlCodec.Serialize(m)).StateDigest == m.StateDigest, "facility round trip");
        }
        DelegatedInfrastructureAndFuelModel heat = new DelegatedInfrastructureAndFuelModel("cold & safe");
        Build(heat, InfrastructureKind.HeatingPlant, 1);
        heat.DeliverLocal("fuel", "Fuel", 16);
        InfrastructureDailyBalance warm = heat.PreviewDay(InfrastructureSeason.Summer, 10, 100);
        InfrastructureDailyBalance winter = heat.PreviewDay(InfrastructureSeason.Winter, -25, 100);
        Check(warm.FuelDemand == 2 && warm.PowerDemand == 2 && winter.FuelDemand == 6 && winter.PowerDemand == 6, "season and temperature");
        Check(winter.HeatingOperational && winter.LowFuelAlert && winter.HypothermiaAlert && winter.FuelRemaining == 10, "early warnings");
        Check(!warm.LowFuelAlert && !warm.HypothermiaAlert, "sufficient fuel alert");
        Check(heat.PreviewDay(InfrastructureSeason.Autumn, 0, 100).FuelDemand == 2, "zero threshold");
        Check(heat.PreviewDay(InfrastructureSeason.Autumn, -20, 100).FuelDemand == 3, "minus twenty threshold");
        Check(heat.PreviewDay(InfrastructureSeason.Autumn, -21, 100).FuelDemand == 4, "below minus twenty threshold");
        Check(heat.LocalStock("Fuel") == 16 && heat.Day == 0, "preview mutated state");
        InfrastructureDailyBalance noPower = heat.AdvanceDay("day0", InfrastructureSeason.Winter, -25, 0);
        Check(noPower.PowerShortage && !noPower.HeatingOperational && noPower.HypothermiaAlert && heat.LocalStock("Fuel") == 16, "power shutdown");
        heat.AdvanceDay("day1", InfrastructureSeason.Winter, -25, 6);
        heat.AdvanceDay("day2", InfrastructureSeason.Winter, -25, 6);
        InfrastructureDailyBalance shortage = heat.AdvanceDay("day3", InfrastructureSeason.Winter, -25, 6);
        Check(shortage.FuelConsumed == 4 && shortage.FuelRemaining == 0 && !shortage.HeatingOperational && shortage.HypothermiaAlert, "shortage conservation");
        Reject(delegate { heat.AdvanceDay("day3", InfrastructureSeason.Winter, -25, 6); }, "day retry");
        Check(heat.Day == 4 && heat.LocalStock("Fuel") == 0, "duplicate day mutation");
        Check(heat.AdvanceDay("day4", InfrastructureSeason.Winter, -25, 6).FuelConsumed == 0, "negative fuel");
        string xml = DelegatedInfrastructureXmlCodec.Serialize(heat);
        DelegatedInfrastructureAndFuelModel restored = DelegatedInfrastructureXmlCodec.Deserialize(xml);
        Check(restored.StateDigest == heat.StateDigest && restored.Day == heat.Day && restored.LocalStock("Fuel") == 0, "round trip state");
        restored.StartUpgrade("HeatingPlant1u", InfrastructureKind.HeatingPlant, 1);
        Check(restored.StateDigest == heat.StateDigest, "upgrade retry after reload");
        restored.DeliverLocal("more fuel", "Fuel", 9); heat.DeliverLocal("more fuel", "Fuel", 9);
        restored.AdvanceDay("day5", InfrastructureSeason.Autumn, -1, 10); heat.AdvanceDay("day5", InfrastructureSeason.Autumn, -1, 10);
        Check(restored.StateDigest == heat.StateDigest, "round trip continuation");
        Reject(delegate { DelegatedInfrastructureXmlCodec.Deserialize(xml.Replace("site=\"cold &amp; safe\"", "site=\"changed\"")); }, "tamper");
        Reject(delegate { DelegatedInfrastructureXmlCodec.Deserialize("<!DOCTYPE snapshot [<!ENTITY x SYSTEM 'file:///c:/secret'>]>" + xml); }, "DTD");
        Reject(delegate { DelegatedInfrastructureXmlCodec.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { DelegatedInfrastructureXmlCodec.Deserialize(xml.Replace("<event ", "<event extra=\"1\" ")); }, "extra attribute");
        Reject(delegate { heat.PreviewDay((InfrastructureSeason)99, -10, 10); }, "invalid season");
        Reject(delegate { heat.PreviewDay(InfrastructureSeason.Winter, -101, 10); }, "invalid temperature");
        DelegatedInfrastructureAndFuelModel overflow = new DelegatedInfrastructureAndFuelModel("overflow");
        overflow.DeliverLocal("max", "Fuel", Int32.MaxValue);
        Reject(delegate { overflow.DeliverLocal("more", "Fuel", 1); }, "overflow");
        Check(overflow.LocalStock("Fuel") == Int32.MaxValue, "overflow mutated stock");
    }
    private static int Main()
    {
        Stopwatch timer = Stopwatch.StartNew(); Tests(); timer.Stop();
        Console.WriteLine("Batch 76A: {0} checks passed in {1} ms", checks, timer.ElapsedMilliseconds);
        return timer.ElapsedMilliseconds < 500 ? 0 : 1;
    }
}
