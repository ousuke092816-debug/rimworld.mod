using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public enum PlayerCitySpecialization
    {
        None = 0,
        MedicalHub = 1,
        TradeCenter = 2,
        ResearchCity = 3,
        HeritageCapital = 4
    }

    public sealed class PlayerCityProgressRecord : IExposable
    {
        public int MapUniqueId;
        public string CachedLabel;
        public int CurrentTier;
        public int HighestTierReached;
        public bool IsCapital;
        public PlayerCitySpecialization Specialization;
        public int LastSupportTick;
        public int LastPromotedTick;
        public bool MaintenanceWarning;

        public PlayerCityProgressRecord()
        {
            this.MapUniqueId = -1;
            this.CachedLabel = string.Empty;
            this.CurrentTier = 1;
            this.HighestTierReached = 1;
            this.IsCapital = false;
            this.Specialization = PlayerCitySpecialization.None;
            this.LastSupportTick = -1;
            this.LastPromotedTick = 0;
            this.MaintenanceWarning = false;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<int>(ref this.MapUniqueId, "INH_PlayerCity_MapUniqueId", -1, false);
            Scribe_Values.Look<string>(ref this.CachedLabel, "INH_PlayerCity_CachedLabel", string.Empty, false);
            Scribe_Values.Look<int>(ref this.CurrentTier, "INH_PlayerCity_CurrentTier", 1, false);
            Scribe_Values.Look<int>(ref this.HighestTierReached, "INH_PlayerCity_HighestTierReached", 1, false);
            Scribe_Values.Look<bool>(ref this.IsCapital, "INH_PlayerCity_IsCapital", false, false);
            Scribe_Values.Look<PlayerCitySpecialization>(ref this.Specialization, "INH_PlayerCity_Specialization", PlayerCitySpecialization.None, false);
            Scribe_Values.Look<int>(ref this.LastSupportTick, "INH_PlayerCity_LastSupportTick", -1, false);
            Scribe_Values.Look<int>(ref this.LastPromotedTick, "INH_PlayerCity_LastPromotedTick", 0, false);
            Scribe_Values.Look<bool>(ref this.MaintenanceWarning, "INH_PlayerCity_MaintenanceWarning", false, false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (this.CachedLabel == null)
                {
                    this.CachedLabel = string.Empty;
                }
                if (this.CurrentTier < 1)
                {
                    this.CurrentTier = 1;
                }
                if (this.CurrentTier > 5)
                {
                    this.CurrentTier = 5;
                }
                if (this.HighestTierReached < this.CurrentTier)
                {
                    this.HighestTierReached = this.CurrentTier;
                }
                if (this.HighestTierReached > 5)
                {
                    this.HighestTierReached = 5;
                }
            }
        }
    }

    public sealed class PlayerCityMetrics
    {
        public int MapUniqueId;
        public string Label;
        public int ColonistCount;
        public int BedCount;
        public float FoodNutrition;
        public int ProductionAndResearchCount;
        public int CulturalBuildingCount;
        public int SilverCount;
        public int MedicineCount;
        public int QualifiedTier;
        public int FriendlyNations;
        public bool Founded, DefenseProven;
        public bool DiplomacyProven { get { return Founded || FriendlyNations >= 2; } }
        public string LegacyRequirements(bool ja)
        {
            return (DiplomacyProven ? "[+] " : "[-] ") +
                (ja ? "友好度75以上2国か建国" : "2 nations at +75 or founding") +
                (DefenseProven ? "  [+] " : "  [-] ") +
                (ja ? "独立防衛か都市解放" : "Defend independence or liberate a city");
        }

        public PlayerCityMetrics()
        {
            this.MapUniqueId = -1;
            this.Label = string.Empty;
            this.ColonistCount = 0;
            this.BedCount = 0;
            this.FoodNutrition = 0f;
            this.ProductionAndResearchCount = 0;
            this.CulturalBuildingCount = 0;
            this.SilverCount = 0;
            this.MedicineCount = 0;
            this.QualifiedTier = 1;
        }
    }

    public sealed class PlayerCityTierThreshold
    {
        public readonly int Tier;
        public readonly int MinColonists;
        public readonly int MinBeds;
        public readonly float MinFoodNutrition;
        public readonly int MinProductionAndResearch;
        public readonly int MinCulturalBuildings;
        public readonly int MinSilver;

        public PlayerCityTierThreshold(
            int tier,
            int minColonists,
            int minBeds,
            float minFoodNutrition,
            int minProductionAndResearch,
            int minCulturalBuildings,
            int minSilver)
        {
            this.Tier = tier;
            this.MinColonists = minColonists;
            this.MinBeds = minBeds;
            this.MinFoodNutrition = minFoodNutrition;
            this.MinProductionAndResearch = minProductionAndResearch;
            this.MinCulturalBuildings = minCulturalBuildings;
            this.MinSilver = minSilver;
        }
    }

    public sealed class RimWorld17PlayerCityTierController : WorldComponent
    {
        public const int SupportCooldownTicks = 7 * GenDate.TicksPerDay;
        private const int AutoEvaluateIntervalTicks = 2500;
        private const int SilverSafeStackLimit = 500;

        private static readonly PlayerCityTierThreshold[] TierThresholds = new PlayerCityTierThreshold[]
        {
            new PlayerCityTierThreshold(1, 1, 0, 0f, 0, 0, 0),
            new PlayerCityTierThreshold(2, 5, 5, 15f, 2, 0, 0),
            new PlayerCityTierThreshold(3, 8, 8, 35f, 5, 2, 500),
            new PlayerCityTierThreshold(4, 12, 12, 60f, 8, 4, 1500),
            new PlayerCityTierThreshold(5, 18, 18, 100f, 12, 6, 3000)
        };

        private List<PlayerCityProgressRecord> records;
        private int lastAutoEvaluationTick;
        private int totalSupportClaimCount;

        public RimWorld17PlayerCityTierController(RimWorld.Planet.World world)
            : base(world)
        {
            this.records = new List<PlayerCityProgressRecord>();
            this.lastAutoEvaluationTick = -1;
            this.totalSupportClaimCount = 0;
        }

        public static RimWorld17PlayerCityTierController TryGetCurrent()
        {
            if (Find.World == null)
            {
                return null;
            }
            return Find.World.GetComponent<RimWorld17PlayerCityTierController>();
        }

        public static void OpenWindow()
        {
            if (Find.WindowStack == null)
            {
                return;
            }
            Find.WindowStack.Add(new RimWorld17PlayerCityTierWindow());
        }

        public static PlayerCityTierThreshold GetThreshold(int tier)
        {
            int clamped = tier;
            if (clamped < 1)
            {
                clamped = 1;
            }
            if (clamped > 5)
            {
                clamped = 5;
            }
            return TierThresholds[clamped - 1];
        }

        public static string GetTierName(int tier, bool ja)
        {
            switch (tier)
            {
                case 1:
                    return ja ? "開拓団" : "Settlers";
                case 2:
                    return ja ? "集落" : "Settlement";
                case 3:
                    return ja ? "町" : "Town";
                case 4:
                    return ja ? "都市" : "City";
                case 5:
                    return ja ? "継承都市" : "Inheritance City";
                default:
                    return ja ? "開拓団" : "Settlers";
            }
        }

        public static string GetSpecializationName(PlayerCitySpecialization spec, bool ja)
        {
            switch (spec)
            {
                case PlayerCitySpecialization.MedicalHub:
                    return ja ? "地域医療拠点" : "Regional Medical Hub";
                case PlayerCitySpecialization.TradeCenter:
                    return ja ? "交易の中心" : "Trade Center";
                case PlayerCitySpecialization.ResearchCity:
                    return ja ? "共同研究都市" : "Joint Research City";
                case PlayerCitySpecialization.HeritageCapital:
                    return ja ? "文化遺産の都" : "Heritage Capital";
                default:
                    return ja ? "未選択" : "None";
            }
        }

        public static string GetSpecializationSummary(PlayerCitySpecialization spec, bool ja)
        {
            switch (spec)
            {
                case PlayerCitySpecialization.MedicalHub:
                    return ja
                        ? "7日ごとに医薬品補給ポッド投下＋全入植者への温かな士気支援"
                        : "Every 7 days: medicine supply pod + warm morale support for all colonists";
                case PlayerCitySpecialization.TradeCenter:
                    return ja
                        ? "7日ごとに交易配当シルバー投下（500分割）＋交易勢力との友好+2"
                        : "Every 7 days: trade dividend silver drop (split <=500) + trading faction goodwill +2";
                case PlayerCitySpecialization.ResearchCity:
                    return ja
                        ? "7日ごとに研究中の計画へ進捗ボーナス付与＋資材補給ポッド"
                        : "Every 7 days: active research progress bonus + material supply pod";
                case PlayerCitySpecialization.HeritageCapital:
                    return ja
                        ? "7日ごとに六国家すべてとの友好+2＋入植者士気向上"
                        : "Every 7 days: goodwill +2 with all six nations + colonist morale boost";
                default:
                    return ja
                        ? "集落以上に到達すると平和専門化を選択できます。"
                        : "Reach Settlement or higher to choose a peaceful specialization.";
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look<PlayerCityProgressRecord>(ref this.records, "INH_PlayerCity_Records", LookMode.Deep);
            Scribe_Values.Look<int>(ref this.lastAutoEvaluationTick, "INH_PlayerCity_LastAutoEvaluationTick", -1, false);
            Scribe_Values.Look<int>(ref this.totalSupportClaimCount, "INH_PlayerCity_TotalSupportClaimCount", 0, false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (this.records == null)
                {
                    this.records = new List<PlayerCityProgressRecord>();
                }
            }
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            if (Find.TickManager == null || Find.Maps == null)
            {
                return;
            }
            int nowTick = Find.TickManager.TicksGame;
            if (this.lastAutoEvaluationTick >= 0 && nowTick - this.lastAutoEvaluationTick < AutoEvaluateIntervalTicks)
            {
                return;
            }
            this.lastAutoEvaluationTick = nowTick;
            this.EvaluateAllPlayerCities(true);
        }

        public List<Map> GetPlayerHomeMaps()
        {
            List<Map> result = new List<Map>();
            if (Find.Maps == null)
            {
                return result;
            }
            for (int i = 0; i < Find.Maps.Count; i++)
            {
                Map map = Find.Maps[i];
                if (map != null && map.IsPlayerHome)
                {
                    result.Add(map);
                }
            }
            return result;
        }

        public PlayerCityProgressRecord GetOrCreateRecord(Map map)
        {
            if (map == null)
            {
                return null;
            }
            if (this.records == null)
            {
                this.records = new List<PlayerCityProgressRecord>();
            }
            PlayerCityProgressRecord found = this.FindRecordByMapId(map.uniqueID);
            if (found == null)
            {
                found = new PlayerCityProgressRecord();
                found.MapUniqueId = map.uniqueID;
                found.CachedLabel = ResolveMapLabel(map);
                found.CurrentTier = 1;
                found.HighestTierReached = 1;
                found.IsCapital = false;
                found.Specialization = PlayerCitySpecialization.None;
                found.LastSupportTick = -1;
                found.LastPromotedTick = 0;
                found.MaintenanceWarning = false;
                this.records.Add(found);
            }
            else
            {
                found.CachedLabel = ResolveMapLabel(map);
            }
            return found;
        }

        public PlayerCityProgressRecord FindRecordByMapId(int mapUniqueId)
        {
            if (this.records == null)
            {
                return null;
            }
            for (int i = 0; i < this.records.Count; i++)
            {
                PlayerCityProgressRecord rec = this.records[i];
                if (rec != null && rec.MapUniqueId == mapUniqueId)
                {
                    return rec;
                }
            }
            return null;
        }

        public int EvaluateAllPlayerCities(bool sendLetters)
        {
            List<Map> homeMaps = this.GetPlayerHomeMaps();
            int promotedCount = 0;
            for (int i = 0; i < homeMaps.Count; i++)
            {
                Map map = homeMaps[i];
                if (this.EvaluateSingleMap(map, sendLetters))
                {
                    promotedCount++;
                }
            }
            this.EnsureValidCapital(homeMaps);
            return promotedCount;
        }

        public bool EvaluateSingleMap(Map map, bool sendLetters)
        {
            if (map == null || !map.IsPlayerHome)
            {
                return false;
            }
            PlayerCityProgressRecord record = this.GetOrCreateRecord(map);
            PlayerCityMetrics metrics = this.MeasureMap(map);
            record.CachedLabel = metrics.Label;

            if (RimWorld17TerritoryGovernanceAndIndependenceController.Active && RimWorld17TerritoryGovernanceAndIndependenceController.Tick < TerritoryGovernanceState.DayTicks) return false;
            if (metrics.QualifiedTier > record.CurrentTier)
            {
                int previousTier = record.CurrentTier;
                record.CurrentTier = metrics.QualifiedTier;
                var borders = RimWorld17WorldTerritoryOverlay.Current;
                if (borders != null) borders.RefreshSites();
                if (record.CurrentTier > record.HighestTierReached)
                {
                    record.HighestTierReached = record.CurrentTier;
                }
                record.MaintenanceWarning = false;
                if (Find.TickManager != null)
                {
                    record.LastPromotedTick = Find.TickManager.TicksGame;
                }
                if (sendLetters)
                {
                    Milestones.Play(Milestone.Promotion);
                    this.SendPromotionLetter(record, previousTier, metrics);
                }
                return true;
            }

            if (metrics.QualifiedTier < record.CurrentTier)
            {
                // ヒステリシス（降格保護）：一時的な遠征・死傷で下回っても即降格せず維持警戒中とする
                record.MaintenanceWarning = true;
            }
            else
            {
                record.MaintenanceWarning = false;
            }
            return false;
        }

        public PlayerCityMetrics MeasureMap(Map map)
        {
            PlayerCityMetrics m = new PlayerCityMetrics();
            if (map == null)
            {
                return m;
            }
            m.MapUniqueId = map.uniqueID;
            m.Label = ResolveMapLabel(map);

            if (map.mapPawns != null && map.mapPawns.FreeColonists != null)
            {
                m.ColonistCount = map.mapPawns.FreeColonists.Count;
            }

            if (map.listerBuildings != null)
            {
                int beds = 0;
                IEnumerable<Building_Bed> bedBuildings = map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>();
                if (bedBuildings != null)
                {
                    foreach (Building_Bed bed in bedBuildings)
                    {
                        if (bed != null && !bed.Destroyed)
                        {
                            beds++;
                        }
                    }
                }
                m.BedCount = beds;

                HashSet<int> prodIds = new HashSet<int>();
                IEnumerable<Building_WorkTable> workTables = map.listerBuildings.AllBuildingsColonistOfClass<Building_WorkTable>();
                if (workTables != null)
                {
                    foreach (Building_WorkTable table in workTables)
                    {
                        if (table != null && !table.Destroyed)
                        {
                            prodIds.Add(table.thingIDNumber);
                        }
                    }
                }
                IEnumerable<Building_ResearchBench> benches = map.listerBuildings.AllBuildingsColonistOfClass<Building_ResearchBench>();
                if (benches != null)
                {
                    foreach (Building_ResearchBench bench in benches)
                    {
                        if (bench != null && !bench.Destroyed)
                        {
                            prodIds.Add(bench.thingIDNumber);
                        }
                    }
                }
                m.ProductionAndResearchCount = prodIds.Count;

                int culturalCount = 0;
                List<Building> allColonistBuildings = map.listerBuildings.allBuildingsColonist;
                if (allColonistBuildings != null)
                {
                    for (int i = 0; i < allColonistBuildings.Count; i++)
                    {
                        Building b = allColonistBuildings[i];
                        if (b == null || b.Destroyed || b.def == null || string.IsNullOrEmpty(b.def.defName))
                        {
                            continue;
                        }
                        if (b.def.defName.StartsWith("INH_Arch_", StringComparison.Ordinal) ||
                            b.def.defName.StartsWith("INH_Exch_", StringComparison.Ordinal))
                        {
                            culturalCount++;
                        }
                    }
                }
                m.CulturalBuildingCount = culturalCount;
            }

            m.FoodNutrition = map.resourceCounter != null ? map.resourceCounter.TotalHumanEdibleNutrition : 0f;

            if (map.listerThings != null)
            {
                int silverTotal = 0;
                if (ThingDefOf.Silver != null)
                {
                    List<Thing> silverThings = map.listerThings.ThingsOfDef(ThingDefOf.Silver);
                    if (silverThings != null)
                    {
                        for (int i = 0; i < silverThings.Count; i++)
                        {
                            Thing t = silverThings[i];
                            if (t != null && !t.Destroyed)
                            {
                                silverTotal += t.stackCount;
                            }
                        }
                    }
                }
                m.SilverCount = silverTotal;

                int medicineTotal = 0;
                List<Thing> medThings = map.listerThings.ThingsInGroup(ThingRequestGroup.Medicine);
                if (medThings != null)
                {
                    for (int i = 0; i < medThings.Count; i++)
                    {
                        Thing t = medThings[i];
                        if (t == null || t.Destroyed || t.def == null)
                        {
                            continue;
                        }
                        if (IsMedicineThing(t))
                        {
                            medicineTotal += t.stackCount;
                        }
                    }
                }
                m.MedicineCount = medicineTotal;
            }

            var government = RimWorld17TerritoryGovernanceAndIndependenceController.Instance;
            var state = government == null ? null : government.State;
            m.Founded = state != null && state.Founded;
            var defense = RimWorld17CityDefenseAndLiberationController.Current;
            m.DefenseProven = (state != null && state.Phase == Sovereignty.Defended) ||
                (defense != null && defense.CitiesLiberatedCount > 0);
            if (!m.Founded && m.ColonistCount >= GetThreshold(4).MinColonists)
            foreach (string key in TerritoryGovernanceState.Nations)
            {
                int value;
                if (RimWorld17TerritoryGovernanceAndIndependenceController.ReadGoodwill(key, out value) && value >= 75)
                    m.FriendlyNations++;
            }
            m.QualifiedTier = ComputeQualifiedTier(m);
            return m;
        }

        public static int ComputeQualifiedTier(PlayerCityMetrics m)
        {
            if (m == null)
            {
                return 1;
            }
            for (int tier = 5; tier >= 2; tier--)
            {
                PlayerCityTierThreshold req = GetThreshold(tier);
                if (MeetsThreshold(m, req))
                {
                    return tier;
                }
            }
            return 1;
        }

        public static bool MeetsThreshold(PlayerCityMetrics m, PlayerCityTierThreshold req)
        {
            if (m == null || req == null)
            {
                return false;
            }
            return m.ColonistCount >= req.MinColonists &&
                m.BedCount >= req.MinBeds &&
                m.FoodNutrition >= req.MinFoodNutrition &&
                m.ProductionAndResearchCount >= req.MinProductionAndResearch &&
                m.CulturalBuildingCount >= req.MinCulturalBuildings &&
                m.SilverCount >= req.MinSilver &&
                (req.Tier < 5 || (m.DiplomacyProven && m.DefenseProven));
        }

        public static float ComputeRequirementProgressRatio(PlayerCityMetrics m, PlayerCityTierThreshold req)
        {
            if (m == null || req == null)
            {
                return 0f;
            }
            float sum = 0f;
            sum += SafeRatio(m.ColonistCount, req.MinColonists);
            sum += SafeRatio(m.BedCount, req.MinBeds);
            sum += SafeRatio(m.FoodNutrition, req.MinFoodNutrition);
            sum += SafeRatio(m.ProductionAndResearchCount, req.MinProductionAndResearch);
            sum += SafeRatio(m.CulturalBuildingCount, req.MinCulturalBuildings);
            sum += SafeRatio(m.SilverCount, req.MinSilver);
            if (req.Tier == 5)
                return Mathf.Clamp01((sum + (m.DiplomacyProven ? 1 : 0) + (m.DefenseProven ? 1 : 0)) / 8f);
            return Mathf.Clamp01(sum / 6f);
        }

        public bool SetCapital(int mapUniqueId)
        {
            List<Map> homeMaps = this.GetPlayerHomeMaps();
            Map targetMap = FindMapById(homeMaps, mapUniqueId);
            if (targetMap == null)
            {
                return false;
            }
            this.GetOrCreateRecord(targetMap);
            for (int i = 0; i < this.records.Count; i++)
            {
                PlayerCityProgressRecord rec = this.records[i];
                if (rec != null)
                {
                    rec.IsCapital = (rec.MapUniqueId == mapUniqueId);
                }
            }
            return true;
        }

        public bool TrySetSpecialization(int mapUniqueId, PlayerCitySpecialization spec, out string feedbackMessage)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            List<Map> homeMaps = this.GetPlayerHomeMaps();
            Map targetMap = FindMapById(homeMaps, mapUniqueId);
            if (targetMap == null)
            {
                feedbackMessage = ja ? "対象の本拠地マップが見つかりません。" : "Target player home map not found.";
                return false;
            }
            PlayerCityProgressRecord rec = this.GetOrCreateRecord(targetMap);
            if (rec.CurrentTier < 2)
            {
                feedbackMessage = ja
                    ? "平和専門化は 集落以上に発展した街で選択できます。"
                    : "Peaceful specializations require Settlement or higher.";
                return false;
            }
            rec.Specialization = spec;
            feedbackMessage = ja
                ? string.Format("{0} の専門化を「{1}」に設定しました。", rec.CachedLabel, GetSpecializationName(spec, true))
                : string.Format("Set specialization of {0} to {1}.", rec.CachedLabel, GetSpecializationName(spec, false));
            return true;
        }

        public int GetRemainingSupportCooldownTicks(PlayerCityProgressRecord rec)
        {
            if (rec == null || rec.LastSupportTick < 0 || Find.TickManager == null)
            {
                return 0;
            }
            int elapsed = Find.TickManager.TicksGame - rec.LastSupportTick;
            if (elapsed >= SupportCooldownTicks)
            {
                return 0;
            }
            if (elapsed < 0)
            {
                return 0;
            }
            return SupportCooldownTicks - elapsed;
        }

        public bool CanClaimSpecializationSupport(PlayerCityProgressRecord rec, Map map, out string reason)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (rec == null || map == null || !map.IsPlayerHome)
            {
                reason = ja ? "有効な拠点が選択されていません。" : "No valid home settlement selected.";
                return false;
            }
            if (rec.CurrentTier < 2)
            {
                reason = ja ? "集落以上で解放されます。" : "Unlocks at Settlement or higher.";
                return false;
            }
            if (rec.Specialization == PlayerCitySpecialization.None)
            {
                reason = ja ? "先に平和専門化を選択してください。" : "Select a peaceful specialization first.";
                return false;
            }
            int remainTicks = this.GetRemainingSupportCooldownTicks(rec);
            if (remainTicks > 0)
            {
                float remainDays = (float)remainTicks / (float)GenDate.TicksPerDay;
                reason = ja
                    ? string.Format("次回支援まで {0:0.0} 日", remainDays)
                    : string.Format("Ready in {0:0.0} days", remainDays);
                return false;
            }
            reason = ja ? "定期恩恵を受け取れます" : "Periodic support ready";
            return true;
        }

        public bool TryClaimSpecializationSupport(int mapUniqueId, out string feedbackMessage)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            List<Map> homeMaps = this.GetPlayerHomeMaps();
            Map map = FindMapById(homeMaps, mapUniqueId);
            if (map == null)
            {
                feedbackMessage = ja ? "対象拠点が見つかりません。" : "Target city map not found.";
                return false;
            }
            PlayerCityProgressRecord rec = this.GetOrCreateRecord(map);
            string reason;
            if (!this.CanClaimSpecializationSupport(rec, map, out reason))
            {
                feedbackMessage = reason;
                return false;
            }

            string detailText = string.Empty;
            switch (rec.Specialization)
            {
                case PlayerCitySpecialization.MedicalHub:
                    detailText = this.ExecuteMedicalHubSupport(map, rec, ja);
                    break;
                case PlayerCitySpecialization.TradeCenter:
                    detailText = this.ExecuteTradeCenterSupport(map, rec, ja);
                    if (detailText == null)
                    {
                        feedbackMessage = ja ? "配当の発送を確認できません。" : "Dividend unconfirmed.";
                        return false;
                    }
                    break;
                case PlayerCitySpecialization.ResearchCity:
                    detailText = this.ExecuteResearchCitySupport(map, rec, ja);
                    break;
                case PlayerCitySpecialization.HeritageCapital:
                    detailText = this.ExecuteHeritageCapitalSupport(map, rec, ja);
                    break;
                default:
                    feedbackMessage = ja ? "専門化が選択されていません。" : "No specialization selected.";
                    return false;
            }

            if (Find.TickManager != null)
            {
                rec.LastSupportTick = Find.TickManager.TicksGame;
            }
            this.totalSupportClaimCount++;

            string letterTitle = ja
                ? string.Format("【継承圏】{0}：{1}の定期支援", rec.CachedLabel, GetSpecializationName(rec.Specialization, true))
                : string.Format("[Inheritance] {0}: {1} Support", rec.CachedLabel, GetSpecializationName(rec.Specialization, false));

            if (Find.LetterStack != null)
            {
                Find.LetterStack.ReceiveLetter(letterTitle, detailText, LetterDefOf.PositiveEvent);
            }

            feedbackMessage = ja
                ? string.Format("{0} で「{1}」の定期恩恵を受け取りました。", rec.CachedLabel, GetSpecializationName(rec.Specialization, true))
                : string.Format("Claimed {1} periodic support for {0}.", rec.CachedLabel, GetSpecializationName(rec.Specialization, false));
            return true;
        }

        private string ExecuteMedicalHubSupport(Map map, PlayerCityProgressRecord rec, bool ja)
        {
            int industrialCount = rec.CurrentTier >= 4 ? 14 : (rec.CurrentTier >= 3 ? 10 : 6);
            int herbalCount = rec.CurrentTier >= 4 ? 16 : (rec.CurrentTier >= 3 ? 12 : 8);

            List<Thing> things = new List<Thing>();
            ThingDef industrialMed = DefDatabase<ThingDef>.GetNamedSilentFail("MedicineIndustrial");
            ThingDef herbalMed = DefDatabase<ThingDef>.GetNamedSilentFail("MedicineHerbal");
            if (industrialMed != null)
            {
                AddSplitThings(things, industrialMed, industrialCount);
            }
            if (herbalMed != null)
            {
                AddSplitThings(things, herbalMed, herbalCount);
            }
            DropThingsSafely(map, things);
            rec.LastSupportTick = Find.TickManager.TicksGame;

            int boostedColonists = BoostColonistMorale(map, 0.18f, 0.28f);

            if (ja)
            {
                return string.Format(
                    "{0}（{1}）の地域医療拠点へ定期支援が届きました。\n\n・医薬品補給ポッドを投下（医薬品 x{2}、薬草 x{3}）\n・入植者 {4} 名の心身を温かく労い、士気と娯楽を回復しました。",
                    rec.CachedLabel,
                    GetTierName(rec.CurrentTier, true),
                    industrialCount,
                    herbalCount,
                    boostedColonists);
            }
            return string.Format(
                "Periodic Regional Medical Hub support has arrived at {0} ({1}).\n\n- Medicine supply pod dropped (Medicine x{2}, Herbal Medicine x{3})\n- Warm morale and recreation support boosted {4} colonist(s).",
                rec.CachedLabel,
                GetTierName(rec.CurrentTier, false),
                industrialCount,
                herbalCount,
                boostedColonists);
        }

        private string ExecuteTradeCenterSupport(Map map, PlayerCityProgressRecord rec, bool ja)
        {
            int silverAmount = rec.CurrentTier >= 4 ? 1100 : (rec.CurrentTier >= 3 ? 750 : 450);
            var plan = new Receipt707("city/" + map.uniqueID + "/" + rec.LastSupportTick, "trade", null, 0);
            if (!PaymentBook707.Dispatch(map, plan.Add("Silver", silverAmount, false, null)))
                return null;
            rec.LastSupportTick = Find.TickManager.TicksGame;

            int improvedFactions = AffectPeacefulFactionGoodwill(2, 3);

            if (ja)
            {
                return string.Format(
                    "{0}（{1}）の交易の中心に定期交易配当が到着しました。\n\n・交易配当シルバー {2} を安全分割（上限500/スタック）で投下\n・文化商隊・交易勢力（{3} 勢力）との友好度が +2 向上しました。",
                    rec.CachedLabel,
                    GetTierName(rec.CurrentTier, true),
                    silverAmount,
                    improvedFactions);
            }
            return string.Format(
                "Periodic Trade Center dividend has arrived at {0} ({1}).\n\n- Trade dividend silver x{2} dropped safely (split <=500 per stack)\n- Goodwill increased by +2 with {3} trading faction(s).",
                rec.CachedLabel,
                GetTierName(rec.CurrentTier, false),
                silverAmount,
                improvedFactions);
        }

        private string ExecuteResearchCitySupport(Map map, PlayerCityProgressRecord rec, bool ja)
        {
            int steelCount = rec.CurrentTier >= 4 ? 260 : (rec.CurrentTier >= 3 ? 180 : 120);
            int componentCount = rec.CurrentTier >= 4 ? 8 : (rec.CurrentTier >= 3 ? 6 : 4);

            List<Thing> things = new List<Thing>();
            if (ThingDefOf.Steel != null)
            {
                AddSplitThings(things, ThingDefOf.Steel, steelCount);
            }
            ThingDef compDef = DefDatabase<ThingDef>.GetNamedSilentFail("ComponentIndustrial");
            if (compDef != null)
            {
                AddSplitThings(things, compDef, componentCount);
            }
            DropThingsSafely(map, things);
            rec.LastSupportTick = Find.TickManager.TicksGame;

            string projectName = string.Empty;
            bool appliedResearch = false;
            if (Find.ResearchManager != null)
            {
                ResearchProjectDef currentProj = Find.ResearchManager.GetProject();
                if (currentProj != null)
                {
                    projectName = currentProj.LabelCap.ToString();
                    float rawResearchWork = rec.CurrentTier >= 4 ? 36000f : (rec.CurrentTier >= 3 ? 26000f : 18000f);
                    Find.ResearchManager.ResearchPerformed(rawResearchWork, null);
                    appliedResearch = true;
                }
            }

            if (ja)
            {
                string researchLine = appliedResearch
                    ? string.Format("・進行中の研究「{0}」へ共同研究の進捗ボーナスを付与", projectName)
                    : "・進行中の研究プロジェクトが未選択だったため、資材支援のみ実施しました";
                return string.Format(
                    "{0}（{1}）の共同研究都市へ学術協力と資材が届きました。\n\n{2}\n・研究資材ポッドを投下（スチール x{3}、コンポーネント x{4}）",
                    rec.CachedLabel,
                    GetTierName(rec.CurrentTier, true),
                    researchLine,
                    steelCount,
                    componentCount);
            }
            string enResearchLine = appliedResearch
                ? string.Format("- Added joint research progress bonus to active project: {0}", projectName)
                : "- No active research project selected; delivered material support only";
            return string.Format(
                "Periodic Joint Research City support has arrived at {0} ({1}).\n\n{2}\n- Research material pod dropped (Steel x{3}, Components x{4})",
                rec.CachedLabel,
                GetTierName(rec.CurrentTier, false),
                enResearchLine,
                steelCount,
                componentCount);
        }

        private string ExecuteHeritageCapitalSupport(Map map, PlayerCityProgressRecord rec, bool ja)
        {
            int improvedFactions = AffectPeacefulFactionGoodwill(2, 0);
            int boostedColonists = BoostColonistMorale(map, 0.22f, 0.30f);

            if (ja)
            {
                return string.Format(
                    "{0}（{1}）の文化遺産の都で交流祭典が催されました。\n\n・継承圏六国家を含む友好対象 {2} 勢力すべてとの友好度が +2 向上\n・入植者 {3} 名の誇りと士気が高まりました。",
                    rec.CachedLabel,
                    GetTierName(rec.CurrentTier, true),
                    improvedFactions,
                    boostedColonists);
            }
            return string.Format(
                "A cultural exchange festival was held at {0} ({1}).\n\n- Goodwill increased by +2 with all {2} eligible nation(s)\n- Morale and recreation boosted for {3} colonist(s).",
                rec.CachedLabel,
                GetTierName(rec.CurrentTier, false),
                improvedFactions,
                boostedColonists);
        }

        private void SendPromotionLetter(PlayerCityProgressRecord rec, int previousTier, PlayerCityMetrics metrics)
        {
            if (Find.LetterStack == null || rec == null)
            {
                return;
            }
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            string prevName = GetTierName(previousTier, ja);
            string nextName = GetTierName(rec.CurrentTier, ja);
            string title = ja
                ? string.Format("【継承圏】{0} が「{1}」へ昇格しました", rec.CachedLabel, nextName)
                : string.Format("[Inheritance] {0} Promoted to {1}", rec.CachedLabel, nextName);

            string body;
            if (ja)
            {
                string extra = rec.CurrentTier == 2
                    ? "\n\n集落への昇格により、平和な街の4専門化（地域医療拠点・交易の中心・共同研究都市・文化遺産の都）が解放されました。"
                    : "\n\n一度到達した段階はヒステリシス（降格保護）により、一時的な遠征や人口変動では即座に降格しません。";
                body = string.Format(
                    "拠点「{0}」が {1} から {2} へ発展しました。\n\n現在実測値：\n・入植者：{3} 名\n・ベッド：{4} 床\n・食料総栄養：{5:0.0}\n・生産/研究設備：{6} 台\n・継承圏文化建築：{7} 棟\n・備蓄シルバー：{8}{9}",
                    rec.CachedLabel,
                    prevName,
                    nextName,
                    metrics.ColonistCount,
                    metrics.BedCount,
                    metrics.FoodNutrition,
                    metrics.ProductionAndResearchCount,
                    metrics.CulturalBuildingCount,
                    metrics.SilverCount,
                    extra);
            }
            else
            {
                string extra = rec.CurrentTier == 2
                    ? "\n\nReaching Settlement unlocks the 4 peaceful city specializations (Medical Hub, Trade Center, Research City, Heritage Capital)."
                    : "\n\nHysteresis protection prevents immediate demotion during temporary expeditions or fluctuations.";
                body = string.Format(
                    "Settlement {0} has advanced from {1} to {2}.\n\nCurrent measurements:\n- Colonists: {3}\n- Beds: {4}\n- Food Nutrition: {5:0.0}\n- Production/Research: {6}\n- Cultural Buildings: {7}\n- Silver Stockpile: {8}{9}",
                    rec.CachedLabel,
                    prevName,
                    nextName,
                    metrics.ColonistCount,
                    metrics.BedCount,
                    metrics.FoodNutrition,
                    metrics.ProductionAndResearchCount,
                    metrics.CulturalBuildingCount,
                    metrics.SilverCount,
                    extra);
            }

            Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.PositiveEvent);
        }

        private void EnsureValidCapital(List<Map> homeMaps)
        {
            if (homeMaps == null || homeMaps.Count == 0)
            {
                return;
            }
            bool hasActiveCapital = false;
            for (int i = 0; i < homeMaps.Count; i++)
            {
                PlayerCityProgressRecord rec = this.GetOrCreateRecord(homeMaps[i]);
                if (rec != null && rec.IsCapital)
                {
                    if (!hasActiveCapital)
                    {
                        hasActiveCapital = true;
                    }
                    else
                    {
                        rec.IsCapital = false;
                    }
                }
            }
            if (!hasActiveCapital)
            {
                PlayerCityProgressRecord first = this.GetOrCreateRecord(homeMaps[0]);
                if (first != null)
                {
                    first.IsCapital = true;
                }
            }
        }

        private static int AffectPeacefulFactionGoodwill(int delta, int maxCount)
        {
            if (!Verse.Prefs.DevMode) return 0;
            if (Find.FactionManager == null || Faction.OfPlayer == null)
            {
                return 0;
            }
            List<Faction> allFactions = Find.FactionManager.AllFactionsListForReading;
            if (allFactions == null)
            {
                return 0;
            }
            List<Faction> candidates = new List<Faction>();
            for (int i = 0; i < allFactions.Count; i++)
            {
                Faction f = allFactions[i];
                if (f == null || f.def == null || f.IsPlayer || f.Hidden || f.defeated)
                {
                    continue;
                }
                if (f.def.permanentEnemy)
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(f.def.defName) && f.def.defName.StartsWith("INH_", StringComparison.Ordinal))
                {
                    candidates.Add(f);
                }
            }
            for (int i = 0; i < allFactions.Count; i++)
            {
                Faction f = allFactions[i];
                if (f == null || f.def == null || f.IsPlayer || f.Hidden || f.defeated)
                {
                    continue;
                }
                if (f.def.permanentEnemy)
                {
                    continue;
                }
                if (!candidates.Contains(f))
                {
                    candidates.Add(f);
                }
            }

            int affected = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (maxCount > 0 && affected >= maxCount)
                {
                    break;
                }
                Faction target = candidates[i];
                target.TryAffectGoodwillWith(Faction.OfPlayer, delta, false, false);
                affected++;
            }
            return affected;
        }

        private static int BoostColonistMorale(Map map, float moodDelta, float joyDelta)
        {
            if (map == null || map.mapPawns == null || map.mapPawns.FreeColonists == null)
            {
                return 0;
            }
            int count = 0;
            List<Pawn> colonists = map.mapPawns.FreeColonists;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn p = colonists[i];
                if (p == null || p.Dead || p.Destroyed || p.needs == null)
                {
                    continue;
                }
                if (p.needs.mood != null)
                {
                    p.needs.mood.CurLevel = Mathf.Min(1f, p.needs.mood.CurLevel + moodDelta);
                }
                if (p.needs.joy != null)
                {
                    p.needs.joy.CurLevel = Mathf.Min(1f, p.needs.joy.CurLevel + joyDelta);
                }
                count++;
            }
            return count;
        }

        private static void AddSplitThings(List<Thing> output, ThingDef def, int totalCount)
        {
            if (output == null || def == null || totalCount <= 0)
            {
                return;
            }
            int stackLimit = def.stackLimit > 0 ? def.stackLimit : 1;
            if (def == ThingDefOf.Silver && stackLimit > SilverSafeStackLimit)
            {
                stackLimit = SilverSafeStackLimit;
            }
            int remaining = totalCount;
            while (remaining > 0)
            {
                int batch = remaining > stackLimit ? stackLimit : remaining;
                Thing thing = ThingMaker.MakeThing(def);
                if (thing != null)
                {
                    thing.stackCount = batch;
                    output.Add(thing);
                }
                remaining -= batch;
            }
        }

        private static void DropThingsSafely(Map map, List<Thing> things)
        {
            if (map == null || things == null || things.Count == 0)
            {
                throw new InvalidOperationException("Missing support cargo.");
            }
            IntVec3 spot = DropCellFinder.TradeDropSpot(map);
            if (!spot.IsValid)
            {
                spot = map.Center;
            }
            DropPodUtility.DropThingsNear(spot, map, things, 110, false, false, true, false);
        }

        private static bool IsMedicineThing(Thing t)
        {
            if (t == null || t.def == null)
            {
                return false;
            }
            if (ThingCategoryDefOf.Medicine != null &&
                t.def.thingCategories != null &&
                t.def.thingCategories.Contains(ThingCategoryDefOf.Medicine))
            {
                return true;
            }
            if (!string.IsNullOrEmpty(t.def.defName))
            {
                if (string.Equals(t.def.defName, "MedicineHerbal", StringComparison.Ordinal) ||
                    string.Equals(t.def.defName, "MedicineIndustrial", StringComparison.Ordinal) ||
                    string.Equals(t.def.defName, "MedicineUltratech", StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static string ResolveMapLabel(Map map)
        {
            if (map == null)
            {
                return "Unknown";
            }
            if (map.Parent != null && !string.IsNullOrEmpty(map.Parent.Label))
            {
                return map.Parent.Label;
            }
            return string.Format("Colony #{0}", map.uniqueID);
        }

        private static Map FindMapById(List<Map> maps, int mapUniqueId)
        {
            if (maps == null)
            {
                return null;
            }
            for (int i = 0; i < maps.Count; i++)
            {
                Map m = maps[i];
                if (m != null && m.uniqueID == mapUniqueId)
                {
                    return m;
                }
            }
            return null;
        }

        private static float SafeRatio(float current, float target)
        {
            if (target <= 0f)
            {
                return 1f;
            }
            return Mathf.Clamp01(current / target);
        }
    }

    public sealed class RimWorld17PlayerCityTierWindow : Window
    {
        private const float LeftPaneWidth = 280f;
        private const float PaneGap = 16f;
        private const float RightPaneWidth = 720f;

        private static readonly Color PanelBgColor = new Color(0.11f, 0.13f, 0.16f, 0.96f);
        private static readonly Color CardBgColor = new Color(0.16f, 0.19f, 0.23f, 0.95f);
        private static readonly Color CardSelectedBgColor = new Color(0.20f, 0.27f, 0.35f, 0.98f);
        private static readonly Color BorderSubtleColor = new Color(0.32f, 0.38f, 0.46f, 0.85f);
        private static readonly Color BorderGoldColor = new Color(0.92f, 0.76f, 0.30f, 1f);
        private static readonly Color BorderActiveSpecColor = new Color(0.36f, 0.76f, 0.56f, 1f);
        private static readonly Color GaugeBgColor = new Color(0.08f, 0.09f, 0.11f, 1f);
        private static readonly Color GaugePassColor = new Color(0.28f, 0.72f, 0.45f, 1f);
        private static readonly Color GaugeWorkColor = new Color(0.84f, 0.58f, 0.22f, 1f);
        private static readonly Color GaugeOverallColor = new Color(0.28f, 0.62f, 0.88f, 1f);
        private static readonly Color WarningBannerColor = new Color(0.55f, 0.34f, 0.10f, 0.95f);
        private static readonly Color MutedTextColor = new Color(0.74f, 0.78f, 0.84f, 1f);

        private int selectedMapId;
        private Vector2 leftScrollPos;
        private Vector2 rightScrollPos;

        public RimWorld17PlayerCityTierWindow()
        {
            this.selectedMapId = -1;
            this.leftScrollPos = Vector2.zero;
            this.rightScrollPos = Vector2.zero;
            this.doCloseX = true;
            this.absorbInputAroundWindow = false;
            this.forcePause = false;
            this.draggable = true;
            this.resizeable = false;
            this.closeOnClickedOutside = false;
        }

        public override Vector2 InitialSize
        {
            get
            {
                return !summary.Expanded ? WindowUi.Size(650f, 284f) : WindowUi.Size(1040f, 680f);
            }
        }

        protected override float Margin
        {
            get
            {
                return 12f;
            }
        }

        private Vector2 viewportScroll;

        private readonly DashboardSummary summary = new DashboardSummary();

        private string[] SummaryLines(bool ja)
        {
            var ctrl = RimWorld17PlayerCityTierController.TryGetCurrent();
            var homes = ctrl == null ? null : ctrl.GetPlayerHomeMaps();
            if (homes == null || homes.Count == 0)
                return new[] { ja ? "自都市の位" : "City rank", ja ? "未入植" : "No settlement", "", ja ? "詳細" : "Details" };
            Map home = ResolveSelectedMap(homes);
            var record = ctrl.FindRecordByMapId(home.uniqueID);
            int tier = record == null ? 1 : record.CurrentTier;
            var metrics = ctrl.MeasureMap(home);
            return new[] { metrics.Label, RimWorld17PlayerCityTierController.GetTierName(tier, ja) +
                (ja ? "　位 " : " · Tier ") + tier,
                tier >= 4 ? metrics.LegacyRequirements(ja) : String.Format(ja ? "入植者 {0}名　ベッド {1}　銀 {2}" : "{0} colonists   {1} beds   {2} silver",
                    metrics.ColonistCount, metrics.BedCount, metrics.SilverCount),
                ja ? "都市・昇格条件" : "Cities & promotion" };
        }

        public override void DoWindowContents(Rect inRect)
        {
            summary.Draw(this, inRect, ref viewportScroll, 1004f, 624f, doCloseButton, DrawContents, SummaryLines);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            bool prevWordWrap = Text.WordWrap;
            Color prevColor = GUI.color;
            Color prevBgColor = GUI.backgroundColor;
            Color prevContentColor = GUI.contentColor;

            try
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                RimWorld17PlayerCityTierController controller = RimWorld17PlayerCityTierController.TryGetCurrent();
                if (controller == null)
                {
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = Color.white;
                    WindowUi.Label(inRect, ja ? "ワールド制御コンポーネントが初期化されていません。" : "World controller is not initialized.");
                    return;
                }

                List<Map> homeMaps = controller.GetPlayerHomeMaps();
                if (homeMaps.Count == 0)
                {
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = Color.white;
                    WindowUi.Label(inRect, ja ? "プレイヤーの本拠地マップが存在しません。" : "No player home settlements available.");
                    return;
                }

                Map selectedMap = this.ResolveSelectedMap(homeMaps);

                Rect leftRect = new Rect(inRect.x, inRect.y, LeftPaneWidth, inRect.height);
                float rightWidth = Mathf.Min(RightPaneWidth, inRect.width - LeftPaneWidth - PaneGap);
                Rect rightRect = new Rect(leftRect.xMax + PaneGap, inRect.y, rightWidth, inRect.height);

                this.DrawLeftPane(leftRect, controller, homeMaps, selectedMap, ja);
                this.DrawRightPane(rightRect, controller, selectedMap, ja);
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                Text.WordWrap = prevWordWrap;
                GUI.color = prevColor;
                GUI.backgroundColor = prevBgColor;
                GUI.contentColor = prevContentColor;
            }
        }

        private Map ResolveSelectedMap(List<Map> homeMaps)
        {
            for (int i = 0; i < homeMaps.Count; i++)
            {
                Map m = homeMaps[i];
                if (m != null && m.uniqueID == this.selectedMapId)
                {
                    return m;
                }
            }
            this.selectedMapId = homeMaps[0].uniqueID;
            return homeMaps[0];
        }

        private void DrawLeftPane(
            Rect rect,
            RimWorld17PlayerCityTierController controller,
            List<Map> homeMaps,
            Map selectedMap,
            bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawColoredBorder(rect, BorderSubtleColor);

            Rect headerRect = new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, 34f);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            WindowUi.Label(headerRect, ja ? "プレイヤー都市一覧" : "Player Settlements");

            Rect subRect = new Rect(rect.x + 10f, headerRect.yMax, rect.width - 20f, 20f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = MutedTextColor;
            WindowUi.Label(
                subRect,
                ja
                    ? string.Format("管理中の本拠地：{0} 拠点", homeMaps.Count)
                    : string.Format("Active Home Maps: {0}", homeMaps.Count));

            Rect listOutRect = new Rect(rect.x + 8f, subRect.yMax + 8f, rect.width - 16f, rect.height - (subRect.yMax - rect.y) - 16f);
            float cardHeight = 104f;
            float cardGap = 8f;
            float viewHeight = Mathf.Max(listOutRect.height - 2f, homeMaps.Count * (cardHeight + cardGap));
            Rect listViewRect = new Rect(0f, 0f, listOutRect.width - 16f, viewHeight);

            WindowUi.BeginScrollView(listOutRect, ref this.leftScrollPos, listViewRect, true);
            try
            {
                float curY = 0f;
                for (int i = 0; i < homeMaps.Count; i++)
                {
                    Map map = homeMaps[i];
                    PlayerCityProgressRecord rec = controller.GetOrCreateRecord(map);
                    PlayerCityMetrics metrics = controller.MeasureMap(map);
                    bool isSelected = selectedMap != null && selectedMap.uniqueID == map.uniqueID;

                    Rect cardRect = new Rect(0f, curY, listViewRect.width, cardHeight);
                    this.DrawCityListCard(cardRect, controller, map, rec, metrics, isSelected, ja);
                    curY += cardHeight + cardGap;
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawCityListCard(
            Rect cardRect,
            RimWorld17PlayerCityTierController controller,
            Map map,
            PlayerCityProgressRecord rec,
            PlayerCityMetrics metrics,
            bool isSelected,
            bool ja)
        {
            Widgets.DrawBoxSolid(cardRect, isSelected ? CardSelectedBgColor : CardBgColor);
            DrawColoredBorder(cardRect, rec.IsCapital ? BorderGoldColor : BorderSubtleColor);

            Rect clickSelectRect = new Rect(cardRect.x, cardRect.y, cardRect.width, cardRect.height - 30f);
            if (Widgets.ButtonInvisible(clickSelectRect, true))
            {
                this.selectedMapId = map.uniqueID;
            }

            Rect nameRect = new Rect(cardRect.x + 8f, cardRect.y + 6f, cardRect.width - 84f, 24f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            WindowUi.Label(nameRect, metrics.Label);

            if (rec.IsCapital)
            {
                Rect capBadgeRect = new Rect(cardRect.xMax - 74f, cardRect.y + 6f, 66f, 22f);
                Widgets.DrawBoxSolid(capBadgeRect, new Color(0.45f, 0.35f, 0.08f, 1f));
                DrawColoredBorder(capBadgeRect, BorderGoldColor);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = BorderGoldColor;
                WindowUi.Label(capBadgeRect, ja ? "★ 主都" : "★ Capital");
            }

            Rect tierRowRect = new Rect(cardRect.x + 8f, cardRect.y + 32f, cardRect.width - 16f, 20f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = new Color(0.68f, 0.88f, 1f, 1f);
            string tierText = RimWorld17PlayerCityTierController.GetTierName(rec.CurrentTier, ja);
            if (rec.MaintenanceWarning)
            {
                tierText = tierText + (ja ? "  [維持警戒]" : "  [Alert]");
                GUI.color = GaugeWorkColor;
            }
            WindowUi.Label(tierRowRect, tierText);

            Rect specRowRect = new Rect(cardRect.x + 8f, cardRect.y + 52f, cardRect.width - 16f, 18f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = rec.Specialization != PlayerCitySpecialization.None ? BorderActiveSpecColor : MutedTextColor;
            string specLabel = ja
                ? string.Format("専門化：{0}", RimWorld17PlayerCityTierController.GetSpecializationName(rec.Specialization, true))
                : string.Format("Focus: {0}", RimWorld17PlayerCityTierController.GetSpecializationName(rec.Specialization, false));
            WindowUi.Label(specRowRect, specLabel);

            Rect btnRect = new Rect(cardRect.x + 8f, cardRect.yMax - 28f, cardRect.width - 16f, 22f);
            Text.Font = GameFont.Tiny;
            GUI.color = Color.white;
            if (rec.IsCapital)
            {
                GUI.color = BorderGoldColor;
                Text.Anchor = TextAnchor.MiddleCenter;
                WindowUi.Label(btnRect, ja ? "現在の主都（種族制限なし）" : "Designated Capital");
            }
            else
            {
                if (WindowUi.ButtonText(btnRect, ja ? "主都に指定" : "Set as Capital", true, true, true))
                {
                    controller.SetCapital(map.uniqueID);
                    this.selectedMapId = map.uniqueID;
                    Messages.Message(
                        ja
                            ? string.Format("「{0}」を新たな主都に指定しました。", metrics.Label)
                            : string.Format("Designated {0} as the new capital.", metrics.Label),
                        MessageTypeDefOf.NeutralEvent,
                        false);
                }
            }
        }

        private void DrawRightPane(
            Rect rect,
            RimWorld17PlayerCityTierController controller,
            Map selectedMap,
            bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawColoredBorder(rect, BorderSubtleColor);

            PlayerCityProgressRecord rec = controller.GetOrCreateRecord(selectedMap);
            PlayerCityMetrics metrics = controller.MeasureMap(selectedMap);

            Rect outRect = new Rect(rect.x + 10f, rect.y + 10f, rect.width - 20f, rect.height - 20f);
            float contentHeight = 650f;
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, contentHeight);

            WindowUi.BeginScrollView(outRect, ref this.rightScrollPos, viewRect, true);
            try
            {
                float curY = 0f;

                // 上段：拠点名・現在段階・総合達成ゲージ・昇格を判定ボタン
                Rect topRect = new Rect(0f, curY, viewRect.width, 114f);
                this.DrawTopSummarySection(topRect, controller, selectedMap, rec, metrics, ja);
                curY = topRect.yMax + 10f;

                // 中段：次の段階への昇格条件チェックリスト（6項目すべて ✓/×＋横ゲージ）
                Rect midRect = new Rect(0f, curY, viewRect.width, 206f);
                this.DrawChecklistSection(midRect, rec, metrics, ja);
                curY = midRect.yMax + 10f;

                // 下段：平和な街の4専門化カード（2×2グリッド）＋7日周期恩恵受領ボタン
                Rect botRect = new Rect(0f, curY, viewRect.width, 284f);
                this.DrawSpecializationSection(botRect, controller, selectedMap, rec, ja);
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawTopSummarySection(
            Rect rect,
            RimWorld17PlayerCityTierController controller,
            Map selectedMap,
            PlayerCityProgressRecord rec,
            PlayerCityMetrics metrics,
            bool ja)
        {
            Widgets.DrawBoxSolid(rect, CardBgColor);
            DrawColoredBorder(rect, rec.IsCapital ? BorderGoldColor : BorderSubtleColor);

            Rect titleRect = new Rect(rect.x + 12f, rect.y + 8f, rect.width - 250f, 30f);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            string headerText = rec.IsCapital
                ? string.Format("★ {0}  —  {1}", metrics.Label, RimWorld17PlayerCityTierController.GetTierName(rec.CurrentTier, ja))
                : string.Format("{0}  —  {1}", metrics.Label, RimWorld17PlayerCityTierController.GetTierName(rec.CurrentTier, ja));
            WindowUi.Label(titleRect, headerText);

            Rect evalBtnRect = new Rect(rect.xMax - 232f, rect.y + 8f, 220f, 32f);
            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            if (Verse.Prefs.DevMode && WindowUi.ButtonText(evalBtnRect, ja ? "昇格を判定" : "Re-evaluate & Check Tier", true, true, true))
            {
                int promoted = controller.EvaluateAllPlayerCities(true);
                string msg;
                if (promoted > 0)
                {
                    msg = ja
                        ? string.Format("再評価完了：{0} 拠点が新たな段階へ昇格しました。", promoted)
                        : string.Format("Re-evaluation complete: {0} city promoted.", promoted);
                }
                else
                {
                    msg = ja
                        ? "再評価完了：現在の実測値を最新化しました。"
                        : "Re-evaluation complete: measurements updated.";
                }
                Messages.Message(msg, MessageTypeDefOf.NeutralEvent, false);
            }

            Rect metaRect = new Rect(rect.x + 12f, titleRect.yMax + 2f, rect.width - 24f, 22f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = MutedTextColor;
            string metaText = ja
                ? string.Format(
                    "最高到達段階：{0} ／ 医薬品備蓄：{1} ／ ヒステリシス保護：有効",
                    RimWorld17PlayerCityTierController.GetTierName(rec.HighestTierReached, true),
                    metrics.MedicineCount)
                : string.Format(
                    "Highest Tier: {0} / Medicine Stock: {1} / Hysteresis Protection: Active",
                    RimWorld17PlayerCityTierController.GetTierName(rec.HighestTierReached, false),
                    metrics.MedicineCount);
            WindowUi.Label(metaRect, metaText);

            if (rec.MaintenanceWarning)
            {
                Rect warnRect = new Rect(rect.x + 12f, metaRect.yMax + 2f, rect.width - 24f, 20f);
                Widgets.DrawBoxSolid(warnRect, WarningBannerColor);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                WindowUi.Label(
                    new Rect(warnRect.x + 6f, warnRect.y, warnRect.width - 12f, warnRect.height),
                    ja
                        ? "基準未達　降格保護中"
                        : "Below target   Tier protected");
            }

            int targetTier = rec.CurrentTier < 5 ? rec.CurrentTier + 1 : 5;
            PlayerCityTierThreshold targetReq = RimWorld17PlayerCityTierController.GetThreshold(targetTier);
            float overallRatio = RimWorld17PlayerCityTierController.ComputeRequirementProgressRatio(metrics, targetReq);

            Rect gaugeLabelRect = new Rect(rect.x + 12f, rect.yMax - 26f, 230f, 20f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            string overallLabel = rec.CurrentTier < 5
                ? (ja
                    ? string.Format("次段階（{0}）総合達成率：{1:0}%", RimWorld17PlayerCityTierController.GetTierName(targetTier, true), overallRatio * 100f)
                    : string.Format("Next Tier ({0}) Progress: {1:0}%", RimWorld17PlayerCityTierController.GetTierName(targetTier, false), overallRatio * 100f))
                : (ja
                    ? string.Format("継承都市 維持達成率：{0:0}%", overallRatio * 100f)
                    : string.Format("Inheritance City Maintenance: {0:0}%", overallRatio * 100f));
            WindowUi.Label(gaugeLabelRect, overallLabel);

            Rect gaugeBarRect = new Rect(gaugeLabelRect.xMax + 8f, rect.yMax - 23f, rect.width - gaugeLabelRect.width - 32f, 14f);
            DrawHorizontalGauge(gaugeBarRect, overallRatio, overallRatio >= 1f ? GaugePassColor : GaugeOverallColor);
        }

        private void DrawChecklistSection(
            Rect rect,
            PlayerCityProgressRecord rec,
            PlayerCityMetrics metrics,
            bool ja)
        {
            Widgets.DrawBoxSolid(rect, CardBgColor);
            DrawColoredBorder(rect, BorderSubtleColor);

            int targetTier = rec.CurrentTier < 5 ? rec.CurrentTier + 1 : 5;
            PlayerCityTierThreshold req = RimWorld17PlayerCityTierController.GetThreshold(targetTier);

            Rect headerRect = new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 24f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            string sectionTitle = rec.CurrentTier < 5
                ? (ja
                    ? string.Format("次の段階（{0}）への昇格条件チェックリスト", RimWorld17PlayerCityTierController.GetTierName(targetTier, true))
                    : string.Format("Promotion Checklist for {0}", RimWorld17PlayerCityTierController.GetTierName(targetTier, false)))
                : (ja
                    ? "最高段階（継承都市）維持基準チェックリスト"
                    : "Inheritance City Maintenance Checklist");
            if (targetTier == 5) sectionTitle = (ja ? "継承都市　" : "Tier 5    ") + metrics.LegacyRequirements(ja);
            WindowUi.Label(headerRect, sectionTitle);

            float colGap = 14f;
            float colWidth = (rect.width - 24f - colGap) * 0.5f;
            float rowHeight = 50f;
            float startY = headerRect.yMax + 6f;

            // 1. 入植者
            this.DrawChecklistItem(
                new Rect(rect.x + 12f, startY, colWidth, rowHeight),
                ja ? "入植者" : "Colonists",
                metrics.ColonistCount,
                req.MinColonists,
                string.Format("{0} / {1}", metrics.ColonistCount, req.MinColonists));

            // 2. ベッド
            this.DrawChecklistItem(
                new Rect(rect.x + 12f + colWidth + colGap, startY, colWidth, rowHeight),
                ja ? "ベッド" : "Beds",
                metrics.BedCount,
                req.MinBeds,
                string.Format("{0} / {1}", metrics.BedCount, req.MinBeds));

            // 3. 食料栄養
            this.DrawChecklistItem(
                new Rect(rect.x + 12f, startY + rowHeight + 4f, colWidth, rowHeight),
                ja ? "食料栄養" : "Food Nutrition",
                metrics.FoodNutrition,
                req.MinFoodNutrition,
                string.Format("{0:0.0} / {1:0.0}", metrics.FoodNutrition, req.MinFoodNutrition));

            // 4. 生産/研究設備
            this.DrawChecklistItem(
                new Rect(rect.x + 12f + colWidth + colGap, startY + rowHeight + 4f, colWidth, rowHeight),
                ja ? "生産/研究設備" : "Production/Research",
                metrics.ProductionAndResearchCount,
                req.MinProductionAndResearch,
                string.Format("{0} / {1}", metrics.ProductionAndResearchCount, req.MinProductionAndResearch));

            // 5. 継承圏文化建築
            this.DrawChecklistItem(
                new Rect(rect.x + 12f, startY + (rowHeight + 4f) * 2f, colWidth, rowHeight),
                ja ? "継承圏文化建築" : "Cultural Buildings",
                metrics.CulturalBuildingCount,
                req.MinCulturalBuildings,
                string.Format("{0} / {1}", metrics.CulturalBuildingCount, req.MinCulturalBuildings));

            // 6. 備蓄シルバー
            this.DrawChecklistItem(
                new Rect(rect.x + 12f + colWidth + colGap, startY + (rowHeight + 4f) * 2f, colWidth, rowHeight),
                ja ? "備蓄シルバー" : "Silver Stockpile",
                metrics.SilverCount,
                req.MinSilver,
                string.Format("{0} / {1}", metrics.SilverCount, req.MinSilver));
        }

        private void DrawChecklistItem(
            Rect rect,
            string label,
            float current,
            float target,
            string valueText)
        {
            bool passed = target <= 0f || current >= target;
            float ratio = target <= 0f ? 1f : Mathf.Clamp01(current / target);

            Widgets.DrawBoxSolid(rect, new Color(0.12f, 0.14f, 0.18f, 0.92f));
            DrawColoredBorder(rect, passed ? new Color(0.24f, 0.56f, 0.36f, 0.85f) : BorderSubtleColor);

            Rect markRect = new Rect(rect.x + 8f, rect.y + 5f, 20f, 20f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = passed ? GaugePassColor : GaugeWorkColor;
            WindowUi.Label(markRect, passed ? "✓" : "×");

            Rect nameRect = new Rect(markRect.xMax + 4f, rect.y + 5f, rect.width - 134f, 20f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            WindowUi.Label(nameRect, label);

            Rect valRect = new Rect(rect.xMax - 102f, rect.y + 5f, 94f, 20f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = passed ? GaugePassColor : Color.white;
            WindowUi.Label(valRect, valueText);

            Rect barRect = new Rect(rect.x + 8f, rect.y + 30f, rect.width - 16f, 11f);
            DrawHorizontalGauge(barRect, ratio, passed ? GaugePassColor : GaugeWorkColor);
        }

        private void DrawSpecializationSection(
            Rect rect,
            RimWorld17PlayerCityTierController controller,
            Map selectedMap,
            PlayerCityProgressRecord rec,
            bool ja)
        {
            Widgets.DrawBoxSolid(rect, CardBgColor);
            DrawColoredBorder(rect, BorderSubtleColor);

            Rect headerRect = new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 24f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            string title = rec.CurrentTier >= 2
                ? (ja ? "平和な街の 4 専門化（7日周期で定期支援を受領可能）" : "Peaceful City Specializations (7-Day Support Cycle)")
                : (ja ? "平和な街の 4 専門化（集落に到達すると解放）" : "Peaceful City Specializations (Unlocks at Settlement)");
            WindowUi.Label(headerRect, title);

            PlayerCitySpecialization[] specs = new PlayerCitySpecialization[]
            {
                PlayerCitySpecialization.MedicalHub,
                PlayerCitySpecialization.TradeCenter,
                PlayerCitySpecialization.ResearchCity,
                PlayerCitySpecialization.HeritageCapital
            };

            float gridGap = 10f;
            float cardW = (rect.width - 24f - gridGap) * 0.5f;
            float cardH = 88f;
            float startY = headerRect.yMax + 6f;

            for (int i = 0; i < specs.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float x = rect.x + 12f + col * (cardW + gridGap);
                float y = startY + row * (cardH + gridGap);
                Rect specRect = new Rect(x, y, cardW, cardH);
                this.DrawSpecializationCard(specRect, controller, selectedMap, rec, specs[i], ja);
            }

            float footerY = startY + (cardH + gridGap) * 2f + 2f;
            string claimStatus;
            bool canClaim = controller.CanClaimSpecializationSupport(rec, selectedMap, out claimStatus);

            Rect statusRect = new Rect(rect.x + 12f, footerY, rect.width - 24f, 18f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = canClaim ? BorderActiveSpecColor : MutedTextColor;
            string activeName = RimWorld17PlayerCityTierController.GetSpecializationName(rec.Specialization, ja);
            WindowUi.Label(
                statusRect,
                ja
                    ? string.Format("選択中の専門化：{0} ／ 状態：{1}", activeName, claimStatus)
                    : string.Format("Active Specialization: {0} / Status: {1}", activeName, claimStatus));

            Rect claimBtnRect = new Rect(rect.x + 12f, statusRect.yMax + 4f, rect.width - 24f, 32f);
            Text.Font = GameFont.Small;
            Color prevBtnBg = GUI.backgroundColor;
            GUI.backgroundColor = canClaim ? new Color(0.24f, 0.58f, 0.42f, 1f) : new Color(0.30f, 0.32f, 0.36f, 1f);
            GUI.color = Color.white;
            string btnLabel = ja
                ? "専門拠点の定期恩恵を受け取る（7日周期）"
                : "Claim Periodic Specialization Support (7-Day Cycle)";
            if (WindowUi.ButtonText(claimBtnRect, btnLabel, true, true, true))
            {
                string feedback;
                bool ok = controller.TryClaimSpecializationSupport(selectedMap.uniqueID, out feedback);
                Messages.Message(
                    feedback,
                    ok ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput,
                    false);
            }
            GUI.backgroundColor = prevBtnBg;
        }

        private void DrawSpecializationCard(
            Rect rect,
            RimWorld17PlayerCityTierController controller,
            Map selectedMap,
            PlayerCityProgressRecord rec,
            PlayerCitySpecialization spec,
            bool ja)
        {
            bool isSelected = rec.Specialization == spec;
            bool unlocked = rec.CurrentTier >= 2;

            Widgets.DrawBoxSolid(rect, isSelected ? CardSelectedBgColor : new Color(0.12f, 0.14f, 0.18f, 0.94f));
            DrawColoredBorder(rect, isSelected ? BorderActiveSpecColor : BorderSubtleColor);

            Rect titleRect = new Rect(rect.x + 8f, rect.y + 5f, rect.width - 16f, 20f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = isSelected ? BorderActiveSpecColor : Color.white;
            WindowUi.Label(titleRect, RimWorld17PlayerCityTierController.GetSpecializationName(spec, ja));

            Rect descRect = new Rect(rect.x + 8f, titleRect.yMax + 1f, rect.width - 16f, 34f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = true;
            GUI.color = MutedTextColor;
            WindowUi.Label(descRect, ja ? "効果（マウスで確認）" : "Hover for effects");
            TooltipHandler.TipRegion(rect, RimWorld17PlayerCityTierController.GetSpecializationSummary(spec, ja));

            Rect btnRect = new Rect(rect.x + 8f, rect.yMax - 24f, rect.width - 16f, 20f);
            Text.Font = GameFont.Tiny;
            GUI.color = Color.white;
            if (!unlocked)
            {
                GUI.color = MutedTextColor;
                Text.Anchor = TextAnchor.MiddleCenter;
                WindowUi.Label(btnRect, ja ? "集落で解放" : "Unlocks at Settlement");
            }
            else if (isSelected)
            {
                GUI.color = BorderActiveSpecColor;
                Text.Anchor = TextAnchor.MiddleCenter;
                WindowUi.Label(btnRect, ja ? "✓ 選択中" : "✓ Selected");
            }
            else
            {
                if (WindowUi.ButtonText(btnRect, ja ? "この専門化を選ぶ" : "Select Specialization", true, true, true))
                {
                    string feedback;
                    bool ok = controller.TrySetSpecialization(selectedMap.uniqueID, spec, out feedback);
                    Messages.Message(
                        feedback,
                        ok ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput,
                        false);
                }
            }
        }

        private static void DrawHorizontalGauge(Rect rect, float ratio, Color fillColor)
        {
            float clamped = Mathf.Clamp01(ratio);
            Widgets.DrawBoxSolid(rect, GaugeBgColor);
            if (clamped > 0f)
            {
                Rect fillRect = new Rect(rect.x + 1f, rect.y + 1f, Mathf.Max(0f, (rect.width - 2f) * clamped), rect.height - 2f);
                Widgets.DrawBoxSolid(fillRect, fillColor);
            }
            DrawColoredBorder(rect, BorderSubtleColor);
        }

        private static void DrawColoredBorder(Rect rect, Color borderColor)
        {
            Color prev = GUI.color;
            GUI.color = borderColor;
            Widgets.DrawBox(rect, 1);
            GUI.color = prev;
        }
    }
}