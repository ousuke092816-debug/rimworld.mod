using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Inheritance.World
{
    // Stateless bridge: the caller owns scheduling, faction and save state.
    public static class RimWorld17SwarmEightUnitSpawnerAdapter
    {
        public const int MaximumPawnCount = 128;

        // Split each allocation between equal-cost ecology roles. Only one core per endgame wave.
        public static ReductionSwarmInvasionDoctrineModel Formation(SwarmRaidPlan plan)
        {
            int[] counts = new int[5];
            foreach (var allocation in plan.Allocations) counts[(int)allocation.Unit.Role] = allocation.Count;
            int scouts = counts[(int)SwarmRaidRole.Scout];
            int strikers = counts[(int)SwarmRaidRole.Striker];
            int breachers = counts[(int)SwarmRaidRole.Breacher];
            int heavy = counts[(int)SwarmRaidRole.HiveGuard];
            // Reserve reconnaissance if the specialist allocation consumed the entire budget.
            if (heavy > 1 && scouts == 0 && strikers > 2) { strikers--; scouts = 3; }
            int core = Math.Min(1, heavy);
            int shields = plan.Arrival == SwarmRaidArrival.BreacherAssault ? (strikers + 1) / 2 : strikers / 2;
            var units = new[] {
                new DoctrineUnit("Glider", 50, scouts),
                new DoctrineUnit("Ingestor", 110, (breachers + 1) / 2),
                new DoctrineUnit("Carrier", 110, breachers / 2),
                new DoctrineUnit("MembraneShield", 160, shields),
                new DoctrineUnit("PressureSpitter", 160, strikers - shields),
                new DoctrineUnit("HardenedShell", 450, heavy - core),
                new DoctrineUnit("GreatReductionBed", 450, core),
                new DoctrineUnit("NodeCommander", 280, counts[(int)SwarmRaidRole.Catalyst])
            };
            return new ReductionSwarmInvasionDoctrineModel(plan.Budget, units, new string[0],
                new[] { 1, plan.Arrival == SwarmRaidArrival.BreacherAssault ? 2 : 0, 0 }, new int[3], new int[9]);
        }

        public static List<string> Plan(ReductionSwarmInvasionDoctrineModel doctrine)
        {
            if (doctrine == null) throw new ArgumentNullException("doctrine");
            List<string> plan = new List<string>();
            foreach (DoctrineUnit unit in doctrine.Units)
            {
                if (unit.Id.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                    throw new ArgumentException("Anomaly units are not supported.", "doctrine");
                if (unit.Count > MaximumPawnCount - plan.Count)
                    throw new ArgumentException("Formation exceeds the spawn limit.", "doctrine");
                for (int i = 0; i < unit.Count; i++) plan.Add(unit.Id);
            }
            return plan;
        }

        public static string PreferredKindName(string unitId)
        {
            ReductionSwarmInvasionDoctrineModel.CheckId(unitId);
            if (unitId.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Anomaly units are not supported.", "unitId");
            if (unitId.StartsWith("INH_Swarm_", StringComparison.Ordinal)) return unitId;
            return "INH_Swarm_" + unitId;
        }

        public static PawnKindDef ResolveKind(string unitId)
        {
            string name = PreferredKindName(unitId);
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(name);
            if (kind == null || kind.race == null || kind.race.race == null) kind = RimWorld17VanillaFactionReplacementBridge.Active ? null : DefDatabase<PawnKindDef>.GetNamedSilentFail("Megaspider");
            return kind == null || kind.race == null || kind.race.race == null ? null : kind;
        }

        private static void AddIfMissing(Pawn pawn, string name)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(name);
            if (def != null && pawn.health.hediffSet != null && !pawn.health.hediffSet.HasHediff(def))
                pawn.health.AddHediff(def);
        }

        // Returns the actual spawned pawns; an empty result means no placement was possible.
        public static List<Pawn> Spawn(Map map, Faction faction, ReductionSwarmInvasionDoctrineModel doctrine)
        {
            return Spawn(map, faction, doctrine, SwarmRaidArrival.EdgeWalkIn);
        }

        public static List<Pawn> Spawn(Map map, Faction faction, ReductionSwarmInvasionDoctrineModel doctrine, SwarmRaidArrival arrival)
        {
        return Deploy(map, faction, doctrine, arrival, null, null, 0L);
        }

        internal static List<Pawn> Deploy(Map map, Faction faction, ReductionSwarmInvasionDoctrineModel doctrine,
            SwarmRaidArrival arrival, RimWorld17SwarmDoctrineWaveCoordinator waves, SwarmRaidPlan raid, long tick)
        {
            List<string> plan = Plan(doctrine);
            List<Pawn> spawned = new List<Pawn>();
            if (map == null || faction == null || plan.Count == 0) return spawned;
            if (waves != null && (raid == null || !raid.Deployable || !waves.CanStart(tick))) return spawned;
            IntVec3 entry;
            bool pods = arrival == SwarmRaidArrival.DropPodCenter;
            if (pods) entry = map.Center;
            else if (!RCellFinder.TryFindRandomPawnEntryCell(out entry, map, CellFinder.EdgeRoadChance_Hostile)) return spawned;
            List<IntVec3> cells = new List<IntVec3>();
            for (int radius = 0; radius <= 24 && cells.Count < plan.Count; radius++)
            {
                for (int x = -radius; x <= radius && cells.Count < plan.Count; x++)
                {
                    for (int z = -radius; z <= radius && cells.Count < plan.Count; z++)
                    {
                        if (Math.Max(Math.Abs(x), Math.Abs(z)) != radius) continue;
                        IntVec3 cell = new IntVec3(entry.x + x, 0, entry.z + z);
                        if (cell.InBounds(map) && cell.Standable(map) && cell.GetFirstPawn(map) == null) cells.Add(cell);
                    }
                }
            }
            if (cells.Count < plan.Count) return spawned;
            List<PawnKindDef> kinds = new List<PawnKindDef>();
            foreach (string id in plan)
            {
                PawnKindDef kind = ResolveKind(id);
                if (kind == null) return spawned;
                kinds.Add(kind);
            }
            for (int i = 0; i < plan.Count; i++)
            {
                try
                {
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kinds[i], faction, PawnGenerationContext.NonPlayer, map.Tile));
                if (pawn == null) break;
                if (pawn.kindDef != null && pawn.kindDef.defName != null && pawn.health != null && pawn.kindDef.defName.StartsWith("INH_Swarm_", StringComparison.Ordinal))
                {
                    AddIfMissing(pawn, "INH_Hediff_SwarmLink");
                    if (pawn.kindDef.defName == "INH_Swarm_GreatReductionBed")
                        AddIfMissing(pawn, "INH_Hediff_SwarmBossCorePhase");
                }
                if (waves != null) waves.Placing(pawn.thingIDNumber, spawned.Count == 0);
                if (pods)
                    DropPodUtility.DropThingsNear(cells[i], map, new List<Thing> { pawn }, 110, false, false, true, false);
                else
                {
                    GenSpawn.Spawn(pawn, cells[i], map, Rot4.Random);
                    if (!pawn.Spawned || pawn.Map != map) break;
                }
                if (waves != null) waves.Confirm(pawn.thingIDNumber, raid, tick);
                spawned.Add(pawn);
                }
                catch (Exception ex)
                {
                    Log.Warning("Wave stopped at unit " + i + " " + ex.Message);
                    break;
                }
            }
            return spawned;
        }
    }
}
