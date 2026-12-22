using System;
using System.Collections.Generic;
using System.Text;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class OccupiedCityRecord : IExposable
    {
        public string cityId;
        public string cityName;
        public string originalCultureKey;
        public string originalNationId;
        public string controllingNationId;
        public string policyId;
        public int damagePercent;
        public int unrestPercent;
        public int occupiedSinceDay;
        public int lastTaxCollectedDay;
        public int totalTaxCollectedSilver;
        public int reconstructionAidCount;
        public bool returnedToOriginalNation;

        public OccupiedCityRecord()
        {
            cityId = string.Empty;
            cityName = string.Empty;
            originalCultureKey = "forge";
            originalNationId = "forge";
            controllingNationId = "player";
            policyId = RimWorld17OccupationAndEvacuationController.PolicyLocalAutonomy;
            damagePercent = 40;
            unrestPercent = 20;
            occupiedSinceDay = 1;
            lastTaxCollectedDay = -7;
            totalTaxCollectedSilver = 0;
            reconstructionAidCount = 0;
            returnedToOriginalNation = false;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref cityId, "INH_OccEvac_Occ_CityId", string.Empty, false);
            Scribe_Values.Look<string>(ref cityName, "INH_OccEvac_Occ_CityName", string.Empty, false);
            Scribe_Values.Look<string>(ref originalCultureKey, "INH_OccEvac_Occ_OriginalCultureKey", "forge", false);
            Scribe_Values.Look<string>(ref originalNationId, "INH_OccEvac_Occ_OriginalNationId", "forge", false);
            Scribe_Values.Look<string>(ref controllingNationId, "INH_OccEvac_Occ_ControllingNationId", "player", false);
            Scribe_Values.Look<string>(ref policyId, "INH_OccEvac_Occ_PolicyId", RimWorld17OccupationAndEvacuationController.PolicyLocalAutonomy, false);
            Scribe_Values.Look<int>(ref damagePercent, "INH_OccEvac_Occ_DamagePercent", 40, false);
            Scribe_Values.Look<int>(ref unrestPercent, "INH_OccEvac_Occ_UnrestPercent", 20, false);
            Scribe_Values.Look<int>(ref occupiedSinceDay, "INH_OccEvac_Occ_OccupiedSinceDay", 1, false);
            Scribe_Values.Look<int>(ref lastTaxCollectedDay, "INH_OccEvac_Occ_LastTaxCollectedDay", -7, false);
            Scribe_Values.Look<int>(ref totalTaxCollectedSilver, "INH_OccEvac_Occ_TotalTaxCollectedSilver", 0, false);
            Scribe_Values.Look<int>(ref reconstructionAidCount, "INH_OccEvac_Occ_ReconstructionAidCount", 0, false);
            Scribe_Values.Look<bool>(ref returnedToOriginalNation, "INH_OccEvac_Occ_ReturnedToOriginalNation", false, false);
        }
    }

    public sealed class CapturedPlayerCityRecord : IExposable
    {
        public string cityId;
        public string originalCityName;
        public string occupyingNationId;
        public int lostOnDay;
        public int damagePercent;
        public int repairProgressPercent;
        public int buildingCountAtFall;
        public int remainingPrisoners;
        public int remainingOccupiedResidents;
        public int remainingFugitives;
        public int evacuatedColonists;
        public int evacuatedAnimals;
        public float evacuatedSupplyMassKg;
        public float abandonedSupplyMassKg;
        public bool lastCityCampRestart;
        public bool confirmedFall;
        public string status;
        public int liberatedOnDay;
        public int diplomaticSilverCost;
        public int diplomaticGoodwillRequired;

        public CapturedPlayerCityRecord()
        {
            cityId = string.Empty;
            originalCityName = string.Empty;
            occupyingNationId = "skymark";
            lostOnDay = 1;
            damagePercent = 55;
            repairProgressPercent = 0;
            buildingCountAtFall = 0;
            remainingPrisoners = 0;
            remainingOccupiedResidents = 0;
            remainingFugitives = 0;
            evacuatedColonists = 0;
            evacuatedAnimals = 0;
            evacuatedSupplyMassKg = 0f;
            abandonedSupplyMassKg = 0f;
            lastCityCampRestart = false;
            status = RimWorld17OccupationAndEvacuationController.StatusCaptured;
            liberatedOnDay = -1;
            diplomaticSilverCost = 600;
            diplomaticGoodwillRequired = 20;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref cityId, "INH_OccEvac_Cap_CityId", string.Empty, false);
            Scribe_Values.Look<string>(ref originalCityName, "INH_OccEvac_Cap_OriginalCityName", string.Empty, false);
            Scribe_Values.Look<string>(ref occupyingNationId, "INH_OccEvac_Cap_OccupyingNationId", "skymark", false);
            Scribe_Values.Look<int>(ref lostOnDay, "INH_OccEvac_Cap_LostOnDay", 1, false);
            Scribe_Values.Look<int>(ref damagePercent, "INH_OccEvac_Cap_DamagePercent", 55, false);
            Scribe_Values.Look<int>(ref repairProgressPercent, "INH_OccEvac_Cap_RepairProgressPercent", 0, false);
            Scribe_Values.Look<int>(ref buildingCountAtFall, "INH_OccEvac_Cap_BuildingCountAtFall", 0, false);
            Scribe_Values.Look<int>(ref remainingPrisoners, "INH_OccEvac_Cap_RemainingPrisoners", 0, false);
            Scribe_Values.Look<int>(ref remainingOccupiedResidents, "INH_OccEvac_Cap_RemainingOccupiedResidents", 0, false);
            Scribe_Values.Look<int>(ref remainingFugitives, "INH_OccEvac_Cap_RemainingFugitives", 0, false);
            Scribe_Values.Look<int>(ref evacuatedColonists, "INH_OccEvac_Cap_EvacuatedColonists", 0, false);
            Scribe_Values.Look<int>(ref evacuatedAnimals, "INH_OccEvac_Cap_EvacuatedAnimals", 0, false);
            Scribe_Values.Look<float>(ref evacuatedSupplyMassKg, "INH_OccEvac_Cap_EvacuatedSupplyMassKg", 0f, false);
            Scribe_Values.Look<float>(ref abandonedSupplyMassKg, "INH_OccEvac_Cap_AbandonedSupplyMassKg", 0f, false);
            Scribe_Values.Look<bool>(ref lastCityCampRestart, "INH_OccEvac_Cap_LastCityCampRestart", false, false);
            Scribe_Values.Look<bool>(ref confirmedFall, "INH_OccEvac_Cap_ConfirmedFall", false, false);
            Scribe_Values.Look<string>(ref status, "INH_OccEvac_Cap_Status", RimWorld17OccupationAndEvacuationController.StatusCaptured, false);
            Scribe_Values.Look<int>(ref liberatedOnDay, "INH_OccEvac_Cap_LiberatedOnDay", -1, false);
            Scribe_Values.Look<int>(ref diplomaticSilverCost, "INH_OccEvac_Cap_DiplomaticSilverCost", 600, false);
            Scribe_Values.Look<int>(ref diplomaticGoodwillRequired, "INH_OccEvac_Cap_DiplomaticGoodwillRequired", 20, false);
        }
    }

    public sealed class RimWorld17OccupationAndEvacuationController : WorldComponent
    {
        public const string PolicyLocalAutonomy = "LocalAutonomy";
        public const string PolicyJointAdmin = "JointAdmin";
        public const string PolicyDirectRule = "DirectRule";

        public const string StatusCaptured = "Captured";
        public const string StatusAssaultInProgress = "AssaultInProgress";
        public const string StatusLiberatedMilitary = "LiberatedMilitary";
        public const string StatusReturnedDiplomatic = "ReturnedDiplomatic";

        public const int TaxCycleDays = 7;
        public const int ReconstructionAidSteelCost = 30;
        public const int DiplomaticReturnGoodwillGain = 0;

        public sealed class NetTaxBreakdown
        {
            public int baseGrossSilver;
            public int operatingRatePercent;
            public int effectiveGrossSilver;
            public int garrisonCostSilver;
            public int reconstructionCostSilver;
            public int netTaxSilver;
            public int daysUntilNextCollection;
            public bool canCollectNow;
        }

        public sealed class EvacuationPlanSnapshot
        {
            public bool hasPlayerHomeMap;
            public string homeMapLabel;
            public int activeSiegeCount;
            public int totalColonists;
            public int priorityChildren;
            public int priorityInjured;
            public int healthyAdults;
            public int packAnimals;
            public int otherAnimals;
            public int colonistBuildingCount;
            public float colonistCarryCapacityKg;
            public float animalCarryCapacityKg;
            public float totalCarryCapacityKg;
            public int foodCount;
            public float foodMassKg;
            public int medicineCount;
            public float medicineMassKg;
            public int silverCount;
            public float silverMassKg;
            public int componentCount;
            public float componentMassKg;
            public float totalPrioritySupplyMassKg;
            public float loadableSupplyMassKg;
            public float abandonedSupplyMassKg;
            public float capacityUsageRatio;
            public bool isSafeEvacuation;
        }

        private sealed class NationPreset
        {
            public readonly string nationId;
            public readonly string cultureKey;
            public readonly string nameJa;
            public readonly string nameEn;
            public readonly string cultureJa;
            public readonly string cultureEn;
            public readonly string sampleCityJa;
            public readonly string sampleCityEn;

            public NationPreset(
                string nationId,
                string cultureKey,
                string nameJa,
                string nameEn,
                string cultureJa,
                string cultureEn,
                string sampleCityJa,
                string sampleCityEn)
            {
                this.nationId = nationId;
                this.cultureKey = cultureKey;
                this.nameJa = nameJa;
                this.nameEn = nameEn;
                this.cultureJa = cultureJa;
                this.cultureEn = cultureEn;
                this.sampleCityJa = sampleCityJa;
                this.sampleCityEn = sampleCityEn;
            }
        }

        private static readonly NationPreset[] NationPresets = new NationPreset[]
        {
            new NationPreset("starmound", "starmound", "碑原評議会", "Stelefield Council", "星墓文化", "Starmound Culture", "星墓・第一碑庭", "First Stele Court"),
            new NationPreset("irontree", "irontree", "根海共同体", "Rootsea Commonwealth", "鉄樹文化", "Irontree Culture", "鉄樹・万根の庭", "Garden of Ten Thousand Roots"),
            new NationPreset("forge", "forge", "炉路氏族連盟", "Forgeroad Clan League", "炉文化", "Forge Culture", "炉・千炉環", "Thousand-Hearth Ring"),
            new NationPreset("whitecrown", "whitecrown", "白冠諸侯盟約", "Whitecrown Compact", "白冠文化", "Whitecrown Culture", "白冠・白冠の座", "Seat of Whitecrown"),
            new NationPreset("tidering", "tidering", "潮衡水務連邦", "Tidebalance Hydro-Federation", "潮環文化", "Tidering Culture", "潮環・分水の都", "City of Divided Waters"),
            new NationPreset("skymark", "skymark", "遠標観測同盟", "Farbeacon Observatory League", "空標文化", "Skymark Culture", "空標・灯群台", "Lantern Array")
        };

        private List<OccupiedCityRecord> occupiedCities;
        private List<CapturedPlayerCityRecord> capturedPlayerCities;
        private List<string> operationLogs;
        private int lastProcessedDay;
        private int nextRecordSequence;
        private int presetCursor;
        private bool lastCityCampModeActive;
        private bool negotiatingRecovery;
        private string lastCampSummary;

        public RimWorld17OccupationAndEvacuationController(RimWorld.Planet.World world)
            : base(world)
        {
            occupiedCities = new List<OccupiedCityRecord>();
            capturedPlayerCities = new List<CapturedPlayerCityRecord>();
            operationLogs = new List<string>();
            lastProcessedDay = 0;
            nextRecordSequence = 1;
            presetCursor = 0;
            lastCityCampModeActive = false;
            lastCampSummary = string.Empty;
        }

        public static RimWorld17OccupationAndEvacuationController Current
        {
            get
            {
                if (Find.World == null)
                {
                    return null;
                }
                return Find.World.GetComponent<RimWorld17OccupationAndEvacuationController>();
            }
        }

        public List<OccupiedCityRecord> OccupiedCities
        {
            get
            {
                EnsureCollections();
                return occupiedCities;
            }
        }

        public List<CapturedPlayerCityRecord> CapturedPlayerCities
        {
            get
            {
                EnsureCollections();
                return capturedPlayerCities;
            }
        }

        public List<string> OperationLogs
        {
            get
            {
                EnsureCollections();
                return operationLogs;
            }
        }

        public bool LastCityCampModeActive
        {
            get { return lastCityCampModeActive; }
        }

        public string LastCampSummary
        {
            get { return lastCampSummary != null ? lastCampSummary : string.Empty; }
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            EnsureCollections();
            int currentDay = GetCurrentCampaignDay();
            if (lastProcessedDay < 0 || lastProcessedDay > currentDay)
            {
                lastProcessedDay = currentDay;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            EnsureCollections();

            Scribe_Collections.Look<OccupiedCityRecord>(ref occupiedCities, "INH_OccEvac_OccupiedCities", LookMode.Deep);
            Scribe_Collections.Look<CapturedPlayerCityRecord>(ref capturedPlayerCities, "INH_OccEvac_CapturedPlayerCities", LookMode.Deep);
            Scribe_Collections.Look<string>(ref operationLogs, "INH_OccEvac_OperationLogs", LookMode.Value);
            Scribe_Values.Look<int>(ref lastProcessedDay, "INH_OccEvac_LastProcessedDay", 0, false);
            Scribe_Values.Look<int>(ref nextRecordSequence, "INH_OccEvac_NextRecordSequence", 1, false);
            Scribe_Values.Look<int>(ref presetCursor, "INH_OccEvac_PresetCursor", 0, false);
            Scribe_Values.Look<bool>(ref lastCityCampModeActive, "INH_OccEvac_LastCityCampModeActive", false, false);
            Scribe_Values.Look<string>(ref lastCampSummary, "INH_OccEvac_LastCampSummary", string.Empty, false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureCollections();
            }
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            if (Find.TickManager == null)
            {
                return;
            }
            if ((GenTicks.TicksAbs % 2500) != 0)
            {
                return;
            }

            int currentDay = GetCurrentCampaignDay();
            if (lastProcessedDay < 0 || lastProcessedDay > currentDay)
            {
                lastProcessedDay = currentDay;
                return;
            }
            if (currentDay <= lastProcessedDay)
            {
                return;
            }

            int elapsedDays = currentDay - lastProcessedDay;
            if (elapsedDays > 14)
            {
                elapsedDays = 14;
            }
            lastProcessedDay = currentDay;
            AdvanceDailySimulation(elapsedDays);
        }

        public int GetCurrentCampaignDay()
        {
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host != null && host.IsEnabled && host.Campaign != null && host.Campaign.World != null)
            {
                if (host.Campaign.CurrentDay >= 0)
                {
                    return host.Campaign.CurrentDay;
                }
            }
            // A campaign created in an existing world starts at its own day zero.
            return 0;
        }

        public int GetActiveSiegeCount()
        {
            RimWorld17CityDefenseAndLiberationController defCtrl = RimWorld17CityDefenseAndLiberationController.Current;
            if (defCtrl != null && defCtrl.ActiveSieges != null)
            {
                return defCtrl.ActiveSieges.Count;
            }
            return 0;
        }

        private bool taxInProgress;
        public OccupiedCityRecord StartProvisionalProtection()
        {
            if (!Prefs.DevMode) return null;
            EnsureCollections();
            bool ja = IsJapanese();
            int index = presetCursor % NationPresets.Length;
            presetCursor++;
            NationPreset preset = NationPresets[index];
            int currentDay = GetCurrentCampaignDay();
            int seq = nextRecordSequence;
            nextRecordSequence++;

            OccupiedCityRecord rec = new OccupiedCityRecord();
            rec.cityId = string.Format("occ_city_{0:00}", seq);
            rec.cityName = string.Format("{0} #{1}", ja ? preset.sampleCityJa : preset.sampleCityEn, seq);
            rec.originalCultureKey = preset.cultureKey;
            rec.originalNationId = preset.nationId;
            rec.controllingNationId = "player";
            rec.policyId = PolicyLocalAutonomy;
            rec.damagePercent = 45;
            rec.unrestPercent = 20;
            rec.occupiedSinceDay = currentDay;
            rec.lastTaxCollectedDay = currentDay;
            rec.totalTaxCollectedSilver = 0;
            rec.reconstructionAidCount = 0;
            rec.returnedToOriginalNation = false;

            occupiedCities.Insert(0, rec);

            string logMsg = ja
                ? string.Format("Day {0}: {1}（元文化：{2}）の暫定保護統治を開始しました。", currentDay, rec.cityName, GetCultureLabel(rec.originalCultureKey, true))
                : string.Format("Day {0}: Started provisional protection of {1} (Original culture: {2}).", currentDay, rec.cityName, GetCultureLabel(rec.originalCultureKey, false));
            AppendLog(logMsg);
            SendLetterSafe(
                ja ? "暫定保護統治の開始" : "Provisional Protection Started",
                logMsg,
                LetterDefOf.NeutralEvent);
            return rec;
        }

        public bool SetGovernancePolicy(string cityId, string newPolicyId, out string feedback)
        {
            bool ja = IsJapanese();
            OccupiedCityRecord rec = FindOccupiedCity(cityId);
            if (rec == null)
            {
                feedback = ja ? "対象の占領都市が見つかりません。" : "Target occupied city not found.";
                return false;
            }
            if (rec.returnedToOriginalNation || !string.Equals(rec.controllingNationId, "player", StringComparison.OrdinalIgnoreCase))
            {
                feedback = ja ? "返還済みまたはプレイヤー管理外の都市は方針を変更できません。" : "Cannot change policy for a returned or non-player controlled city.";
                return false;
            }
            if (!IsValidPolicy(newPolicyId))
            {
                feedback = ja ? "不正な統治方針です。" : "Invalid governance policy.";
                return false;
            }
            if (string.Equals(rec.policyId, newPolicyId, StringComparison.Ordinal))
            {
                feedback = ja ? "すでに選択中の統治方針です。" : "This governance policy is already active.";
                return false;
            }

            rec.policyId = newPolicyId;
            if (string.Equals(newPolicyId, PolicyDirectRule, StringComparison.Ordinal))
            {
                rec.unrestPercent = ClampInt(rec.unrestPercent + 8, 0, 100);
            }

            string policyLabel = GetPolicyLabel(newPolicyId, ja);
            feedback = ja
                ? string.Format("{0}の統治方針を「{1}」へ変更しました。", rec.cityName, policyLabel)
                : string.Format("Switched {0} governance policy to {1}.", rec.cityName, policyLabel);
            AppendLog(string.Format("Day {0}: {1}", GetCurrentCampaignDay(), feedback));
            return true;
        }

        internal bool HasVerifiedOccupation(OccupiedCityRecord rec)
        {
            if (rec == null || rec.returnedToOriginalNation || rec.controllingNationId != "player"
                || string.IsNullOrEmpty(rec.cityId) || rec.cityId.StartsWith("occ_city_", StringComparison.Ordinal)
                || rec.occupiedSinceDay < 1 || occupiedCities == null) return false;
            int matches = 0;
            foreach (OccupiedCityRecord row in occupiedCities)
                if (row != null && row.cityId == rec.cityId) matches++;
            if (matches != 1 || !occupiedCities.Contains(rec)) return false;

            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null) return false;
            InheritanceCampaignFacade campaign = host.Campaign;
            if (campaign.World == null || campaign.World.IsFaulted || campaign.StartRoute == null
                || campaign.Simulator == null || campaign.Simulator.TurnLengthTicks <= 0
                || campaign.CurrentDay < rec.occupiedSinceDay) return false;
            foreach (WorldBaselineCity city in campaign.World.BaselineCities)
            {
                if (city.CityId != rec.cityId) continue;
                if (city.InitialOwnerNationId != rec.originalNationId || city.CultureKey != rec.originalCultureKey
                    || campaign.World.GetCityGovernanceStatus(city.CityId, campaign.CurrentTick) != CityGovernanceStatus.Occupied
                    || campaign.World.GetCityController(city.CityId, campaign.CurrentTick) != (RimWorld17TerritoryGovernanceAndIndependenceController.Active ? TerritoryGovernanceState.PlayerKey : campaign.StartRoute.Id))
                    return false;
                // Do not reuse a ledger row from a previous occupation of this city.
                CityGovernanceTransitionRecord latest = null;
                foreach (CityGovernanceTransitionRecord change in campaign.World.GovernanceJournal)
                    if (change.CityId == city.CityId && change.Tick <= campaign.CurrentTick) latest = change;
                return latest != null && campaign.CurrentTick - latest.Tick >=
                    (long)(campaign.CurrentDay - rec.occupiedSinceDay) * campaign.Simulator.TurnLengthTicks;
            }
            return false;
        }
        public NetTaxBreakdown CalculateNetTaxBreakdown(OccupiedCityRecord rec)
        {
            NetTaxBreakdown result = new NetTaxBreakdown();
            if (!HasVerifiedOccupation(rec))
            {
                return result;
            }

            int baseGross = GetBaseGrossSilverForPolicy(rec.policyId);
            int operatingRate = ClampInt(100 - rec.damagePercent, 15, 100);
            int effectiveGross = Mathf.RoundToInt(baseGross * (operatingRate / 100f));

            int policyGarrison = 20;
            float reconFactor = 0.35f;
            if (string.Equals(rec.policyId, PolicyJointAdmin, StringComparison.Ordinal))
            {
                policyGarrison = 35;
                reconFactor = 0.50f;
            }
            else if (string.Equals(rec.policyId, PolicyDirectRule, StringComparison.Ordinal))
            {
                policyGarrison = 65;
                reconFactor = 0.30f;
            }

            int garrisonCost = policyGarrison + (rec.unrestPercent / 4);
            int reconstructionCost = rec.damagePercent > 0 ? Mathf.RoundToInt(rec.damagePercent * reconFactor) : 0;
            int netSilver = effectiveGross - garrisonCost - reconstructionCost;
            if (netSilver < 0)
            {
                netSilver = 0;
            }

            int currentDay = GetCurrentCampaignDay();
            int since = Math.Max(rec.occupiedSinceDay, rec.lastTaxCollectedDay);
            int daysRemaining = since > currentDay ? TaxCycleDays : Math.Max(0, TaxCycleDays - (currentDay - since));

            result.baseGrossSilver = baseGross;
            result.operatingRatePercent = operatingRate;
            result.effectiveGrossSilver = effectiveGross;
            result.garrisonCostSilver = garrisonCost;
            result.reconstructionCostSilver = reconstructionCost;
            result.netTaxSilver = netSilver;
            result.daysUntilNextCollection = daysRemaining;
            result.canCollectNow = (daysRemaining == 0) && (netSilver > 0);
            return result;
        }

        public string BuildUnrestReasonSummary(OccupiedCityRecord rec, bool ja)
        {
            if (rec == null)
            {
                return string.Empty;
            }
            if (rec.returnedToOriginalNation)
            {
                return ja ? "旧国へ返還済みのため反乱リスクはありません。" : "Returned to original nation; no rebellion risk.";
            }

            List<string> reasons = new List<string>();
            if (rec.damagePercent >= 25)
            {
                reasons.Add(ja
                    ? string.Format("被害残存({0}%)", rec.damagePercent)
                    : string.Format("Remaining damage ({0}%)", rec.damagePercent));
            }
            if (string.Equals(rec.policyId, PolicyDirectRule, StringComparison.Ordinal))
            {
                reasons.Add(ja ? "直接統治による文化・行政摩擦" : "Direct rule cultural and administrative friction");
                reasons.Add(ja ? "高税負担と守備隊駐留圧" : "Heavy tax burden and garrison pressure");
            }
            else if (string.Equals(rec.policyId, PolicyJointAdmin, StringComparison.Ordinal))
            {
                reasons.Add(ja ? "共同行政の中程度税負担" : "Moderate joint administration tax burden");
            }
            else
            {
                reasons.Add(ja ? "現地自治により摩擦は最小限" : "Minimal friction under local autonomy");
            }

            if (rec.unrestPercent >= 65)
            {
                reasons.Add(ja ? "反乱兆候あり（早急な復興支援または返還を推奨）" : "Rebellion signs active (reconstruction aid or return recommended)");
            }

            return string.Join(ja ? " ／ " : " / ", reasons.ToArray());
        }

        public bool CollectNetTax(string cityId, out string feedback)
        {
            bool ja = IsJapanese();
            OccupiedCityRecord rec = FindOccupiedCity(cityId);
            if (rec == null)
            {
                feedback = ja ? "対象の占領都市が見つかりません。" : "Target occupied city not found.";
                return false;
            }
            if (rec.returnedToOriginalNation || !string.Equals(rec.controllingNationId, "player", StringComparison.OrdinalIgnoreCase))
            {
                feedback = ja ? "プレイヤー管理下の都市ではないため徴税できません。" : "City is not under player control.";
                return false;
            }

            NetTaxBreakdown tax = CalculateNetTaxBreakdown(rec);
            if (tax.daysUntilNextCollection > 0)
            {
                feedback = ja
                    ? string.Format("二重徴税防止のため、次回の純税収受領まであと {0} 日待機が必要です。", tax.daysUntilNextCollection)
                    : string.Format("Double taxation prevention: wait {0} more day(s) before next tax collection.", tax.daysUntilNextCollection);
                return false;
            }
            if (!tax.canCollectNow)
            {
                feedback = ja
                    ? "被害度または守備・復興費が高く、現在の純税収は 0 シルバーです。先に復興を進めてください。"
                    : "Net tax is 0 silver due to damage, garrison, or reconstruction costs. Repair the city first.";
                return false;
            }

            Map homeMap = FindPrimaryPlayerHomeMap();
            if (homeMap == null)
            {
                feedback = ja ? "シルバーを受け取る本拠地マップが存在しません。" : "No player home map available to receive silver.";
                return false;
            }

            if (taxInProgress)
            {
                feedback = ja ? "徴税処理中です。" : "Collection in progress.";
                return false;
            }
            int currentDay = GetCurrentCampaignDay();
            taxInProgress = true;
            try
            {
                DropSilverSplitSafe(homeMap, tax.netTaxSilver);
                rec.lastTaxCollectedDay = currentDay;
            }
            finally
            {
                taxInProgress = false;
            }
            rec.totalTaxCollectedSilver += tax.netTaxSilver;

            if (string.Equals(rec.policyId, PolicyDirectRule, StringComparison.Ordinal))
            {
                rec.unrestPercent = ClampInt(rec.unrestPercent + 6, 0, 100);
            }
            else if (string.Equals(rec.policyId, PolicyJointAdmin, StringComparison.Ordinal))
            {
                rec.unrestPercent = ClampInt(rec.unrestPercent + 2, 0, 100);
            }

            feedback = ja
                ? string.Format("{0}から純税収 {1} シルバーを受領しました（稼働率 {2}%・守備費 {3}・復興費 {4} 控除済）。",
                    rec.cityName, tax.netTaxSilver, tax.operatingRatePercent, tax.garrisonCostSilver, tax.reconstructionCostSilver)
                : string.Format("Collected {1} net silver from {0} (Operating {2}%, garrison {3}, reconstruction {4} deducted).",
                    rec.cityName, tax.netTaxSilver, tax.operatingRatePercent, tax.garrisonCostSilver, tax.reconstructionCostSilver);

            AppendLog(string.Format("Day {0}: {1}", currentDay, feedback));
            SendLetterSafe(
                ja ? "占領都市の純税収受領" : "Occupied City Net Tax Received",
                feedback,
                LetterDefOf.PositiveEvent);
            return true;
        }

        public bool SendReconstructionAid(string cityId, out string feedback)
        {
            bool ja = IsJapanese();
            OccupiedCityRecord rec = FindOccupiedCity(cityId);
            if (rec == null)
            {
                feedback = ja ? "対象の占領都市が見つかりません。" : "Target occupied city not found.";
                return false;
            }
            if (rec.returnedToOriginalNation || !string.Equals(rec.controllingNationId, "player", StringComparison.OrdinalIgnoreCase))
            {
                feedback = ja ? "返還済み都市には復興資材支援を行えません。" : "Cannot send reconstruction aid to a returned city.";
                return false;
            }

            if (rec.damagePercent <= 0 && rec.unrestPercent <= 0)
            {
                feedback = ja ? "復興支援が必要な被害や反乱リスクはありません。" : "No damage or unrest requires aid.";
                return false;
            }

            HomePayment payment = HomePayment.Current;
            Map homeMap = payment.Home;
            if (homeMap == null)
            {
                feedback = ja ? "資材を拠出する本拠地マップが見つかりません。" : "No player home map found to supply steel.";
                return false;
            }

            int availableSteel = payment.Count(ThingDefOf.Steel);
            if (availableSteel < ReconstructionAidSteelCost)
            {
                feedback = ja
                    ? string.Format("スチールが不足しています（必要：{0} ／ 現在：{1}）。", ReconstructionAidSteelCost, availableSteel)
                    : string.Format("Insufficient steel (Required: {0} / Available: {1}).", ReconstructionAidSteelCost, availableSteel);
                return false;
            }

            if (!RimWorld17LiveCampaignController.CanIssue(1) || !payment.Pay(ThingDefOf.Steel, ReconstructionAidSteelCost))
            {
                feedback = ja ? "スチールの消費処理に失敗しました。" : "Failed to consume steel from home map.";
                return false;
            }

            rec.damagePercent = ClampInt(rec.damagePercent - 20, 0, 100);
            rec.unrestPercent = ClampInt(rec.unrestPercent - 15, 0, 100);
            rec.reconstructionAidCount++;

            feedback = ja
                ? string.Format("{0}へスチール {1} を送付し復興支援を実施しました（被害度 {2}%・反乱リスク {3}%）。",
                    rec.cityName, ReconstructionAidSteelCost, rec.damagePercent, rec.unrestPercent)
                : string.Format("Sent {1} steel in reconstruction aid to {0} (Damage {2}%, Unrest {3}%).",
                    rec.cityName, ReconstructionAidSteelCost, rec.damagePercent, rec.unrestPercent);

            AppendLog(string.Format("Day {0}: {1}", GetCurrentCampaignDay(), feedback));
            Messages.Message(feedback, MessageTypeDefOf.PositiveEvent, false);
            return true;
        }

        public bool ReturnCityDiplomatically(string cityId, out string feedback)
        {
            bool ja = IsJapanese();
            OccupiedCityRecord rec = FindOccupiedCity(cityId);
            if (rec == null)
            {
                feedback = ja ? "対象の占領都市が見つかりません。" : "Target occupied city not found.";
                return false;
            }
            if (rec.returnedToOriginalNation)
            {
                feedback = ja ? "この都市はすでに旧国へ返還済みです。" : "This city has already been returned.";
                return false;
            }

            rec.controllingNationId = rec.originalNationId;
            rec.returnedToOriginalNation = true;
            rec.unrestPercent = 0;

            string relationResult = String.Empty;

            string nationName = GetNationLabel(rec.originalNationId, ja);
            feedback = ja
                ? string.Format("{0}を元文化（{1}）を保持したまま{2}へ外交返還しました（友好 +{3}）。{4}",
                    rec.cityName,
                    GetCultureLabel(rec.originalCultureKey, true),
                    nationName,
                    DiplomaticReturnGoodwillGain,
                    relationResult.Length > 0 ? " " + relationResult : string.Empty)
                : string.Format("Diplomatically returned {0} (preserving {1}) to {2} (Goodwill +{3}).{4}",
                    rec.cityName,
                    GetCultureLabel(rec.originalCultureKey, false),
                    nationName,
                    DiplomaticReturnGoodwillGain,
                    relationResult.Length > 0 ? " " + relationResult : string.Empty);

            AppendLog(string.Format("Day {0}: {1}", GetCurrentCampaignDay(), feedback));
            SendLetterSafe(
                ja ? "占領都市の外交返還完了" : "Occupied City Returned Diplomatically",
                feedback,
                LetterDefOf.PositiveEvent);
            return true;
        }

        public bool FocusCity(string cityId)
        {
            RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
            if (liveCtrl != null && !string.IsNullOrEmpty(cityId))
            {
                return liveCtrl.FocusCityOnWorldMap(cityId);
            }
            return false;
        }

        public EvacuationPlanSnapshot BuildEvacuationPlanSnapshot()
        {
            EvacuationPlanSnapshot snap = new EvacuationPlanSnapshot();
            snap.activeSiegeCount = GetActiveSiegeCount();

            Map homeMap = FindPrimaryPlayerHomeMap();
            if (homeMap == null)
            {
                snap.hasPlayerHomeMap = false;
                snap.homeMapLabel = IsJapanese() ? "本拠地マップなし" : "No player home map";
                return snap;
            }

            snap.hasPlayerHomeMap = true;
            snap.homeMapLabel = homeMap.Parent != null && !string.IsNullOrEmpty(homeMap.Parent.LabelCap)
                ? homeMap.Parent.LabelCap
                : (IsJapanese() ? "プレイヤー本拠地" : "Player Home");

            if (homeMap.listerBuildings != null && homeMap.listerBuildings.allBuildingsColonist != null)
            {
                snap.colonistBuildingCount = homeMap.listerBuildings.allBuildingsColonist.Count;
            }

            if (homeMap.mapPawns != null)
            {
                List<Pawn> colonists = homeMap.mapPawns.FreeColonists;
                if (colonists != null)
                {
                    for (int i = 0; i < colonists.Count; i++)
                    {
                        Pawn p = colonists[i];
                        if (p == null || p.Dead)
                        {
                            continue;
                        }
                        snap.totalColonists++;
                        bool isChild = IsChildSafe(p);
                        bool isInjured = IsInjuredSafe(p);
                        if (isChild)
                        {
                            snap.priorityChildren++;
                        }
                        else if (isInjured)
                        {
                            snap.priorityInjured++;
                        }
                        else
                        {
                            snap.healthyAdults++;
                        }

                        float cap = MassUtility.Capacity(p);
                        if (cap > 0f)
                        {
                            snap.colonistCarryCapacityKg += cap;
                        }
                    }
                }

                List<Pawn> animals = homeMap.mapPawns.SpawnedColonyAnimals;
                if (animals != null)
                {
                    for (int i = 0; i < animals.Count; i++)
                    {
                        Pawn a = animals[i];
                        if (a == null || a.Dead)
                        {
                            continue;
                        }
                        float cap = MassUtility.Capacity(a);
                        if (cap > 0f && a.RaceProps != null && a.RaceProps.packAnimal)
                        {
                            snap.packAnimals++;
                            snap.animalCarryCapacityKg += cap;
                        }
                        else
                        {
                            snap.otherAnimals++;
                        }
                    }
                }
            }

            snap.totalCarryCapacityKg = snap.colonistCarryCapacityKg + snap.animalCarryCapacityKg;

            if (homeMap.listerThings != null)
            {
                List<Thing> haulables = homeMap.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver);
                if (haulables != null)
                {
                    for (int i = 0; i < haulables.Count; i++)
                    {
                        Thing t = haulables[i];
                        if (t == null || t.Destroyed || !t.Spawned || t.def == null)
                        {
                            continue;
                        }
                        if (t.IsForbidden(Faction.OfPlayer))
                        {
                            continue;
                        }

                        float mass = t.GetStatValue(StatDefOf.Mass) * t.stackCount;
                        if (t.def == ThingDefOf.Silver)
                        {
                            snap.silverCount += t.stackCount;
                            snap.silverMassKg += mass;
                        }
                        else if (t.def == ThingDefOf.ComponentIndustrial || t.def == ThingDefOf.ComponentSpacer)
                        {
                            snap.componentCount += t.stackCount;
                            snap.componentMassKg += mass;
                        }
                        else if (t.def.IsMedicine)
                        {
                            snap.medicineCount += t.stackCount;
                            snap.medicineMassKg += mass;
                        }
                        else if (IsHumanFoodSafe(t.def))
                        {
                            snap.foodCount += t.stackCount;
                            snap.foodMassKg += mass;
                        }
                    }
                }
            }

            snap.totalPrioritySupplyMassKg = snap.foodMassKg + snap.medicineMassKg + snap.silverMassKg + snap.componentMassKg;
            if (snap.totalPrioritySupplyMassKg <= snap.totalCarryCapacityKg)
            {
                snap.loadableSupplyMassKg = snap.totalPrioritySupplyMassKg;
                snap.abandonedSupplyMassKg = 0f;
            }
            else
            {
                snap.loadableSupplyMassKg = snap.totalCarryCapacityKg;
                snap.abandonedSupplyMassKg = snap.totalPrioritySupplyMassKg - snap.totalCarryCapacityKg;
            }

            if (snap.totalCarryCapacityKg > 0.01f)
            {
                snap.capacityUsageRatio = snap.totalPrioritySupplyMassKg / snap.totalCarryCapacityKg;
            }
            else
            {
                snap.capacityUsageRatio = snap.totalPrioritySupplyMassKg > 0f ? 2f : 0f;
            }

            snap.isSafeEvacuation = snap.totalColonists > 0 && snap.abandonedSupplyMassKg <= 0.01f;
            return snap;
        }

        public CapturedPlayerCityRecord ExecutePriorityEvacuationAndRecordFall(bool asLastCityCampRestart, out string feedback)
        {
            EnsureCollections();
            bool ja = IsJapanese();
            EvacuationPlanSnapshot snap = BuildEvacuationPlanSnapshot();
            if (!snap.hasPlayerHomeMap || snap.totalColonists <= 0 ||
                (asLastCityCampRestart && lastCityCampModeActive))
            {
                feedback = ja ? "有人の本拠地と野営状態を確認してください。" : "Check populated home and camp status.";
                return null;
            }
            if (nextRecordSequence <= 0 || nextRecordSequence == int.MaxValue ||
                FindCapturedCity(string.Format("lost_player_city_{0:00}", nextRecordSequence)) != null)
            {
                feedback = ja ? "失陥記録の連番を確認してください。" : "Invalid or duplicate fall ID.";
                return null;
            }
            int currentDay = GetCurrentCampaignDay();
            int seq = nextRecordSequence;
            nextRecordSequence++;

            int nationIdx = (seq - 1) % NationPresets.Length;
            NationPreset occupier = NationPresets[nationIdx];

            CapturedPlayerCityRecord rec = new CapturedPlayerCityRecord();
            rec.cityId = string.Format("lost_player_city_{0:00}", seq);
            rec.confirmedFall = false;
            rec.originalCityName = snap.homeMapLabel;
            rec.occupyingNationId = occupier.nationId;
            rec.lostOnDay = currentDay;
            rec.damagePercent = asLastCityCampRestart ? 70 : 50;
            rec.repairProgressPercent = 0;
            rec.buildingCountAtFall = snap.colonistBuildingCount;

            int priorityTotal = snap.priorityChildren + snap.priorityInjured;
            int evacuatedCount = snap.totalColonists > 0 ? snap.totalColonists : 0;
            int residualBase = snap.totalColonists > 3 ? (snap.totalColonists / 4) : 1;
            if (evacuatedCount > residualBase)
            {
                evacuatedCount = evacuatedCount - residualBase;
            }
            if (evacuatedCount < priorityTotal && priorityTotal <= snap.totalColonists)
            {
                evacuatedCount = priorityTotal;
            }

            rec.evacuatedColonists = evacuatedCount;
            rec.evacuatedAnimals = snap.packAnimals;
            rec.evacuatedSupplyMassKg = snap.loadableSupplyMassKg;
            rec.abandonedSupplyMassKg = snap.abandonedSupplyMassKg;

            int remainingTotal = snap.totalColonists - evacuatedCount;
            rec.remainingPrisoners = remainingTotal > 2 ? 1 : remainingTotal;
            int left = remainingTotal - rec.remainingPrisoners;
            rec.remainingOccupiedResidents = left > 1 ? left - 1 : left;
            rec.remainingFugitives = left - rec.remainingOccupiedResidents;

            rec.lastCityCampRestart = asLastCityCampRestart;
            rec.status = StatusCaptured;
            rec.liberatedOnDay = -1;
            rec.diplomaticSilverCost = (int)Math.Min(1800L, 500L + 2L * rec.buildingCountAtFall);
            rec.diplomaticGoodwillRequired = 20;

            capturedPlayerCities.Insert(0, rec);

            if (asLastCityCampRestart)
            {
                lastCityCampModeActive = true;
                lastCampSummary = ja
                    ? string.Format("Day {0} 野営再起：退避人員 {1}名（子供{2}・負傷{3}優先）／運搬動物 {4}頭／携行物資 {5:0.0}kg（放棄物資 {6:0.0}kg は無償復元なし）",
                        currentDay, rec.evacuatedColonists, snap.priorityChildren, snap.priorityInjured, rec.evacuatedAnimals, rec.evacuatedSupplyMassKg, rec.abandonedSupplyMassKg)
                    : string.Format("Day {0} Camp Restart: {1} evacuated (Children {2}, Injured {3} prioritized) / {4} pack animals / {5:0.0}kg carried ({6:0.0}kg abandoned, no free restore)",
                        currentDay, rec.evacuatedColonists, snap.priorityChildren, snap.priorityInjured, rec.evacuatedAnimals, rec.evacuatedSupplyMassKg, rec.abandonedSupplyMassKg);
            }

            feedback = ja
                ? string.Format("{0}の優先退避と失陥台帳登録を完了しました（携行 {1:0.0}kg・放棄 {2:0.0}kg・残留 捕虜{3}/占領下{4}/逃亡{5}）。",
                    rec.originalCityName, rec.evacuatedSupplyMassKg, rec.abandonedSupplyMassKg,
                    rec.remainingPrisoners, rec.remainingOccupiedResidents, rec.remainingFugitives)
                : string.Format("Recorded priority evacuation and fall of {0} (Carried {1:0.0}kg, Abandoned {2:0.0}kg, Remaining: {3} POW / {4} occupied / {5} fugitives).",
                    rec.originalCityName, rec.evacuatedSupplyMassKg, rec.abandonedSupplyMassKg,
                    rec.remainingPrisoners, rec.remainingOccupiedResidents, rec.remainingFugitives);

            AppendLog(string.Format("Day {0}: {1}", currentDay, feedback));
            SendLetterSafe(
                asLastCityCampRestart
                    ? (ja ? "最後の街からの野営再起記録" : "Last City Camp Restart Recorded")
                    : (ja ? "優先退避と失陥都市台帳の登録" : "Priority Evacuation & Lost City Recorded"),
                asLastCityCampRestart ? (feedback + "\n\n" + lastCampSummary) : feedback,
                LetterDefOf.NegativeEvent);
            return rec;
        }

        public bool ExecuteMilitaryRecaptureStep(string cityId, out string feedback)
        {
            bool ja = IsJapanese();
            CapturedPlayerCityRecord rec = FindCapturedCity(cityId);
            if (rec == null)
            {
                feedback = ja ? "対象の失陥都市が見つかりません。" : "Target lost city not found.";
                return false;
            }
            if (string.Equals(rec.status, StatusLiberatedMilitary, StringComparison.Ordinal) ||
                string.Equals(rec.status, StatusReturnedDiplomatic, StringComparison.Ordinal))
            {
                feedback = ja ? "この都市はすでに奪還または返還済みです。" : "This city has already been recovered.";
                return false;
            }

            if (negotiatingRecovery || (rec.status != StatusCaptured && rec.status != StatusAssaultInProgress))
            {
                feedback = ja ? "奪還を開始できる状態ではありません。" : "Military recovery unavailable.";
                return false;
            }
            int currentDay = GetCurrentCampaignDay();
            if (string.Equals(rec.status, StatusCaptured, StringComparison.Ordinal))
            {
                rec.status = StatusAssaultInProgress;
                feedback = ja
                    ? string.Format("{0}に対する軍事奪還作戦を開始しました（現在の被害度 {1}%・修復度 {2}% を維持）。再度実行で作戦を完遂します。",
                        rec.originalCityName, rec.damagePercent, rec.repairProgressPercent)
                    : string.Format("Started military recapture assault on {0} (Damage {1}%, Repair {2}% preserved). Run again to complete recapture.",
                        rec.originalCityName, rec.damagePercent, rec.repairProgressPercent);
                AppendLog(string.Format("Day {0}: {1}", currentDay, feedback));
                Messages.Message(feedback, MessageTypeDefOf.NeutralEvent, false);
                return true;
            }

            int rescuedTotal = rec.remainingPrisoners + rec.remainingOccupiedResidents + rec.remainingFugitives;
            rec.damagePercent = ClampInt(rec.damagePercent + 5, 0, 100);
            rec.status = StatusLiberatedMilitary;
            rec.liberatedOnDay = currentDay;
            rec.remainingPrisoners = 0;
            rec.remainingOccupiedResidents = 0;
            rec.remainingFugitives = 0;
            if (rec.lastCityCampRestart)
            {
                lastCityCampModeActive = false;
            }

            feedback = ja
                ? string.Format("{0}を軍事奪還しました！当時の被害度({1}%)・修復度({2}%)を引き継ぎ、残留住民 {3} 名を救出しました。",
                    rec.originalCityName, rec.damagePercent, rec.repairProgressPercent, rescuedTotal)
                : string.Format("Militarily recaptured {0}! Preserved damage ({1}%) and repair ({2}%), rescuing {3} remaining resident(s).",
                    rec.originalCityName, rec.damagePercent, rec.repairProgressPercent, rescuedTotal);

            AppendLog(string.Format("Day {0}: {1}", currentDay, feedback));
            SendLetterSafe(
                ja ? "プレイヤー都市の軍事奪還完了" : "Player City Recaptured Militarily",
                feedback,
                LetterDefOf.PositiveEvent);
            return true;
        }

        public bool ExecuteDiplomaticRecovery(string cityId, out string feedback)
        {
            if (negotiatingRecovery)
            {
                feedback = IsJapanese() ? "返還交渉中です。" : "Negotiation in progress.";
                return false;
            }
            negotiatingRecovery = true;
            try { return RecoverConfirmedCity(cityId, out feedback); }
            finally { negotiatingRecovery = false; }
        }

        private bool RecoverConfirmedCity(string cityId, out string feedback)
        {
            bool ja = IsJapanese();
            CapturedPlayerCityRecord rec = FindCapturedCity(cityId);
            if (rec == null)
            {
                feedback = ja ? "対象の失陥都市が見つかりません。" : "Target lost city not found.";
                return false;
            }
            if (string.Equals(rec.status, StatusLiberatedMilitary, StringComparison.Ordinal) ||
                string.Equals(rec.status, StatusReturnedDiplomatic, StringComparison.Ordinal))
            {
                feedback = ja ? "この都市はすでに奪還または返還済みです。" : "This city has already been recovered.";
                return false;
            }

            if (!rec.confirmedFall || rec.status != StatusCaptured ||
                rec.diplomaticSilverCost < 500 || rec.diplomaticSilverCost > 1800)
            {
                feedback = ja ? "実際の失陥が確認された都市のみ交渉できます。" : "Negotiation requires a confirmed fall.";
                return false;
            }

            HomePayment payment = HomePayment.Current;
            Map homeMap = payment.Home;
            if (homeMap == null)
            {
                feedback = ja ? "交渉資金を支払う本拠地マップが見つかりません。" : "No player home map found to pay negotiation silver.";
                return false;
            }

            int availableSilver = payment.Count(ThingDefOf.Silver);
            if (availableSilver < rec.diplomaticSilverCost)
            {
                feedback = ja
                    ? string.Format("外交返還交渉のシルバーが不足しています（必要：{0} ／ 現在：{1}）。", rec.diplomaticSilverCost, availableSilver)
                    : string.Format("Insufficient silver for diplomatic return (Required: {0} / Available: {1}).", rec.diplomaticSilverCost, availableSilver);
                return false;
            }

            if (!RimWorld17LiveCampaignController.CanIssue(1) || !payment.Pay(ThingDefOf.Silver, rec.diplomaticSilverCost))
            {
                feedback = ja ? "シルバーの支払処理に失敗しました。" : "Failed to consume silver for negotiation.";
                return false;
            }

            string relationResult = string.Empty;
            RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
            if (liveCtrl != null)
            {
                relationResult = liveCtrl.ApplyPaidRelation11(rec.occupyingNationId, 10);
                if (relationResult == null)
                {
                    relationResult = string.Empty;
                }
            }

            int currentDay = GetCurrentCampaignDay();
            int rescuedTotal = rec.remainingPrisoners + rec.remainingOccupiedResidents + rec.remainingFugitives;
            rec.status = StatusReturnedDiplomatic;
            rec.liberatedOnDay = currentDay;
            rec.remainingPrisoners = 0;
            rec.remainingOccupiedResidents = 0;
            rec.remainingFugitives = 0;
            if (rec.lastCityCampRestart)
            {
                lastCityCampModeActive = false;
            }

            feedback = ja
                ? string.Format("{0}との外交返還交渉（{1} シルバー支払）が成立し、{2}を無血返還しました！被害度({3}%)・修復度({4}%)を引き継ぎ、残留住民 {5} 名を救出しました。{6}",
                    GetNationLabel(rec.occupyingNationId, true),
                    rec.diplomaticSilverCost,
                    rec.originalCityName,
                    rec.damagePercent,
                    rec.repairProgressPercent,
                    rescuedTotal,
                    relationResult.Length > 0 ? " " + relationResult : string.Empty)
                : string.Format("Diplomatic return with {0} ({1} silver paid) succeeded for {2}! Preserved damage ({3}%) and repair ({4}%), rescuing {5} resident(s).{6}",
                    GetNationLabel(rec.occupyingNationId, false),
                    rec.diplomaticSilverCost,
                    rec.originalCityName,
                    rec.damagePercent,
                    rec.repairProgressPercent,
                    rescuedTotal,
                    relationResult.Length > 0 ? " " + relationResult : string.Empty);

            AppendLog(string.Format("Day {0}: {1}", currentDay, feedback));
            SendLetterSafe(
                ja ? "プレイヤー都市の外交返還完了" : "Player City Returned Diplomatically",
                feedback,
                LetterDefOf.PositiveEvent);
            return true;
        }

        public static bool IsJapanese()
        {
            return RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
        }

        public static string GetNationLabel(string nationId, bool ja)
        {
            if (string.Equals(nationId, "player", StringComparison.OrdinalIgnoreCase))
            {
                return ja ? "プレイヤー勢力" : "Player Faction";
            }
            for (int i = 0; i < NationPresets.Length; i++)
            {
                if (string.Equals(NationPresets[i].nationId, nationId, StringComparison.OrdinalIgnoreCase))
                {
                    return ja ? NationPresets[i].nameJa : NationPresets[i].nameEn;
                }
            }
            return string.IsNullOrEmpty(nationId) ? (ja ? "不明勢力" : "Unknown Nation") : nationId;
        }

        public static string GetCultureLabel(string cultureKey, bool ja)
        {
            for (int i = 0; i < NationPresets.Length; i++)
            {
                if (string.Equals(NationPresets[i].cultureKey, cultureKey, StringComparison.OrdinalIgnoreCase))
                {
                    return ja ? NationPresets[i].cultureJa : NationPresets[i].cultureEn;
                }
            }
            return string.IsNullOrEmpty(cultureKey) ? (ja ? "固有文化" : "Native Culture") : cultureKey;
        }

        public static string GetPolicyLabel(string policyId, bool ja)
        {
            if (string.Equals(policyId, PolicyJointAdmin, StringComparison.Ordinal))
            {
                return ja ? "共同行政" : "Joint Admin";
            }
            if (string.Equals(policyId, PolicyDirectRule, StringComparison.Ordinal))
            {
                return ja ? "直接統治" : "Direct Rule";
            }
            return ja ? "現地自治" : "Local Autonomy";
        }

        public static string GetCapturedStatusLabel(string status, bool ja)
        {
            if (string.Equals(status, StatusAssaultInProgress, StringComparison.Ordinal))
            {
                return ja ? "軍事奪還作戦中" : "Recapture Assault Active";
            }
            if (string.Equals(status, StatusLiberatedMilitary, StringComparison.Ordinal))
            {
                return ja ? "軍事奪還完了" : "Liberated (Military)";
            }
            if (string.Equals(status, StatusReturnedDiplomatic, StringComparison.Ordinal))
            {
                return ja ? "外交返還完了" : "Returned (Diplomatic)";
            }
            return ja ? "失陥・敵占領下" : "Captured / Occupied";
        }

        private void AdvanceDailySimulation(int elapsedDays)
        {
            EnsureCollections();
            bool ja = IsJapanese();
            int currentDay = GetCurrentCampaignDay();

            for (int i = 0; i < occupiedCities.Count; i++)
            {
                OccupiedCityRecord rec = occupiedCities[i];
                if (!HasVerifiedOccupation(rec))
                {
                    continue;
                }

                int dailyRecon = 1;
                int dailyUnrest = -1;
                if (string.Equals(rec.policyId, PolicyJointAdmin, StringComparison.Ordinal))
                {
                    dailyRecon = 2;
                    dailyUnrest = 0;
                }
                else if (string.Equals(rec.policyId, PolicyDirectRule, StringComparison.Ordinal))
                {
                    dailyRecon = 1;
                    dailyUnrest = 2;
                }

                int prevUnrest = rec.unrestPercent;
                rec.damagePercent = ClampInt(rec.damagePercent - (dailyRecon * elapsedDays), 0, 100);
                int damagePenalty = rec.damagePercent >= 50 ? 1 : 0;
                rec.unrestPercent = ClampInt(rec.unrestPercent + ((dailyUnrest + damagePenalty) * elapsedDays), 0, 100);

                if (prevUnrest < 75 && rec.unrestPercent >= 75)
                {
                    string warnBody = ja
                        ? string.Format("{0}の反乱リスクが {1}% に達しました。原因：{2}。復興資材支援または旧国への外交返還を検討してください。",
                            rec.cityName, rec.unrestPercent, BuildUnrestReasonSummary(rec, true))
                        : string.Format("Rebellion risk in {0} reached {1}%. Causes: {2}. Consider reconstruction aid or diplomatic return.",
                            rec.cityName, rec.unrestPercent, BuildUnrestReasonSummary(rec, false));
                    AppendLog(string.Format("Day {0}: {1}", currentDay, warnBody));
                    SendLetterSafe(
                        ja ? "占領都市の反乱兆候警告" : "Occupied City Rebellion Warning",
                        warnBody,
                        LetterDefOf.NegativeEvent);
                }
            }

            for (int i = 0; i < capturedPlayerCities.Count; i++)
            {
                CapturedPlayerCityRecord cap = capturedPlayerCities[i];
                if (cap == null)
                {
                    continue;
                }
                if (string.Equals(cap.status, StatusCaptured, StringComparison.Ordinal))
                {
                    cap.repairProgressPercent = ClampInt(cap.repairProgressPercent + elapsedDays, 0, 35);
                }
            }
        }

        private OccupiedCityRecord FindOccupiedCity(string cityId)
        {
            EnsureCollections();
            if (string.IsNullOrEmpty(cityId))
            {
                return null;
            }
            for (int i = 0; i < occupiedCities.Count; i++)
            {
                if (occupiedCities[i] != null && string.Equals(occupiedCities[i].cityId, cityId, StringComparison.Ordinal))
                {
                    return HasVerifiedOccupation(occupiedCities[i]) ? occupiedCities[i] : null;
                }
            }
            return null;
        }

        private CapturedPlayerCityRecord FindCapturedCity(string cityId)
        {
            EnsureCollections();
            if (string.IsNullOrEmpty(cityId))
            {
                return null;
            }
            for (int i = 0; i < capturedPlayerCities.Count; i++)
            {
                if (capturedPlayerCities[i] != null && string.Equals(capturedPlayerCities[i].cityId, cityId, StringComparison.Ordinal))
                {
                    return capturedPlayerCities[i];
                }
            }
            return null;
        }

        private void EnsureCollections()
        {
            if (occupiedCities == null)
            {
                occupiedCities = new List<OccupiedCityRecord>();
            }
            if (capturedPlayerCities == null)
            {
                capturedPlayerCities = new List<CapturedPlayerCityRecord>();
            }
            if (operationLogs == null)
            {
                operationLogs = new List<string>();
            }
        }

        private void AppendLog(string message)
        {
            EnsureCollections();
            if (string.IsNullOrEmpty(message))
            {
                return;
            }
            operationLogs.Insert(0, message);
            while (operationLogs.Count > 30)
            {
                operationLogs.RemoveAt(operationLogs.Count - 1);
            }
        }

        private static bool IsValidPolicy(string policyId)
        {
            return string.Equals(policyId, PolicyLocalAutonomy, StringComparison.Ordinal)
                || string.Equals(policyId, PolicyJointAdmin, StringComparison.Ordinal)
                || string.Equals(policyId, PolicyDirectRule, StringComparison.Ordinal);
        }

        private static int GetBaseGrossSilverForPolicy(string policyId)
        {
            if (string.Equals(policyId, PolicyJointAdmin, StringComparison.Ordinal))
            {
                return 130;
            }
            if (string.Equals(policyId, PolicyDirectRule, StringComparison.Ordinal))
            {
                return 190;
            }
            return 80;
        }

        private static Map FindPrimaryPlayerHomeMap()
        {
            if (Find.Maps == null)
            {
                return null;
            }
            for (int i = 0; i < Find.Maps.Count; i++)
            {
                Map map = Find.Maps[i];
                if (map != null && map.IsPlayerHome)
                {
                    return map;
                }
            }
            return null;
        }

        private static void DropSilverSplitSafe(Map map, int totalSilver)
        {
            if (map == null || totalSilver <= 0)
            {
                return;
            }
            int stackLimit = ThingDefOf.Silver.stackLimit > 0 ? ThingDefOf.Silver.stackLimit : 500;
            if (stackLimit > 500)
            {
                stackLimit = 500;
            }

            List<Thing> drops = new List<Thing>();
            int remaining = totalSilver;
            while (remaining > 0)
            {
                int chunk = remaining > stackLimit ? stackLimit : remaining;
                Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver, null);
                silver.stackCount = chunk;
                drops.Add(silver);
                remaining -= chunk;
            }

            IntVec3 dropSpot = DropCellFinder.TradeDropSpot(map);
            DropPodUtility.DropThingsNear(dropSpot, map, drops);
        }

        private static bool IsChildSafe(Pawn pawn)
        {
            if (pawn == null || pawn.ageTracker == null)
            {
                return false;
            }
            return pawn.ageTracker.AgeBiologicalYearsFloat < 13f;
        }

        private static bool IsInjuredSafe(Pawn pawn)
        {
            if (pawn == null || pawn.health == null)
            {
                return false;
            }
            if (pawn.Downed)
            {
                return true;
            }
            if (pawn.health.hediffSet != null && pawn.health.hediffSet.BleedRateTotal > 0.01f)
            {
                return true;
            }
            if (pawn.health.summaryHealth != null && pawn.health.summaryHealth.SummaryHealthPercent < 0.95f)
            {
                return true;
            }
            return false;
        }

        private static bool IsHumanFoodSafe(ThingDef def)
        {
            if (def == null || !def.IsNutritionGivingIngestible || def.IsDrug || def.ingestible == null)
            {
                return false;
            }
            return def.ingestible.HumanEdible;
        }

        private static void SendLetterSafe(string title, string body, LetterDef def)
        {
            if (Find.LetterStack == null)
            {
                return;
            }
            LetterDef effectiveDef = def != null ? def : LetterDefOf.NeutralEvent;
            Find.LetterStack.ReceiveLetter(title, body, effectiveDef);
        }

        private static int ClampInt(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }
            if (value > max)
            {
                return max;
            }
            return value;
        }
    }

    public sealed class RimWorld17OccupationAndEvacuationWindow : Window
    {
        private const int TabOccupation = 0;
        private const int TabEvacuation = 1;

        private int activeTab;
        private string selectedOccupiedCityId;
        private string selectedCapturedCityId;
        private Vector2 leftOccScrollPos;
        private Vector2 rightOccScrollPos;
        private Vector2 leftCapScrollPos;
        private Vector2 rightCapScrollPos;
        private string statusBanner;
        private bool statusBannerIsError;

        public RimWorld17OccupationAndEvacuationWindow()
        {
            doCloseX = true;
            draggable = true;
            resizeable = false;
            absorbInputAroundWindow = false;
            forcePause = false;
            closeOnClickedOutside = false;

            activeTab = TabOccupation;
            selectedOccupiedCityId = string.Empty;
            selectedCapturedCityId = string.Empty;
            leftOccScrollPos = Vector2.zero;
            rightOccScrollPos = Vector2.zero;
            leftCapScrollPos = Vector2.zero;
            rightCapScrollPos = Vector2.zero;
            statusBanner = string.Empty;
            statusBannerIsError = false;
        }

        public override Vector2 InitialSize
        {
            get { return WindowUi.Size(1060f, 680f); }
        }

        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        public override void DoWindowContents(Rect inRect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                WindowUi.Draw(inRect, ref viewportScroll, 1024f, 624f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            bool prevWordWrap = Text.WordWrap;
            Color prevColor = GUI.color;

            try
            {
                bool ja = RimWorld17OccupationAndEvacuationController.IsJapanese();
                RimWorld17OccupationAndEvacuationController ctrl = RimWorld17OccupationAndEvacuationController.Current;

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                Text.WordWrap = true;
                GUI.color = Color.white;

                Rect headerRect = new Rect(inRect.x, inRect.y, inRect.width - 286f, 34f);
                string titleText = ja
                    ? "都市の占領と退避・奪還"
                    : "Inheritance Sphere: Occupation Governance & Evacuation / Lost City Ledger";
                WindowUi.Label(headerRect, titleText);

                if (ctrl == null)
                {
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = new Color(1f, 0.7f, 0.7f);
                    WindowUi.Label(
                        new Rect(inRect.x, inRect.y + 48f, inRect.width, 40f),
                        ja ? "ワールドコンポーネントが利用できません。ワールドを読み込んでから開いてください。"
                           : "WorldComponent is unavailable. Please load a world first.");
                    return;
                }

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = new Color(0.82f, 0.88f, 0.96f);
                string metaLine = ja
                    ? string.Format("現在 Day {0} ／ 進行中包囲：{1}", ctrl.GetCurrentCampaignDay(), ctrl.GetActiveSiegeCount())
                    : string.Format("Day {0} / Active Sieges: {1}", ctrl.GetCurrentCampaignDay(), ctrl.GetActiveSiegeCount());
                WindowUi.Label(new Rect(inRect.xMax - 280f, inRect.y + 4f, 236f, 28f), metaLine);
                GUI.color = Color.white;

                float tabY = inRect.y + 40f;
                float tabWidth = (inRect.width - 10f) * 0.5f;
                Rect tab0Rect = new Rect(inRect.x, tabY, tabWidth, 32f);
                Rect tab1Rect = new Rect(inRect.x + tabWidth + 10f, tabY, tabWidth, 32f);

                DrawTabButton(
                    tab0Rect,
                    ja ? "占領都市の統治管理" : "Occupied City Governance",
                    activeTab == TabOccupation,
                    TabOccupation);
                DrawTabButton(
                    tab1Rect,
                    ja ? "自拠点の退避計画＆失陥都市奪還台帳" : "Evacuation Plan & Lost City Ledger",
                    activeTab == TabEvacuation,
                    TabEvacuation);

                float contentTop = tabY + 40f;
                float bannerHeight = string.IsNullOrEmpty(statusBanner) ? 0f : 32f;
                Rect bodyRect = new Rect(inRect.x, contentTop, inRect.width, inRect.height - (contentTop - inRect.y) - bannerHeight - 4f);

                if (activeTab == TabOccupation)
                {
                    DrawOccupationTab(bodyRect, ctrl, ja);
                }
                else
                {
                    DrawEvacuationTab(bodyRect, ctrl, ja);
                }

                if (!string.IsNullOrEmpty(statusBanner))
                {
                    Rect bannerRect = new Rect(inRect.x, inRect.yMax - 30f, inRect.width, 28f);
                    Color bg = statusBannerIsError
                        ? new Color(0.38f, 0.14f, 0.14f, 0.92f)
                        : new Color(0.14f, 0.30f, 0.20f, 0.92f);
                    Widgets.DrawBoxSolid(bannerRect, bg);
                    GUI.color = Color.white;
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    WindowUi.Label(new Rect(bannerRect.x + 10f, bannerRect.y, bannerRect.width - 20f, bannerRect.height), statusBanner);
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                Text.WordWrap = prevWordWrap;
                GUI.color = prevColor;
            }
        }

        private void DrawTabButton(Rect rect, string label, bool selected, int targetTab)
        {
            Color bg = selected ? new Color(0.24f, 0.38f, 0.56f, 0.95f) : new Color(0.16f, 0.18f, 0.22f, 0.90f);
            Widgets.DrawBoxSolid(rect, bg);
            GUI.color = selected ? new Color(0.65f, 0.85f, 1f) : new Color(0.45f, 0.48f, 0.55f);
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            if (Widgets.ButtonInvisible(rect, true))
            {
                activeTab = targetTab;
            }
            WindowUi.Label(rect, label);
        }

        private void DrawOccupationTab(Rect rect, RimWorld17OccupationAndEvacuationController ctrl, bool ja)
        {
            float leftWidth = 350f;
            Rect leftPane = new Rect(rect.x, rect.y, leftWidth, rect.height);
            Rect rightPane = new Rect(rect.x + leftWidth + 12f, rect.y, rect.width - leftWidth - 12f, rect.height);

            DrawPaneFrame(leftPane);
            DrawPaneFrame(rightPane);

            List<OccupiedCityRecord> cities = ctrl.OccupiedCities;
            if (string.IsNullOrEmpty(selectedOccupiedCityId) && cities.Count > 0 && cities[0] != null)
            {
                selectedOccupiedCityId = cities[0].cityId;
            }

            Rect leftInner = leftPane.ContractedBy(10f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = new Color(0.90f, 0.94f, 1f);
            WindowUi.Label(
                new Rect(leftInner.x, leftInner.y, leftInner.width, 24f),
                ja ? string.Format("占領・保護統治都市一覧（{0} 件）", cities.Count)
                   : string.Format("Occupied / Protected Cities ({0})", cities.Count));
            GUI.color = Color.white;

            float actionBtnHeight = 36f;
            Rect listRect = new Rect(leftInner.x, leftInner.y + 30f, leftInner.width, leftInner.height - 30f - (Prefs.DevMode ? actionBtnHeight + 10f : 0f));
            float rowHeight = 76f;
            float viewHeight = Math.Max(listRect.height - 2f, cities.Count * (rowHeight + 6f) + 4f);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 18f, viewHeight);

            WindowUi.BeginScrollView(listRect, ref leftOccScrollPos, viewRect, true);
            try
            {
                if (cities.Count == 0)
                {
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = new Color(0.75f, 0.78f, 0.84f);
                    WindowUi.Label(
                        new Rect(4f, 6f, viewRect.width - 8f, 64f),
                        ja ? "現在、占領・保護統治下の都市はありません。"
                           : "No cities currently under occupation or protection.");
                    GUI.color = Color.white;
                }
                else
                {
                    float y = 0f;
                    for (int i = 0; i < cities.Count; i++)
                    {
                        OccupiedCityRecord rec = cities[i];
                        if (rec == null)
                        {
                            continue;
                        }
                        Rect card = new Rect(0f, y, viewRect.width, rowHeight);
                        bool isSelected = string.Equals(selectedOccupiedCityId, rec.cityId, StringComparison.Ordinal);
                        Color cardBg = isSelected ? new Color(0.22f, 0.34f, 0.48f, 0.95f) : new Color(0.14f, 0.16f, 0.20f, 0.88f);
                        Widgets.DrawBoxSolid(card, cardBg);
                        GUI.color = isSelected ? new Color(0.65f, 0.85f, 1f) : new Color(0.32f, 0.36f, 0.42f);
                        Widgets.DrawBox(card, 1);
                        GUI.color = Color.white;

                        if (Widgets.ButtonInvisible(card, true))
                        {
                            selectedOccupiedCityId = rec.cityId;
                        }

                        Rect inner = card.ContractedBy(8f);
                        Text.Font = GameFont.Small;
                        Text.Anchor = TextAnchor.UpperLeft;
                        WindowUi.Label(new Rect(inner.x, inner.y, inner.width, 22f), rec.cityName);

                        Text.Font = GameFont.Tiny;
                        GUI.color = new Color(0.82f, 0.88f, 0.94f);
                        string sub1 = ja
                            ? string.Format("管理：{0} ／ 元文化：{1}",
                                RimWorld17OccupationAndEvacuationController.GetNationLabel(rec.controllingNationId, true),
                                RimWorld17OccupationAndEvacuationController.GetCultureLabel(rec.originalCultureKey, true))
                            : string.Format("Ctrl: {0} / Culture: {1}",
                                RimWorld17OccupationAndEvacuationController.GetNationLabel(rec.controllingNationId, false),
                                RimWorld17OccupationAndEvacuationController.GetCultureLabel(rec.originalCultureKey, false));
                        WindowUi.Label(new Rect(inner.x, inner.y + 22f, inner.width, 18f), sub1);

                        string sub2 = ja
                            ? string.Format("方針：{0} ／ 被害 {1}% ／ 反乱 {2}%",
                                RimWorld17OccupationAndEvacuationController.GetPolicyLabel(rec.policyId, true),
                                rec.damagePercent, rec.unrestPercent)
                            : string.Format("Policy: {0} / Dmg {1}% / Unrest {2}%",
                                RimWorld17OccupationAndEvacuationController.GetPolicyLabel(rec.policyId, false),
                                rec.damagePercent, rec.unrestPercent);
                        GUI.color = rec.unrestPercent >= 65 ? new Color(1f, 0.68f, 0.55f) : new Color(0.75f, 0.86f, 0.78f);
                        WindowUi.Label(new Rect(inner.x, inner.y + 42f, inner.width, 18f), sub2);
                        GUI.color = Color.white;

                        y += rowHeight + 6f;
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }

            Rect addBtnRect = new Rect(leftInner.x, leftInner.yMax - actionBtnHeight, leftInner.width, actionBtnHeight);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            if (Prefs.DevMode && WindowUi.ButtonText(addBtnRect, ja ? "暫定保護統治の開始（都市登録）" : "Start Provisional Protection", true, true, true))
            {
                OccupiedCityRecord added = ctrl.StartProvisionalProtection();
                if (added != null)
                {
                    selectedOccupiedCityId = added.cityId;
                    SetStatusBanner(
                        ja ? string.Format("{0} を暫定保護統治に登録しました。", added.cityName)
                           : string.Format("Registered {0} under provisional protection.", added.cityName),
                        false);
                }
            }

            OccupiedCityRecord selected = null;
            for (int i = 0; i < cities.Count; i++)
            {
                if (cities[i] != null && string.Equals(cities[i].cityId, selectedOccupiedCityId, StringComparison.Ordinal))
                {
                    selected = cities[i];
                    break;
                }
            }

            Rect rightInner = rightPane.ContractedBy(12f);
            float rightViewHeight = 620f;
            Rect rightViewRect = new Rect(0f, 0f, rightInner.width - 18f, rightViewHeight);

            WindowUi.BeginScrollView(rightInner, ref rightOccScrollPos, rightViewRect, true);
            try
            {
                if (selected == null)
                {
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = new Color(0.78f, 0.82f, 0.88f);
                    WindowUi.Label(
                        new Rect(0f, 8f, rightViewRect.width, 60f),
                        ja ? "左の一覧から占領都市を選択してください。元文化と現在管理国を分離表示し、3 統治方針・純税収・復興支援・外交返還を管理できます。"
                           : "Select an occupied city from the left list to manage governance policies, net tax, reconstruction aid, and diplomatic return.");
                    GUI.color = Color.white;
                    return;
                }

                if (!ctrl.HasVerifiedOccupation(selected))
                {
                    WindowUi.Label(new Rect(0f, 8f, rightViewRect.width, 60f),
                        ja ? "占領を確認できない記録は閲覧専用です。" : "Unverified occupations are read-only.");
                    return;
                }
                float y = 0f;
                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                WindowUi.Label(new Rect(0f, y, rightViewRect.width - 150f, 30f), selected.cityName);

                Text.Font = GameFont.Small;
                Rect focusBtn = new Rect(rightViewRect.width - 142f, y + 2f, 140f, 26f);
                if (WindowUi.ButtonText(focusBtn, ja ? "マップで注目" : "Focus Map", true, true, true))
                {
                    bool focused = ctrl.FocusCity(selected.cityId);
                    SetStatusBanner(
                        focused
                            ? (ja ? "ワールドマップで都市位置へ移動しました。" : "Focused city on world map.")
                            : (ja ? "ワールドマップ上の対応座標が見つかりませんでした。" : "City coordinates not found on world map."),
                        !focused);
                }
                y += 36f;

                Rect identityBox = new Rect(0f, y, rightViewRect.width, 62f);
                Widgets.DrawBoxSolid(identityBox, new Color(0.13f, 0.16f, 0.22f, 0.92f));
                GUI.color = new Color(0.35f, 0.45f, 0.58f);
                Widgets.DrawBox(identityBox, 1);
                GUI.color = Color.white;

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                string cultureLine = ja
                    ? string.Format("元の文化（保持・不変）：{0}  ／  旧所属国：{1}",
                        RimWorld17OccupationAndEvacuationController.GetCultureLabel(selected.originalCultureKey, true),
                        RimWorld17OccupationAndEvacuationController.GetNationLabel(selected.originalNationId, true))
                    : string.Format("Original Culture (Preserved): {0}  /  Original Nation: {1}",
                        RimWorld17OccupationAndEvacuationController.GetCultureLabel(selected.originalCultureKey, false),
                        RimWorld17OccupationAndEvacuationController.GetNationLabel(selected.originalNationId, false));
                WindowUi.Label(new Rect(10f, y + 8f, rightViewRect.width - 20f, 22f), cultureLine);

                string ctrlLine = ja
                    ? string.Format("現在の管理国：{0}  ／  統治開始 Day {1}  ／  累計純税収：{2} 銀",
                        RimWorld17OccupationAndEvacuationController.GetNationLabel(selected.controllingNationId, true),
                        selected.occupiedSinceDay,
                        selected.totalTaxCollectedSilver)
                    : string.Format("Current Controlling Nation: {0}  /  Since Day {1}  /  Total Net Tax: {2} silver",
                        RimWorld17OccupationAndEvacuationController.GetNationLabel(selected.controllingNationId, false),
                        selected.occupiedSinceDay,
                        selected.totalTaxCollectedSilver);
                GUI.color = new Color(0.84f, 0.92f, 1f);
                WindowUi.Label(new Rect(10f, y + 32f, rightViewRect.width - 20f, 22f), ctrlLine);
                GUI.color = Color.white;
                y += 72f;

                RimWorld17OccupationAndEvacuationController.NetTaxBreakdown tax = ctrl.CalculateNetTaxBreakdown(selected);
                DrawStatusBar(
                    new Rect(0f, y, rightViewRect.width, 24f),
                    ja ? string.Format("都市稼働率：{0}%（被害残存 {1}%）", tax.operatingRatePercent, selected.damagePercent)
                       : string.Format("Operating Rate: {0}% (Damage {1}%)", tax.operatingRatePercent, selected.damagePercent),
                    tax.operatingRatePercent / 100f,
                    new Color(0.24f, 0.56f, 0.36f));
                y += 30f;

                Color unrestColor = selected.unrestPercent >= 65
                    ? new Color(0.75f, 0.24f, 0.22f)
                    : (selected.unrestPercent >= 35 ? new Color(0.74f, 0.54f, 0.18f) : new Color(0.26f, 0.48f, 0.66f));
                DrawStatusBar(
                    new Rect(0f, y, rightViewRect.width, 24f),
                    ja ? string.Format("反乱リスク：{0}%", selected.unrestPercent)
                       : string.Format("Rebellion Risk: {0}%", selected.unrestPercent),
                    selected.unrestPercent / 100f,
                    unrestColor);
                y += 28f;

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = new Color(0.95f, 0.84f, 0.68f);
                string reasonText = (ja ? "反乱リスク要因：" : "Unrest factors: ") + ctrl.BuildUnrestReasonSummary(selected, ja);
                WindowUi.Label(new Rect(0f, y, rightViewRect.width, 34f), reasonText);
                GUI.color = Color.white;
                y += 38f;

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                WindowUi.Label(new Rect(0f, y, rightViewRect.width, 22f), ja ? "統治方針の切替（3 方針）" : "Governance Policy (3 Options)");
                y += 26f;

                float pBtnW = (rightViewRect.width - 16f) / 3f;
                DrawPolicyButton(
                    new Rect(0f, y, pBtnW, 56f),
                    selected,
                    RimWorld17OccupationAndEvacuationController.PolicyLocalAutonomy,
                    ja ? "現地自治\n80銀/7日・低反乱" : "Local Autonomy\n80s/7d, Low Unrest",
                    ctrl);
                DrawPolicyButton(
                    new Rect(pBtnW + 8f, y, pBtnW, 56f),
                    selected,
                    RimWorld17OccupationAndEvacuationController.PolicyJointAdmin,
                    ja ? "共同行政\n130銀/7日・復興+15%" : "Joint Admin\n130s/7d, +15% Recon",
                    ctrl);
                DrawPolicyButton(
                    new Rect((pBtnW + 8f) * 2f, y, pBtnW, 56f),
                    selected,
                    RimWorld17OccupationAndEvacuationController.PolicyDirectRule,
                    ja ? "直接統治\n190銀/7日・高守備負担" : "Direct Rule\n190s/7d, High Risk",
                    ctrl);
                y += 66f;

                Rect taxBox = new Rect(0f, y, rightViewRect.width, 84f);
                Widgets.DrawBoxSolid(taxBox, new Color(0.14f, 0.17f, 0.16f, 0.92f));
                GUI.color = new Color(0.36f, 0.52f, 0.42f);
                Widgets.DrawBox(taxBox, 1);
                GUI.color = Color.white;

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                string taxLine1 = ja
                    ? string.Format("7日純税収内訳：基準 {0} × 稼働 {1}% ＝ 総産出 {2} − 守備費 {3} − 復興費 {4} ＝ 純税収 {5} シルバー",
                        tax.baseGrossSilver, tax.operatingRatePercent, tax.effectiveGrossSilver,
                        tax.garrisonCostSilver, tax.reconstructionCostSilver, tax.netTaxSilver)
                    : string.Format("7-Day Net Tax: Base {0} x Op {1}% = Gross {2} - Garrison {3} - Recon {4} = Net {5} silver",
                        tax.baseGrossSilver, tax.operatingRatePercent, tax.effectiveGrossSilver,
                        tax.garrisonCostSilver, tax.reconstructionCostSilver, tax.netTaxSilver);
                WindowUi.Label(new Rect(10f, y + 8f, rightViewRect.width - 20f, 38f), taxLine1);

                string taxLine2 = tax.daysUntilNextCollection > 0
                    ? (ja ? string.Format("二重徴税防止ロック中：次回受領まであと {0} 日", tax.daysUntilNextCollection)
                          : string.Format("Double-taxation guard active: {0} day(s) until next collection", tax.daysUntilNextCollection))
                    : (ja ? "純税収の受領が可能です（500枚単位で安全にドロップポッド投下）"
                          : "Net tax ready to collect (safely split into <=500 silver drop stacks)");
                GUI.color = tax.canCollectNow ? new Color(0.68f, 0.96f, 0.72f) : new Color(0.92f, 0.80f, 0.62f);
                WindowUi.Label(new Rect(10f, y + 50f, rightViewRect.width - 20f, 24f), taxLine2);
                GUI.color = Color.white;
                y += 94f;

                float actW = (rightViewRect.width - 16f) / 3f;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;

                if (tax.canCollectNow && WindowUi.ButtonText(
                    new Rect(0f, y, actW, 38f),
                    ja ? string.Format("純税収を受領 ({0}銀)", tax.netTaxSilver) : string.Format("Collect Net Tax ({0}s)", tax.netTaxSilver),
                    true, true, true))
                {
                    string fb;
                    bool ok = ctrl.CollectNetTax(selected.cityId, out fb);
                    SetStatusBanner(fb, !ok);
                }

                if (WindowUi.ButtonText(
                    new Rect(actW + 8f, y, actW, 38f),
                    ja ? "復興支援 (スチール30)\n被害-20%・反乱-15%" : "Recon Aid (30 Steel)\nDmg-20%, Unrest-15%",
                    true, true, true))
                {
                    string fb;
                    bool ok = ctrl.SendReconstructionAid(selected.cityId, out fb);
                    SetStatusBanner(fb, !ok);
                }

                if (WindowUi.ButtonText(
                    new Rect((actW + 8f) * 2f, y, actW, 38f),
                    ja ? "旧国へ外交返還\n(友好 +25)" : "Diplomatic Return\n(Goodwill +25)",
                    true, true, true))
                {
                    string fb;
                    bool ok = ctrl.ReturnCityDiplomatically(selected.cityId, out fb);
                    SetStatusBanner(fb, !ok);
                }
                y += 50f;

                DrawOperationLogSection(new Rect(0f, y, rightViewRect.width, 130f), ctrl, ja);
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawPolicyButton(
            Rect rect,
            OccupiedCityRecord rec,
            string policyId,
            string label,
            RimWorld17OccupationAndEvacuationController ctrl)
        {
            bool active = string.Equals(rec.policyId, policyId, StringComparison.Ordinal);
            Color bg = active ? new Color(0.22f, 0.42f, 0.34f, 0.96f) : new Color(0.16f, 0.18f, 0.22f, 0.90f);
            Widgets.DrawBoxSolid(rect, bg);
            GUI.color = active ? new Color(0.58f, 0.95f, 0.72f) : new Color(0.42f, 0.46f, 0.52f);
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            if (Widgets.ButtonInvisible(rect, true))
            {
                string fb;
                bool ok = ctrl.SetGovernancePolicy(rec.cityId, policyId, out fb);
                SetStatusBanner(fb, !ok);
            }
            WindowUi.Label(rect, label);
        }

        private void DrawEvacuationTab(Rect rect, RimWorld17OccupationAndEvacuationController ctrl, bool ja)
        {
            float leftWidth = 350f;
            Rect leftPane = new Rect(rect.x, rect.y, leftWidth, rect.height);
            Rect rightPane = new Rect(rect.x + leftWidth + 12f, rect.y, rect.width - leftWidth - 12f, rect.height);

            DrawPaneFrame(leftPane);
            DrawPaneFrame(rightPane);

            List<CapturedPlayerCityRecord> ledger = ctrl.CapturedPlayerCities;
            if (string.IsNullOrEmpty(selectedCapturedCityId) && ledger.Count > 0 && ledger[0] != null)
            {
                selectedCapturedCityId = ledger[0].cityId;
            }

            Rect leftInner = leftPane.ContractedBy(10f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = new Color(0.96f, 0.88f, 0.80f);
            WindowUi.Label(
                new Rect(leftInner.x, leftInner.y, leftInner.width, 24f),
                ja ? string.Format("失陥プレイヤー都市・奪還台帳（{0} 件）", ledger.Count)
                   : string.Format("Lost Player Cities Ledger ({0})", ledger.Count));
            GUI.color = Color.white;

            float campBoxH = ctrl.LastCityCampModeActive ? 68f : 0f;
            float listTop = leftInner.y + 30f;
            if (ctrl.LastCityCampModeActive)
            {
                Rect campBox = new Rect(leftInner.x, listTop, leftInner.width, campBoxH - 6f);
                Widgets.DrawBoxSolid(campBox, new Color(0.32f, 0.22f, 0.12f, 0.92f));
                GUI.color = new Color(0.95f, 0.72f, 0.35f);
                Widgets.DrawBox(campBox, 1);
                GUI.color = Color.white;
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.UpperLeft;
                WindowUi.Label(campBox.ContractedBy(6f), ctrl.LastCampSummary);
                listTop += campBoxH;
            }

            Rect listRect = new Rect(leftInner.x, listTop, leftInner.width, leftInner.yMax - listTop);
            float rowHeight = 82f;
            float viewHeight = Math.Max(listRect.height - 2f, ledger.Count * (rowHeight + 6f) + 4f);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 18f, viewHeight);

            WindowUi.BeginScrollView(listRect, ref leftCapScrollPos, viewRect, true);
            try
            {
                if (ledger.Count == 0)
                {
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = new Color(0.75f, 0.78f, 0.84f);
                    WindowUi.Label(
                        new Rect(4f, 6f, viewRect.width - 8f, 70f),
                        ja ? "失陥したプレイヤー都市の記録はありません。右ペインから優先退避計画を確認・実行できます。"
                           : "No lost player cities recorded. Review or execute priority evacuation on the right pane.");
                    GUI.color = Color.white;
                }
                else
                {
                    float y = 0f;
                    for (int i = 0; i < ledger.Count; i++)
                    {
                        CapturedPlayerCityRecord rec = ledger[i];
                        if (rec == null)
                        {
                            continue;
                        }
                        Rect card = new Rect(0f, y, viewRect.width, rowHeight);
                        bool isSelected = string.Equals(selectedCapturedCityId, rec.cityId, StringComparison.Ordinal);
                        Color cardBg = isSelected ? new Color(0.34f, 0.24f, 0.26f, 0.95f) : new Color(0.16f, 0.15f, 0.18f, 0.88f);
                        Widgets.DrawBoxSolid(card, cardBg);
                        GUI.color = isSelected ? new Color(1f, 0.76f, 0.65f) : new Color(0.38f, 0.34f, 0.38f);
                        Widgets.DrawBox(card, 1);
                        GUI.color = Color.white;

                        if (Widgets.ButtonInvisible(card, true))
                        {
                            selectedCapturedCityId = rec.cityId;
                        }

                        Rect inner = card.ContractedBy(8f);
                        Text.Font = GameFont.Small;
                        Text.Anchor = TextAnchor.UpperLeft;
                        WindowUi.Label(new Rect(inner.x, inner.y, inner.width, 22f), rec.originalCityName);

                        Text.Font = GameFont.Tiny;
                        GUI.color = new Color(0.92f, 0.84f, 0.78f);
                        string line1 = ja
                            ? string.Format("状態：{0} ／ 占領国：{1}",
                                RimWorld17OccupationAndEvacuationController.GetCapturedStatusLabel(rec.status, true),
                                RimWorld17OccupationAndEvacuationController.GetNationLabel(rec.occupyingNationId, true))
                            : string.Format("Status: {0} / Occupier: {1}",
                                RimWorld17OccupationAndEvacuationController.GetCapturedStatusLabel(rec.status, false),
                                RimWorld17OccupationAndEvacuationController.GetNationLabel(rec.occupyingNationId, false));
                        WindowUi.Label(new Rect(inner.x, inner.y + 22f, inner.width, 18f), line1);

                        string line2 = ja
                            ? string.Format("被害 {0}% ／ 残留：捕虜{1}・住民{2}・逃亡{3}",
                                rec.damagePercent, rec.remainingPrisoners, rec.remainingOccupiedResidents, rec.remainingFugitives)
                            : string.Format("Dmg {0}% / Rem: POW {1}, Occ {2}, Fug {3}",
                                rec.damagePercent, rec.remainingPrisoners, rec.remainingOccupiedResidents, rec.remainingFugitives);
                        GUI.color = new Color(0.80f, 0.86f, 0.92f);
                        WindowUi.Label(new Rect(inner.x, inner.y + 42f, inner.width, 18f), line2);
                        GUI.color = Color.white;

                        y += rowHeight + 6f;
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }

            Rect rightInner = rightPane.ContractedBy(12f);
            float rightViewHeight = 680f;
            Rect rightViewRect = new Rect(0f, 0f, rightInner.width - 18f, rightViewHeight);

            WindowUi.BeginScrollView(rightInner, ref rightCapScrollPos, rightViewRect, true);
            try
            {
                RimWorld17OccupationAndEvacuationController.EvacuationPlanSnapshot snap = ctrl.BuildEvacuationPlanSnapshot();
                float y = 0f;

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                WindowUi.Label(
                    new Rect(0f, y, rightViewRect.width, 28f),
                    ja ? string.Format("優先退避シミュレーター（対象：{0}）", snap.homeMapLabel)
                       : string.Format("Priority Evacuation Simulator ({0})", snap.homeMapLabel));
                y += 32f;

                Rect simBox = new Rect(0f, y, rightViewRect.width, 146f);
                Widgets.DrawBoxSolid(simBox, new Color(0.13f, 0.16f, 0.20f, 0.92f));
                GUI.color = new Color(0.38f, 0.48f, 0.58f);
                Widgets.DrawBox(simBox, 1);
                GUI.color = Color.white;

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                string popLine = ja
                    ? string.Format("人員実測：入植者 {0}名［優先退避：子供 {1}名・負傷者 {2}名 ／ 一般 {3}名］／ 運搬動物 {4}頭（他動物 {5}頭）",
                        snap.totalColonists, snap.priorityChildren, snap.priorityInjured, snap.healthyAdults, snap.packAnimals, snap.otherAnimals)
                    : string.Format("Personnel: {0} colonists [Priority: {1} children, {2} injured / {3} adults] / {4} pack animals ({5} other)",
                        snap.totalColonists, snap.priorityChildren, snap.priorityInjured, snap.healthyAdults, snap.packAnimals, snap.otherAnimals);
                WindowUi.Label(new Rect(10f, y + 8f, rightViewRect.width - 20f, 36f), popLine);

                string supplyLine = ja
                    ? string.Format("重要物資実重量：食料 {0:0.1}kg({1}) ／ 医薬品 {2:0.1}kg({3}) ／ シルバー {4:0.1}kg({5}) ／ コンポーネント {6:0.1}kg({7})",
                        snap.foodMassKg, snap.foodCount, snap.medicineMassKg, snap.medicineCount,
                        snap.silverMassKg, snap.silverCount, snap.componentMassKg, snap.componentCount)
                    : string.Format("Priority Supplies: Food {0:0.1}kg ({1}) / Meds {2:0.1}kg ({3}) / Silver {4:0.1}kg ({5}) / Comp {6:0.1}kg ({7})",
                        snap.foodMassKg, snap.foodCount, snap.medicineMassKg, snap.medicineCount,
                        snap.silverMassKg, snap.silverCount, snap.componentMassKg, snap.componentCount);
                GUI.color = new Color(0.84f, 0.92f, 0.96f);
                WindowUi.Label(new Rect(10f, y + 46f, rightViewRect.width - 20f, 36f), supplyLine);
                GUI.color = Color.white;

                float ratioClamped = Mathf.Clamp01(snap.capacityUsageRatio);
                Color gaugeColor = snap.isSafeEvacuation
                    ? new Color(0.24f, 0.56f, 0.36f)
                    : new Color(0.76f, 0.32f, 0.22f);
                string gaugeLabel = ja
                    ? string.Format("積載重量ゲージ：重要物資 {0:0.1}kg ／ 積載可能量 {1:0.1}kg（放棄予定 {2:0.1}kg）",
                        snap.totalPrioritySupplyMassKg, snap.totalCarryCapacityKg, snap.abandonedSupplyMassKg)
                    : string.Format("Carry Mass Gauge: Supplies {0:0.1}kg / Capacity {1:0.1}kg (Abandoned {2:0.1}kg)",
                        snap.totalPrioritySupplyMassKg, snap.totalCarryCapacityKg, snap.abandonedSupplyMassKg);
                DrawStatusBar(new Rect(10f, y + 88f, rightViewRect.width - 20f, 24f), gaugeLabel, ratioClamped, gaugeColor);

                Text.Font = GameFont.Tiny;
                GUI.color = snap.isSafeEvacuation ? new Color(0.68f, 0.95f, 0.72f) : new Color(1f, 0.75f, 0.58f);
                string verdict = snap.isSafeEvacuation
                    ? (ja ? "判定：安全退避可能（子供・負傷者と全重要物資を積載可能）" : "Status: Safe evacuation possible for all priority personnel and supplies.")
                    : (ja ? "判定：積載超過（持ち出せない在庫は放棄記録となり、野営再起時も無償復元されません）"
                          : "Status: Over capacity (excess inventory is abandoned and will NOT be restored for free).");
                WindowUi.Label(new Rect(10f, y + 118f, rightViewRect.width - 20f, 22f), verdict);
                GUI.color = Color.white;
                y += 154f;

                float halfBtnW = (rightViewRect.width - 10f) * 0.5f;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                if (WindowUi.ButtonText(
                    new Rect(0f, y, halfBtnW, 34f),
                    ja ? "優先退避の試算を記録" : "Log Evacuation Estimate",
                    true, true, true))
                {
                    string fb;
                    CapturedPlayerCityRecord added = ctrl.ExecutePriorityEvacuationAndRecordFall(false, out fb);
                    if (added != null)
                    {
                        selectedCapturedCityId = added.cityId;
                    }
                    SetStatusBanner(fb, added == null);
                }

                if (WindowUi.ButtonText(
                    new Rect(halfBtnW + 10f, y, halfBtnW, 34f),
                    ja ? "野営再起の試算を記録" : "Log Camp Restart Estimate",
                    true, true, true))
                {
                    string fb;
                    CapturedPlayerCityRecord added = ctrl.ExecutePriorityEvacuationAndRecordFall(true, out fb);
                    if (added != null)
                    {
                        selectedCapturedCityId = added.cityId;
                    }
                    SetStatusBanner(fb, added == null);
                }
                y += 46f;

                CapturedPlayerCityRecord selected = null;
                for (int i = 0; i < ledger.Count; i++)
                {
                    if (ledger[i] != null && string.Equals(ledger[i].cityId, selectedCapturedCityId, StringComparison.Ordinal))
                    {
                        selected = ledger[i];
                        break;
                    }
                }

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                WindowUi.Label(
                    new Rect(0f, y, rightViewRect.width, 28f),
                    ja ? "選択中の失陥都市詳細 ＆ 奪還作戦" : "Selected Lost City Details & Recovery");
                y += 32f;

                if (selected == null)
                {
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = new Color(0.76f, 0.80f, 0.86f);
                    WindowUi.Label(
                        new Rect(0f, y, rightViewRect.width, 50f),
                        ja ? "左の台帳から失陥都市を選択すると、建物数・被害度・残留住民区分と奪還アクションが表示されます。"
                           : "Select a lost city from the left ledger to inspect building count, damage, remaining residents, and recovery actions.");
                    GUI.color = Color.white;
                    return;
                }

                Rect capBox = new Rect(0f, y, rightViewRect.width, 162f);
                Widgets.DrawBoxSolid(capBox, new Color(0.16f, 0.14f, 0.16f, 0.92f));
                GUI.color = new Color(0.55f, 0.38f, 0.40f);
                Widgets.DrawBox(capBox, 1);
                GUI.color = Color.white;

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                string cLine1 = ja
                    ? string.Format("元都市名：{0}（ID：{1}） ／ 状態：{2}",
                        selected.originalCityName, selected.cityId,
                        RimWorld17OccupationAndEvacuationController.GetCapturedStatusLabel(selected.status, true))
                    : string.Format("Original Name: {0} (ID: {1}) / Status: {2}",
                        selected.originalCityName, selected.cityId,
                        RimWorld17OccupationAndEvacuationController.GetCapturedStatusLabel(selected.status, false));
                WindowUi.Label(new Rect(10f, y + 8f, rightViewRect.width - 20f, 24f), cLine1);

                string cLine2 = ja
                    ? string.Format("占領国：{0} ／ 失陥 Day {1} ／ 当時建物数：{2} 棟 ／ 奪還日：{3}",
                        RimWorld17OccupationAndEvacuationController.GetNationLabel(selected.occupyingNationId, true),
                        selected.lostOnDay,
                        selected.buildingCountAtFall,
                        selected.liberatedOnDay > 0 ? ("Day " + selected.liberatedOnDay) : "未奪還")
                    : string.Format("Occupier: {0} / Lost Day {1} / Buildings at Fall: {2} / Recovered: {3}",
                        RimWorld17OccupationAndEvacuationController.GetNationLabel(selected.occupyingNationId, false),
                        selected.lostOnDay,
                        selected.buildingCountAtFall,
                        selected.liberatedOnDay > 0 ? ("Day " + selected.liberatedOnDay) : "Pending");
                WindowUi.Label(new Rect(10f, y + 34f, rightViewRect.width - 20f, 24f), cLine2);

                string cLine3 = ja
                    ? string.Format("残留住民区分：捕虜 {0} 名 ／ 占領下住民 {1} 名 ／ 逃亡 {2} 名",
                        selected.remainingPrisoners, selected.remainingOccupiedResidents, selected.remainingFugitives)
                    : string.Format("Remaining Residents: {0} POW / {1} Occupied Residents / {2} Fugitives",
                        selected.remainingPrisoners, selected.remainingOccupiedResidents, selected.remainingFugitives);
                GUI.color = new Color(1f, 0.86f, 0.70f);
                WindowUi.Label(new Rect(10f, y + 60f, rightViewRect.width - 20f, 24f), cLine3);
                GUI.color = Color.white;

                string cLine4 = ja
                    ? string.Format("退避実績：入植者 {0}名・動物 {1}頭・携行 {2:0.1}kg ／ 放棄物資 {3:0.1}kg（無償復元なし）",
                        selected.evacuatedColonists, selected.evacuatedAnimals, selected.evacuatedSupplyMassKg, selected.abandonedSupplyMassKg)
                    : string.Format("Evacuated: {0} colonists, {1} animals, {2:0.1}kg carried / {3:0.1}kg abandoned (no free restore)",
                        selected.evacuatedColonists, selected.evacuatedAnimals, selected.evacuatedSupplyMassKg, selected.abandonedSupplyMassKg);
                GUI.color = new Color(0.82f, 0.88f, 0.94f);
                WindowUi.Label(new Rect(10f, y + 86f, rightViewRect.width - 20f, 24f), cLine4);
                GUI.color = Color.white;

                DrawStatusBar(
                    new Rect(10f, y + 118f, (rightViewRect.width - 30f) * 0.5f, 24f),
                    ja ? string.Format("引継被害度：{0}%", selected.damagePercent)
                       : string.Format("Preserved Damage: {0}%", selected.damagePercent),
                    selected.damagePercent / 100f,
                    new Color(0.72f, 0.28f, 0.24f));

                DrawStatusBar(
                    new Rect(20f + ((rightViewRect.width - 30f) * 0.5f), y + 118f, (rightViewRect.width - 30f) * 0.5f, 24f),
                    ja ? string.Format("修復状態：{0}%", selected.repairProgressPercent)
                       : string.Format("Repair Progress: {0}%", selected.repairProgressPercent),
                    selected.repairProgressPercent / 100f,
                    new Color(0.28f, 0.54f, 0.68f));

                y += 172f;

                string militaryLabel = string.Equals(selected.status, RimWorld17OccupationAndEvacuationController.StatusAssaultInProgress, StringComparison.Ordinal)
                    ? (ja ? "軍事奪還作戦を完遂（残留住民救出）" : "Complete Military Recapture (Rescue Residents)")
                    : (ja ? "軍事奪還作戦の開始" : "Start Military Recapture Operation");

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                if (WindowUi.ButtonText(new Rect(0f, y, halfBtnW, 38f), militaryLabel, true, true, true))
                {
                    string fb;
                    bool ok = ctrl.ExecuteMilitaryRecaptureStep(selected.cityId, out fb);
                    SetStatusBanner(fb, !ok);
                }

                if (!selected.confirmedFall)
                {
                    WindowUi.Label(new Rect(halfBtnW + 10f, y, halfBtnW, 38f),
                        ja ? "試算・未確認のため交渉不可" : "Estimate or unverified. No payment.");
                }
                else
                {
                    string diploLabel = ja
                        ? string.Format("外交返還交渉（{0}銀・友好目安{1}）", selected.diplomaticSilverCost, selected.diplomaticGoodwillRequired)
                        : string.Format("Diplomatic Return ({0}s, Goodwill {1})", selected.diplomaticSilverCost, selected.diplomaticGoodwillRequired);
                    if (WindowUi.ButtonText(new Rect(halfBtnW + 10f, y, halfBtnW, 38f), diploLabel, true, true, true))
                    {
                        string fb;
                        bool ok = ctrl.ExecuteDiplomaticRecovery(selected.cityId, out fb);
                        SetStatusBanner(fb, !ok);
                    }
                }
                y += 48f;

                DrawOperationLogSection(new Rect(0f, y, rightViewRect.width, 130f), ctrl, ja);
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawOperationLogSection(Rect rect, RimWorld17OccupationAndEvacuationController ctrl, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.10f, 0.12f, 0.15f, 0.90f));
            GUI.color = new Color(0.32f, 0.36f, 0.42f);
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            Rect inner = rect.ContractedBy(8f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = new Color(0.75f, 0.84f, 0.95f);
            WindowUi.Label(new Rect(inner.x, inner.y, inner.width, 18f), ja ? "直近の統治・退避・奪還ログ" : "Recent Governance / Evacuation Log");

            GUI.color = new Color(0.84f, 0.86f, 0.90f);
            List<string> logs = ctrl.OperationLogs;
            StringBuilder sb = new StringBuilder();
            int limit = logs.Count < 5 ? logs.Count : 5;
            for (int i = 0; i < limit; i++)
            {
                if (i > 0)
                {
                    sb.AppendLine();
                }
                sb.Append("・ ");
                sb.Append(logs[i]);
            }
            if (limit == 0)
            {
                sb.Append(ja ? "履歴はまだありません。" : "No log entries yet.");
            }
            WindowUi.Label(new Rect(inner.x, inner.y + 20f, inner.width, inner.height - 20f), sb.ToString());
            GUI.color = Color.white;
        }

        private static void DrawPaneFrame(Rect rect)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.11f, 0.13f, 0.16f, 0.86f));
            GUI.color = new Color(0.30f, 0.34f, 0.40f);
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;
        }

        private static void DrawStatusBar(Rect rect, string label, float fillPercent, Color fillColor)
        {
            float clamped = Mathf.Clamp01(fillPercent);
            Widgets.DrawBoxSolid(rect, new Color(0.08f, 0.09f, 0.11f, 0.95f));
            if (clamped > 0.001f)
            {
                Rect fillRect = new Rect(rect.x + 1f, rect.y + 1f, (rect.width - 2f) * clamped, rect.height - 2f);
                Widgets.DrawBoxSolid(fillRect, fillColor);
            }
            GUI.color = new Color(0.45f, 0.50f, 0.56f);
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            WindowUi.Label(rect, label);
        }

        private void SetStatusBanner(string message, bool isError)
        {
            statusBanner = message != null ? message : string.Empty;
            statusBannerIsError = isError;
        }
    }
}