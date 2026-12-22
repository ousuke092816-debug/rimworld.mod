using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace Inheritance.Core
{
    public sealed class CompProperties_WonderAura : CompProperties
    {
        public string hediffDefName;
        public bool requiresPower = false;

        public CompProperties_WonderAura() { compClass = typeof(CompWonderAura); }
    }

    public sealed class CompWonderAura : ThingComp
    {
        private CompProperties_WonderAura Props { get { return (CompProperties_WonderAura)props; } }

        // Buildings with other ticking comps may need a Normal ticker instead of Rare.
        public override void CompTick()
        {
            if (parent != null && Current.Game != null && Find.TickManager != null &&
                parent.IsHashIntervalTick(GenTicks.TickRareInterval)) ApplyAura();
        }

        public override void CompTickRare()
        {
            ApplyAura();
        }

        private void ApplyAura()
        {
            if (parent == null || Props == null || !parent.Spawned || parent.Map == null || parent.Faction == null ||
                parent.Faction != Faction.OfPlayer || string.IsNullOrEmpty(Props.hediffDefName)) return;

            CompBreakdownable breakdown = parent.GetComp<CompBreakdownable>();
            if (breakdown != null && breakdown.BrokenDown) return;
            if (Props.requiresPower)
            {
                CompPowerTrader power = parent.GetComp<CompPowerTrader>();
                if (power == null || !power.PowerOn) return;
            }

            HediffDef aura = DefDatabase<HediffDef>.GetNamedSilentFail(Props.hediffDefName);
            RimWorld17Hediffs.RefreshColonists(parent.Map, aura);
        }
    }

    public sealed class GameCondition_BleachedSporeStorm : GameCondition
    {
        public override float SkyTargetLerpFactor(Map map)
        {
            return GameConditionUtility.LerpInOutValue(this, TransitionTicks, 0.7f);
        }

        public override SkyTarget? SkyTarget(Map map)
        {
            SkyColorSet colors = new SkyColorSet(new Color(0.70f, 0.90f, 0.96f),
                new Color(0.28f, 0.42f, 0.50f), new Color(0.85f, 0.97f, 1f), 0.82f);
            return new SkyTarget(0.75f, colors, 1f, 1f);
        }

        public override void GameConditionTick()
        {
            base.GameConditionTick();
            if (Current.Game == null || Find.TickManager == null || gameConditionManager == null) return;
            int elapsed = TicksPassed;
            if (elapsed <= 0 || elapsed % 15000 != 0) return;
            ThingDef shard = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Swarm_CrystalShard");
            if (shard == null || shard.category != ThingCategory.Item || shard.stackLimit <= 0) return;
            var maps = AffectedMaps;
            for (int i = 0; i < maps.Count; ++i)
            {
                Map map = maps[i];
                if (map != null && !map.Disposed && map.areaManager != null && map.terrainGrid != null &&
                    map.fogGrid != null && map.roofGrid != null) DropShards(map, shard);
            }
        }

        private void DropShards(Map map, ThingDef shard)
        {
            Area home = map.areaManager.Home;
            Predicate<IntVec3> safe = delegate(IntVec3 cell)
            {
                if (!cell.InBounds(map) || (home != null && home[cell]) || cell.Roofed(map) ||
                    cell.Fogged(map) || !cell.Standable(map) || cell.GetFirstBuilding(map) != null ||
                    cell.GetFirstPawn(map) != null || cell.GetFirstItem(map) != null ||
                    cell.ContainsStaticFire(map)) return false;
                TerrainDef terrain = cell.GetTerrain(map);
                return terrain != null && !terrain.IsWater;
            };

            IntVec3 center;
            if (!CellFinder.TryFindRandomCell(map, safe, out center)) return;

            // Spawn only items. The impact is visual and cannot damage nearby structures.
            int count = Rand.RangeInclusive(12, 24);
            int placed = 0;
            int cells = GenRadial.NumCellsInRadius(5f);
            for (int i = 0; i < cells && placed < count; ++i)
            {
                IntVec3 cell = center + GenRadial.RadialPattern[i];
                if (!safe(cell)) continue;
                Thing stack = ThingMaker.MakeThing(shard);
                stack.stackCount = Math.Min(count - placed, shard.stackLimit);
                if (GenSpawn.Spawn(stack, cell, map) != null) placed += stack.stackCount;
            }
            if (placed == 0) return;
            SpeciesAbilityUtility.Feedback(map, center, FleckDefOf.ExplosionFlash, 3f);
            if (MessageTypeDefOf.NeutralEvent != null)
                Messages.Message(string.Format("{0}  {1} ×{2}", LabelCap, shard.LabelCap, placed),
                    new TargetInfo(center, map), MessageTypeDefOf.NeutralEvent, false);
        }
    }

    internal static class WeatherEffects
    {
        internal static void RefreshColonists(GameCondition condition, string hediffName)
        {
            if (Current.Game == null || Find.TickManager == null || condition.gameConditionManager == null ||
                condition.TicksPassed % 300 != 0) return;
            HediffDef buff = DefDatabase<HediffDef>.GetNamedSilentFail(hediffName);
            if (buff == null) return;
            var maps = condition.AffectedMaps;
            for (int i = 0; i < maps.Count; ++i) RimWorld17Hediffs.RefreshColonists(maps[i], buff);
        }
    }

    public sealed class GameCondition_MemoryMist : GameCondition
    {
        public override float SkyTargetLerpFactor(Map map)
        {
            return GameConditionUtility.LerpInOutValue(this, TransitionTicks, 0.6f);
        }

        public override SkyTarget? SkyTarget(Map map)
        {
            SkyColorSet colors = new SkyColorSet(new Color(0.95f, 0.88f, 0.72f),
                new Color(0.46f, 0.38f, 0.28f), new Color(1f, 0.94f, 0.80f), 0.9f);
            return new SkyTarget(0.85f, colors, 1f, 1f);
        }

        public override void GameConditionTick()
        {
            base.GameConditionTick();
            WeatherEffects.RefreshColonists(this, "INH_Hediff_MemoryMistBuff");
        }
    }

    public sealed class GameCondition_ForgeHeatwave : GameCondition
    {
        public override float TemperatureOffset()
        {
            return 14f;
        }

        public override void GameConditionTick()
        {
            base.GameConditionTick();
            WeatherEffects.RefreshColonists(this, "INH_Hediff_ForgeHeatwaveBuff");
        }
    }
}
