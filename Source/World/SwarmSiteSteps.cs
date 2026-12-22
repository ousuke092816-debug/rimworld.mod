using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;
using Bridge = Inheritance.World.RimWorld17VanillaFactionReplacementBridge;
using P = Inheritance.World.VanillaReplacementPolicy;

namespace Inheritance.World
{
    internal static class SwarmSiteGroup
    {
        internal static void Link(Pawn pawn, string id)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(id);
            if (def != null && pawn.health != null && !pawn.health.hediffSet.HasHediff(def)) pawn.health.AddHediff(def);
        }

        internal static Pawn Spawn(Map map, Faction swarm, IntVec3 cell, string unit)
        {
            PawnKindDef def = DefDatabase<PawnKindDef>.GetNamedSilentFail("INH_Swarm_" + unit);
            if (def == null || def.race == null || !cell.InBounds(map) || !cell.Standable(map) ||
                cell.GetFirstPawn(map) != null) return null;
            Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(def, swarm, PawnGenerationContext.NonPlayer, map.Tile));
            if (pawn == null) return null;
            Link(pawn, "INH_Hediff_SwarmLink");
            if (unit == "GreatReductionBed") Link(pawn, "INH_Hediff_SwarmBossCorePhase");
            GenSpawn.Spawn(pawn, cell, map, Rot4.Random);
            return pawn.Spawned && pawn.Map == map ? pawn : null;
        }

        internal static void Defend(Map map, IntVec3 center, int points, bool cave)
        {
            Faction swarm = Bridge.Get(P.Swarm);
            if (swarm == null) return;
            var plan = ReductionSwarmRaidPatternModel.Plan(Math.Max(50, Math.Min(10000, points)), SwarmRaidArrival.EdgeWalkIn);
            var ids = RimWorld17SwarmEightUnitSpawnerAdapter.Plan(RimWorld17SwarmEightUnitSpawnerAdapter.Formation(plan));
            List<Pawn> group = new List<Pawn>();
            foreach (string id in ids)
            {
                IntVec3 cell;
                if (!CellFinder.TryFindRandomCellNear(center, map, cave ? 7 : 18, delegate(IntVec3 c)
                {
                    return c.Standable(map) && c.GetFirstPawn(map) == null && (!cave || MapGenerator.Caves[c] > 0f);
                }, out cell)) break;
                Pawn pawn = Spawn(map, swarm, cell, id);
                if (pawn != null) group.Add(pawn);
            }
            if (group.Count != 0) LordMaker.MakeNewLord(swarm, new LordJob_DefendPoint(center, 8f, 18f), map, group);
        }

        internal static void Site(Map map, GenStepParams parms)
        {
            int points = parms.sitePart == null || parms.sitePart.parms == null ? 300 : (int)parms.sitePart.parms.threatPoints;
            IntVec3 anchor;
            CellRect rect;
            if (!SiteGenStepUtility.TryFindRootToSpawnAroundRectOfInterest(out rect, out anchor, map)) anchor = map.Center;
            Defend(map, anchor, points, false);
        }
    }

    public sealed class SwarmRuinsStep : GenStep_SleepingMechanoids
    {
        public override void Generate(Map map, GenStepParams parms)
        {
            if (Bridge.Active) SwarmSiteGroup.Site(map, parms);
            else base.Generate(map, parms);
        }
    }

    public sealed class SwarmClusterStep : GenStep_MechCluster
    {
        public override void Generate(Map map, GenStepParams parms)
        {
            if (Bridge.Active) SwarmSiteGroup.Site(map, parms);
            else base.Generate(map, parms);
        }
    }

    public sealed class SwarmCavernStep : GenStep_CaveHives
    {
        public override void Generate(Map map, GenStepParams parms)
        {
            if (!Bridge.Active) { base.Generate(map, parms); return; }
            if (!Find.Storyteller.difficulty.allowCaveHives || MapGenerator.Caves == null) return;
            int count = 0;
            IntVec3 anchor = IntVec3.Invalid;
            foreach (IntVec3 cell in map.AllCells)
            {
                if (MapGenerator.Caves[cell] <= 0f || !cell.Standable(map) || cell.GetFirstPawn(map) != null) continue;
                if (Rand.Range(0, ++count) == 0) anchor = cell;
            }
            if (count >= 32) SwarmSiteGroup.Defend(map, anchor, Math.Min(600, 100 + count / 4), true);
        }
    }
}
