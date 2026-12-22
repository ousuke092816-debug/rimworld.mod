using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Inheritance.Core
{
    // Only the scalar inputs of the last calculation are retained. No map or pawn references.
    // Provisional stages require paired settlement, building and survival milestones.
    public sealed class RimWorld17ThoughtWorker_HomeOnThisWorldHope : ThoughtWorker
    {
        private static readonly string[] NoPacks = new string[0];
        private int lastDay = -1, lastColonists, lastBuildings, lastStage;

        public static int CalculateStage(int day, int colonists, int buildings, IEnumerable<string> enabledDlcs)
        {
            Sphere30AchievementsEvaluationModel snapshot = Sphere30AchievementsEvaluationModel.Create(enabledDlcs)
                .Evaluate(day, colonists, buildings, 0, 0);
            if (!snapshot.Achievements[0].Achieved || !snapshot.Achievements[5].Achieved || !snapshot.Achievements[20].Achieved) return -1;
            if (snapshot.Achievements[2].Achieved && snapshot.Achievements[7].Achieved && snapshot.Achievements[22].Achieved) return 2;
            if (snapshot.Achievements[1].Achieved && snapshot.Achievements[6].Achieved && snapshot.Achievements[21].Achieved) return 1;
            return 0;
        }

        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (p == null || p.Dead || !p.IsColonist || p.Map == null || !p.Map.IsPlayerHome ||
                p.Map.mapPawns == null || p.Map.mapPawns.FreeColonistsSpawned == null ||
                p.Map.listerThings == null || p.Map.listerThings.AllThings == null || Find.TickManager == null)
                return ThoughtState.Inactive;

            if (p.Map.listerBuildings == null) return ThoughtState.Inactive;
            int buildings = p.Map.listerBuildings.allBuildingsColonist.Count;
            int day = Math.Max(0, Find.TickManager.TicksGame / 60000);
            int colonists = p.Map.mapPawns.FreeColonistsSpawned.Count;
            if (lastDay != day || lastColonists != colonists || lastBuildings != buildings)
            {
                lastStage = CalculateStage(day, colonists, buildings, NoPacks);
                lastDay = day;
                lastColonists = colonists;
                lastBuildings = buildings;
            }
            int stage = lastStage;
            if (stage < 0 || def == null || def.stages == null || stage >= def.stages.Count || def.stages[stage] == null)
                return ThoughtState.Inactive;
            return ThoughtState.ActiveAtStage(stage);
        }
    }
}
