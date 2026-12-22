using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using Verse;

namespace Inheritance.World
{
    internal static class Settings722
    {
        public static int Preset
        {
            get
            {
                var controller = RimWorld17CampaignPresetAndBalanceController.TryGetCurrent();
                return controller == null || controller.Config == null ? 1 : (int)controller.Config.activePreset;
            }
        }
    }

    public sealed class LossMap722 : MapComponent
    {
        private long until;
        private List<int> ids = new List<int>();
        private List<long> ticks = new List<long>();
        public LossMap722(Map map) : base(map) { }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref until,"INH722_Until",0L);
            Scribe_Collections.Look(ref ids,"INH722_Ids",LookMode.Value);
            Scribe_Collections.Look(ref ticks,"INH722_Times",LookMode.Value);
            if (ids == null) ids = new List<int>();
            if (ticks == null) ticks = new List<long>();
            if (Scribe.mode == LoadSaveMode.PostLoadInit && ids.Count != ticks.Count)
                throw new InvalidOperationException("Invalid loss records");
        }
        public void Lost(int id,long now) { until = Balance722.Loss(ids,ticks,until,id,now); }
        public static bool Blocked(Map target)
        {
            if (target == null || !target.IsPlayerHome || Find.TickManager == null) return false;
            var state = target.GetComponent<LossMap722>();
            return state != null && Balance722.Hold(Find.TickManager.TicksGame,state.until,true);
        }
    }

    public sealed class Death722 : ThingComp
    {
        public override void Notify_Killed(Map map, DamageInfo? dinfo = null)
        {
            base.Notify_Killed(map,dinfo);
            Pawn pawn = parent as Pawn;
            if (map == null || !map.IsPlayerHome || pawn == null || !pawn.IsFreeColonist || Find.TickManager == null) return;
            var state = map.GetComponent<LossMap722>();
            if (state != null) state.Lost(pawn.thingIDNumber,Find.TickManager.TicksGame);
        }
    }

    public sealed class Raid722 : IncidentWorker_RaidEnemy
    {
        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            if (parms == null || LossMap722.Blocked(parms.target as Map)) return false;
            return base.TryExecuteWorker(parms);
        }
    }

    public sealed class Order722 : Delivery722, IExposable
    {
        public void ExposeData()
        {
            Scribe_Values.Look(ref sequence,"id",0L);
            Scribe_Values.Look(ref issued,"issued",0L);
            Scribe_Values.Look(ref next,"next",0L);
            Scribe_Values.Look(ref escrow,"escrow",0);
            Scribe_Values.Look(ref city,"city","");
            Scribe_Values.Look(ref cost,"cost",0);
        }
    }
}
