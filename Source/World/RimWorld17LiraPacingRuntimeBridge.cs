using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // This component tracks caller-selected pacing; it does not alter vanilla incidents.
    public sealed class RimWorld17LiraPacingRuntimeBridge : WorldComponent
    {
        private string savedState;
        private LiraNarrativeTensionPacingModel state;
        private bool invalidState;

        public RimWorld17LiraPacingRuntimeBridge(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17LiraPacingRuntimeBridge Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17LiraPacingRuntimeBridge>(); }
        }

        public LiraNarrativeTensionPacingModel State
        {
            get { Synchronize(); return state; }
        }

        public static LiraNarrativeTensionPacingModel CalculateAtDay(LiraNarrativeTensionPacingModel model, int day)
        {
            if (model == null) throw new ArgumentNullException("model");
            if (day < model.Day) throw new ArgumentOutOfRangeException("day");
            return model.Advance(day - model.Day);
        }

        public static LiraNarrativeTensionPacingModel CreateState(string scenario, int day, int tension,
            int risePerDay, int mercyDays, int cooldownRemaining, IEnumerable<string> dlcs)
        {
            return new LiraNarrativeTensionPacingModel(scenario, day, tension, risePerDay, mercyDays, cooldownRemaining, dlcs);
        }

        public static int DayFromTicks(int ticks)
        {
            if (ticks < 0) throw new ArgumentOutOfRangeException("ticks");
            return ticks / GenDate.TicksPerDay;
        }

        // Explicit initialization avoids assigning a scenario or balance policy to an existing save.
        public bool CanInitialize { get { return state == null && !invalidState && String.IsNullOrEmpty(savedState); } }

        public void Initialize(LiraNarrativeTensionPacingModel initial)
        {
            if (initial == null) throw new ArgumentNullException("initial");
            if (state != null || invalidState || !String.IsNullOrEmpty(savedState))
                throw new InvalidOperationException("Pacing state already exists or could not be loaded.");
            if (Find.TickManager != null && initial.Day > DayFromTicks(Find.TickManager.TicksGame))
                throw new ArgumentOutOfRangeException("initial");
            state = initial;
            Synchronize();
        }

        // Call only after a trial has actually occurred.
        public void RecordTrial()
        {
            Synchronize();
            if (state == null) throw new InvalidOperationException("Pacing is not initialized.");
            if (state.CooldownRemaining == 0) state = state.RecordTrial();
        }

        private void Synchronize()
        {
            if (state == null || Find.TickManager == null) return;
            int ticks = Find.TickManager.TicksGame;
            if (ticks < 0) return;
            int day = DayFromTicks(ticks);
            if (day > state.Day) state = CalculateAtDay(state, day);
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            if (Find.TickManager != null && Find.TickManager.TicksGame % GenDate.TicksPerDay == 0)
                Synchronize();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving && state != null)
            {
                Synchronize();
                savedState = LiraNarrativeTensionPacingXml.Serialize(state);
            }
            Scribe_Values.Look(ref savedState, "INH_LiraPace_State", null);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                state = null;
                invalidState = false;
                if (!String.IsNullOrEmpty(savedState))
                {
                    try { state = LiraNarrativeTensionPacingXml.Deserialize(savedState); }
                    catch (Exception ex)
                    {
                        invalidState = true;
                        Log.Error("Inheritance Lira pacing state could not be loaded: " + ex.Message);
                    }
                }
            }
        }
    }
}
