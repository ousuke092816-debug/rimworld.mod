// Path: C:\Inheritance\Source\World\RimWorld17IntrigueAndBetrayalController.cs
// Target: RimWorld 1.7 (Steam 1.7.5037 rev1386 / WaylithCLR)
// Language: Strict C# 5 (/langversion:5 /warnaserror+), 0-DLC safe, Core/World compliant

using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public enum IntrigueActKind
    {
        UnauthorizedReinforcementWithdrawal = 0,
        SecretPactWithHostile = 1,
        ExportDiversion = 2,
        MilitaryAbuseOfPassage = 3,
        BorderCitySubversion = 4
    }

    public enum IntrigueSignKind
    {
        SuspiciousTrade = 0,
        MissingEnvoy = 1,
        GarrisonMovement = 2
    }

    public enum IntrigueCaseStatus
    {
        Suspected = 0,
        Investigated = 1,
        Resolved = 2
    }

    public enum IntrigueResolutionChoice
    {
        FormalProtestAndRenegotiate = 0,
        PublicDenunciationAndSanctions = 1,
        QuietToleranceForBackroomCompensation = 2
    }

    public sealed class ActiveIntrigueCaseRecord : IExposable
    {
        public string caseId;
        public string targetNationId;
        public string targetCultureKey;
        public string targetNationLabelJa;
        public string targetNationLabelEn;
        public IntrigueActKind actKind;
        public IntrigueSignKind signKind;
        public IntrigueCaseStatus status;
        public bool isActualBetrayal;
        public int createdDay;
        public int investigatedDay;
        public int resolvedDay;
        public bool usedSpecializedNetwork;
        public string signReportJa;
        public string signReportEn;
        public string investigationReportJa;
        public string investigationReportEn;
        public string resolutionSummaryJa;
        public string resolutionSummaryEn;

        public ActiveIntrigueCaseRecord()
        {
            caseId = string.Empty;
            targetNationId = string.Empty;
            targetCultureKey = string.Empty;
            targetNationLabelJa = string.Empty;
            targetNationLabelEn = string.Empty;
            actKind = IntrigueActKind.UnauthorizedReinforcementWithdrawal;
            signKind = IntrigueSignKind.SuspiciousTrade;
            status = IntrigueCaseStatus.Suspected;
            isActualBetrayal = false;
            createdDay = 0;
            investigatedDay = -1;
            resolvedDay = -1;
            usedSpecializedNetwork = false;
            signReportJa = string.Empty;
            signReportEn = string.Empty;
            investigationReportJa = string.Empty;
            investigationReportEn = string.Empty;
            resolutionSummaryJa = string.Empty;
            resolutionSummaryEn = string.Empty;
        }

        public string GetNationLabel(bool ja)
        {
            if (ja)
            {
                return !string.IsNullOrEmpty(targetNationLabelJa) ? targetNationLabelJa : targetNationId;
            }
            return !string.IsNullOrEmpty(targetNationLabelEn) ? targetNationLabelEn : targetNationId;
        }

        public string GetSignReport(bool ja)
        {
            return ja
                ? (signReportJa != null ? signReportJa : string.Empty)
                : (signReportEn != null ? signReportEn : string.Empty);
        }

        public string GetInvestigationReport(bool ja)
        {
            return ja
                ? (investigationReportJa != null ? investigationReportJa : string.Empty)
                : (investigationReportEn != null ? investigationReportEn : string.Empty);
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref caseId, "INH_Intrigue_Case_caseId", string.Empty, false);
            Scribe_Values.Look<string>(ref targetNationId, "INH_Intrigue_Case_targetNationId", string.Empty, false);
            Scribe_Values.Look<string>(ref targetCultureKey, "INH_Intrigue_Case_targetCultureKey", string.Empty, false);
            Scribe_Values.Look<string>(ref targetNationLabelJa, "INH_Intrigue_Case_targetNationLabelJa", string.Empty, false);
            Scribe_Values.Look<string>(ref targetNationLabelEn, "INH_Intrigue_Case_targetNationLabelEn", string.Empty, false);
            Scribe_Values.Look<IntrigueActKind>(ref actKind, "INH_Intrigue_Case_actKind", IntrigueActKind.UnauthorizedReinforcementWithdrawal, false);
            Scribe_Values.Look<IntrigueSignKind>(ref signKind, "INH_Intrigue_Case_signKind", IntrigueSignKind.SuspiciousTrade, false);
            Scribe_Values.Look<IntrigueCaseStatus>(ref status, "INH_Intrigue_Case_status", IntrigueCaseStatus.Suspected, false);
            Scribe_Values.Look<bool>(ref isActualBetrayal, "INH_Intrigue_Case_isActualBetrayal", false, false);
            Scribe_Values.Look<int>(ref createdDay, "INH_Intrigue_Case_createdDay", 0, false);
            Scribe_Values.Look<int>(ref investigatedDay, "INH_Intrigue_Case_investigatedDay", -1, false);
            Scribe_Values.Look<int>(ref resolvedDay, "INH_Intrigue_Case_resolvedDay", -1, false);
            Scribe_Values.Look<bool>(ref usedSpecializedNetwork, "INH_Intrigue_Case_usedSpecializedNetwork", false, false);
            Scribe_Values.Look<string>(ref signReportJa, "INH_Intrigue_Case_signReportJa", string.Empty, false);
            Scribe_Values.Look<string>(ref signReportEn, "INH_Intrigue_Case_signReportEn", string.Empty, false);
            Scribe_Values.Look<string>(ref investigationReportJa, "INH_Intrigue_Case_investigationReportJa", string.Empty, false);
            Scribe_Values.Look<string>(ref investigationReportEn, "INH_Intrigue_Case_investigationReportEn", string.Empty, false);
            Scribe_Values.Look<string>(ref resolutionSummaryJa, "INH_Intrigue_Case_resolutionSummaryJa", string.Empty, false);
            Scribe_Values.Look<string>(ref resolutionSummaryEn, "INH_Intrigue_Case_resolutionSummaryEn", string.Empty, false);
        }
    }

    public sealed class RimWorld17IntrigueAndBetrayalController : WorldComponent
    {
        private sealed class NationDescriptor
        {
            public readonly string NationId;
            public readonly string CultureKey;
            public readonly string LabelJa;
            public readonly string LabelEn;

            public NationDescriptor(string nationId, string cultureKey, string labelJa, string labelEn)
            {
                NationId = nationId;
                CultureKey = cultureKey;
                LabelJa = labelJa;
                LabelEn = labelEn;
            }
        }

        private const int MaxActiveCases = 3;
        private const int AutoEventActiveLimit = 2;
        private const int AutoEventIntervalDays = 10;
        private const int MaxResolvedHistoryEntries = 20;
        private const int TickCheckInterval = 2500;
        private const float FalseFlagProbability = 0.35f;

        public const int EnvoyInvestigationGoodwillDelta = -2;
        public const int SpecializedNetworkSilverCost = 80;
        public const int FalseFlagApologyGoodwillGain = 0;

        public const int ProtestTargetGoodwillDelta = -8;
        public const int ProtestThirdPartyGoodwillGain = 3;
        public const int ProtestSteelCompensation = 45;

        public const int SanctionTargetGoodwillDelta = -18;
        public const int SanctionThirdPartyGoodwillGain = 6;
        public const int SanctionSilverCompensation = 180;

        public const int ToleranceTargetGoodwillGain = 0;
        public const int ToleranceSilverCompensation = 240;

        private static readonly NationDescriptor[] NationCatalog = new NationDescriptor[]
        {
            new NationDescriptor("starmound", "starmound", "星墓（碑原評議会）", "Starmound (Stelefield Council)"),
            new NationDescriptor("irontree", "irontree", "鉄樹（根海共同体）", "Irontree (Rootsea Commonwealth)"),
            new NationDescriptor("forge", "forge", "炉（炉路氏族連盟）", "Forge (Forgeroad Clan League)"),
            new NationDescriptor("whitecrown", "whitecrown", "白冠（白冠諸侯盟約）", "Whitecrown (Whitecrown Compact)"),
            new NationDescriptor("tidering", "tidering", "潮環（潮衡水務連邦）", "Tidering (Tidebalance Hydro-Federation)"),
            new NationDescriptor("skymark", "skymark", "空標（遠標観測同盟）", "Skymark (Farbeacon Observatory League)")
        };

        private List<ActiveIntrigueCaseRecord> activeCases;
        private List<string> resolvedHistory;
        private int totalInvestigatedCount;
        private int falseFlagsClearedCount;
        private int betrayalsExposedCount;
        private int hushCoverUpCount;
        private int lastAutoEventDay;
        private int nextCaseSerial;

        public static RimWorld17IntrigueAndBetrayalController Current
        {
            get
            {
                if (Find.World == null)
                {
                    return null;
                }
                return Find.World.GetComponent<RimWorld17IntrigueAndBetrayalController>();
            }
        }

        public RimWorld17IntrigueAndBetrayalController(RimWorld.Planet.World world)
            : base(world)
        {
            activeCases = new List<ActiveIntrigueCaseRecord>();
            resolvedHistory = new List<string>();
            totalInvestigatedCount = 0;
            falseFlagsClearedCount = 0;
            betrayalsExposedCount = 0;
            hushCoverUpCount = 0;
            lastAutoEventDay = 0;
            nextCaseSerial = 1;
        }

        public List<ActiveIntrigueCaseRecord> ActiveCases
        {
            get
            {
                EnsureCollections();
                return activeCases;
            }
        }

        public List<string> ResolvedHistory
        {
            get
            {
                EnsureCollections();
                return resolvedHistory;
            }
        }

        public int TotalInvestigatedCount
        {
            get { return totalInvestigatedCount; }
        }

        public int FalseFlagsClearedCount
        {
            get { return falseFlagsClearedCount; }
        }

        public int BetrayalsExposedCount
        {
            get { return betrayalsExposedCount; }
        }

        public int HushCoverUpCount
        {
            get { return hushCoverUpCount; }
        }

        public int LastAutoEventDay
        {
            get { return lastAutoEventDay; }
        }

        public int NextAutoEventDay
        {
            get { return (int)Math.Min(Int32.MaxValue, (long)lastAutoEventDay + AutoEventIntervalDays); }
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            EnsureCollections();
            if (!fromLoad)
            {
                RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
                lastAutoEventDay = host != null && host.IsEnabled && host.Campaign != null ? host.Campaign.CurrentDay : 0;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look<ActiveIntrigueCaseRecord>(ref activeCases, "INH_Intrigue_activeCases", LookMode.Deep);
            Scribe_Collections.Look<string>(ref resolvedHistory, "INH_Intrigue_resolvedHistory", LookMode.Value);
            Scribe_Values.Look<int>(ref totalInvestigatedCount, "INH_Intrigue_totalInvestigatedCount", 0, false);
            Scribe_Values.Look<int>(ref falseFlagsClearedCount, "INH_Intrigue_falseFlagsClearedCount", 0, false);
            Scribe_Values.Look<int>(ref betrayalsExposedCount, "INH_Intrigue_betrayalsExposedCount", 0, false);
            Scribe_Values.Look<int>(ref hushCoverUpCount, "INH_Intrigue_hushCoverUpCount", 0, false);
            Scribe_Values.Look<int>(ref lastAutoEventDay, "INH_Intrigue_lastAutoEventDay", 0, false);
            Scribe_Values.Look<int>(ref nextCaseSerial, "INH_Intrigue_nextCaseSerial", 1, false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureCollections();
                for (int i = activeCases.Count - 1; i >= 0; i--)
                {
                    if (activeCases[i] == null)
                    {
                        activeCases.RemoveAt(i);
                    }
                    else if (activeCases[i].createdDay > lastAutoEventDay)
                    {
                        lastAutoEventDay = activeCases[i].createdDay;
                    }
                }
                if (nextCaseSerial < 1)
                {
                    nextCaseSerial = 1;
                }
            }
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            if (Find.TickManager == null)
            {
                return;
            }
            if (Find.TickManager.TicksGame % TickCheckInterval != 0)
            {
                return;
            }

            TriggerNewSuspicionCase(false);
        }

        public static void OpenWindow()
        {
            if (Find.WindowStack == null)
            {
                return;
            }
            Find.WindowStack.Add(new RimWorld17IntrigueWindow());
        }

        public int GetCurrentCampaignDay()
        {
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host != null && host.IsEnabled && host.Campaign != null)
            {
                return host.Campaign.CurrentDay;
            }
            return GenDate.DaysPassed;
        }

        public int GetNationGoodwill(string cultureKey)
        {
            RimWorld17TechExchangeController techCtrl = RimWorld17TechExchangeController.Current;
            if (techCtrl == null || string.IsNullOrEmpty(cultureKey))
            {
                return 0;
            }
            return techCtrl.GetCultureGoodwill(cultureKey);
        }

        public int GetActiveTreatyCount(string cultureKey)
        {
            RimWorld17SixNationTreatyController treatyCtrl = RimWorld17SixNationTreatyController.Current;
            if (treatyCtrl == null || string.IsNullOrEmpty(cultureKey))
            {
                return 0;
            }

            int count = 0;
            Array values = Enum.GetValues(typeof(SixNationTreatyKind));
            for (int i = 0; i < values.Length; i++)
            {
                SixNationTreatyKind kind = (SixNationTreatyKind)values.GetValue(i);
                if (treatyCtrl.HasTreaty(cultureKey, kind))
                {
                    count++;
                }
            }
            return count;
        }

        public ActiveIntrigueCaseRecord FindActiveCase(string caseId)
        {
            EnsureCollections();
            if (string.IsNullOrEmpty(caseId))
            {
                return null;
            }
            for (int i = 0; i < activeCases.Count; i++)
            {
                ActiveIntrigueCaseRecord item = activeCases[i];
                if (item != null && string.Equals(item.caseId, caseId, StringComparison.Ordinal))
                {
                    return item;
                }
            }
            return null;
        }

        public string TriggerNewSuspicionCase(bool manualTrigger)
        {
            if (manualTrigger && !Verse.Prefs.DevMode) return String.Empty;
            EnsureCollections();
            bool ja = IsJapanese();

            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (Current != this || Scribe.mode != LoadSaveMode.Inactive ||
                host == null || !host.IsEnabled || host.Campaign == null)
                return ja ? "キャンペーンが未開始です。" : "Campaign is not active.";
            int currentDay = host.Campaign.CurrentDay;
            if (currentDay < 0 || (long)currentDay - Math.Max(0, lastAutoEventDay) < AutoEventIntervalDays)
                return ja ? "前回の偵察または開始から10日必要です。" : "Wait 10 days from the start or the last sign.";
            if (activeCases.Count >= (manualTrigger ? MaxActiveCases : AutoEventActiveLimit))
            {
                return ja ? "進行中の調査を完了してください。" : "Resolve a pending case first.";
            }

            if (nextCaseSerial < 1 || nextCaseSerial == Int32.MaxValue)
                return ja ? "案件番号を発行できません。" : "Case numbers unavailable.";
            NationDescriptor nation = PickTargetNation();
            if (nation == null) return ja ? "対象国なし" : "No eligible nation";
            IntrigueActKind actKind = (IntrigueActKind)Rand.Range(0, 5);
            IntrigueSignKind signKind = (IntrigueSignKind)Rand.Range(0, 3);
            bool actualBetrayal = Rand.Value >= FalseFlagProbability;
            ActiveIntrigueCaseRecord record = new ActiveIntrigueCaseRecord();
            PaymentBook707 book = PaymentBook707.Current;
            if (book == null) return ja ? "台帳なし" : "Ledger unavailable";
            do
            {
                if (nextCaseSerial < 1 || nextCaseSerial == int.MaxValue) return ja ? "採番停止" : "No case IDs";
                record.caseId = string.Format(System.Globalization.CultureInfo.InvariantCulture, "INT-{0:000}", nextCaseSerial++);
            }
            while (FindActiveCase(record.caseId) != null || book.Get("B12-" + record.caseId) != null);
            record.targetNationId = nation.NationId;
            record.targetCultureKey = nation.CultureKey;
            record.targetNationLabelJa = nation.LabelJa;
            record.targetNationLabelEn = nation.LabelEn;
            record.actKind = actKind;
            record.signKind = signKind;
            record.status = IntrigueCaseStatus.Suspected;
            record.isActualBetrayal = actualBetrayal;
            record.createdDay = currentDay;
            record.signReportJa = BuildSignReport(true, nation.LabelJa, actKind, signKind);
            record.signReportEn = BuildSignReport(false, nation.LabelEn, actKind, signKind);
            record.investigationReportJa = BuildInvestigationReport(true, nation.LabelJa, actKind, actualBetrayal);
            record.investigationReportEn = BuildInvestigationReport(false, nation.LabelEn, actKind, actualBetrayal);

            activeCases.Add(record);
            lastAutoEventDay = currentDay;

            string letterTitle = ja
                ? string.Format("国境の不審兆候：{0}", nation.LabelJa)
                : string.Format("Suspicious Border Sign: {0}", nation.LabelEn);

            string letterBody = ja
                ? string.Format(
                    "案件番号：{0}\n対象国：{1}\n疑われる手口：{2}\n兆候種別：{3}\n\n{4}\n\n現時点では疑惑段階であり、自動的に開戦することはありません。秘密工作・裏切り調査局から調査を依頼し、事実か誤情報かを確認してください。",
                    record.caseId,
                    nation.LabelJa,
                    GetActLabel(actKind, true),
                    GetSignLabel(signKind, true),
                    record.signReportJa)
                : string.Format(
                    "Case ID: {0}\nTarget Nation: {1}\nSuspected Act: {2}\nSign Category: {3}\n\n{4}\n\nThis is currently an unverified suspicion and will not trigger war automatically. Commission an investigation in the Intrigue & Betrayal Bureau to confirm whether this is real or misinformation.",
                    record.caseId,
                    nation.LabelEn,
                    GetActLabel(actKind, false),
                    GetSignLabel(signKind, false),
                    record.signReportEn);

            SendLetterSafe(letterTitle, letterBody, LetterDefOf.NeutralEvent);

            if (manualTrigger)
            {
                return ja
                    ? string.Format("新たな兆候を受信しました（{0}：{1}）。", record.caseId, nation.LabelJa)
                    : string.Format("Received a new border sign ({0}: {1}).", record.caseId, nation.LabelEn);
            }

            return record.caseId;
        }

        public string InvestigateCaseByEnvoy(string caseId)
        {
            return ExecuteInvestigation(caseId, false);
        }

        public string InvestigateCaseByNetwork(string caseId)
        {
            return ExecuteInvestigation(caseId, true);
        }

        private string ExecuteInvestigation(string caseId, bool useSpecializedNetwork)
        {
            bool ja = IsJapanese();
            ActiveIntrigueCaseRecord record = FindActiveCase(caseId);
            if (record == null)
            {
                return ja ? "対象の疑惑ケースが見つかりません。" : "Target intrigue case was not found.";
            }
            if (record.status != IntrigueCaseStatus.Suspected)
            {
                return ja ? "このケースはすでに調査済みです。" : "This case has already been investigated.";
            }

            if (useSpecializedNetwork)
            {
                HomePayment payment = HomePayment.Current;
                int silverAvailable = payment.Count(ThingDefOf.Silver);
                if (silverAvailable < SpecializedNetworkSilverCost)
                {
                    return ja
                        ? string.Format("専門調査網にはシルバー {0} が必要です（現在：{1}）。", SpecializedNetworkSilverCost, silverAvailable)
                        : string.Format("Specialized investigation network requires {0} silver (available: {1}).", SpecializedNetworkSilverCost, silverAvailable);
                }
                if (!RimWorld17LiveCampaignController.CanIssue(1) || !payment.Pay(ThingDefOf.Silver, SpecializedNetworkSilverCost))
                {
                    return ja
                        ? "本拠地マップからシルバーを消費できませんでした。"
                        : "Could not consume silver from the player home map.";
                }
            }
            else
            {
                ApplyNationRelationChange(record.targetNationId, EnvoyInvestigationGoodwillDelta);
            }

            record.status = IntrigueCaseStatus.Investigated;
            record.investigatedDay = GetCurrentCampaignDay();
            record.usedSpecializedNetwork = useSpecializedNetwork;
            totalInvestigatedCount++;

            string nationLabel = record.GetNationLabel(ja);
            string actLabel = GetActLabel(record.actKind, ja);
            string report = record.GetInvestigationReport(ja);

            if (record.isActualBetrayal)
            {
                string title = ja
                    ? string.Format("調査完了（事実確定）：{0}", nationLabel)
                    : string.Format("Investigation Confirmed Betrayal: {0}", nationLabel);
                string body = ja
                    ? string.Format(
                        "案件 {0}（{1}／{2}）の調査が完了しました。\n判定：裏切り工作は事実と確定。\n\n{3}\n\n調査局ウィンドウから「抗議と再交渉」「公開糾弾と制裁」「水面下の黙認と裏補償」のいずれかを選択してください。",
                        record.caseId,
                        nationLabel,
                        actLabel,
                        report)
                    : string.Format(
                        "Investigation of {0} ({1} / {2}) is complete.\nVerdict: Betrayal confirmed.\n\n{3}\n\nChoose between Formal Protest, Public Denunciation & Sanctions, or Quiet Tolerance for Backroom Compensation in the bureau window.",
                        record.caseId,
                        nationLabel,
                        actLabel,
                        report);
                SendLetterSafe(title, body, LetterDefOf.NegativeEvent);

                return ja
                    ? string.Format("{0} の調査が完了：裏切りは事実と確定しました。", record.caseId)
                    : string.Format("Investigation of {0} complete: betrayal confirmed.", record.caseId);
            }
            else
            {
                string title = ja
                    ? string.Format("調査完了（誤情報判明）：{0}", nationLabel)
                    : string.Format("Investigation Found Misinformation: {0}", nationLabel);
                string body = ja
                    ? string.Format(
                        "案件 {0}（{1}／{2}）の調査が完了しました。\n判定：誤情報（冤罪）。\n\n{3}\n\n調査局ウィンドウから誤報を訂正して謝罪すると、相手国との信頼を回復（友好 +{4}）できます。",
                        record.caseId,
                        nationLabel,
                        actLabel,
                        report,
                        FalseFlagApologyGoodwillGain)
                    : string.Format(
                        "Investigation of {0} ({1} / {2}) is complete.\nVerdict: Misinformation (false alarm).\n\n{3}\n\nRetract the report and apologize in the bureau window to restore trust (+{4} goodwill).",
                        record.caseId,
                        nationLabel,
                        actLabel,
                        report,
                        FalseFlagApologyGoodwillGain);
                SendLetterSafe(title, body, LetterDefOf.PositiveEvent);

                return ja
                    ? string.Format("{0} の調査が完了：誤情報（冤罪）と判明しました。訂正可能です。", record.caseId)
                    : string.Format("Investigation of {0} complete: identified as misinformation. Ready to retract.", record.caseId);
            }
        }

        public string ResolveFalseFlagCorrection(string caseId)
        {
            bool ja = IsJapanese();
            ActiveIntrigueCaseRecord record = FindActiveCase(caseId);
            if (record == null)
            {
                return ja ? "対象の疑惑ケースが見つかりません。" : "Target intrigue case was not found.";
            }
            if (record.status != IntrigueCaseStatus.Investigated || record.isActualBetrayal)
            {
                return ja ? "誤情報として訂正できる状態ではありません。" : "This case cannot be resolved as misinformation.";
            }

            ApplyNationRelationChange(record.targetNationId, FalseFlagApologyGoodwillGain);
            falseFlagsClearedCount++;

            int currentDay = GetCurrentCampaignDay();
            record.status = IntrigueCaseStatus.Resolved;
            record.resolvedDay = currentDay;
            record.resolutionSummaryJa = string.Format("Day {0} [{1}] {2}：{3}は誤情報と確認し訂正・謝罪（友好+{4}）",
                currentDay, record.caseId, record.targetNationLabelJa, GetActLabel(record.actKind, true), FalseFlagApologyGoodwillGain);
            record.resolutionSummaryEn = string.Format("Day {0} [{1}] {2}: Retracted false {3} report (+{4} goodwill)",
                currentDay, record.caseId, record.targetNationLabelEn, GetActLabel(record.actKind, false), FalseFlagApologyGoodwillGain);

            FinalizeAndArchiveCase(record, ja);

            string title = ja
                ? string.Format("誤報訂正完了：{0}", record.targetNationLabelJa)
                : string.Format("Misinformation Retracted: {0}", record.targetNationLabelEn);
            string body = ja
                ? string.Format("{0} に対する「{1}」の疑惑について誤情報であったことを正式に訂正・謝罪しました。\n相手国との信頼が回復しました（友好 +{2}）。",
                    record.targetNationLabelJa, GetActLabel(record.actKind, true), FalseFlagApologyGoodwillGain)
                : string.Format("Officially retracted the false '{1}' suspicion against {0} and issued an apology.\nBilateral trust improved (+{2} goodwill).",
                    record.targetNationLabelEn, GetActLabel(record.actKind, false), FalseFlagApologyGoodwillGain);
            SendLetterSafe(title, body, LetterDefOf.PositiveEvent);

            return ja
                ? string.Format("{0} の誤報を訂正し、{1} との友好が +{2} 回復しました。", record.caseId, record.targetNationLabelJa, FalseFlagApologyGoodwillGain)
                : string.Format("Retracted {0}; goodwill with {1} improved by +{2}.", record.caseId, record.targetNationLabelEn, FalseFlagApologyGoodwillGain);
        }

        public string ResolveConfirmedBetrayal(string caseId, IntrigueResolutionChoice choice)
        {
            bool ja = IsJapanese();
            ActiveIntrigueCaseRecord record = FindActiveCase(caseId);
            if (record == null)
            {
                return ja ? "対象の疑惑ケースが見つかりません。" : "Target intrigue case was not found.";
            }
            if (record.status != IntrigueCaseStatus.Investigated || !record.isActualBetrayal)
            {
                return ja ? "裏切り確定ケースとして決議できる状態ではありません。" : "This case is not ready for confirmed betrayal resolution.";
            }

            bool protest = choice == IntrigueResolutionChoice.FormalProtestAndRenegotiate;
            bool sanction = choice == IntrigueResolutionChoice.PublicDenunciationAndSanctions;
            if (!protest && !sanction && choice != IntrigueResolutionChoice.QuietToleranceForBackroomCompensation)
                return ja ? "選択不明" : "Invalid choice";
            PaymentBook707 book = PaymentBook707.Current;
            string player = PaymentBook707.Player();
            int matches = 0;
            foreach (ActiveIntrigueCaseRecord other in activeCases)
                if (other != null && other.caseId == caseId) matches++;
            if (Current != this || book == null || player == null || String.IsNullOrEmpty(caseId) || matches != 1 ||
                record.targetNationId == player || record.targetNationId != record.targetCultureKey ||
                !Array.Exists(NationCatalog, delegate(NationDescriptor n) { return n.NationId == record.targetNationId; }))
                return ja ? "案件を照合してください。" : "Check the case identity.";
            int amount = protest ? ProtestSteelCompensation : sanction ? SanctionSilverCompensation : ToleranceSilverCompensation;
            string terms = player + "/" + record.targetNationId + "/" + record.createdDay + "/" + (int)record.actKind + "/" + (int)choice;
            int before11; int loss11 = protest ? ProtestTargetGoodwillDelta : sanction ? SanctionTargetGoodwillDelta : 0; if (loss11 < 0 && (!RimWorld17TechExchangeController.TryGetCultureGoodwill(record.targetNationId, out before11) || before11 + loss11 < -100)) return "関係悪化を適用できません。";
            Receipt707 plan = new Receipt707("B12-" + caseId, terms, null, 0);
            plan.Add(protest ? "Steel" : "Silver", amount, true, null);
            Receipt707 row = book.Open(plan);
            if (row == null) return ja ? "選択は固定済みです。" : "Choice already locked.";
            if (row.History || !row.Run(FindPlayerHomeMapSafe(), null)) return row.Status(ja);
            int delta = protest ? ProtestTargetGoodwillDelta : sanction ? SanctionTargetGoodwillDelta : ToleranceTargetGoodwillGain;
            int third = protest ? ProtestThirdPartyGoodwillGain : sanction ? SanctionThirdPartyGoodwillGain : 0;
            if (!row.Relation(record.targetNationId, delta)) return row.Status(ja);
            foreach (NationDescriptor n in NationCatalog)
                if (n.NationId != record.targetNationId && !row.Relation(n.NationId, third)) return row.Status(ja);

            int currentDay = GetCurrentCampaignDay();
            string title;
            string body;
            LetterDef letterDef;

            if (choice == IntrigueResolutionChoice.FormalProtestAndRenegotiate)
            {

                record.resolutionSummaryJa = string.Format("Day {0} [{1}] {2}（{3}）：正式抗議と再交渉（対象{4}／第三国+{5}／賠償スチール{6}）",
                    currentDay, record.caseId, record.targetNationLabelJa, GetActLabel(record.actKind, true),
                    ProtestTargetGoodwillDelta, ProtestThirdPartyGoodwillGain, ProtestSteelCompensation);
                record.resolutionSummaryEn = string.Format("Day {0} [{1}] {2} ({3}): Formal protest & renegotiation (Target {4} / 3rd parties +{5} / Steel {6})",
                    currentDay, record.caseId, record.targetNationLabelEn, GetActLabel(record.actKind, false),
                    ProtestTargetGoodwillDelta, ProtestThirdPartyGoodwillGain, ProtestSteelCompensation);

                title = ja
                    ? string.Format("外交決議（抗議と再交渉）：{0}", record.targetNationLabelJa)
                    : string.Format("Diplomatic Resolution (Protest): {0}", record.targetNationLabelEn);
                body = ja
                    ? string.Format("{0} の「{1}」に対し正式抗議と再交渉を実施しました。\n対象国友好：{2}／第三国友好：+{3}／賠償スチール：{4}{5}",
                        record.targetNationLabelJa, GetActLabel(record.actKind, true),
                        ProtestTargetGoodwillDelta, ProtestThirdPartyGoodwillGain, ProtestSteelCompensation,
                        "（本拠地に搬入）")
                    : string.Format("Issued a formal protest and renegotiated with {0} over '{1}'.\nTarget goodwill: {2} / Third parties: +{3} / Compensation steel: {4}{5}",
                        record.targetNationLabelEn, GetActLabel(record.actKind, false),
                        ProtestTargetGoodwillDelta, ProtestThirdPartyGoodwillGain, ProtestSteelCompensation,
                        " (delivered to home map)");
                letterDef = LetterDefOf.NeutralEvent;
            }
            else if (choice == IntrigueResolutionChoice.PublicDenunciationAndSanctions)
            {

                record.resolutionSummaryJa = string.Format("Day {0} [{1}] {2}（{3}）：公開糾弾と厳格制裁（対象{4}／全第三国+{5}／賠償シルバー{6}）",
                    currentDay, record.caseId, record.targetNationLabelJa, GetActLabel(record.actKind, true),
                    SanctionTargetGoodwillDelta, SanctionThirdPartyGoodwillGain, SanctionSilverCompensation);
                record.resolutionSummaryEn = string.Format("Day {0} [{1}] {2} ({3}): Public denunciation & sanctions (Target {4} / All 3rd parties +{5} / Silver {6})",
                    currentDay, record.caseId, record.targetNationLabelEn, GetActLabel(record.actKind, false),
                    SanctionTargetGoodwillDelta, SanctionThirdPartyGoodwillGain, SanctionSilverCompensation);

                title = ja
                    ? string.Format("外交決議（公開糾弾と制裁）：{0}", record.targetNationLabelJa)
                    : string.Format("Diplomatic Resolution (Sanctions): {0}", record.targetNationLabelEn);
                body = ja
                    ? string.Format("{0} の「{1}」を公開糾弾し厳格制裁を科しました。\n対象国友好：{2}／全第三国友好：+{3}／賠償シルバー：{4}{5}",
                        record.targetNationLabelJa, GetActLabel(record.actKind, true),
                        SanctionTargetGoodwillDelta, SanctionThirdPartyGoodwillGain, SanctionSilverCompensation,
                        "（本拠地に搬入）")
                    : string.Format("Publicly denounced {0} and imposed strict sanctions over '{1}'.\nTarget goodwill: {2} / All third parties: +{3} / Compensation silver: {4}{5}",
                        record.targetNationLabelEn, GetActLabel(record.actKind, false),
                        SanctionTargetGoodwillDelta, SanctionThirdPartyGoodwillGain, SanctionSilverCompensation,
                        " (delivered to home map)");
                letterDef = LetterDefOf.NegativeEvent;
            }
            else
            {

                record.resolutionSummaryJa = string.Format("Day {0} [{1}] {2}（{3}）：黙認・裏補償受領（対象+{4}／シルバー{5}／[自国信用ログ記録 #{6}]）",
                    currentDay, record.caseId, record.targetNationLabelJa, GetActLabel(record.actKind, true),
                    ToleranceTargetGoodwillGain, ToleranceSilverCompensation, (hushCoverUpCount + 1));
                record.resolutionSummaryEn = string.Format("Day {0} [{1}] {2} ({3}): Quiet tolerance & backroom payment (Target +{4} / Silver {5} / [Credibility Log #{6}])",
                    currentDay, record.caseId, record.targetNationLabelEn, GetActLabel(record.actKind, false),
                    ToleranceTargetGoodwillGain, ToleranceSilverCompensation, (hushCoverUpCount + 1));

                title = ja
                    ? string.Format("水面下の決着（裏補償受領）：{0}", record.targetNationLabelJa)
                    : string.Format("Backroom Settlement: {0}", record.targetNationLabelEn);
                body = ja
                    ? string.Format("{0} の「{1}」を水面下で黙認し、裏補償を受領しました。\n対象国友好：+{2}／裏補償シルバー：{3}{4}\n注意：この取引は自国信用ログ（累計 {5} 件）に記録されました。",
                        record.targetNationLabelJa, GetActLabel(record.actKind, true),
                        ToleranceTargetGoodwillGain, ToleranceSilverCompensation,
                        "（本拠地に搬入）",
                        (hushCoverUpCount + 1))
                    : string.Format("Quietly overlooked '{1}' by {0} in exchange for backroom compensation.\nTarget goodwill: +{2} / Silver received: {3}{4}\nNote: Recorded in your national credibility log (total: {5}).",
                        record.targetNationLabelEn, GetActLabel(record.actKind, false),
                        ToleranceTargetGoodwillGain, ToleranceSilverCompensation,
                        " (delivered to home map)",
                        (hushCoverUpCount + 1));
                letterDef = LetterDefOf.NeutralEvent;
            }

            if (protest || sanction) betrayalsExposedCount++;
            else hushCoverUpCount++;
            record.status = IntrigueCaseStatus.Resolved;
            record.resolvedDay = currentDay;
            FinalizeAndArchiveCase(record, ja);
            row.History = true;
            row.Notify(delegate { SendLetterSafe(title, body, letterDef); });

            return ja ? record.resolutionSummaryJa : record.resolutionSummaryEn;
        }

        public int GetHomeSilverCount()
        {
            return HomePayment.Current.Count(ThingDefOf.Silver);
        }

        private Map FindPlayerHomeMapSafe()
        {
            return HomePayment.Current.Home;
        }

        private void ApplyNationRelationChange(string targetNationId, int goodwillDelta)
        {
            if (string.IsNullOrEmpty(targetNationId) || goodwillDelta == 0)
            {
                return;
            }
            RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
            if (liveCtrl != null)
            {
                liveCtrl.ApplyPaidRelation11(targetNationId, goodwillDelta);
            }
        }

        private void FinalizeAndArchiveCase(ActiveIntrigueCaseRecord record, bool ja)
        {
            EnsureCollections();
            activeCases.Remove(record);
            string summary = ja ? record.resolutionSummaryJa : record.resolutionSummaryEn;
            if (string.IsNullOrEmpty(summary))
            {
                summary = record.caseId;
            }
            resolvedHistory.Insert(0, summary);
            while (resolvedHistory.Count > MaxResolvedHistoryEntries)
            {
                resolvedHistory.RemoveAt(resolvedHistory.Count - 1);
            }
        }

        private NationDescriptor PickTargetNation()
        {
            string player = PaymentBook707.Player();
            if (player == null) return null;
            List<NationDescriptor> candidates = new List<NationDescriptor>(NationCatalog.Length);
            for (int i = 0; i < NationCatalog.Length; i++)
            {
                NationDescriptor nation = NationCatalog[i];
                if (nation.NationId == player) continue;
                bool alreadyActive = false;
                for (int j = 0; j < activeCases.Count; j++)
                {
                    ActiveIntrigueCaseRecord item = activeCases[j];
                    if (item != null && string.Equals(item.targetNationId, nation.NationId, StringComparison.Ordinal))
                    {
                        alreadyActive = true;
                        break;
                    }
                }
                if (!alreadyActive)
                {
                    candidates.Add(nation);
                }
            }

            if (candidates.Count > 0)
            {
                return candidates[Rand.Range(0, candidates.Count)];
            }
            return null;
        }

        private void SendLetterSafe(string title, string body, LetterDef letterDef)
        {
            if (Find.LetterStack == null || letterDef == null)
            {
                return;
            }
            Find.LetterStack.ReceiveLetter((TaggedString)title, (TaggedString)body, letterDef);
        }

        private void EnsureCollections()
        {
            if (activeCases == null)
            {
                activeCases = new List<ActiveIntrigueCaseRecord>();
            }
            if (resolvedHistory == null)
            {
                resolvedHistory = new List<string>();
            }
        }

        private static bool IsJapanese()
        {
            return RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
        }

        public static string GetActLabel(IntrigueActKind kind, bool ja)
        {
            switch (kind)
            {
                case IntrigueActKind.UnauthorizedReinforcementWithdrawal:
                    return ja ? "① 援軍の無断撤回" : "1. Unauthorized Reinforcement Withdrawal";
                case IntrigueActKind.SecretPactWithHostile:
                    return ja ? "② 敵対国との秘密協定" : "2. Secret Pact with Hostile Power";
                case IntrigueActKind.ExportDiversion:
                    return ja ? "③ 輸出品の横流し" : "3. Export Goods Diversion";
                case IntrigueActKind.MilitaryAbuseOfPassage:
                    return ja ? "④ 通行権の軍事悪用" : "4. Military Abuse of Passage Rights";
                case IntrigueActKind.BorderCitySubversion:
                    return ja ? "⑤ 国境都市の寝返り工作" : "5. Border City Subversion";
                default:
                    return ja ? "不明な秘密工作" : "Unknown Covert Act";
            }
        }

        public static string GetSignLabel(IntrigueSignKind kind, bool ja)
        {
            switch (kind)
            {
                case IntrigueSignKind.SuspiciousTrade:
                    return ja ? "不審な交易" : "Suspicious Trade";
                case IntrigueSignKind.MissingEnvoy:
                    return ja ? "使節の失踪" : "Missing Envoy";
                case IntrigueSignKind.GarrisonMovement:
                    return ja ? "守備隊の移動" : "Garrison Movement";
                default:
                    return ja ? "不審な兆候" : "Suspicious Sign";
            }
        }

        private static string BuildSignReport(bool ja, string nationLabel, IntrigueActKind actKind, IntrigueSignKind signKind)
        {
            string signDetail;
            if (signKind == IntrigueSignKind.SuspiciousTrade)
            {
                signDetail = ja
                    ? "国境検問所の帳簿と無登録キャラバンの積荷照合に重大な食い違いが見つかりました。"
                    : "Border checkpoint ledgers showed major discrepancies with an unregistered caravan's cargo.";
            }
            else if (signKind == IntrigueSignKind.MissingEnvoy)
            {
                signDetail = ja
                    ? "定期連絡を担っていた連絡使節が国境宿駅で消息を絶ち、暗号書簡の写しが回収されました。"
                    : "A routine diplomatic courier vanished at a border relay station, leaving behind copied cipher notes.";
            }
            else
            {
                signDetail = ja
                    ? "合意外の夜間行軍を行う守備隊の移動痕跡が国境監視網によって観測されました。"
                    : "Border watch posts observed unscheduled nighttime garrison movements near the frontier.";
            }

            if (ja)
            {
                return string.Format("{0} に関して「{1}」の疑いが浮上しています。{2}", nationLabel, GetActLabel(actKind, true), signDetail);
            }
            return string.Format("Suspicions of '{1}' have surfaced regarding {0}. {2}", nationLabel, GetActLabel(actKind, false), signDetail);
        }

        private static string BuildInvestigationReport(bool ja, string nationLabel, IntrigueActKind actKind, bool isActualBetrayal)
        {
            if (!isActualBetrayal)
            {
                if (ja)
                {
                    return string.Format(
                        "現地照合および暗号原本の検証の結果、{0} による「{1}」の関与は認められませんでした。第三勢力の偽装工作または国境報告の誤認による誤情報（冤罪）と結論づけられます。",
                        nationLabel, GetActLabel(actKind, true));
                }
                return string.Format(
                    "Field verification and original cipher audits found no involvement by {0} in '{1}'. The report is confirmed as misinformation caused by a third-party ruse or border misreporting.",
                    nationLabel, GetActLabel(actKind, false));
            }

            if (ja)
            {
                return string.Format(
                    "複数の証言・通行証の原本・資金移動記録が一致し、{0} の当局関与による「{1}」が事実であると裏付けられました。外交決議の選択が可能です。",
                    nationLabel, GetActLabel(actKind, true));
            }
            return string.Format(
                "Corroborated witnesses, original transit seals, and ledger trails confirm official involvement by {0} in '{1}'. Diplomatic resolution options are now unlocked.",
                nationLabel, GetActLabel(actKind, false));
        }
    }

    public sealed class RimWorld17IntrigueWindow : Window
    {
        private const float LeftPaneWidth = 340f;
        private const float PaneGap = 16f;
        private const float HeaderHeight = 76f;
        private const float FeedbackHeight = 26f;

        private string selectedCaseId;
        private string lastFeedbackMessage;
        private Vector2 activeListScroll;
        private Vector2 historyScroll;
        private Vector2 detailScroll;
        private IntrigueResolutionChoice previewChoice;

        public override Vector2 InitialSize
        {
            get { return WindowUi.Size(1040f, 680f); }
        }

        protected override float Margin
        {
            get { return 12f; }
        }

        public RimWorld17IntrigueWindow()
        {
            doCloseX = true;
            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            selectedCaseId = string.Empty;
            lastFeedbackMessage = string.Empty;
            activeListScroll = Vector2.zero;
            historyScroll = Vector2.zero;
            detailScroll = Vector2.zero;
            previewChoice = IntrigueResolutionChoice.FormalProtestAndRenegotiate;
        }

        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        public override void DoWindowContents(Rect inRect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                WindowUi.Draw(inRect, ref viewportScroll, 1004f, 624f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                RimWorld17IntrigueAndBetrayalController ctrl = RimWorld17IntrigueAndBetrayalController.Current;

                if (ctrl == null)
                {
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    WindowUi.Label(inRect, ja ? "まだ情報が届いていません。" : "World intrigue controller is not initialized.");
                    return;
                }

                EnsureValidSelection(ctrl);

                Rect headerRect = new Rect(inRect.x, inRect.y, inRect.width, HeaderHeight);
                DrawHeader(headerRect, ctrl, ja);

                Rect feedbackRect = new Rect(inRect.x, headerRect.yMax + 4f, inRect.width, FeedbackHeight);
                DrawFeedbackStrip(feedbackRect, ja);

                float bodyY = feedbackRect.yMax + 6f;
                float bodyHeight = inRect.yMax - bodyY;
                float rightWidth = inRect.width - LeftPaneWidth - PaneGap;
                if (rightWidth < 300f)
                {
                    rightWidth = 300f;
                }

                Rect leftPane = new Rect(inRect.x, bodyY, LeftPaneWidth, bodyHeight);
                Rect rightPane = new Rect(leftPane.xMax + PaneGap, bodyY, rightWidth, bodyHeight);

                DrawLeftPane(leftPane, ctrl, ja);
                DrawRightPane(rightPane, ctrl, ja);
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void EnsureValidSelection(RimWorld17IntrigueAndBetrayalController ctrl)
        {
            List<ActiveIntrigueCaseRecord> cases = ctrl.ActiveCases;
            if (cases.Count == 0)
            {
                selectedCaseId = string.Empty;
                return;
            }

            if (!string.IsNullOrEmpty(selectedCaseId))
            {
                for (int i = 0; i < cases.Count; i++)
                {
                    if (cases[i] != null && string.Equals(cases[i].caseId, selectedCaseId, StringComparison.Ordinal))
                    {
                        return;
                    }
                }
            }

            selectedCaseId = cases[0] != null ? cases[0].caseId : string.Empty;
        }

        private void DrawHeader(Rect rect, RimWorld17IntrigueAndBetrayalController ctrl, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.11f, 0.13f, 0.16f, 0.95f));
            GUI.color = new Color(0.32f, 0.38f, 0.46f, 0.85f);
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            Rect inner = rect.ContractedBy(10f);
            float buttonWidth = 240f;
            float buttonHeight = 36f;

            Rect titleRect = new Rect(inner.x, inner.y, inner.width - buttonWidth - 12f, 30f);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            WindowUi.Label(titleRect, ja ? "秘密工作と裏切り" : "Inheritance Sphere — Intrigue & Betrayal Bureau");

            Rect statsRect = new Rect(inner.x, titleRect.yMax + 2f, inner.width - buttonWidth - 12f, 24f);
            Text.Font = GameFont.Small;
            GUI.color = new Color(0.80f, 0.86f, 0.92f);
            string statsText = ja
                ? string.Format("調査数: {0}  |  冤罪訂正: {1}  |  裏切り摘発: {2}  |  保有シルバー: {3}  |  次回偵察の目安: Day {4}",
                    ctrl.TotalInvestigatedCount, ctrl.FalseFlagsClearedCount, ctrl.BetrayalsExposedCount,
                    ctrl.GetHomeSilverCount(), ctrl.NextAutoEventDay)
                : string.Format("Investigated: {0}  |  False Flags Cleared: {1}  |  Betrayals Exposed: {2}  |  Silver: {3}  |  Next Scout: Day {4}",
                    ctrl.TotalInvestigatedCount, ctrl.FalseFlagsClearedCount, ctrl.BetrayalsExposedCount,
                    ctrl.GetHomeSilverCount(), ctrl.NextAutoEventDay);
            WindowUi.Label(statsRect, statsText);
            GUI.color = Color.white;

            Rect scoutBtnRect = new Rect(inner.xMax - buttonWidth, inner.y + (inner.height - buttonHeight) * 0.5f, buttonWidth, buttonHeight);
            string scoutLabel = ja ? "新たな国境兆候を偵察する" : "Scout New Border Signs";
            if (Verse.Prefs.DevMode && WindowUi.ButtonText(scoutBtnRect, scoutLabel, true, true, true))
            {
                int beforeCount = ctrl.ActiveCases.Count;
                lastFeedbackMessage = ctrl.TriggerNewSuspicionCase(true);
                if (ctrl.ActiveCases.Count > beforeCount && ctrl.ActiveCases.Count > 0)
                {
                    ActiveIntrigueCaseRecord newest = ctrl.ActiveCases[ctrl.ActiveCases.Count - 1];
                    if (newest != null)
                    {
                        selectedCaseId = newest.caseId;
                    }
                }
            }
        }

        private void DrawFeedbackStrip(Rect rect, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.14f, 0.16f, 0.19f, 0.85f));
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = string.IsNullOrEmpty(lastFeedbackMessage)
                ? new Color(0.68f, 0.74f, 0.80f)
                : new Color(0.95f, 0.90f, 0.55f);

            string text = !string.IsNullOrEmpty(lastFeedbackMessage)
                ? lastFeedbackMessage
                : (ja
                    ? "疑惑だけで自動的に全面戦争は発生しません。兆候を調査し、誤情報の訂正または事実に基づく外交決議を選択してください。"
                    : "Suspicion alone never triggers automatic total war. Investigate signs to clear misinformation or choose a diplomatic response.");

            WindowUi.Label(new Rect(rect.x + 8f, rect.y, rect.width - 16f, rect.height), text);
            GUI.color = Color.white;
        }

        private void DrawLeftPane(Rect rect, RimWorld17IntrigueAndBetrayalController ctrl, bool ja)
        {
            float activePanelHeight = Mathf.Floor(rect.height * 0.56f);
            float historyPanelY = rect.y + activePanelHeight + 10f;
            float historyPanelHeight = rect.yMax - historyPanelY;

            Rect activePanel = new Rect(rect.x, rect.y, rect.width, activePanelHeight);
            Rect historyPanel = new Rect(rect.x, historyPanelY, rect.width, historyPanelHeight);

            DrawActiveCaseList(activePanel, ctrl, ja);
            DrawResolvedHistoryList(historyPanel, ctrl, ja);
        }

        private void DrawActiveCaseList(Rect rect, RimWorld17IntrigueAndBetrayalController ctrl, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.10f, 0.12f, 0.15f, 0.92f));
            GUI.color = new Color(0.28f, 0.34f, 0.42f, 0.85f);
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            Rect inner = rect.ContractedBy(8f);
            Rect headerRect = new Rect(inner.x, inner.y, inner.width, 24f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            WindowUi.Label(headerRect, ja
                ? string.Format("進行中の疑惑ケース（{0} / 3）", ctrl.ActiveCases.Count)
                : string.Format("Active Intrigue Cases ({0} / 3)", ctrl.ActiveCases.Count));

            Rect listOuter = new Rect(inner.x, headerRect.yMax + 4f, inner.width, inner.yMax - (headerRect.yMax + 4f));
            List<ActiveIntrigueCaseRecord> cases = ctrl.ActiveCases;

            if (cases.Count == 0)
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = new Color(0.65f, 0.70f, 0.75f);
                WindowUi.Label(listOuter, ja ? "進行中の疑惑はありません。" : "No active suspicions.");
                GUI.color = Color.white;
                return;
            }

            float rowHeight = 76f;
            float viewHeight = cases.Count * (rowHeight + 6f) + 4f;
            Rect viewRect = new Rect(0f, 0f, listOuter.width - 16f, Mathf.Max(viewHeight, listOuter.height - 2f));

            WindowUi.BeginScrollView(listOuter, ref activeListScroll, viewRect, true);
            try
            {
                float curY = 0f;
                for (int i = 0; i < cases.Count; i++)
                {
                    ActiveIntrigueCaseRecord item = cases[i];
                    if (item == null)
                    {
                        continue;
                    }

                    Rect rowRect = new Rect(0f, curY, viewRect.width, rowHeight);
                    bool isSelected = string.Equals(item.caseId, selectedCaseId, StringComparison.Ordinal);

                    Widgets.DrawBoxSolid(rowRect, isSelected
                        ? new Color(0.20f, 0.27f, 0.36f, 0.95f)
                        : new Color(0.14f, 0.16f, 0.20f, 0.90f));
                    Widgets.DrawHighlightIfMouseover(rowRect);
                    if (isSelected)
                    {
                        Widgets.DrawHighlightSelected(rowRect);
                    }

                    Rect rowInner = rowRect.ContractedBy(6f);

                    string statusBadge;
                    Color badgeColor;
                    GetCaseBadge(item, ja, out statusBadge, out badgeColor);

                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = badgeColor;
                    WindowUi.Label(new Rect(rowInner.x, rowInner.y, rowInner.width * 0.65f, 18f), statusBadge);

                    GUI.color = new Color(0.72f, 0.76f, 0.82f);
                    Text.Anchor = TextAnchor.UpperRight;
                    WindowUi.Label(new Rect(rowInner.x + rowInner.width * 0.65f, rowInner.y, rowInner.width * 0.35f, 18f),
                        string.Format("Day {0}", item.createdDay));

                    GUI.color = Color.white;
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.UpperLeft;
                    WindowUi.Label(new Rect(rowInner.x, rowInner.y + 18f, rowInner.width, 22f),
                        string.Format("{0}  {1}", item.caseId, item.GetNationLabel(ja)));

                    Text.Font = GameFont.Tiny;
                    GUI.color = new Color(0.82f, 0.86f, 0.90f);
                    WindowUi.Label(new Rect(rowInner.x, rowInner.y + 42f, rowInner.width, 20f),
                        RimWorld17IntrigueAndBetrayalController.GetActLabel(item.actKind, ja));
                    GUI.color = Color.white;

                    if (Widgets.ButtonInvisible(rowRect, true))
                    {
                        selectedCaseId = item.caseId;
                    }

                    curY += rowHeight + 6f;
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawResolvedHistoryList(Rect rect, RimWorld17IntrigueAndBetrayalController ctrl, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.10f, 0.12f, 0.15f, 0.92f));
            GUI.color = new Color(0.28f, 0.34f, 0.42f, 0.85f);
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            Rect inner = rect.ContractedBy(8f);
            Rect headerRect = new Rect(inner.x, inner.y, inner.width, 22f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            WindowUi.Label(headerRect, ja
                ? string.Format("過去解決履歴（最新 {0} 件）", ctrl.ResolvedHistory.Count)
                : string.Format("Resolved History (Latest {0})", ctrl.ResolvedHistory.Count));

            Rect listOuter = new Rect(inner.x, headerRect.yMax + 4f, inner.width, inner.yMax - (headerRect.yMax + 4f));
            List<string> history = ctrl.ResolvedHistory;

            if (history.Count == 0)
            {
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = new Color(0.62f, 0.68f, 0.74f);
                WindowUi.Label(listOuter, ja ? "解決済みの記録はまだありません。" : "No resolved cases recorded yet.");
                GUI.color = Color.white;
                return;
            }

            float contentWidth = listOuter.width - 18f;
            Text.Font = GameFont.Tiny;
            float totalHeight = 4f;
            for (int i = 0; i < history.Count; i++)
            {
                string line = history[i] != null ? history[i] : string.Empty;
                totalHeight += Mathf.Max(24f, Text.CalcHeight(line, contentWidth - 8f) + 8f);
            }

            Rect viewRect = new Rect(0f, 0f, contentWidth, Mathf.Max(totalHeight, listOuter.height - 2f));
            WindowUi.BeginScrollView(listOuter, ref historyScroll, viewRect, true);
            try
            {
                float curY = 0f;
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.UpperLeft;
                for (int i = 0; i < history.Count; i++)
                {
                    string line = history[i] != null ? history[i] : string.Empty;
                    float h = Mathf.Max(24f, Text.CalcHeight(line, contentWidth - 8f) + 8f);
                    Rect entryRect = new Rect(0f, curY, contentWidth, h - 2f);
                    Widgets.DrawBoxSolid(entryRect, i % 2 == 0
                        ? new Color(0.13f, 0.15f, 0.18f, 0.80f)
                        : new Color(0.11f, 0.13f, 0.16f, 0.80f));
                    GUI.color = new Color(0.82f, 0.86f, 0.90f);
                    WindowUi.Label(new Rect(entryRect.x + 4f, entryRect.y + 3f, entryRect.width - 8f, entryRect.height - 4f), line);
                    curY += h;
                }
                GUI.color = Color.white;
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawRightPane(Rect rect, RimWorld17IntrigueAndBetrayalController ctrl, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.10f, 0.12f, 0.15f, 0.94f));
            GUI.color = new Color(0.30f, 0.36f, 0.44f, 0.88f);
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            ActiveIntrigueCaseRecord selected = ctrl.FindActiveCase(selectedCaseId);
            if (selected == null)
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = new Color(0.70f, 0.76f, 0.82f);
                WindowUi.Label(rect.ContractedBy(20f), ja
                    ? "左ペインから疑惑ケースを選択するか、上部の「新たな国境兆候を偵察する」を押してください。"
                    : "Select a case from the left pane or click 'Scout New Border Signs' above.");
                GUI.color = Color.white;
                return;
            }

            Rect inner = rect.ContractedBy(12f);
            float viewWidth = inner.width - 18f;
            float estimatedHeight = selected.status == IntrigueCaseStatus.Investigated && selected.isActualBetrayal ? 640f : 500f;
            Rect viewRect = new Rect(0f, 0f, viewWidth, Mathf.Max(estimatedHeight, inner.height - 2f));

            WindowUi.BeginScrollView(inner, ref detailScroll, viewRect, true);
            try
            {
                float curY = 0f;
                string badgeText;
                Color badgeColor;
                GetCaseBadge(selected, ja, out badgeText, out badgeColor);

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                WindowUi.Label(new Rect(0f, curY, viewWidth * 0.68f, 30f),
                    string.Format("{0} — {1}", selected.caseId, selected.GetNationLabel(ja)));

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = badgeColor;
                WindowUi.Label(new Rect(viewWidth * 0.68f, curY, viewWidth * 0.32f, 30f), badgeText);
                GUI.color = Color.white;
                curY += 34f;

                int goodwill = ctrl.GetNationGoodwill(selected.targetCultureKey);
                int treatyCount = ctrl.GetActiveTreatyCount(selected.targetCultureKey);

                Rect metaBox = new Rect(0f, curY, viewWidth, 72f);
                Widgets.DrawBoxSolid(metaBox, new Color(0.14f, 0.17f, 0.21f, 0.90f));
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                string metaLine1 = ja
                    ? string.Format("疑われる工作手口：{0} ｜ 兆候種別：{1}",
                        RimWorld17IntrigueAndBetrayalController.GetActLabel(selected.actKind, true),
                        RimWorld17IntrigueAndBetrayalController.GetSignLabel(selected.signKind, true))
                    : string.Format("Suspected Act: {0}  |  Sign Type: {1}",
                        RimWorld17IntrigueAndBetrayalController.GetActLabel(selected.actKind, false),
                        RimWorld17IntrigueAndBetrayalController.GetSignLabel(selected.signKind, false));
                string metaLine2 = ja
                    ? string.Format("現在の友好度：{0} ｜ 締結中の六カ国条約数：{1} ｜ 覚知日：Day {2}",
                        goodwill, treatyCount, selected.createdDay)
                    : string.Format("Current Goodwill: {0}  |  Active Treaties: {1}  |  Detected: Day {2}",
                        goodwill, treatyCount, selected.createdDay);

                WindowUi.Label(new Rect(metaBox.x + 10f, metaBox.y + 8f, metaBox.width - 20f, 26f), metaLine1);
                GUI.color = new Color(0.80f, 0.86f, 0.92f);
                WindowUi.Label(new Rect(metaBox.x + 10f, metaBox.y + 38f, metaBox.width - 20f, 26f), metaLine2);
                GUI.color = Color.white;
                curY += 82f;

                string signReport = selected.GetSignReport(ja);
                Text.Font = GameFont.Small;
                float signTextHeight = Mathf.Max(46f, Text.CalcHeight(signReport, viewWidth - 20f) + 12f);
                Rect signBox = new Rect(0f, curY, viewWidth, signTextHeight + 28f);
                Widgets.DrawBoxSolid(signBox, new Color(0.13f, 0.15f, 0.19f, 0.90f));
                GUI.color = new Color(0.95f, 0.86f, 0.45f);
                Text.Font = GameFont.Tiny;
                WindowUi.Label(new Rect(signBox.x + 10f, signBox.y + 6f, signBox.width - 20f, 18f),
                    ja ? "【兆候レポート】" : "[BORDER SIGN REPORT]");
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                WindowUi.Label(new Rect(signBox.x + 10f, signBox.y + 24f, signBox.width - 20f, signTextHeight), signReport);
                curY += signBox.height + 12f;

                if (selected.status == IntrigueCaseStatus.Suspected)
                {
                    DrawInvestigationSection(ref curY, viewWidth, selected, ctrl, ja);
                }
                else if (selected.status == IntrigueCaseStatus.Investigated)
                {
                    DrawResolutionSection(ref curY, viewWidth, selected, ctrl, ja);
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawInvestigationSection(
            ref float curY,
            float viewWidth,
            ActiveIntrigueCaseRecord selected,
            RimWorld17IntrigueAndBetrayalController ctrl,
            bool ja)
        {
            Rect previewBox = new Rect(0f, curY, viewWidth, 108f);
            Widgets.DrawBoxSolid(previewBox, new Color(0.16f, 0.18f, 0.14f, 0.90f));
            GUI.color = new Color(0.75f, 0.72f, 0.35f, 0.85f);
            Widgets.DrawBox(previewBox, 1);
            GUI.color = Color.white;

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = new Color(1f, 0.90f, 0.42f);
            WindowUi.Label(new Rect(previewBox.x + 10f, previewBox.y + 8f, previewBox.width - 20f, 22f),
                ja ? "調査前の確認・代償プレビュー（真偽は調査完了まで非公開）" : "Pre-Investigation Preview (Truth Remains Hidden Until Verified)");

            GUI.color = new Color(0.90f, 0.92f, 0.95f);
            Text.Font = GameFont.Tiny;
            int silverNow = ctrl.GetHomeSilverCount();
            string previewLines = ja
                ? string.Format(
                    "・使節調査：費用 0 シルバー ／ 対象国友好 {0}（外交摩擦がわずかに発生）\n・専門調査網：費用 {1} シルバー（現在保有: {2}） ／ 対象国友好 0（摩擦なしで裏付け確認）\n・調査後、誤情報（冤罪）であれば謝罪・訂正による信頼回復（友好 +{3}）が可能です。",
                    RimWorld17IntrigueAndBetrayalController.EnvoyInvestigationGoodwillDelta,
                    RimWorld17IntrigueAndBetrayalController.SpecializedNetworkSilverCost,
                    silverNow,
                    RimWorld17IntrigueAndBetrayalController.FalseFlagApologyGoodwillGain)
                : string.Format(
                    "- Envoy Investigation: 0 silver / Target goodwill {0} (minor diplomatic friction)\n- Specialized Network: {1} silver (available: {2}) / Target goodwill 0 (zero friction)\n- If proven misinformation, you can retract and apologize to gain +{3} goodwill.",
                    RimWorld17IntrigueAndBetrayalController.EnvoyInvestigationGoodwillDelta,
                    RimWorld17IntrigueAndBetrayalController.SpecializedNetworkSilverCost,
                    silverNow,
                    RimWorld17IntrigueAndBetrayalController.FalseFlagApologyGoodwillGain);
            WindowUi.Label(new Rect(previewBox.x + 10f, previewBox.y + 32f, previewBox.width - 20f, 70f), previewLines);
            GUI.color = Color.white;
            curY += previewBox.height + 12f;

            float halfWidth = (viewWidth - 12f) * 0.5f;
            float btnHeight = 46f;

            Rect envoyBtn = new Rect(0f, curY, halfWidth, btnHeight);
            string envoyLabel = ja
                ? "使節調査（無料・友好 -2）"
                : "Envoy Investigation (Free, Goodwill -2)";
            if (WindowUi.ButtonText(envoyBtn, envoyLabel, true, true, true))
            {
                lastFeedbackMessage = ctrl.InvestigateCaseByEnvoy(selected.caseId);
            }

            Rect netBtn = new Rect(halfWidth + 12f, curY, halfWidth, btnHeight);
            bool enoughSilver = silverNow >= RimWorld17IntrigueAndBetrayalController.SpecializedNetworkSilverCost;
            string netLabel = ja
                ? string.Format("専門調査網（{0} シルバー・摩擦なし）", RimWorld17IntrigueAndBetrayalController.SpecializedNetworkSilverCost)
                : string.Format("Specialized Network ({0} Silver, No Friction)", RimWorld17IntrigueAndBetrayalController.SpecializedNetworkSilverCost);

            if (!enoughSilver)
            {
                GUI.color = new Color(0.75f, 0.75f, 0.75f);
            }
            if (WindowUi.ButtonText(netBtn, netLabel, true, true, true))
            {
                lastFeedbackMessage = ctrl.InvestigateCaseByNetwork(selected.caseId);
            }
            GUI.color = Color.white;
            curY += btnHeight + 10f;
        }

        private void DrawResolutionSection(
            ref float curY,
            float viewWidth,
            ActiveIntrigueCaseRecord selected,
            RimWorld17IntrigueAndBetrayalController ctrl,
            bool ja)
        {
            string invReport = selected.GetInvestigationReport(ja);
            Text.Font = GameFont.Small;
            float invHeight = Mathf.Max(52f, Text.CalcHeight(invReport, viewWidth - 20f) + 12f);
            Rect resultBox = new Rect(0f, curY, viewWidth, invHeight + 30f);

            Color boxBg = selected.isActualBetrayal
                ? new Color(0.24f, 0.11f, 0.11f, 0.92f)
                : new Color(0.10f, 0.20f, 0.26f, 0.92f);
            Color titleColor = selected.isActualBetrayal
                ? new Color(1f, 0.45f, 0.42f)
                : new Color(0.45f, 0.88f, 1f);

            Widgets.DrawBoxSolid(resultBox, boxBg);
            GUI.color = titleColor;
            Widgets.DrawBox(resultBox, 1);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            string verdictHeader = selected.isActualBetrayal
                ? (ja ? "【調査結果：事実確定（裏切り工作）】" : "[INVESTIGATION VERDICT: BETRAYAL CONFIRMED]")
                : (ja ? "【調査結果：誤情報（冤罪と判明）】" : "[INVESTIGATION VERDICT: MISINFORMATION / FALSE ALARM]");
            WindowUi.Label(new Rect(resultBox.x + 10f, resultBox.y + 6f, resultBox.width - 20f, 18f), verdictHeader);

            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            WindowUi.Label(new Rect(resultBox.x + 10f, resultBox.y + 24f, resultBox.width - 20f, invHeight), invReport);
            curY += resultBox.height + 12f;

            if (!selected.isActualBetrayal)
            {
                Rect apologyPreview = new Rect(0f, curY, viewWidth, 72f);
                Widgets.DrawBoxSolid(apologyPreview, new Color(0.11f, 0.18f, 0.22f, 0.92f));
                GUI.color = new Color(0.45f, 0.88f, 1f);
                Widgets.DrawBox(apologyPreview, 1);
                Text.Font = GameFont.Tiny;
                WindowUi.Label(new Rect(apologyPreview.x + 10f, apologyPreview.y + 8f, apologyPreview.width - 20f, 18f),
                    ja ? "【選択前の影響プレビュー】" : "[PRE-SELECTION IMPACT PREVIEW]");
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                WindowUi.Label(new Rect(apologyPreview.x + 10f, apologyPreview.y + 28f, apologyPreview.width - 20f, 38f),
                    ja
                        ? string.Format("誤報を訂正して謝罪すると、{0} との友好度が +{1} 回復し、無用な外交緊張を解消できます。",
                            selected.targetNationLabelJa, RimWorld17IntrigueAndBetrayalController.FalseFlagApologyGoodwillGain)
                        : string.Format("Retracting the false report and apologizing restores +{1} goodwill with {0} and resolves diplomatic tension.",
                            selected.targetNationLabelEn, RimWorld17IntrigueAndBetrayalController.FalseFlagApologyGoodwillGain));
                curY += apologyPreview.height + 12f;

                Rect apologyBtn = new Rect(0f, curY, viewWidth, 46f);
                string apologyLabel = ja
                    ? string.Format("誤報を訂正して謝罪・関係改善（対象国友好 +{0}）", RimWorld17IntrigueAndBetrayalController.FalseFlagApologyGoodwillGain)
                    : string.Format("Retract False Report & Apologize (Target Goodwill +{0})", RimWorld17IntrigueAndBetrayalController.FalseFlagApologyGoodwillGain);
                if (WindowUi.ButtonText(apologyBtn, apologyLabel, true, true, true))
                {
                    lastFeedbackMessage = ctrl.ResolveFalseFlagCorrection(selected.caseId);
                    EnsureValidSelection(ctrl);
                }
                curY += 56f;
                return;
            }

            DrawBetrayalCostPreviewBox(ref curY, viewWidth, selected, ja);

            float btnHeight = 52f;

            Rect btnA = new Rect(0f, curY, viewWidth, btnHeight);
            if (Mouse.IsOver(btnA))
            {
                previewChoice = IntrigueResolutionChoice.FormalProtestAndRenegotiate;
            }
            string labelA = ja
                ? string.Format("案A：正式抗議と再交渉（対象国 {0} ／ 第三国 +{1} ／ 賠償スチール {2}）",
                    RimWorld17IntrigueAndBetrayalController.ProtestTargetGoodwillDelta,
                    RimWorld17IntrigueAndBetrayalController.ProtestThirdPartyGoodwillGain,
                    RimWorld17IntrigueAndBetrayalController.ProtestSteelCompensation)
                : string.Format("Option A: Formal Protest & Renegotiate (Target {0} / 3rd Parties +{1} / Steel {2})",
                    RimWorld17IntrigueAndBetrayalController.ProtestTargetGoodwillDelta,
                    RimWorld17IntrigueAndBetrayalController.ProtestThirdPartyGoodwillGain,
                    RimWorld17IntrigueAndBetrayalController.ProtestSteelCompensation);
            if (WindowUi.ButtonText(btnA, labelA, true, true, true))
            {
                lastFeedbackMessage = ctrl.ResolveConfirmedBetrayal(selected.caseId, IntrigueResolutionChoice.FormalProtestAndRenegotiate);
                EnsureValidSelection(ctrl);
                return;
            }
            curY += btnHeight + 8f;

            Rect btnB = new Rect(0f, curY, viewWidth, btnHeight);
            if (Mouse.IsOver(btnB))
            {
                previewChoice = IntrigueResolutionChoice.PublicDenunciationAndSanctions;
            }
            string labelB = ja
                ? string.Format("案B：公開糾弾と厳格制裁（対象国 {0} ／ 全第三国 +{1} ／ 賠償シルバー {2}）",
                    RimWorld17IntrigueAndBetrayalController.SanctionTargetGoodwillDelta,
                    RimWorld17IntrigueAndBetrayalController.SanctionThirdPartyGoodwillGain,
                    RimWorld17IntrigueAndBetrayalController.SanctionSilverCompensation)
                : string.Format("Option B: Public Denunciation & Sanctions (Target {0} / All 3rd Parties +{1} / Silver {2})",
                    RimWorld17IntrigueAndBetrayalController.SanctionTargetGoodwillDelta,
                    RimWorld17IntrigueAndBetrayalController.SanctionThirdPartyGoodwillGain,
                    RimWorld17IntrigueAndBetrayalController.SanctionSilverCompensation);
            if (WindowUi.ButtonText(btnB, labelB, true, true, true))
            {
                lastFeedbackMessage = ctrl.ResolveConfirmedBetrayal(selected.caseId, IntrigueResolutionChoice.PublicDenunciationAndSanctions);
                EnsureValidSelection(ctrl);
                return;
            }
            curY += btnHeight + 8f;

            Rect btnC = new Rect(0f, curY, viewWidth, btnHeight);
            if (Mouse.IsOver(btnC))
            {
                previewChoice = IntrigueResolutionChoice.QuietToleranceForBackroomCompensation;
            }
            string labelC = ja
                ? string.Format("案C：水面下で黙認し裏補償を得る（対象国 +{0} ／ 賠償シルバー {1} ／ 自国信用ログ記録）",
                    RimWorld17IntrigueAndBetrayalController.ToleranceTargetGoodwillGain,
                    RimWorld17IntrigueAndBetrayalController.ToleranceSilverCompensation)
                : string.Format("Option C: Quiet Tolerance & Backroom Payoff (Target +{0} / Silver {1} / Credibility Log)",
                    RimWorld17IntrigueAndBetrayalController.ToleranceTargetGoodwillGain,
                    RimWorld17IntrigueAndBetrayalController.ToleranceSilverCompensation);
            if (WindowUi.ButtonText(btnC, labelC, true, true, true))
            {
                lastFeedbackMessage = ctrl.ResolveConfirmedBetrayal(selected.caseId, IntrigueResolutionChoice.QuietToleranceForBackroomCompensation);
                EnsureValidSelection(ctrl);
                return;
            }
            curY += btnHeight + 10f;
        }

        private void DrawBetrayalCostPreviewBox(ref float curY, float viewWidth, ActiveIntrigueCaseRecord selected, bool ja)
        {
            Rect box = new Rect(0f, curY, viewWidth, 102f);
            Widgets.DrawBoxSolid(box, new Color(0.15f, 0.14f, 0.19f, 0.94f));
            GUI.color = new Color(0.85f, 0.65f, 0.35f, 0.90f);
            Widgets.DrawBox(box, 1);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = new Color(1f, 0.84f, 0.45f);
            WindowUi.Label(new Rect(box.x + 10f, box.y + 6f, box.width - 20f, 18f),
                ja ? "【選択前の代償・影響プレビュー（各ボタンにカーソルを合わせると詳細表示）】" : "[PRE-DECISION CONSEQUENCE PREVIEW (HOVER A BUTTON FOR DETAILS)]");

            string detailText;
            if (previewChoice == IntrigueResolutionChoice.FormalProtestAndRenegotiate)
            {
                detailText = ja
                    ? string.Format("案A 正式抗議と再交渉：{0} との関係を {1} 低下させる一方、第三国からの信頼が +{2} 向上。賠償としてスチール {3} を本拠地へ搬入します。全面対立を避けつつ責任を追及する現実案です。",
                        selected.targetNationLabelJa,
                        RimWorld17IntrigueAndBetrayalController.ProtestTargetGoodwillDelta,
                        RimWorld17IntrigueAndBetrayalController.ProtestThirdPartyGoodwillGain,
                        RimWorld17IntrigueAndBetrayalController.ProtestSteelCompensation)
                    : string.Format("Option A (Formal Protest): {0} goodwill {1}, third-party nations +{2}, and {3} steel delivered as reparations. Balanced diplomatic accountability without full rupture.",
                        selected.targetNationLabelEn,
                        RimWorld17IntrigueAndBetrayalController.ProtestTargetGoodwillDelta,
                        RimWorld17IntrigueAndBetrayalController.ProtestThirdPartyGoodwillGain,
                        RimWorld17IntrigueAndBetrayalController.ProtestSteelCompensation);
            }
            else if (previewChoice == IntrigueResolutionChoice.PublicDenunciationAndSanctions)
            {
                detailText = ja
                    ? string.Format("案B 公開糾弾と厳格制裁：{0} との関係が {1} 急落する代償を払う一方、全第三国からの友好が +{2} 大幅上昇し、賠償シルバー {3} を獲得します。強硬な抑止策です。",
                        selected.targetNationLabelJa,
                        RimWorld17IntrigueAndBetrayalController.SanctionTargetGoodwillDelta,
                        RimWorld17IntrigueAndBetrayalController.SanctionThirdPartyGoodwillGain,
                        RimWorld17IntrigueAndBetrayalController.SanctionSilverCompensation)
                    : string.Format("Option B (Public Denunciation & Sanctions): {0} goodwill {1}, all third-party nations +{2}, and {3} silver reparations. Strong deterrence at high bilateral cost.",
                        selected.targetNationLabelEn,
                        RimWorld17IntrigueAndBetrayalController.SanctionTargetGoodwillDelta,
                        RimWorld17IntrigueAndBetrayalController.SanctionThirdPartyGoodwillGain,
                        RimWorld17IntrigueAndBetrayalController.SanctionSilverCompensation);
            }
            else
            {
                detailText = ja
                    ? string.Format("案C 水面下で黙認し裏補償を得る：{0} との関係は +{1} 改善し、多額の裏補償シルバー {2} を得られますが、第三国評価は上がらず自国信用ログに裏取引として永続記録されます。",
                        selected.targetNationLabelJa,
                        RimWorld17IntrigueAndBetrayalController.ToleranceTargetGoodwillGain,
                        RimWorld17IntrigueAndBetrayalController.ToleranceSilverCompensation)
                    : string.Format("Option C (Quiet Tolerance): {0} goodwill +{1} and {2} silver backroom payment, with no third-party trust gain and a permanent entry in your national credibility log.",
                        selected.targetNationLabelEn,
                        RimWorld17IntrigueAndBetrayalController.ToleranceTargetGoodwillGain,
                        RimWorld17IntrigueAndBetrayalController.ToleranceSilverCompensation);
            }

            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            WindowUi.Label(new Rect(box.x + 10f, box.y + 26f, box.width - 20f, 70f), detailText);
            curY += box.height + 12f;
        }

        private static void GetCaseBadge(ActiveIntrigueCaseRecord record, bool ja, out string label, out Color color)
        {
            if (record.status == IntrigueCaseStatus.Suspected)
            {
                label = ja ? "[疑惑中]" : "[SUSPECTED]";
                color = new Color(1f, 0.88f, 0.30f);
                return;
            }
            if (record.isActualBetrayal)
            {
                label = ja ? "[調査済：事実]" : "[VERIFIED: BETRAYAL]";
                color = new Color(1f, 0.40f, 0.38f);
                return;
            }
            label = ja ? "[調査済：誤情報]" : "[VERIFIED: FALSE FLAG]";
            color = new Color(0.45f, 0.85f, 1f);
        }
    }
}