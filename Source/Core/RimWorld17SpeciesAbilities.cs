using System;
using RimWorld;
using Verse;
using Verse.Sound;

namespace Inheritance.Core
{
    internal static class SpeciesAbilityUtility
    {
        internal static Pawn Caster(Ability ability)
        {
            Pawn pawn = ability == null ? null : ability.pawn;
            return pawn != null && pawn.Spawned && pawn.health != null && !pawn.Dead &&
                pawn.Map != null && pawn.Map.mapPawns != null ? pawn : null;
        }

        internal static bool OnMap(LocalTargetInfo target, Map map)
        {
            return target.IsValid && (!target.HasThing || target.Thing.Map == map) && target.Cell.InBounds(map);
        }

        internal static bool InRange(Pawn pawn, IntVec3 center, float radius)
        {
            return pawn != null && pawn.Spawned && pawn.health != null && !pawn.Dead &&
                pawn.Position.DistanceToSquared(center) <= radius * radius;
        }

        internal static bool Allied(Pawn caster, Pawn pawn)
        {
            if (pawn == caster) return true;
            if (caster.Faction == null || pawn.Faction == null) return false;
            if (caster.Faction == pawn.Faction) return true;
            FactionRelation relation = caster.Faction.RelationWith(pawn.Faction, true);
            return relation != null && relation.kind == FactionRelationKind.Ally;
        }

        internal static bool Enemy(Pawn caster, Pawn pawn)
        {
            return pawn != caster && pawn.HostileTo(caster) && !Allied(caster, pawn);
        }

        internal static void Feedback(Map map, IntVec3 cell, FleckDef fleck, float scale, string soundName = null)
        {
            if (map == null || !cell.InBounds(map)) return;
            // Rendering and audio can be unavailable independently in batch mode.
            if (fleck != null && map.flecks != null)
            {
                try { FleckMaker.Static(cell, map, fleck, scale); }
                catch (Exception) { }
            }

            if (string.IsNullOrEmpty(soundName)) return;
            SoundDef sound = DefDatabase<SoundDef>.GetNamedSilentFail(soundName);
            if (sound == null || sound.isUndefined || sound.sustain) return;
            try { sound.PlayOneShot(SoundInfo.InMap(new TargetInfo(cell, map))); }
            catch (Exception) { }
        }

        internal static bool CanLand(Pawn caster, LocalTargetInfo target, int range)
        {
            if (caster == null || !OnMap(target, caster.Map)) return false;
            Map map = caster.Map;
            IntVec3 cell = target.Cell;
            if (cell == caster.Position || caster.Position.DistanceToSquared(cell) > range * range ||
                !cell.Standable(map) || !cell.Walkable(map) || cell.Fogged(map) ||
                cell.GetFirstPawn(map) != null) return false;

            Building edifice = cell.GetEdifice(map);
            return (edifice == null || edifice.def.passability != Traversability.Impassable) &&
                GenSight.LineOfSight(caster.Position, cell, map);
        }

        internal static void Move(Pawn caster, IntVec3 destination, string buff, FleckDef fleck, string sound)
        {
            Map map = caster.Map;
            IntVec3 origin = caster.Position;
            caster.Position = destination;
            caster.Notify_Teleported(true, false);
            RimWorld17Hediffs.Refresh(caster, buff);
            Feedback(map, origin, fleck, 1.5f);
            Feedback(map, destination, fleck, 1.5f, sound);
        }

        // Snap the perpendicular to one of eight adjacent grid directions.
        internal static IntVec3 Perpendicular(IntVec3 from, IntVec3 to)
        {
            int dx = to.x - from.x;
            int dz = to.z - from.z;
            if (dx == 0 && dz == 0) return new IntVec3(1, 0, 0);
            int x = Math.Abs(dz) * 2 < Math.Abs(dx) ? 0 : -Math.Sign(dz);
            int z = Math.Abs(dx) * 2 < Math.Abs(dz) ? 0 : Math.Sign(dx);
            return new IntVec3(x, 0, z);
        }
    }

    public sealed class CompProperties_AbilityMemoryWeight : CompProperties_AbilityEffect
    {
        public CompProperties_AbilityMemoryWeight() { compClass = typeof(CompAbilityEffect_MemoryWeight); }
    }

    public sealed class CompAbilityEffect_MemoryWeight : CompAbilityEffect
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = SpeciesAbilityUtility.Caster(parent);
            if (caster == null || !SpeciesAbilityUtility.OnMap(target, caster.Map)) return;
            base.Apply(target, dest);
            Map map = caster.Map;
            IntVec3 center = target.Cell;
            HediffDef debuff = DefDatabase<HediffDef>.GetNamedSilentFail("INH_Hediff_MemoryWeightDebuff");
            HediffDef buff = DefDatabase<HediffDef>.GetNamedSilentFail("INH_Hediff_MemoryWeightBuff");
            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = pawns.Count - 1; i >= 0; --i)
            {
                Pawn pawn = pawns[i];
                if (SpeciesAbilityUtility.InRange(pawn, center, 5.5f) && SpeciesAbilityUtility.Enemy(caster, pawn))
                    RimWorld17Hediffs.Refresh(pawn, debuff, true);
                else if (SpeciesAbilityUtility.InRange(pawn, caster.Position, 5.5f) && SpeciesAbilityUtility.Allied(caster, pawn))
                    RimWorld17Hediffs.Refresh(pawn, buff, true);
            }
            SpeciesAbilityUtility.Feedback(map, center, FleckDefOf.PsycastAreaEffect, 5.5f, "INH_Sfx_Ability_MemoryWeight");
        }
    }

    public sealed class CompProperties_AbilityRootMend : CompProperties_AbilityEffect
    {
        public CompProperties_AbilityRootMend() { compClass = typeof(CompAbilityEffect_RootMend); }
    }

    public sealed class CompAbilityEffect_RootMend : CompAbilityEffect
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = SpeciesAbilityUtility.Caster(parent);
            if (caster == null) return;
            Map map = caster.Map;
            if (!SpeciesAbilityUtility.OnMap(target, map)) target = caster;
            base.Apply(target, dest);
            IntVec3 center = target.Cell;
            HediffDef buff = DefDatabase<HediffDef>.GetNamedSilentFail("INH_Hediff_RootMendBuff");
            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = pawns.Count - 1; i >= 0; --i)
            {
                Pawn pawn = pawns[i];
                if (!SpeciesAbilityUtility.InRange(pawn, center, 6f) || pawn.health.hediffSet == null) continue;
                if (pawn != caster && (caster.Faction == null || pawn.Faction != caster.Faction) &&
                    pawn.HostileTo(caster)) continue;

                var hediffs = pawn.health.hediffSet.hediffs;
                for (int j = hediffs.Count - 1; j >= 0; --j)
                {
                    Hediff_Injury injury = hediffs[j] as Hediff_Injury;
                    if (injury != null && injury.Bleeding) injury.Tended(0.75f, 1f);
                }
                RimWorld17Hediffs.Refresh(pawn, buff);
            }
            SpeciesAbilityUtility.Feedback(map, center, FleckDefOf.PsycastAreaEffect, 6f, "INH_Sfx_Ability_RootMend");
        }
    }

    public sealed class CompProperties_AbilityForgeOverdrive : CompProperties_AbilityEffect
    {
        public CompProperties_AbilityForgeOverdrive() { compClass = typeof(CompAbilityEffect_ForgeOverdrive); }
    }

    public sealed class CompAbilityEffect_ForgeOverdrive : CompAbilityEffect
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = SpeciesAbilityUtility.Caster(parent);
            if (caster == null) return;
            base.Apply(caster, dest);
            Map map = caster.Map;
            IntVec3 center = caster.Position;
            RimWorld17Hediffs.Refresh(caster, "INH_Hediff_ForgeOverdrive");

            // Direct damage only. A map explosion would also hit bystanders.
            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = pawns.Count - 1; i >= 0; --i)
            {
                Pawn pawn = pawns[i];
                if (SpeciesAbilityUtility.InRange(pawn, center, 4.5f) && SpeciesAbilityUtility.Enemy(caster, pawn))
                    pawn.TakeDamage(new DamageInfo(DamageDefOf.Flame, 14f, 0.35f, -1f, caster));
            }
            SpeciesAbilityUtility.Feedback(map, center, FleckDefOf.ExplosionFlash, 4.5f, "INH_Sfx_Ability_ForgeOverdrive");
        }
    }

    public sealed class CompProperties_AbilityFrostBastion : CompProperties_AbilityEffect
    {
        public CompProperties_AbilityFrostBastion() { compClass = typeof(CompAbilityEffect_FrostBastion); }
    }

    public sealed class CompAbilityEffect_FrostBastion : CompAbilityEffect
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = SpeciesAbilityUtility.Caster(parent);
            if (caster == null || !SpeciesAbilityUtility.OnMap(target, caster.Map)) return;
            base.Apply(target, dest);
            Map map = caster.Map;
            IntVec3 center = target.Cell;
            ThingDef wall = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Building_FrostWallTemp");
            if (wall != null)
            {
                IntVec3 step = SpeciesAbilityUtility.Perpendicular(caster.Position, center);
                for (int offset = -1; offset <= 1; ++offset)
                {
                    IntVec3 cell = center + step * offset;
                    if (cell.InBounds(map) && cell.Standable(map) && cell.GetFirstBuilding(map) == null &&
                        cell.GetFirstPawn(map) == null && cell.GetFirstItem(map) == null &&
                        GenSpawn.CanSpawnAt(wall, cell, map, Rot4.North, false) &&
                        !GenSpawn.WouldWipeAnythingWith(cell, Rot4.North, wall, map, delegate { return true; }))
                        GenSpawn.Spawn(wall, cell, map, Rot4.North);
                }
            }

            HediffDef slow = DefDatabase<HediffDef>.GetNamedSilentFail("INH_Hediff_FrostSlow");
            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = pawns.Count - 1; i >= 0; --i)
            {
                Pawn pawn = pawns[i];
                if (SpeciesAbilityUtility.InRange(pawn, center, 4.5f) && SpeciesAbilityUtility.Enemy(caster, pawn))
                    RimWorld17Hediffs.Refresh(pawn, slow);
            }
            SpeciesAbilityUtility.Feedback(map, center, FleckDefOf.PsycastAreaEffect, 4.5f, "INH_Sfx_Ability_FrostBastion");
        }
    }

    public sealed class CompProperties_TimedDespawn : CompProperties
    {
        public int lifespanTicks = 1200;
        public CompProperties_TimedDespawn() { compClass = typeof(CompTimedDespawn); }
    }

    public sealed class CompTimedDespawn : ThingComp
    {
        private int ageTicks;
        private CompProperties_TimedDespawn Props { get { return (CompProperties_TimedDespawn)props; } }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref ageTicks, "ageTicks", 0);
        }

        public override void CompTick()
        {
            Advance(1);
        }

        public override void CompTickRare()
        {
            Advance(GenTicks.TickRareInterval);
        }

        private void Advance(int ticks)
        {
            if (parent == null || !parent.Spawned || parent.Destroyed) return;
            ageTicks += ticks;
            if (ageTicks < Props.lifespanTicks) return;
            SpeciesAbilityUtility.Feedback(parent.Map, parent.Position, FleckDefOf.DustPuff, 0.8f);
            parent.Destroy(DestroyMode.Vanish);
        }
    }

    public sealed class CompProperties_AbilityTideBlink : CompProperties_AbilityEffect
    {
        public CompProperties_AbilityTideBlink() { compClass = typeof(CompAbilityEffect_TideBlink); }
    }

    public sealed class CompAbilityEffect_TideBlink : CompAbilityEffect
    {
        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            return SpeciesAbilityUtility.CanLand(SpeciesAbilityUtility.Caster(parent), target, 14) &&
                base.Valid(target, throwMessages);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            if (!Valid(target, false)) return;
            base.Apply(target, dest);
            SpeciesAbilityUtility.Move(parent.pawn, target.Cell, "INH_Hediff_TideBlinkBuff",
                FleckDefOf.PsycastAreaEffect, "INH_Sfx_Ability_TideBlink");
        }
    }

    public sealed class CompProperties_AbilitySkyMark : CompProperties_AbilityEffect
    {
        public CompProperties_AbilitySkyMark() { compClass = typeof(CompAbilityEffect_SkyMark); }
    }

    public sealed class CompAbilityEffect_SkyMark : CompAbilityEffect
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = SpeciesAbilityUtility.Caster(parent);
            if (caster == null || !SpeciesAbilityUtility.OnMap(target, caster.Map)) return;
            base.Apply(target, dest);
            Map map = caster.Map;
            IntVec3 center = target.Cell;
            RimWorld17Hediffs.Refresh(caster, "INH_Hediff_SkyMarkFocus");
            Pawn enemy = target.Pawn;
            if (enemy == null || enemy.health == null || enemy.Dead || !SpeciesAbilityUtility.Enemy(caster, enemy))
            {
                enemy = null;
                int best = 3 * 3;
                var pawns = map.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < pawns.Count; ++i)
                {
                    Pawn pawn = pawns[i];
                    if (pawn == null || pawn.health == null || pawn.Dead) continue;
                    int distance = pawn.Position.DistanceToSquared(center);
                    if (distance > best || !SpeciesAbilityUtility.Enemy(caster, pawn)) continue;
                    enemy = pawn;
                    best = distance;
                }
            }
            if (enemy != null) RimWorld17Hediffs.Refresh(enemy, "INH_Hediff_SkyMarkLock");
            SpeciesAbilityUtility.Feedback(map, center, FleckDefOf.PsycastAreaEffect, 3f, "INH_Sfx_Ability_SkyMark");
        }
    }

    public sealed class CompProperties_AbilityFeatherGlide : CompProperties_AbilityEffect
    {
        public CompProperties_AbilityFeatherGlide() { compClass = typeof(CompAbilityEffect_FeatherGlide); }
    }

    public sealed class CompAbilityEffect_FeatherGlide : CompAbilityEffect
    {
        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            return SpeciesAbilityUtility.CanLand(SpeciesAbilityUtility.Caster(parent), target, 12) &&
                base.Valid(target, throwMessages);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            if (!Valid(target, false)) return;
            base.Apply(target, dest);
            SpeciesAbilityUtility.Move(parent.pawn, target.Cell, "INH_Hediff_FeatherGlideBuff", FleckDefOf.DustPuff, null);
        }
    }

    public sealed class RimWorld17NpcAbilityDirector : MapComponent
    {
        private int nextPawn;

        public RimWorld17NpcAbilityDirector(Map map) : base(map) { }

        public override void MapComponentTick()
        {
            if (Current.Game == null || Find.TickManager == null || Find.TickManager.TicksGame % 120 != 0 ||
                map == null || map.Disposed || map.mapPawns == null) return;

            // Continue after the last candidate so large raids share the two cast slots.
            var pawns = map.mapPawns.AllPawnsSpawned;
            int casts = 0;
            for (int remaining = pawns.Count; remaining > 0 && casts < 2 && pawns.Count > 0; --remaining)
            {
                if (nextPawn >= pawns.Count) nextPawn = 0;
                Pawn pawn = pawns[nextPawn++];
                if (pawn == null || pawn.abilities == null || pawn.mindState == null ||
                    pawn.mindState.enemyTarget == null || pawn.health == null || pawn.Dead || pawn.Downed ||
                    pawn.RaceProps == null || !pawn.RaceProps.Humanlike || pawn.IsColonistPlayerControlled ||
                    !pawn.Awake() || pawn.jobs == null || (pawn.CurJob != null && pawn.CurJob.ability != null) ||
                    pawn.jobs.jobQueue.Count != 0 || (pawn.stances != null && pawn.stances.stunner != null &&
                    pawn.stances.stunner.Stunned)) continue;

                Thing enemy = pawn.mindState.enemyTarget;
                Pawn enemyPawn = enemy as Pawn;
                if (!enemy.Spawned || enemy.Map != map || (enemyPawn != null && (enemyPawn.health == null || enemyPawn.Dead)) ||
                    pawn.Position.DistanceToSquared(enemy.Position) > 22 * 22 || !enemy.HostileTo(pawn)) continue;
                if (TryQueue(pawn, enemy)) ++casts;
            }
        }

        private static bool TryQueue(Pawn pawn, Thing enemy)
        {
            var abilities = pawn.abilities.AllAbilitiesForReading;
            for (int i = 0; i < abilities.Count; ++i)
            {
                Ability ability = abilities[i];
                if (ability == null || ability.def == null || ability.def.defName == null ||
                    !ability.def.defName.StartsWith("INH_Ability_", StringComparison.Ordinal) ||
                    ability.def.verbProperties == null || ability.def.verbProperties.targetParams == null ||
                    !ability.CanCast || ability.verb == null) continue;

                LocalTargetInfo target;
                switch (ability.def.defName)
                {
                    case "INH_Ability_RootMend":
                    case "INH_Ability_ForgeOverdrive":
                        target = pawn;
                        break;
                    case "INH_Ability_MemoryWeight":
                    case "INH_Ability_FrostBastion":
                    case "INH_Ability_SkyMark":
                        target = enemy;
                        TargetingParameters parameters = ability.verb.targetParams;
                        if (parameters != null && !parameters.CanTarget(target.ToTargetInfo(pawn.Map), ability.verb))
                        {
                            if (!parameters.canTargetLocations) continue;
                            target = enemy.Position;
                        }
                        break;
                    case "INH_Ability_TideBlink":
                    case "INH_Ability_FeatherGlide":
                        target = FindFlank(pawn, enemy.Position, ability);
                        break;
                    default:
                        continue;
                }

                if (!target.IsValid || !ability.verb.ValidateTarget(target, false) ||
                    !ability.CanApplyOn(target) || !ability.CanQueueCast) continue;
                ability.QueueCastingJob(target, LocalTargetInfo.Invalid);
                return true;
            }
            return false;
        }

        private static LocalTargetInfo FindFlank(Pawn pawn, IntVec3 enemy, Ability ability)
        {
            IntVec3 origin = pawn.Position;
            IntVec3 side = SpeciesAbilityUtility.Perpendicular(origin, enemy);
            // For distant enemies take a lateral step halfway along the approach.
            for (int pass = 0; pass < 2; ++pass)
            {
                IntVec3 anchor = pass == 0 ? enemy : new IntVec3((origin.x + enemy.x) / 2, 0, (origin.z + enemy.z) / 2);
                for (int distance = 4; distance >= 2; --distance)
                {
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        IntVec3 cell = anchor + side * (sign * distance);
                        if (cell.InBounds(pawn.Map) && ability.verb.ValidateTarget(cell, false) &&
                            GenSight.LineOfSight(cell, enemy, pawn.Map)) return cell;
                    }
                }
            }
            return LocalTargetInfo.Invalid;
        }
    }
}
