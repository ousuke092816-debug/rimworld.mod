using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Inheritance.World
{
    public sealed class RimWorld17Incident_StarmoundVigil : IncidentWorker
    {
        public static bool IsVigilHour(int hour)
        {
            if (hour < 0 || hour > 23) throw new ArgumentOutOfRangeException("hour");
            return hour >= 19 || hour < 6;
        }

        public static InterCulturalFestivalEffect CalculateEffect(int quality, IEnumerable<string> dlcs)
        {
            InterCulturalFestivalEntry entry = new InterCulturalFestivalEntry(0, "Festival", "Starmound", quality,
                new string[] { "Starmound", "Irontree" }, dlcs);
            return new InterCulturalFestivalDiplomacyRippleModel(new InterCulturalFestivalEntry[] { entry }).Effects[0];
        }

        public static float CalculateResearchWork(bool monumentPresent)
        {
            return monumentPresent ? 1000f : 500f;
        }

        private static bool HasMonument(Map map)
        {
            if (map == null || map.listerThings == null) return false;
            List<Thing> things = map.listerThings.AllThings;
            if (things == null) return false;
            foreach (Thing thing in things)
                if (thing != null && thing.def != null && thing.Spawned && thing.Faction == Faction.OfPlayer &&
                    (thing.def.defName == "INH_Arch_StarmoundSteleWall" || thing.def.defName == "INH_Arch_StarmoundArchive")) return true;
            return false;
        }

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms == null ? null : parms.target as Map;
            return map != null && map.IsPlayerHome && IsVigilHour(GenLocalDate.HourOfDay(map)) && base.CanFireNowSub(parms);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms == null ? null : parms.target as Map;
            if (map == null || !map.IsPlayerHome || !IsVigilHour(GenLocalDate.HourOfDay(map))) return false;
            bool monument = HasMonument(map);
            InterCulturalFestivalEffect effect = CalculateEffect(monument ? 100 : 50, new string[0]);
            ThoughtDef blessing = DefDatabase<ThoughtDef>.GetNamedSilentFail("INH_Thought_Starmound_FestivalJoy");
            if (blessing != null && map.mapPawns != null && map.mapPawns.FreeColonistsSpawned != null)
            {
                foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
                    if (pawn != null && pawn.needs != null && pawn.needs.mood != null &&
                        pawn.needs.mood.thoughts != null && pawn.needs.mood.thoughts.memories != null)
                        pawn.needs.mood.thoughts.memories.TryGainMemory(blessing);
            }
            FactionDef factionDef = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_Starmound");
            Faction faction = factionDef == null || Find.FactionManager == null ? null : Find.FactionManager.FirstFactionOfDef(factionDef);
            if (Verse.Prefs.DevMode && faction != null && Faction.OfPlayer != null && !faction.IsPlayer && !faction.HostileTo(Faction.OfPlayer))
                faction.TryAffectGoodwillWith(Faction.OfPlayer, effect.GoodwillPerPair, false, false, null, null);
            if (Find.ResearchManager != null && Find.ResearchManager.GetProject() != null)
                Find.ResearchManager.ResearchPerformed(CalculateResearchWork(monument), null);
            if (Find.LetterStack != null)
                Find.LetterStack.ReceiveLetter(ReviewedContent.Text("INH_Starmound437a_RuinVigil_Title", "Starmound vigil"),
                    ReviewedContent.Text("INH_Starmound437a_RuinVigil_Description", monument ?
                    "The night vigil honors an ancient memorial. Its blessing inspires study and friendship." :
                    "The night vigil brings stargazers together in remembrance and inspires study and friendship."),
                    LetterDefOf.PositiveEvent, LookTargets.Invalid);
            return true;
        }
    }
}
