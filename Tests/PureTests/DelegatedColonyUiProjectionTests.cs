using System;
using System.Collections.Generic;
using System.Linq;
using Inheritance.Colony;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class DelegatedColonyUiProjectionTests
    {
        static void Text(string value) { PureAssert.IsFalse(String.IsNullOrWhiteSpace(value)); }
        static RescueEligibilityReport Report(params RescueEligibilityFailure[] failures)
        { return new RescueEligibilityReport(new List<RescueEligibilityFailure>(failures), new List<string>(), 0, 0); }
        static DelegatedSupplyAndLifeCoordinator Coordinator(string site)
        { return new DelegatedSupplyAndLifeCoordinator(new RationSupplyDeliveryJournal("scope"), new DelegatedLifeEngine("scope", site)); }
        static ColonyUiSiteInput Site(string id, DelegatedOperatingModeLabel mode)
        { return new ColonyUiSiteInput(id, Coordinator(id), mode, ColonyPhysicalSourceKind.SharedWarehouse, "warehouse"); }
        static SpentWitnessRetirementEngine Retirement()
        {
            var e = new SpentWitnessRetirementEngine("scope");
            e.RegisterWitness(new SpentFoodWitnessEntry("a", "ration", "first", "second", "identity", 0, "food", "thing-a", 2, "Meal", "", 100, 0.5f, SpentWitnessSourceStage.Committed, true, true, false));
            return e;
        }
        static SpentWitnessRetirementEngine Retired(int phase, DestroyObservationOutcome outcome)
        {
            var e = Retirement();
            if (phase > 0) e.PrepareBatch("batch", "actor", "prepare", new[] { "a" }, 10);
            if (phase > 1) e.RecordDestroyObservationsAndAdvance("batch", "actor", "apply", new Dictionary<string, DestroyObservationOutcome> { { "a", outcome } }, new Dictionary<string, string> { { "a", "failure" } }, 11);
            if (phase == 3) e.CommitBatch("batch", "actor", "commit", 12);
            return e;
        }
        static DelegatedColonyDashboardProjection Dashboard(ColonyUiSiteInput[] sites, MultiSiteLogisticsPlannerEngine logistics, DelegatedRescueHandoverEngine[] rescues, SpentWitnessRetirementEngine retirement, ColonyUiLanguage language)
        { return DelegatedColonyUiProjector.ProjectDashboard(sites, logistics, rescues, retirement, retirement.AuditConservation(new[] { "thing-a" }), 10, language); }
        static DelegatedRescueHandoverEngine Rescue()
        {
            var e = new DelegatedRescueHandoverEngine("scope", "site", 5);
            e.RegisterOriginalCustody("receipt", "original", "entity", "native", "Resident", false, 40, 1);
            e.RecordOriginalCaravanLoss("proof", "original", 2, "lost");
            e.PrepareHandover("handover", "prepare", "receipt", "proof", new RescueCaravanCandidate("rescue", "player", true, 5, true, 1, 3, 120, 0, 3), false, 3, "actor");
            return e;
        }
        static void AddAlert(DelegatedLifeEngine e, string entity, string name, string reason, LifeAlertSeverity severity, float days, int count)
        {
            e.InternalAlerts.Add(new LifeAlertRecord { SiteId = e.SiteId, EntityId = entity, ResidentName = name, ReasonCode = reason, Severity = severity, RecommendedAction = LifeRecommendedAction.SupplyFood, RemainingFoodDays = days, AggregatedOccurrences = count });
        }
        public static void Register(TestSuiteRunner runner)
        {
            foreach (ColonyUiLanguage languageValue in new[] { ColonyUiLanguage.English, ColonyUiLanguage.Japanese }) {
                ColonyUiLanguage language = languageValue;
                foreach (DelegatedOperatingModeLabel modeValue in Enum.GetValues(typeof(DelegatedOperatingModeLabel))) {
                    DelegatedOperatingModeLabel mode = modeValue;
                    runner.Add("colony-ui/mode/" + language + "/" + mode, delegate {
                        string text = DelegatedColonyUiProjector.CurrentMode(mode, language); Text(text);
                        foreach (DelegatedOperatingModeLabel other in Enum.GetValues(typeof(DelegatedOperatingModeLabel))) if (other != mode) PureAssert.AreNotEqual(text, DelegatedColonyUiProjector.CurrentMode(other, language));
                        var e = Retirement(); var p = Dashboard(new[] { Site("site", mode) }, new MultiSiteLogisticsPlannerEngine("scope"), new DelegatedRescueHandoverEngine[0], e, language);
                        PureAssert.AreEqual(mode, p.SiteStatuses[0].Mode); PureAssert.AreEqual(text, p.SiteStatuses[0].CurrentModeText); Text(p.SiteStatuses[0].PhysicalSourceText); Text(p.SiteStatuses[0].NextStepText);
                    });
                }
                foreach (RescueEligibilityFailure failureValue in Enum.GetValues(typeof(RescueEligibilityFailure))) {
                    if (failureValue == RescueEligibilityFailure.None) continue;
                    RescueEligibilityFailure failure = failureValue;
                    for (int checkValue = 0; checkValue < 3; checkValue++) {
                        int check = checkValue;
                        runner.Add("colony-ui/checklist/" + language + "/" + failure + "/" + check, delegate {
                            var items = DelegatedColonyUiProjector.ProjectRescueChecklist(Report(failure), language);
                            PureAssert.AreEqual(13, items.Count); var item = items.Single(x => x.Failure == failure);
                            if (check == 0) { PureAssert.IsTrue(item.Evaluated); PureAssert.IsFalse(item.Pass); Text(item.RequirementTitle); }
                            if (check == 1) { Text(item.ReasonText); Text(item.NextStepText); PureAssert.AreNotEqual(DelegatedColonyUiProjector.ProjectRescueChecklist(Report(), language).Single(x => x.Failure == failure).ReasonText, item.ReasonText); }
                            if (check == 2) { var other = items.First(x => x.Failure != failure && x.Failure != RescueEligibilityFailure.EngineFaulted); PureAssert.AreEqual(failure != RescueEligibilityFailure.InvalidArgument, other.Evaluated); PureAssert.AreEqual(other.Evaluated, other.Pass); }
                        });
                    }
                }
                runner.Add("colony-ui/checklist/eligible/" + language, delegate {
                    var receipt = new ImmutableCustodyReceipt("r", "scope", "site", 5, "orig", "entity", "native", "Name", false, 40, 1, RescueCustodyStatus.ActiveAlive);
                    var proof = new OriginalCaravanLossProof("proof", "orig", "site", 5, 2, "lost", true);
                    var candidate = new RescueCaravanCandidate("rescue", "player", true, 5, true, 1, 3, 120, 0, 3);
                    var report = RescueCaravanEligibilityEvaluator.Evaluate(receipt, proof, candidate, false, null, null, false, "");
                    PureAssert.IsTrue(report.IsEligible); var items = DelegatedColonyUiProjector.ProjectRescueChecklist(report, language);
                    PureAssert.AreEqual(13, items.Count); foreach (var item in items) { PureAssert.IsTrue(item.Evaluated && item.Pass); Text(item.RequirementTitle); Text(item.ReasonText); Text(item.NextStepText); }
                });
                foreach (int phaseValue in new[] { 0, 1, 2, 3 }) {
                    int phase = phaseValue;
                    runner.Add("colony-ui/retirement/phase/" + language + "/" + phase, delegate {
                        var e = Retired(phase, DestroyObservationOutcome.VerifiedDestroyedAndRemoved);
                        var report = e.AuditConservation(phase < 2 ? new[] { "thing-a" } : new string[0]);
                        var p = DelegatedColonyUiProjector.ProjectRetirementSafety(e, report, language);
                        PureAssert.AreEqual(phase < 2 ? 2 : 0, p.LiveCount); PureAssert.AreEqual(phase == 2 ? 2 : 0, p.PendingCommitCount); PureAssert.AreEqual(phase == 3 ? 2 : 0, p.CertifiedDisposedCount); PureAssert.AreEqual(phase == 0, p.CanPrepareNewBatch);
                        if (!p.CanPrepareNewBatch) Text(p.BlockingReason);
                    });
                }
                foreach (DestroyObservationOutcome outcomeValue in new[] { DestroyObservationOutcome.StillPresentAfterException, DestroyObservationOutcome.MissingAfterCallbackException, DestroyObservationOutcome.MovedToOtherHolderAnomaly }) {
                    DestroyObservationOutcome outcome = outcomeValue;
                    runner.Add("colony-ui/retirement/held/" + language + "/" + outcome, delegate {
                        var e = Retired(2, outcome); var report = e.AuditConservation(outcome == DestroyObservationOutcome.StillPresentAfterException ? new[] { "thing-a" } : new string[0]);
                        var p = DelegatedColonyUiProjector.ProjectRetirementSafety(e, report, language);
                        PureAssert.AreEqual(2, p.UnresolvedCount); PureAssert.AreEqual(outcome == DestroyObservationOutcome.StillPresentAfterException ? 1 : 0, p.UnresolvedStillPresentCount); PureAssert.IsFalse(p.CanPrepareNewBatch); Text(p.BlockingReason); Text(p.WarningText);
                    });
                }
                runner.Add("colony-ui/retirement/unbalanced/" + language, delegate { var e = Retirement(); var p = DelegatedColonyUiProjector.ProjectRetirementSafety(e, e.AuditConservation(new string[0]), language); PureAssert.IsFalse(p.CanPrepareNewBatch); Text(p.BlockingReason); });
                runner.Add("colony-ui/retirement/fault/" + language, delegate { var e = Retirement(); var report = e.AuditConservation(new[] { "thing-a" }); typeof(SpentWitnessRetirementEngine).GetProperty("IsFaulted").GetSetMethod(true).Invoke(e, new object[] { true }); var p = DelegatedColonyUiProjector.ProjectRetirementSafety(e, report, language); PureAssert.IsFalse(p.CanPrepareNewBatch); Text(p.BlockingReason); });
                runner.Add("colony-ui/alerts/" + language, delegate {
                    var site = Site("site", DelegatedOperatingModeLabel.SuspendedShortage); var life = site.Coordinator.LifeEngine;
                    AddAlert(life, "a", "Alice", "FoodShortage", LifeAlertSeverity.Critical, 1.25f, 2); AddAlert(life, "a", "Alice", "FoodShortage", LifeAlertSeverity.Critical, 0.5f, 3); AddAlert(life, "b", "Bob", "FoodShortage", LifeAlertSeverity.Warning, 0.1f, 1);
                    var e = Retirement(); var p = Dashboard(new[] { site }, new MultiSiteLogisticsPlannerEngine("scope"), new DelegatedRescueHandoverEngine[0], e, language);
                    PureAssert.AreEqual(2, p.AlertCards.Count); PureAssert.AreEqual(2, p.ResupplyPriorityList.Count); var a = p.ResupplyPriorityList[0]; PureAssert.AreEqual("Alice", a.ResidentName); PureAssert.AreEqual(5, a.AggregatedCount); PureAssert.IsTrue(a.RemainingFoodDaysText.StartsWith("0.5"));
                    foreach (var card in p.AlertCards) { Text(card.CurrentModeText); Text(card.PhysicalSourceText); Text(card.NextStepText); PureAssert.AreEqual(ColonyQuickActionKind.Resupply, card.QuickActionKinds[0]); }
                });
                runner.Add("colony-ui/alerts/severity-change/" + language, delegate {
                    var site = Site("site", DelegatedOperatingModeLabel.SuspendedShortage); var life = site.Coordinator.LifeEngine;
                    AddAlert(life, "a", "Alice", "FoodShortage", LifeAlertSeverity.Warning, 2f, 2);
                    AddAlert(life, "a", "Alice", "FoodShortage", LifeAlertSeverity.Critical, 0.5f, 1);
                    var e = Retirement(); var p = Dashboard(new[] { site }, new MultiSiteLogisticsPlannerEngine("scope"), new DelegatedRescueHandoverEngine[0], e, language);
                    PureAssert.AreEqual(1, p.AlertCards.Count); PureAssert.AreEqual(1, p.ResupplyPriorityList.Count);
                    PureAssert.AreEqual(3, p.AlertCards[0].AggregatedCount); PureAssert.AreEqual(LifeAlertSeverity.Critical, p.AlertCards[0].Severity); PureAssert.IsTrue(p.AlertCards[0].RemainingFoodDaysText.StartsWith("0.5"));
                });
                runner.Add("colony-ui/alerts/action-change/" + language, delegate {
                    var site = Site("site", DelegatedOperatingModeLabel.SuspendedShortage); var life = site.Coordinator.LifeEngine;
                    AddAlert(life, "a", "Alice", "FoodShortage", LifeAlertSeverity.Warning, 2f, 1);
                    AddAlert(life, "a", "Alice", "FoodShortage", LifeAlertSeverity.Critical, 1f, 1);
                    life.InternalAlerts[1].RecommendedAction = LifeRecommendedAction.RescueOrReturn;
                    var e = Retirement(); var p = Dashboard(new[] { site }, new MultiSiteLogisticsPlannerEngine("scope"), new DelegatedRescueHandoverEngine[0], e, language);
                    PureAssert.AreEqual(1, p.AlertCards.Count); PureAssert.AreEqual(ColonyQuickActionKind.RescueOrReturnResident, p.AlertCards[0].QuickActionKinds[0]); Text(p.AlertCards[0].NextStepText);
                });
                runner.Add("colony-ui/dashboard/faulted-logistics/" + language, delegate {
                    var e = Retirement(); var logistics = new MultiSiteLogisticsPlannerEngine("scope");
                    typeof(MultiSiteLogisticsPlannerEngine).GetProperty("IsFaulted").GetSetMethod(true).Invoke(logistics, new object[] { true });
                    var p = Dashboard(new[] { Site("site", DelegatedOperatingModeLabel.DelegatedLifeActive) }, logistics, new DelegatedRescueHandoverEngine[0], e, language);
                    PureAssert.AreEqual(DelegatedOperatingModeLabel.FaultedRecoveryRequired, p.SiteStatuses[0].Mode); PureAssert.AreEqual(0, p.MultiSiteRouteSummaries.Count); Text(p.SiteStatuses[0].NextStepText);
                });
                runner.Add("colony-ui/dashboard/full/" + language, delegate {
                    var e = Retirement(); var logistics = new MultiSiteLogisticsPlannerEngine("scope"); logistics.RegisterRoute("route", "src", "site", "Meal", 10, 20, 0);
                    var sites = new[] { Site("site", DelegatedOperatingModeLabel.DelegatedLifeActive), Site("other", DelegatedOperatingModeLabel.FrozenCustody) }; var rescues = new[] { Rescue() };
                    var p = Dashboard(sites, logistics, rescues, e, language); var other = Dashboard(sites.Reverse().ToArray(), logistics, rescues, e, language);
                    PureAssert.AreEqual(2, p.SiteStatuses.Count); PureAssert.AreEqual("other", p.SiteStatuses[0].SiteId); PureAssert.AreEqual(1, p.MultiSiteRouteSummaries.Count); PureAssert.AreEqual(20, p.MultiSiteRouteSummaries[0].Capacity); PureAssert.AreEqual(1, p.ActiveRescueHandovers.Count); PureAssert.AreEqual("Resident", p.ActiveRescueHandovers[0].ResidentName); Text(p.ActiveRescueHandovers[0].NextStepText); Text(p.MultiSiteRouteSummaries[0].StatusText); PureAssert.AreEqual(64, p.ProjectionDigest.Length); PureAssert.AreEqual(p.ProjectionDigest, other.ProjectionDigest);
                    var translated = Dashboard(sites, logistics, rescues, e, language == ColonyUiLanguage.English ? ColonyUiLanguage.Japanese : ColonyUiLanguage.English); PureAssert.AreEqual(p.SiteStatuses.Count, translated.SiteStatuses.Count); PureAssert.AreEqual(p.ActiveRescueHandovers[0].HandoverId, translated.ActiveRescueHandovers[0].HandoverId); PureAssert.AreEqual(p.MultiSiteRouteSummaries[0].RouteId, translated.MultiSiteRouteSummaries[0].RouteId); PureAssert.AreNotEqual(p.ProjectionDigest, translated.ProjectionDigest);
                });
            }
            runner.Add("colony-ui/invalid/language", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { DelegatedColonyUiProjector.CurrentMode(DelegatedOperatingModeLabel.FrozenCustody, (ColonyUiLanguage)99); }); });
            runner.Add("colony-ui/invalid/mode", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { DelegatedColonyUiProjector.CurrentMode((DelegatedOperatingModeLabel)99, ColonyUiLanguage.English); }); });
            runner.Add("colony-ui/invalid/report", delegate { PureAssert.Throws<ArgumentNullException>(delegate { DelegatedColonyUiProjector.ProjectRescueChecklist(null, ColonyUiLanguage.English); }); });
            runner.Add("colony-ui/invalid/duplicate-failure", delegate { PureAssert.Throws<ArgumentException>(delegate { DelegatedColonyUiProjector.ProjectRescueChecklist(Report(RescueEligibilityFailure.DifferentTile, RescueEligibilityFailure.DifferentTile), ColonyUiLanguage.English); }); });
            runner.Add("colony-ui/invalid/safety", delegate { PureAssert.Throws<ArgumentNullException>(delegate { DelegatedColonyUiProjector.ProjectRetirementSafety(null, null, ColonyUiLanguage.English); }); });
            runner.Add("colony-ui/invalid/dashboard", delegate { PureAssert.Throws<ArgumentNullException>(delegate { DelegatedColonyUiProjector.ProjectDashboard(null, null, null, null, null, 0, ColonyUiLanguage.English); }); });
            runner.Add("colony-ui/invalid/duplicate-site", delegate { var e = Retirement(); var s = Site("site", DelegatedOperatingModeLabel.FrozenCustody); PureAssert.Throws<ArgumentException>(delegate { Dashboard(new[] { s, s }, new MultiSiteLogisticsPlannerEngine("scope"), new DelegatedRescueHandoverEngine[0], e, ColonyUiLanguage.English); }); });
            runner.Add("colony-ui/invalid/tick", delegate { var e = Retirement(); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { DelegatedColonyUiProjector.ProjectDashboard(new ColonyUiSiteInput[0], new MultiSiteLogisticsPlannerEngine("scope"), new DelegatedRescueHandoverEngine[0], e, e.AuditConservation(new[] { "thing-a" }), -1, ColonyUiLanguage.English); }); });
        }
    }
}
