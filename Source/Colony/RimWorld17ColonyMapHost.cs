using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Inheritance.Colony
{
    // Capture is observational. The caller must supply the current external transit
    // claims for this map; failure or incomplete input must not be treated as zero.
    public sealed class RimWorld17ColonyMapHost : MapComponent
    {
        public RimWorld17ColonyMapHost(Map map) : base(map) { }

        private static bool ExcludedPack(ModContentPack pack)
        {
            if (pack == null || String.IsNullOrEmpty(pack.PackageId)) return false;
            return String.Equals(pack.PackageId, "ludeon.rimworld.anomaly", StringComparison.OrdinalIgnoreCase);
        }

        public DirectMapInventoryBridgeContract Capture(Func<Thing, int> transitCount)
        {
            if (transitCount == null) throw new ArgumentNullException("transitCount");
            if (map == null || map.listerThings == null || map.reservationManager == null || map.physicalInteractionReservationManager == null || Faction.OfPlayer == null || Find.ResearchManager == null)
                throw new InvalidOperationException("Map or global research is unavailable.");
            List<DirectMapStock> stock = new List<DirectMapStock>();
            Dictionary<Thing, int> reservedByThing = new Dictionary<Thing, int>();
            foreach (var reservation in map.reservationManager.ReservationsReadOnly) {
                Thing target = reservation.Target.Thing;
                if (target == null || target.stackCount <= 0) continue;
                int reserved;
                reservedByThing.TryGetValue(target, out reserved);
                int count = reservation.StackCount;
                if (count <= 0 || count == Verse.AI.ReservationManager.StackCount_All || count >= target.stackCount - reserved) reserved = target.stackCount;
                else reserved += count;
                reservedByThing[target] = reserved;
            }
            foreach (Thing thing in map.listerThings.AllThings) {
                if (thing == null || thing.Destroyed || !thing.Spawned || thing.Map != map || thing.def == null || thing.def.category != ThingCategory.Item || ExcludedPack(thing.def.modContentPack) || thing.stackCount <= 0) continue;
                int transit = transitCount(thing);
                if (transit < 0 || transit > thing.stackCount) throw new InvalidOperationException("Invalid transit claim.");
                int reserved = 0;
                if (map.physicalInteractionReservationManager.IsReserved(thing)) reserved = thing.stackCount;
                else reservedByThing.TryGetValue(thing, out reserved);
                bool forbidden = thing.IsForbidden(Faction.OfPlayer);
                bool inStockpile = thing.Position.GetSlotGroup(map) != null;
                stock.Add(new DirectMapStock(thing.GetUniqueLoadID(), thing.def.defName, thing.stackCount, reserved, transit, forbidden, true, inStockpile));
            }
            List<DirectMapResearch> research = new List<DirectMapResearch>();
            foreach (ResearchProjectDef project in DefDatabase<ResearchProjectDef>.AllDefsListForReading) {
                if (project == null) throw new InvalidOperationException("Null research definition.");
                if (ExcludedPack(project.modContentPack)) continue;
                research.Add(new DirectMapResearch(project.defName, Find.ResearchManager.GetProgress(project), project.IsFinished));
            }
            return new DirectMapInventoryBridgeContract(map.uniqueID.ToString(System.Globalization.CultureInfo.InvariantCulture), stock, research);
        }
    }
}

