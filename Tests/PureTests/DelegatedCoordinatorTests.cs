using System;
using System.Linq;
using Inheritance.Colony;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class DelegatedCoordinatorTests
    {
        private sealed class Fixture
        {
            public RationSupplyDeliveryJournal Journal = new RationSupplyDeliveryJournal("scope");
            public FakeSupplyDeliveryLedgerPort Ledger = new FakeSupplyDeliveryLedgerPort("scope");
            public FakeSupplyDeliveryClock Clock = new FakeSupplyDeliveryClock();
            public FakeSupplyNativePort Native = new FakeSupplyNativePort();
            public DelegatedLifeEngine Life = new DelegatedLifeEngine("scope", "city");
            public DelegatedSupplyAndLifeCoordinator Coordinator;
            public SupplyDeliverySourceManifest Manifest;
            public RationSupplyDeliverySnapshot Snapshot;
            public Fixture(float food = 2f, bool resident = true, string site = "city")
            {
                Life = new DelegatedLifeEngine("scope", site);
                if (resident) {
                    Life.RegisterResident(new DelegatedResidentSpec("entity", "recipient", "Resident", site, "store", 1.6f, food, true, null));
                    Life.ScheduleLifeStartNextDay("start", "entity", "standard", 1000);
                    Life.ActivateScheduledLife("entity", 60000);
                }
                Manifest = new SupplyDeliverySourceManifest("scope", "actor", "transfer", new string('a', 64), "intent", new string('b', 64), "arm", "entity", "recipient", "city", "store", "caravan", "source", "source-entity", "person", "food", "Meal", null, 1, 5, 100, 0.9f, 1.6f);
                Ledger.RegisterArmedTransfer(Manifest);
                Native.BeforeObservation = SupplyDeliveryTestFactory.Observation(Manifest);
                Native.AfterMoveObservation = SupplyDeliveryTestFactory.Observation(Manifest, true);
                Coordinator = new DelegatedSupplyAndLifeCoordinator(Journal, Life);
            }
            public void Prepare() { Snapshot = Journal.Prepare(Ledger, Clock, "actor", "apply", "transfer"); }
            public void Apply() { Snapshot = Journal.ApplyNativeMove(Ledger, Native, Clock, "actor", Snapshot.Id); }
            public void Commit() { Snapshot = Journal.CommitDelivery(Ledger, Clock, "actor", "complete", Snapshot.Id); }
            public CoordinatedSupplyResult Execute() { return Coordinator.ExecuteSupplyAndCredit(Ledger, Native, Clock, "actor", "apply", "complete", "transfer"); }
            public void Restore() {
                Journal = RationSupplyDeliveryXmlCodec.Deserialize(RationSupplyDeliveryXmlCodec.Serialize(Journal), "scope");
                Life = DelegatedLifeXmlCodec.Deserialize(DelegatedLifeXmlCodec.Serialize(Life), "scope");
                Coordinator = new DelegatedSupplyAndLifeCoordinator(Journal, Life);
            }
        }
        public static void Register(TestSuiteRunner r)
        {
            r.Add("coordinator null journal", delegate { PureAssert.Throws<ArgumentNullException>(delegate { new DelegatedSupplyAndLifeCoordinator(null, new DelegatedLifeEngine("scope", "city")); }); });
            r.Add("coordinator null life", delegate { PureAssert.Throws<ArgumentNullException>(delegate { new DelegatedSupplyAndLifeCoordinator(new RationSupplyDeliveryJournal("scope"), null); }); });
            r.Add("coordinator different scopes", delegate { PureAssert.Throws<InvalidOperationException>(delegate { new DelegatedSupplyAndLifeCoordinator(new RationSupplyDeliveryJournal("x"), new DelegatedLifeEngine("scope", "city")); }); });
            r.Add("coordinator validate empty", delegate { var f = new Fixture(); f.Coordinator.ValidateAll(f.Ledger); });
            r.Add("coordinator validate prepared", delegate { var f = new Fixture(); f.Prepare(); f.Coordinator.ValidateAll(f.Ledger); });
            r.Add("coordinator validate committed credited", delegate { var f = new Fixture(); f.Execute(); f.Coordinator.ValidateAll(f.Ledger); });
            r.Add("coordinator validate restored", delegate { var f = new Fixture(); f.Execute(); f.Restore(); f.Coordinator.ValidateAll(f.Ledger); });
            r.Add("coordinator validate wrong ledger scope", delegate { var f = new Fixture(); PureAssert.Throws<InvalidOperationException>(delegate { f.Coordinator.ValidateAll(new FakeSupplyDeliveryLedgerPort("other")); }); });
            r.Add("coordinator validate tampered journal", delegate { var f = new Fixture(); f.Prepare(); f.Journal.InternalRecords[0].PrepareDigest = "bad"; PureAssert.Throws<InvalidOperationException>(delegate { f.Coordinator.ValidateAll(f.Ledger); }); });
            r.Add("coordinator validate tampered life", delegate { var f = new Fixture(); f.Life.EvaluateAndPlanInterval("iv", "entity", 75000, "proof"); f.Life.InternalIntervals[0].Digest = "bad"; PureAssert.Throws<InvalidOperationException>(delegate { f.Coordinator.ValidateAll(f.Ledger); }); });
            r.Add("coordinator validate faulted journal", delegate { var f = new Fixture(); f.Ledger.FailOnCommitProof = delegate(string x) { return true; }; PureAssert.Throws<InvalidOperationException>(f.Prepare); PureAssert.Throws<InvalidOperationException>(delegate { f.Coordinator.ValidateAll(f.Ledger); }); });
            r.Add("coordinator validate faulted life", delegate { var f = new Fixture(); FaultLife(f); PureAssert.Throws<InvalidOperationException>(delegate { f.Coordinator.ValidateAll(f.Ledger); }); });
            for (int i = 0; i < 4; i++) { int n = i; r.Add("coordinator lock phase " + n, delegate { LockPhase(n); }); }
            for (int i = 0; i < 7; i++) { int n = i; r.Add("coordinator transport axis " + n, delegate { Conflict(n); }); }
            r.Add("coordinator transport exception", delegate { var f = new Fixture(); f.Prepare(); PureAssert.IsFalse(f.Coordinator.HasActiveConflictForTransport(f.Ledger, new TransportConflictProbe("city", null, null, null), "transfer")); });
            r.Add("coordinator transport released on commit", delegate { var f = new Fixture(); f.Prepare(); f.Apply(); f.Commit(); PureAssert.IsFalse(f.Coordinator.HasActiveConflictForTransport(f.Ledger, new TransportConflictProbe("city", null, null, null))); });
            r.Add("coordinator shortage delivery clears alert", Shortage);
            r.Add("coordinator delivery replay", Replay);
            r.Add("coordinator restored execute replay", delegate { RestoredReplay(false); });
            r.Add("coordinator restored direct replay", delegate { RestoredReplay(true); });
            r.Add("coordinator restored id exposed", delegate { var f = new Fixture(); var a = f.Execute(); f.Restore(); PureAssert.AreEqual(a.Delivery.Id, f.Coordinator.CreditedDeliveryIds[0]); });
            r.Add("coordinator direct replay", delegate { var f = new Fixture(); var a = f.Execute(); var b = f.Coordinator.CreditCommittedDeliveryOnce(a.Delivery); PureAssert.IsTrue(b.WasAlreadyCredited); PureAssert.AreEqual(0f, b.CreditedNutrition); });
            r.Add("coordinator other site rejected", delegate { var f = new Fixture(2f, true, "other"); long sequence = f.Ledger.NextSequence; PureAssert.Throws<InvalidOperationException>(delegate { f.Execute(); }); PureAssert.AreEqual(0, f.Coordinator.CreditedDeliveryIds.Count); PureAssert.AreEqual(0, f.Native.MoveCallCount); PureAssert.AreEqual(0, f.Journal.RecordCount); PureAssert.AreEqual(0, f.Coordinator.BuildDeliveryLockKeys(f.Ledger).Count); PureAssert.AreEqual(sequence, f.Ledger.NextSequence); });
            r.Add("coordinator site changes during prepare", delegate {
                var f = new Fixture(); int reads = 0; long sequence = f.Ledger.NextSequence;
                f.Ledger.OnIsArmedTransferCurrent = delegate { if (++reads == 2) f.Ledger.RegisterArmedTransfer(new SupplyDeliverySourceManifest("scope", "actor", "transfer", new string('a', 64), "intent", new string('b', 64), "arm", "entity", "recipient", "other", "store", "caravan", "source", "source-entity", "person", "food", "Meal", null, 1, 5, 100, 0.9f, 1.6f)); };
                PureAssert.Throws<InvalidOperationException>(delegate { f.Execute(); }); PureAssert.AreEqual(0, f.Journal.RecordCount); PureAssert.AreEqual(sequence, f.Ledger.NextSequence); PureAssert.AreEqual(0, f.Native.MoveCallCount);
            });
            r.Add("coordinator missing resident does not credit", delegate { var f = new Fixture(2f, false); PureAssert.Throws<InvalidOperationException>(delegate { f.Execute(); }); PureAssert.AreEqual(0, f.Coordinator.CreditedDeliveryIds.Count); });
            r.Add("coordinator null delivery", delegate { var f = new Fixture(); PureAssert.Throws<ArgumentNullException>(delegate { f.Coordinator.CreditCommittedDeliveryOnce(null); }); });
            for (int i = 0; i < 3; i++) { int n = i; r.Add("coordinator reject uncommitted credit " + n, delegate { Uncommitted(n); }); }
            for (int i = 0; i < 5; i++) { int n = i; r.Add("coordinator delivery failure no credit " + n, delegate { DeliveryFailure(n); }); }
            for (int i = 0; i < 5; i++) { int n = i; r.Add("coordinator credit properties " + n, delegate { CreditProperty(n); }); }
            r.Add("coordinator priority empty", delegate { var f = new Fixture(); PureAssert.AreEqual(0, f.Coordinator.BuildResupplyPriorities().Count); });
            for (int i = 0; i < 10; i++) { int n = i; r.Add("coordinator priority ordering " + n, delegate { Priority(n); }); }
            r.Add("coordinator release succeeds", delegate { var f = new Fixture(); PureAssert.IsTrue(f.Coordinator.TryReleaseResidentToNative("entity", "recipient").CanRelease); PureAssert.AreEqual(LifeResponsibilityMode.NativeActive, f.Life.GetResponsibilityMode("entity")); });
            for (int i = 0; i < 16; i++) { int n = i; r.Add("coordinator release block " + n, delegate { ReleaseBlock(n); }); }
            r.Add("coordinator release multiple sorted", MultipleReasons);
            for (int i = 0; i < 5; i++) { int n = i; r.Add("coordinator release finished state " + n, delegate { Finished(n); }); }
        }
        private static void FaultLife(Fixture f) { f.Life.EvaluateAndPlanInterval("iv", "entity", 75000, "proof"); f.Life.InternalIntervals[0].Digest = "bad"; PureAssert.Throws<InvalidOperationException>(delegate { f.Life.Validate(); }); f.Life.InternalIntervals.Clear(); PureAssert.IsTrue(f.Life.IsFaulted); }
        private static void LockPhase(int n) { var f = new Fixture(); f.Prepare(); if (n == 1 || n == 3) f.Apply(); if (n == 3) f.Commit(); if (n == 2) { f.Journal.InternalRecords[0].Phase = RationSupplyDeliveryPhase.Unresolved; f.Journal.InternalRecords[0].FailureReason = "ambiguous"; } PureAssert.AreEqual(n != 3, f.Coordinator.BuildDeliveryLockKeys(f.Ledger)[0].IsActive); }
        private static void Conflict(int n) { var f = new Fixture(); f.Prepare(); var p = new TransportConflictProbe(n == 0 ? "city" : "other", n == 1 ? "city" : "other", n == 2 ? new[] { "entity" } : n == 3 ? new[] { "source-entity" } : null, n == 4 ? new[] { "food" } : n == 5 ? new[] { "recipient" } : n == 6 ? new[] { "source" } : null); PureAssert.IsTrue(f.Coordinator.HasActiveConflictForTransport(f.Ledger, p)); }
        private static void Shortage() { var f = new Fixture(0.1f); f.Life.EvaluateAndPlanInterval("held", "entity", 75000, null); PureAssert.IsTrue(f.Life.IsWorkSuspended("entity")); PureAssert.AreEqual(1, f.Coordinator.BuildResupplyPriorities().Count); var a = f.Execute(); PureAssert.IsFalse(a.WasAlreadyCredited); PureAssert.AreEqual(4.5f, a.CreditedNutrition); PureAssert.IsFalse(a.WorkSuspendedAfter); PureAssert.AreEqual(0, f.Coordinator.BuildResupplyPriorities().Count); }
        private static void Replay() { var f = new Fixture(); var a = f.Execute(); int moves = f.Native.MoveCallCount; var b = f.Execute(); PureAssert.AreEqual(moves, f.Native.MoveCallCount); PureAssert.IsTrue(b.WasAlreadyCredited); PureAssert.AreEqual(0f, b.CreditedNutrition); PureAssert.AreEqual(a.ResidentNutritionAfter, b.ResidentNutritionAfter); }
        private static void RestoredReplay(bool direct) { var f = new Fixture(); var a = f.Execute(); int moves = f.Native.MoveCallCount; f.Restore(); var b = direct ? f.Coordinator.CreditCommittedDeliveryOnce(f.Journal.ReadSnapshots(f.Ledger)[0]) : f.Execute(); PureAssert.IsTrue(b.WasAlreadyCredited); PureAssert.AreEqual(0f, b.CreditedNutrition); PureAssert.AreEqual(a.ResidentNutritionAfter, b.ResidentNutritionAfter); PureAssert.AreEqual(moves, f.Native.MoveCallCount); }
        private static void Uncommitted(int n) { var f = new Fixture(); f.Prepare(); if (n == 1) f.Apply(); if (n == 2) { f.Journal.InternalRecords[0].Phase = RationSupplyDeliveryPhase.Unresolved; f.Journal.InternalRecords[0].FailureReason = "ambiguous"; f.Snapshot = f.Journal.ReadSnapshots(f.Ledger)[0]; } PureAssert.Throws<InvalidOperationException>(delegate { f.Coordinator.CreditCommittedDeliveryOnce(f.Snapshot); }); PureAssert.AreEqual(0, f.Coordinator.CreditedDeliveryIds.Count); PureAssert.AreEqual(2f, f.Life.GetResidentNutrition("entity")); }
        private static void DeliveryFailure(int n) { var f = new Fixture(); if (n == 0) f.Native.BeforeObservation = null; if (n >= 1 && n <= 3) { f.Native.MoveException = new InvalidOperationException("move"); f.Native.AfterFaultObservation = n == 1 ? SupplyDeliveryTestFactory.Observation(f.Manifest) : n == 2 ? SupplyDeliveryTestFactory.Observation(f.Manifest, true) : null; } if (n == 4) f.Ledger.FailOnCommitProof = delegate(string c) { return c.StartsWith(RationSupplyDeliveryJournal.CompletePrefix, StringComparison.Ordinal); }; PureAssert.Throws<InvalidOperationException>(delegate { f.Execute(); }); PureAssert.AreEqual(2f, f.Life.GetResidentNutrition("entity")); PureAssert.AreEqual(0, f.Coordinator.CreditedDeliveryIds.Count); if (n > 0) PureAssert.IsTrue(f.Journal.IsFaulted); }
        private static void CreditProperty(int n) { var f = new Fixture(); var a = f.Execute(); if (n == 0) PureAssert.AreEqual(4.5f, a.CreditedNutrition); if (n == 1) PureAssert.AreEqual(6.5f, a.ResidentNutritionAfter); if (n == 2) PureAssert.IsFalse(a.WasAlreadyCredited); if (n == 3) PureAssert.AreEqual(1, f.Coordinator.CreditedDeliveryIds.Count); if (n == 4) PureAssert.AreEqual(RationSupplyDeliveryPhase.Committed, a.Delivery.Phase); }
        private static void Alert(Fixture f, string entity, LifeAlertSeverity severity, float days, string reason) { f.Life.InternalAlerts.Add(new LifeAlertRecord { SiteId = "city", EntityId = entity, ResidentName = entity, Severity = severity, RemainingFoodDays = days, ReasonCode = reason, RecommendedAction = LifeRecommendedAction.SupplyFood, AggregatedOccurrences = 1 }); }
        private static void Priority(int n) { var f = new Fixture(); Alert(f, "z", LifeAlertSeverity.Warning, 0.1f, "FoodShortage"); Alert(f, "b", LifeAlertSeverity.Critical, 0.5f, "FoodShortage"); Alert(f, "a", LifeAlertSeverity.Critical, 0.5f, "FoodShortage"); Alert(f, "c", LifeAlertSeverity.Critical, 0.2f, "FoodShortage"); Alert(f, "ignored", LifeAlertSeverity.Critical, 0f, "UnresolvedInterval"); var q = f.Coordinator.BuildResupplyPriorities(); string[] expected = { "c", "a", "b", "z" }; if (n < 4) PureAssert.AreEqual(expected[n], q[n].EntityId); else if (n == 4) PureAssert.AreEqual(4, q.Count); else if (n == 5) PureAssert.AreEqual(LifeAlertSeverity.Critical, q[0].Severity); else if (n == 6) PureAssert.AreEqual(LifeAlertSeverity.Warning, q[3].Severity); else if (n == 7) PureAssert.AreEqual(0.2f, q[0].RemainingFoodDays); else if (n == 8) PureAssert.AreEqual(1, q[0].AggregatedOccurrences); else PureAssert.IsFalse(q.Any(x => x.EntityId == "ignored")); }
        private static void ReleaseBlock(int n) { var f = new Fixture(); string reason; if (n == 0) { f.Ledger.FailOnCommitProof = delegate(string x) { return true; }; PureAssert.Throws<InvalidOperationException>(f.Prepare); f.Life.RegisterResident(new DelegatedResidentSpec("other", "other-native", "Other", "city", "other-store", 1.6f, 2f, true, null)); f.Life.ScheduleLifeStartNextDay("other-start", "other", "standard", 1000); f.Life.ActivateScheduledLife("other", 60000); reason = "DeliveryJournalFaulted"; } else if (n == 1) { FaultLife(f); reason = "LifeEngineFaulted"; } else if (n == 2 || n == 3) { f.Prepare(); if (n == 3) { f.Life.RegisterResident(new DelegatedResidentSpec("other", "other-native", "Other", "city", "other-store", 1.6f, 2f, true, null)); f.Life.ScheduleLifeStartNextDay("other-start", "other", "standard", 1000); f.Life.ActivateScheduledLife("other", 60000); } reason = n == 2 ? "ActiveDeliveryForEntity" : "ActiveDeliveryForNative"; } else if (n >= 4 && n <= 6) { f.Life.InternalIntervals.Add(new LifeIntervalRecord { EntityId = "entity", Phase = n == 4 ? LifeIntervalPhase.Planned : n == 5 ? LifeIntervalPhase.Unresolved : LifeIntervalPhase.AppliedPendingProof }); reason = "UnfinishedLifeInterval"; } else if (n >= 7 && n <= 11) { f.Life.InternalCareOrders.Add(new MedicalCareOrderRecord { PatientEntityId = n == 8 ? "other" : "entity", MedicEntityId = n == 8 ? "entity" : "other", Phase = n == 9 ? CareOrderPhase.Unresolved : n == 10 ? CareOrderPhase.AppliedPendingProof : CareOrderPhase.Planned }); reason = "UnfinishedMedicalCare"; } else { var phases = new[] { ProductionOrderPhase.Reserved, ProductionOrderPhase.InProgress, ProductionOrderPhase.OutputPendingProof, ProductionOrderPhase.Unresolved }; f.Life.InternalProductionOrders.Add(new ProductionOrderRecord { WorkerEntityId = "entity", Phase = phases[n - 12] }); reason = "UnfinishedProductionOrder"; } string target = n == 0 || n == 3 ? "other" : "entity"; var report = f.Coordinator.TryReleaseResidentToNative(target, n == 0 || n == 2 ? null : "recipient"); PureAssert.IsFalse(report.CanRelease); PureAssert.AreEqual(1, report.BlockingReasons.Count); PureAssert.AreEqual(reason, report.BlockingReasons[0]); PureAssert.AreEqual(LifeResponsibilityMode.DelegatedLife, f.Life.GetResponsibilityMode(target)); }
        private static void MultipleReasons() { var f = new Fixture(); f.Prepare(); f.Life.InternalIntervals.Add(new LifeIntervalRecord { EntityId = "entity", Phase = LifeIntervalPhase.Planned }); f.Life.InternalCareOrders.Add(new MedicalCareOrderRecord { PatientEntityId = "entity", Phase = CareOrderPhase.Planned }); f.Life.InternalProductionOrders.Add(new ProductionOrderRecord { WorkerEntityId = "entity", Phase = ProductionOrderPhase.Reserved }); var q = f.Coordinator.EvaluateReleaseGate("entity", "recipient").BlockingReasons; PureAssert.AreEqual(5, q.Count); PureAssert.AreEqual("ActiveDeliveryForEntity,ActiveDeliveryForNative,UnfinishedLifeInterval,UnfinishedMedicalCare,UnfinishedProductionOrder", string.Join(",", q.ToArray())); }
        private static void Finished(int n) { var f = new Fixture(); if (n == 0) { f.Prepare(); f.Apply(); f.Commit(); } if (n == 1) { var iv = f.Life.EvaluateAndPlanInterval("iv", "entity", 75000, "proof"); f.Life.CommitPlannedInterval(iv.Id); } if (n == 2) f.Life.InternalCareOrders.Add(new MedicalCareOrderRecord { PatientEntityId = "entity", Phase = CareOrderPhase.Committed }); if (n == 3 || n == 4) f.Life.InternalProductionOrders.Add(new ProductionOrderRecord { WorkerEntityId = "entity", Phase = n == 3 ? ProductionOrderPhase.Committed : ProductionOrderPhase.Cancelled }); PureAssert.IsTrue(f.Coordinator.EvaluateReleaseGate("entity", "recipient").CanRelease); }
    }
}
