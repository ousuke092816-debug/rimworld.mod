using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Inheritance.Core;

namespace Inheritance.Colony
{
    public sealed class ResupplyPriorityItem
    {
        public readonly string SiteId, EntityId, ResidentName;
        public readonly LifeAlertSeverity Severity;
        public readonly LifeRecommendedAction RecommendedAction;
        public readonly float RemainingFoodDays;
        public readonly int AggregatedOccurrences;

        internal ResupplyPriorityItem(LifeAlertSnapshot alert)
        {
            SiteId = alert.SiteId; EntityId = alert.EntityId; ResidentName = alert.ResidentName;
            Severity = alert.Severity; RecommendedAction = alert.RecommendedAction;
            RemainingFoodDays = alert.RemainingFoodDays; AggregatedOccurrences = alert.AggregatedOccurrences;
        }
    }

    public sealed class ReleaseGateReport
    {
        public readonly string EntityId, NativeId;
        public readonly bool CanRelease;
        public readonly ReadOnlyCollection<string> BlockingReasons;

        internal ReleaseGateReport(string entityId, string nativeId, List<string> reasons)
        {
            EntityId = entityId; NativeId = nativeId;
            reasons.Sort(StringComparer.Ordinal);
            BlockingReasons = new List<string>(reasons).AsReadOnly();
            CanRelease = reasons.Count == 0;
        }
    }

    public sealed class CoordinatedSupplyResult
    {
        public readonly RationSupplyDeliverySnapshot Delivery;
        public readonly float CreditedNutrition, ResidentNutritionAfter;
        public readonly bool WasAlreadyCredited, WorkSuspendedAfter;

        internal CoordinatedSupplyResult(RationSupplyDeliverySnapshot delivery, float creditedNutrition,
            bool wasAlreadyCredited, float residentNutritionAfter, bool workSuspendedAfter)
        {
            Delivery = delivery; CreditedNutrition = creditedNutrition; WasAlreadyCredited = wasAlreadyCredited;
            ResidentNutritionAfter = residentNutritionAfter; WorkSuspendedAfter = workSuspendedAfter;
        }
    }

    public sealed class DelegatedSupplyAndLifeCoordinator
    {
        private readonly RationSupplyDeliveryJournal deliveryJournal;
        private readonly DelegatedLifeEngine lifeEngine;
        private readonly HashSet<string> creditedDeliveryIds = new HashSet<string>(StringComparer.Ordinal);

        public DelegatedSupplyAndLifeCoordinator(RationSupplyDeliveryJournal deliveryJournal, DelegatedLifeEngine lifeEngine)
        {
            if (deliveryJournal == null) throw new ArgumentNullException("deliveryJournal");
            if (lifeEngine == null) throw new ArgumentNullException("lifeEngine");
            if (deliveryJournal.ScopeId != lifeEngine.ScopeId) throw new InvalidOperationException("Delivery and life scope mismatch");
            this.deliveryJournal = deliveryJournal; this.lifeEngine = lifeEngine;
            const string prefix = "delivery-credit:";
            foreach (string cause in lifeEngine.InternalUsedCauses)
                if (cause.StartsWith(prefix, StringComparison.Ordinal) && cause.Length > prefix.Length)
                    creditedDeliveryIds.Add(cause.Substring(prefix.Length));
        }

        public RationSupplyDeliveryJournal DeliveryJournal { get { return deliveryJournal; } }
        public DelegatedLifeEngine LifeEngine { get { return lifeEngine; } }
        public ReadOnlyCollection<string> CreditedDeliveryIds
        { get { return creditedDeliveryIds.OrderBy(x => x, StringComparer.Ordinal).ToList().AsReadOnly(); } }

        public ReadOnlyCollection<SupplyTransferLockKey> BuildDeliveryLockKeys(ISupplyDeliveryLedgerPort ledger)
        {
            var keys = new List<SupplyTransferLockKey>();
            foreach (var delivery in deliveryJournal.ReadSnapshots(ledger))
            {
                var m = delivery.Manifest;
                bool active = delivery.Phase == RationSupplyDeliveryPhase.Prepared ||
                    delivery.Phase == RationSupplyDeliveryPhase.Applied || delivery.Phase == RationSupplyDeliveryPhase.Unresolved;
                keys.Add(new SupplyTransferLockKey(m.TransferId, m.IntentId, m.CityId, m.EntityId, m.SourceEntityId,
                    m.NativeId, m.SourceNativeId, m.FoodNativeId, active));
            }
            return keys.AsReadOnly();
        }

        public bool HasActiveConflictForTransport(ISupplyDeliveryLedgerPort ledger, TransportConflictProbe probe, string exceptTransferId = null)
        { return SupplyTransferConflictPredicate.AnyConflict(BuildDeliveryLockKeys(ledger), probe, exceptTransferId); }

        public CoordinatedSupplyResult ExecuteSupplyAndCredit(ISupplyDeliveryLedgerPort ledger, ISupplyNativePort nativePort,
            ISupplyDeliveryClock clock, string actor, string applyCause, string completeCause, string transferId)
        {
            if (ledger == null) throw new ArgumentNullException("ledger");
            var existing = deliveryJournal.ReadSnapshots(ledger).FirstOrDefault(x => x.Actor == actor && x.ApplyCause == applyCause);
            if (existing == null)
            {
                SupplyDeliverySourceManifest manifest; string problem;
                if (!ledger.IsArmedTransferCurrent(actor, transferId, out manifest, out problem) || manifest == null)
                    throw new InvalidOperationException("Transfer not current: " + problem);
                if (manifest.CityId != lifeEngine.SiteId) throw new InvalidOperationException("Delivery site mismatch");
            }
            else if (existing.Manifest.CityId != lifeEngine.SiteId) throw new InvalidOperationException("Delivery site mismatch");
            var prepared = deliveryJournal.Prepare(new SiteCheckedLedger(ledger, lifeEngine.SiteId), clock, actor, applyCause, transferId);
            if (prepared.Manifest.CityId != lifeEngine.SiteId) throw new InvalidOperationException("Delivery site mismatch");
            var applied = deliveryJournal.ApplyNativeMove(ledger, nativePort, clock, actor, prepared.Id);
            var committed = deliveryJournal.CommitDelivery(ledger, clock, actor, completeCause, applied.Id);
            return CreditCommittedDeliveryOnce(committed);
        }

        private sealed class SiteCheckedLedger : ISupplyDeliveryLedgerPort
        {
            private readonly ISupplyDeliveryLedgerPort inner;
            private readonly string site;
            public SiteCheckedLedger(ISupplyDeliveryLedgerPort inner, string site) { this.inner = inner; this.site = site; }
            public string ScopeId { get { return inner.ScopeId; } }
            public long NextSequence { get { return inner.NextSequence; } }
            public void AssertWriteAccess(string actor) { inner.AssertWriteAccess(actor); }
            public bool HasPendingCityReference(string cityId) { return inner.HasPendingCityReference(cityId); }
            public bool IsArmedTransferCurrent(string actor, string transferId, out SupplyDeliverySourceManifest manifest, out string problem)
            {
                bool current = inner.IsArmedTransferCurrent(actor, transferId, out manifest, out problem);
                if (current && manifest != null && manifest.CityId != site) throw new InvalidOperationException("Delivery site mismatch");
                return current;
            }
            public SupplyDeliveryProofRecord FindProof(string actor, string cause) { return inner.FindProof(actor, cause); }
            public IList<SupplyDeliveryProofRecord> ListProofsByPrefix(string prefix) { return inner.ListProofsByPrefix(prefix); }
            public SupplyDeliveryProofRecord AllocateAndPrepareProof(string actor, string cause, string identityKey, string custodyId) { return inner.AllocateAndPrepareProof(actor, cause, identityKey, custodyId); }
            public SupplyDeliveryProofRecord CommitProof(string actor, string operationId) { return inner.CommitProof(actor, operationId); }
        }

        public CoordinatedSupplyResult CreditCommittedDeliveryOnce(RationSupplyDeliverySnapshot delivery)
        {
            if (delivery == null) throw new ArgumentNullException("delivery");
            if (delivery.ScopeId != lifeEngine.ScopeId || delivery.Manifest.CityId != lifeEngine.SiteId)
                throw new InvalidOperationException("Delivery scope or site mismatch");
            if (delivery.Phase != RationSupplyDeliveryPhase.Committed) throw new InvalidOperationException("Delivery is not committed");
            bool already = creditedDeliveryIds.Contains(delivery.Id) ||
                lifeEngine.InternalUsedCauses.Contains("delivery-credit:" + delivery.Id);
            float nutrition = 0f;
            if (!already)
            {
                nutrition = delivery.Manifest.WholeCount * delivery.Manifest.UnitNutrition;
                lifeEngine.CreditSuppliedNutrition("delivery-credit:" + delivery.Id, delivery.Manifest.EntityId, nutrition);
                creditedDeliveryIds.Add(delivery.Id);
            }
            else
                creditedDeliveryIds.Add(delivery.Id);
            return new CoordinatedSupplyResult(delivery, nutrition, already,
                lifeEngine.GetResidentNutrition(delivery.Manifest.EntityId), lifeEngine.IsWorkSuspended(delivery.Manifest.EntityId));
        }

        public ReadOnlyCollection<ResupplyPriorityItem> BuildResupplyPriorities()
        {
            return lifeEngine.ReadAlerts().Where(x => x.ReasonCode == "FoodShortage")
                .OrderByDescending(x => x.Severity).ThenBy(x => x.RemainingFoodDays)
                .ThenBy(x => x.EntityId, StringComparer.Ordinal).Select(x => new ResupplyPriorityItem(x)).ToList().AsReadOnly();
        }

        public ReleaseGateReport EvaluateReleaseGate(string entityId, string nativeId)
        {
            var reasons = new List<string>();
            if (deliveryJournal.IsFaulted) reasons.Add("DeliveryJournalFaulted");
            if (lifeEngine.IsFaulted) reasons.Add("LifeEngineFaulted");
            if (deliveryJournal.HasActiveForEntity(entityId)) reasons.Add("ActiveDeliveryForEntity");
            if (nativeId != null && deliveryJournal.HasActiveForNative(nativeId)) reasons.Add("ActiveDeliveryForNative");
            if (lifeEngine.ReadIntervals().Any(x => x.EntityId == entityId &&
                (x.Phase == LifeIntervalPhase.Planned || x.Phase == LifeIntervalPhase.AppliedPendingProof || x.Phase == LifeIntervalPhase.Unresolved)))
                reasons.Add("UnfinishedLifeInterval");
            if (lifeEngine.ReadMedicalCareOrders().Any(x => (x.PatientEntityId == entityId || x.MedicEntityId == entityId) &&
                (x.Phase == CareOrderPhase.Planned || x.Phase == CareOrderPhase.AppliedPendingProof || x.Phase == CareOrderPhase.Unresolved)))
                reasons.Add("UnfinishedMedicalCare");
            if (lifeEngine.ReadProductionOrders().Any(x => x.WorkerEntityId == entityId &&
                (x.Phase == ProductionOrderPhase.Reserved || x.Phase == ProductionOrderPhase.InProgress ||
                 x.Phase == ProductionOrderPhase.OutputPendingProof || x.Phase == ProductionOrderPhase.Unresolved)))
                reasons.Add("UnfinishedProductionOrder");
            return new ReleaseGateReport(entityId, nativeId, reasons);
        }

        public ReleaseGateReport TryReleaseResidentToNative(string entityId, string nativeId)
        {
            var report = EvaluateReleaseGate(entityId, nativeId);
            if (report.CanRelease) lifeEngine.TransferResponsibilityToNative(entityId);
            return report;
        }

        public void ValidateAll(ISupplyDeliveryLedgerPort ledger)
        {
            if (deliveryJournal.IsFaulted) throw new InvalidOperationException("Delivery journal is faulted");
            deliveryJournal.Validate(ledger);
            lifeEngine.Validate();
            var snapshots = deliveryJournal.ReadSnapshots(ledger).ToDictionary(x => x.Id, StringComparer.Ordinal);
            foreach (string id in creditedDeliveryIds)
            {
                RationSupplyDeliverySnapshot delivery;
                if (!snapshots.TryGetValue(id, out delivery) || delivery.Phase != RationSupplyDeliveryPhase.Committed ||
                    delivery.Manifest.CityId != lifeEngine.SiteId)
                    throw new InvalidOperationException("Credited delivery is inconsistent: " + id);
            }
        }
    }
}
