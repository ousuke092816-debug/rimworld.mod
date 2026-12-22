using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Inheritance.Core
{
    // Stage contract: 0 = lower affinity, 1 = moderate, 2 = higher affinity.
    // Only recognized species on the same map participate; no persistent state is needed.
    public sealed class RimWorld17ThoughtWorker_CulturalHarmony : ThoughtWorker
    {
        private static readonly Dictionary<string, string> Cultures = BuildCultureIndex();

        private static Dictionary<string, string> BuildCultureIndex()
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string culture in SpeciesSocialAffinityModel.Species)
            {
                string suffix = Char.ToUpperInvariant(culture[0]) + culture.Substring(1);
                result.Add("INH_Species_" + suffix, culture);
                result.Add("INH_Xeno_" + suffix, culture);
            }
            return result;
        }

        public static string CultureForSpeciesDef(string defName)
        {
            string culture;
            return defName != null && defName.StartsWith("INH_Species_", StringComparison.Ordinal) &&
                Cultures.TryGetValue(defName, out culture) ? culture : null;
        }

        // Returns -1 when no recognized companion is present.
        public static int CalculateStage(string culture, IEnumerable<string> companions)
        {
            SpeciesSocialAffinityModel.ValidateSpecies(culture);
            if (companions == null) throw new ArgumentNullException("companions");
            long sum = 0;
            long count = 0;
            foreach (string other in companions)
            {
                sum += SpeciesSocialAffinityModel.BaselineAffinity(culture, other);
                count++;
            }
            return StageForTotals(sum, count);
        }

        private static int StageForTotals(long sum, long count)
        {
            if (count == 0) return -1;
            if (sum < 55 * count) return 0;
            if (sum < 65 * count) return 1;
            return 2;
        }

        public static string PawnCulture(Pawn pawn)
        {
            if (pawn == null || pawn.def == null) return null;
            string race = CultureForSpeciesDef(pawn.def.defName);
            if (race != null) return race;
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech() && pawn.genes != null && pawn.genes.Xenotype != null)
            {
                string name = pawn.genes.Xenotype.defName;
                if (name != null && name.StartsWith("INH_Xeno_", StringComparison.Ordinal))
                {
                    string culture;
                    if (Cultures.TryGetValue(name, out culture)) return culture;
                }
            }
            var adjustment = DefDatabase<HediffDef>.GetNamedSilentFail("INH_Hediff_CulturalAssimilation");
            if (adjustment == null || pawn.health == null || pawn.health.hediffSet == null) return null;
            var status = pawn.health.hediffSet.GetFirstHediffOfDef(adjustment);
            var comp = status == null ? null : status.TryGetComp<HediffComp_CulturalAssimilation>();
            return comp == null ? null : comp.LocalCulture;
        }

        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (p == null || p.def == null || p.RaceProps == null || !p.IsColonist || p.Dead || p.Map == null || p.Map.mapPawns == null)
                return ThoughtState.Inactive;
            string culture = PawnCulture(p);
            if (culture == null) return ThoughtState.Inactive;
            long sum = 0, count = 0;
            foreach (Pawn other in p.Map.mapPawns.FreeColonistsSpawned)
            {
                if (other == null || other == p || other.def == null || other.RaceProps == null || other.Dead) continue;
                string otherCulture = PawnCulture(other);
                if (otherCulture == null) continue;
                sum += SpeciesSocialAffinityModel.BaselineAffinity(culture, otherCulture);
                count++;
            }
            int stage = StageForTotals(sum, count);
            if (stage < 0 || def == null || def.stages == null || stage >= def.stages.Count)
                return ThoughtState.Inactive;
            return ThoughtState.ActiveAtStage(stage);
        }
    }
}
