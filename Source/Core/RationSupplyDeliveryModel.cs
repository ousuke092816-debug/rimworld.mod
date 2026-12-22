using System.Collections.Generic;

namespace Inheritance.Core
{
    public enum RationSupplyDeliveryPhase { Prepared = 0, Applied = 1, Committed = 2, Unresolved = 3 }
    public enum SupplyDeliveryProofStage { Prepared = 0, Applying = 1, Committed = 2, NeedsReconciliation = 3 }
    public enum SupplyDeliveryOutcomeKind { MovedUniquely = 0, NotMovedStillAtSource = 1, MissingOrAmbiguous = 2 }

    public sealed class SupplyDeliverySourceManifest
    {
        public readonly string ScopeId;
        public readonly string Actor;
        public readonly string TransferId;
        public readonly string TransferDigest;
        public readonly string IntentId;
        public readonly string IntentDigest;
        public readonly string ArmOperationId;
        public readonly string EntityId;
        public readonly string NativeId;
        public readonly string CityId;
        public readonly string StoreTransferId;
        public readonly string CaravanId;
        public readonly string SourceNativeId;
        public readonly string SourceEntityId;
        public readonly string SourceKind;
        public readonly string FoodNativeId;
        public readonly string DefName;
        public readonly string StuffDef;
        public readonly int Tile;
        public readonly int WholeCount;
        public readonly int HitPoints;
        public readonly float UnitNutrition;
        public readonly float DailyDemand;
        public SupplyDeliverySourceManifest(
            string scopeId,
            string actor,
            string transferId,
            string transferDigest,
            string intentId,
            string intentDigest,
            string armOperationId,
            string entityId,
            string nativeId,
            string cityId,
            string storeTransferId,
            string caravanId,
            string sourceNativeId,
            string sourceEntityId,
            string sourceKind,
            string foodNativeId,
            string defName,
            string stuffDef,
            int tile,
            int wholeCount,
            int hitPoints,
            float unitNutrition,
            float dailyDemand)
        {
            ScopeId = scopeId;
            Actor = actor;
            TransferId = transferId;
            TransferDigest = transferDigest;
            IntentId = intentId;
            IntentDigest = intentDigest;
            ArmOperationId = armOperationId;
            EntityId = entityId;
            NativeId = nativeId;
            CityId = cityId;
            StoreTransferId = storeTransferId;
            CaravanId = caravanId;
            SourceNativeId = sourceNativeId;
            SourceEntityId = sourceEntityId;
            SourceKind = sourceKind;
            FoodNativeId = foodNativeId;
            DefName = defName;
            StuffDef = stuffDef;
            Tile = tile;
            WholeCount = wholeCount;
            HitPoints = hitPoints;
            UnitNutrition = unitNutrition;
            DailyDemand = dailyDemand;
        }
    }

    public sealed class SupplyDeliveryProofRecord
    {
        public readonly string OperationId;
        public readonly string LeaseId;
        public readonly string Actor;
        public readonly string Kind;
        public readonly string Cause;
        public readonly string CustodyId;
        public readonly string IdentityKey;
        public readonly SupplyDeliveryProofStage Stage;
        public readonly string EntityStatus;
        public readonly int Revision;
        public readonly int Quantity;
        public readonly string Authority;
        public readonly bool HasBinding;
        public readonly string ScopeId;
        public SupplyDeliveryProofRecord(
            string operationId,
            string leaseId,
            string actor,
            string kind,
            string cause,
            string custodyId,
            string identityKey,
            SupplyDeliveryProofStage stage,
            string entityStatus,
            int revision,
            int quantity,
            string authority,
            bool hasBinding,
            string scopeId)
        {
            OperationId = operationId;
            LeaseId = leaseId;
            Actor = actor;
            Kind = kind;
            Cause = cause;
            CustodyId = custodyId;
            IdentityKey = identityKey;
            Stage = stage;
            EntityStatus = entityStatus;
            Revision = revision;
            Quantity = quantity;
            Authority = authority;
            HasBinding = hasBinding;
            ScopeId = scopeId;
        }
    }

    public sealed class SupplyDeliveryNativeObservation
    {
        public readonly bool SourceExists;
        public readonly bool RecipientExists;
        public readonly bool FoodAtSource;
        public readonly bool FoodAtRecipient;
        public readonly int FoodUniqueOwnerCount;
        public readonly string ActualFoodNativeId;
        public readonly string ActualDefName;
        public readonly string ActualStuffDef;
        public readonly int ActualWholeCount;
        public readonly int ActualHitPoints;
        public readonly int ActualTile;
        public readonly bool CaravanStopped;
        public readonly bool RecipientEligible;
        public readonly bool StackedWithExisting;
        public SupplyDeliveryNativeObservation(
            bool sourceExists,
            bool recipientExists,
            bool foodAtSource,
            bool foodAtRecipient,
            int foodUniqueOwnerCount,
            string actualFoodNativeId,
            string actualDefName,
            string actualStuffDef,
            int actualWholeCount,
            int actualHitPoints,
            int actualTile,
            bool caravanStopped,
            bool recipientEligible,
            bool stackedWithExisting)
        {
            SourceExists = sourceExists;
            RecipientExists = recipientExists;
            FoodAtSource = foodAtSource;
            FoodAtRecipient = foodAtRecipient;
            FoodUniqueOwnerCount = foodUniqueOwnerCount;
            ActualFoodNativeId = actualFoodNativeId;
            ActualDefName = actualDefName;
            ActualStuffDef = actualStuffDef;
            ActualWholeCount = actualWholeCount;
            ActualHitPoints = actualHitPoints;
            ActualTile = actualTile;
            CaravanStopped = caravanStopped;
            RecipientEligible = recipientEligible;
            StackedWithExisting = stackedWithExisting;
        }
    }

    public interface ISupplyDeliveryClock
    {
        int CurrentTick { get; }
    }

    public interface ISupplyDeliveryLedgerPort
    {
        string ScopeId { get; }
        long NextSequence { get; }
        void AssertWriteAccess(string actor);
        bool HasPendingCityReference(string cityId);
        bool IsArmedTransferCurrent(string actor, string transferId, out SupplyDeliverySourceManifest manifest, out string problem);
        SupplyDeliveryProofRecord FindProof(string actor, string cause);
        IList<SupplyDeliveryProofRecord> ListProofsByPrefix(string prefix);
        SupplyDeliveryProofRecord AllocateAndPrepareProof(string actor, string cause, string identityKey, string custodyId);
        SupplyDeliveryProofRecord CommitProof(string actor, string operationId);
    }

    public interface ISupplyNativePort
    {
        SupplyDeliveryNativeObservation InspectBeforeMove(SupplyDeliverySourceManifest manifest);
        SupplyDeliveryNativeObservation MoveWholeStackWithoutMerge(SupplyDeliverySourceManifest manifest);
        SupplyDeliveryNativeObservation ObserveAfterFault(SupplyDeliverySourceManifest manifest);
    }
}

