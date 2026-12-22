using System;
using System.Collections.Generic;
using System.Globalization;
using RimWorld;
using Verse;

namespace Inheritance.Core
{
    // A record is owned by one component. Never retry an external call whose result is unknown.
    public sealed class PaidFlowOrder : IExposable
    {
        public string Id, Subject, Choice, Sources, Item;
        public int Target = -1, Cost, Paid, Total, Left;
        public string State = "new";

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "operation");
            Scribe_Values.Look(ref Subject, "subject");
            Scribe_Values.Look(ref Choice, "choice");
            Scribe_Values.Look(ref Sources, "sources");
            Scribe_Values.Look(ref Item, "item");
            Scribe_Values.Look(ref Target, "target", -1);
            Scribe_Values.Look(ref Cost, "cost", -1);
            Scribe_Values.Look(ref Paid, "paid", -1);
            Scribe_Values.Look(ref Total, "total", -1);
            Scribe_Values.Look(ref Left, "left", -1);
            Scribe_Values.Look(ref State, "phase", "hold");
        }

        public static bool Usable(Thing t, Map home)
        {
            return home != null && home.IsPlayerHome && t != null && !t.Destroyed && t.Spawned &&
                t.Map == home && t.stackCount > 0 && Faction.OfPlayer != null && !t.IsForbidden(Faction.OfPlayer);
        }

        public static bool ValidDestination(Map map)
        {
            if (map == null || !map.IsPlayerHome || map.uniqueID < 0 || Find.Maps == null || !Find.Maps.Contains(map)) return false;
            IntVec3 cell = DropCellFinder.TradeDropSpot(map);
            if (!cell.IsValid || !cell.InBounds(map)) cell = map.Center;
            return cell.IsValid && cell.InBounds(map);
        }

        public static bool CanSend(string item, int count)
        {
            if (String.IsNullOrEmpty(item) || count <= 0 || count > 500) return false;
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(item);
            return def != null && !def.MadeFromStuff && def.stackLimit > 0;
        }

        public static PaidFlowOrder Create(string id, string subject, string choice, Map target, string item, int count)
        {
            return new PaidFlowOrder { Id = id, Subject = subject, Choice = choice,
                Target = target == null ? -1 : target.uniqueID, Item = item, Total = count, Left = count };
        }

        public static bool Exists(List<PaidFlowOrder> book, string id)
        {
            foreach (PaidFlowOrder entry in book)
                if (entry == null || String.IsNullOrEmpty(entry.Id) || entry.Id == id) return true;
            return false;
        }

        public bool Matches(string id, string subject, string choice, string item, int count, int cost)
        {
            return Id == id && Subject == subject && Choice == choice && Item == item && Total == count &&
                Left >= 0 && Left <= count && Cost == cost && Paid == cost && (cost == 0 || !String.IsNullOrEmpty(Sources));
        }

        // Plan the entire debit before touching a stack. Registration precedes SplitOff.
        public bool Pay(List<PaidFlowOrder> book, IEnumerable<Map> maps, ThingDef primary, ThingDef fallback, int cost)
        {
            if (State != "new" || String.IsNullOrEmpty(Id) || String.IsNullOrEmpty(Subject) ||
                String.IsNullOrEmpty(Choice) || Exists(book, Id) || cost < 0 ||
                (cost > 0 && (primary == null || maps == null))) return false;
            var plan = new List<KeyValuePair<Thing, int>>();
            var origins = new Dictionary<Thing, Map>();
            int need = cost;
            Sources = "";
            foreach (ThingDef def in new ThingDef[] { primary, fallback })
            {
                if (def == null || need == 0) continue;
                foreach (Map map in maps)
                {
                    if (map == null || !map.IsPlayerHome || map.listerThings == null) continue;
                    foreach (Thing t in map.listerThings.ThingsOfDef(def))
                    {
                        if (!Usable(t, map) || t.def != def) continue;
                        if (origins.ContainsKey(t)) return false;
                        origins.Add(t, map);
                        int take = Math.Min(need, t.stackCount);
                        plan.Add(new KeyValuePair<Thing, int>(t, take));
                        Sources += String.Format(CultureInfo.InvariantCulture, "{0}/{1}/{2}/{3}|",
                            map.uniqueID, t.thingIDNumber, def.defName, take);
                        need -= take;
                        if (need == 0) break;
                    }
                    if (need == 0) break;
                }
            }
            if (need != 0 || Exists(book, Id)) return false;
            Cost = cost;
            State = "debit";
            book.Add(this);
            try
            {
                foreach (var part in plan)
                {
                    Thing t = part.Key;
                    if (!Usable(t, origins[t]) || t.stackCount < part.Value) return false;
                    Thing split = t.SplitOff(part.Value);
                    if (split == null || split.stackCount != part.Value) return false;
                    split.Destroy(DestroyMode.Vanish);
                    if (!split.Destroyed) return false;
                    Paid += part.Value;
                }
                State = "ready";
                return true;
            }
            catch (Exception ex) { Log.Warning("Debit held " + Id + " " + ex.Message); return false; }
        }

        public Map Destination(bool bindFirst)
        {
            if (Find.Maps == null) return null;
            foreach (Map m in Find.Maps)
            {
                if (m == null || !m.IsPlayerHome) continue;
                if (Target == -1 && bindFirst) Target = m.uniqueID;
                if (Target == m.uniqueID) return m;
            }
            return null;
        }

        // Each successful stack advances the outstanding balance. The caller owns final completion.
        public bool Send(bool bindFirst)
        {
            if (State != "ready" || Paid != Cost || Cost < 0 || Left < 0 || Left > Total || Total > 500) return false;
            if (Left == 0) return true;
            try
            {
                if (!CanSend(Item, Total)) return false;
                Map map = Destination(bindFirst);
                if (map == null) return false;
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(Item);
                IntVec3 cell = DropCellFinder.TradeDropSpot(map);
                if (!cell.IsValid || !cell.InBounds(map)) cell = map.Center;
                if (!cell.IsValid || !cell.InBounds(map)) return false;
                while (Left > 0)
                {
                    int take = Math.Min(Left, def.stackLimit);
                    if (take <= 0) return false;
                    Thing thing = ThingMaker.MakeThing(def);
                    if (thing == null) return false;
                    thing.stackCount = take;
                    var stack = new List<Thing> { thing };
                    State = "sending";
                    DropPodUtility.DropThingsNear(cell, map, stack, 110, false, false, true, false);
                    Left -= take;
                    State = "ready";
                }
                return true;
            }
            catch (Exception ex) { Log.Warning("Delivery pending " + Id + " " + ex.Message); return false; }
        }
    }
}
