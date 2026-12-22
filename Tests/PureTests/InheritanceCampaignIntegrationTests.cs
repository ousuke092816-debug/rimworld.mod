using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Inheritance.Core;
using Inheritance.Colony;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class InheritanceCampaignIntegrationTests
    {
        static InheritanceCampaignFacade New(string route) { return new InheritanceCampaignFacade("scope", "seed", route); }
        static InheritanceCampaignFacade Reload(InheritanceCampaignFacade c) { return CampaignSnapshotXmlCodec.Deserialize(CampaignSnapshotXmlCodec.Serialize(c)); }
        static void Same(InheritanceCampaignFacade a, InheritanceCampaignFacade b) { PureAssert.AreEqual(CampaignSnapshotXmlCodec.Serialize(a), CampaignSnapshotXmlCodec.Serialize(b)); }
        public static void Register(TestSuiteRunner r)
        {
            foreach (var definition in InheritanceStartRoutes.CreateStandardEight())
            {
                string route = definition.Id;
                Action<string, Action> add = delegate(string name, Action action) { r.Add("campaign/" + route + "/" + name, action); };
                add("initial-world", delegate { var c = New(route); PureAssert.AreEqual(route, c.StartRoute.Id); PureAssert.AreEqual(6, c.World.BaselineNations.Count()); PureAssert.AreEqual(24, c.World.BaselineCities.Count()); PureAssert.AreEqual(25, c.ModuleValidation.LoadOrder.Count); });
                add("initial-reload", delegate { var c = New(route); Same(c, Reload(c)); });
                add("one-day-six-nations", delegate { var c = New(route); var turns = c.AdvanceCampaignDays(1); PureAssert.AreEqual(6, turns[0].StrategicTurn.Actions.Select(x => x.NationId).Distinct().Count()); PureAssert.AreEqual(60000L, c.CurrentTick); });
                add("split-days", delegate { var a = New(route); var b = New(route); a.AdvanceCampaignDays(3); b.AdvanceCampaignDays(1); b.AdvanceCampaignDays(2); Same(a, b); });
                add("resume-days", delegate { var a = New(route); a.AdvanceCampaignDays(2); var b = Reload(a); a.AdvanceCampaignDays(2); b.AdvanceCampaignDays(2); Same(a, b); });
                add("diplomacy-reload", delegate { var c = New(route); c.World.ChangeDiplomacy("external", "starmound", "irontree", DiplomacyStance.Allied, 40, 0, 0); var d = Reload(c); PureAssert.AreEqual(40, d.World.GetRelation("starmound", "irontree").Goodwill); Same(c, d); });
                add("visit-envoy-reload", delegate { var c = New(route); c.World.ChangeDiplomacy("ally", "starmound", "irontree", DiplomacyStance.Allied, 40, 0, 0); var v = c.Visits.EnterCity(c.World, "enter", "party", "starmound", "irontree-4", 0); c.Visits.ExecuteEnvoyAction(c.World, "trade", v.Id, EnvoyActionKind.NegotiateTradeCharter, CityDistrictKind.MarketSquare, null, 1, 0); var d = Reload(c); PureAssert.AreEqual(52, d.World.GetRelation("starmound", "irontree").Goodwill); Same(c, d); });
                add("swarm-reload", delegate { var c = New(route); c.World.AdvanceReductionThreat("threat", 850, 0); var a = c.PlanSwarmWave(1000, "wave"); var d = Reload(c); var b = d.PlanSwarmWave(1000, "wave"); PureAssert.AreEqual(a.Digest, b.Digest); PureAssert.IsTrue(a.TotalUnits > 0); PureAssert.AreEqual(c.World.Threat.Phase, d.World.Threat.Phase); });
                add("dlc-reload", delegate { var c = New(route); foreach (var dlc in c.ActiveDlcs) c.Progression.CompleteMilestone("milestone-" + dlc, "INH_DLC_" + dlc + "_1", "actor", c.ActiveDlcs, 0); var d = Reload(c); PureAssert.AreEqual(4, d.Progression.ReadCompletions().Count); Same(c, d); });
                add("capture-reclaim-reload", delegate { var c = New(route); c.World.RecordCityCapture("capture", "irontree-1", "starmound", 0); c.World.RecordCityCapture("recapture", "irontree-1", "irontree", 0); c.World.EvacuateCity("evacuate", "irontree-1", 0); c.World.ReclaimCity("reclaim", "irontree-1", 0); var d = Reload(c); PureAssert.AreEqual(CityGovernanceStatus.Normal, d.World.GetCityGovernanceStatus("irontree-1", 0)); Same(c, d); });
                add("digest-tamper", delegate { var c = New(route); string xml = CampaignSnapshotXmlCodec.Serialize(c); var doc = new XmlDocument(); doc.LoadXml(xml); doc.DocumentElement.SetAttribute("digest", new string('0', 64)); PureAssert.Throws<FormatException>(delegate { CampaignSnapshotXmlCodec.Deserialize(doc.OuterXml); }); });
                add("future-event-rejected", delegate { var c = New(route); c.World.AdvanceReductionThreat("future", 1, 1); PureAssert.Throws<InvalidOperationException>(delegate { CampaignSnapshotXmlCodec.Serialize(c); }); });
            }
            r.Add("campaign/30-and-90-day-reload-continuation", LongCampaign);
            r.Add("campaign/supply-coordinator-scope", Supply);
            r.Add("campaign/rescue-handover-scope", Rescue);
            r.Add("campaign/witness-retirement-scope", Witness);
            r.Add("campaign/export-and-release", Export);
        }
        static void LongCampaign()
        {
            var c = New(InheritanceStartRoutes.CreateStandardEight()[0].Id);
            var first = c.AdvanceCampaignDays(30);
            PureAssert.AreEqual(30, first.Count); PureAssert.IsTrue(first.All(x => x.StrategicTurn.Actions.Count == 6));
            long tick = c.CurrentTick;
            c.World.ChangeDiplomacy("external-ally", "starmound", "irontree", DiplomacyStance.Allied, 40, 0, tick);
            var visit = c.Visits.EnterCity(c.World, "external-visit", "party", "starmound", "irontree-4", tick);
            c.Visits.ExecuteEnvoyAction(c.World, "external-trade", visit.Id, EnvoyActionKind.NegotiateTradeCharter, CityDistrictKind.MarketSquare, null, 1, tick);
            c.World.AdvanceReductionThreat("external-threat", 850, tick);
            PureAssert.IsTrue(c.PlanSwarmWave(1000, "wave").TotalUnits > 0);
            c.Progression.CompleteMilestone("external-dlc", "INH_DLC_Royalty_1", "actor", c.ActiveDlcs, tick);
            c.World.RecordCityCapture("external-capture", "irontree-1", "starmound", tick);
            c.World.RecordCityCapture("external-recapture", "irontree-1", "irontree", tick);
            c.World.EvacuateCity("external-evacuate", "irontree-1", tick);
            c.World.ReclaimCity("external-reclaim", "irontree-1", tick);
            var d = Reload(c); c.AdvanceCampaignDays(60); d.AdvanceCampaignDays(60);
            PureAssert.AreEqual(90, d.CurrentDay); PureAssert.AreEqual(5400000L, d.CurrentTick); Same(c, d);
        }
        static void Supply()
        {
            var c = Reload(New(InheritanceStartRoutes.CreateStandardEight()[0].Id));
            var coordinator = new DelegatedSupplyAndLifeCoordinator(new RationSupplyDeliveryJournal(c.ScopeId), new DelegatedLifeEngine(c.ScopeId, "starmound-1"));
            coordinator.ValidateAll(new FakeSupplyDeliveryLedgerPort(c.ScopeId));
            PureAssert.AreEqual(0, coordinator.CreditedDeliveryIds.Count);
        }
        static void Rescue()
        {
            var c = Reload(New(InheritanceStartRoutes.CreateStandardEight()[0].Id));
            var rescue = new DelegatedRescueHandoverEngine(c.ScopeId, "starmound-1", 1);
            rescue.RegisterOriginalCustody("receipt", "caravan", "entity", "native", "Resident", false, 50f, 0);
            rescue.RecordOriginalCaravanLoss("proof", "caravan", 0, "lost");
            var candidate = new RescueCaravanCandidate("rescue", "player", true, 1, true, 1, 3, 120, 0, 3);
            rescue.PrepareHandover("handover", "prepare", "receipt", "proof", candidate, false, 3, "actor");
            rescue.MarkApplied("handover", 4, "actor", "apply"); rescue.CommitHandover("handover", 5, "actor", "commit");
            var restored = DelegatedRescueHandoverXmlCodec.ImportXml(DelegatedRescueHandoverXmlCodec.ExportXml(rescue));
            PureAssert.AreEqual(0, restored.VerifyIntegrity().Count); PureAssert.AreEqual(1, restored.TotalHandoversCommitted);
        }
        static void Witness()
        {
            var c = Reload(New(InheritanceStartRoutes.CreateStandardEight()[0].Id));
            var e = new SpentWitnessRetirementEngine(c.ScopeId);
            e.RegisterWitness(new SpentFoodWitnessEntry("row", "ration", "first", "second", "identity", 0, "food", "thing", 2, "Meal", "", 100, 0.5f, SpentWitnessSourceStage.Committed, true, true, false));
            PureAssert.AreEqual(1, e.SelectEligibleLiveWitnessIds(1).Count);
            e.PrepareBatch("batch", "actor", "prepare", new[] { "row" }, 10);
            var outcomes = new Dictionary<string, DestroyObservationOutcome> { { "row", DestroyObservationOutcome.VerifiedDestroyedAndRemoved } };
            e.RecordDestroyObservationsAndAdvance("batch", "actor", "apply", outcomes, null, 11);
            e.CommitBatch("batch", "actor", "commit", 12);
            var restored = SpentWitnessRetirementXmlCodec.ImportXml(SpentWitnessRetirementXmlCodec.ExportXml(e));
            PureAssert.AreEqual(SpentWitnessDisposition.CertifiedDisposed, restored.GetDisposition("row")); PureAssert.AreEqual(0, restored.VerifyIntegrity().Count);
        }
        static void Export()
        {
            var c = Reload(New(InheritanceStartRoutes.CreateStandardEight()[0].Id));
            var plan = ContentPackExportPlanner.BuildFullPlan(); var audit = InheritanceReleaseAuditor.AuditStandardCoreSuite();
            PureAssert.IsTrue(plan.ValidationReport.Passed);
            PureAssert.AreEqual(0, plan.ValidationReport.Violations.Count);
            PureAssert.IsTrue(plan.AllFiles.Count > 0);
            if (!audit.Passed) throw new Exception("Release audit: " + String.Join(", ", audit.Violations.ToArray()));
            PureAssert.AreEqual(c.ModuleValidation.LoadOrder.Count, audit.Manifest.ModuleCount); PureAssert.AreEqual(8, audit.Manifest.StartRouteCount);
        }
    }
}
