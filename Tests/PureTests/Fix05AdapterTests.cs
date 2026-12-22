using System;
using System.Collections.Generic;
using Inheritance.Core;
using Inheritance.Colony;
using Inheritance.World;
using Verse;
using Verse.AI;
using UnityEngine;

namespace Inheritance.PureTests
{
    public static class Fix05AdapterTests
    {
        private static Thing Item(string id, int count)
        { return new Thing { Id = id, stackCount = count, def = new ThingDef { defName = "Steel", category = ThingCategory.Item } }; }
        private static void Reserve(Map map, Thing thing, int count)
        { map.reservationManager.ReservationsReadOnly.Add(new ReservationManager.Reservation { Target = new LocalTargetInfo { Thing = thing }, StackCount = count }); }
        private static int Reserved(Map map, Thing thing)
        { return new RimWorld17ColonyMapHost(map).Capture(delegate(Thing x) { return 0; }).Stocks[0].Reserved; }
        private static IEnumerable<RoutingAlert> Alerts()
        { return new RoutingAlert[] { new RoutingAlert("event", "site", RoutingPriority.High, RoutingAction.OpenResupply) }; }
        private static IEnumerable<RoutingAlert> InvalidAlerts()
        { return new RoutingAlert[] { new RoutingAlert("same", "a", RoutingPriority.High, RoutingAction.OpenResupply), new RoutingAlert("same", "b", RoutingPriority.High, RoutingAction.OpenResupply) }; }
        private static void Click(RimWorld17ColonyAlertsBridge bridge)
        { typeof(RimWorld17ColonyAlertsBridge).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(bridge, null); }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("FIX05 BUG-017 IExposable and single scribe lookup", delegate {
                var campaign = new InheritanceCampaignFacade("scope", "seed", InheritanceStartRoutes.CreateStandardEight()[0].Id);
                IExposable bridge = new RimWorld17WorldCampaignScribeBridge(campaign);
                Scribe_Values.Data.Clear(); Scribe_Values.StringLookCount = 0;
                try {
                    Scribe.mode = LoadSaveMode.Saving; bridge.ExposeData(); PureAssert.AreEqual(1, Scribe_Values.StringLookCount);
                    Scribe.mode = LoadSaveMode.LoadingVars; Scribe_Values.StringLookCount = 0; bridge.ExposeData();
                    PureAssert.AreEqual(1, Scribe_Values.StringLookCount); PureAssert.IsFalse(((RimWorld17WorldCampaignScribeBridge)bridge).IsFaulted);
                    PureAssert.AreEqual(CampaignSnapshotXmlCodec.Serialize(campaign), CampaignSnapshotXmlCodec.Serialize(((RimWorld17WorldCampaignScribeBridge)bridge).Campaign));
                    Scribe_Values.Data["inheritanceCampaignSnapshot"] = "bad"; Scribe_Values.StringLookCount = 0; bridge.ExposeData();
                    PureAssert.AreEqual(1, Scribe_Values.StringLookCount); PureAssert.IsTrue(((RimWorld17WorldCampaignScribeBridge)bridge).IsFaulted);
                } finally { Scribe.mode = LoadSaveMode.Inactive; Scribe_Values.Data.Clear(); }
            });
            runner.Add("FIX05 BUG-018 hit point sentinel only allowed without hit points", delegate {
                Thing t = Item("a", 1); t.HitPoints = -1; RimWorld17ThingMetadata value;
                t.def.useHitPoints = false; PureAssert.IsTrue(RimWorld17ThingMetadataMapper.TryCapture(t, out value)); PureAssert.AreEqual(-1, value.HitPoints);
                t.def.useHitPoints = true; PureAssert.IsFalse(RimWorld17ThingMetadataMapper.TryCapture(t, out value)); PureAssert.IsNull(value);
                t.HitPoints = 0; PureAssert.IsTrue(RimWorld17ThingMetadataMapper.TryCapture(t, out value)); t.def = null; PureAssert.IsFalse(RimWorld17ThingMetadataMapper.TryCapture(t, out value));
            });
            runner.Add("FIX05 BUG-019 partial counts and unrelated targets", delegate {
                Map map = new Map(); Thing item = Item("a", 10); item.Map = map; map.listerThings.AllThings.Add(item);
                Reserve(map, Item("other", 30), 30); Reserve(map, item, 2); Reserve(map, item, 3);
                PureAssert.AreEqual(5, Reserved(map, item)); PureAssert.AreEqual(5, new RimWorld17ColonyMapHost(map).Capture(delegate(Thing x) { return 0; }).Stocks[0].Available);
                Reserve(map, item, Int32.MaxValue); PureAssert.AreEqual(10, Reserved(map, item));
            });
            runner.Add("FIX05 BUG-019 all, nonpositive, physical reservations", delegate {
                Map map = new Map(); Thing item = Item("a", 10); item.Map = map; map.listerThings.AllThings.Add(item);
                foreach (int count in new int[] { ReservationManager.StackCount_All, 0, -2 }) { map.reservationManager.ReservationsReadOnly.Clear(); Reserve(map, item, count); PureAssert.AreEqual(10, Reserved(map, item)); }
                map.reservationManager.ReservationsReadOnly.Clear(); PureAssert.AreEqual(0, Reserved(map, item)); map.physicalInteractionReservationManager.Reserved = item; PureAssert.AreEqual(10, Reserved(map, item));
            });
            runner.Add("FIX05 BUG-020 single evaluation per frame and click routing", delegate {
                int calls = 0; RoutingDashboard? selected = null; var bridge = new RimWorld17ColonyAlertsBridge(); Time.frameCount = 100;
                RimWorld17ColonyAlertsBridge.AlertProvider = delegate { calls++; return Alerts(); };
                RimWorld17ColonyAlertsBridge.OpenDashboard = delegate(RoutingDashboard d) { selected = d; return true; };
                try {
                    PureAssert.IsTrue(bridge.GetReport().Active); PureAssert.AreEqual("Resupply needed", bridge.GetLabel()); PureAssert.IsTrue(bridge.GetExplanation().Value.Contains("site")); Click(bridge); PureAssert.AreEqual(RoutingDashboard.Colony, selected.Value); PureAssert.AreEqual(1, calls);
                    Time.frameCount++; bridge.GetReport(); PureAssert.AreEqual(2, calls);
                    Time.frameCount++; RimWorld17ColonyAlertsBridge.AlertProvider = delegate { return new RoutingAlert[] { new RoutingAlert("world", "nation", RoutingPriority.Critical, RoutingAction.OpenWorldDiplomacy) }; };
                    Click(bridge); PureAssert.AreEqual(RoutingDashboard.World, selected.Value);
                }
                finally { RimWorld17ColonyAlertsBridge.AlertProvider = null; RimWorld17ColonyAlertsBridge.OpenDashboard = null; }
            });
            runner.Add("FIX05 BUG-020 provider, aggregation and click failure contained", delegate {
                int calls = 0; var bridge = new RimWorld17ColonyAlertsBridge(); Time.frameCount = 200; Log.Errors.Clear(); Log.Once.Clear();
                RimWorld17ColonyAlertsBridge.AlertProvider = delegate { calls++; throw new InvalidOperationException("provider"); };
                try {
                    PureAssert.IsFalse(bridge.GetReport().Active); PureAssert.AreEqual("", bridge.GetLabel()); bridge.GetExplanation(); PureAssert.AreEqual(1, calls);
                    Time.frameCount++; bridge.GetReport(); PureAssert.AreEqual(2, calls); PureAssert.AreEqual(1, Log.Errors.Count);
                    Time.frameCount++; RimWorld17ColonyAlertsBridge.AlertProvider = InvalidAlerts; PureAssert.IsFalse(bridge.GetReport().Active);
                    Time.frameCount++; RimWorld17ColonyAlertsBridge.AlertProvider = Alerts; RimWorld17ColonyAlertsBridge.OpenDashboard = delegate(RoutingDashboard d) { throw new Exception("open"); }; Click(bridge); Click(bridge); PureAssert.AreEqual(2, Log.Errors.Count);
                } finally { RimWorld17ColonyAlertsBridge.AlertProvider = null; RimWorld17ColonyAlertsBridge.OpenDashboard = null; }
            });
            runner.Add("FIX05 BUG-021 binder validates prerequisites and is repeatable", delegate {
                RimWorldAdapterContracts.ClearRegisteredCodecValidators();
                RimWorld17ColonyBootstrapBinder.AlertProvider = null; RimWorld17ColonyBootstrapBinder.OpenDashboard = null; RimWorld17ColonyBootstrapBinder.ValidateWorldDiplomacy = null;
                try {
                    PureAssert.Throws<InvalidOperationException>(delegate { RimWorld17ColonyBootstrapBinder.InitializeAll(); });
                    int validations = 0; RimWorld17ColonyBootstrapBinder.AlertProvider = Alerts; RimWorld17ColonyBootstrapBinder.OpenDashboard = delegate(RoutingDashboard d) { return true; };
                    RimWorld17ColonyBootstrapBinder.ValidateWorldDiplomacy = delegate(string xml) { validations++; if (xml != "world") throw new FormatException(); };
                    RimWorld17ColonyBootstrapBinder.InitializeAll(); RimWorld17ColonyBootstrapBinder.InitializeAll();
                    RimWorldAdapterContracts.ValidateCodec("world", RimWorld17BlobCodec.WorldDiplomacy); PureAssert.AreEqual(1, validations);
                    RimWorldAdapterContracts.ValidateCodec(DelegatedLifeXmlCodec.Serialize(new DelegatedLifeEngine("scope", "site")), RimWorld17BlobCodec.DelegatedLife);
                    RimWorldAdapterContracts.ValidateCodec(DelegatedRescueHandoverXmlCodec.ExportXml(new DelegatedRescueHandoverEngine("scope", "site", 5)), RimWorld17BlobCodec.DelegatedRescueHandover);
                    PureAssert.Throws<Exception>(delegate { RimWorldAdapterContracts.ValidateCodec("bad", RimWorld17BlobCodec.DelegatedLife); });
                    PureAssert.IsTrue(Object.ReferenceEquals(RimWorld17ColonyBootstrapBinder.AlertProvider, RimWorld17ColonyAlertsBridge.AlertProvider));
                    PureAssert.IsTrue(Object.ReferenceEquals(RimWorld17ColonyBootstrapBinder.OpenDashboard, RimWorld17ColonyAlertsBridge.OpenDashboard));
                } finally { RimWorldAdapterContracts.ClearRegisteredCodecValidators(); RimWorld17ColonyBootstrapBinder.AlertProvider = null; RimWorld17ColonyBootstrapBinder.OpenDashboard = null; RimWorld17ColonyBootstrapBinder.ValidateWorldDiplomacy = null; RimWorld17ColonyAlertsBridge.AlertProvider = null; RimWorld17ColonyAlertsBridge.OpenDashboard = null; }
            });
        }
    }
}
