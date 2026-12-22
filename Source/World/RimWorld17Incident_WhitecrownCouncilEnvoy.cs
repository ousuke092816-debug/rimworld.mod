using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // Persistent pair credits are owned by this component, not by an IncidentWorker.
    public sealed class WhitecrownCouncilEnvoyState : WorldComponent
    {
        private string snapshot;

        public WhitecrownCouncilEnvoyState(RimWorld.Planet.World world) : base(world) { }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref snapshot, "INH_WhitecrownCouncilEnvoy_MediationSnapshot", null);
        }

        public DiplomaticMediation15PairModel ReadModel()
        {
            if (String.IsNullOrEmpty(snapshot))
                return new DiplomaticMediation15PairModel(new string[0], new int[15]);
            return DiplomaticMediation15PairModel.FromXml(snapshot);
        }

        public void StoreModel(DiplomaticMediation15PairModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            snapshot = model.ToXml();
        }
    }

    public sealed class RimWorld17Incident_WhitecrownCouncilEnvoy : IncidentWorker
    {
        public static DiplomaticMediation15PairModel CalculateMediation(IEnumerable<string> dlcs, IEnumerable<int> credits, string first, string second, int strength, bool success)
        {
            DiplomaticMediation15PairModel model = new DiplomaticMediation15PairModel(dlcs, credits);
            return model.Mediate(first, second, "Whitecrown", strength, success);
        }

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (parms == null || !(parms.target is Map) || Find.World == null || Find.FactionManager == null) return false;
            FactionDef factionDef = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_Whitecrown");
            Faction faction = factionDef == null ? null : Find.FactionManager.FirstFactionOfDef(factionDef);
            Map home = (Map)parms.target;
            return home.IsPlayerHome && faction != null && !faction.IsPlayer && Faction.OfPlayer != null &&
                !faction.HostileTo(Faction.OfPlayer) && base.CanFireNowSub(parms);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            if (!CanFireNowSub(parms)) return false;
            var board = RimWorld17CulturalQuestBoardController.Current;
            return board != null && board.TryEnvoy((Map)parms.target);
        }
    }
}
