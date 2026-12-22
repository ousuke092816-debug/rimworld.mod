using System;
using Inheritance.Core;
using RimWorld;
using Verse;

namespace Inheritance.World
{
    // Stateless worker: no save fields are required.
    public sealed class RimWorld17Incident_IrontreeGroveBlessing : IncidentWorker
    {
        public static int CalculateWoodAmount(float points)
        {
            if (Single.IsNaN(points) || Single.IsInfinity(points) || points < 0f)
                throw new ArgumentOutOfRangeException("points");
            return 80 + (int)Math.Min(220f, points / 10f);
        }

        public static int CountIrontreeCatalogueItems()
        {
            int count = 0;
            foreach (CultureContentItem item in SixCultureContentCatalogue.CreateStandard60())
                if (item != null && String.Equals(item.CultureKey, "irontree", StringComparison.Ordinal)) count++;
            return count;
        }

        public static void ValidateDlc(string dlc)
        {
            if (String.IsNullOrEmpty(dlc) || dlc == "Base" || dlc == "Royalty" || dlc == "Ideology" || dlc == "Biotech" || dlc == "Odyssey") return;
            throw new ArgumentException("Unsupported DLC: " + dlc, "dlc");
        }

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            return parms != null && parms.target is Map && def != null && base.CanFireNowSub(parms);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            if (parms == null || def == null) return false;
            Map map = parms.target as Map;
            if (map == null) return false;
            float points = parms.points;
            if (Single.IsNaN(points) || Single.IsInfinity(points) || points < 0f) points = 0f;
            if (CountIrontreeCatalogueItems() == 0) return false;
            ThingDef tree = DefDatabase<ThingDef>.GetNamedSilentFail("Plant_TreeOak");
            ThingDef wood = DefDatabase<ThingDef>.GetNamedSilentFail("WoodLog");
            ThingDef medicine = DefDatabase<ThingDef>.GetNamedSilentFail("MedicineHerbal");
            IntVec3 center = DropCellFinder.TradeDropSpot(map);
            if (!center.IsValid || !center.InBounds(map)) center = map.Center;
            int changed = 0;
            int planted = 0;
            foreach (IntVec3 cell in map.AllCells)
            {
                if ((cell - center).LengthHorizontalSquared > 900) continue;
                Plant plant = cell.GetPlant(map);
                if (plant != null && plant.Growth < 1f && changed < 35)
                {
                    plant.Growth = Math.Min(1f, plant.Growth + 0.2f);
                    changed++;
                }
                if (planted < 3 && tree != null && plant == null && cell.GetThingList(map).Count == 0 && !cell.Roofed(map) && cell.Standable(map) && cell.GetTerrain(map).fertility >= 0.7f)
                {
                    Thing spawned = GenSpawn.Spawn(tree, cell, map);
                    Plant sapling = spawned as Plant;
                    if (sapling != null) { sapling.Growth = 0.15f; planted++; }
                }
            }
            int woodPlaced = PlaceStacks(map, center, wood, CalculateWoodAmount(points));
            int herbsPlaced = PlaceStacks(map, center, medicine, 12);
            if (planted == 0 && changed == 0 && woodPlaced == 0 && herbsPlaced == 0) return false;
            if (Find.LetterStack != null)
            {
                string label = def.letterLabel;
                if (String.IsNullOrEmpty(label)) label = "Irontree grove blessing";
                string description = def.letterText;
                if (String.IsNullOrEmpty(description)) description = "The Irontree grove brings new growth and gifts of wood and herbal medicine.";
                Find.LetterStack.ReceiveLetter(label, description, def.letterDef == null ? LetterDefOf.PositiveEvent : def.letterDef, new LookTargets(center, map));
            }
            return true;
        }

        private static int PlaceStacks(Map map, IntVec3 cell, ThingDef thingDef, int amount)
        {
            if (map == null || thingDef == null || thingDef.stackLimit <= 0) return 0;
            int placed = 0;
            int limit = Math.Min(500, thingDef.stackLimit);
            while (amount > 0)
            {
                int chunk = Math.Min(amount, limit);
                Thing thing = ThingMaker.MakeThing(thingDef);
                if (thing == null) break;
                thing.stackCount = chunk;
                if (GenPlace.TryPlaceThing(thing, cell, map, ThingPlaceMode.Near)) placed += chunk;
                else { thing.Destroy(); break; }
                amount -= chunk;
            }
            return placed;
        }
    }
}

