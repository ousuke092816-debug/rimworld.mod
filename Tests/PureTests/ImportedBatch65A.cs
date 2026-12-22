using System;
using System.Collections.Generic;
using System.Diagnostics;
using Inheritance.World;

namespace Inheritance.PureTests.Imported
{
public static class WorldRouteEncounterTests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch65A", delegate { Inheritance.PureTests.PureAssert.AreEqual(0, RunIsolated()); }); }

    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action, string message) { bool rejected = false; try { action(); } catch (Exception) { rejected = true; } Check(rejected, message); }
    private static WorldRouteEncounterModel Create(int seed, int silver)
    {
        List<WorldRouteLeg> legs = new List<WorldRouteLeg>();
        for (int i = 0; i < 6; i++) legs.Add(new WorldRouteLeg(i, i + 1, (RouteTerritory)i, (RouteRelation)(i % 3), i == 4, i % 3 == 1 ? 3 : 0));
        legs.Add(new WorldRouteLeg(6, 7, RouteTerritory.SwarmBorderland, RouteRelation.Hostile, false, 0));
        return new WorldRouteEncounterModel(seed, legs, silver, 7, 20, 4);
    }
    public static int RunIsolated()
    {
        Stopwatch timer = Stopwatch.StartNew();
        WorldRouteEncounterModel model = Create(19, 20);
        string before = model.StateDigest;
        Reject(delegate { model.ResolveLeg(1, "early", false); }, "Reject out-of-order");
        Reject(delegate { model.ResolveLeg(0, " ", false); }, "Reject empty key");
        Check(before == model.StateDigest, "Rejection does not change state");
        WorldRouteReceipt first = model.ResolveLeg(0, "a<&\"", false);
        Check(first.TollPaid == 0 && first.AmbushRiskPercent == 0, "Allied free passage");
        Check(Object.ReferenceEquals(first, model.ResolveLeg(0, "a<&\"", false)), "Idempotent receipt");
        Reject(delegate { model.ResolveLeg(1, "a<&\"", false); }, "Reject conflicting cause");
        WorldRouteReceipt second = model.ResolveLeg(1, "second", false);
        Check(second.TollPaid == 3, "Neutral toll");
        WorldRouteReceipt third = model.ResolveLeg(2, "third", false);
        Check(third.AmbushRiskPercent == 30, "Hostile risk");
        model.ResolveLeg(3, "fourth", false);
        Check(model.OccupiedBypassWarning, "Occupation warning");
        string checkpoint = model.StateDigest;
        Reject(delegate { model.ResolveLeg(4, "fifth", false); }, "Explicit bypass required");
        Check(checkpoint == model.StateDigest, "Rejected bypass is atomic");
        WorldRouteReceipt bypass = model.ResolveLeg(4, "fifth", true);
        Check(bypass.BypassedOccupation && bypass.TollPaid == 0, "Bypass avoids toll");
        Reject(delegate { model.ResolveLeg(5, "sixth", true); }, "No bypass for unoccupied territory");
        model.ResolveLeg(5, "sixth", false);
        string xml = WorldRouteEncounterXmlCodec.Serialize(model);
        WorldRouteEncounterModel resumed = WorldRouteEncounterXmlCodec.Deserialize(xml);
        Check(xml == WorldRouteEncounterXmlCodec.Serialize(resumed), "Canonical round trip");
        Check(model.StateDigest == resumed.StateDigest && model.StateDigest.Length == 64, "Digest round trip");
        Check(resumed.ResolveLeg(0, "a<&\"", false).LegIndex == 0, "Idempotence survives reload");
        WorldRouteReceipt a = model.ResolveLeg(6, "last", false);
        WorldRouteReceipt b = resumed.ResolveLeg(6, "last", false);
        Check(a.Encounter == b.Encounter && a.Ambushed == b.Ambushed && model.StateDigest == resumed.StateDigest, "Deterministic continuation");
        Check(model.Complete && !model.OccupiedBypassWarning, "Completed");
        Check(model.Silver + model.MarketSilver + model.TreasurySilver == 40, "Silver conserved");
        Check(model.Cargo + model.MarketCargo == 11, "Cargo conserved");
        Reject(delegate { model.ResolveLeg(7, "extra", false); }, "Reject after completion");
        Reject(delegate { WorldRouteEncounterXmlCodec.Deserialize(xml.Replace("risk=\"30\"", "risk=\"31\"")); }, "Reject tampering");
        Reject(delegate { WorldRouteEncounterXmlCodec.Deserialize(xml.Replace("digest=\"", "digest=\"0")); }, "Reject altered digest");
        Reject(delegate { WorldRouteEncounterXmlCodec.Deserialize(xml.Replace("<route ", "<route unknown=\"1\" ")); }, "Reject unknown XML");
        Reject(delegate { WorldRouteEncounterXmlCodec.Deserialize("<!DOCTYPE worldRouteEncounter [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml); }, "Reject DTD");
        Reject(delegate { WorldRouteEncounterXmlCodec.Deserialize(xml + " "); }, "Reject noncanonical XML");
        Reject(delegate { new WorldRouteLeg(0, 1, (RouteTerritory)7, RouteRelation.Allied, false, 0); }, "Reject territory");
        Reject(delegate { new WorldRouteLeg(0, 1, RouteTerritory.Forge, RouteRelation.Allied, false, 1); }, "Reject allied toll");
        Reject(delegate { new WorldRouteEncounterModel(0, new WorldRouteLeg[] { new WorldRouteLeg(0, 1, RouteTerritory.Forge, RouteRelation.Allied, false, 0), new WorldRouteLeg(2, 3, RouteTerritory.Forge, RouteRelation.Allied, false, 0) }, 0, 0, 0, 0); }, "Reject disconnected route");
        WorldRouteEncounterModel poor = new WorldRouteEncounterModel(1, new WorldRouteLeg[] { new WorldRouteLeg(0, 1, RouteTerritory.Forge, RouteRelation.Neutral, false, 2) }, 1, 0, 0, 0);
        string poorState = poor.StateDigest;
        Reject(delegate { poor.ResolveLeg(0, "cannot-pay", false); }, "Insufficient silver");
        Check(poor.StateDigest == poorState, "Insufficient funds atomic");
        bool[] encounters = new bool[5]; bool sawAmbush = false; bool sawTrade = false;
        for (int seed = 0; seed < 100; seed++)
        {
            WorldRouteEncounterModel sample = new WorldRouteEncounterModel(seed, new WorldRouteLeg[] { new WorldRouteLeg(0, 1, RouteTerritory.SwarmBorderland, RouteRelation.Hostile, false, 0) }, 10, 1, 2, 0);
            WorldRouteReceipt r = sample.ResolveLeg(0, "x", false);
            encounters[(int)r.Encounter] = true; sawAmbush |= r.Ambushed; sawTrade |= r.TradeCompleted;
            Check(sample.Silver + sample.MarketSilver + sample.TreasurySilver == 12 && sample.Cargo + sample.MarketCargo == 1, "Conservation for each encounter");
        }
        foreach (bool found in encounters) Check(found, "Every encounter is reachable");
        Check(sawAmbush && sawTrade, "Ambush and trade are reachable");
        for (int seed = 0; seed < 40; seed++)
        {
            WorldRouteLeg leg = new WorldRouteLeg(0, 1, RouteTerritory.Forge, RouteRelation.Allied, false, 0);
            WorldRouteEncounterModel noFunds = new WorldRouteEncounterModel(seed, new WorldRouteLeg[] { leg }, 0, 1, 1, 0);
            WorldRouteReceipt r = noFunds.ResolveLeg(0, "x", false);
            Check(r.Encounter != RouteEncounter.SwarmSkirmish, "Swarm encounter confined to borderland");
            Check(!r.TradeCompleted && noFunds.Cargo == 1 && noFunds.MarketSilver == 1, "Merchant cannot spend missing funds");
        }
        timer.Stop();
        Console.WriteLine("Batch 65A: {0} checks passed in {1} ms", checks, timer.ElapsedMilliseconds);
        return 0;
    }
}

}
