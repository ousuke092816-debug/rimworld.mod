using System;
using System.Collections.Generic;
using System.Globalization;
using RimWorld;
using Verse;

namespace Inheritance.Core
{
    // Each controller owns one journal. Never look up a substitute home on resume.
    public sealed class HomeDebitLine : IExposable
    {
        internal string source, piece;
        internal int before, count, remaining;
        internal IntVec3 cell;

        public void ExposeData()
        {
            Scribe_Values.Look(ref source, "source");
            Scribe_Values.Look(ref piece, "piece");
            Scribe_Values.Look(ref before, "before", -1, true);
            Scribe_Values.Look(ref count, "count", -1, true);
            Scribe_Values.Look(ref remaining, "remaining", -1, true);
            Scribe_Values.Look(ref cell, "cell", IntVec3.Invalid, true);
        }
    }

    public sealed class HomeDeliveryPayment : IExposable, IThingHolder
    {
        public static Func<string, bool> TransportReserved { private get; set; }
        private long sequence;
        private string operation, target, item, output, phase = "Idle";
        private int homeId = -1, amount, outputRemaining;
        private List<HomeDebitLine> lines = new List<HomeDebitLine>();
        private ThingOwner<Thing> held;
        private bool running;
        private Thing detached;

        public HomeDeliveryPayment() { held = new ThingOwner<Thing>(this); }
        public IThingHolder ParentHolder { get { return null; } }
        public ThingOwner GetDirectlyHeldThings() { return held; }
        public void GetChildHolders(List<IThingHolder> children)
        { ThingOwnerUtility.AppendThingHoldersFromThings(children, held); }

        public bool Blocked { get { return running || (phase != "Idle" && phase != "Done" && phase != "Returned"); } }
        public string Status(bool ja)
        {
            if (!Blocked) return ja ? "受付前に中止しました。" : "Cancelled before acceptance.";
            return (ja ? "照合が必要です。再実行を停止中 " : "Pending reconciliation. Retry blocked ") + operation + " (" + phase + ")";
        }

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving) Check();
            Scribe_Values.Look(ref sequence, "sequence", -1L, true);
            Scribe_Values.Look(ref operation, "operation");
            Scribe_Values.Look(ref target, "target");
            Scribe_Values.Look(ref item, "item");
            Scribe_Values.Look(ref output, "output");
            Scribe_Values.Look(ref phase, "phase");
            Scribe_Values.Look(ref homeId, "homeId", -1, true);
            Scribe_Values.Look(ref amount, "amount", -1, true);
            Scribe_Values.Look(ref outputRemaining, "outputRemaining", -1, true);
            Scribe_Collections.Look(ref lines, "lines", LookMode.Deep);
            Scribe_Deep.Look(ref held, "held", this);
            if (Scribe.mode == LoadSaveMode.PostLoadInit) Check();
        }

        private void Check()
        {
            if (running || detached != null || held == null || lines == null || sequence < 0 || amount < 0)
                throw new InvalidOperationException("Unsafe payment snapshot.");
            if (phase == "Idle")
            {
                if (sequence != 0 || amount != 0 || lines.Count != 0 || held.Count != 0 || outputRemaining != 0 ||
                    homeId != -1 || !String.IsNullOrEmpty(operation) || !String.IsNullOrEmpty(target) ||
                    !String.IsNullOrEmpty(item) || !String.IsNullOrEmpty(output))
                    throw new InvalidOperationException("Invalid empty payment.");
                return;
            }
            bool food = operation != null && operation.StartsWith("food-", StringComparison.Ordinal);
            string prefix = food ? "food-" : operation != null && operation.StartsWith("gene-", StringComparison.Ordinal) ? "gene-" : "order-";
            if (operation != prefix + sequence.ToString(CultureInfo.InvariantCulture) ||
                (food ? amount < 1 || amount > 50 : item != "Silver") ||
                (prefix == "gene-" && amount != 0 && amount != 180) || (prefix == "order-" && amount < 60))
                throw new InvalidOperationException("Invalid payment identity.");
            bool accepted = phase == "Accepted" || phase == "Recording" || phase == "Done";
            if ((!accepted && phase != "Unknown" && phase != "Returning" && phase != "Returned") ||
                homeId < 0 || sequence == 0 || String.IsNullOrEmpty(operation) || String.IsNullOrEmpty(target) ||
                String.IsNullOrEmpty(item) || String.IsNullOrEmpty(output) || outputRemaining != (accepted ? 0 : food ? amount : 1))
                throw new InvalidOperationException("Invalid payment receipt.");
            long sum = 0;
            HashSet<string> sources = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> pieces = new HashSet<string>(StringComparer.Ordinal);
            int pending = 0;
            foreach (HomeDebitLine line in lines)
            {
                if (line == null || String.IsNullOrEmpty(line.source) || String.IsNullOrEmpty(line.piece) ||
                    !sources.Add(line.source) || !pieces.Add(line.piece) || !line.cell.IsValid ||
                    line.count <= 0 || line.count > line.before || (line.remaining != 0 && line.remaining != line.count) ||
                    (phase == "Unknown" && line.remaining != line.count))
                    throw new InvalidOperationException("Invalid payment line.");
                sum += line.count;
                if (line.remaining == 0) continue;
                Thing t = FindPiece(line.piece);
                if (t == null || t.Destroyed || t.Spawned || t.holdingOwner != held ||
                    t.def.defName != item || t.stackCount != line.remaining)
                    throw new InvalidOperationException("Missing original payment.");
                pending++;
            }
            if (pending != held.Count || ((!Blocked || phase == "Recording") && pending != 0) ||
                (phase == "Returning" || phase == "Returned" ? sum > amount : sum != amount))
                throw new InvalidOperationException("Payment totals disagree.");
        }

        private Thing FindPiece(string id)
        {
            foreach (Thing t in held) if (t.GetUniqueLoadID() == id) return t;
            return null;
        }

        public static bool IsHome(Map map)
        {
            return map != null && map.uniqueID >= 0 && Find.Maps != null && Find.Maps.Contains(map) &&
                map.IsPlayerHome && Faction.OfPlayer != null && map.ParentFaction == Faction.OfPlayer &&
                map.listerThings != null && map.reservationManager != null && map.physicalInteractionReservationManager != null;
        }

        private static bool Eligible(Map map, Thing t, ThingDef def)
        {
            if (!IsHome(map) || t == null || t.Destroyed || !t.Spawned || t.Map != map || t.def != def ||
                t.stackCount <= 0 || (t.Faction != null && t.Faction != Faction.OfPlayer) || t.IsForbidden(Faction.OfPlayer) ||
                map.physicalInteractionReservationManager.IsReserved(t)) return false;
            foreach (var reservation in map.reservationManager.ReservationsReadOnly)
                if (reservation.Target.Thing == t) return false;
            CoreWorldComponent core = Find.World == null ? null : Find.World.GetComponent<CoreWorldComponent>();
            string id = t.GetUniqueLoadID();
            if (HomePayment.Busy || String.IsNullOrEmpty(id) || core == null || !core.IsReady || core.RationMutation ||
                (TransportReserved != null && TransportReserved(id))) return false;
            if (core.Rations.HoldsStack(id)) return false;
            try { core.AssertNoActiveSupplyTransfer(nativeId:id, foodId:id); }
            catch (InvalidOperationException) { return false; }
            return true;
        }

        public static int Available(Map map, ThingDef def)
        {
            if (!IsHome(map) || def == null) return 0;
            long n = 0;
            foreach (Thing t in map.listerThings.ThingsOfDef(def))
                if (Eligible(map, t, def)) n += t.stackCount;
            return (int)Math.Min(n, Int32.MaxValue);
        }

        private bool Hold(Map map, ThingDef def)
        {
            int need = amount;
            var stock = new List<Thing>(map.listerThings.ThingsOfDef(def));
            var selected = new HashSet<string>(StringComparer.Ordinal);
            foreach (Thing t in stock)
            {
                if (need == 0) break;
                if (map.uniqueID != homeId) return false;
                if (!Eligible(map, t, def) || !selected.Add(t.GetUniqueLoadID())) continue;
                int take = Math.Min(need, t.stackCount);
                HomeDebitLine line = new HomeDebitLine { source = t.GetUniqueLoadID(), before = t.stackCount,
                    cell = t.Position, count = take, remaining = take };
                detached = t.SplitOff(take);
                if (detached.Spawned) detached.DeSpawn();
                line.piece = detached.GetUniqueLoadID();
                if (!held.TryAdd(detached, false))
                {
                    if (IsHome(map) && map.uniqueID == homeId && !detached.Spawned && detached.holdingOwner == null)
                    {
                        GenSpawn.Spawn(detached, line.cell, map);
                        if (detached.Spawned && detached.Map == map) detached = null;
                    }
                    return false;
                }
                detached = null;
                lines.Add(line);
                if (FindPiece(line.piece).stackCount != take ||
                    (take == line.before ? line.piece != line.source : line.piece == line.source || t.stackCount != line.before - take))
                    throw new InvalidOperationException("Split changed.");
                need -= take;
            }
            return need == 0 && IsHome(map) && map.uniqueID == homeId;
        }

        private bool Release(Map map, bool spend)
        {
            if (!spend) phase = "Returning";
            foreach (HomeDebitLine line in lines)
            {
                if (line.remaining == 0) continue;
                Thing part = FindPiece(line.piece);
                if (part == null || part.stackCount != line.remaining || part.def.defName != item ||
                    (!spend && (!IsHome(map) || map.uniqueID != homeId || !line.cell.InBounds(map)))) return false;
                if (!held.Remove(part)) return false;
                detached = part;
                try
                {
                    if (spend) part.Destroy(DestroyMode.Vanish);
                    else GenSpawn.Spawn(part, line.cell, map);
                }
                finally
                {
                    if (spend ? part.Destroyed : part.Spawned && part.Map == map)
                    {
                        line.remaining = 0;
                        detached = null;
                    }
                    else if (!part.Destroyed && !part.Spawned && held.TryAdd(part, false)) detached = null;
                }
                if (line.remaining != 0) return false;
            }
            if (!spend && detached == null) phase = "Returned";
            return detached == null;
        }

        public bool Execute(Map map, ThingDef def, int price, string kind, string destination,
            string delivery, Func<bool> submit, Action record)
        {
            if ((kind != "food" && kind != "gene" && kind != "order") ||
                (kind == "food" && (price < 1 || price > 50)) || (kind == "gene" && price != 0 && price != 180) ||
                (kind == "order" && price < 60) || (kind != "food" && def != ThingDefOf.Silver) ||
                Blocked || Scribe.mode != LoadSaveMode.Inactive || sequence == Int64.MaxValue ||
                !IsHome(map) || def == null || price < 0 || String.IsNullOrEmpty(kind) ||
                String.IsNullOrEmpty(destination) || String.IsNullOrEmpty(delivery) || submit == null || record == null)
                return false;
            running = true;
            try
            {
                if (Available(map, def) < price) return false;
                operation = kind + "-" + (++sequence).ToString(CultureInfo.InvariantCulture);
                target = destination;
                output = delivery;
                outputRemaining = kind == "food" ? price : 1;
                homeId = map.uniqueID;
                item = def.defName;
                amount = price;
                lines.Clear();
                phase = "Holding";
                if (!Hold(map, def)) return false;
                phase = "Unknown";
                if (!submit()) { phase = "Holding"; return false; }
                outputRemaining = 0;
                phase = "Accepted";
                if (!Release(map, true)) return false;
                phase = "Recording";
                record();
                phase = "Done";
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[Inheritance] " + operation + " " + phase + " " + ex.GetType().Name);
                return false;
            }
            finally
            {
                try { if (phase == "Holding") Release(map, false); }
                catch (Exception ex) { Log.Warning("[Inheritance] " + operation + " return " + ex.GetType().Name); }
                finally { running = false; }
            }
        }

        public bool Ship(Map map, int price, string kind, string destination, Thing cargo, Action record)
        {
            if (Blocked || !IsHome(map) || cargo == null || cargo.Destroyed || cargo.Spawned ||
                cargo.holdingOwner != null || cargo.stackCount != 1) return false;
            IntVec3 spot = DropCellFinder.TradeDropSpot(map);
            if (!spot.IsValid || !spot.InBounds(map)) return false;
            var shipment = new List<Thing> { cargo };
            return Execute(map, ThingDefOf.Silver, price, kind, destination, cargo.GetUniqueLoadID(),
                delegate
                {
                    if (!IsHome(map) || map.uniqueID != homeId || cargo.Destroyed || cargo.Spawned ||
                        cargo.holdingOwner != null || !spot.InBounds(map)) return false;
                    DropPodUtility.DropThingsNear(spot, map, shipment, 110, false, false, true, false);
                    if (cargo.Destroyed || (!cargo.Spawned && cargo.holdingOwner == null) || cargo.MapHeld != map)
                        throw new InvalidOperationException("No delivery witness.");
                    return true;
                }, record);
        }
    }
}
