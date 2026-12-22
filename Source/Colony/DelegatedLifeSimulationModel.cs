using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public enum LifeResponsibilityMode { FrozenCustody = 0, DelegatedLife = 1, NativeActive = 2 }
    public enum LifeIntervalPhase { Planned = 0, AppliedPendingProof = 1, Committed = 2, Held = 3, Unresolved = 4 }
    public enum LifeAlertSeverity { Info = 0, Warning = 1, Critical = 2 }
    public enum LifeRecommendedAction { None = 0, SupplyFood = 1, ResumePending = 2, RescueOrReturn = 3, ProvideMedicalCare = 4 }
    public enum CareOrderPhase { Planned = 0, AppliedPendingProof = 1, Committed = 2, Unresolved = 3, Cancelled = 4 }
    public enum ProductionOrderPhase { Reserved = 0, InProgress = 1, OutputPendingProof = 2, Committed = 3, Cancelled = 4, Unresolved = 5, ResolvedConsumed = 6 }

    public sealed class DelegatedResidentSpec
    {
        public readonly string EntityId, NativeId, DisplayName, CityId, StoreTransferId;
        public readonly float DailyNutritionDemand;
        public readonly float InitialFoodNutrition;
        public readonly bool SupportedForLife;
        public readonly string UnsupportedReason;
        public DelegatedResidentSpec(string entityId, string nativeId, string displayName, string cityId, string storeTransferId,
            float dailyNutritionDemand, float initialFoodNutrition, bool supportedForLife, string unsupportedReason)
        {
            EntityId = entityId; NativeId = nativeId; DisplayName = displayName; CityId = cityId; StoreTransferId = storeTransferId;
            DailyNutritionDemand = dailyNutritionDemand; InitialFoodNutrition = initialFoodNutrition;
            SupportedForLife = supportedForLife; UnsupportedReason = unsupportedReason;
        }
    }

    public sealed class DelegatedLifeStartReservation
    {
        public readonly string Cause, EntityId, CityId, StoreTransferId, PolicyName, Digest;
        public readonly int ModelVersion;
        public readonly long ScheduledStartTick, CreatedTick;
        internal DelegatedLifeStartReservation(string cause, string entityId, string cityId, string storeTransferId,
            string policyName, int modelVersion, long scheduledStartTick, long createdTick, string digest)
        {
            Cause = cause; EntityId = entityId; CityId = cityId; StoreTransferId = storeTransferId;
            PolicyName = policyName; ModelVersion = modelVersion;
            ScheduledStartTick = scheduledStartTick; CreatedTick = createdTick; Digest = digest;
        }
    }

    public sealed class LifeIntervalSnapshot
    {
        public readonly string Id, Cause, EntityId, CityId, PreviousIntervalId, RationProofId, HoldReason, FailureReason, Digest;
        public readonly long StartTick, EndTick;
        public readonly float RequiredNutrition, SuppliedNutrition, RemainingNutritionAfter;
        public readonly bool WorkSuspended;
        public readonly LifeIntervalPhase Phase;
        internal LifeIntervalSnapshot(LifeIntervalRecord r)
        {
            Id = r.Id; Cause = r.Cause; EntityId = r.EntityId; CityId = r.CityId;
            PreviousIntervalId = r.PreviousIntervalId; RationProofId = r.RationProofId;
            HoldReason = r.HoldReason; FailureReason = r.FailureReason; Digest = r.Digest;
            StartTick = r.StartTick; EndTick = r.EndTick;
            RequiredNutrition = r.RequiredNutrition; SuppliedNutrition = r.SuppliedNutrition;
            RemainingNutritionAfter = r.RemainingNutritionAfter; WorkSuspended = r.WorkSuspended; Phase = r.Phase;
        }
    }

    internal sealed class LifeIntervalRecord
    {
        internal string Id, Cause, EntityId, CityId, PreviousIntervalId, RationProofId, HoldReason, FailureReason, Digest;
        internal long StartTick, EndTick;
        internal float RequiredNutrition, SuppliedNutrition, RemainingNutritionAfter;
        internal bool WorkSuspended;
        internal LifeIntervalPhase Phase;
    }

    public sealed class LifeAlertSnapshot
    {
        public readonly string SiteId, EntityId, ResidentName, ReasonCode;
        public readonly LifeAlertSeverity Severity;
        public readonly LifeRecommendedAction RecommendedAction;
        public readonly float RemainingFoodDays;
        public readonly long FirstTick, LastTick;
        public readonly int AggregatedOccurrences;
        internal LifeAlertSnapshot(LifeAlertRecord r)
        {
            SiteId = r.SiteId; EntityId = r.EntityId; ResidentName = r.ResidentName; ReasonCode = r.ReasonCode;
            Severity = r.Severity; RecommendedAction = r.RecommendedAction; RemainingFoodDays = r.RemainingFoodDays;
            FirstTick = r.FirstTick; LastTick = r.LastTick; AggregatedOccurrences = r.AggregatedOccurrences;
        }
    }

    internal sealed class LifeAlertRecord
    {
        internal string SiteId, EntityId, ResidentName, ReasonCode;
        internal LifeAlertSeverity Severity;
        internal LifeRecommendedAction RecommendedAction;
        internal float RemainingFoodDays;
        internal long FirstTick, LastTick;
        internal int AggregatedOccurrences;
    }

    public sealed class SharedWarehouseSlotSnapshot
    {
        public readonly string NativeThingId, CityId, DefName, DepositCause;
        public readonly int Quantity, ReservedQuantity;
        public int AvailableQuantity { get { return Quantity - ReservedQuantity; } }
        internal SharedWarehouseSlotSnapshot(SharedWarehouseSlotRecord r)
        {
            NativeThingId = r.NativeThingId; CityId = r.CityId; DefName = r.DefName;
            DepositCause = r.DepositCause; Quantity = r.Quantity; ReservedQuantity = r.ReservedQuantity;
        }
    }

    internal sealed class SharedWarehouseSlotRecord
    {
        internal string NativeThingId, CityId, DefName, DepositCause;
        internal int Quantity, ReservedQuantity;
    }

    public sealed class MedicalCareOrderSnapshot
    {
        public readonly string Id, Cause, PatientEntityId, MedicEntityId, InjuryId, MedicineNativeId, ProofId, FailureReason, Digest;
        public readonly bool HasMedicalFacility;
        public readonly long PlannedTick, CommittedTick;
        public readonly CareOrderPhase Phase;
        internal MedicalCareOrderSnapshot(MedicalCareOrderRecord r)
        {
            Id = r.Id; Cause = r.Cause; PatientEntityId = r.PatientEntityId; MedicEntityId = r.MedicEntityId;
            InjuryId = r.InjuryId; MedicineNativeId = r.MedicineNativeId; ProofId = r.ProofId;
            FailureReason = r.FailureReason; Digest = r.Digest; HasMedicalFacility = r.HasMedicalFacility;
            PlannedTick = r.PlannedTick; CommittedTick = r.CommittedTick; Phase = r.Phase;
        }
    }

    internal sealed class MedicalCareOrderRecord
    {
        internal string Id, Cause, PatientEntityId, MedicEntityId, InjuryId, MedicineNativeId, ProofId, FailureReason, Digest;
        internal bool HasMedicalFacility;
        internal long PlannedTick, CommittedTick;
        internal CareOrderPhase Phase;
    }

    public sealed class ProductionOrderSnapshot
    {
        public readonly string Id, Cause, CityId, WorkerEntityId, RecipeId, FacilityId, MaterialNativeId, OutputDefName, ProducedOutputId, FailureReason, Digest;
        public readonly int ReservedMaterialQuantity, ExpectedOutputQuantity;
        public readonly long RequiredWorkTicks, CompletedWorkTicks, CreatedTick, CommittedTick;
        public readonly ProductionOrderPhase Phase;
        internal ProductionOrderSnapshot(ProductionOrderRecord r)
        {
            Id = r.Id; Cause = r.Cause; CityId = r.CityId; WorkerEntityId = r.WorkerEntityId;
            RecipeId = r.RecipeId; FacilityId = r.FacilityId; MaterialNativeId = r.MaterialNativeId;
            OutputDefName = r.OutputDefName; ProducedOutputId = r.ProducedOutputId; FailureReason = r.FailureReason;
            Digest = r.Digest; ReservedMaterialQuantity = r.ReservedMaterialQuantity; ExpectedOutputQuantity = r.ExpectedOutputQuantity;
            RequiredWorkTicks = r.RequiredWorkTicks; CompletedWorkTicks = r.CompletedWorkTicks;
            CreatedTick = r.CreatedTick; CommittedTick = r.CommittedTick; Phase = r.Phase;
        }
    }

    internal sealed class ProductionOrderRecord
    {
        internal string Id, Cause, CityId, WorkerEntityId, RecipeId, FacilityId, MaterialNativeId, OutputDefName, ProducedOutputId, FailureReason, Digest, ResolutionProofId;
        internal int ReservedMaterialQuantity, ExpectedOutputQuantity;
        internal long RequiredWorkTicks, CompletedWorkTicks, CreatedTick, CommittedTick;
        internal ProductionOrderPhase Phase;
    }

    internal sealed class DelegatedResidentRuntime
    {
        internal DelegatedResidentSpec Spec;
        internal LifeResponsibilityMode Mode;
        internal DelegatedLifeStartReservation Reservation;
        internal float CurrentFoodNutrition;
        internal bool WorkSuspended;
        internal long PendingUnprocessedTicks;
    }

    public sealed class DelegatedLifeEngine
    {
        public const int CurrentModelVersion = 1;
        public const long TicksPerDay = 60000L;
        public const long StandardIntervalTicks = 15000L; // Quarter-day fixed interval for L2/L3.

        private readonly string scopeId;
        private readonly string siteId;
        private readonly Dictionary<string, DelegatedResidentRuntime> residents = new Dictionary<string, DelegatedResidentRuntime>(StringComparer.Ordinal);
        private readonly List<LifeIntervalRecord> intervals = new List<LifeIntervalRecord>();
        private readonly List<LifeAlertRecord> alerts = new List<LifeAlertRecord>();
        private readonly Dictionary<string, SharedWarehouseSlotRecord> warehouse = new Dictionary<string, SharedWarehouseSlotRecord>(StringComparer.Ordinal);
        private readonly List<MedicalCareOrderRecord> careOrders = new List<MedicalCareOrderRecord>();
        private readonly List<ProductionOrderRecord> productionOrders = new List<ProductionOrderRecord>();
        private readonly HashSet<string> usedCauses = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> warehouseCauses = new Dictionary<string, string>(StringComparer.Ordinal);
        private long nextLocalId = 1L;
        private bool faulted;
        private string faultReason;

        public DelegatedLifeEngine(string scopeId, string siteId)
        {
            if (!IsValidToken(scopeId, 128)) throw new ArgumentException("Invalid scopeId", "scopeId");
            if (!IsValidToken(siteId, 128)) throw new ArgumentException("Invalid siteId", "siteId");
            this.scopeId = scopeId;
            this.siteId = siteId;
        }

        public string ScopeId { get { return scopeId; } }
        public string SiteId { get { return siteId; } }
        public bool IsFaulted { get { return faulted; } }
        public string FaultReason { get { return faultReason; } }
        internal long NextLocalId { get { return nextLocalId; } set { nextLocalId = value; } }
        internal Dictionary<string, DelegatedResidentRuntime> InternalResidents { get { return residents; } }
        internal List<LifeIntervalRecord> InternalIntervals { get { return intervals; } }
        internal List<LifeAlertRecord> InternalAlerts { get { return alerts; } }
        internal Dictionary<string, SharedWarehouseSlotRecord> InternalWarehouse { get { return warehouse; } }
        internal List<MedicalCareOrderRecord> InternalCareOrders { get { return careOrders; } }
        internal List<ProductionOrderRecord> InternalProductionOrders { get { return productionOrders; } }
        internal HashSet<string> InternalUsedCauses { get { return usedCauses; } }
        internal Dictionary<string, string> InternalWarehouseCauses { get { return warehouseCauses; } }

        internal static bool IsValidToken(string value, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > maxLen || value != value.Trim()) return false;
            foreach (char c in value) if (char.IsControl(c)) return false;
            return true;
        }

        internal static bool IsValidHex64(string value)
        {
            if (value == null || value.Length != 64) return false;
            foreach (char c in value) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            return true;
        }

        internal static bool IsFiniteNonNegative(float value)
        { return value >= 0f && !float.IsNaN(value) && !float.IsInfinity(value); }

        internal static bool IsPositiveFinite(float value)
        { return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value); }

        internal static string Hash(params string[] values)
        {
            var sb = new StringBuilder();
            foreach (string s in values)
            {
                if (s == null) sb.Append("-1:");
                else { sb.Append(s.Length.ToString(CultureInfo.InvariantCulture)); sb.Append(':'); sb.Append(s); }
            }
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                var hex = new StringBuilder(64);
                foreach (byte b in bytes) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return hex.ToString();
            }
        }

        private void RequireNotFaulted()
        { if (faulted) throw new InvalidOperationException("Delegated life engine is faulted: " + faultReason); }

        private DelegatedResidentRuntime RequireResident(string entityId)
        {
            DelegatedResidentRuntime r;
            if (entityId == null || !residents.TryGetValue(entityId, out r))
                throw new InvalidOperationException("Unknown delegated resident: " + entityId);
            return r;
        }

        public void RegisterResident(DelegatedResidentSpec spec)
        {
            RequireNotFaulted();
            if (spec == null) throw new ArgumentNullException("spec");
            if (!IsValidToken(spec.EntityId, 128) || !IsValidToken(spec.NativeId, 128) ||
                !IsValidToken(spec.DisplayName, 128) || spec.CityId != siteId ||
                !IsValidToken(spec.StoreTransferId, 128) || !IsPositiveFinite(spec.DailyNutritionDemand) ||
                !IsFiniteNonNegative(spec.InitialFoodNutrition))
                throw new InvalidOperationException("Invalid delegated resident spec");
            if (!spec.SupportedForLife && !IsValidToken(spec.UnsupportedReason, 256))
                throw new InvalidOperationException("Unsupported resident must explain why life delegation is unavailable");
            if (residents.ContainsKey(spec.EntityId))
                throw new InvalidOperationException("Duplicate resident entity: " + spec.EntityId);
            if (residents.Values.Any(x => x.Spec.NativeId == spec.NativeId))
                throw new InvalidOperationException("Duplicate resident native ID: " + spec.NativeId);

            residents.Add(spec.EntityId, new DelegatedResidentRuntime
            {
                Spec = spec,
                Mode = LifeResponsibilityMode.FrozenCustody,
                CurrentFoodNutrition = spec.InitialFoodNutrition
            });
        }

        public LifeResponsibilityMode GetResponsibilityMode(string entityId) { return RequireResident(entityId).Mode; }
        public float GetResidentNutrition(string entityId) { return RequireResident(entityId).CurrentFoodNutrition; }
        public bool IsWorkSuspended(string entityId) { return RequireResident(entityId).WorkSuspended; }
        public long GetUnprocessedTicks(string entityId) { return RequireResident(entityId).PendingUnprocessedTicks; }
        public DelegatedLifeStartReservation GetStartReservation(string entityId) { return RequireResident(entityId).Reservation; }
        public ReadOnlyCollection<LifeIntervalSnapshot> ReadIntervals() { return intervals.Select(x => new LifeIntervalSnapshot(x)).ToList().AsReadOnly(); }
        public ReadOnlyCollection<LifeAlertSnapshot> ReadAlerts() { return alerts.Select(x => new LifeAlertSnapshot(x)).ToList().AsReadOnly(); }
        public ReadOnlyCollection<SharedWarehouseSlotSnapshot> ReadWarehouseSlots() { return warehouse.Values.OrderBy(x => x.NativeThingId, StringComparer.Ordinal).Select(x => new SharedWarehouseSlotSnapshot(x)).ToList().AsReadOnly(); }
        public ReadOnlyCollection<MedicalCareOrderSnapshot> ReadMedicalCareOrders() { return careOrders.Select(x => new MedicalCareOrderSnapshot(x)).ToList().AsReadOnly(); }
        public ReadOnlyCollection<ProductionOrderSnapshot> ReadProductionOrders() { return productionOrders.Select(x => new ProductionOrderSnapshot(x)).ToList().AsReadOnly(); }

        // Derived solely from committed chain + start reservation; never from a mutable "last day" counter.
        public long DeriveProcessedThroughTick(string entityId)
        {
            var r = RequireResident(entityId);
            if (r.Reservation == null) return -1L;
            long cursor = r.Reservation.ScheduledStartTick;
            foreach (var iv in intervals.Where(x => x.EntityId == entityId && x.Phase == LifeIntervalPhase.Committed))
            {
                if (iv.StartTick != cursor) throw new InvalidOperationException("Committed interval chain is discontinuous");
                cursor = iv.EndTick;
            }
            return cursor;
        }

        // L2: Schedule delegated life start on the next day boundary (no double charge on current day).
        public DelegatedLifeStartReservation ScheduleLifeStartNextDay(string cause, string entityId, string policyName, long currentTick)
        {
            RequireNotFaulted();
            if (!IsValidToken(cause, 128) || !IsValidToken(policyName, 64) || currentTick < 0L)
                throw new InvalidOperationException("Invalid life start reservation input");
            var r = RequireResident(entityId);
            if (r.Reservation != null && r.Reservation.Cause == cause)
            {
                if (r.Reservation.PolicyName != policyName || r.Reservation.CreatedTick != currentTick)
                    throw new InvalidOperationException("Start reservation cause reused with different request");
                return r.Reservation;
            }
            if (usedCauses.Contains(cause)) throw new InvalidOperationException("Cause already used: " + cause);
            if (!r.Spec.SupportedForLife) throw new InvalidOperationException("Resident unsupported for delegated life: " + r.Spec.UnsupportedReason);
            if (r.Mode != LifeResponsibilityMode.FrozenCustody)
                throw new InvalidOperationException("Resident is not in FrozenCustody mode");
            if (r.Reservation != null) throw new InvalidOperationException("Resident already has a life start reservation");

            long nextDayBoundary = ((currentTick / TicksPerDay) + 1L) * TicksPerDay;
            string digest = Hash("life-start-v1", scopeId, siteId, cause, entityId, r.Spec.StoreTransferId, policyName,
                CurrentModelVersion.ToString(CultureInfo.InvariantCulture),
                nextDayBoundary.ToString(CultureInfo.InvariantCulture),
                currentTick.ToString(CultureInfo.InvariantCulture));
            var reservation = new DelegatedLifeStartReservation(cause, entityId, siteId, r.Spec.StoreTransferId,
                policyName, CurrentModelVersion, nextDayBoundary, currentTick, digest);
            r.Reservation = reservation;
            usedCauses.Add(cause);
            return reservation;
        }

        public void ActivateScheduledLife(string entityId, long currentTick)
        {
            RequireNotFaulted();
            var r = RequireResident(entityId);
            if (r.Reservation == null) throw new InvalidOperationException("No scheduled life reservation");
            if (currentTick < r.Reservation.ScheduledStartTick)
                throw new InvalidOperationException("Scheduled start tick not reached");
            if (r.Mode == LifeResponsibilityMode.NativeActive)
                throw new InvalidOperationException("Cannot activate delegated life while pawn is NativeActive");
            r.Mode = LifeResponsibilityMode.DelegatedLife;
        }

        // Single responsibility transfer out to native (never allow concurrent update).
        public void TransferResponsibilityToNative(string entityId)
        {
            RequireNotFaulted();
            var r = RequireResident(entityId);
            if (intervals.Any(x => x.EntityId == entityId && (x.Phase == LifeIntervalPhase.Planned || x.Phase == LifeIntervalPhase.AppliedPendingProof || x.Phase == LifeIntervalPhase.Unresolved)))
                throw new InvalidOperationException("Cannot transfer to native while an interval is unfinished or unresolved");
            if (careOrders.Any(x => x.PatientEntityId == entityId && (x.Phase == CareOrderPhase.Planned || x.Phase == CareOrderPhase.AppliedPendingProof || x.Phase == CareOrderPhase.Unresolved)))
                throw new InvalidOperationException("Cannot transfer to native while a medical care order is unfinished");
            if (productionOrders.Any(x => x.WorkerEntityId == entityId && (x.Phase == ProductionOrderPhase.Reserved || x.Phase == ProductionOrderPhase.InProgress || x.Phase == ProductionOrderPhase.OutputPendingProof || x.Phase == ProductionOrderPhase.Unresolved)))
                throw new InvalidOperationException("Cannot transfer to native while a production order is active");
            r.Mode = LifeResponsibilityMode.NativeActive;
        }

        // L2/L4a: Evaluate one fixed interval without free DayGap forgiveness.
        public LifeIntervalSnapshot EvaluateAndPlanInterval(string cause, string entityId, long targetEndTick, string rationProofId)
        {
            RequireNotFaulted();
            if (!IsValidToken(cause, 128)) throw new InvalidOperationException("Invalid interval cause");
            var existing = intervals.SingleOrDefault(x => x.Cause == cause);
            if (existing != null)
            {
                if (existing.EntityId != entityId || existing.EndTick != targetEndTick || existing.RationProofId != rationProofId)
                    throw new InvalidOperationException("Interval cause reused with different parameters");
                return new LifeIntervalSnapshot(existing);
            }
            if (usedCauses.Contains(cause)) throw new InvalidOperationException("Cause already used: " + cause);

            var r = RequireResident(entityId);
            if (r.Mode != LifeResponsibilityMode.DelegatedLife)
                throw new InvalidOperationException("Resident is not under DelegatedLife responsibility");
            if (intervals.Any(x => x.EntityId == entityId && (x.Phase == LifeIntervalPhase.Planned || x.Phase == LifeIntervalPhase.AppliedPendingProof || x.Phase == LifeIntervalPhase.Unresolved)))
                throw new InvalidOperationException("Previous interval must be completed or resolved before planning next");

            long startTick = DeriveProcessedThroughTick(entityId);
            if (targetEndTick != startTick + StandardIntervalTicks)
                throw new InvalidOperationException("Interval must advance by exact StandardIntervalTicks without skipping time");

            var previousCommitted = intervals.LastOrDefault(x => x.EntityId == entityId && x.Phase == LifeIntervalPhase.Committed);
            string prevId = previousCommitted == null ? null : previousCommitted.Id;

            float required = r.Spec.DailyNutritionDemand * ((float)StandardIntervalTicks / (float)TicksPerDay);
            bool sufficient = r.CurrentFoodNutrition + 1e-5f >= required;
            if (sufficient && rationProofId != null && !IsValidToken(rationProofId, 128))
                throw new InvalidOperationException("Invalid ration proof ID");

            string id = "iv:" + (nextLocalId++).ToString(CultureInfo.InvariantCulture);
            var rec = new LifeIntervalRecord
            {
                Id = id,
                Cause = cause,
                EntityId = entityId,
                CityId = siteId,
                PreviousIntervalId = prevId,
                RationProofId = sufficient ? rationProofId : null,
                StartTick = startTick,
                EndTick = targetEndTick,
                RequiredNutrition = required,
                SuppliedNutrition = sufficient ? required : 0f,
                RemainingNutritionAfter = sufficient ? Math.Max(0f, r.CurrentFoodNutrition - required) : r.CurrentFoodNutrition,
                WorkSuspended = !sufficient,
                Phase = sufficient ? LifeIntervalPhase.Planned : LifeIntervalPhase.Held,
                HoldReason = sufficient ? null : "InsufficientFoodNutrition"
            };
            rec.Digest = ComputeIntervalDigest(rec);
            intervals.Add(rec);
            usedCauses.Add(cause);

            if (!sufficient)
            {
                // Never erase unprocessed time as a free freeze.
                r.PendingUnprocessedTicks = checked(r.PendingUnprocessedTicks + StandardIntervalTicks);
                r.WorkSuspended = true;
                float daysLeft = r.CurrentFoodNutrition / r.Spec.DailyNutritionDemand;
                RecordOrAggregateAlert(entityId, r.Spec.DisplayName, "FoodShortage",
                    daysLeft < 0.5f ? LifeAlertSeverity.Critical : LifeAlertSeverity.Warning,
                    daysLeft < 0.5f ? LifeRecommendedAction.RescueOrReturn : LifeRecommendedAction.SupplyFood,
                    daysLeft, targetEndTick);
            }

            return new LifeIntervalSnapshot(rec);
        }

        public LifeIntervalSnapshot CommitPlannedInterval(string intervalId)
        {
            RequireNotFaulted();
            var rec = intervals.SingleOrDefault(x => x.Id == intervalId);
            if (rec == null) throw new InvalidOperationException("Unknown interval: " + intervalId);
            if (rec.Phase == LifeIntervalPhase.Committed) return new LifeIntervalSnapshot(rec);
            if (rec.Phase != LifeIntervalPhase.Planned && rec.Phase != LifeIntervalPhase.AppliedPendingProof)
                throw new InvalidOperationException("Interval is not committable in phase: " + rec.Phase);

            var r = RequireResident(rec.EntityId);
            r.CurrentFoodNutrition = rec.RemainingNutritionAfter;
            r.WorkSuspended = rec.WorkSuspended;
            rec.Phase = LifeIntervalPhase.Committed;
            if (r.CurrentFoodNutrition / r.Spec.DailyNutritionDemand >= 1.0f)
                ClearAlert(rec.EntityId, "FoodShortage");
            return new LifeIntervalSnapshot(rec);
        }

        public LifeIntervalSnapshot MarkIntervalUnresolved(string intervalId, string reason)
        {
            RequireNotFaulted();
            if (!IsValidToken(reason, 256)) throw new InvalidOperationException("Unresolved reason required");
            var rec = intervals.SingleOrDefault(x => x.Id == intervalId);
            if (rec == null) throw new InvalidOperationException("Unknown interval: " + intervalId);
            if (rec.Phase == LifeIntervalPhase.Committed) throw new InvalidOperationException("Cannot mark committed interval unresolved");
            rec.Phase = LifeIntervalPhase.Unresolved;
            rec.FailureReason = reason;
            var r = RequireResident(rec.EntityId);
            r.WorkSuspended = true;
            RecordOrAggregateAlert(rec.EntityId, r.Spec.DisplayName, "UnresolvedInterval", LifeAlertSeverity.Critical,
                LifeRecommendedAction.ResumePending, r.CurrentFoodNutrition / r.Spec.DailyNutritionDemand, rec.EndTick);
            return new LifeIntervalSnapshot(rec);
        }

        public void CreditSuppliedNutrition(string cause, string entityId, float nutritionAmount)
        {
            RequireNotFaulted();
            if (!IsValidToken(cause, 128) || !IsPositiveFinite(nutritionAmount))
                throw new InvalidOperationException("Invalid nutrition credit");
            if (usedCauses.Contains(cause)) throw new InvalidOperationException("Cause already used: " + cause);
            var r = RequireResident(entityId);
            r.CurrentFoodNutrition += nutritionAmount;
            usedCauses.Add(cause);
            if (r.CurrentFoodNutrition / r.Spec.DailyNutritionDemand >= 1.0f)
            {
                r.WorkSuspended = false;
                ClearAlert(entityId, "FoodShortage");
            }
        }

        // L4a: Deduplicate continuous alerts for the same (Site, Entity, Reason) instead of spamming every 250 ticks.
        private void RecordOrAggregateAlert(string entityId, string residentName, string reasonCode,
            LifeAlertSeverity severity, LifeRecommendedAction action, float remainingFoodDays, long tick)
        {
            var existing = alerts.SingleOrDefault(a => a.SiteId == siteId && a.EntityId == entityId && a.ReasonCode == reasonCode);
            if (existing != null)
            {
                if (tick < existing.LastTick) throw new InvalidOperationException("Alert clock moved backwards");
                existing.Severity = severity;
                existing.RecommendedAction = action;
                existing.RemainingFoodDays = remainingFoodDays;
                existing.LastTick = tick;
                existing.AggregatedOccurrences++;
                return;
            }
            alerts.Add(new LifeAlertRecord
            {
                SiteId = siteId,
                EntityId = entityId,
                ResidentName = residentName,
                ReasonCode = reasonCode,
                Severity = severity,
                RecommendedAction = action,
                RemainingFoodDays = remainingFoodDays,
                FirstTick = tick,
                LastTick = tick,
                AggregatedOccurrences = 1
            });
        }

        private void ClearAlert(string entityId, string reasonCode)
        { alerts.RemoveAll(a => a.SiteId == siteId && a.EntityId == entityId && a.ReasonCode == reasonCode); }

        // L6a: Shared warehouse with single physical ownership (no duplicate native ID, no spending reserved goods).
        public SharedWarehouseSlotSnapshot DepositToWarehouse(string cause, string nativeThingId, string defName, int quantity)
        {
            RequireNotFaulted();
            if (!IsValidToken(cause, 128) || !IsValidToken(nativeThingId, 128) || !IsValidToken(defName, 128) || quantity <= 0)
                throw new InvalidOperationException("Invalid warehouse deposit");
            string replaySlot;
            if (warehouseCauses.TryGetValue(cause, out replaySlot))
            {
                SharedWarehouseSlotRecord existing;
                if (!warehouse.TryGetValue(replaySlot, out existing) || existing.NativeThingId != nativeThingId || existing.DefName != defName || existing.Quantity != quantity)
                    throw new InvalidOperationException("Warehouse deposit cause reused with different item");
                return new SharedWarehouseSlotSnapshot(existing);
            }
            if (usedCauses.Contains(cause)) throw new InvalidOperationException("Cause already used: " + cause);
            if (warehouse.ContainsKey(nativeThingId))
                throw new InvalidOperationException("Native thing is already owned by shared warehouse: " + nativeThingId);

            var slot = new SharedWarehouseSlotRecord
            {
                NativeThingId = nativeThingId,
                CityId = siteId,
                DefName = defName,
                DepositCause = cause,
                Quantity = quantity,
                ReservedQuantity = 0
            };
            warehouse.Add(nativeThingId, slot);
            usedCauses.Add(cause);
            warehouseCauses.Add(cause, nativeThingId);
            return new SharedWarehouseSlotSnapshot(slot);
        }

        public SharedWarehouseSlotSnapshot WithdrawFromWarehouse(string cause, string nativeThingId, int quantity)
        {
            RequireNotFaulted();
            if (!IsValidToken(cause, 128) || !IsValidToken(nativeThingId, 128) || quantity <= 0)
                throw new InvalidOperationException("Invalid warehouse withdrawal");
            if (usedCauses.Contains(cause)) throw new InvalidOperationException("Cause already used: " + cause);
            SharedWarehouseSlotRecord slot;
            if (!warehouse.TryGetValue(nativeThingId, out slot))
                throw new InvalidOperationException("Unknown warehouse thing: " + nativeThingId);
            if (slot.Quantity - slot.ReservedQuantity < quantity)
                throw new InvalidOperationException("Cannot withdraw reserved or unavailable warehouse stock");
            slot.Quantity -= quantity;
            usedCauses.Add(cause);
            var snapshot = new SharedWarehouseSlotSnapshot(slot);
            if (slot.Quantity == 0 && slot.ReservedQuantity == 0) warehouse.Remove(nativeThingId);
            return snapshot;
        }

        // L5: Single injury care with one-time medicine reservation and idempotent proof commit.
        public MedicalCareOrderSnapshot PlanMedicalCare(string cause, string patientEntityId, string medicEntityId,
            string injuryId, string medicineNativeId, bool hasMedicalFacility, long tick)
        {
            RequireNotFaulted();
            if (!IsValidToken(cause, 128) || !IsValidToken(injuryId, 128) || !IsValidToken(medicineNativeId, 128) || tick < 0L)
                throw new InvalidOperationException("Invalid medical care plan");
            var existing = careOrders.SingleOrDefault(x => x.Cause == cause);
            if (existing != null)
            {
                if (existing.PatientEntityId != patientEntityId || existing.MedicEntityId != medicEntityId ||
                    existing.InjuryId != injuryId || existing.MedicineNativeId != medicineNativeId || existing.PlannedTick != tick)
                    throw new InvalidOperationException("Medical care cause reused with different parameters");
                return new MedicalCareOrderSnapshot(existing);
            }
            if (usedCauses.Contains(cause)) throw new InvalidOperationException("Cause already used: " + cause);
            if (!hasMedicalFacility) throw new InvalidOperationException("Medical care requires an available medical facility");
            var patient = RequireResident(patientEntityId);
            var medic = RequireResident(medicEntityId);
            if (patient.Mode != LifeResponsibilityMode.DelegatedLife || medic.Mode != LifeResponsibilityMode.DelegatedLife)
                throw new InvalidOperationException("Both patient and medic must be in DelegatedLife mode");
            if (medic.WorkSuspended) throw new InvalidOperationException("Medic is work-suspended due to shortage or crisis");

            SharedWarehouseSlotRecord medSlot;
            if (!warehouse.TryGetValue(medicineNativeId, out medSlot) || medSlot.Quantity - medSlot.ReservedQuantity < 1)
                throw new InvalidOperationException("Required medicine is unavailable in shared warehouse");
            medSlot.ReservedQuantity += 1;

            var rec = new MedicalCareOrderRecord
            {
                Id = "care:" + (nextLocalId++).ToString(CultureInfo.InvariantCulture),
                Cause = cause,
                PatientEntityId = patientEntityId,
                MedicEntityId = medicEntityId,
                InjuryId = injuryId,
                MedicineNativeId = medicineNativeId,
                HasMedicalFacility = true,
                PlannedTick = tick,
                CommittedTick = -1L,
                Phase = CareOrderPhase.Planned
            };
            rec.Digest = ComputeCareDigest(rec);
            careOrders.Add(rec);
            usedCauses.Add(cause);
            return new MedicalCareOrderSnapshot(rec);
        }

        public MedicalCareOrderSnapshot MarkMedicalCareAppliedPendingProof(string orderId)
        {
            RequireNotFaulted();
            var rec = careOrders.SingleOrDefault(x => x.Id == orderId);
            if (rec == null) throw new InvalidOperationException("Unknown care order: " + orderId);
            if (rec.Phase == CareOrderPhase.AppliedPendingProof || rec.Phase == CareOrderPhase.Committed)
                return new MedicalCareOrderSnapshot(rec);
            if (rec.Phase != CareOrderPhase.Planned)
                throw new InvalidOperationException("Care order cannot transition to applied from " + rec.Phase);
            rec.Phase = CareOrderPhase.AppliedPendingProof;
            return new MedicalCareOrderSnapshot(rec);
        }

        public MedicalCareOrderSnapshot CommitMedicalCare(string orderId, string proofId, long commitTick)
        {
            RequireNotFaulted();
            if (!IsValidToken(proofId, 128)) throw new InvalidOperationException("Care proof ID required");
            var rec = careOrders.SingleOrDefault(x => x.Id == orderId);
            if (rec == null) throw new InvalidOperationException("Unknown care order: " + orderId);
            if (rec.Phase == CareOrderPhase.Committed)
            {
                if (rec.ProofId != proofId) throw new InvalidOperationException("Care order already committed with a different proof");
                return new MedicalCareOrderSnapshot(rec);
            }
            if (rec.Phase != CareOrderPhase.Planned && rec.Phase != CareOrderPhase.AppliedPendingProof)
                throw new InvalidOperationException("Care order cannot commit from " + rec.Phase);
            if (commitTick < rec.PlannedTick) throw new InvalidOperationException("Commit tick precedes plan tick");

            SharedWarehouseSlotRecord medSlot;
            if (!warehouse.TryGetValue(rec.MedicineNativeId, out medSlot) || medSlot.ReservedQuantity < 1 || medSlot.Quantity < 1)
                throw new InvalidOperationException("Reserved medicine slot corrupted");
            medSlot.ReservedQuantity -= 1;
            medSlot.Quantity -= 1;
            if (medSlot.Quantity == 0 && medSlot.ReservedQuantity == 0) warehouse.Remove(rec.MedicineNativeId);

            rec.ProofId = proofId;
            rec.CommittedTick = commitTick;
            rec.Phase = CareOrderPhase.Committed;
            return new MedicalCareOrderSnapshot(rec);
        }

        public MedicalCareOrderSnapshot MarkMedicalCareUnresolved(string orderId, string reason)
        {
            RequireNotFaulted();
            if (!IsValidToken(reason, 256)) throw new InvalidOperationException("Failure reason required");
            var rec = careOrders.SingleOrDefault(x => x.Id == orderId);
            if (rec == null) throw new InvalidOperationException("Unknown care order: " + orderId);
            if (rec.Phase == CareOrderPhase.Committed || rec.Phase == CareOrderPhase.Cancelled) throw new InvalidOperationException("Cannot mark finalized care unresolved");
            rec.Phase = CareOrderPhase.Unresolved;
            rec.FailureReason = reason;
            // Keep medicine reserved so it is neither double-spent nor silently re-applied.
            return new MedicalCareOrderSnapshot(rec);
        }

        public MedicalCareOrderSnapshot ResolveUnresolvedMedicalCare(string causeKey, string orderId, bool confirmedConsumed, int tick)
        {
            RequireNotFaulted(); if (!IsValidToken(causeKey, 128) || tick < 0) throw new InvalidOperationException("Invalid resolution");
            var rec = careOrders.SingleOrDefault(x => x.Id == orderId); if (rec == null) throw new InvalidOperationException("Unknown care order");
            string proof = "resolve:" + Hash("care", causeKey, orderId, confirmedConsumed ? "1" : "0", tick.ToString(CultureInfo.InvariantCulture));
            if (usedCauses.Contains(causeKey)) { if (rec.ProofId == proof) return new MedicalCareOrderSnapshot(rec); throw new InvalidOperationException("Conflicting resolution cause"); }
            if (rec.Phase != CareOrderPhase.Unresolved || tick < rec.PlannedTick) throw new InvalidOperationException("Care is not unresolved");
            SharedWarehouseSlotRecord slot; if (!warehouse.TryGetValue(rec.MedicineNativeId, out slot) || slot.ReservedQuantity < 1 || slot.Quantity < 1) throw new InvalidOperationException("Reserved medicine missing");
            slot.ReservedQuantity--; if (confirmedConsumed) slot.Quantity--;
            if (slot.Quantity == 0 && slot.ReservedQuantity == 0) warehouse.Remove(rec.MedicineNativeId);
            rec.ProofId = proof; rec.CommittedTick = tick; rec.Phase = confirmedConsumed ? CareOrderPhase.Committed : CareOrderPhase.Cancelled; usedCauses.Add(causeKey);
            return new MedicalCareOrderSnapshot(rec);
        }

        // L7a/L7b: Material reservation + work progress + single-output production (no double manufacture on replay).
        public ProductionOrderSnapshot ReserveProductionOrder(string cause, string workerEntityId, string recipeId, string facilityId,
            string materialNativeId, int materialQuantity, long requiredWorkTicks, string outputDefName, int expectedOutputQuantity, long tick)
        {
            RequireNotFaulted();
            if (!IsValidToken(cause, 128) || !IsValidToken(recipeId, 128) || !IsValidToken(facilityId, 128) ||
                !IsValidToken(materialNativeId, 128) || !IsValidToken(outputDefName, 128) ||
                materialQuantity <= 0 || requiredWorkTicks <= 0L || expectedOutputQuantity <= 0 || tick < 0L)
                throw new InvalidOperationException("Invalid production order parameters");
            var existing = productionOrders.SingleOrDefault(x => x.Cause == cause);
            if (existing != null)
            {
                if (existing.WorkerEntityId != workerEntityId || existing.RecipeId != recipeId ||
                    existing.FacilityId != facilityId || existing.MaterialNativeId != materialNativeId ||
                    existing.ReservedMaterialQuantity != materialQuantity || existing.RequiredWorkTicks != requiredWorkTicks ||
                    existing.OutputDefName != outputDefName || existing.ExpectedOutputQuantity != expectedOutputQuantity || existing.CreatedTick != tick)
                    throw new InvalidOperationException("Production cause reused with different parameters");
                return new ProductionOrderSnapshot(existing);
            }
            if (usedCauses.Contains(cause)) throw new InvalidOperationException("Cause already used: " + cause);

            var worker = RequireResident(workerEntityId);
            if (worker.Mode != LifeResponsibilityMode.DelegatedLife)
                throw new InvalidOperationException("Worker must be in DelegatedLife mode");
            if (worker.WorkSuspended)
                throw new InvalidOperationException("Worker is work-suspended due to shortage or unresolved state");

            SharedWarehouseSlotRecord matSlot;
            if (!warehouse.TryGetValue(materialNativeId, out matSlot) || matSlot.Quantity - matSlot.ReservedQuantity < materialQuantity)
                throw new InvalidOperationException("Insufficient available local warehouse material");
            matSlot.ReservedQuantity += materialQuantity;

            var rec = new ProductionOrderRecord
            {
                Id = "prod:" + (nextLocalId++).ToString(CultureInfo.InvariantCulture),
                Cause = cause,
                CityId = siteId,
                WorkerEntityId = workerEntityId,
                RecipeId = recipeId,
                FacilityId = facilityId,
                MaterialNativeId = materialNativeId,
                ReservedMaterialQuantity = materialQuantity,
                RequiredWorkTicks = requiredWorkTicks,
                CompletedWorkTicks = 0L,
                OutputDefName = outputDefName,
                ExpectedOutputQuantity = expectedOutputQuantity,
                CreatedTick = tick,
                CommittedTick = -1L,
                Phase = ProductionOrderPhase.Reserved
            };
            rec.Digest = ComputeProductionDigest(rec);
            productionOrders.Add(rec);
            usedCauses.Add(cause);
            return new ProductionOrderSnapshot(rec);
        }

        public ProductionOrderSnapshot AdvanceProductionWork(string orderId, long deltaTicks)
        {
            RequireNotFaulted();
            if (deltaTicks <= 0L) throw new InvalidOperationException("Work delta must be positive");
            var rec = productionOrders.SingleOrDefault(x => x.Id == orderId);
            if (rec == null) throw new InvalidOperationException("Unknown production order: " + orderId);
            if (rec.Phase != ProductionOrderPhase.Reserved && rec.Phase != ProductionOrderPhase.InProgress)
                throw new InvalidOperationException("Production order cannot advance work in phase " + rec.Phase);
            var worker = RequireResident(rec.WorkerEntityId);
            if (worker.WorkSuspended) throw new InvalidOperationException("Worker is suspended; cannot advance production");
            rec.CompletedWorkTicks = Math.Min(rec.RequiredWorkTicks, checked(rec.CompletedWorkTicks + deltaTicks));
            rec.Phase = rec.CompletedWorkTicks >= rec.RequiredWorkTicks ? ProductionOrderPhase.OutputPendingProof : ProductionOrderPhase.InProgress;
            return new ProductionOrderSnapshot(rec);
        }

        public ProductionOrderSnapshot CommitProductionOutput(string orderId, string producedOutputNativeId, long commitTick)
        {
            RequireNotFaulted();
            if (!IsValidToken(producedOutputNativeId, 128)) throw new InvalidOperationException("Output native ID required");
            var rec = productionOrders.SingleOrDefault(x => x.Id == orderId);
            if (rec == null) throw new InvalidOperationException("Unknown production order: " + orderId);
            if (rec.Phase == ProductionOrderPhase.Committed)
            {
                if (rec.ProducedOutputId != producedOutputNativeId)
                    throw new InvalidOperationException("Production order already committed with a different output ID");
                return new ProductionOrderSnapshot(rec);
            }
            if (rec.Phase != ProductionOrderPhase.OutputPendingProof)
                throw new InvalidOperationException("Production order is not ready for output commit: " + rec.Phase);
            if (commitTick < rec.CreatedTick) throw new InvalidOperationException("Commit tick precedes order creation");
            if (warehouse.ContainsKey(producedOutputNativeId))
                throw new InvalidOperationException("Output native ID already exists in warehouse");

            SharedWarehouseSlotRecord matSlot;
            if (!warehouse.TryGetValue(rec.MaterialNativeId, out matSlot) ||
                matSlot.ReservedQuantity < rec.ReservedMaterialQuantity || matSlot.Quantity < rec.ReservedMaterialQuantity)
                throw new InvalidOperationException("Reserved production material missing");
            matSlot.ReservedQuantity -= rec.ReservedMaterialQuantity;
            matSlot.Quantity -= rec.ReservedMaterialQuantity;
            if (matSlot.Quantity == 0 && matSlot.ReservedQuantity == 0) warehouse.Remove(rec.MaterialNativeId);

            warehouse.Add(producedOutputNativeId, new SharedWarehouseSlotRecord
            {
                NativeThingId = producedOutputNativeId,
                CityId = siteId,
                DefName = rec.OutputDefName,
                DepositCause = "prod-out:" + rec.Id,
                Quantity = rec.ExpectedOutputQuantity,
                ReservedQuantity = 0
            });
            rec.ProducedOutputId = producedOutputNativeId;
            rec.CommittedTick = commitTick;
            rec.Phase = ProductionOrderPhase.Committed;
            return new ProductionOrderSnapshot(rec);
        }

        public ProductionOrderSnapshot CancelProductionOrder(string orderId)
        {
            RequireNotFaulted();
            var rec = productionOrders.SingleOrDefault(x => x.Id == orderId);
            if (rec == null) throw new InvalidOperationException("Unknown production order: " + orderId);
            if (rec.Phase == ProductionOrderPhase.Cancelled) return new ProductionOrderSnapshot(rec);
            if (rec.Phase != ProductionOrderPhase.Reserved && rec.Phase != ProductionOrderPhase.InProgress)
                throw new InvalidOperationException("Cannot cancel production order in phase " + rec.Phase);

            SharedWarehouseSlotRecord matSlot;
            if (warehouse.TryGetValue(rec.MaterialNativeId, out matSlot))
            {
                if (matSlot.ReservedQuantity < rec.ReservedMaterialQuantity)
                    throw new InvalidOperationException("Reserved material accounting corrupted");
                matSlot.ReservedQuantity -= rec.ReservedMaterialQuantity;
            }
            rec.Phase = ProductionOrderPhase.Cancelled;
            return new ProductionOrderSnapshot(rec);
        }

        public ProductionOrderSnapshot MarkProductionOrderUnresolved(string orderId, string reason)
        {
            RequireNotFaulted();
            if (!IsValidToken(reason, 256)) throw new InvalidOperationException("Failure reason required");
            var rec = productionOrders.SingleOrDefault(x => x.Id == orderId);
            if (rec == null) throw new InvalidOperationException("Unknown production order: " + orderId);
            if (rec.Phase == ProductionOrderPhase.Committed || rec.Phase == ProductionOrderPhase.Cancelled || rec.Phase == ProductionOrderPhase.ResolvedConsumed)
                throw new InvalidOperationException("Cannot mark finalized production order unresolved");
            rec.Phase = ProductionOrderPhase.Unresolved;
            rec.FailureReason = reason;
            // Keep material reserved so it is neither double-spent nor silently re-manufactured.
            return new ProductionOrderSnapshot(rec);
        }

        public ProductionOrderSnapshot ResolveUnresolvedProductionOrder(string causeKey, string orderId, bool confirmedConsumed, int tick)
        {
            RequireNotFaulted(); if (!IsValidToken(causeKey, 128) || tick < 0) throw new InvalidOperationException("Invalid resolution");
            var rec = productionOrders.SingleOrDefault(x => x.Id == orderId); if (rec == null) throw new InvalidOperationException("Unknown production order");
            string proof = "resolve:" + Hash("production", causeKey, orderId, confirmedConsumed ? "1" : "0", tick.ToString(CultureInfo.InvariantCulture));
            if (usedCauses.Contains(causeKey)) { if (rec.ResolutionProofId == proof) return new ProductionOrderSnapshot(rec); throw new InvalidOperationException("Conflicting resolution cause"); }
            if (rec.Phase != ProductionOrderPhase.Unresolved || tick < rec.CreatedTick) throw new InvalidOperationException("Production is not unresolved");
            SharedWarehouseSlotRecord slot; if (!warehouse.TryGetValue(rec.MaterialNativeId, out slot) || slot.ReservedQuantity < rec.ReservedMaterialQuantity || slot.Quantity < rec.ReservedMaterialQuantity) throw new InvalidOperationException("Reserved material missing");
            slot.ReservedQuantity -= rec.ReservedMaterialQuantity; if (confirmedConsumed) slot.Quantity -= rec.ReservedMaterialQuantity;
            if (slot.Quantity == 0 && slot.ReservedQuantity == 0) warehouse.Remove(rec.MaterialNativeId);
            rec.ResolutionProofId = proof; rec.CommittedTick = tick; rec.Phase = confirmedConsumed ? ProductionOrderPhase.ResolvedConsumed : ProductionOrderPhase.Cancelled; usedCauses.Add(causeKey);
            return new ProductionOrderSnapshot(rec);
        }

        public void Validate()
        {
            if (faulted) throw new InvalidOperationException("Engine is faulted: " + faultReason);
            try
            {
                // 1. Validate committed interval chains per resident.
                foreach (var kv in residents)
                {
                    if (kv.Value.Reservation != null) DeriveProcessedThroughTick(kv.Key);
                }
                // 2. Validate digests and invariants on all intervals.
                var ivIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var iv in intervals)
                {
                    if (!ivIds.Add(iv.Id) || iv.Digest != ComputeIntervalDigest(iv))
                        throw new InvalidOperationException("Interval record integrity failure: " + iv.Id);
                    if (iv.Phase == LifeIntervalPhase.Unresolved && !IsValidToken(iv.FailureReason, 256))
                        throw new InvalidOperationException("Unresolved interval lacks failure reason");
                }
                // 3. Validate warehouse reservation totals match active care + production reservations exactly.
                var expectedReserved = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var care in careOrders)
                {
                    if (care.Digest != ComputeCareDigest(care))
                        throw new InvalidOperationException("Care order digest mismatch: " + care.Id);
                    if (care.Phase != CareOrderPhase.Committed && care.Phase != CareOrderPhase.Cancelled)
                    {
                        int cur; expectedReserved.TryGetValue(care.MedicineNativeId, out cur);
                        expectedReserved[care.MedicineNativeId] = checked(cur + 1);
                    }
                }
                foreach (var prod in productionOrders)
                {
                    if (prod.Digest != ComputeProductionDigest(prod))
                        throw new InvalidOperationException("Production order digest mismatch: " + prod.Id);
                    if (prod.Phase == ProductionOrderPhase.Reserved || prod.Phase == ProductionOrderPhase.InProgress ||
                        prod.Phase == ProductionOrderPhase.OutputPendingProof || prod.Phase == ProductionOrderPhase.Unresolved)
                    {
                        int cur; expectedReserved.TryGetValue(prod.MaterialNativeId, out cur);
                        expectedReserved[prod.MaterialNativeId] = checked(cur + prod.ReservedMaterialQuantity);
                    }
                }
                foreach (var slot in warehouse.Values)
                {
                    if (slot.Quantity < 0 || slot.ReservedQuantity < 0 || slot.ReservedQuantity > slot.Quantity)
                        throw new InvalidOperationException("Warehouse slot quantities invalid: " + slot.NativeThingId);
                    int exp; expectedReserved.TryGetValue(slot.NativeThingId, out exp);
                    if (slot.ReservedQuantity != exp)
                        throw new InvalidOperationException("Warehouse reserved total disagrees with active orders: " + slot.NativeThingId);
                }
                foreach (var kv in expectedReserved)
                    if (!warehouse.ContainsKey(kv.Key))
                        throw new InvalidOperationException("Active reservation references missing warehouse thing: " + kv.Key);
            }
            catch (Exception ex)
            {
                faulted = true;
                faultReason = ex.Message;
                throw;
            }
        }

        private string ComputeIntervalDigest(LifeIntervalRecord r)
        {
            return Hash("life-interval-v1", scopeId, siteId, r.Id, r.Cause, r.EntityId, r.PreviousIntervalId,
                r.StartTick.ToString(CultureInfo.InvariantCulture), r.EndTick.ToString(CultureInfo.InvariantCulture),
                r.RequiredNutrition.ToString("R", CultureInfo.InvariantCulture));
        }

        private string ComputeCareDigest(MedicalCareOrderRecord r)
        {
            return Hash("life-care-v1", scopeId, siteId, r.Id, r.Cause, r.PatientEntityId, r.MedicEntityId,
                r.InjuryId, r.MedicineNativeId, r.PlannedTick.ToString(CultureInfo.InvariantCulture));
        }

        private string ComputeProductionDigest(ProductionOrderRecord r)
        {
            return Hash("life-prod-v1", scopeId, siteId, r.Id, r.Cause, r.WorkerEntityId, r.RecipeId, r.FacilityId,
                r.MaterialNativeId, r.ReservedMaterialQuantity.ToString(CultureInfo.InvariantCulture),
                r.RequiredWorkTicks.ToString(CultureInfo.InvariantCulture), r.OutputDefName,
                r.ExpectedOutputQuantity.ToString(CultureInfo.InvariantCulture),
                r.CreatedTick.ToString(CultureInfo.InvariantCulture));
        }
    }
}
