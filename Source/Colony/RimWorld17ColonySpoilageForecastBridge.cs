using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Inheritance.Colony
{
    // Forecasts nutrition currently in player stockpiles, at current rot rates.
    public sealed class RimWorld17ColonySpoilageForecastBridge : MapComponent
    {
        private const int Horizon = 60;
        private const int WinterLength = 15;
        private int lastTick = -1;
        private bool refreshAfterLoad;
        private ColonyStorageAndSpoilageForecastModel forecast;
        public ColonyStorageAndSpoilageForecastModel Forecast { get { return forecast; } }

        public RimWorld17ColonySpoilageForecastBridge(Map map) : base(map) { }

        public static ColonyStorageAndSpoilageForecastModel Calculate(IEnumerable<StorageForecastLot> lots, IEnumerable<string> dlcs, decimal dailyNutrition, int forecastDays, int winterDays, int emergencyDays)
        {
            if (lots == null) throw new ArgumentNullException("lots");
            var totals = new SortedDictionary<int, decimal>();
            foreach (StorageForecastLot lot in lots)
            {
                int expiry = Math.Min(lot.ExpiryDay, forecastDays);
                decimal total;
                totals.TryGetValue(expiry, out total);
                totals[expiry] = total + lot.Quantity;
            }
            var copy = new List<StorageForecastLot>();
            foreach (var pair in totals)
            {
                for (decimal left = pair.Value; left > 0; left -= 1000000m)
                {
                    if (copy.Count >= 10000) throw new InvalidOperationException("Forecast lot limit exceeded.");
                    copy.Add(new StorageForecastLot("day-" + pair.Key + "-" + copy.Count, Math.Min(left, 1000000m), pair.Key));
                }
            }
            if (copy.Count == 0) copy.Add(new StorageForecastLot("empty", 0m, forecastDays));
            return new ColonyStorageAndSpoilageForecastModel(copy, dlcs, dailyNutrition, forecastDays, winterDays, emergencyDays);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastTick, "INH_SpoilMap_LastTick", -1);
            // The forecast is transient. Preserve its saved timestamp until the next tick.
            if (Scribe.mode == LoadSaveMode.PostLoadInit) { refreshAfterLoad = true; forecast = null; }
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();
            if (Find.TickManager == null) return;
            int now = Find.TickManager.TicksGame;
            if (!refreshAfterLoad && lastTick >= 0 && now >= lastTick && now - lastTick < 2500) return;
            refreshAfterLoad = false;
            lastTick = now;
            try { forecast = Capture(); }
            catch (Exception ex) { forecast = null; Log.ErrorOnce("[Inheritance] Spoilage forecast unavailable: " + ex, 183724160); }
        }

        public ColonyStorageAndSpoilageForecastModel Capture()
        {
            if (map == null || !map.IsPlayerHome || map.listerThings == null || map.mapPawns == null || Faction.OfPlayer == null) return null;
            decimal demand = 0m;
            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned) {
                if (pawn == null || pawn.needs == null || pawn.needs.food == null) continue;
                float amount = pawn.needs.food.FoodFallPerTickAssumingCategory(HungerCategory.Fed, true) * 60000f;
                if (!Single.IsNaN(amount) && !Single.IsInfinity(amount) && amount > 0f) demand += (decimal)amount;
            }
            if (demand <= 0m) return null;
            List<StorageForecastLot> lots = new List<StorageForecastLot>();
            foreach (Thing thing in map.listerThings.AllThings) {
                if (thing == null || thing.def == null || thing.def.category != ThingCategory.Item ||
                    !thing.def.IsNutritionGivingIngestible || thing.Destroyed || !thing.Spawned || thing.Map != map || thing.stackCount <= 0) continue;
                if (thing.Position.GetSlotGroup(map) == null || thing.IsForbidden(Faction.OfPlayer)) continue;
                if (thing.def.modContentPack != null && String.Equals(thing.def.modContentPack.PackageId, "ludeon.rimworld.anomaly", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Anomaly content is unsupported.");
                float nutrition = thing.GetStatValue(StatDefOf.Nutrition);
                if (Single.IsNaN(nutrition) || Single.IsInfinity(nutrition) || nutrition <= 0f) continue;
                decimal quantity = (decimal)nutrition * thing.stackCount;
                int expiry = Horizon;
                CompRottable rot = thing.TryGetComp<CompRottable>();
                if (rot != null) { if (rot.Stage != RotStage.Fresh) continue; expiry = Math.Max(0, Math.Min(Horizon, rot.TicksUntilRotAtCurrentTemp / 60000)); }
                lots.Add(new StorageForecastLot(thing.GetUniqueLoadID(), quantity, expiry));
            }
            return Calculate(lots, new string[0], demand, Horizon, WinterLength, 3);
        }
    }

    public sealed class RimWorld17ColonySpoilageForecastAlert : Alert
    {
        private ColonyStorageAndSpoilageForecastModel Current()
        {
            Map map = Find.CurrentMap;
            if (map == null) return null;
            RimWorld17ColonySpoilageForecastBridge bridge = map.GetComponent<RimWorld17ColonySpoilageForecastBridge>();
            return bridge == null ? null : bridge.Forecast;
        }
        public override AlertReport GetReport()
        {
            ColonyStorageAndSpoilageForecastModel value = Current();
            if (value == null || value.WinterSafe) return AlertReport.Inactive;
            defaultPriority = value.EmergencyRationTriggered ? AlertPriority.Critical : AlertPriority.High;
            return true;
        }
        public override string GetLabel() { return LanguageDatabase.activeLanguage != null && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese") ? "冬越しの食料が不足しています" : "Food reserves may not last the winter"; }
        public override TaggedString GetExplanation()
        {
            ColonyStorageAndSpoilageForecastModel value = Current();
            if (value == null) return (TaggedString)String.Empty;
            if (LanguageDatabase.activeLanguage != null && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese"))
                return (TaggedString)("現在の保管温度と消費量で約 " + value.SafeDays + " 日分。冬越しの目標は " + value.WinterDays + " 日分です。腐敗予測量は栄養 " + value.SpoiledQuantity.ToString("F1") + " です。");
            return (TaggedString)("Estimated full supply days: " + value.SafeDays + ". Winter target: " + value.WinterDays + " days. Assumes current storage temperature and food consumption.");
        }
    }
}

