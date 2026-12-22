using Inheritance.Core;
using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    /// <summary>
    /// 六国共同防戦・偵察・防衛拠出の実行履歴レコード。
    /// </summary>
    public sealed class SwarmJointOperationRecord : IExposable
    {
        public int Day;
        public string OperationCode;
        public string TargetCultureKey;
        public string SummaryJa;
        public string SummaryEn;
        public int ThreatDelta;
        public int MembraneDelta;
        public int ObservationDelta;

        public SwarmJointOperationRecord()
        {
            OperationCode = string.Empty;
            TargetCultureKey = string.Empty;
            SummaryJa = string.Empty;
            SummaryEn = string.Empty;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Day, "INH_SwarmCmd_OpDay", 0);
            Scribe_Values.Look(ref OperationCode, "INH_SwarmCmd_OpCode", string.Empty);
            Scribe_Values.Look(ref TargetCultureKey, "INH_SwarmCmd_OpTarget", string.Empty);
            Scribe_Values.Look(ref SummaryJa, "INH_SwarmCmd_OpSumJa", string.Empty);
            Scribe_Values.Look(ref SummaryEn, "INH_SwarmCmd_OpSumEn", string.Empty);
            Scribe_Values.Look(ref ThreatDelta, "INH_SwarmCmd_OpThreatDelta", 0);
            Scribe_Values.Look(ref MembraneDelta, "INH_SwarmCmd_OpMembraneDelta", 0);
            Scribe_Values.Look(ref ObservationDelta, "INH_SwarmCmd_OpObsDelta", 0);
        }

        public string GetSummary(bool ja)
        {
            if (ja)
            {
                return SummaryJa != null ? SummaryJa : string.Empty;
            }
            return SummaryEn != null ? SummaryEn : string.Empty;
        }
    }

    /// <summary>
    /// 還元群 4 段階進行・大還元床・六国共同防戦を統括する WorldComponent。
    /// </summary>
    public sealed class RimWorld17SwarmCampaignCommandController : WorldComponent
    {
        public const int MaxThreatPoints = 1000;
        public const int SensorSweepCooldownDays = 5;
        public const int SupplyContributionSteelCost = 40;
        public const int JointDefenseSilverCost = 150;
        private const int MaxOperationHistoryCount = 20;

        public static readonly string[] CanonicalCultureKeys = new string[]
        {
            "starmound",
            "irontree",
            "forge",
            "whitecrown",
            "tidering",
            "skymark"
        };

        private int threatPoints;
        private int bleachedMembraneCoveragePercent;
        private int researchObservationLevel;
        private List<SwarmJointOperationRecord> jointOperations;
        private int totalJointDefenseOps;
        private int totalThreatSuppressed;
        private int lastSensorSweepDay;
        private string lastReportJa;
        private string lastReportEn;

        public static RimWorld17SwarmCampaignCommandController Current
        {
            get
            {
                var active = Find.World;
                return active == null ? null : active.GetComponent<RimWorld17SwarmCampaignCommandController>();
            }
        }

        public int ThreatPoints
        {
            get { return threatPoints; }
        }

        public int BleachedMembraneCoveragePercent
        {
            get { return bleachedMembraneCoveragePercent; }
        }

        public int ResearchObservationLevel
        {
            get { return researchObservationLevel; }
        }

        public List<SwarmJointOperationRecord> JointOperations
        {
            get
            {
                if (jointOperations == null)
                {
                    jointOperations = new List<SwarmJointOperationRecord>();
                }
                return jointOperations;
            }
        }

        public int TotalJointDefenseOps
        {
            get { return totalJointDefenseOps; }
        }

        public int TotalThreatSuppressed
        {
            get { return totalThreatSuppressed; }
        }

        public int LastSensorSweepDay
        {
            get { return lastSensorSweepDay; }
        }

        public RimWorld17SwarmCampaignCommandController(RimWorld.Planet.World world) : base(world)
        {
            threatPoints = 120;
            bleachedMembraneCoveragePercent = 12;
            researchObservationLevel = 15;
            jointOperations = new List<SwarmJointOperationRecord>();
            totalJointDefenseOps = 0;
            totalThreatSuppressed = 0;
            lastSensorSweepDay = -999;
            lastReportJa = "辺境の鉱物回収反応は静穏です。定期的な広域センサー掃討を推奨します。";
            lastReportEn = "Frontier mineral reclamation readings remain calm. Periodic wide-area sensor sweeps are recommended.";
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            if (jointOperations == null)
            {
                jointOperations = new List<SwarmJointOperationRecord>();
            }
            if (lastReportJa == null)
            {
                lastReportJa = string.Empty;
            }
            if (lastReportEn == null)
            {
                lastReportEn = string.Empty;
            }
            ClampState();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref threatPoints, "INH_SwarmCmd_ThreatPoints", 120);
            Scribe_Values.Look(ref bleachedMembraneCoveragePercent, "INH_SwarmCmd_BleachedMembranePct", 12);
            Scribe_Values.Look(ref researchObservationLevel, "INH_SwarmCmd_ResearchObsLevel", 15);
            Scribe_Collections.Look(ref jointOperations, "INH_SwarmCmd_JointOperations", LookMode.Deep);
            Scribe_Values.Look(ref totalJointDefenseOps, "INH_SwarmCmd_TotalJointDefenseOps", 0);
            Scribe_Values.Look(ref totalThreatSuppressed, "INH_SwarmCmd_TotalThreatSuppressed", 0);
            Scribe_Values.Look(ref lastSensorSweepDay, "INH_SwarmCmd_LastSensorSweepDay", -999);
            Scribe_Values.Look(ref lastReportJa, "INH_SwarmCmd_LastReportJa", string.Empty);
            Scribe_Values.Look(ref lastReportEn, "INH_SwarmCmd_LastReportEn", string.Empty);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (jointOperations == null)
                {
                    jointOperations = new List<SwarmJointOperationRecord>();
                }
                ClampState();
            }
        }

        public int GetCurrentStage()
        {
            if (threatPoints >= 750)
            {
                return 4;
            }
            if (threatPoints >= 500)
            {
                return 3;
            }
            if (threatPoints >= 250)
            {
                return 2;
            }
            return 1;
        }

        public string GetStageName(int stage, bool ja)
        {
            switch (stage)
            {
                case 1:
                    return ja ? "第1段階：微弱兆候期" : "Stage 1: Faint Trace Phase";
                case 2:
                    return ja ? "第2段階：辺境局地発生期" : "Stage 2: Frontier Local Emergence";
                case 3:
                    return ja ? "第3段階：地域侵蝕危機" : "Stage 3: Regional Erosion Crisis";
                default:
                    return ja ? "第4段階：大還元床活性化" : "Stage 4: Great Reduction Bed Activation";
            }
        }

        public string GetLastReport(bool ja)
        {
            if (ja)
            {
                return lastReportJa != null ? lastReportJa : string.Empty;
            }
            return lastReportEn != null ? lastReportEn : string.Empty;
        }

        public int GetCurrentCampaignDay()
        {
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host != null && host.IsEnabled && host.Campaign != null)
            {
                return host.Campaign.CurrentDay;
            }
            if (Find.TickManager != null)
            {
                return Find.TickManager.TicksGame / GenDate.TicksPerDay;
            }
            return 0;
        }

        public int GetSensorSweepCooldownRemaining()
        {
            int currentDay = GetCurrentCampaignDay();
            long elapsed = (long)currentDay - lastSensorSweepDay;
            if (elapsed >= SensorSweepCooldownDays)
            {
                return 0;
            }
            return (int)Math.Min(int.MaxValue, SensorSweepCooldownDays - elapsed);
        }

        public bool HasMutualDefensePact(string cultureKey)
        {
            RimWorld17SixNationTreatyController treatyCtrl = RimWorld17SixNationTreatyController.Current;
            if (treatyCtrl == null || string.IsNullOrEmpty(cultureKey))
            {
                return false;
            }
            return treatyCtrl.HasTreaty(cultureKey, SixNationTreatyKind.MutualDefensePact);
        }

        public int CountMutualDefensePacts()
        {
            int count = 0;
            for (int i = 0; i < CanonicalCultureKeys.Length; i++)
            {
                if (HasMutualDefensePact(CanonicalCultureKeys[i]))
                {
                    count++;
                }
            }
            return count;
        }

        public static string GetCultureDisplayName(string cultureKey, bool ja)
        {
            if (cultureKey == "starmound")
            {
                return ja ? "星墓（碑原評議会）" : "Starmound (Stelefield Council)";
            }
            if (cultureKey == "irontree")
            {
                return ja ? "鉄樹（根海共同体）" : "Irontree (Rootsea Commonwealth)";
            }
            if (cultureKey == "forge")
            {
                return ja ? "炉（炉路氏族連盟）" : "Forge (Forgeroad Clan League)";
            }
            if (cultureKey == "whitecrown")
            {
                return ja ? "白冠（白冠諸侯盟約）" : "Whitecrown (Whitecrown Compact)";
            }
            if (cultureKey == "tidering")
            {
                return ja ? "潮環（潮衡水務連邦）" : "Tidering (Tidebalance Hydro-Federation)";
            }
            if (cultureKey == "skymark")
            {
                return ja ? "空標（遠標観測同盟）" : "Skymark (Farbeacon Observatory League)";
            }
            return cultureKey != null ? cultureKey : string.Empty;
        }

        public static string GetCultureShortName(string cultureKey, bool ja)
        {
            if (cultureKey == "starmound")
            {
                return ja ? "星墓" : "Starmound";
            }
            if (cultureKey == "irontree")
            {
                return ja ? "鉄樹" : "Irontree";
            }
            if (cultureKey == "forge")
            {
                return ja ? "炉" : "Forge";
            }
            if (cultureKey == "whitecrown")
            {
                return ja ? "白冠" : "Whitecrown";
            }
            if (cultureKey == "tidering")
            {
                return ja ? "潮環" : "Tidering";
            }
            if (cultureKey == "skymark")
            {
                return ja ? "空標" : "Skymark";
            }
            return cultureKey != null ? cultureKey : string.Empty;
        }

        public Map GetHomeMap()
        {
            return HomePayment.Current.Home;
        }

        public int CountHomeResource(ThingDef def)
        {
            return HomePayment.Current.Count(def);
        }

        /// <summary>
        /// コマンド 1：広域センサー掃討（無料・クールダウン 5 日）
        /// </summary>
        public string ExecuteSensorSweep(bool ja)
        {
            int cooldown = GetSensorSweepCooldownRemaining();
            if (cooldown > 0)
            {
                return ja
                    ? string.Format("広域センサーは再較正中です（残り {0} 日）。", cooldown)
                    : string.Format("Wide-area sensors are recalibrating ({0} day(s) remaining).", cooldown);
            }

            int beforeObs = researchObservationLevel;
            researchObservationLevel = Mathf.Clamp(researchObservationLevel + 15, 0, 100);
            int actualGain = researchObservationLevel - beforeObs;
            lastSensorSweepDay = GetCurrentCampaignDay();

            string stageJa = GetStageName(GetCurrentStage(), true);
            string stageEn = GetStageName(GetCurrentStage(), false);
            lastReportJa = string.Format("広域走査完了：{0}。白化膜拡大率 {1}%、生態調査進捗 {2}%。", stageJa, bleachedMembraneCoveragePercent, researchObservationLevel);
            lastReportEn = string.Format("Wide-area sweep complete: {0}. Bleached membrane {1}%, ecology observation {2}%.", stageEn, bleachedMembraneCoveragePercent, researchObservationLevel);

            AddOperationRecord(
                "SENSOR_SWEEP",
                string.Empty,
                string.Format("広域センサー掃討を実施（生態調査 +{0}%）", actualGain),
                string.Format("Executed wide-area sensor sweep (Observation +{0}%)", actualGain),
                0,
                0,
                actualGain);

            return lastReportJa != null && ja ? lastReportJa : lastReportEn;
        }

        /// <summary>
        /// コマンド 2：防衛物資の共同拠出（本拠地スチール 40 消費）
        /// </summary>
        public string ExecuteSupplyContribution(string targetCultureKey, bool ja)
        {
            if (string.IsNullOrEmpty(targetCultureKey))
            {
                targetCultureKey = CanonicalCultureKeys[0];
            }

            string pending11 = RimWorld17ExchangeWorld11.Prepare("supply/" + targetCultureKey, 6); if (pending11 != null) return pending11;
            if (!RimWorld17LiveCampaignController.CanIssue(1) || !HomePayment.Current.Pay(ThingDefOf.Steel, SupplyContributionSteelCost))
            {
                return ja
                    ? string.Format("本拠地のスチールが不足しています（必要：{0}）。", SupplyContributionSteelCost)
                    : string.Format("Insufficient Steel at home colony (Required: {0}).", SupplyContributionSteelCost);
            }

            int beforeThreat = threatPoints;
            threatPoints = Mathf.Clamp(threatPoints - 65, 0, MaxThreatPoints);
            int suppressed = beforeThreat - threatPoints;
            totalThreatSuppressed += suppressed;

            int beforeMembrane = bleachedMembraneCoveragePercent;
            bleachedMembraneCoveragePercent = Mathf.Clamp(bleachedMembraneCoveragePercent - 8, 0, 100);
            int membraneDelta = bleachedMembraneCoveragePercent - beforeMembrane;

            RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
            if (liveCtrl != null)
            {
                liveCtrl.ApplyPaidRelation11(targetCultureKey, 6);
            }

            string nationJa = GetCultureShortName(targetCultureKey, true);
            string nationEn = GetCultureShortName(targetCultureKey, false);

            lastReportJa = string.Format("{0}へ防衛物資を拠出。脅威 -{1}、白化膜 {2}%、友好 +6。", nationJa, suppressed, membraneDelta);
            lastReportEn = string.Format("Contributed defense supplies to {0}. Threat -{1}, Membrane {2}%, Goodwill +6.", nationEn, suppressed, membraneDelta);

            AddOperationRecord(
                "SUPPLY_CONTRIBUTION",
                targetCultureKey,
                string.Format("{0}へスチール40拠出（脅威 -{1}、白化膜 {2}%、友好 +6）", nationJa, suppressed, membraneDelta),
                string.Format("Sent 40 Steel to {0} (Threat -{1}, Membrane {2}%, Goodwill +6)", nationEn, suppressed, membraneDelta),
                -suppressed,
                membraneDelta,
                0);

            return ja ? lastReportJa : lastReportEn;
        }

        /// <summary>
        /// コマンド 3：六国共同防戦作戦の発動（本拠地シルバー 150 消費・条約国数で効果増）
        /// </summary>
        public string ExecuteSixNationJointDefense(bool ja)
        {
            if (threatPoints <= 0 && bleachedMembraneCoveragePercent <= 0) return "現在、共同防戦の対象はありません。";
            HomePayment payment = HomePayment.Current;
            string pending11 = RimWorld17ExchangeWorld11.Prepare("joint-defense", 12); if (pending11 != null) return pending11;
            if (!RimWorld17LiveCampaignController.CanIssue(CanonicalCultureKeys.Length) ||
                !payment.Pay(ThingDefOf.Silver, JointDefenseSilverCost))
            {
                return ja
                    ? string.Format("本拠地のシルバーが不足しています（必要：{0}）。", JointDefenseSilverCost)
                    : string.Format("Insufficient Silver at home colony (Required: {0}).", JointDefenseSilverCost);
            }

            int treatyCount = CountMutualDefensePacts();
            int plannedSuppression = 140 + (treatyCount * 20);

            int beforeThreat = threatPoints;
            threatPoints = Mathf.Clamp(threatPoints - plannedSuppression, 0, MaxThreatPoints);
            int suppressed = beforeThreat - threatPoints;
            totalThreatSuppressed += suppressed;
            totalJointDefenseOps++;

            int beforeMembrane = bleachedMembraneCoveragePercent;
            bleachedMembraneCoveragePercent = Mathf.Clamp(bleachedMembraneCoveragePercent - 15, 0, 100);
            int membraneDelta = bleachedMembraneCoveragePercent - beforeMembrane;

            RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
            if (liveCtrl != null)
            {
                for (int i = 0; i < CanonicalCultureKeys.Length; i++)
                {
                    if (suppressed > 0 || membraneDelta < 0) RimWorld17ExchangeWorld11.Current.Record(Exchange11.Defense, CanonicalCultureKeys[i], totalJointDefenseOps + "-" + CanonicalCultureKeys[i]);
                }
            }

            string rewardSummaryJa;
            string rewardSummaryEn;
            DropJointDefenseRewards(payment.Home, treatyCount, out rewardSummaryJa, out rewardSummaryEn);

            string letterTitle = ja ? "六国共同防戦作戦：戦果報告" : "Six-Nation Joint Defense: Operation Report";
            string letterBody = ja
                ? string.Format(
                    "六国家の連携による防戦作戦が完了しました。\n\n参加相互防衛条約国：{0} 国\n脅威値低減：-{1}\n白化膜後退：{2}%\n全六国家友好度：+4\n戦果物資：{3}",
                    treatyCount, suppressed, membraneDelta, rewardSummaryJa)
                : string.Format(
                    "The Six-Nation Joint Defense operation has concluded.\n\nMutual Defense Pact Allies: {0}\nThreat Suppressed: -{1}\nBleached Membrane Shift: {2}%\nAll Six Nations Goodwill: +4\nRecovered Supplies: {3}",
                    treatyCount, suppressed, membraneDelta, rewardSummaryEn);

            if (Find.LetterStack != null)
            {
                Find.LetterStack.ReceiveLetter(letterTitle, letterBody, LetterDefOf.PositiveEvent);
            }

            lastReportJa = string.Format("六国共同防戦完了（条約国 {0}）。脅威 -{1}、白化膜 {2}%、全六国友好 +4。", treatyCount, suppressed, membraneDelta);
            lastReportEn = string.Format("Six-Nation Joint Defense complete ({0} pact allies). Threat -{1}, Membrane {2}%, All 6 Nations +4.", treatyCount, suppressed, membraneDelta);

            AddOperationRecord(
                "JOINT_DEFENSE",
                "all",
                string.Format("六国共同防戦を発動（条約 {0} 国、脅威 -{1}、白化膜 {2}%）", treatyCount, suppressed, membraneDelta),
                string.Format("Launched Six-Nation Joint Defense ({0} pacts, Threat -{1}, Membrane {2}%)", treatyCount, suppressed, membraneDelta),
                -suppressed,
                membraneDelta,
                0);

            return ja ? lastReportJa : lastReportEn;
        }

        /// <summary>
        /// コマンド 4：辺境状況の進捗シミュレート（Dev/テスト用・脅威値 +120）
        /// </summary>
        public string ExecuteFrontierEscalationSimulation(bool ja)
        {
            if (!Prefs.DevMode) return string.Empty;
            int stageBefore = GetCurrentStage();
            int beforeThreat = threatPoints;
            threatPoints = Mathf.Clamp(threatPoints + 120, 0, MaxThreatPoints);
            int threatDelta = threatPoints - beforeThreat;

            int beforeMembrane = bleachedMembraneCoveragePercent;
            bleachedMembraneCoveragePercent = Mathf.Clamp(bleachedMembraneCoveragePercent + 10, 0, 100);
            int membraneDelta = bleachedMembraneCoveragePercent - beforeMembrane;

            int stageAfter = GetCurrentStage();
            if (stageAfter > stageBefore && Find.LetterStack != null)
            {
                string title = ja ? "還元群フェーズ移行通知" : "Reduction Swarm Phase Transition";
                string body = ja
                    ? string.Format("辺境の還元群活動が「{0}」へ移行しました。白化膜拡大率は {1}% です。六国共同防戦または防衛物資拠出を検討してください。", GetStageName(stageAfter, true), bleachedMembraneCoveragePercent)
                    : string.Format("Frontier Reduction Swarm activity has entered \"{0}\". Bleached membrane coverage is {1}%. Consider launching Joint Defense or contributing supplies.", GetStageName(stageAfter, false), bleachedMembraneCoveragePercent);
                Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.ThreatSmall);
            }

            lastReportJa = string.Format("辺境状況シミュレート実行：脅威 +{0}、白化膜 +{1}%（現在 {2}）。", threatDelta, membraneDelta, GetStageName(stageAfter, true));
            lastReportEn = string.Format("Frontier simulation executed: Threat +{0}, Membrane +{1}% (Now {2}).", threatDelta, membraneDelta, GetStageName(stageAfter, false));

            AddOperationRecord(
                "SIMULATE_ESCALATION",
                string.Empty,
                string.Format("辺境状況シミュレート（脅威 +{0}、白化膜 +{1}%）", threatDelta, membraneDelta),
                string.Format("Simulated frontier escalation (Threat +{0}, Membrane +{1}%)", threatDelta, membraneDelta),
                threatDelta,
                membraneDelta,
                0);

            return ja ? lastReportJa : lastReportEn;
        }

        private void DropJointDefenseRewards(Map home, int treatyCount, out string summaryJa, out string summaryEn)
        {
            int plasteelCount = 15 + (treatyCount * 5);
            int compCount = 2 + (treatyCount / 2);

            if (home == null)
            {
                summaryJa = "投下先マップなし";
                summaryEn = "No drop map available";
                return;
            }

            List<Thing> dropList = new List<Thing>();
            AddSplitStacks(dropList, ThingDefOf.Plasteel, plasteelCount);
            AddSplitStacks(dropList, ThingDefOf.ComponentIndustrial, compCount);

            IntVec3 dropSpot = DropCellFinder.TradeDropSpot(home);
            DropPodUtility.DropThingsNear(dropSpot, home, dropList, 110, false, false, true);

            summaryJa = string.Format("プラスチール x{0}、コンポーネント x{1}", plasteelCount, compCount);
            summaryEn = string.Format("Plasteel x{0}, Components x{1}", plasteelCount, compCount);
        }

        private static void AddSplitStacks(List<Thing> list, ThingDef def, int totalCount)
        {
            if (def == null || totalCount <= 0)
            {
                return;
            }
            int maxChunk = Math.Min(500, Math.Max(1, def.stackLimit));
            int remaining = totalCount;
            while (remaining > 0)
            {
                int count = Math.Min(remaining, maxChunk);
                Thing t = ThingMaker.MakeThing(def);
                t.stackCount = count;
                list.Add(t);
                remaining -= count;
            }
        }

        private void AddOperationRecord(
            string opCode,
            string targetCultureKey,
            string summaryJa,
            string summaryEn,
            int threatDelta,
            int membraneDelta,
            int obsDelta)
        {
            if (jointOperations == null)
            {
                jointOperations = new List<SwarmJointOperationRecord>();
            }
            SwarmJointOperationRecord rec = new SwarmJointOperationRecord();
            rec.Day = GetCurrentCampaignDay();
            rec.OperationCode = opCode;
            rec.TargetCultureKey = targetCultureKey;
            rec.SummaryJa = summaryJa;
            rec.SummaryEn = summaryEn;
            rec.ThreatDelta = threatDelta;
            rec.MembraneDelta = membraneDelta;
            rec.ObservationDelta = obsDelta;

            jointOperations.Insert(0, rec);
            while (jointOperations.Count > MaxOperationHistoryCount)
            {
                jointOperations.RemoveAt(jointOperations.Count - 1);
            }
        }

        private void ClampState()
        {
            if (jointOperations == null) jointOperations = new List<SwarmJointOperationRecord>();
            jointOperations.RemoveAll(delegate(SwarmJointOperationRecord item) { return item == null; });
            if (jointOperations.Count > MaxOperationHistoryCount)
                jointOperations.RemoveRange(MaxOperationHistoryCount, jointOperations.Count - MaxOperationHistoryCount);
            threatPoints = Mathf.Clamp(threatPoints, 0, MaxThreatPoints);
            bleachedMembraneCoveragePercent = Mathf.Clamp(bleachedMembraneCoveragePercent, 0, 100);
            researchObservationLevel = Mathf.Clamp(researchObservationLevel, 0, 100);
        }
    }

    /// <summary>
    /// 還元群 4 段階進行・大還元床・六国共同防戦 司令部 UI ウィンドウ（1060 x 680）。
    /// </summary>
    public sealed class RimWorld17SwarmCampaignCommandWindow : Window
    {
        private sealed class SwarmEcologyEntry
        {
            public string Code;
            public string NameJa;
            public string NameEn;
            public string RoleJa;
            public string RoleEn;
            public string DescriptionJa;
            public string DescriptionEn;
            public int UnlockObservationLevel;
            public string CountermeasureJa;
            public string CountermeasureEn;
        }

        private const int TabCommand = 0;
        private const int TabCodex = 1;
        private const int TabResearch = 2;

        private static readonly Color BgHeader = new Color(0.11f, 0.14f, 0.17f, 0.96f);
        private static readonly Color BgCard = new Color(0.14f, 0.17f, 0.20f, 0.92f);
        private static readonly Color BgCardSelected = new Color(0.20f, 0.28f, 0.34f, 0.96f);
        private static readonly Color BorderSubtle = new Color(0.36f, 0.45f, 0.52f, 0.75f);
        private static readonly Color AccentCyan = new Color(0.45f, 0.80f, 0.88f, 1.0f);
        private static readonly Color AccentAmber = new Color(0.92f, 0.74f, 0.36f, 1.0f);
        private static readonly Color AccentGreen = new Color(0.48f, 0.84f, 0.56f, 1.0f);
        private static readonly Color AccentMuted = new Color(0.68f, 0.73f, 0.78f, 1.0f);

        private int activeTab;
        private int selectedCultureIndex;
        private int selectedCodexIndex;
        private string feedbackMessage;
        private Vector2 logScrollPos;
        private Vector2 codexListScrollPos;
        private Vector2 codexDetailScrollPos;
        private Vector2 researchScrollPos;

        private readonly List<SwarmEcologyEntry> codexEntries;

        public override Vector2 InitialSize
        {
            get { return !summary.Expanded ? WindowUi.Size(650f, 284f) : WindowUi.Size(1060f, 680f); }
        }

        public RimWorld17SwarmCampaignCommandWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = true;
            forcePause = false;
            closeOnClickedOutside = false;
            activeTab = TabCommand;
            selectedCultureIndex = 0;
            selectedCodexIndex = 0;
            feedbackMessage = string.Empty;
            logScrollPos = Vector2.zero;
            codexListScrollPos = Vector2.zero;
            codexDetailScrollPos = Vector2.zero;
            researchScrollPos = Vector2.zero;
            codexEntries = BuildCodexEntries();
        }

        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        private readonly DashboardSummary summary = new DashboardSummary();

        private string[] SummaryLines(bool ja)
        {
            var ctrl = RimWorld17SwarmCampaignCommandController.Current;
            int stage = ctrl == null ? 0 : ctrl.GetCurrentStage();
            return new[] { ja ? "還元群対策" : "Swarm response",
                stage < 2 ? (ja ? "未出現（脅威250で出現）" : "No outbreak · starts at 250 threat") : ctrl.GetStageName(stage, ja),
                stage < 2 ? "" : String.Format(ja ? "脅威 {0}　合同防衛 {1}回" : "Threat {0}   Joint operations {1}",
                    ctrl.ThreatPoints, ctrl.TotalJointDefenseOps), ja ? "対策と記録" : "Actions & history",
                ctrl == null ? "" : ctrl.GetLastReport(ja) };
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                summary.Draw(this, inRect, ref viewportScroll, 1024f, 624f, doCloseButton, DrawContents, SummaryLines);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                RimWorld17SwarmCampaignCommandController ctrl = RimWorld17SwarmCampaignCommandController.Current;
                if (ctrl == null)
                {
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    WindowUi.Label(inRect, ja ? "まだ防衛の情報が届いていません。" : "Swarm Campaign Command Controller is not initialized.");
                    return;
                }

                Rect headerRect = new Rect(inRect.x, inRect.y, inRect.width, 118f);
                DrawHeader(headerRect, ctrl, ja);

                Rect tabBarRect = new Rect(inRect.x, headerRect.yMax + 8f, inRect.width, 32f);
                DrawTabBar(tabBarRect, ja);

                Rect bodyRect = new Rect(inRect.x, tabBarRect.yMax + 8f, inRect.width, inRect.height - (tabBarRect.yMax - inRect.y) - 8f);
                if (activeTab == TabCommand)
                {
                    DrawCommandTab(bodyRect, ctrl, ja);
                }
                else if (activeTab == TabCodex)
                {
                    DrawCodexTab(bodyRect, ctrl, ja);
                }
                else
                {
                    DrawResearchTab(bodyRect, ctrl, ja);
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawHeader(Rect rect, RimWorld17SwarmCampaignCommandController ctrl, bool ja)
        {
            Widgets.DrawBoxSolid(rect, BgHeader);
            GUI.color = BorderSubtle;
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            Rect titleRect = new Rect(rect.x + 14f, rect.y + 8f, rect.width - 290f, 28f);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            WindowUi.Label(titleRect, ja ? "還元群と共同防戦" : "Reduction Swarm & Joint Defense");

            RimWorld17CityDefenseAndLiberationController defCtrl = RimWorld17CityDefenseAndLiberationController.Current;
            Rect cityStatusRect = new Rect(rect.xMax - 270f, rect.y + 8f, 256f, 26f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = AccentMuted;
            if (defCtrl != null)
            {
                int sieges = defCtrl.ActiveSieges != null ? defCtrl.ActiveSieges.Count : 0;
                int liberated = defCtrl.CitiesLiberatedCount;
                WindowUi.Label(cityStatusRect, ja
                    ? string.Format("進行中包囲戦: {0}  |  解放都市: {1}", sieges, liberated)
                    : string.Format("Active Sieges: {0}  |  Liberated Cities: {1}", sieges, liberated));
            }
            else
            {
                WindowUi.Label(cityStatusRect, ja
                    ? string.Format("共同防戦累計: {0} 回", ctrl.TotalJointDefenseOps)
                    : string.Format("Joint Defense Ops: {0}", ctrl.TotalJointDefenseOps));
            }
            GUI.color = Color.white;

            // 4段階ステッパーバー
            int currentStage = ctrl.GetCurrentStage();
            float stepY = rect.y + 40f;
            float stepGap = 8f;
            float stepWidth = (rect.width - 28f - (stepGap * 3f)) / 4f;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;

            for (int stage = 1; stage <= 4; stage++)
            {
                Rect stepRect = new Rect(rect.x + 14f + ((stage - 1) * (stepWidth + stepGap)), stepY, stepWidth, 24f);
                bool active = stage == currentStage;
                bool passed = stage < currentStage;
                Color bg = active ? new Color(0.24f, 0.42f, 0.48f, 0.95f) : (passed ? new Color(0.18f, 0.26f, 0.28f, 0.9f) : new Color(0.10f, 0.12f, 0.14f, 0.9f));
                Widgets.DrawBoxSolid(stepRect, bg);
                GUI.color = active ? AccentCyan : BorderSubtle;
                Widgets.DrawBox(stepRect, 1);
                GUI.color = active ? Color.white : AccentMuted;
                WindowUi.Label(stepRect, ctrl.GetStageName(stage, ja));
            }
            GUI.color = Color.white;

            // 3つの主要ゲージ
            float gaugeY = rect.y + 72f;
            float gaugeGap = 14f;
            float gaugeW = (rect.width - 28f - (gaugeGap * 2f)) / 3f;

            DrawMetricGauge(
                new Rect(rect.x + 14f, gaugeY, gaugeW, 36f),
                ja ? string.Format("還元群 脅威値: {0} / {1}", ctrl.ThreatPoints, RimWorld17SwarmCampaignCommandController.MaxThreatPoints)
                   : string.Format("Swarm Threat: {0} / {1}", ctrl.ThreatPoints, RimWorld17SwarmCampaignCommandController.MaxThreatPoints),
                (float)ctrl.ThreatPoints / (float)RimWorld17SwarmCampaignCommandController.MaxThreatPoints,
                AccentAmber);

            DrawMetricGauge(
                new Rect(rect.x + 14f + gaugeW + gaugeGap, gaugeY, gaugeW, 36f),
                ja ? string.Format("惑星辺境 白化膜拡大率: {0}%", ctrl.BleachedMembraneCoveragePercent)
                   : string.Format("Bleached Membrane Coverage: {0}%", ctrl.BleachedMembraneCoveragePercent),
                (float)ctrl.BleachedMembraneCoveragePercent / 100f,
                AccentCyan);

            DrawMetricGauge(
                new Rect(rect.x + 14f + ((gaugeW + gaugeGap) * 2f), gaugeY, gaugeW, 36f),
                ja ? string.Format("生態調査進捗: {0}%", ctrl.ResearchObservationLevel)
                   : string.Format("Ecology Observation: {0}%", ctrl.ResearchObservationLevel),
                (float)ctrl.ResearchObservationLevel / 100f,
                AccentGreen);
        }

        private void DrawMetricGauge(Rect rect, string label, float fillPercent, Color barColor)
        {
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            WindowUi.Label(new Rect(rect.x, rect.y, rect.width, 18f), label);

            Rect barRect = new Rect(rect.x, rect.y + 19f, rect.width, 14f);
            Widgets.DrawBoxSolid(barRect, new Color(0.08f, 0.10f, 0.12f, 1f));
            float clamped = Mathf.Clamp01(fillPercent);
            if (clamped > 0f)
            {
                Widgets.DrawBoxSolid(new Rect(barRect.x + 1f, barRect.y + 1f, (barRect.width - 2f) * clamped, barRect.height - 2f), barColor);
            }
            GUI.color = BorderSubtle;
            Widgets.DrawBox(barRect, 1);
            GUI.color = Color.white;
        }

        private void DrawTabBar(Rect rect, bool ja)
        {
            float gap = 8f;
            float w = (rect.width - (gap * 2f)) / 3f;
            DrawTabButton(new Rect(rect.x, rect.y, w, rect.height), ja ? "1. 司令部・六国共同防戦" : "1. Command & Joint Defense", TabCommand);
            DrawTabButton(new Rect(rect.x + w + gap, rect.y, w, rect.height), ja ? "2. 還元群 7ユニット＋大還元床 生態図鑑" : "2. Swarm Ecology Codex (8 Entries)", TabCodex);
            DrawTabButton(new Rect(rect.x + ((w + gap) * 2f), rect.y, w, rect.height), ja ? "3. 対策研究 ＆ 白化膜対処ガイド" : "3. Countermeasure Research & Guide", TabResearch);
        }

        private void DrawTabButton(Rect rect, string label, int tabIndex)
        {
            bool selected = activeTab == tabIndex;
            Widgets.DrawBoxSolid(rect, selected ? BgCardSelected : BgCard);
            GUI.color = selected ? AccentCyan : BorderSubtle;
            Widgets.DrawBox(rect, 1);
            GUI.color = selected ? Color.white : AccentMuted;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            if (Widgets.ButtonInvisible(rect))
            {
                activeTab = tabIndex;
            }
            WindowUi.Label(rect, label);
            GUI.color = Color.white;
        }

        private void DrawCommandTab(Rect rect, RimWorld17SwarmCampaignCommandController ctrl, bool ja)
        {
            float leftWidth = 650f;
            float gap = 12f;
            Rect leftRect = new Rect(rect.x, rect.y, leftWidth, rect.height);
            Rect rightRect = new Rect(leftRect.xMax + gap, rect.y, rect.width - leftWidth - gap, rect.height);

            // 左ペイン：4つの作戦コマンドカード（2x2）
            float cardGap = 10f;
            float cardW = (leftRect.width - cardGap) / 2f;
            float cardH = 196f;

            // カード1：広域センサー掃討
            int sweepCd = ctrl.GetSensorSweepCooldownRemaining();
            DrawOperationCard(
                new Rect(leftRect.x, leftRect.y, cardW, cardH),
                ja ? "広域センサー掃討" : "Wide-Area Sensor Sweep",
                ja ? "コスト：無料（クールダウン 5 日）" : "Cost: Free (5-day cooldown)",
                ja ? "効果：生態調査進捗 +15%、辺境の白化膜動向レポートを更新します。" : "Effect: Ecology Observation +15%, updates frontier membrane report.",
                sweepCd > 0
                    ? (ja ? string.Format("待機中（残り {0} 日）", sweepCd) : string.Format("Cooldown ({0}d)", sweepCd))
                    : (ja ? "センサー掃討を実行" : "Run Sensor Sweep"),
                sweepCd == 0,
                delegate
                {
                    feedbackMessage = ctrl.ExecuteSensorSweep(ja);
                });

            // カード2：防衛物資の共同拠出
            int steelAvailable = ctrl.CountHomeResource(ThingDefOf.Steel);
            string selectedKey = RimWorld17SwarmCampaignCommandController.CanonicalCultureKeys[selectedCultureIndex];
            DrawSupplyContributionCard(
                new Rect(leftRect.x + cardW + cardGap, leftRect.y, cardW, cardH),
                ctrl,
                selectedKey,
                steelAvailable,
                ja);

            // カード3：六国共同防戦作戦
            int silverAvailable = ctrl.CountHomeResource(ThingDefOf.Silver);
            int pactCount = ctrl.CountMutualDefensePacts();
            int totalSuppress = 140 + (pactCount * 20);
            DrawOperationCard(
                new Rect(leftRect.x, leftRect.y + cardH + cardGap, cardW, cardH),
                ja ? "六国共同防戦作戦の発動" : "Launch Six-Nation Joint Defense",
                ja ? string.Format("コスト：シルバー {0}（所持 {1}）", RimWorld17SwarmCampaignCommandController.JointDefenseSilverCost, silverAvailable)
                   : string.Format("Cost: {0} Silver (Stock: {1})", RimWorld17SwarmCampaignCommandController.JointDefenseSilverCost, silverAvailable),
                ja ? string.Format("効果：脅威 -{0}（条約 {1} 国ボーナス込）、白化膜 -15%、全六国友好 +4、戦果物資ドロップ。", totalSuppress, pactCount)
                   : string.Format("Effect: Threat -{0} ({1} pact bonus), Membrane -15%, All 6 Nations +4, Supply drop.", totalSuppress, pactCount),
                ja ? "共同防戦を発動" : "Launch Joint Defense",
                silverAvailable >= RimWorld17SwarmCampaignCommandController.JointDefenseSilverCost,
                delegate
                {
                    feedbackMessage = ctrl.ExecuteSixNationJointDefense(ja);
                });

            // カード4：辺境状況の進捗シミュレート（Dev/テスト用）
            if (Prefs.DevMode)
            {
                DrawOperationCard(
                    new Rect(leftRect.x + cardW + cardGap, leftRect.y + cardH + cardGap, cardW, cardH),
                    ja ? "辺境状況の進捗シミュレート（検証用）" : "Simulate Frontier Escalation (Dev)",
                    ja ? "コスト：無料（段階遷移テスト用）" : "Cost: Free (Phase transition test)",
                    ja ? "効果：脅威値 +120、白化膜 +10%。段階遷移通知や防戦作戦の挙動を即座に検証できます。" : "Effect: Threat +120, Membrane +10%. Instantly test phase transitions and defense ops.",
                    ja ? "進捗シミュレート実行" : "Run Escalation Sim",
                    true,
                    delegate
                    {
                        feedbackMessage = ctrl.ExecuteFrontierEscalationSimulation(ja);
                    });
            }

            // 下部フィードバック＆最新レポートバー
            Rect reportRect = new Rect(leftRect.x, leftRect.y + (cardH * 2f) + (cardGap * 2f), leftRect.width, leftRect.height - ((cardH * 2f) + (cardGap * 2f)));
            Widgets.DrawBoxSolid(reportRect, BgCard);
            GUI.color = BorderSubtle;
            Widgets.DrawBox(reportRect, 1);
            GUI.color = Color.white;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            string displayMsg = !string.IsNullOrEmpty(feedbackMessage) ? feedbackMessage : ctrl.GetLastReport(ja);
            WindowUi.Label(new Rect(reportRect.x + 10f, reportRect.y + 8f, reportRect.width - 20f, reportRect.height - 16f),
                (ja ? "【司令部報告】" : "[HQ Report] ") + displayMsg);

            // 右ペイン上部：六国家の相互防衛条約参加状況バッジ
            float badgeBoxH = 210f;
            Rect badgeRect = new Rect(rightRect.x, rightRect.y, rightRect.width, badgeBoxH);
            DrawSixNationBadges(badgeRect, ctrl, ja);

            // 右ペイン下部：最新作戦ログ
            Rect logRect = new Rect(rightRect.x, badgeRect.yMax + 10f, rightRect.width, rightRect.height - badgeBoxH - 10f);
            DrawOperationLog(logRect, ctrl, ja);
        }

        private void DrawOperationCard(
            Rect rect,
            string title,
            string costText,
            string effectText,
            string buttonText,
            bool canExecute,
            Action onClick)
        {
            Widgets.DrawBoxSolid(rect, BgCard);
            GUI.color = BorderSubtle;
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            WindowUi.Label(new Rect(rect.x + 12f, rect.y + 10f, rect.width - 24f, 24f), title);

            Text.Font = GameFont.Tiny;
            GUI.color = AccentAmber;
            WindowUi.Label(new Rect(rect.x + 12f, rect.y + 38f, rect.width - 24f, 22f), costText);

            GUI.color = Color.white;
            int split = effectText.IndexOfAny(new char[] { '、', '。', ',', '.' });
            string brief = split < 0 ? effectText : effectText.Substring(0, split);
            WindowUi.Label(new Rect(rect.x + 12f, rect.y + 66f, rect.width - 24f, 56f), brief);
            TooltipHandler.TipRegion(rect, effectText);

            Rect btnRect = new Rect(rect.x + 12f, rect.yMax - 40f, rect.width - 24f, 30f);
            if (!canExecute)
            {
                GUI.color = AccentMuted;
            }
            if (WindowUi.ButtonText(btnRect, buttonText) && canExecute && onClick != null)
            {
                onClick();
            }
            GUI.color = Color.white;
        }

        private void DrawSupplyContributionCard(
            Rect rect,
            RimWorld17SwarmCampaignCommandController ctrl,
            string selectedKey,
            int steelAvailable,
            bool ja)
        {
            Widgets.DrawBoxSolid(rect, BgCard);
            GUI.color = BorderSubtle;
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            WindowUi.Label(new Rect(rect.x + 12f, rect.y + 10f, rect.width - 24f, 24f), ja ? "防衛物資の共同拠出" : "Joint Defense Supply Contribution");

            Text.Font = GameFont.Tiny;
            GUI.color = AccentAmber;
            WindowUi.Label(new Rect(rect.x + 12f, rect.y + 36f, rect.width - 24f, 20f),
                ja ? string.Format("コスト：スチール {0}（所持 {1}）", RimWorld17SwarmCampaignCommandController.SupplyContributionSteelCost, steelAvailable)
                   : string.Format("Cost: {0} Steel (Stock: {1})", RimWorld17SwarmCampaignCommandController.SupplyContributionSteelCost, steelAvailable));

            GUI.color = Color.white;
            WindowUi.Label(new Rect(rect.x + 12f, rect.y + 56f, rect.width - 24f, 44f),
                ja ? "効果：脅威 -65、白化膜 -8%、選択国家の友好 +6。"
                   : "Effect: Threat -65, Membrane -8%, Selected nation goodwill +6.");

            // 国家切替ボタン
            Rect nationBtnRect = new Rect(rect.x + 12f, rect.y + 106f, rect.width - 24f, 26f);
            string nationLabel = (ja ? "拠出先：" : "Target: ") + RimWorld17SwarmCampaignCommandController.GetCultureShortName(selectedKey, ja);
            if (WindowUi.ButtonText(nationBtnRect, nationLabel))
            {
                selectedCultureIndex = (selectedCultureIndex + 1) % RimWorld17SwarmCampaignCommandController.CanonicalCultureKeys.Length;
            }

            bool canExecute = steelAvailable >= RimWorld17SwarmCampaignCommandController.SupplyContributionSteelCost;
            Rect execRect = new Rect(rect.x + 12f, rect.yMax - 40f, rect.width - 24f, 30f);
            if (!canExecute)
            {
                GUI.color = AccentMuted;
            }
            if (WindowUi.ButtonText(execRect, ja ? "防衛物資を拠出" : "Send Defense Supplies") && canExecute)
            {
                feedbackMessage = ctrl.ExecuteSupplyContribution(selectedKey, ja);
            }
            GUI.color = Color.white;
        }

        private void DrawSixNationBadges(Rect rect, RimWorld17SwarmCampaignCommandController ctrl, bool ja)
        {
            Widgets.DrawBoxSolid(rect, BgCard);
            GUI.color = BorderSubtle;
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            WindowUi.Label(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 24f),
                ja ? "六国家 相互防衛条約 参加状況" : "Six-Nation Mutual Defense Pact Status");

            Text.Font = GameFont.Tiny;
            float y = rect.y + 36f;
            float rowH = 26f;
            for (int i = 0; i < RimWorld17SwarmCampaignCommandController.CanonicalCultureKeys.Length; i++)
            {
                string key = RimWorld17SwarmCampaignCommandController.CanonicalCultureKeys[i];
                bool hasPact = ctrl.HasMutualDefensePact(key);
                Rect rowRect = new Rect(rect.x + 10f, y + (i * (rowH + 2f)), rect.width - 20f, rowH);
                Widgets.DrawBoxSolid(rowRect, hasPact ? new Color(0.16f, 0.28f, 0.22f, 0.9f) : new Color(0.11f, 0.13f, 0.15f, 0.9f));

                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                WindowUi.Label(new Rect(rowRect.x + 8f, rowRect.y, rowRect.width - 106f, rowRect.height),
                    RimWorld17SwarmCampaignCommandController.GetCultureDisplayName(key, ja));

                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = hasPact ? AccentGreen : AccentMuted;
                WindowUi.Label(new Rect(rowRect.xMax - 92f, rowRect.y, 84f, rowRect.height),
                    hasPact ? (ja ? "条約締結済" : "Pact Active") : (ja ? "未締結" : "No Pact"));
            }
            GUI.color = Color.white;
        }

        private void DrawOperationLog(Rect rect, RimWorld17SwarmCampaignCommandController ctrl, bool ja)
        {
            Widgets.DrawBoxSolid(rect, BgCard);
            GUI.color = BorderSubtle;
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            WindowUi.Label(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 24f),
                ja ? "最新作戦ログ" : "Recent Operations Log");

            List<SwarmJointOperationRecord> logs = ctrl.JointOperations;
            Rect outRect = new Rect(rect.x + 8f, rect.y + 34f, rect.width - 16f, rect.height - 42f);
            float contentHeight = Math.Max(outRect.height, logs.Count * 36f + 8f);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, contentHeight);

            WindowUi.BeginScrollView(outRect, ref logScrollPos, viewRect);
            try
            {
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.UpperLeft;
                if (logs.Count == 0)
                {
                    GUI.color = AccentMuted;
                    WindowUi.Label(new Rect(6f, 6f, viewRect.width - 12f, 24f),
                        ja ? "まだ作戦履歴はありません。" : "No operations recorded yet.");
                }
                else
                {
                    for (int i = 0; i < logs.Count; i++)
                    {
                        SwarmJointOperationRecord rec = logs[i];
                        if (rec == null) continue;
                        Rect rowRect = new Rect(4f, i * 36f, viewRect.width - 8f, 32f);
                        Widgets.DrawBoxSolid(rowRect, i % 2 == 0 ? new Color(0.11f, 0.13f, 0.16f, 0.85f) : new Color(0.13f, 0.16f, 0.19f, 0.85f));
                        GUI.color = Color.white;
                        string line = string.Format("Day {0}: {1}", rec.Day, rec.GetSummary(ja));
                        WindowUi.Label(new Rect(rowRect.x + 6f, rowRect.y + 4f, rowRect.width - 12f, rowRect.height - 8f), line);
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
                GUI.color = Color.white;
            }
        }

        private void DrawCodexTab(Rect rect, RimWorld17SwarmCampaignCommandController ctrl, bool ja)
        {
            float listW = 310f;
            float gap = 12f;
            Rect listPanel = new Rect(rect.x, rect.y, listW, rect.height);
            Rect detailPanel = new Rect(listPanel.xMax + gap, rect.y, rect.width - listW - gap, rect.height);

            // 左一覧
            Widgets.DrawBoxSolid(listPanel, BgCard);
            GUI.color = BorderSubtle;
            Widgets.DrawBox(listPanel, 1);
            GUI.color = Color.white;

            Rect outList = new Rect(listPanel.x + 8f, listPanel.y + 8f, listPanel.width - 16f, listPanel.height - 16f);
            Rect viewList = new Rect(0f, 0f, outList.width - 16f, Math.Max(outList.height, codexEntries.Count * 54f));
            WindowUi.BeginScrollView(outList, ref codexListScrollPos, viewList);
            try
            {
                for (int i = 0; i < codexEntries.Count; i++)
                {
                    SwarmEcologyEntry entry = codexEntries[i];
                    bool selected = i == selectedCodexIndex;
                    bool unlocked = ctrl.ResearchObservationLevel >= entry.UnlockObservationLevel;
                    Rect itemRect = new Rect(2f, i * 54f, viewList.width - 4f, 48f);
                    Widgets.DrawBoxSolid(itemRect, selected ? BgCardSelected : new Color(0.11f, 0.14f, 0.17f, 0.9f));
                    GUI.color = selected ? AccentCyan : BorderSubtle;
                    Widgets.DrawBox(itemRect, 1);

                    if (Widgets.ButtonInvisible(itemRect))
                    {
                        selectedCodexIndex = i;
                    }

                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = Color.white;
                    WindowUi.Label(new Rect(itemRect.x + 10f, itemRect.y + 4f, itemRect.width - 20f, 22f), ja ? entry.NameJa : entry.NameEn);

                    Text.Font = GameFont.Tiny;
                    GUI.color = unlocked ? AccentGreen : AccentMuted;
                    WindowUi.Label(new Rect(itemRect.x + 10f, itemRect.y + 26f, itemRect.width - 20f, 18f),
                        unlocked
                            ? (ja ? "対策戦術 解放済" : "Countermeasures Unlocked")
                            : (ja ? string.Format("対策解放：調査進捗 {0}%", entry.UnlockObservationLevel) : string.Format("Unlocks at {0}% Obs.", entry.UnlockObservationLevel)));
                }
            }
            finally
            {
                Widgets.EndScrollView();
                GUI.color = Color.white;
            }

            // 右詳細
            Widgets.DrawBoxSolid(detailPanel, BgCard);
            GUI.color = BorderSubtle;
            Widgets.DrawBox(detailPanel, 1);
            GUI.color = Color.white;

            SwarmEcologyEntry current = codexEntries[Mathf.Clamp(selectedCodexIndex, 0, codexEntries.Count - 1)];
            bool tacticUnlocked = ctrl.ResearchObservationLevel >= current.UnlockObservationLevel;

            Rect outDetail = new Rect(detailPanel.x + 14f, detailPanel.y + 14f, detailPanel.width - 28f, detailPanel.height - 28f);
            Rect viewDetail = new Rect(0f, 0f, outDetail.width - 16f, Math.Max(outDetail.height, 420f));
            WindowUi.BeginScrollView(outDetail, ref codexDetailScrollPos, viewDetail);
            try
            {
                float y = 0f;
                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = AccentCyan;
                WindowUi.Label(new Rect(0f, y, viewDetail.width, 32f), ja ? current.NameJa : current.NameEn);
                y += 36f;

                Text.Font = GameFont.Small;
                GUI.color = AccentAmber;
                WindowUi.Label(new Rect(0f, y, viewDetail.width, 24f), (ja ? "生態区分：" : "Ecological Role: ") + (ja ? current.RoleJa : current.RoleEn));
                y += 32f;

                GUI.color = Color.white;
                WindowUi.Label(new Rect(0f, y, viewDetail.width, 130f), ja ? current.DescriptionJa : current.DescriptionEn);
                y += 140f;

                Rect tacticBox = new Rect(0f, y, viewDetail.width, 170f);
                Widgets.DrawBoxSolid(tacticBox, tacticUnlocked ? new Color(0.14f, 0.24f, 0.20f, 0.9f) : new Color(0.11f, 0.12f, 0.14f, 0.9f));
                GUI.color = tacticUnlocked ? AccentGreen : BorderSubtle;
                Widgets.DrawBox(tacticBox, 1);

                Text.Font = GameFont.Small;
                GUI.color = tacticUnlocked ? AccentGreen : AccentMuted;
                WindowUi.Label(new Rect(tacticBox.x + 12f, tacticBox.y + 10f, tacticBox.width - 24f, 24f),
                    ja ? "弱点・対策戦術" : "Weaknesses & Countermeasure Tactics");

                Text.Font = GameFont.Small;
                GUI.color = Color.white;
                string tacticBody = tacticUnlocked
                    ? (ja ? current.CountermeasureJa : current.CountermeasureEn)
                    : (ja
                        ? string.Format("生態調査進捗が {0}% に達すると、この個体の弱点・対策戦術が解放されます（現在 {1}%）。\n司令部タブの「広域センサー掃討」で調査を進めてください。", current.UnlockObservationLevel, ctrl.ResearchObservationLevel)
                        : string.Format("Reach {0}% Ecology Observation to unlock countermeasure tactics for this specimen (Current: {1}%).\nUse Wide-Area Sensor Sweep in the Command tab.", current.UnlockObservationLevel, ctrl.ResearchObservationLevel));
                WindowUi.Label(new Rect(tacticBox.x + 12f, tacticBox.y + 40f, tacticBox.width - 24f, 118f), tacticBody);
            }
            finally
            {
                Widgets.EndScrollView();
                GUI.color = Color.white;
            }
        }

        private void DrawResearchTab(Rect rect, RimWorld17SwarmCampaignCommandController ctrl, bool ja)
        {
            float leftW = 540f;
            float gap = 12f;
            Rect leftRect = new Rect(rect.x, rect.y, leftW, rect.height);
            Rect rightRect = new Rect(leftRect.xMax + gap, rect.y, rect.width - leftW - gap, rect.height);

            // 左：INH_Swarm_* 研究進捗実照合
            Widgets.DrawBoxSolid(leftRect, BgCard);
            GUI.color = BorderSubtle;
            Widgets.DrawBox(leftRect, 1);
            GUI.color = Color.white;

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            WindowUi.Label(new Rect(leftRect.x + 12f, leftRect.y + 10f, leftRect.width - 24f, 24f),
                ja ? "還元群対策研究完了状況" : "Reduction Swarm Countermeasure Research");

            List<ResearchProjectDef> swarmProjects = CollectSwarmResearchProjects();
            Rect outRect = new Rect(leftRect.x + 10f, leftRect.y + 40f, leftRect.width - 20f, leftRect.height - 50f);
            float viewH = Math.Max(outRect.height, swarmProjects.Count * 58f + 12f);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, viewH);

            WindowUi.BeginScrollView(outRect, ref researchScrollPos, viewRect);
            try
            {
                if (swarmProjects.Count == 0)
                {
                    Text.Font = GameFont.Small;
                    GUI.color = AccentMuted;
                    WindowUi.Label(new Rect(6f, 6f, viewRect.width - 12f, 60f),
                        ja ? "現在読み込まれている還元群対策研究はありません。基盤研究完了後に追加されます。"
                           : "No swarm research projects are currently loaded.");
                }
                else
                {
                    for (int i = 0; i < swarmProjects.Count; i++)
                    {
                        ResearchProjectDef proj = swarmProjects[i];
                        bool finished = proj.IsFinished;
                        float pct = finished ? 1f : Mathf.Clamp01(proj.ProgressPercent);
                        Rect rowRect = new Rect(2f, i * 58f, viewRect.width - 4f, 52f);
                        Widgets.DrawBoxSolid(rowRect, new Color(0.11f, 0.14f, 0.17f, 0.9f));
                        GUI.color = finished ? AccentGreen : BorderSubtle;
                        Widgets.DrawBox(rowRect, 1);

                        Text.Font = GameFont.Small;
                        Text.Anchor = TextAnchor.UpperLeft;
                        GUI.color = Color.white;
                        WindowUi.Label(new Rect(rowRect.x + 10f, rowRect.y + 4f, rowRect.width - 116f, 22f), proj.LabelCap);

                        Text.Font = GameFont.Tiny;
                        Text.Anchor = TextAnchor.UpperRight;
                        GUI.color = finished ? AccentGreen : AccentAmber;
                        WindowUi.Label(new Rect(rowRect.xMax - 102f, rowRect.y + 6f, 92f, 18f),
                            finished ? (ja ? "完了" : "Completed") : string.Format("{0}%", Mathf.RoundToInt(pct * 100f)));

                        Rect barRect = new Rect(rowRect.x + 10f, rowRect.y + 30f, rowRect.width - 20f, 12f);
                        Widgets.DrawBoxSolid(barRect, new Color(0.07f, 0.09f, 0.11f, 1f));
                        if (pct > 0f)
                        {
                            Widgets.DrawBoxSolid(new Rect(barRect.x + 1f, barRect.y + 1f, (barRect.width - 2f) * pct, barRect.height - 2f), finished ? AccentGreen : AccentCyan);
                        }
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
                GUI.color = Color.white;
            }

            // 右：白化膜対処ガイド
            Widgets.DrawBoxSolid(rightRect, BgCard);
            GUI.color = BorderSubtle;
            Widgets.DrawBox(rightRect, 1);
            GUI.color = Color.white;

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = AccentCyan;
            WindowUi.Label(new Rect(rightRect.x + 14f, rightRect.y + 12f, rightRect.width - 28f, 26f),
                ja ? "白化膜（Bleached Membrane）対処ガイド" : "Bleached Membrane Management Guide");

            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            string guideText = ja
                ? string.Format(
                    "現在の白化膜拡大率：{0}%\n\n" +
                    "1. 生態的性質\n" +
                    "還元群は静謐な鉱物・生体回収生態系であり、辺境の未利用資源を均質な白化膜へ緩やかに再構成します。\n\n" +
                    "2. 拡大抑制の基本手順\n" +
                    "・定期的な「広域センサー掃討」で生態調査を進め、各個体の対策戦術を解放してください。\n" +
                    "・スチールに余裕がある場合は「防衛物資の共同拠出」で脅威値と白化膜を継続的に押し戻せます。\n\n" +
                    "3. 六国共同防戦の活用\n" +
                    "・星墓・鉄樹・炉・白冠・潮環・空標の六国家と相互防衛条約を結ぶほど、共同防戦の抑止効果が大幅に高まります。",
                    ctrl.BleachedMembraneCoveragePercent)
                : string.Format(
                    "Current Bleached Membrane Coverage: {0}%\n\n" +
                    "1. Ecological Nature\n" +
                    "The Reduction Swarm is a tranquil mineral and biological reclamation ecosystem that gradually converts unused frontier matter into uniform bleached membranes.\n\n" +
                    "2. Containment Basics\n" +
                    "- Run Wide-Area Sensor Sweeps regularly to raise Ecology Observation and unlock specimen countermeasures.\n" +
                    "- Contribute Steel via Joint Defense Supply Contribution to steadily push back threat and membrane coverage.\n\n" +
                    "3. Six-Nation Joint Defense\n" +
                    "- Signing Mutual Defense Pacts with Starmound, Irontree, Forge, Whitecrown, Tidering, and Skymark greatly amplifies Joint Defense suppression.",
                    ctrl.BleachedMembraneCoveragePercent);

            WindowUi.Label(new Rect(rightRect.x + 14f, rightRect.y + 44f, rightRect.width - 28f, rightRect.height - 58f), guideText);
        }

        private static List<ResearchProjectDef> CollectSwarmResearchProjects()
        {
            List<ResearchProjectDef> result = new List<ResearchProjectDef>();
            List<ResearchProjectDef> all = DefDatabase<ResearchProjectDef>.AllDefsListForReading;
            if (all == null)
            {
                return result;
            }
            for (int i = 0; i < all.Count; i++)
            {
                ResearchProjectDef def = all[i];
                if (def != null && def.defName != null && def.defName.StartsWith("INH_Swarm_", StringComparison.Ordinal))
                {
                    result.Add(def);
                }
            }
            return result;
        }

        private static List<SwarmEcologyEntry> BuildCodexEntries()
        {
            List<SwarmEcologyEntry> list = new List<SwarmEcologyEntry>();

            list.Add(CreateEntry(
                "Glider",
                "滑走体（Glider）",
                "Glider",
                "高速偵察・先行回収ユニット",
                "High-Speed Scout & Recon Unit",
                "地表数センチを滑るように移動する軽量個体。白化膜の縁辺を巡回し、鉱物濃度の高い地点を静かに標定します。",
                "A lightweight specimen gliding centimeters above the ground, quietly surveying mineral-rich zones along membrane borders.",
                25,
                "装甲が薄く直線移動が多いため、簡易バリケードと低口径の連射火器で容易に足止めできます。",
                "Thinly armored with predictable linear paths; easily halted by simple barricades and rapid-fire light weapons."));

            list.Add(CreateEntry(
                "Ingestor",
                "摂取体（Ingestor）",
                "Ingestor",
                "表土・鉱物分解ユニット",
                "Surface Mineral Reclamation Unit",
                "岩盤や金属片を緩やかに溶解・吸収し、白化膜の基盤材へ変換する基幹回収個体です。",
                "A core reclamation specimen that gently dissolves stone and metal fragments into bleached membrane substrate.",
                25,
                "回収作業中は移動速度が大きく低下します。側面からの集中射撃で効率的に排除可能です。",
                "Movement slows significantly during reclamation; focus fire from flanking angles for rapid neutralization."));

            list.Add(CreateEntry(
                "MembraneShield",
                "膜盾体（MembraneShield）",
                "MembraneShield",
                "前衛遮蔽・被膜展開ユニット",
                "Vanguard Screening & Membrane Unit",
                "半透明の鉱物被膜を前方へ展開し、後続の摂取体や担送体を飛来物から保護します。",
                "Deploys a translucent mineral veil forward to shield trailing Ingestors and Carriers from incoming fire.",
                50,
                "正面の被膜は実弾を減衰しますが、近接打撃または範囲衝撃（EMP・爆発）で容易に展開を解除できます。",
                "Frontal veil dampens ballistic rounds, but melee strikes or area shock (EMP/explosives) disrupt deployment."));

            list.Add(CreateEntry(
                "PressureSpitter",
                "圧噴体（PressureSpitter）",
                "PressureSpitter",
                "中距離鉱液噴射ユニット",
                "Mid-Range Mineral Jet Unit",
                "体内の加圧嚢から高密度の結晶懸濁液を噴射し、障害物を遠隔から軟化させます。",
                "Projects pressurized crystalline suspension from internal sacs to soften obstacles from mid-range.",
                50,
                "噴射前の加圧動作に明確な予兆があります。遮蔽物を使った射線切りと狙撃が有効です。",
                "Exhibits a clear pressurization wind-up before firing; use cover to break line of sight and snipe."));

            list.Add(CreateEntry(
                "HardenedShell",
                "硬化殻体（HardenedShell）",
                "HardenedShell",
                "重装甲突破・安定化ユニット",
                "Heavy-Armored Stabilizer Unit",
                "多層化した珪酸塩外殻を持つ大型個体。強固な構造物の解体と前線維持を担います。",
                "A large specimen clad in layered silicate plating, tasked with dismantling heavy structures and holding lines.",
                75,
                "通常弾は弾かれやすいため、高貫通ライフルや鈍器系近接武器、あるいは熱量兵器で外殻を破砕してください。",
                "Deflects standard rounds; use high-penetration rifles, blunt melee weapons, or thermal arms to crack the shell."));

            list.Add(CreateEntry(
                "Carrier",
                "担送体（Carrier）",
                "Carrier",
                "資源輸送・小型個体運搬ユニット",
                "Resource Transport & Micro-Unit Carrier",
                "回収した鉱物塊と休眠状態の滑走体を背部の結晶槽に収め、大還元床へ運搬します。",
                "Transports reclaimed mineral clusters and dormant Gliders in dorsal crystal chambers back to the Great Reduction Bed.",
                75,
                "撃破時に回収資源を回収できる場合があります。進行経路の要所で迎撃すると白化膜拡大を大きく遅らせられます。",
                "May drop reclaimed minerals when neutralized. Intercepting along transit routes significantly slows membrane growth."));

            list.Add(CreateEntry(
                "NodeCommander",
                "節指揮体（NodeCommander）",
                "NodeCommander",
                "共鳴統制・群行動調整ユニット",
                "Resonance Coordination Unit",
                "低周波の鉱物共鳴波を発し、周囲の還元群個体の回収効率と隊列を統制する中枢個体です。",
                "Emits low-frequency mineral resonance waves that coordinate reclamation efficiency and formation of nearby units.",
                100,
                "最優先撃破目標です。節指揮体を無力化すると周囲の個体は一時的に統制を失い、防衛戦が大幅に有利になります。",
                "Top priority target. Neutralizing it disrupts nearby swarm coordination, giving defenders a decisive advantage."));

            list.Add(CreateEntry(
                "GreatReductionBed",
                "大還元床（GreatReductionBed）",
                "GreatReductionBed",
                "広域回収中枢・白化膜発生源",
                "Regional Reclamation Core & Membrane Origin",
                "第4段階で活性化する巨大な結晶生態構造体。辺境の白化膜を維持し、各種還元群個体を静かに生成し続けます。",
                "A vast crystalline ecological structure activating in Stage 4, sustaining frontier bleached membranes and generating swarm units.",
                100,
                "単独拠点での制圧は困難です。六国家との相互防衛条約を結び、「六国共同防戦作戦」を連続発動して脅威値を段階的に引き下げてください。",
                "Difficult for a single colony to contain alone. Form Mutual Defense Pacts with the Six Nations and chain Joint Defense operations to drive threat down."));

            return list;
        }

        private static SwarmEcologyEntry CreateEntry(
            string code,
            string nameJa,
            string nameEn,
            string roleJa,
            string roleEn,
            string descJa,
            string descEn,
            int unlockLevel,
            string counterJa,
            string counterEn)
        {
            SwarmEcologyEntry entry = new SwarmEcologyEntry();
            entry.Code = code;
            entry.NameJa = nameJa;
            entry.NameEn = nameEn;
            entry.RoleJa = roleJa;
            entry.RoleEn = roleEn;
            entry.DescriptionJa = descJa;
            entry.DescriptionEn = descEn;
            entry.UnlockObservationLevel = unlockLevel;
            entry.CountermeasureJa = counterJa;
            entry.CountermeasureEn = counterEn;
            return entry;
        }
    }
}