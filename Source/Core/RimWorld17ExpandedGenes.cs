using RimWorld;
using Verse;

namespace Inheritance.Core
{
    // The same timed effects can be supplied by multiple casters or aura sources.
    // Refresh the existing instance without repeating the health tracker's add events.
    internal static class RimWorld17Hediffs
    {
        internal static void Refresh(Pawn pawn, string name)
        {
            Refresh(pawn, DefDatabase<HediffDef>.GetNamedSilentFail(name));
        }

        internal static void Refresh(Pawn pawn, HediffDef def, bool fullSeverity = false)
        {
            if (def == null || pawn == null || pawn.health == null || pawn.Dead ||
                pawn.health.hediffSet == null) return;

            Hediff effect = pawn.health.GetOrAddHediff(def);
            if (effect == null) return;
            if (fullSeverity && effect.Severity != 1f) effect.Severity = 1f;
            HediffComp_Disappears timer = effect.TryGetComp<HediffComp_Disappears>();
            if (timer != null) timer.ResetElapsedTicks();
        }

        internal static void Remove(Pawn pawn, HediffDef def)
        {
            if (def == null || pawn == null || pawn.health == null || pawn.health.hediffSet == null) return;
            Hediff effect = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (effect != null) pawn.health.RemoveHediff(effect);
        }

        internal static void RefreshColonists(Map map, HediffDef def)
        {
            if (def == null || map == null || map.Disposed || map.mapPawns == null) return;
            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = pawns.Count - 1; i >= 0; --i)
            {
                Pawn pawn = pawns[i];
                if (pawn != null && pawn.IsColonist && pawn.Map == map) Refresh(pawn, def);
            }
        }
    }

    // Pawn_GeneTracker calls TickInterval only for active genes. Use its elapsed
    // delta, so a pawn on a reduced tick rate cannot skip the interval boundary.
    internal static class RimWorld17GeneTicks
    {
        internal static bool Due(Pawn pawn, int interval, int delta)
        {
            return Current.Game != null && Find.TickManager != null && pawn.IsHashIntervalTick(interval, delta) &&
                pawn.Spawned && pawn.Map != null && pawn.health != null && !pawn.Dead;
        }
    }

    public sealed class Gene_Photosynthesis : Gene
    {
        public override void TickInterval(int delta)
        {
            if (pawn == null || def == null) return;
            base.TickInterval(delta);
            if (!RimWorld17GeneTicks.Due(pawn, 250, delta) || pawn.needs == null ||
                pawn.needs.food == null) return;

            Map map = pawn.Map;
            if (map.glowGrid == null || pawn.Position.Roofed(map) ||
                map.glowGrid.GroundGlowAt(pawn.Position) < 0.5f) return;

            pawn.needs.food.CurLevel += 0.012f;
            RimWorld17Hediffs.Refresh(pawn, "INH_Hediff_PhotosynthesisGlow");
        }
    }

    public sealed class Gene_BattleAdrenaline : Gene
    {
        public override void TickInterval(int delta)
        {
            if (pawn == null || def == null) return;
            base.TickInterval(delta);
            if (!RimWorld17GeneTicks.Due(pawn, 120, delta)) return;
            if (pawn.Drafted || (pawn.health.summaryHealth != null &&
                pawn.health.summaryHealth.SummaryHealthPercent < 0.85f))
                RimWorld17Hediffs.Refresh(pawn, "INH_Hediff_BattleAdrenaline");
        }
    }

    public sealed class Gene_RegenMarrow : Gene
    {
        public override void TickInterval(int delta)
        {
            if (pawn == null || def == null) return;
            base.TickInterval(delta);
            if (!RimWorld17GeneTicks.Due(pawn, 300, delta) || pawn.Drafted ||
                pawn.health.hediffSet == null) return;

            var hediffs = pawn.health.hediffSet.hediffs;
            Hediff_Injury scar = null;
            for (int i = 0; i < hediffs.Count; ++i)
            {
                Hediff_Injury injury = hediffs[i] as Hediff_Injury;
                if (injury == null || injury.Severity <= 0f) continue;
                if (injury.Bleeding || !injury.IsPermanent())
                {
                    injury.Heal(1.5f);
                    return;
                }
                if (scar == null) scar = injury;
            }
            if (scar != null) scar.Heal(0.05f);
        }
    }

    public sealed class Gene_HaloResonance : Gene
    {
        public override void TickInterval(int delta)
        {
            if (pawn == null || def == null) return;
            base.TickInterval(delta);
            if (!RimWorld17GeneTicks.Due(pawn, 250, delta) || pawn.Downed || pawn.Faction == null) return;

            HediffDef aura = DefDatabase<HediffDef>.GetNamedSilentFail("INH_Hediff_HaloAura");
            Map map = pawn.Map;
            if (aura == null || map.mapPawns == null) return;
            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = pawns.Count - 1; i >= 0; --i)
            {
                Pawn other = pawns[i];
                if (other == null || other.health == null || other.Dead || other.Faction != pawn.Faction ||
                    other.Position.DistanceToSquared(pawn.Position) > 4.5f * 4.5f ||
                    other.RaceProps == null || !other.RaceProps.Humanlike || other.HostileTo(pawn)) continue;
                RimWorld17Hediffs.Refresh(other, aura);
            }
        }
    }

    public sealed class Gene_UnstableAdaptation : Gene
    {
        private static readonly string[] Adaptations =
        {
            "INH_Hediff_Adapt_Fury", "INH_Hediff_Adapt_Swift",
            "INH_Hediff_Adapt_Craft", "INH_Hediff_Adapt_Mend"
        };

        private int nextShiftTick;
        private int currentIndex = -1;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref nextShiftTick, "nextShiftTick", 0);
            Scribe_Values.Look(ref currentIndex, "currentIndex", -1);
        }

        public override void TickInterval(int delta)
        {
            if (pawn == null || def == null) return;
            base.TickInterval(delta);
            if (!RimWorld17GeneTicks.Due(pawn, 600, delta)) return;
            int now = Find.TickManager.TicksGame;
            if (now < nextShiftTick) return;

            ClearAdaptations();
            currentIndex = Rand.Range(0, Adaptations.Length);
            RimWorld17Hediffs.Refresh(pawn, Adaptations[currentIndex]);
            nextShiftTick = now + 60000;
        }

        public override void PostRemove()
        {
            ClearAdaptations();
            if (def != null && pawn != null) base.PostRemove();
        }

        private void ClearAdaptations()
        {
            for (int i = 0; i < Adaptations.Length; ++i)
                RimWorld17Hediffs.Remove(pawn, DefDatabase<HediffDef>.GetNamedSilentFail(Adaptations[i]));
        }
    }

    public sealed class Gene_EnvironmentScaling : Gene
    {
        public override void TickInterval(int delta)
        {
            if (pawn == null || def == null) return;
            base.TickInterval(delta);
            if (!RimWorld17GeneTicks.Due(pawn, 250, delta)) return;

            Map map = pawn.Map;
            IntVec3 cell = pawn.Position;
            string effect;
            bool active;
            switch (def.defName)
            {
                case "INH_Gene_CryoVitality":
                    effect = "INH_Hediff_CryoSurge";
                    active = pawn.AmbientTemperature <= 0f;
                    break;
                case "INH_Gene_ThermalSurge":
                    effect = "INH_Hediff_ThermalSurge";
                    active = pawn.AmbientTemperature >= 28f;
                    break;
                case "INH_Gene_HydroGlide":
                    effect = "INH_Hediff_HydroGlide";
                    TerrainDef terrain = map.terrainGrid == null ? null : cell.GetTerrain(map);
                    active = (map.weatherManager != null && map.weatherManager.RainRate > 0.1f) ||
                        (terrain != null && (terrain.IsWater || (terrain.defName != null &&
                        (terrain.defName.Contains("Marsh") || terrain.defName.Contains("Mud")))));
                    break;
                case "INH_Gene_SubterraneanFocus":
                    effect = "INH_Hediff_SubterraneanFocus";
                    active = cell.Roofed(map) || (map.glowGrid != null && map.glowGrid.GroundGlowAt(cell) < 0.35f);
                    break;
                case "INH_Gene_HighAltitudePoise":
                    effect = "INH_Hediff_HighAltitudePoise";
                    active = !cell.Roofed(map) && map.weatherManager != null && map.weatherManager.RainRate < 0.1f;
                    break;
                default:
                    return;
            }

            HediffDef status = DefDatabase<HediffDef>.GetNamedSilentFail(effect);
            if (active) RimWorld17Hediffs.Refresh(pawn, status);
            else RimWorld17Hediffs.Remove(pawn, status);
        }
    }
}
