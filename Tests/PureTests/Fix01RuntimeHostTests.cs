using System;
using Inheritance.Core;
using Inheritance.World;
using Inheritance.Colony;
using Verse;
using RimWorld;

namespace Inheritance.PureTests
{
    public static class Fix01RuntimeHostTests
    {
        private static RimWorld17InheritanceRuntimeHost Host(int[] calls)
        {
            Scribe.mode = LoadSaveMode.Inactive;
            RuntimeTickSchedulerEngine scheduler = new RuntimeTickSchedulerEngine(0, 100, 1, 1, 1, 1, 1);
            for (int i = 0; i < 5; i++) { int index = i; scheduler.SetHandler((RuntimeTickSubsystem)i, delegate(long tick) { calls[index]++; }); }
            InheritanceCampaignFacade campaign = new InheritanceCampaignFacade("scope", "seed", InheritanceStartRoutes.CreateStandardEight()[0].Id);
            CulturalEventDirectorEngine director = new CulturalEventDirectorEngine(new CulturalEventDirectorConfig(1, EventDirectorPacingMode.Standard, 2, 20, 4, 2));
            RimWorld17InheritanceRuntimeHost host = new RimWorld17InheritanceRuntimeHost(new RimWorld.Planet.World());
            host.Initialize(scheduler, campaign, director); return host;
        }
        private static void Save(RimWorld17InheritanceRuntimeHost host) { Scribe.mode = LoadSaveMode.Saving; host.ExposeData(); Scribe.mode = LoadSaveMode.Inactive; }
        private static void Load(RimWorld17InheritanceRuntimeHost host) { Scribe.mode = LoadSaveMode.LoadingVars; host.ExposeData(); Scribe.mode = LoadSaveMode.Inactive; }
        private static void Reset() { Scribe.mode = LoadSaveMode.Inactive; Scribe_Values.Data.Clear(); Log.Errors.Clear(); RimWorld17InheritanceRuntimeHost.RestoreHandlers = null; }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("FIX01 host restores all existing handlers on reload", delegate {
                Reset(); try {
                    int[] calls = new int[5]; RimWorld17InheritanceRuntimeHost host = Host(calls); Save(host); Load(host);
                    PureAssert.IsFalse(host.IsFaulted); Find.TickManager.TicksGame = 1; host.WorldComponentTick();
                    for (int i = 0; i < 5; i++) PureAssert.AreEqual(1, calls[i]);
                } finally { Reset(); }
            });
            runner.Add("FIX01 fresh host binds restored state through bootstrap", delegate {
                Reset(); try {
                    int[] calls = new int[5]; RimWorld17InheritanceRuntimeHost original = Host(calls); Save(original);
                    InheritanceCampaignFacade oldCampaign = original.Campaign; CulturalEventDirectorEngine oldDirector = original.Director;
                    InheritanceCampaignFacade boundCampaign = null; CulturalEventDirectorEngine boundDirector = null;
                    RimWorld17InheritanceRuntimeHost.RestoreHandlers = delegate(RuntimeTickSchedulerEngine scheduler, InheritanceCampaignFacade campaign, CulturalEventDirectorEngine director) {
                        boundCampaign = campaign; boundDirector = director;
                        for (int i = 0; i < 5; i++) { int index = i; scheduler.SetHandler((RuntimeTickSubsystem)i, delegate(long tick) { calls[index]++; }); }
                    };
                    RimWorld17InheritanceRuntimeHost loaded = new RimWorld17InheritanceRuntimeHost(new RimWorld.Planet.World()); Load(loaded);
                    PureAssert.IsFalse(loaded.IsFaulted); PureAssert.IsTrue(Object.ReferenceEquals(boundCampaign, loaded.Campaign)); PureAssert.IsFalse(Object.ReferenceEquals(oldCampaign, boundCampaign));
                    PureAssert.IsTrue(Object.ReferenceEquals(boundDirector, loaded.Director)); PureAssert.IsFalse(Object.ReferenceEquals(oldDirector, boundDirector));
                    Find.TickManager.TicksGame = 1; loaded.WorldComponentTick(); for (int i = 0; i < 5; i++) PureAssert.AreEqual(1, calls[i]);
                } finally { Reset(); }
            });
            runner.Add("FIX01 missing bootstrap faults explicitly", delegate {
                Reset(); try { Save(Host(new int[5])); RimWorld17InheritanceRuntimeHost fresh = new RimWorld17InheritanceRuntimeHost(new RimWorld.Planet.World()); Load(fresh); PureAssert.IsTrue(fresh.IsFaulted); PureAssert.IsTrue(fresh.LoadError.Contains("handler bootstrap")); }
                finally { Reset(); }
            });
            runner.Add("FIX01 faulted save preserves complete last good snapshot", delegate {
                Reset(); try {
                    RimWorld17InheritanceRuntimeHost host = Host(new int[5]); Find.TickManager.TicksGame = 1; host.WorldComponentTick(); Save(host);
                    object scheduler = Scribe_Values.Data["inheritanceRuntimeScheduler"], campaign = Scribe_Values.Data["inheritanceRuntimeCampaign"], director = Scribe_Values.Data["inheritanceRuntimeDirector"];
                    Find.TickManager.TicksGame = 0; host.WorldComponentTick(); PureAssert.IsTrue(host.IsFaulted); Save(host);
                    PureAssert.AreEqual(scheduler, Scribe_Values.Data["inheritanceRuntimeScheduler"]); PureAssert.AreEqual(campaign, Scribe_Values.Data["inheritanceRuntimeCampaign"]); PureAssert.AreEqual(director, Scribe_Values.Data["inheritanceRuntimeDirector"]);
                    PureAssert.IsNotNull(Scribe_Values.Data["inheritanceRuntimeFault"]); PureAssert.IsTrue(Log.Errors.Count >= 2);
                    RimWorld17InheritanceRuntimeHost fresh = new RimWorld17InheritanceRuntimeHost(new RimWorld.Planet.World()); Load(fresh); PureAssert.IsTrue(fresh.IsFaulted);
                } finally { Reset(); }
            });
            runner.Add("FIX01 faulted save without snapshot persists marker", delegate {
                Reset(); try {
                    RimWorld17InheritanceRuntimeHost host = Host(new int[5]); Find.TickManager.TicksGame = 1; host.WorldComponentTick(); Find.TickManager.TicksGame = 0; host.WorldComponentTick(); Save(host);
                    PureAssert.IsNull(Scribe_Values.Data["inheritanceRuntimeScheduler"]); PureAssert.IsNotNull(Scribe_Values.Data["inheritanceRuntimeFault"]);
                } finally { Reset(); }
            });
            runner.Add("FIX01 fault marker contains no unsafe exception text", delegate {
                Reset(); try {
                    RimWorld17InheritanceRuntimeHost host = Host(new int[5]);
                    typeof(RimWorld17InheritanceRuntimeHost).GetProperty("LoadError").GetSetMethod(true).Invoke(host, new object[] { "bad\u0001text" });
                    Save(host); string marker = (string)Scribe_Values.Data["inheritanceRuntimeFault"];
                    PureAssert.IsNotNull(marker); System.Xml.XmlConvert.VerifyXmlChars(marker);
                } finally { Reset(); }
            });
            runner.Add("FIX01 map capture accepts missing origin and excludes Anomaly", delegate {
                Reset(); try {
                    Map map = new Map(); ModContentPack[] packs = { null, new ModContentPack { PackageId = null }, new ModContentPack { PackageId = "" }, new ModContentPack { PackageId = "LUDEON.RIMWORLD.ANOMALY" }, new ModContentPack { PackageId = "other" } };
                    DefDatabase<ResearchProjectDef>.AllDefsListForReading.Clear();
                    for (int i = 0; i < packs.Length; i++) {
                        map.listerThings.AllThings.Add(new Thing { Id = "id" + i, Map = map, def = new ThingDef { category = ThingCategory.Item, defName = "def" + i, modContentPack = packs[i] } });
                        DefDatabase<ResearchProjectDef>.AllDefsListForReading.Add(new ResearchProjectDef { defName = "research" + i, modContentPack = packs[i] });
                    }
                    DirectMapInventoryBridgeContract result = new RimWorld17ColonyMapHost(map).Capture(delegate(Thing thing) { return 0; });
                    PureAssert.AreEqual(4, result.Stocks.Count); PureAssert.AreEqual(4, result.Research.Count);
                    foreach (DirectMapStock stock in result.Stocks) PureAssert.AreNotEqual("def3", stock.DefName);
                    foreach (DirectMapResearch research in result.Research) PureAssert.AreNotEqual("research3", research.DefName);
                } finally { DefDatabase<ResearchProjectDef>.AllDefsListForReading.Clear(); Reset(); }
            });
        }
    }
}
