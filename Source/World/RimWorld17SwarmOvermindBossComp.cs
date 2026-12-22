using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using Verse.Sound;

namespace Inheritance.World
{
    public sealed class CompProperties_SwarmOvermindBoss : CompProperties
    {
        public CompProperties_SwarmOvermindBoss()
        {
            compClass = typeof(CompSwarmOvermindBoss);
        }
    }

    public sealed class CompSwarmOvermindBoss : ThingComp
    {
        private const int EscortLimit = 6;
        private static readonly string[] EliteKinds = {
            "INH_Swarm_NodeCommander", "INH_Swarm_MembraneShield", "INH_Swarm_PressureSpitter",
            "INH_Swarm_HardenedShell", "INH_Swarm_Glider"
        };
        private int pulseTicks;
        private int summonTicks;
        private int shieldCueTicks;
        private List<int> escortIds = new List<int>();

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref pulseTicks, "inhOvermindPulse", 0);
            Scribe_Values.Look(ref summonTicks, "inhOvermindSummon", 0);
            Scribe_Collections.Look(ref escortIds, "inhOvermindEscorts", LookMode.Value);
            if (escortIds == null) escortIds = new List<int>();
        }

        private static void Fleck(Pawn pawn, string name, string fallback, float scale)
        {
            FleckDef def = DefDatabase<FleckDef>.GetNamedSilentFail(name) ??
                DefDatabase<FleckDef>.GetNamedSilentFail(fallback);
            if (def != null) FleckMaker.Static(pawn.DrawPos, pawn.Map, def, scale);
        }

        private static void Cue(Pawn pawn, string text, Color color)
        {
            MoteMaker.ThrowText(pawn.DrawPos + new Vector3(0f, 0f, 0.45f), pawn.Map, text, color, 1.6f);
        }

        public override void PostPreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
        {
            base.PostPreApplyDamage(ref dinfo, out absorbed);
            Pawn pawn = parent as Pawn;
            if (absorbed || pawn == null || !pawn.Spawned || pawn.Dead || dinfo.Amount <= 0f) return;
            var cluster = RimWorld17SwarmHiveClusterComponent.Current;
            if (cluster == null) return;
            float ratio = cluster.Model.BossDamageReductionRatio();
            if (ratio <= 0f) return;
            float blocked = dinfo.Amount * ratio;
            dinfo.SetAmount(dinfo.Amount - blocked);
            if (shieldCueTicks > 0 || blocked < 5f) return;
            shieldCueTicks = 60;
            Fleck(pawn, "INH_Fleck_OvermindCrownShield", "INH_Fleck_SwarmShieldHex", 4.2f);
            Cue(pawn, (ReviewedContent.Japanese ? "王冠障壁 " : "Crown Shield ") +
                Mathf.RoundToInt(ratio * 100f) + "%", new Color(1f, 0.42f, 0.78f));
        }

        public override void CompTick()
        {
            base.CompTick();
            Pawn pawn = parent as Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Downed) return;
            if (shieldCueTicks > 0) shieldCueTicks--;
            if (pawn.IsHashIntervalTick(8)) EnforceNoFlee(pawn);

            pulseTicks++;
            summonTicks++;
            float health = pawn.health.summaryHealth.SummaryHealthPercent;
            int phase = health < 0.30f ? 3 : health <= 0.65f ? 2 : 1;
            if (phase >= 2 && pawn.IsHashIntervalTick(phase == 3 ? 55 : 95))
            {
                Fleck(pawn, "INH_Fleck_OvermindOverload", "INH_Fleck_SwarmCommandRing", phase == 3 ? 4.8f : 3.8f);
            }
            if (pulseTicks >= (phase == 3 ? 180 : 300))
            {
                pulseTicks = 0;
                Shockwave(pawn, phase);
            }
            if (summonTicks < 360 || !pawn.Spawned || pawn.Dead || pawn.Downed) return;
            var cluster = RimWorld17SwarmHiveClusterComponent.Current;
            int interval = cluster == null ? 660 : cluster.Model.BossReinforcementIntervalTicks();
            if (summonTicks < interval) return;
            summonTicks = 0;
            SummonEscorts(pawn);
        }

        private static void EnforceNoFlee(Pawn pawn)
        {
            if (pawn.InMentalState && pawn.MentalStateDef == MentalStateDefOf.PanicFlee)
                pawn.MentalState.RecoverFromState();
            if (pawn.jobs != null && (pawn.CurJobDef == JobDefOf.Flee || pawn.CurJobDef == JobDefOf.FleeAndCower))
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, true);

            Lord lord = pawn.GetLord();
            if (lord == null || !(lord.CurLordToil is LordToil_PanicFlee) || pawn.Faction == null) return;
            var survivors = new List<Pawn>();
            foreach (Pawn ally in lord.ownedPawns)
                if (ally != null && ally.Spawned && !ally.Dead) survivors.Add(ally);
            pawn.Map.lordManager.RemoveLord(lord);
            if (survivors.Count > 0)
                LordMaker.MakeNewLord(pawn.Faction,
                    new LordJob_AssaultColony(pawn.Faction, false, false, false, false, false),
                    pawn.Map, survivors);
        }

        private static void Shockwave(Pawn pawn, int phase)
        {
            Map map = pawn.Map;
            // Taking damage can despawn a target and reorder AllPawnsSpawned.
            var targets = new List<Pawn>();
            foreach (Pawn other in map.mapPawns.AllPawnsSpawned)
                if (other != pawn && !other.Dead && !other.Downed &&
                    pawn.Position.DistanceToSquared(other.Position) <= 7.5f * 7.5f && pawn.HostileTo(other))
                    targets.Add(other);

            Fleck(pawn, "INH_Fleck_OvermindShockwave", "INH_Fleck_SwarmCommandRing", 5.5f);
            Fleck(pawn, "INH_Fleck_OvermindOverload", "INH_Fleck_SwarmHealMist", 4.4f);
            SoundDef sound = DefDatabase<SoundDef>.GetNamedSilentFail("INH_Sound_Overmind_Shockwave") ??
                DefDatabase<SoundDef>.GetNamedSilentFail("INH_Sound_Swarm_CommandAura");
            if (sound != null)
                sound.PlayOneShot(SoundInfo.InMap(new TargetInfo(pawn.Position, map, false), MaintenanceType.None));
            Cue(pawn, ReviewedContent.Japanese ? "「原初還元王：共鳴衝撃波！」" : "Overmind — Resonance shockwave!",
                new Color(1f, 0.35f, 0.72f));

            float impact = phase == 1 ? 10f : phase == 2 ? 16f : 22f;
            foreach (Pawn target in targets)
                if (target.Map == map && !target.Dead && !target.Downed)
                    target.TakeDamage(new DamageInfo(DamageDefOf.Blunt, impact, 0.25f, -1f, pawn));
        }

        private void SummonEscorts(Pawn pawn)
        {
            if (pawn.Faction == null) return;
            Map map = pawn.Map;
            // Only this Overmind's summons occupy slots. The original royal guard is a separate force.
            var active = new List<int>(EscortLimit);
            foreach (Pawn ally in map.mapPawns.AllPawnsSpawned)
                if (!ally.Dead && ally.Faction == pawn.Faction && escortIds.Contains(ally.thingIDNumber))
                    active.Add(ally.thingIDNumber);
            escortIds = active;
            for (int i = 0; i < 2 && escortIds.Count < EscortLimit; i++)
            {
                IntVec3 cell;
                if (!CellFinder.TryFindRandomCellNear(pawn.Position, map, 5, delegate(IntVec3 c) {
                    return c.Standable(map) && c.GetFirstPawn(map) == null && !c.Fogged(map);
                }, out cell)) break;
                PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(EliteKinds.RandomElement());
                if (kind == null) continue;
                Pawn escort = PawnGenerator.GeneratePawn(kind, pawn.Faction);
                if (escort == null) continue;
                GenSpawn.Spawn(escort, cell, map, Rot4.Random);
                if (!escort.Spawned) continue;
                escortIds.Add(escort.thingIDNumber);
                Lord lord = pawn.GetLord();
                if (lord != null) lord.AddPawn(escort);
                else LordMaker.MakeNewLord(pawn.Faction,
                    new LordJob_AssaultColony(pawn.Faction, false, false, false, false, false),
                    map, new List<Pawn> { escort });
                FleckDef sigil = DefDatabase<FleckDef>.GetNamedSilentFail("INH_Fleck_OvermindSummonSigil");
                if (sigil != null) FleckMaker.Static(escort.DrawPos, map, sigil, 2.8f);
                else FleckMaker.ThrowLightningGlow(escort.DrawPos, map, 2.2f);
            }
            Fleck(pawn, "INH_Fleck_OvermindSummonSigil", "INH_Fleck_SwarmSpawnRing", 4.6f);
            SoundDef sumSnd = DefDatabase<SoundDef>.GetNamedSilentFail("INH_Sound_Overmind_Summon") ??
                DefDatabase<SoundDef>.GetNamedSilentFail("INH_Sound_Swarm_Spawn");
            if (sumSnd != null)
                sumSnd.PlayOneShot(SoundInfo.InMap(new TargetInfo(pawn.Position, map, false), MaintenanceType.None));
            Cue(pawn, ReviewedContent.Japanese ? "「原初還元王：精鋭護衛召喚！」" : "Overmind — Elite escorts summoned!",
                new Color(0.45f, 0.96f, 1f));
        }

        public override void Notify_Killed(Map map, DamageInfo? dinfo = null)
        {
            base.Notify_Killed(map, dinfo);
            Map m = parent.Map ?? map;
            if (m != null)
            {
                FleckDef sw = DefDatabase<FleckDef>.GetNamedSilentFail("INH_Fleck_OvermindShockwave");
                if (sw != null) FleckMaker.Static(parent.DrawPos, m, sw, 7.5f);
                SoundDef collapse = DefDatabase<SoundDef>.GetNamedSilentFail("INH_Sound_Overmind_Collapse");
                if (collapse != null)
                    collapse.PlayOneShot(SoundInfo.InMap(new TargetInfo(parent.Position, m, false), MaintenanceType.None));
            }
            var cluster = RimWorld17SwarmHiveClusterComponent.Current;
            // The pawn may already have despawned by the time the notification arrives.
            if (cluster != null) cluster.OnOvermindBossKilled(m);
        }
    }
}
