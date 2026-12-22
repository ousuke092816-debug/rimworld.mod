using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Inheritance.Core
{
    // Synchronous game-thread transaction. Never retain a list index across SplitOff.
    public sealed class HomePayment
    {
        private readonly Map origin;
        public readonly int HomeId;
        private static HomePayment displayed;
        private static bool busy;
        private static CoreWorldComponent stopped;
        private static List<Line> interrupted;
        private static Func<string, bool> transportLock;

        public static bool Busy { get { return busy; } }

        public static void RegisterTransportLock(Func<string, bool> probe)
        {
            if (probe == null || transportLock != null) throw new InvalidOperationException("Invalid transport probe.");
            transportLock = probe;
        }

        private HomePayment(Map map)
        {
            origin = map;
            HomeId = map == null ? -1 : map.uniqueID;
        }

        public static HomePayment Capture()
        {
            Map current = Find.CurrentMap;
            if (current != null && current.IsPlayerHome) return new HomePayment(current);
            if (Find.Maps != null)
                foreach (Map map in Find.Maps)
                    if (map != null && map.IsPlayerHome) return new HomePayment(map);
            return new HomePayment(null);
        }

        public static HomePayment Current
        {
            get { return displayed == null ? Capture() : displayed; }
        }

        // Each open window keeps its own quote across redraws. Restore nested windows on exit.
        private sealed class Binding : IDisposable
        {
            private readonly HomePayment prior;
            internal Binding(HomePayment quote) { prior = displayed; displayed = quote; }
            public void Dispose() { displayed = prior; }
        }

        public IDisposable Bind() { return new Binding(this); }

        public static Map Resolve(int id)
        {
            if (id < 0 || Find.Maps == null || Faction.OfPlayer == null) return null;
            Map result = null;
            foreach (Map map in Find.Maps)
            {
                if (map == null || map.uniqueID != id) continue;
                if (result != null || !map.IsPlayerHome || map.ParentFaction != Faction.OfPlayer) return null;
                result = map;
            }
            return result;
        }

        public Map Home { get { return Resolve(HomeId) == origin ? origin : null; } }

        public static HomePayment On(Map map)
        {
            if (displayed != null && displayed.origin != map) return new HomePayment(null);
            return displayed == null ? new HomePayment(map) : displayed;
        }

        private static CoreWorldComponent Core
        {
            get { return Find.World == null ? null : Find.World.GetComponent<CoreWorldComponent>(); }
        }

        private bool Unlocked(Thing t)
        {
            CoreWorldComponent core = Core;
            if (core == null || core == stopped || !core.IsReady || core.RationMutation ||
                core.SupplyTransfers == null || core.Rations == null ||
                origin.reservationManager == null || origin.physicalInteractionReservationManager == null) return false;
            string id = t.GetUniqueLoadID();
            if (String.IsNullOrEmpty(id) || core.SupplyTransfers.HasActiveForFood(id) ||
                core.SupplyTransfers.HasActiveForNative(id) || core.Rations.HoldsStack(id) ||
                (transportLock != null && transportLock(id))) return false;
            if (origin.physicalInteractionReservationManager.IsReserved(t)) return false;
            foreach (var reservation in origin.reservationManager.ReservationsReadOnly)
                if (reservation.Target.Thing == t) return false;
            return true;
        }

        private bool Allowed(Thing t, ThingDef def)
        {
            return def != null && def.category == ThingCategory.Item && t != null && !t.Destroyed &&
                t.Spawned && t.Map == origin && t.def == def && t.stackCount > 0 &&
                (t.Faction == null || t.Faction == Faction.OfPlayer) && !t.IsForbidden(Faction.OfPlayer) && Unlocked(t);
        }

        private static Predicate<Thing> Exact(ThingDef def)
        {
            return delegate(Thing t) { return def != null && t.def == def; };
        }

        public int Count(ThingDef def) { return CountMatching(Exact(def)); }

        public int CountMatching(Predicate<Thing> match)
        {
            if (Home == null || origin.listerThings == null || match == null || busy) return 0;
            try { return CountAvailable(match); }
            catch (Exception error)
            {
                Log.Error("Home inventory unavailable: " + error);
                return 0;
            }
        }

        private int CountAvailable(Predicate<Thing> match)
        {
            long count = 0;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Thing t in origin.listerThings.AllThings)
                if (t != null && match(t) && Allowed(t, t.def) && seen.Add(t.GetUniqueLoadID()))
                    count += t.stackCount;
            return Home == null ? 0 : (int)Math.Min(Int32.MaxValue, count);
        }

        private sealed class Line
        {
            internal Thing Source, Piece;
            internal ThingDef Def;
            internal string Id;
            internal IntVec3 Cell;
            internal int Before, Take;
            internal Predicate<Thing> Match;
        }

        private int Select(List<Line> plan, HashSet<string> seen, Predicate<Thing> match, int left)
        {
            if (Home == null || origin.listerThings == null || match == null) return left;
            foreach (Thing t in origin.listerThings.AllThings)
            {
                if (t == null || !match(t) || !Allowed(t, t.def) || !seen.Add(t.GetUniqueLoadID())) continue;
                int n = Math.Min(left, t.stackCount);
                plan.Add(new Line { Source = t, Def = t.def, Before = t.stackCount, Take = n,
                    Id = t.GetUniqueLoadID(), Cell = t.Position, Match = match });
                left -= n;
                if (left == 0) break;
            }
            return left;
        }

        private bool Ready(Line line, int expected)
        {
            Thing t = line.Source;
            return Home != null && t.stackCount == expected && t.Position == line.Cell &&
                t.GetUniqueLoadID() == line.Id && line.Match(t) && Allowed(t, line.Def);
        }

        private bool Held(Line line)
        {
            Thing part = line.Piece;
            if (Home == null || part == null || part.Destroyed || part.Spawned || part.holdingOwner != null ||
                part.stackCount != line.Take || part.def != line.Def ||
                (part.Faction != null && part.Faction != Faction.OfPlayer) || !Unlocked(part)) return false;
            if (line.Take == line.Before) return part == line.Source && part.GetUniqueLoadID() == line.Id;
            return part != line.Source && Ready(line, line.Before - line.Take);
        }

        private bool Hold(Line line)
        {
            Thing t = line.Source;
            if (!Ready(line, line.Before)) return false;
            if (line.Take == line.Before)
            {
                line.Piece = t;
                t.DeSpawn();
            }
            else line.Piece = t.SplitOff(line.Take);
            return Held(line);
        }

        private bool Restore(Line line)
        {
            Thing part = line.Piece;
            Thing source = line.Source;
            if (part == null) return source.stackCount == line.Before && !source.Destroyed;
            if (part.Destroyed || part.holdingOwner != null) return false;
            if (part.Spawned) return part == source && part.Map == origin && part.stackCount == line.Before;
            if (part != source && !source.Destroyed && source.Spawned && source.Map == origin &&
                source.def == part.def && (long)source.stackCount + part.stackCount == line.Before &&
                source.TryAbsorbStack(part, false)) return source.stackCount == line.Before;
            if (part.Destroyed || part.stackCount <= 0) return false;
            if (origin.uniqueID != HomeId || Find.Maps == null || !Find.Maps.Contains(origin)) return false;
            return GenSpawn.Spawn(part, line.Cell, origin) == part && part.Spawned && part.Map == origin &&
                (part == source ? part.stackCount == line.Before : (long)source.stackCount + part.stackCount == line.Before);
        }

        public bool Pay(ThingDef def, int amount) { return PayMatching(Exact(def), amount); }
        public bool PayMatching(Predicate<Thing> match, int amount)
        {
            return Execute(match, amount, null, 0, false);
        }
        public bool PayEither(ThingDef first, ThingDef fallback, int amount)
        {
            if (first == null) return false;
            return Execute(Exact(first), amount, Exact(fallback), 0, true);
        }
        public bool PayPair(ThingDef first, int amount, ThingDef second, int extra)
        {
            if (first == null || second == null || first == second || extra <= 0) return false;
            return Execute(Exact(first), amount, Exact(second), extra, false);
        }

        private bool Execute(Predicate<Thing> first, int amount, Predicate<Thing> second, int extra, bool either)
        {
            if (busy || amount <= 0 || first == null || Home == null || Scribe.mode != LoadSaveMode.Inactive) return false;
            CoreWorldComponent core = Core;
            if (core == null || core == stopped) return false;
            List<Line> plan = new List<Line>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            int attempted = 0;
            bool committing = false;
            busy = true;
            try
            {
                int left = Select(plan, seen, first, amount);
                if (either && left > 0) left = Select(plan, seen, second, left);
                if (left != 0 || (extra > 0 && Select(plan, seen, second, extra) != 0)) return false;
                foreach (Line line in plan)
                {
                    if (!Ready(line, line.Before)) return false;
                    attempted++;
                    if (!Hold(line)) return false;
                }
                long secured = 0;
                foreach (Line line in plan)
                {
                    if (!Held(line)) return false;
                    secured += line.Piece.stackCount;
                }
                if (secured != (long)amount + extra || core != Core || Scribe.mode != LoadSaveMode.Inactive) return false;
                committing = true;
                foreach (Line line in plan)
                {
                    line.Piece.Destroy(DestroyMode.Vanish);
                    if (!line.Piece.Destroyed) throw new InvalidOperationException("Payment destruction incomplete.");
                }
                return true;
            }
            catch (Exception error)
            {
                if (committing) stopped = core;
                Log.Error("Home payment interrupted: " + error);
                return false;
            }
            finally
            {
                if (!committing)
                {
                    for (int i = attempted - 1; i >= 0; i--)
                    {
                        try { if (!Restore(plan[i])) stopped = core; }
                        catch (Exception error) { stopped = core; Log.Error("Payment restore failed: " + error); }
                    }
                }
                busy = false;
                if (stopped == core)
                {
                    // Keep native references for inspection. No automatic retry after an uncertain mutation.
                    interrupted = plan;
                    foreach (Line line in interrupted)
                        Log.Error("Home payment stopped. Reconcile map " + HomeId + ", stack " +
                            line.Id + ", before " + line.Before + ", requested " + line.Take);
                }
                else interrupted = null;
            }
        }
    }
}
