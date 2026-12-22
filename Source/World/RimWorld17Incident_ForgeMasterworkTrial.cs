using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Inheritance.World
{
    // Stateless incident: the storyteller owns scheduling and persistence.
    public sealed class RimWorld17Incident_ForgeMasterworkTrial : IncidentWorker
    {
        public static CulturalEconomyQuest TrialDefinition()
        {
            return CulturalQuestEconomyModel.Find("INH_Quest_Forge");
        }

        public static int StackSize(int remaining, int stackLimit)
        {
            if (remaining < 0) throw new ArgumentOutOfRangeException("remaining");
            if (stackLimit <= 0) throw new ArgumentOutOfRangeException("stackLimit");
            return Math.Min(remaining, Math.Min(stackLimit, 500));
        }

        public static void ValidateDlc(string dlc)
        {
            if (dlc == null) throw new ArgumentNullException("dlc");
            if (dlc != "" && dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                throw new ArgumentException("Unsupported DLC.", "dlc");
        }

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms == null ? null : parms.target as Map;
            return map != null && map.IsPlayerHome && base.CanFireNowSub(parms)
                && DefDatabase<ThingDef>.GetNamedSilentFail(TrialDefinition().RequiredItem) != null
                && DefDatabase<ThingDef>.GetNamedSilentFail(TrialDefinition().BonusItem) != null;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms == null ? null : parms.target as Map;
            if (map == null || !map.IsPlayerHome) return false;
            CulturalEconomyQuest trial = TrialDefinition();
            ThingDef material = DefDatabase<ThingDef>.GetNamedSilentFail(trial.RequiredItem);
            ThingDef bonus = DefDatabase<ThingDef>.GetNamedSilentFail(trial.BonusItem);
            if (material == null || bonus == null || material.stackLimit <= 0 || bonus.stackLimit <= 0) return false;
            IntVec3 spot = DropCellFinder.TradeDropSpot(map);
            if (!spot.IsValid || !spot.InBounds(map)) return false;
            List<Thing> cargo = new List<Thing>();
            AddCargo(cargo, material, trial.RequiredCount);
            AddCargo(cargo, bonus, trial.BonusCount);
            DropPodUtility.DropThingsNear(spot, map, cargo, 110, false, false, true, false);

            Pawn inspired = null;
            InspirationDef inspiration = DefDatabase<InspirationDef>.GetNamedSilentFail("Inspired_Creativity");
            if (inspiration != null && map.mapPawns != null)
            {
                List<Pawn> pawns = map.mapPawns.FreeColonistsSpawned;
                foreach (Pawn pawn in pawns)
                {
                    if (pawn != null && pawn.mindState != null && pawn.mindState.inspirationHandler != null
                        && pawn.mindState.inspirationHandler.TryStartInspiration(inspiration))
                    { inspired = pawn; break; }
                }
            }
            if (Find.LetterStack != null)
            {
                string body = def.letterText;
                if (inspired != null) body += " " + inspired.LabelShort + (ReviewedContent.Japanese ? " に創作意欲が湧きました。" : " has gained a creative inspiration.");
                Find.LetterStack.ReceiveLetter(new TaggedString(def.letterLabel), new TaggedString(body), LetterDefOf.PositiveEvent, new LookTargets(spot, map));
            }
            return true;
        }

        private static void AddCargo(List<Thing> cargo, ThingDef item, int count)
        {
            while (count > 0)
            {
                int amount = StackSize(count, item.stackLimit);
                Thing thing = ThingMaker.MakeThing(item);
                thing.stackCount = amount;
                cargo.Add(thing);
                count -= amount;
            }
        }
    }
}
