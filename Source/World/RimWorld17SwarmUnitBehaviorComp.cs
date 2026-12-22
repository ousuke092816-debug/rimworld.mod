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
    public sealed class CompProperties_SwarmUnitBehavior : CompProperties
    {
        public string role = "Glider";
        public string projectileDefName;
        public float rangedRange = 20f;
        public int abilityIntervalTicks = 150;
        public float auraRadius = 7f;
        public float healAmount = 4.5f;
        public int maxSpawns = 4;

        public CompProperties_SwarmUnitBehavior()
        {
            compClass = typeof(CompSwarmUnitBehavior);
        }
    }

    public sealed class CompSwarmUnitBehavior : ThingComp
    {
        private int cooldownTicks;
        private int spawnedCount;
        private int trailTick;
        private int postureTick;
        private bool announcedRush;

        public CompProperties_SwarmUnitBehavior Props
        {
            get { return (CompProperties_SwarmUnitBehavior)props; }
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (!respawningAfterLoad && cooldownTicks <= 0)
            {
                string role = Props.role ?? "";
                if (role == "GreatReductionBed") cooldownTicks = 120;
                else if (role == "PressureSpitter") cooldownTicks = 18;
                else if (role == "NodeCommander") cooldownTicks = 24;
                else if (role == "MembraneShield") cooldownTicks = 28;
                else if (role == "Carrier") cooldownTicks = 32;
                else if (role == "Glider") cooldownTicks = 12;
                else cooldownTicks = 45;
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref cooldownTicks, "inhSwarmCd", 0);
            Scribe_Values.Look(ref spawnedCount, "inhSwarmSpawned", 0);
        }

        private static void PlaySwarmSound(string soundDefName, Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || string.IsNullOrEmpty(soundDefName)) return;
            SoundDef sd = DefDatabase<SoundDef>.GetNamedSilentFail(soundDefName);
            if (sd == null) return;
            try
            {
                sd.PlayOneShot(SoundInfo.InMap(new TargetInfo(pawn.Position, pawn.Map, false), MaintenanceType.None));
            }
            catch { }
        }

        private static void SpawnStaticFleck(string fleckDefName, Vector3 pos, Map map, float scale)
        {
            if (map == null || string.IsNullOrEmpty(fleckDefName)) return;
            FleckDef fd = DefDatabase<FleckDef>.GetNamedSilentFail(fleckDefName);
            if (fd == null) return;
            try
            {
                FleckMaker.Static(pos, map, fd, scale);
            }
            catch { }
        }

        private static void ShowCueText(Vector3 pos, Map map, string text, Color color, float duration)
        {
            if (map == null || string.IsNullOrEmpty(text)) return;
            try
            {
                MoteMaker.ThrowText(pos + new Vector3(0f, 0f, 0.45f), map, text, color, duration);
            }
            catch { }
        }

        // Reduction Swarm organisms NEVER flee or panic-retreat even when allies fall!
        private void EnforceNoFlee(Pawn pawn)
        {
            if (pawn.InMentalState && pawn.MentalStateDef == MentalStateDefOf.PanicFlee)
            {
                try { pawn.MentalState.RecoverFromState(); } catch { }
            }
            if (pawn.jobs != null && pawn.CurJobDef != null &&
                (pawn.CurJobDef == JobDefOf.Flee || pawn.CurJobDef == JobDefOf.FleeAndCower))
            {
                try { pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, true); } catch { }
            }
            Lord lord = pawn.GetLord();
            if (lord != null && lord.CurLordToil is LordToil_PanicFlee && pawn.Faction != null)
            {
                try
                {
                    var survivors = new List<Pawn>();
                    if (lord.ownedPawns != null)
                    {
                        for (int i = 0; i < lord.ownedPawns.Count; i++)
                        {
                            Pawn op = lord.ownedPawns[i];
                            if (op != null && !op.Dead && op.Spawned) survivors.Add(op);
                        }
                    }
                    pawn.Map.lordManager.RemoveLord(lord);
                    if (survivors.Count > 0)
                    {
                        LordMaker.MakeNewLord(pawn.Faction,
                            new LordJob_AssaultColony(pawn.Faction, false, false, false, false, false),
                            pawn.Map, survivors);
                    }
                }
                catch { }
            }
        }

        // Maintain proper tactical standoff distance for ranged & support Swarm units
        private void MaintainTacticalPosition(Pawn pawn, string role)
        {
            if (pawn.jobs == null) return;

            if (role == "PressureSpitter")
            {
                float maxRange = Props.rangedRange > 4f ? Props.rangedRange - 0.5f : 21.5f;
                Pawn target = FindNearestHostile(pawn, maxRange, true);
                if (target == null) return;

                float dist = pawn.Position.DistanceTo(target.Position);
                if (dist < 9.5f)
                {
                    // Kite backward if an enemy closes too near!
                    if (pawn.CurJobDef != JobDefOf.Goto)
                    {
                        IntVec3 kiteCell;
                        if (TryFindKiteCell(pawn, target, out kiteCell))
                        {
                            Job j = JobMaker.MakeJob(JobDefOf.Goto, kiteCell);
                            j.locomotionUrgency = LocomotionUrgency.Sprint;
                            pawn.jobs.StartJob(j, JobCondition.InterruptForced, null, false, true);
                            return;
                        }
                    }
                    else
                    {
                        return;
                    }
                }

                // Hold standoff position in [9.5 .. 21.5] tiles and shoot instead of rushing into melee!
                if (pawn.pather != null && pawn.pather.Moving)
                    pawn.pather.StopDead();
                if (pawn.CurJobDef != JobDefOf.Wait_Combat)
                {
                    Job hold = JobMaker.MakeJob(JobDefOf.Wait_Combat, 40);
                    pawn.jobs.StartJob(hold, JobCondition.InterruptForced, null, false, true);
                }
                FaceToward(pawn, target.Position);
            }
            else if (role == "NodeCommander")
            {
                float maxRange = Props.rangedRange > 4f ? Props.rangedRange - 0.5f : 18.5f;
                Pawn target = FindNearestHostile(pawn, maxRange, true);
                if (target == null) return;
                float dist = pawn.Position.DistanceTo(target.Position);
                // Hold mid-range while firing resonance pulses & buffing front-line allies (only melee if enemy < 5 tiles)
                if (dist >= 5.5f)
                {
                    if (pawn.pather != null && pawn.pather.Moving)
                        pawn.pather.StopDead();
                    if (pawn.CurJobDef != JobDefOf.Wait_Combat)
                    {
                        Job hold = JobMaker.MakeJob(JobDefOf.Wait_Combat, 40);
                        pawn.jobs.StartJob(hold, JobCondition.InterruptForced, null, false, true);
                    }
                    FaceToward(pawn, target.Position);
                }
            }
            else if (role == "Carrier")
            {
                // Support healer holds behind front line while allied combat Swarm units are still alive
                if (!HasOtherFrontlineAlly(pawn)) return;
                Pawn target = FindNearestHostile(pawn, 16f, true);
                if (target == null) return;
                float dist = pawn.Position.DistanceTo(target.Position);
                if (dist >= 7.5f)
                {
                    if (pawn.pather != null && pawn.pather.Moving)
                        pawn.pather.StopDead();
                    if (pawn.CurJobDef != JobDefOf.Wait_Combat)
                    {
                        Job hold = JobMaker.MakeJob(JobDefOf.Wait_Combat, 40);
                        pawn.jobs.StartJob(hold, JobCondition.InterruptForced, null, false, true);
                    }
                    FaceToward(pawn, target.Position);
                }
            }
        }

        private static void FaceToward(Pawn pawn, IntVec3 targetPos)
        {
            int dx = targetPos.x - pawn.Position.x;
            int dz = targetPos.z - pawn.Position.z;
            if (Math.Abs(dx) >= Math.Abs(dz))
                pawn.Rotation = dx >= 0 ? Rot4.East : Rot4.West;
            else
                pawn.Rotation = dz >= 0 ? Rot4.North : Rot4.South;
        }

        private static bool TryFindKiteCell(Pawn self, Pawn threat, out IntVec3 bestCell)
        {
            bestCell = self.Position;
            Map map = self.Map;
            if (map == null) return false;
            Vector3 away = (self.Position - threat.Position).ToVector3();
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.right;
            away.Normalize();

            float bestScore = self.Position.DistanceTo(threat.Position) + 1.2f;
            bool found = false;
            for (int step = 5; step >= 3; step--)
            {
                IntVec3 probe = self.Position + new IntVec3(Mathf.RoundToInt(away.x * step), 0, Mathf.RoundToInt(away.z * step));
                for (int dz = -2; dz <= 2; dz++)
                {
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        IntVec3 c = new IntVec3(probe.x + dx, 0, probe.z + dz);
                        if (!c.InBounds(map) || !c.Standable(map)) continue;
                        if (c.GetEdifice(map) != null) continue;
                        float d = c.DistanceTo(threat.Position);
                        if (d > bestScore && d <= 20f && GenSight.LineOfSight(c, threat.Position, map))
                        {
                            bestScore = d;
                            bestCell = c;
                            found = true;
                        }
                    }
                }
                if (found) break;
            }
            return found;
        }

        private bool HasOtherFrontlineAlly(Pawn self)
        {
            Map map = self.Map;
            if (map == null || map.mapPawns == null) return false;
            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn a = pawns[i];
                if (a == null || a == self || a.Dead || a.Downed || !a.Spawned) continue;
                if (a.Faction != self.Faction) continue;
                CompSwarmUnitBehavior comp = a.TryGetComp<CompSwarmUnitBehavior>();
                if (comp == null) continue;
                string r = comp.Props.role ?? "";
                if (r != "Carrier" && r != "GreatReductionBed") return true;
            }
            return false;
        }

        public override void CompTick()
        {
            base.CompTick();
            Pawn pawn = parent as Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Downed || pawn.Map == null)
                return;

            string role = Props.role ?? "";

            // GreatReductionBed is an anchored brood mother: keep immobile on map!
            if (role == "GreatReductionBed")
            {
                if (pawn.pather != null && pawn.pather.Moving)
                    pawn.pather.StopDead();
            }

            // Periodic no-flee + tactical standoff control (every 8 ticks -> ultra-lightweight & responsive)
            postureTick++;
            if (postureTick % 8 == 0)
            {
                EnforceNoFlee(pawn);
                if (role == "PressureSpitter" || role == "NodeCommander" || role == "Carrier")
                {
                    MaintainTacticalPosition(pawn, role);
                }
            }

            // Glider high-speed dash trail when charging toward a hostile
            if (role == "Glider" && pawn.pather != null && pawn.pather.Moving)
            {
                trailTick++;
                if (trailTick % 14 == 0)
                {
                    SpawnStaticFleck("INH_Fleck_SwarmDashTrail", pawn.DrawPos, pawn.Map, 1.15f);
                }
            }

            if (cooldownTicks > 0)
            {
                cooldownTicks--;
                return;
            }

            // Evaluate role-specific combat behavior + VFX + Audio
            if (role == "Glider")
            {
                TryGliderRushCue(pawn);
            }
            else if (role == "PressureSpitter")
            {
                TryFireRangedVolley(pawn, role);
            }
            else if (role == "NodeCommander")
            {
                TryFireRangedVolley(pawn, role);
                TryCommandAura(pawn);
            }
            else if (role == "Carrier")
            {
                TryHealNearbySwarm(pawn);
            }
            else if (role == "MembraneShield")
            {
                TryShieldStabilize(pawn);
            }
            else if (role == "HardenedShell" || role == "Ingestor")
            {
                TryMeleeVanguardCue(pawn, role);
            }
            else if (role == "GreatReductionBed")
            {
                TrySpawnReinforcement(pawn);
            }

            cooldownTicks = Math.Max(60, Props.abilityIntervalTicks);
        }

        private Pawn FindNearestHostile(Pawn self, float maxRange, bool requireLos)
        {
            Map map = self.Map;
            if (map == null || map.mapPawns == null) return null;
            var pawns = map.mapPawns.AllPawnsSpawned;
            Pawn best = null;
            float bestDistSq = maxRange * maxRange;
            IntVec3 pos = self.Position;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn other = pawns[i];
                if (other == null || other == self || other.Dead || other.Downed || !other.Spawned) continue;
                if (!self.HostileTo(other)) continue;
                float dSq = pos.DistanceToSquared(other.Position);
                if (dSq > bestDistSq) continue;
                if (requireLos && !GenSight.LineOfSight(pos, other.Position, map)) continue;
                bestDistSq = dSq;
                best = other;
            }
            return best;
        }

        private void TryGliderRushCue(Pawn self)
        {
            Pawn threat = FindNearestHostile(self, 24f, false);
            if (threat == null) return;
            SpawnStaticFleck("INH_Fleck_SwarmDashTrail", self.DrawPos, self.Map, 1.55f);
            PlaySwarmSound("INH_Sound_Swarm_GliderRush", self);
            if (!announcedRush)
            {
                announcedRush = true;
                ShowCueText(self.DrawPos, self.Map, "高速強襲！", new Color(0.55f, 0.96f, 1.0f), 1.8f);
            }
        }

        private void TryMeleeVanguardCue(Pawn self, string role)
        {
            Pawn threat = FindNearestHostile(self, 8f, false);
            if (threat == null) return;
            if (role == "HardenedShell")
            {
                SpawnStaticFleck("INH_Fleck_SwarmShieldHex", self.DrawPos, self.Map, 1.45f);
                PlaySwarmSound("INH_Sound_Swarm_Shield", self);
                ShowCueText(self.DrawPos, self.Map, "重殻突貫", new Color(0.95f, 0.85f, 0.55f), 1.6f);
            }
            else
            {
                FleckMaker.ThrowMicroSparks(self.DrawPos, self.Map);
                PlaySwarmSound("INH_Sound_Swarm_Impact", self);
                ShowCueText(self.DrawPos, self.Map, "破砕咬合", new Color(0.95f, 0.72f, 0.45f), 1.4f);
            }
        }

        private void TryFireRangedVolley(Pawn self, string role)
        {
            if (string.IsNullOrEmpty(Props.projectileDefName)) return;
            ThingDef projDef = DefDatabase<ThingDef>.GetNamedSilentFail(Props.projectileDefName);
            if (projDef == null) return;

            Pawn target = FindNearestHostile(self, Props.rangedRange, true);
            if (target == null) return;

            FaceToward(self, target.Position);

            try
            {
                Projectile proj = (Projectile)GenSpawn.Spawn(projDef, self.Position, self.Map);
                if (proj != null)
                {
                    proj.Launch(self, self.DrawPos, new LocalTargetInfo(target), new LocalTargetInfo(target), ProjectileHitFlags.IntendedTarget);
                    if (role == "NodeCommander")
                    {
                        SpawnStaticFleck("INH_Fleck_SwarmMuzzleGold", self.DrawPos, self.Map, 2.1f);
                        PlaySwarmSound("INH_Sound_Swarm_Resonance", self);
                        ShowCueText(self.DrawPos, self.Map, "共鳴弾！", new Color(0.98f, 0.90f, 0.48f), 1.6f);
                    }
                    else
                    {
                        SpawnStaticFleck("INH_Fleck_SwarmMuzzleCyan", self.DrawPos, self.Map, 1.85f);
                        PlaySwarmSound("INH_Sound_Swarm_Spit", self);
                        ShowCueText(self.DrawPos, self.Map, "圧射！", new Color(0.48f, 0.95f, 1.0f), 1.5f);
                    }
                    FleckMaker.ThrowMicroSparks(self.DrawPos, self.Map);
                }
            }
            catch { }
        }

        private void TryHealNearbySwarm(Pawn self)
        {
            Map map = self.Map;
            if (map == null || map.mapPawns == null) return;
            var pawns = map.mapPawns.AllPawnsSpawned;
            float rSq = Props.auraRadius * Props.auraRadius;
            int healed = 0;
            bool inCombat = FindNearestHostile(self, 28f, false) != null;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn ally = pawns[i];
                if (ally == null || ally.Dead || !ally.Spawned || ally.Faction != self.Faction) continue;
                if (self.Position.DistanceToSquared(ally.Position) > rSq) continue;
                if (ally.health == null || ally.health.hediffSet == null) continue;
                var hediffs = ally.health.hediffSet.hediffs;
                for (int h = hediffs.Count - 1; h >= 0; h--)
                {
                    Hediff_Injury inj = hediffs[h] as Hediff_Injury;
                    if (inj != null && inj.Severity > 0f)
                    {
                        inj.Heal(Props.healAmount);
                        healed++;
                        try { FleckMaker.ThrowMetaIcon(ally.Position, map, FleckDefOf.HealingCross); } catch { }
                        SpawnStaticFleck("INH_Fleck_SwarmHealMist", ally.DrawPos, map, 1.6f);
                        ShowCueText(ally.DrawPos, map, "+回復", new Color(0.45f, 1.0f, 0.68f), 1.4f);
                        break;
                    }
                }
                if (healed >= 4) break;
            }
            if (healed > 0 || inCombat)
            {
                SpawnStaticFleck("INH_Fleck_SwarmHealMist", self.DrawPos, map, 3.6f);
                PlaySwarmSound("INH_Sound_Swarm_HealMist", self);
                ShowCueText(self.DrawPos, map, healed > 0 ? "治癒霧！" : "治癒霧展開", new Color(0.42f, 0.98f, 0.72f), 1.8f);
            }
        }

        private void TryCommandAura(Pawn self)
        {
            Map map = self.Map;
            HediffDef surgeDef = DefDatabase<HediffDef>.GetNamedSilentFail("INH_Hediff_SwarmCommandSurge");
            if (map == null || surgeDef == null || map.mapPawns == null) return;
            if (FindNearestHostile(self, 34f, false) == null) return;
            var pawns = map.mapPawns.AllPawnsSpawned;
            float rSq = Props.auraRadius * Props.auraRadius;
            int buffed = 0;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn ally = pawns[i];
                if (ally == null || ally == self || ally.Dead || ally.Downed || !ally.Spawned) continue;
                if (ally.Faction != self.Faction) continue;
                if (self.Position.DistanceToSquared(ally.Position) > rSq) continue;
                if (ally.health == null) continue;
                Hediff existing = ally.health.hediffSet.GetFirstHediffOfDef(surgeDef);
                if (existing != null) existing.Severity = 1f;
                else ally.health.AddHediff(surgeDef);
                SpawnStaticFleck("INH_Fleck_SwarmMuzzleGold", ally.DrawPos, map, 1.3f);
                ShowCueText(ally.DrawPos, map, "加速+", new Color(1.0f, 0.92f, 0.52f), 1.3f);
                buffed++;
            }
            if (buffed > 0)
            {
                SpawnStaticFleck("INH_Fleck_SwarmCommandRing", self.DrawPos, map, 2.2f);
                PlaySwarmSound("INH_Sound_Swarm_CommandAura", self);
                ShowCueText(self.DrawPos, map, "共鳴鼓舞！", new Color(0.55f, 0.98f, 0.92f), 2.0f);
                try { FleckMaker.ThrowLightningGlow(self.DrawPos, map, 1.8f); } catch { }
            }
        }

        private void TryShieldStabilize(Pawn self)
        {
            bool repaired = false;
            if (self.health != null && self.health.hediffSet != null)
            {
                var hediffs = self.health.hediffSet.hediffs;
                for (int i = hediffs.Count - 1; i >= 0; i--)
                {
                    Hediff_Injury inj = hediffs[i] as Hediff_Injury;
                    if (inj != null && inj.Severity > 0f)
                    {
                        inj.Heal(Props.healAmount > 0f ? Props.healAmount : 2.0f);
                        repaired = true;
                        break;
                    }
                }
            }
            if (repaired || FindNearestHostile(self, 24f, false) != null)
            {
                SpawnStaticFleck("INH_Fleck_SwarmShieldHex", self.DrawPos, self.Map, 2.25f);
                PlaySwarmSound("INH_Sound_Swarm_Shield", self);
                ShowCueText(self.DrawPos, self.Map, repaired ? "障壁再生！" : "多層膜展開", new Color(0.52f, 0.90f, 1.0f), 1.6f);
            }
        }

        private void TrySpawnReinforcement(Pawn self)
        {
            if (spawnedCount >= Props.maxSpawns) return;
            Pawn threat = FindNearestHostile(self, 44f, false);
            if (threat == null) return;

            string kindName = (spawnedCount % 2 == 0) ? "INH_Swarm_Glider" : "INH_Swarm_Ingestor";
            PawnKindDef pk = DefDatabase<PawnKindDef>.GetNamedSilentFail(kindName);
            if (pk == null) return;

            IntVec3 spawnCell;
            if (!CellFinder.TryFindRandomCellNear(self.Position, self.Map, 3,
                delegate(IntVec3 cell) { return cell.InBounds(self.Map) && cell.Standable(self.Map); },
                out spawnCell))
            {
                spawnCell = self.Position;
            }

            try
            {
                Pawn child = PawnGenerator.GeneratePawn(pk, self.Faction);
                if (child == null) return;
                GenSpawn.Spawn(child, spawnCell, self.Map, Rot4.South);
                spawnedCount++;
                Lord lord = self.GetLord();
                if (lord != null) lord.AddPawn(child);
                else if (self.Faction != null)
                {
                    LordMaker.MakeNewLord(self.Faction, new LordJob_AssaultColony(self.Faction, false, false, false, false, false),
                        self.Map, new List<Pawn> { child });
                }
                SpawnStaticFleck("INH_Fleck_SwarmSpawnRing", self.DrawPos, self.Map, 2.8f);
                SpawnStaticFleck("INH_Fleck_SwarmMuzzleGold", child.DrawPos, self.Map, 2.0f);
                FleckMaker.ThrowDustPuffThick(child.DrawPos, self.Map, 2.2f, new Color(0.85f, 0.72f, 0.45f));
                PlaySwarmSound("INH_Sound_Swarm_Spawn", self);
                ShowCueText(self.DrawPos, self.Map, "増援産出！", new Color(1.0f, 0.68f, 0.35f), 2.2f);
                FleckMaker.ThrowLightningGlow(self.DrawPos, self.Map, 2.2f);
            }
            catch { }
        }
    }
}
