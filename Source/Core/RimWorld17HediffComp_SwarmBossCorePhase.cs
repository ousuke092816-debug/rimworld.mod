using System;
using Verse;

namespace Inheritance.Core
{
    public class HediffCompProperties_SwarmBossCorePhase : HediffCompProperties
    {
        public int regenerationIntervalTicks = 60000;

        public HediffCompProperties_SwarmBossCorePhase()
        {
            compClass = typeof(HediffComp_SwarmBossCorePhase);
        }
    }

    public class HediffComp_SwarmBossCorePhase : HediffComp
    {
        private int phase = 1;
        private int regenerationTicks;

        public int Phase { get { return phase; } }
        public int RegenerationTicks { get { return regenerationTicks; } }

        // Exact boundary values belong to the higher-health phase.
        public static int CalculatePhase(float healthFraction)
        {
            if (float.IsNaN(healthFraction) || float.IsInfinity(healthFraction) || healthFraction < 0f || healthFraction > 1f)
                throw new ArgumentOutOfRangeException("healthFraction");
            if (healthFraction >= 0.75f) return 1;
            if (healthFraction >= 0.50f) return 2;
            if (healthFraction >= 0.25f) return 3;
            return 4;
        }

        public void UpdatePhase(float healthFraction)
        {
            phase = CalculatePhase(healthFraction);
        }

        private void RefreshPhase()
        {
            if (parent == null || Pawn == null || Pawn.Dead || Pawn.health == null || Pawn.health.summaryHealth == null) return;
            float health = Pawn.health.summaryHealth.SummaryHealthPercent;
            if (!float.IsNaN(health) && !float.IsInfinity(health))
                UpdatePhase(Math.Max(0f, Math.Min(1f, health)));
        }

        public override void Notify_PawnPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            base.Notify_PawnPostApplyDamage(dinfo, totalDamageDealt);
            RefreshPhase();
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            RefreshPhase();
            if (parent == null || Pawn == null || Pawn.Dead || Pawn.health == null) return;

            Hediff_MissingPart missing = null;
            foreach (Hediff_MissingPart part in Pawn.health.hediffSet.GetMissingPartsCommonAncestors())
            {
                missing = part;
                break;
            }
            if (missing == null)
            {
                regenerationTicks = 0;
                return;
            }
            HediffCompProperties_SwarmBossCorePhase settings = props as HediffCompProperties_SwarmBossCorePhase;
            int interval = settings == null ? 60000 : Math.Max(1, settings.regenerationIntervalTicks);
            if (regenerationTicks < interval) regenerationTicks++;
            if (regenerationTicks >= interval)
            {
                Pawn.health.RestorePart(missing.Part);
                regenerationTicks = 0;
                RefreshPhase();
            }
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref phase, "INH_SwarmBossCore_Phase", 1);
            Scribe_Values.Look(ref regenerationTicks, "INH_SwarmBossCore_RegenerationTicks", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                phase = Math.Max(1, Math.Min(4, phase));
                regenerationTicks = Math.Max(0, regenerationTicks);
            }
        }
    }
}
