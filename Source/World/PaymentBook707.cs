using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    public sealed class Shipment707 : IExposable
    {
        public string Def, Stamp, Witness;
        public int Total, Sent, Landed, InFlight;
        public bool Direct;
        public void ExposeData()
        {
            Scribe_Values.Look(ref Def, "def");
            Scribe_Values.Look(ref Stamp, "stamp");
            Scribe_Values.Look(ref Witness, "witness");
            Scribe_Values.Look(ref Total, "total");
            Scribe_Values.Look(ref Sent, "sent");
            Scribe_Values.Look(ref Landed, "landed");
            Scribe_Values.Look(ref InFlight, "inFlight");
            Scribe_Values.Look(ref Direct, "direct");
        }
    }

    public sealed class Debit707 : IExposable
    {
        public string Source, Piece;
        public int Count;
        public IntVec3 Origin;
        public Thing Held;
        public bool Spent;
        public void ExposeData()
        {
            Scribe_Values.Look(ref Source, "source");
            Scribe_Values.Look(ref Piece, "piece");
            Scribe_Values.Look(ref Count, "count");
            Scribe_Values.Look(ref Origin, "origin");
            Scribe_Values.Look(ref Spent, "spent");
            if (Scribe.mode == LoadSaveMode.Saving && Held != null &&
                (Held.Spawned || Held.Destroyed || Held.holdingOwner != null))
                throw new InvalidOperationException("Ambiguous custody " + Piece);
            Scribe_Deep.Look(ref Held, "held");
        }
    }

    public sealed class Receipt707 : IExposable
    {
        public string Key, Terms, DebitDef, Block, Title, Body;
        public int Price, Home = -1, Notice;
        public bool Reserved, Returning, Research, Paid, History;
        public List<Shipment707> Lines = new List<Shipment707>();
        public List<Debit707> Debits = new List<Debit707>();
        public List<string> Effects = new List<string>();
        private bool busy;
        private sealed class Batch
        {
            public Shipment707 Line;
            public Thing Item;
        }

        public Receipt707() { }
        public Receipt707(string key, string terms, string debitDef, int price)
        {
            Key = key;
            Terms = terms;
            DebitDef = debitDef;
            Price = price;
        }

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving && busy)
                throw new InvalidOperationException("Settlement in progress " + Key);
            Scribe_Values.Look(ref Key, "key");
            Scribe_Values.Look(ref Terms, "terms");
            Scribe_Values.Look(ref DebitDef, "debit");
            Scribe_Values.Look(ref Block, "block");
            Scribe_Values.Look(ref Title, "title");
            Scribe_Values.Look(ref Body, "body");
            Scribe_Values.Look(ref Price, "price");
            Scribe_Values.Look(ref Home, "home", -1);
            Scribe_Values.Look(ref Notice, "notice");
            Scribe_Values.Look(ref Reserved, "reserved");
            Scribe_Values.Look(ref Returning, "returning");
            Scribe_Values.Look(ref Research, "research");
            Scribe_Values.Look(ref Paid, "paid");
            Scribe_Values.Look(ref History, "history");
            Scribe_Collections.Look(ref Lines, "lines", LookMode.Deep);
            Scribe_Collections.Look(ref Debits, "debits", LookMode.Deep);
            Scribe_Collections.Look(ref Tickets, "tickets", LookMode.Deep);
            Scribe_Collections.Look(ref Effects, "effects", LookMode.Value);
        }

        public Receipt707 Add(string def, int count, bool direct, string stamp)
        {
            Lines.Add(new Shipment707 { Def = def, Total = count, Direct = direct, Stamp = stamp });
            return this;
        }

        public bool Matches(Receipt707 plan)
        {
            if (Key != plan.Key || Terms != plan.Terms || DebitDef != plan.DebitDef ||
                Price != plan.Price || Lines == null || Lines.Count != plan.Lines.Count) return false;
            for (int n = 0; n < Lines.Count; n++)
            {
                Shipment707 a = Lines[n], b = plan.Lines[n];
                if (a == null || a.Def != b.Def || a.Total != b.Total || a.Direct != b.Direct) return false;
            }
            return true;
        }

        public bool Complete
        {
            get
            {
                if (Lines == null || Lines.Count == 0) return false;
                foreach (Shipment707 l in Lines)
                    if (l == null || l.Total <= 0 || l.Sent != l.Total || l.InFlight != 0) return false;
                return true;
            }
        }

        private bool Valid()
        {
            if (Lines == null || Lines.Count == 0 || Debits == null || Tickets == null || Effects == null || Price < 0) return false;
            foreach (Shipment707 l in Lines)
                if (l == null || l.Total <= 0 || l.Landed < 0 || l.Sent < l.Landed || l.Total < l.Sent ||
                    l.InFlight != 0 || (l.Direct && l.Landed != l.Sent)) return false;
            if (Returning) return !Paid && !Research;
            long count = 0;
            HashSet<string> pieces = new HashSet<string>();
            foreach (Debit707 d in Debits)
            {
                if (d == null || d.Count <= 0 || String.IsNullOrEmpty(d.Piece) || !pieces.Add(d.Piece)) return false;
                if (d.Spent ? d.Held != null : !Exact(d)) return false;
                if (Paid && !d.Spent) return false;
                count += d.Count;
            }
            return (Reserved ? count == Price : count == 0 && !Paid);
        }

        private bool Exact(Debit707 d)
        {
            Thing t = d.Held;
            return t != null && !t.Destroyed && !t.Spawned && t.holdingOwner == null &&
                t.GetUniqueLoadID() == d.Piece && t.def.defName == DebitDef && t.stackCount == d.Count;
        }

        public string Status(bool ja)
        {
            string state = Block != null ? (ja ? "要照合 " : "Review ") + Block :
                Returning ? (ja ? "返却保留" : "Return pending") :
                !Complete ? (ja ? "保留" : "Pending") :
                !History ? (ja ? "精算中" : "Settling") :
                (ja ? "受付済" : "Accepted");
            if (Lines != null) foreach (Shipment707 l in Lines)
            {
                if (l == null) continue;
                if (l.Total > l.Sent) state += " " + l.Def + (ja ? " 残" : " due ") + (l.Total - l.Sent);
                if (l.Sent > l.Landed) state += ja ? " 着地未確認" : " landing unconfirmed";
            }
            if (Block == null && (Returning || (!Reserved && DebitDef != null && !Research)))
                state = Returning ? (ja ? "返却保留" : "Return pending") : (ja ? "未受理" : "Not accepted");
            if (Notice == -1) state += ja ? " 通知失敗" : " notice failed";
            return Key + " " + state;
        }

        private bool Prepare(List<Batch> batches)
        {
            foreach (Shipment707 line in Lines)
            {
                if (line.Total == line.Sent) continue;
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(line.Def);
                if (def == null || def.stackLimit <= 0) return false;
                for (int left = line.Total - line.Sent; left > 0; )
                {
                    int take = Math.Min(left, Math.Min(500, def.stackLimit));
                    ThingDef stuff = def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null;
                    if (def.MadeFromStuff && stuff == null) return false;
                    Thing item = ThingMaker.MakeThing(def, stuff);
                    if (item == null || item.Destroyed || item.Spawned || item.holdingOwner != null) return false;
                    batches.Add(new Batch { Line = line, Item = item });
                    if (item.def != def) return false;
                    item.stackCount = take;
                    if (line.Stamp != null)
                    {
                        CompGenerationalHeirloom comp = item.TryGetComp<CompGenerationalHeirloom>();
                        if (comp == null) return false;
                        comp.AddInscription(line.Stamp);
                    }
                    if (item.stackCount != take) return false;
                    left -= take;
                }
            }
            return true;
        }

        internal static bool Eligible(Map map, Thing t, ThingDef def)
        {
            if (map == null || !map.IsPlayerHome || map.reservationManager == null ||
                map.physicalInteractionReservationManager == null || t == null || t.Destroyed ||
                !t.Spawned || t.Map != map || t.def != def || t.stackCount <= 0 ||
                (t.Faction != null && t.Faction != Faction.OfPlayer) || t.IsForbidden(Faction.OfPlayer) ||
                map.physicalInteractionReservationManager.IsReserved(t)) return false;
            foreach (var entry in map.reservationManager.ReservationsReadOnly)
                if (entry.Target.Thing == t) return false;
            return true;
        }

        private bool Reserve(Map map)
        {
            if (Reserved) return true;
            if (Price == 0) { Reserved = true; return true; }
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(DebitDef);
            if (def == null) return false;
            List<Thing> sources = new List<Thing>(map.listerThings.ThingsOfDef(def));
            int left = Price;
            foreach (Thing t in sources)
            {
                if (left == 0) break;
                if (!Eligible(map, t, def)) continue;
                int before = t.stackCount, take = Math.Min(left, before);
                Debit707 d = new Debit707 { Source = t.GetUniqueLoadID(), Origin = t.Position, Count = take };
                Debits.Add(d);
                Block = "reserve " + d.Source;
                try
                {
                    if (take == before)
                    {
                        d.Held = t;
                        t.DeSpawn(DestroyMode.Vanish);
                    }
                    else d.Held = t.SplitOff(take);
                }
                catch (Exception e) { Log.Warning(Key + " reserve " + e.Message); }
                if (t.Spawned && t.Map == map && t.stackCount == before && (d.Held == null || d.Held == t))
                {
                    Debits.Remove(d);
                    Block = null;
                    return false;
                }
                if (d.Held == null) return false;
                d.Piece = d.Held.GetUniqueLoadID();
                if (!Exact(d) || (take == before ? d.Held != t : t.stackCount != before - take)) return false;
                Block = null;
                left -= take;
            }
            if (left != 0) return false;
            Reserved = true;
            return true;
        }

        private static bool Empty(IntVec3 pos, Map map)
        {
            return pos.IsValid && pos.InBounds(map) && pos.Standable(map) && pos.GetThingList(map).Count == 0;
        }

        // No merge or implicit replacement of an original piece.
        private bool Refund(Map map)
        {
            Returning = true;
            for (int n = Debits.Count - 1; n >= 0; n--)
            {
                Debit707 d = Debits[n];
                if (!Exact(d) || d.Spent) { Block = "return " + d.Source; return false; }
                Thing t = d.Held;
                Thing source = null;
                foreach (Thing s in map.listerThings.ThingsOfDef(t.def))
                    if (s.GetUniqueLoadID() == d.Source) { source = s; break; }
                if (source != null && Eligible(map, source, t.def) &&
                    source.CanStackWith(t) && source.stackCount <= t.def.stackLimit - d.Count)
                {
                    int expected = source.stackCount + d.Count;
                    Block = "merge " + d.Piece;
                    if (!source.TryAbsorbStack(t, true) || source.stackCount != expected || !t.Destroyed) return false;
                }
                else
                {
                    IntVec3 cell = d.Origin;
                    if (!Empty(cell, map)) cell = Cell(cell, map);
                    if (!cell.IsValid) return false;
                    Block = "return " + d.Piece;
                    if (!GenPlace.TryPlaceThing(t, cell, map, ThingPlaceMode.Direct) && Exact(d))
                    { Block = null; return false; }
                    if (!t.Spawned || t.Map != map || t.stackCount != d.Count) return false;
                }
                Debits.RemoveAt(n);
                Block = null;
            }
            Returning = false;
            Reserved = false;
            PaymentBook707.Current.Forget(this);
            return false;
        }

        private bool Settle()
        {
            if (Paid) return true;
            if (!Reserved || !Valid()) return false;
            foreach (Debit707 d in Debits)
            {
                if (d.Spent) continue;
                if (!Exact(d)) return false;
                Block = "debit " + d.Piece;
                try { d.Held.Destroy(DestroyMode.Vanish); }
                catch
                {
                    if (Exact(d)) { Block = null; return false; }
                    if (!d.Held.Destroyed) return false;
                }
                if (!d.Held.Destroyed) return false;
                d.Spent = true;
                d.Held = null;
                Block = null;
            }
            Paid = true;
            return true;
        }

        private static IntVec3 Cell(IntVec3 spot, Map map)
        {
            foreach (IntVec3 c in GenRadial.RadialCellsAround(spot, 12f, true))
                if (Empty(c, map)) return c;
            return IntVec3.Invalid;
        }
        private bool Send(Map map, IntVec3 spot, Batch batch)
        {
            Shipment707 line = batch.Line;
            Thing item = batch.Item;
            IntVec3 cell = line.Direct ? Cell(spot, map) : spot;
            if (!cell.IsValid || !cell.InBounds(map) || !map.IsPlayerHome || map.uniqueID != Home ||
                item == null || item.Destroyed || item.Spawned || item.holdingOwner != null || item.stackCount <= 0 ||
                item.stackCount > line.Total - line.Sent || item.def.defName != line.Def) return false;
            int count = item.stackCount;
            line.Witness = item.GetUniqueLoadID();
            line.InFlight = count;
            Block = "dispatch " + line.Witness;
            batch.Item = null;
            if (line.Direct)
            {
                bool ok = GenPlace.TryPlaceThing(item, cell, map, ThingPlaceMode.Direct);
                if (!ok && !item.Destroyed && !item.Spawned && item.holdingOwner == null && item.stackCount == count)
                {
                    batch.Item = item;
                    line.InFlight = 0;
                    Block = null;
                    return false;
                }
                if (!ok || !item.Spawned || item.Map != map || item.stackCount != count) return false;
                line.Landed += count;
            }
            else
            {
                DropPodUtility.DropThingsNear(spot, map, new List<Thing> { item }, 110, false, false, true, false);
                if (item.Destroyed || item.stackCount != count || (item.Spawned ? item.Map != map : item.holdingOwner == null))
                    return false;
                Tickets.Add(new Landing707 { Id = line.Witness, Row = Lines.IndexOf(line), Count = count });
            }
            line.Sent += count;
            line.InFlight = 0;
            Block = null;
            return true;
        }

        public List<Landing707> Tickets = new List<Landing707>();
        // Only explicit, positive, map-local proof can unlock an ambiguous dispatch.
        internal bool ConfirmLanding(Map map)
        {
            if (busy || map == null || !map.IsPlayerHome || map.uniqueID != Home || Lines == null ||
                PaymentBook707.Current == null || PaymentBook707.Current.Get(Key) != this) return false;
            Shipment707 pending = null;
            foreach (Shipment707 l in Lines)
            {
                if (l == null) return false;
                if (l.InFlight == 0) continue;
                if (pending != null || l.InFlight < 0 || l.Sent < 0 || l.InFlight > l.Total - l.Sent ||
                    l.Landed < 0 || l.Landed > l.Sent || String.IsNullOrEmpty(l.Witness) ||
                    Block != "dispatch " + l.Witness) return false;
                pending = l;
            }
            if (pending == null) return false;
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(pending.Def);
            if (def == null) return false;
            int matches = 0;
            foreach (Thing t in map.listerThings.ThingsOfDef(def))
                if (t.Spawned && !t.Destroyed && t.Map == map && t.GetUniqueLoadID() == pending.Witness &&
                    t.stackCount == pending.InFlight) matches++;
            if (matches != 1) return false;
            pending.Sent += pending.InFlight;
            pending.Landed += pending.InFlight;
            pending.InFlight = 0;
            Block = null;
            return true;
        }

        internal void Observe(Map map)
        {
            if (busy || map == null || Home != map.uniqueID || Tickets == null || Lines == null) return;
            for (int n = Tickets.Count - 1; n >= 0; n--)
            {
                Landing707 proof = Tickets[n];
                if (proof == null || proof.Row < 0 || proof.Row >= Lines.Count || proof.Count <= 0) continue;
                Shipment707 l = Lines[proof.Row];
                if (l == null || l.Direct || l.Sent - l.Landed < proof.Count) continue;
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(l.Def);
                if (def == null) continue;
                foreach (Thing t in map.listerThings.ThingsOfDef(def))
                    if (t.Spawned && t.Map == map && t.stackCount == proof.Count && t.GetUniqueLoadID() == proof.Id)
                    {
                        l.Landed += proof.Count;
                        Tickets.RemoveAt(n);
                        break;
                    }
            }
        }

        public bool Run(Map map, Func<bool> finish)
        {
            if (busy || Block != null || map == null || !map.IsPlayerHome || (Home >= 0 && map.uniqueID != Home) ||
                PaymentBook707.Current.Get(Key) != this) return false;
            List<Batch> batches = new List<Batch>();
            busy = true;
            try
            {
                if (!Valid()) { Block = "invalid"; return false; }
                if (Returning) return Refund(map);
                if (Complete && Reserved) return Settle();
                IntVec3 spot = DropCellFinder.TradeDropSpot(map);
                if (!spot.IsValid || !spot.InBounds(map)) spot = map.Center;
                if (!spot.IsValid || !spot.InBounds(map) || !Prepare(batches)) return false;
                Home = map.uniqueID;
                if (!Reserve(map)) return false;
                if (finish != null && !Research)
                {
                    Block = "research";
                    Research = finish();
                    Block = null;
                    if (!Research) return false;
                }
                if (Research && !Settle()) return false;
                foreach (Batch b in batches) if (!Send(map, spot, b)) return false;
                return Complete && Settle();
            }
            catch (Exception ex)
            {
                Log.Warning("[Inheritance] " + Key + " " + ex.Message);
                return false;
            }
            finally
            {
                try
                {
                    foreach (Batch b in batches)
                        if (b.Item != null && !b.Item.Spawned && !b.Item.Destroyed && b.Item.holdingOwner == null)
                            try { b.Item.Destroy(DestroyMode.Vanish); }
                            catch (Exception e) { Log.Warning(Key + " discard " + e.Message); }
                    if (Block == null && !Research && !Paid && !Returning && DebitDef != null &&
                        PaymentBook707.Current.Get(Key) == this)
                    {
                        bool any = false;
                        foreach (Shipment707 l in Lines) if (l.Sent > 0 || l.InFlight > 0) any = true;
                        if (!any)
                            try { Refund(map); }
                            catch (Exception e) { Log.Warning(Key + " return " + e.Message); }
                    }
                }
                finally { busy = false; }
            }
        }

        public bool Once(string id, Action action)
        {
            if (busy || Block != null || !Paid) return false;
            if (Effects.Contains(id)) return true;
            Block = id;
            try
            {
                action();
                Effects.Add(id);
                Block = null;
                return true;
            }
            catch (Exception ex) { Log.Warning(Key + " " + id + " " + ex.Message); return false; }
        }

        public bool Relation(string target, int delta)
        {
            if (delta == 0) return true;
            string player = PaymentBook707.Player();
            if (player == null) return false;
            if (RimWorld17TerritoryGovernanceAndIndependenceController.Active)
                return Once("dip-" + target, delegate { RimWorld17TerritoryGovernanceAndIndependenceController.Adjust(target, delta); });
            if (player == target) return true;
            return Once("dip-" + target, delegate
            {
                InheritanceCampaignFacade c = RimWorld17LiveCampaignController.CurrentRuntimeHost.Campaign;
                int next = Math.Min(100, Math.Max(-100, c.World.GetRelation(player, target).Goodwill + delta));
                DiplomacyStance stance = next >= 75 ? DiplomacyStance.Allied : next >= 20 ?
                    DiplomacyStance.NonAggression : next >= -20 ? DiplomacyStance.Neutral : DiplomacyStance.Tense;
                string cause = Key + "-" + target;
                c.World.ChangeDiplomacy(cause, player, target, stance, delta, 0L, c.CurrentTick);
                if (c.World.GetRelation(player, target).LastCause != cause)
                    throw new InvalidOperationException("Missing relation receipt");
            });
        }

        public void Notify(Action action)
        {
            if (!History || Notice != 0) return;
            Notice = -1;
            try { action(); Notice = 1; }
            catch (Exception ex) { Log.Warning(Key + " notice " + ex.Message); }
        }
    }

    public sealed class Landing707 : IExposable
    {
        public string Id;
        public int Row, Count;
        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Row, "row");
            Scribe_Values.Look(ref Count, "count");
        }
    }

    public sealed class PaymentBook707 : WorldComponent
    {
        private List<Receipt707> records = new List<Receipt707>();
        public PaymentBook707(RimWorld.Planet.World world) : base(world) { }
        public static PaymentBook707 Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<PaymentBook707>(); }
        }
        public static string Player()
        {
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            return host == null || !host.IsEnabled || host.Campaign == null || host.Campaign.World == null ?
                null : RimWorld17LiveCampaignController.GetPlayerNationId(host.Campaign);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref convoySerial, "inhConvoySerial", 0L);
            Scribe_Collections.Look(ref records, "inhPaymentBook707", LookMode.Deep);
            if (records == null) records = new List<Receipt707>();
        }

        public Receipt707 Get(string key)
        {
            Receipt707 result = null;
            foreach (Receipt707 row in records)
                if (row != null && row.Key == key)
                {
                    if (result != null) { result.Block = "duplicate"; return result; }
                    result = row;
                }
            return result;
        }

        internal static bool Dispatch(Map map, Receipt707 plan)
        {
            PaymentBook707 book = Current;
            if (book == null || map == null || !map.IsPlayerHome || Scribe.mode != LoadSaveMode.Inactive) return false;
            Receipt707 row = book.Open(plan);
            if (row == null) return false;
            if (row.Run(map, null)) return true;
            if (row.Block == null && !row.Reserved && !row.Returning && row.Debits.Count == 0)
                book.Forget(row);
            return false;
        }

        public Receipt707 Open(Receipt707 plan)
        {
            Receipt707 row = Get(plan.Key);
            if (row != null) return row.Matches(plan) ? row : null;
            records.Add(plan);
            return plan;
        }

        internal void Forget(Receipt707 row) { records.Remove(row); }

        public Receipt707[] Snapshot() { return records.ToArray(); }

        private long convoySerial;
        internal bool CanRegisterConvoy { get { return convoySerial >= 0 && convoySerial < long.MaxValue; } }
        internal int RegisterConvoy(Map map, int amount)
        {
            var row = Open(new Receipt707("convoy/" + (++convoySerial), "bonus", null, 0).Add("Silver", amount, true, null));
            if (row == null) return 0;
            row.Home = map.uniqueID;
            row.Run(map, null);
            return row.Lines[0].Sent;
        }

        public override void WorldComponentTick()
        {
            if (Find.TickManager == null || Find.TickManager.TicksGame % 250 != 0 || Find.Maps == null) return;
            foreach (Receipt707 r in records)
            {
                if (r == null) continue;
                if (r.Tickets != null && r.Tickets.Count > 0)
                    foreach (Map m in Find.Maps) r.Observe(m);
                if (r.Key != null && r.Key.StartsWith("convoy/", StringComparison.Ordinal) && r.Block == null && !r.Complete)
                    foreach (Map m in Find.Maps) if (m.uniqueID == r.Home) r.Run(m, null);
            }
        }
    }
}
