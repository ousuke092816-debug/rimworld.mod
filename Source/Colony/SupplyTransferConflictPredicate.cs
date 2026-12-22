using System;
using System.Collections.Generic;
using System.Linq;

namespace Inheritance.Colony
{
    public sealed class SupplyTransferLockKey
    {
        public readonly string TransferId, IntentId, CityId, RecipientEntityId, SourceEntityId, RecipientNativeId, SourceNativeId, FoodNativeId;
        public readonly bool IsActive;
        public SupplyTransferLockKey(string transferId, string intentId, string cityId, string recipientEntityId, string sourceEntityId,
            string recipientNativeId, string sourceNativeId, string foodNativeId, bool isActive)
        {
            TransferId = transferId; IntentId = intentId; CityId = cityId;
            RecipientEntityId = recipientEntityId; SourceEntityId = sourceEntityId;
            RecipientNativeId = recipientNativeId; SourceNativeId = sourceNativeId;
            FoodNativeId = foodNativeId; IsActive = isActive;
        }
    }

    public sealed class TransportConflictProbe
    {
        public readonly string SourceCityId, DestinationCityId;
        public readonly string[] EntityIds;
        public readonly string[] FoodNativeIds;
        public TransportConflictProbe(string sourceCityId, string destinationCityId, IEnumerable<string> entityIds, IEnumerable<string> foodNativeIds)
        {
            SourceCityId = sourceCityId;
            DestinationCityId = destinationCityId;
            EntityIds = entityIds == null ? new string[0] : entityIds.Where(x => x != null).ToArray();
            FoodNativeIds = foodNativeIds == null ? new string[0] : foodNativeIds.Where(x => x != null).ToArray();
        }
    }

    // Pure unified conflict predicate shared across runtime tick and bootstrap restore paths
    // (addresses Batch 1B P2-2 duplication risk without modifying legacy runtime state).
    public static class SupplyTransferConflictPredicate
    {
        public static bool ConflictsWithTransfer(SupplyTransferLockKey lockKey, TransportConflictProbe probe, string exceptTransferId = null)
        {
            if (lockKey == null || probe == null || !lockKey.IsActive) return false;
            if (exceptTransferId != null && lockKey.TransferId == exceptTransferId) return false;

            if (probe.SourceCityId != null && lockKey.CityId == probe.SourceCityId) return true;
            if (probe.DestinationCityId != null && lockKey.CityId == probe.DestinationCityId) return true;

            foreach (string entityId in probe.EntityIds)
            {
                if (entityId == lockKey.RecipientEntityId || (lockKey.SourceEntityId != null && entityId == lockKey.SourceEntityId))
                    return true;
            }
            foreach (string foodId in probe.FoodNativeIds)
            {
                if (foodId == lockKey.FoodNativeId || foodId == lockKey.RecipientNativeId || foodId == lockKey.SourceNativeId)
                    return true;
            }
            return false;
        }

        public static bool AnyConflict(IEnumerable<SupplyTransferLockKey> locks, TransportConflictProbe probe, string exceptTransferId = null)
        {
            if (locks == null || probe == null) return false;
            foreach (var item in locks)
                if (ConflictsWithTransfer(item, probe, exceptTransferId)) return true;
            return false;
        }
    }
}
