using System;
using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // Stores the scheduling state; callers must deploy the plan before committing it.
    public sealed class RimWorld17SwarmDoctrineWaveCoordinator : WorldComponent
    {
        private long nextAllowedTick;
        private int completedWaves;
        private int placing = -1;
        private List<int> confirmed = new List<int>();

        public RimWorld17SwarmDoctrineWaveCoordinator(RimWorld.Planet.World world) : base(world) { }

        public long NextAllowedTick { get { return nextAllowedTick; } }
        public int CompletedWaves { get { return completedWaves; } }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref nextAllowedTick, "INH_SwarmWave_NextAllowedTick", 0L);
            Scribe_Values.Look(ref completedWaves, "INH_SwarmWave_CompletedWaves", 0);
            Scribe_Values.Look(ref placing, "inhWavePlacing", -1);
            Scribe_Collections.Look(ref confirmed, "inhWaveConfirmed", LookMode.Value);
            if (confirmed == null) confirmed = new List<int>();
        }

        public static SwarmRaidPlan CalculatePlan(ReductionSwarmFrontlineModel frontline, int tile, int basePoints, DoctrineTactic tactic)
        {
            if (frontline == null) throw new ArgumentNullException("frontline");
            if (!Enum.IsDefined(typeof(DoctrineTactic), tactic)) throw new ArgumentOutOfRangeException("tactic");
            if (basePoints < ReductionSwarmRaidPatternModel.MinPoints || basePoints > ReductionSwarmRaidPatternModel.MaxPoints) throw new ArgumentOutOfRangeException("basePoints");
            FrontlineNode node = frontline.GetNode(tile);
            int pressure = node.Encroachment + node.HiveStrength + node.RelayStrength + frontline.AdjacentSpreadPressure(tile);
            int points = (int)Math.Min((long)ReductionSwarmRaidPatternModel.MaxPoints, (long)basePoints + pressure * 10L);
            SwarmRaidArrival arrival = tactic == DoctrineTactic.DropPod ? SwarmRaidArrival.DropPodCenter : tactic == DoctrineTactic.Siege ? SwarmRaidArrival.BreacherAssault : SwarmRaidArrival.EdgeWalkIn;
            if (!ReductionSwarmRaidPatternModel.ArrivalAllowed(points, arrival)) arrival = SwarmRaidArrival.EdgeWalkIn;
            return ReductionSwarmRaidPatternModel.Plan(points, arrival);
        }

        public static SwarmRaidPlan CalculatePlan(ReductionSwarmFrontlineModel frontline, int tile, int basePoints, ReductionSwarmInvasionDoctrineModel doctrine)
        {
            if (doctrine == null) throw new ArgumentNullException("doctrine");
            return CalculatePlan(frontline, tile, basePoints, doctrine.SelectTactic());
        }

        public bool CanStart(long tick)
        {
            return placing == -1 && tick >= 0 && tick >= nextAllowedTick && completedWaves < Int32.MaxValue;
        }

        internal void Placing(int id, bool first)
        {
            if (placing != -1 || id < 0) throw new InvalidOperationException("Uncertain wave placement");
            if (first) confirmed.Clear();
            if (confirmed.Contains(id)) throw new InvalidOperationException("Duplicate wave unit");
            placing = id;
        }

        internal void Confirm(int id, SwarmRaidPlan plan, long tick)
        {
            if (placing != id || id < 0) throw new InvalidOperationException("Placement identity mismatch");
            confirmed.Add(id);
            if (confirmed.Count == 1)
            {
                nextAllowedTick = checked(tick + plan.CooldownTicks);
                completedWaves = checked(completedWaves + 1);
            }
            placing = -1;
        }
        // Commit only after successful deployment; a failed deployment must not consume cooldown.
        public void CommitDeployedWave(SwarmRaidPlan plan, long startTick, long endTick)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            if (!plan.Deployable) throw new ArgumentException("Plan has no units.", "plan");
            if (!CanStart(startTick) || endTick < startTick) throw new ArgumentOutOfRangeException("startTick");
            long next = checked(endTick + Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.NextWaveDelay(plan.CooldownTicks));
            nextAllowedTick = next;
            completedWaves++;
        }
    }
}

