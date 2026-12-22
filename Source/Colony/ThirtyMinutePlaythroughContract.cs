using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Inheritance.Core;

namespace Inheritance.Colony
{
    // Offline scenario: the ledger, holder observations and external effects are supplied
    // by the caller. This does not represent a native game save or a native transfer.
    public sealed class ThirtyMinutePlaythroughContract
    {
        private const string Scope = "scope", Site = "city", Entity = "entity", Native = "recipient";
        private readonly ISupplyDeliveryLedgerPort ledger;
        private readonly ISupplyNativePort native;
        private readonly ISupplyDeliveryClock clock;
        private RationSupplyDeliveryJournal journal;
        private DelegatedLifeEngine life;
        private DelegatedHealthAndTreatmentModel health;
        private DelegatedRescueHandoverEngine rescue;
        private SpentWitnessRetirementEngine retirement;
        private BeginnerTutorialProgressModel tutorial;
        private DelegatedSupplyAndLifeCoordinator coordinator;
        private readonly List<string> checkpoints = new List<string>();
        private int step;

        public ThirtyMinutePlaythroughContract(ISupplyDeliveryLedgerPort ledger, ISupplyNativePort native, ISupplyDeliveryClock clock)
        {
            if (ledger == null) throw new ArgumentNullException("ledger");
            if (native == null) throw new ArgumentNullException("native");
            if (clock == null) throw new ArgumentNullException("clock");
            if (ledger.ScopeId != Scope) throw new ArgumentException("Scenario scope must be scope.");
            this.ledger = ledger; this.native = native; this.clock = clock;
            journal = new RationSupplyDeliveryJournal(Scope);
            life = new DelegatedLifeEngine(Scope, Site);
            health = new DelegatedHealthAndTreatmentModel(Entity, 0, DelegatedStarvationStage.Hungry, 0.8m, 0m, 0m);
            rescue = new DelegatedRescueHandoverEngine(Scope, Site, 5);
            retirement = new SpentWitnessRetirementEngine(Scope);
            tutorial = new BeginnerTutorialProgressModel();
            coordinator = new DelegatedSupplyAndLifeCoordinator(journal, life);
        }

        public int CompletedSteps { get { return step; } }
        public ReadOnlyCollection<string> Checkpoints { get { return checkpoints.AsReadOnly(); } }
        public float Nutrition { get { return life.GetResidentNutrition(Entity); } }
        public int TutorialCompletedCount { get { return tutorial.CompletedCount; } }
        public int CommittedHandovers { get { return rescue.TotalHandoversCommitted; } }
        public int RetiredWitnessCount { get { return retirement.CompactIndex.Count; } }
        public decimal Injury { get { return health.Injury; } }
        public long UnprocessedLifeTicks { get { return life.GetUnprocessedTicks(Entity); } }
        // Persist callbacks can capture this property while treatment is held unresolved.
        public string HealthStateXml { get { return DelegatedHealthAndTreatmentXmlCodec.Serialize(health); } }

        private void RequireStep(int expected)
        { if (step != expected) throw new InvalidOperationException("Playthrough step out of order."); }
        private static void Require(bool value, string message)
        { if (!value) throw new InvalidOperationException(message); }
        private void Finish(int next)
        {
            coordinator.ValidateAll(ledger);
            Require(rescue.VerifyIntegrity().Count == 0 && retirement.VerifyIntegrity().Count == 0, "Integrity violation.");
            Require(retirement.AuditConservation(new string[0]).IsBalanced, "Witness conservation violation.");
            string a = RationSupplyDeliveryXmlCodec.Serialize(journal);
            string b = DelegatedLifeXmlCodec.Serialize(life);
            string c = DelegatedHealthAndTreatmentXmlCodec.Serialize(health);
            string d = DelegatedRescueHandoverXmlCodec.ExportXml(rescue);
            string e = SpentWitnessRetirementXmlCodec.ExportXml(retirement);
            string f = BeginnerTutorialXmlCodec.Serialize(tutorial);
            RationSupplyDeliveryJournal j = RationSupplyDeliveryXmlCodec.Deserialize(a, Scope);
            DelegatedLifeEngine l = DelegatedLifeXmlCodec.Deserialize(b, Scope);
            DelegatedHealthAndTreatmentModel h = DelegatedHealthAndTreatmentXmlCodec.Deserialize(c);
            DelegatedRescueHandoverEngine r = DelegatedRescueHandoverXmlCodec.ImportXml(d);
            SpentWitnessRetirementEngine w = SpentWitnessRetirementXmlCodec.ImportXml(e);
            BeginnerTutorialProgressModel t = BeginnerTutorialXmlCodec.Deserialize(f);
            Require(a == RationSupplyDeliveryXmlCodec.Serialize(j) && b == DelegatedLifeXmlCodec.Serialize(l) &&
                c == DelegatedHealthAndTreatmentXmlCodec.Serialize(h) && d == DelegatedRescueHandoverXmlCodec.ExportXml(r) &&
                e == SpentWitnessRetirementXmlCodec.ExportXml(w) && f == BeginnerTutorialXmlCodec.Serialize(t), "XML reload changed bytes.");
            journal = j; life = l; health = h; rescue = r; retirement = w; tutorial = t;
            coordinator = new DelegatedSupplyAndLifeCoordinator(journal, life);
            coordinator.ValidateAll(ledger);
            // Length prefixes retain the exact six original XML strings without ambiguity.
            string[] parts = { a, b, c, d, e, f };
            System.Text.StringBuilder snapshot = new System.Text.StringBuilder();
            foreach (string part in parts) snapshot.Append(part.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(':').Append(part);
            checkpoints.Add(snapshot.ToString()); step = next;
        }

        public void RegisterCustody()
        {
            RequireStep(0);
            life.RegisterResident(new DelegatedResidentSpec(Entity, Native, "Resident", Site, "store", 1.6f, 0.1f, true, null));
            rescue.RegisterOriginalCustody("receipt", "original", Entity, Native, "Resident", false, 40f, 1);
            tutorial.CompleteStep(BeginnerTutorialStep.InspectFrozenCustody, "tutorial-custody");
            Finish(1);
        }

        public void DetectShortage()
        {
            RequireStep(1);
            life.ScheduleLifeStartNextDay("start", Entity, "standard", 1000);
            life.ActivateScheduledLife(Entity, 60000);
            LifeIntervalSnapshot interval = life.EvaluateAndPlanInterval("shortage", Entity, 75000, null);
            Require(interval.Phase == LifeIntervalPhase.Held && life.IsWorkSuspended(Entity) && coordinator.BuildResupplyPriorities().Count == 1, "Shortage was not detected.");
            tutorial.CompleteStep(BeginnerTutorialStep.ObserveRationShortage, "tutorial-shortage");
            Finish(2);
        }

        public void Resupply()
        {
            RequireStep(2);
            CoordinatedSupplyResult result = coordinator.ExecuteSupplyAndCredit(ledger, native, clock, "actor", "apply", "complete", "transfer");
            Require(!result.WasAlreadyCredited && result.CreditedNutrition == 4.5f && !result.WorkSuspendedAfter, "Unexpected resupply.");
            tutorial.CompleteStep(BeginnerTutorialStep.ExecuteFirstPersonalResupply, "tutorial-supply");
            Finish(3);
            float before = life.GetResidentNutrition(Entity);
            CoordinatedSupplyResult replay = coordinator.ExecuteSupplyAndCredit(ledger, native, clock, "actor", "apply", "complete", "transfer");
            Require(replay.WasAlreadyCredited && replay.CreditedNutrition == 0f && life.GetResidentNutrition(Entity) == before && coordinator.CreditedDeliveryIds.Count == 1, "Delivery credited twice.");
        }

        public void RunLifeInterval()
        {
            RequireStep(3);
            float before = life.GetResidentNutrition(Entity);
            LifeIntervalSnapshot interval = life.EvaluateAndPlanInterval("life", Entity, 75000, "ration-proof");
            Require(interval.Phase == LifeIntervalPhase.Planned, "Life interval was not planned.");
            life.CommitPlannedInterval(interval.Id);
            float after = life.GetResidentNutrition(Entity);
            Require(Math.Abs(before - after - interval.RequiredNutrition) < 0.0001f, "Nutrition conservation failed.");
            life.CommitPlannedInterval(interval.Id);
            Require(life.GetResidentNutrition(Entity) == after, "Life interval applied twice.");
            // A held interval remains in PendingUnprocessedTicks in the current engine.
            // Do not report the tutorial's maintenance-resumption step as complete.
            Finish(4);
            life.CommitPlannedInterval(interval.Id);
            Require(life.GetResidentNutrition(Entity) == after, "Reloaded interval applied twice.");
        }

        public void Treat(Action persistUnresolved, Action consumeMedicine, Action applyHealing)
        {
            RequireStep(4);
            if (persistUnresolved == null || consumeMedicine == null || applyHealing == null) throw new ArgumentNullException("Treatment callbacks");
            health.RegisterMedicine("medicine-stock", "medicine", 2, 1);
            health.PrepareTreatment("treat", "medic", "medicine", true, 2, 3, DelegatedHealthCondition.Injury, 0.3m);
            health.ApplyTreatment("treat", 5, "medic", "medicine", true, persistUnresolved, consumeMedicine, applyHealing);
            health.CommitTreatment("treat", 6);
            Require(health.Injury == 0.5m && health.MedicineUses("medicine") == 1, "Treatment accounting failed.");
            Finish(5);
            health.ApplyTreatment("treat", 5, "medic", "medicine", true, persistUnresolved, consumeMedicine, applyHealing);
            Require(health.Injury == 0.5m && health.MedicineUses("medicine") == 1, "Treatment applied twice.");
        }

        public void Rescue()
        {
            RequireStep(5);
            Require(coordinator.EvaluateReleaseGate(Entity, Native).CanRelease, "Resident still has a conflicting operation.");
            rescue.RecordOriginalCaravanLoss("loss", "original", 2, "lost");
            RescueCaravanCandidate candidate = new RescueCaravanCandidate("rescue", "player", true, 5, true, 1, 3, 120f, 0, 3);
            rescue.PrepareHandover("handover", "rescue-prepare", "receipt", "loss", candidate, false, 3, "actor", coordinator.BuildDeliveryLockKeys(ledger), false);
            rescue.MarkApplied("handover", 4, "actor", "rescue-apply");
            rescue.CommitHandover("handover", 5, "actor", "rescue-commit");
            Require(coordinator.TryReleaseResidentToNative(Entity, Native).CanRelease, "Resident release blocked.");
            Require(rescue.TotalHandoversCommitted == 1, "Handover was not committed.");
            Finish(6);
        }

        // Witness and destruction observations are external evidence, never invented by this contract.
        public SpentWitnessConservationReport Retire(SpentFoodWitnessEntry witness, DestroyObservationOutcome observation, IEnumerable<string> holderAfter)
        {
            RequireStep(6);
            if (witness == null) throw new ArgumentNullException("witness");
            if (holderAfter == null) throw new ArgumentNullException("holderAfter");
            Require(witness.SecondProofId == "ration-proof" && witness.SourceStage == SpentWitnessSourceStage.Committed && witness.SecondProofCommitted && witness.OwnedByCoreHolder, "Witness is not linked to the interval proof.");
            Require(observation == DestroyObservationOutcome.VerifiedDestroyedAndRemoved, "Destruction is not verified.");
            retirement.RegisterWitness(witness);
            retirement.PrepareBatch("batch", "actor", "retire-prepare", new string[] { witness.WitnessRowId }, 10, 1);
            Dictionary<string, DestroyObservationOutcome> observations = new Dictionary<string, DestroyObservationOutcome>();
            observations.Add(witness.WitnessRowId, observation);
            retirement.RecordDestroyObservationsAndAdvance("batch", "actor", "retire-apply", observations, null, 11);
            retirement.CommitBatch("batch", "actor", "retire-commit", 12);
            SpentWitnessConservationReport audit = retirement.AuditConservation(holderAfter);
            Require(audit.IsBalanced && audit.Violations.Count == 0 && audit.CertifiedDisposedCount == witness.Count && audit.UnresolvedCount == 0, "Witness conservation failed.");
            Finish(7);
            return audit;
        }
    }
}
