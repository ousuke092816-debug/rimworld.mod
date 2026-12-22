using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Inheritance.Colony
{
    public enum RescueCustodyStatus { ActiveAlive, DeceasedCorpse, HandedOver, ReturnedToOriginal }
    public enum RescueHandoverPhase { Prepared, Applied, Committed, Unresolved, Cancelled }
    public enum RescueEligibilityFailure
    {
        None, OriginalCaravanStillReachable, DifferentTile, RescueCaravanMoving,
        NotPlayerOwned, MissingHumanEscort, InsufficientCarryCapacity,
        ExceedsPassengerLimit, ActiveLockConflict, ResidentAlreadyHandedOver,
        CorpseFlagMismatch, RescueCaravanSameAsOriginal, InvalidArgument, EngineFaulted
    }

    internal static class RescueModelUtility
    {
        internal static bool IsToken(string value)
        {
            if (String.IsNullOrEmpty(value) || value != value.Trim()) return false;
            foreach (char c in value) if (Char.IsControl(c)) return false;
            return true;
        }

        internal static void Token(string value, string name)
        {
            if (!IsToken(value)) throw new ArgumentException("Expected a nonempty, trimmed token without control characters.", name);
        }

        internal static bool ValidMass(float value)
        {
            return !Single.IsNaN(value) && !Single.IsInfinity(value) && value >= 0;
        }

        internal static string Digest(params string[] values)
        {
            StringBuilder builder = new StringBuilder();
            foreach (string value in values)
            {
                string part = value ?? String.Empty;
                builder.Append(part.Length.ToString(CultureInfo.InvariantCulture));
                builder.Append(':');
                builder.Append(part);
            }
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(builder.ToString()));
                StringBuilder hex = new StringBuilder(bytes.Length * 2);
                foreach (byte b in bytes) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return hex.ToString();
            }
        }

        internal static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        internal static string Number(float value) { return value.ToString("R", CultureInfo.InvariantCulture); }
    }

    public sealed class ImmutableCustodyReceipt
    {
        public readonly string ReceiptId, ScopeId, SiteId, OriginalCaravanId, EntityId, NativeId, DisplayName, HistoricalLinkDigest;
        public readonly int TileId, RegisteredTick;
        public readonly bool IsAnimal;
        public readonly float MassKg;
        public readonly RescueCustodyStatus Status;

        public ImmutableCustodyReceipt(string receiptId, string scopeId, string siteId, int tileId,
            string originalCaravanId, string entityId, string nativeId, string displayName,
            bool isAnimal, float massKg, int registeredTick, RescueCustodyStatus status)
        {
            RescueModelUtility.Token(receiptId, "receiptId");
            RescueModelUtility.Token(scopeId, "scopeId");
            RescueModelUtility.Token(siteId, "siteId");
            RescueModelUtility.Token(originalCaravanId, "originalCaravanId");
            RescueModelUtility.Token(entityId, "entityId");
            RescueModelUtility.Token(nativeId, "nativeId");
            RescueModelUtility.Token(displayName, "displayName");
            if (tileId < 0 || registeredTick < 0 || !RescueModelUtility.ValidMass(massKg) ||
                !Enum.IsDefined(typeof(RescueCustodyStatus), status)) throw new ArgumentException("Invalid custody values.");
            ReceiptId = receiptId; ScopeId = scopeId; SiteId = siteId; TileId = tileId;
            OriginalCaravanId = originalCaravanId; EntityId = entityId; NativeId = nativeId;
            DisplayName = displayName; IsAnimal = isAnimal; MassKg = massKg;
            RegisteredTick = registeredTick; Status = status;
            HistoricalLinkDigest = CalculateHistoricalLinkDigest();
        }

        internal string CalculateHistoricalLinkDigest()
        {
            return RescueModelUtility.Digest("InheritanceRescueCustodyV1", ReceiptId, ScopeId, SiteId,
                RescueModelUtility.Number(TileId), OriginalCaravanId, EntityId, NativeId, DisplayName,
                IsAnimal ? "1" : "0", RescueModelUtility.Number(MassKg), RescueModelUtility.Number(RegisteredTick));
        }
    }

    public sealed class OriginalCaravanLossProof
    {
        public readonly string ProofId, OriginalCaravanId, SiteId, Reason;
        public readonly int TileId, RecordedTick;
        public readonly bool IsConfirmedLost;
        public OriginalCaravanLossProof(string proofId, string originalCaravanId, string siteId, int tileId,
            int recordedTick, string reason, bool isConfirmedLost)
        {
            RescueModelUtility.Token(proofId, "proofId");
            RescueModelUtility.Token(originalCaravanId, "originalCaravanId");
            RescueModelUtility.Token(siteId, "siteId");
            RescueModelUtility.Token(reason, "reason");
            if (tileId < 0 || recordedTick < 0) throw new ArgumentException("Invalid loss proof values.");
            ProofId = proofId; OriginalCaravanId = originalCaravanId; SiteId = siteId;
            TileId = tileId; RecordedTick = recordedTick; Reason = reason; IsConfirmedLost = isConfirmedLost;
        }
    }

    public sealed class RescueCaravanCandidate
    {
        public readonly string CaravanId, OwnerFactionId;
        public readonly bool IsPlayerOwned, IsStopped;
        public readonly int CurrentTileId, HumanEscortCount, AvailablePassengerSlots, ActiveLockConflictCount, ObservedTick;
        public readonly float AvailableCarryCapacityKg;
        public RescueCaravanCandidate(string caravanId, string ownerFactionId, bool isPlayerOwned,
            int currentTileId, bool isStopped, int humanEscortCount, int availablePassengerSlots,
            float availableCarryCapacityKg, int activeLockConflictCount, int observedTick)
        {
            RescueModelUtility.Token(caravanId, "caravanId");
            RescueModelUtility.Token(ownerFactionId, "ownerFactionId");
            if (currentTileId < 0 || humanEscortCount < 0 || availablePassengerSlots < 0 ||
                activeLockConflictCount < 0 || observedTick < 0 || !RescueModelUtility.ValidMass(availableCarryCapacityKg))
                throw new ArgumentException("Invalid rescue caravan values.");
            CaravanId = caravanId; OwnerFactionId = ownerFactionId; IsPlayerOwned = isPlayerOwned;
            CurrentTileId = currentTileId; IsStopped = isStopped; HumanEscortCount = humanEscortCount;
            AvailablePassengerSlots = availablePassengerSlots; AvailableCarryCapacityKg = availableCarryCapacityKg;
            ActiveLockConflictCount = activeLockConflictCount; ObservedTick = observedTick;
        }
    }

    public sealed class RescueEligibilityReport
    {
        public readonly bool IsEligible;
        public readonly ReadOnlyCollection<RescueEligibilityFailure> Failures;
        public readonly ReadOnlyCollection<string> BlockingDetails;
        public readonly float RemainingCapacityAfterKg;
        public readonly int RemainingSlotsAfter;
        internal RescueEligibilityReport(List<RescueEligibilityFailure> failures, List<string> details, float capacity, int slots)
        {
            Failures = new ReadOnlyCollection<RescueEligibilityFailure>(new List<RescueEligibilityFailure>(failures));
            BlockingDetails = new ReadOnlyCollection<string>(new List<string>(details));
            IsEligible = failures.Count == 0; RemainingCapacityAfterKg = capacity; RemainingSlotsAfter = slots;
        }
    }

    public static class RescueCaravanEligibilityEvaluator
    {
        private static void Add(List<RescueEligibilityFailure> failures, List<string> details,
            RescueEligibilityFailure failure, string detail)
        {
            failures.Add(failure); details.Add(detail);
        }

        public static RescueEligibilityReport Evaluate(ImmutableCustodyReceipt custody, OriginalCaravanLossProof lossProof,
            RescueCaravanCandidate candidate, bool isCorpseTransfer, IEnumerable<SupplyTransferLockKey> activeLocks,
            TransportConflictProbe probe, bool hasActiveLifeOrProductionLock, string engineFaultReason)
        {
            List<RescueEligibilityFailure> failures = new List<RescueEligibilityFailure>();
            List<string> details = new List<string>();
            if (!String.IsNullOrEmpty(engineFaultReason))
                Add(failures, details, RescueEligibilityFailure.EngineFaulted, engineFaultReason);
            if (custody == null || candidate == null)
            {
                Add(failures, details, RescueEligibilityFailure.InvalidArgument, "Custody and rescue caravan are required.");
                return new RescueEligibilityReport(failures, details, 0, 0);
            }
            if (lossProof == null || !lossProof.IsConfirmedLost || lossProof.OriginalCaravanId != custody.OriginalCaravanId ||
                lossProof.SiteId != custody.SiteId || lossProof.TileId != custody.TileId)
                Add(failures, details, RescueEligibilityFailure.OriginalCaravanStillReachable, "Matching confirmed original caravan loss proof is required.");
            if (candidate.CaravanId == custody.OriginalCaravanId)
                Add(failures, details, RescueEligibilityFailure.RescueCaravanSameAsOriginal, "Rescue caravan is the original caravan.");
            if (candidate.CurrentTileId != custody.TileId)
                Add(failures, details, RescueEligibilityFailure.DifferentTile, "Rescue caravan is at a different tile.");
            if (!candidate.IsStopped) Add(failures, details, RescueEligibilityFailure.RescueCaravanMoving, "Rescue caravan is moving.");
            if (!candidate.IsPlayerOwned) Add(failures, details, RescueEligibilityFailure.NotPlayerOwned, "Rescue caravan is not player-owned.");
            if (candidate.HumanEscortCount < 1) Add(failures, details, RescueEligibilityFailure.MissingHumanEscort, "A human escort is required.");
            if (!isCorpseTransfer && candidate.AvailablePassengerSlots < 1)
                Add(failures, details, RescueEligibilityFailure.ExceedsPassengerLimit, "A passenger slot is required.");
            if (candidate.AvailableCarryCapacityKg < custody.MassKg)
                Add(failures, details, RescueEligibilityFailure.InsufficientCarryCapacity, "Insufficient carrying capacity.");
            if (candidate.ActiveLockConflictCount != 0 || hasActiveLifeOrProductionLock ||
                SupplyTransferConflictPredicate.AnyConflict(activeLocks, probe))
                Add(failures, details, RescueEligibilityFailure.ActiveLockConflict, "An active operation conflicts with the rescue.");
            if (custody.Status == RescueCustodyStatus.HandedOver || custody.Status == RescueCustodyStatus.ReturnedToOriginal)
                Add(failures, details, RescueEligibilityFailure.ResidentAlreadyHandedOver, "Custody has already ended.");
            else if ((custody.Status == RescueCustodyStatus.ActiveAlive && isCorpseTransfer) ||
                (custody.Status == RescueCustodyStatus.DeceasedCorpse && !isCorpseTransfer))
                Add(failures, details, RescueEligibilityFailure.CorpseFlagMismatch, "Transfer type does not match custody status.");
            return new RescueEligibilityReport(failures, details, candidate.AvailableCarryCapacityKg - custody.MassKg,
                candidate.AvailablePassengerSlots - (isCorpseTransfer ? 0 : 1));
        }
    }
}
