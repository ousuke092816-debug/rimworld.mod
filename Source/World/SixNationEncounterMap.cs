using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI.Group;
using P = Inheritance.World.VanillaReplacementPolicy;
using Bridge = Inheritance.World.RimWorld17VanillaFactionReplacementBridge;

namespace Inheritance.World
{
    // SpawnSetup, pocket maps and quest generators can still be walking their own lists.
    // Defer work until map generation has returned or the next component tick.
    public sealed class SixNationEncounterMap : MapComponent
    {
        private readonly Queue<Thing> pending = new Queue<Thing>();
        private readonly HashSet<Thing> queued = new HashSet<Thing>();
        private bool listening;
        private static readonly string[] ApparelIds = { "StarmoundMantle", "IrontreeCoat", "ForgeArmor", "WhitecrownCoat", "TideringCoat", "SkymarkCoat" };

        public SixNationEncounterMap(Map map) : base(map) { }

        public override void FinalizeInit()
        {
            if (!Bridge.Active || listening) return;
            map.events.ThingSpawned += Enqueue;
            listening = true;
            // A paused save can occur between a spawn and the next tick. Rebuild the queue once.
            foreach (Thing t in map.listerThings.AllThings) Enqueue(t);
        }

        public override void MapRemoved()
        {
            if (listening) map.events.ThingSpawned -= Enqueue;
            listening = false;
            pending.Clear();
            queued.Clear();
        }

        public override void MapGenerated()
        {
            if (!Bridge.Active) return;
            if (!listening) FinalizeInit();
            Drain(pending.Count);
        }

        private static bool Source(Thing t)
        {
            switch (t.def.defName)
            {
                case "Hive": case "TunnelHiveSpawner":
                case "CocoonMegaspider": case "CocoonMegascarab": case "CocoonSpelopede":
                case "CocoonLocust": case "CocoonSpawner":
                case "MechAssembler": case "MechDropBeacon": case "AncientMechDropBeacon":
                case "MechhiveAssembler": return true;
                default: return false;
            }
        }
        private void Enqueue(Thing t)
        {
            if (t == null || t.def == null || (!(t is Pawn) && !Source(t))) return;
            if (queued.Add(t)) pending.Enqueue(t);
        }

        public override void MapComponentTick()
        {
            if (pending.Count != 0) Drain(Math.Min(64, pending.Count));
        }

        private void Drain(int count)
        {
            while (count-- > 0)
            {
                Thing t = pending.Dequeue();
                queued.Remove(t);
                if (t == null || !t.Spawned || t.Map != map || t.Faction == Faction.OfPlayer) continue;
                try { Route(t); }
                catch (Exception e) { Log.WarningOnce("[Inheritance] Encounter conversion: " + e.Message, 1103111); }
            }
        }

        private void Route(Thing t)
        {
            Pawn pawn = t as Pawn;
            Faction f = t.Faction;
            int index = Bridge.Nation(f);
            if (pawn != null && index >= 0)
            {
                Equip(pawn, index);
                return;
            }
            // Tagged targets and summoned bosses must keep their IDs, inventories and signals.
            bool protectedTarget = t.questTags != null && t.questTags.Count > 0;
            if (pawn != null)
            {
                if (pawn.Dead || pawn.Downed || pawn.IsPrisoner || pawn.IsSlave || pawn.HostFaction != null ||
                    pawn.kindDef == null || pawn.kindDef.defName.StartsWith("INH_", StringComparison.Ordinal)) return;
                if (f == null || !P.Threat(f.def.defName) || !pawn.HostileTo(Faction.OfPlayer)) return;
            }
            else if (protectedTarget || !Source(t) || (f != null && !P.Threat(f.def.defName))) return;

            if (pawn != null && ModsConfig.BiotechActive)
                foreach (BossDef boss in DefDatabase<BossDef>.AllDefsListForReading)
                    if (boss.kindDef == pawn.kindDef) { protectedTarget = true; break; }
            if (pawn != null && (protectedTarget || f.temporary))
            {
                SwarmSiteGroup.Link(pawn, "INH_Hediff_SwarmLink");
                return;
            }

            Faction swarm = Bridge.Get(P.Swarm);
            if (swarm == null || swarm.defeated || swarm.deactivated) return;
            int role = pawn == null ? 6 : P.UnitIndex(pawn.kindDef.combatPower, pawn.thingIDNumber);
            if (t.def.defName == "MechhiveAssembler" || t.def.defName == "HiveQueen") role = 7;
            IntVec3 cell;
            if (!CellFinder.TryFindRandomCellNear(t.Position, map, 5,
                delegate(IntVec3 c) { return c.Standable(map) && c.GetFirstPawn(map) == null && c.Fogged(map) == t.Position.Fogged(map); }, out cell)) return;
            Pawn replacement = SwarmSiteGroup.Spawn(map, swarm, cell, P.Units[role]);
            if (replacement == null) return;
            t.Destroy(DestroyMode.Vanish);
            LordMaker.MakeNewLord(swarm, new LordJob_DefendPoint(cell, 8f, 18f), map, new[] { replacement });
        }

        private static void Equip(Pawn pawn, int index)
        {
            if (!pawn.RaceProps.Humanlike || pawn.Dead || pawn.Downed || pawn.IsPrisoner || pawn.IsSlave ||
                pawn.HostFaction != null || pawn.apparel == null || !pawn.DevelopmentalStage.Adult()) return;
            ThingDef gear = DefDatabase<ThingDef>.GetNamedSilentFail("INH_App_" + ApparelIds[index]);
            if (gear == null || gear.apparel == null || !ApparelUtility.HasPartsToWear(pawn, gear)) return;
            foreach (Apparel other in pawn.apparel.WornApparel)
            {
                if (other.def == gear) return;
                if (!ApparelUtility.CanWearTogether(gear, other.def, pawn.RaceProps.body)) return;
            }
            Apparel apparel = ThingMaker.MakeThing(gear, gear.MadeFromStuff ? GenStuff.DefaultStuffFor(gear) : null) as Apparel;
            if (apparel == null) return;
            CompColorable color = apparel.TryGetComp<CompColorable>();
            if (color != null) color.SetColor(pawn.Faction.Color);
            pawn.apparel.Wear(apparel, false);
        }
    }
}
