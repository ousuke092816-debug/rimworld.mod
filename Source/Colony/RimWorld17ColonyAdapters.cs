using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.Colony
{
    public static class RimWorld17RescueCaravanMapper
    {
        public static bool TryCapture(Caravan caravan, int availablePassengerSlots, int activeLockConflictCount, int observedTick, out RescueCaravanCandidate candidate)
        {
            candidate=null;
            try {
                if (caravan == null || caravan.Destroyed || caravan.Faction == null || Faction.OfPlayer == null || caravan.pather == null || caravan.Tile.tileId < 0 || caravan.Tile != new PlanetTile(caravan.Tile.tileId,0)) return false;
                RawCaravanObservation raw = new RawCaravanObservation();
                raw.Pawns = new List<RawCaravanPawnObservation>();
                foreach (Pawn pawn in caravan.PawnsListForReading) {
                    if (pawn == null || pawn.Destroyed || pawn.RaceProps == null) return false;
                    raw.Pawns.Add(new RawCaravanPawnObservation { Dead = pawn.Dead, Downed = pawn.Downed, Humanlike = pawn.RaceProps.Humanlike });
                }
                raw.CaravanId = caravan.GetUniqueLoadID(); raw.FactionId = caravan.Faction.GetUniqueLoadID();
                raw.IsPlayerOwned = caravan.Faction == Faction.OfPlayer; raw.TileId = caravan.Tile.tileId; raw.Moving = caravan.pather.MovingNow;
                raw.Capacity = caravan.MassCapacity; raw.Usage = caravan.MassUsage; raw.PassengerSlots = availablePassengerSlots;
                raw.LockConflictCount = activeLockConflictCount; raw.ObservedTick = observedTick;
                MappedCaravanObservation mapped = RimWorldAdapterContracts.MapCaravan(raw);
                candidate = new RescueCaravanCandidate(mapped.CaravanId, mapped.FactionId, mapped.IsPlayerOwned, mapped.TileId, mapped.IsStopped, mapped.EscortCount, mapped.PassengerSlots, mapped.SpareCapacity, mapped.LockConflictCount, mapped.ObservedTick);
                return true;
            } catch { return false; }
        }
    }

    public static class RimWorld17SupplyLockAdapter
    {
        public static bool HasAnyActiveRescueOrSupplyConflict(DelegatedRescueHandoverEngine rescue, DelegatedSupplyAndLifeCoordinator coordinator, ISupplyDeliveryLedgerPort ledger, TransportConflictProbe probe, string exceptTransferId = null)
        { return HasAnyActiveRescueOrSupplyConflict(rescue, coordinator, ledger, probe, new SupplyTransferLockKey[0], exceptTransferId); }

        public static bool HasAnyActiveRescueOrSupplyConflict(DelegatedRescueHandoverEngine rescue, DelegatedSupplyAndLifeCoordinator coordinator, ISupplyDeliveryLedgerPort ledger, TransportConflictProbe probe, IEnumerable<SupplyTransferLockKey> externalLocks, string exceptTransferId = null)
        {
            try {
                if (rescue == null || coordinator == null || ledger == null || probe == null || rescue.IsFaulted || coordinator.DeliveryJournal.IsFaulted || coordinator.LifeEngine.IsFaulted) return true;
                if (rescue.ScopeId != coordinator.LifeEngine.ScopeId || rescue.SiteId != coordinator.LifeEngine.SiteId || ledger.ScopeId != rescue.ScopeId) return true;
                if (RimWorldAdapterContracts.AnyTransportConflict(coordinator.BuildDeliveryLockKeys(ledger), rescue.QueryActiveLockKeys(), externalLocks, probe, exceptTransferId, SupplyTransferConflictPredicate.ConflictsWithTransfer)) return true;
                foreach (string entity in probe.EntityIds) if (!coordinator.EvaluateReleaseGate(entity,null).CanRelease) return true;
                foreach (string native in probe.FoodNativeIds) if (!coordinator.EvaluateReleaseGate(null,native).CanRelease) return true;
                return false;
            } catch { return true; }
        }
    }

    public static class RimWorld17SpentWitnessBridge
    {
        public static IList<string> CaptureLoadIds(ThingOwner<Thing> holder)
        {
            if (holder == null) throw new ArgumentNullException("holder");
            List<string> ids=new List<string>(); HashSet<string> seen=new HashSet<string>(StringComparer.Ordinal);
            foreach (Thing thing in holder) {
                if (thing == null || thing.Destroyed || thing.holdingOwner != holder) throw new InvalidOperationException("Invalid witness holder contents.");
                string id=thing.GetUniqueLoadID();
                if (String.IsNullOrWhiteSpace(id) || !seen.Add(id)) throw new InvalidOperationException("Invalid witness identity.");
                ids.Add(id);
            }
            return ids.AsReadOnly();
        }

        public static DestroyObservationOutcome DestroyAndObserve(Thing thing, ThingOwner<Thing> holder)
        {
            if (thing == null || holder == null) return DestroyObservationOutcome.MissingAfterCallbackException;
            bool callbackFailed=false;
            try {
                if (thing.Destroyed || thing.holdingOwner != holder || !holder.Contains(thing)) return DestroyObservationOutcome.MovedToOtherHolderAnomaly;
                thing.Destroy();
            } catch { callbackFailed=true; }
            try {
                return RimWorldAdapterContracts.ClassifyDestroy(callbackFailed, thing.holdingOwner != null && thing.holdingOwner != holder, holder.Contains(thing), thing.holdingOwner == holder, thing.Destroyed, thing.ParentHolder != null);
            } catch { return DestroyObservationOutcome.MissingAfterCallbackException; }
        }
    }
}
