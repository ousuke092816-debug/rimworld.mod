using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.Colony
{
    // One game-thread journal per Core instance. Nothing here is serialized.
    internal sealed class DepartureRecovery : IThingHolder
    {
        private static readonly ConditionalWeakTable<CoreWorldComponent,List<DepartureRecovery>> pending =
            new ConditionalWeakTable<CoreWorldComponent,List<DepartureRecovery>>();

        private sealed class Original
        {
            internal readonly Thing Item;
            internal readonly ThingDef Def;
            internal readonly int Number;
            internal readonly string Id;
            internal readonly IntVec3 Cell;
            internal int Count;

            internal Original(Thing item, IntVec3 cell, int count)
            {
                Item = item; Cell = cell; Count = count;
                Def = item.def; Number = item.thingIDNumber; Id = item.GetUniqueLoadID();
            }

            internal bool Intact()
            {
                return !Item.Destroyed && Item.def == Def && Item.thingIDNumber == Number &&
                    !string.IsNullOrEmpty(Id) && Item.GetUniqueLoadID() == Id && Item.stackCount == Count && Count > 0;
            }
        }

        private readonly CoreWorldComponent core;
        private readonly Map origin;
        private readonly int mapId;
        private readonly string target;
        private readonly int targetMap;
        private readonly List<Original> people = new List<Original>();
        private readonly List<Original> loads = new List<Original>();
        private readonly List<Original> remainders = new List<Original>();
        private readonly List<DepartureRecovery> journal;
        private readonly ThingOwner<Thing> held;
        public IThingHolder ParentHolder { get { return core; } }
        public ThingOwner GetDirectlyHeldThings() { return held; }
        public void GetChildHolders(List<IThingHolder> children)
        { ThingOwnerUtility.AppendThingHoldersFromThings(children,held); }
        private Caravan caravan;
        private Thing unrecorded;
        private bool busy = true;

        internal static bool Pending(CoreWorldComponent world)
        {
            List<DepartureRecovery> list;
            return pending.TryGetValue(world,out list) && list.Count != 0;
        }

        internal static bool Blocks(CoreWorldComponent world, int map, string city)
        {
            List<DepartureRecovery> list;
            if (pending.TryGetValue(world,out list))
                foreach (var entry in list)
                    if ((map >= 0 && (map == entry.mapId || map == entry.targetMap)) ||
                        (city != null && city == entry.target)) return true;
            return false;
        }

        internal DepartureRecovery(CoreWorldComponent world, Map map, Pawn[] party, CargoSelection[] cargo, BaseRecord destination)
        {
            core = world; origin = map; mapId = map.uniqueID;
            held = new ThingOwner<Thing>(this);
            target = destination == null ? null : destination.cityId;
            targetMap = destination == null ? -1 : destination.mapId;
            if (Blocks(core,mapId,null) || Blocks(core,targetMap,target))
                throw new InvalidOperationException("Resolve the original departure first");
            foreach (Pawn p in party)
            {
                if (!HomePawn(p)) throw new InvalidOperationException("Traveller is not exclusively on the departure map");
                people.Add(new Original(p,p.Position,1));
            }
            foreach (var selection in cargo)
                loads.Add(new Original(selection.Source,selection.Source.Position,selection.Source.stackCount));
            journal = pending.GetOrCreateValue(world);
            journal.Add(this);
        }

        internal Thing Split(int index, int count)
        {
            Original source = loads[index];
            if (!source.Intact() || !OnGround(source.Item)) throw new InvalidOperationException("Cargo changed before split");
            unrecorded = source.Item.SplitOff(count);
            if (count != source.Count)
            {
                if (ReferenceEquals(unrecorded,source.Item)) throw new InvalidOperationException("Split returned the source");
                source.Count -= count;
                remainders.Add(source);
                loads[index] = new Original(unrecorded,source.Cell,count);
            }
            else if (!ReferenceEquals(unrecorded,source.Item)) throw new InvalidOperationException("Whole stack changed identity");
            unrecorded = null;
            if (!loads[index].Intact() || !source.Intact()) throw new InvalidOperationException("Split count or identity changed");
            return loads[index].Item;
        }

        internal void Succeeded(Caravan made)
        {
            if (!SameHome() || !Find.WorldObjects.Caravans.Contains(made) || made.Destroyed ||
                made.PawnsListForReading.Count != people.Count)
                throw new InvalidOperationException("Departure carrier changed");
            var ids = new HashSet<int>();
            foreach (var o in people.Concat(loads).Concat(remainders))
                if (!o.Intact() || !ids.Add(o.Number)) throw new InvalidOperationException("Departure identity changed");
            foreach (Original person in people)
            {
                Pawn p = (Pawn)person.Item;
                if (p.Spawned || p.holdingOwner != made.GetDirectlyHeldThings() || !Find.WorldPawns.Contains(p))
                    throw new InvalidOperationException("Traveller has no exclusive caravan");
            }
            foreach (Original load in loads)
            {
                int count = 0;
                foreach (Pawn p in made.PawnsListForReading)
                    foreach (Thing item in p.inventory.innerContainer)
                        if (item.thingIDNumber == load.Number)
                        {
                            if (!ReferenceEquals(item,load.Item) || item.Spawned || item.holdingOwner != p.inventory.innerContainer)
                                throw new InvalidOperationException("Departure cargo owner mismatch");
                            count++;
                        }
                if (count != 1) throw new InvalidOperationException("Departure cargo is not unique");
            }
            foreach (Original o in remainders)
                if (!OnGround(o.Item)) throw new InvalidOperationException("Split remainder moved");
            journal.Remove(this);
        }

        internal void Failed(Caravan made)
        {
            caravan = made;
            busy = false;
            Retry();
        }

        internal static void RetryAll(CoreWorldComponent world)
        {
            if (Find.World == null || Find.World.GetComponent<CoreWorldComponent>() != world || !world.IsReady)
                throw new InvalidOperationException("Cannot recover another world");
            world.Ledger.AssertWriteAccess(ColonyService.Actor);
            List<DepartureRecovery> list;
            if (!pending.TryGetValue(world,out list)) return;
            foreach (var entry in list.ToArray()) entry.Retry();
            if (list.Count != 0) throw new InvalidOperationException("Some original travellers or cargo still need recovery");
        }

        private bool SameHome()
        {
            return Find.World != null && Find.World.GetComponent<CoreWorldComponent>() == core &&
                origin.uniqueID == mapId && ColonyService.IsRegisteredHome(origin);
        }

        private bool OnGround(Thing item)
        {
            return item.Spawned && item.Map == origin && item.holdingOwner == origin.spawnedThings &&
                origin.spawnedThings.Contains(item) && origin.listerThings.AllThings.Contains(item);
        }

        // A world-pawn index is not another container. Check it separately from ownership.
        private int Locations(Original original)
        {
            var owners = new HashSet<ThingOwner>();
            foreach (var entry in journal) owners.Add(entry.held);
            var pawns = new HashSet<Pawn>();
            foreach (Original person in people) pawns.Add((Pawn)person.Item);
            foreach (Map map in Find.Maps)
            {
                if (map == null) continue;
                owners.Add(map.spawnedThings);
                if (original.Item is Pawn && !original.Item.Spawned &&
                    map.mapPawns.AllPawnsSpawned.Contains((Pawn)original.Item)) return -1;
                foreach (Pawn p in map.mapPawns.AllPawns) pawns.Add(p);
            }
            foreach (var c in Find.WorldObjects.Caravans)
            {
                owners.Add(c.GetDirectlyHeldThings());
                foreach (Pawn p in c.PawnsListForReading)
                {
                    if (ReferenceEquals(p,original.Item) && p.holdingOwner != c.GetDirectlyHeldThings()) return -1;
                    pawns.Add(p);
                }
            }
            foreach (Pawn p in Find.WorldPawns.AllPawnsAliveOrDead) pawns.Add(p);
            owners.Add(core.GetDirectlyHeldThings());
            foreach (Thing thing in core.GetDirectlyHeldThings()) if (thing is Pawn) pawns.Add((Pawn)thing);
            foreach (Pawn p in pawns)
            {
                if (p == null) continue;
                if (p.thingIDNumber == original.Number && !ReferenceEquals(p,original.Item)) return -1;
                if (p.inventory != null) owners.Add(p.inventory.innerContainer);
            }
            int found = 0;
            foreach (ThingOwner owner in owners)
                foreach (Thing other in owner)
                {
                    if (ReferenceEquals(other,original.Item)) found++;
                    else if (other.thingIDNumber == original.Number || other.GetUniqueLoadID() == original.Id) return -1;
                }
            return found;
        }

        private bool Free(Original o)
        {
            return o.Intact() && !o.Item.Spawned && o.Item.holdingOwner == null && Locations(o) == 0;
        }

        private bool HomePawn(Pawn p)
        {
            return !p.Dead && OnGround(p) && origin.mapPawns.AllPawnsSpawned.Contains(p) && !Find.WorldPawns.Contains(p);
        }

        private bool HomeLoad(Original o)
        {
            if (!o.Intact() || Locations(o) != 1) return false;
            if (OnGround(o.Item)) return true;
            if (o.Item.Spawned) return false;
            foreach (Original person in people)
            {
                Pawn p = (Pawn)person.Item;
                if (p.inventory != null && o.Item.holdingOwner == p.inventory.innerContainer &&
                    p.inventory.innerContainer.Contains(o.Item) && HomePawn(p)) return true;
            }
            return false;
        }

        private bool ClearCell(Original o, out IntVec3 cell)
        {
            foreach (var candidate in GenRadial.RadialCellsAround(o.Cell,12f,true))
            {
                bool clear = true;
                foreach (var x in GenAdj.OccupiedRect(candidate,o.Item.Rotation,o.Def.size).Cells)
                    if (!x.InBounds(origin) || !x.Standable(origin) || x.GetThingList(origin).Count != 0)
                    { clear = false; break; }
                if (clear) { cell = candidate; return true; }
            }
            cell = IntVec3.Invalid;
            return false;
        }

        private void ReturnCaravan()
        {
            if (caravan == null || caravan.Destroyed || !Find.WorldObjects.Caravans.Contains(caravan) ||
                caravan.Tile != origin.Tile || caravan.Faction != Faction.OfPlayer || caravan.PawnsListForReading.Count == 0) return;
            foreach (Pawn p in caravan.PawnsListForReading)
            {
                Original person = people.Find(delegate(Original x) { return ReferenceEquals(x.Item,p); });
                if (person == null || !person.Intact() || p.Spawned || p.holdingOwner != caravan.GetDirectlyHeldThings() ||
                    Locations(person) != 1 || !Find.WorldPawns.Contains(p)) return;
            }
            CaravanEnterMapUtility.Enter(caravan,origin,CaravanEnterMode.Edge,CaravanDropInventoryMode.DoNotDrop,false,null);
        }

        private void RestorePawn(Original o)
        {
            Pawn p = (Pawn)o.Item;
            IntVec3 cell;
            if (!o.Intact() || p.Spawned || p.Dead || !ClearCell(o,out cell)) return;
            if (p.holdingOwner == held)
            {
                if (Find.WorldPawns.Contains(p) || Locations(o) != 1 || !held.Remove(p)) return;
            }
            if (!Free(o)) return;
            // Only an original that left this home and is in no map, caravan or other holder.
            if (Find.WorldPawns.Contains(p)) Find.WorldPawns.RemovePawn(p);
            if (!Find.WorldPawns.Contains(p) && Free(o)) GenSpawn.Spawn(p,cell,origin,p.Rotation);
        }

        private void HoldFree(Original o)
        {
            if (Free(o) && (!(o.Item is Pawn) || !Find.WorldPawns.Contains((Pawn)o.Item)))
                held.TryAdd(o.Item,false);
        }

        private void RestoreLoad(Original o)
        {
            if (!o.Intact() || o.Item.Spawned) return;
            Thing item = o.Item;
            IntVec3 cell;
            if (!ClearCell(o,out cell)) return;
            if (Free(o)) GenPlace.TryPlaceThing(item,cell,origin,ThingPlaceMode.Direct);
            else if (HomeLoad(o) || (item.holdingOwner == held && Locations(o) == 1))
            {
                Thing result;
                item.holdingOwner.TryDrop(item,cell,origin,ThingPlaceMode.Direct,out result);
            }
        }

        private void Shelter(Original o)
        {
            // Re-read after a false return or a throw, including a throw after native success.
            foreach (Original person in people)
            {
                if (o.Item.holdingOwner != held && !Free(o)) return;
                Pawn p = (Pawn)person.Item;
                if (person.Intact() && HomePawn(p) && p.inventory != null && MassUtility.CanEverCarryAnything(p))
                {
                    if (o.Item.holdingOwner == held)
                    {
                        if (!o.Intact() || Locations(o) != 1) return;
                        held.TryTransferToContainer(o.Item,p.inventory.innerContainer,false);
                    }
                    else p.inventory.innerContainer.TryAdd(o.Item,false);
                }
            }
        }

        private bool Verified()
        {
            if (!SameHome() || unrecorded != null || held.Count != 0) return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var numbers = new HashSet<int>();
            foreach (var o in people.Concat(loads).Concat(remainders))
                if (!ids.Add(o.Id) || !numbers.Add(o.Number) || !o.Intact() || Locations(o) != 1) return false;
            foreach (var person in people) if (!HomePawn((Pawn)person.Item)) return false;
            foreach (var o in loads) if (!HomeLoad(o)) return false;
            foreach (var o in remainders) if (!OnGround(o.Item)) return false;
            return true;
        }

        private static void Attempt(Action action)
        {
            try { action(); }
            catch (Exception e) { Log.Warning("[Inheritance-Colony] Original recovery pending: " + e.Message); }
        }

        private void Retry()
        {
            if (busy) return;
            busy = true;
            try
            {
                if (!SameHome()) return;
                Attempt(ReturnCaravan);
                foreach (Original o in people)
                {
                    Attempt(delegate { RestorePawn(o); });
                    Attempt(delegate { HoldFree(o); });
                }
                foreach (Original o in loads)
                {
                    Attempt(delegate { RestoreLoad(o); });
                    Attempt(delegate { Shelter(o); });
                    Attempt(delegate { HoldFree(o); });
                }
                if (Verified()) journal.Remove(this);
            }
            catch (Exception e) { Log.Warning("[Inheritance-Colony] Original verification pending: " + e.Message); }
            finally { busy = false; }
        }
    }
}
