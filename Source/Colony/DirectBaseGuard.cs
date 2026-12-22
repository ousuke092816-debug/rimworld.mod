using System;
using System.Globalization;
using System.Linq;
using Inheritance.Core;
using RimWorld;
using Verse;

namespace Inheritance.Colony
{
    public enum DirectBaseStatus { Available, Dormant, RecoveryRequired }

    public sealed partial class ColonyService
    {
        internal static bool IsRegisteredHome(Map map)
        {
            if (map == null || map.uniqueID < 0 || map.Parent == null || Faction.OfPlayer == null ||
                map.ParentFaction != Faction.OfPlayer || !map.IsPlayerHome || Find.Maps == null) return false;
            int matches = 0;
            foreach (Map current in Find.Maps)
                if (current != null && current.uniqueID == map.uniqueID)
                {
                    if (!ReferenceEquals(current,map)) return false;
                    matches++;
                }
            return matches == 1;
        }

        internal static Map HomeById(int id)
        {
            if (Find.Maps != null)
                foreach (Map current in Find.Maps)
                    if (current != null && current.uniqueID == id && IsRegisteredHome(current)) return current;
            return null;
        }

        private bool AvailableBase(BaseRecord b)
        {
            return (b.mode == BaseMode.Delegated || HomeById(b.mapId) != null) &&
                !DepartureRecovery.Blocks(core,b.mapId,b.cityId);
        }

        private bool RouteAvailable(string source, string destination)
        {
            return AvailableBase(RequireBase(source)) && AvailableBase(RequireBase(destination));
        }

        private void RequireRoute(string source, string destination)
        {
            if (!RouteAvailable(source,destination)) throw new InvalidOperationException("Original endpoints require recovery");
        }

        public DirectBaseStatus DirectStatus(string cityId)
        {
            BaseRecord b = RequireBase(cityId);
            if (b.mode != BaseMode.Direct) throw new InvalidOperationException("Expected a direct base");
            if (DepartureRecovery.Blocks(core,b.mapId,cityId)) return DirectBaseStatus.RecoveryRequired;
            if (HomeById(b.mapId) != null) return DirectBaseStatus.Available;

            // No inference from tile, name or the current map. Keep even historical links pinned.
            if (Find.Maps == null) throw new InvalidOperationException("Map registry unavailable");
            foreach (Map map in Find.Maps)
                if (map != null && map.uniqueID == b.mapId) return DirectBaseStatus.RecoveryRequired;
            foreach (var t in LocalTransfers())
                if (t.CityId == cityId || t.MapId == b.mapId) return DirectBaseStatus.RecoveryRequired;
            foreach (var r in LocalResidents())
                if (r.CityId == cityId || r.SourceMapId == b.mapId) return DirectBaseStatus.RecoveryRequired;
            foreach (var stock in state.stocks)
                if (stock.baseId == cityId) return DirectBaseStatus.RecoveryRequired;
            foreach (var entity in ledger.Entities)
                if (entity.CustodyId == cityId || entity.OwnerId == cityId || entity.ControllerId == cityId ||
                    entity.AffiliationId == cityId || entity.CommunityId == cityId) return DirectBaseStatus.RecoveryRequired;
            foreach (var transfer in core.ReadRationSupplyTransfers(Actor))
                if (transfer.CityId == cityId) return DirectBaseStatus.RecoveryRequired;
            foreach (var trip in state.transports)
                if (trip.sourceId == cityId || trip.destinationId == cityId) return DirectBaseStatus.RecoveryRequired;
            // Returns refer to their outward record. ValidateDelegatedReturns also proves that link.
            foreach (var trip in state.physical)
                if (trip.sourceId == cityId || trip.destinationId == cityId) return DirectBaseStatus.RecoveryRequired;
            return DirectBaseStatus.Dormant;
        }

        private void ValidateDirectBases()
        {
            foreach (BaseRecord b in state.bases)
            {
                if (b.mode != BaseMode.Direct) continue;
                var city = ledger.GetEntity(b.cityId);
                if (b.mapId < 0 || b.tile != -1 || b.key != "map/" + b.mapId.ToString(CultureInfo.InvariantCulture) ||
                    city.Id != b.cityId || city.Provider != Actor || city.Kind != "city" || city.IdentityKey != b.key ||
                    city.Name != b.name || city.ControllerId != state.communityId || city.OwnerId != state.communityId ||
                    city.CommunityId != state.communityId || Find.Maps == null)
                    throw new InvalidOperationException("Direct base identity mismatch");
                int matches = 0;
                foreach (Map map in Find.Maps)
                    if (map != null && map.uniqueID == b.mapId && (++matches > 1 || map.ParentFaction != Faction.OfPlayer))
                        throw new InvalidOperationException("Ambiguous or foreign direct map");
                if (HomeById(b.mapId) != null || DirectStatus(b.cityId) == DirectBaseStatus.Dormant) continue;

                // A missing resident endpoint cannot be certified by a different home.
                foreach (var r in LocalResidents())
                    if (r.CityId == b.cityId || r.SourceMapId == b.mapId)
                        throw new InvalidOperationException("Restore the original resident map: " + b.key);
                foreach (var t in LocalTransfers())
                    if (t.Stage != PawnCustodyStage.Committed && (t.CityId == b.cityId || t.MapId == b.mapId))
                        throw new InvalidOperationException("Restore the pending custody map: " + b.key);
                foreach (var transfer in core.ReadRationSupplyTransfers(Actor))
                    if (transfer.CityId == b.cityId && transfer.Stage == RationSupplyTransferStage.Armed)
                        throw new InvalidOperationException("Restore the active supply map: " + b.key);
            }
        }
    }
}
