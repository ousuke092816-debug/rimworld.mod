using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // The model is an explicit snapshot: no routes or incidents are invented by the bridge.
    public sealed class RimWorld17BorderFrictionRuntimeBridge : WorldComponent
    {
        private string snapshot = String.Empty;
        private int worldDay = -1;
        private SphereBorderFrictionAndCorridorModel model;

        public RimWorld17BorderFrictionRuntimeBridge(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17BorderFrictionRuntimeBridge Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17BorderFrictionRuntimeBridge>(); }
        }

        public int WorldDay { get { return worldDay; } }
        public bool HasSnapshot { get { return model != null; } }

        public override void WorldComponentTick()
        {
            if (Find.TickManager != null && (worldDay < 0 || Find.TickManager.TicksGame % 2500 == 0)) worldDay = DayFromAbsoluteTicks(GenTicks.TicksAbs);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            // Persist the same absolute day used by PostLoadInit, even before the first poll.
            if (Scribe.mode == LoadSaveMode.Saving && Find.TickManager != null)
                worldDay = DayFromAbsoluteTicks(GenTicks.TicksAbs);
            Scribe_Values.Look(ref snapshot, "INH_BorderRt_Snapshot", String.Empty);
            Scribe_Values.Look(ref worldDay, "INH_BorderRt_WorldDay", -1);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (snapshot == null) snapshot = String.Empty;
                model = snapshot.Length == 0 ? null : SphereBorderFrictionAndCorridorModel.FromXml(snapshot);
                if (worldDay < -1) throw new InvalidOperationException("Invalid border runtime day.");
                if (Find.TickManager != null) worldDay = DayFromAbsoluteTicks(GenTicks.TicksAbs);
            }
        }

        public void SetModel(SphereBorderFrictionAndCorridorModel value)
        {
            if (value == null) throw new ArgumentNullException("value");
            string next = value.ToXml();
            SphereBorderFrictionAndCorridorModel verified = SphereBorderFrictionAndCorridorModel.FromXml(next);
            snapshot = next;
            model = verified;
            if (Find.TickManager != null) worldDay = DayFromAbsoluteTicks(GenTicks.TicksAbs);
        }

        public SphereBorderFrictionAndCorridorModel GetModel()
        {
            return model;
        }

        public long Supply(string from, string to)
        {
            if (model == null) throw new InvalidOperationException("No border snapshot has been configured.");
            return model.Supply(from, to);
        }

        public bool IsSupplyCut(string from, string to) { return Supply(from, to) == 0; }

        public static int DayFromAbsoluteTicks(int ticks)
        {
            if (ticks < 0) throw new ArgumentOutOfRangeException("ticks");
            return ticks / GenDate.TicksPerDay;
        }

        public static SphereBorderFrictionAndCorridorModel CreateModel(IEnumerable<string> dlcs, IEnumerable<SphereCorridor> corridors)
        {
            return new SphereBorderFrictionAndCorridorModel(dlcs, corridors);
        }

        public static long CalculateSupply(SphereBorderFrictionAndCorridorModel value, string from, string to)
        {
            if (value == null) throw new ArgumentNullException("value");
            return value.Supply(from, to);
        }

        public static SphereBorderFrictionAndCorridorModel ValidateSnapshot(string xml)
        {
            return SphereBorderFrictionAndCorridorModel.FromXml(xml);
        }
    }
}
