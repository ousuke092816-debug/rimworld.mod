using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

namespace Inheritance.Colony
{
    public enum ColonyUiLanguage { Japanese, English }
    public enum DelegatedOperatingModeLabel { FrozenCustody, RationAccountingOnly, DelegatedLifeActive, SuspendedShortage, FaultedRecoveryRequired }
    public enum ColonyQuickActionKind { Resupply, RecoverPendingProof, RescueOrReturnResident, ResumeMaintenance, ProvideMedicalCare }
    public enum ColonyPhysicalSourceKind { Unknown, OriginalCaravan, SharedWarehouse, ScheduledRoute }

    public sealed class ColonyUiSiteInput
    {
        public readonly string SiteName, SourceName;
        public readonly DelegatedSupplyAndLifeCoordinator Coordinator;
        public readonly DelegatedOperatingModeLabel Mode;
        public readonly ColonyPhysicalSourceKind SourceKind;
        public ColonyUiSiteInput(string siteName, DelegatedSupplyAndLifeCoordinator coordinator, DelegatedOperatingModeLabel mode, ColonyPhysicalSourceKind sourceKind, string sourceName)
        {
            if (String.IsNullOrWhiteSpace(siteName)) throw new ArgumentException("Site name is required.");
            if (coordinator == null) throw new ArgumentNullException("coordinator");
            if (!Enum.IsDefined(typeof(DelegatedOperatingModeLabel), mode) || !Enum.IsDefined(typeof(ColonyPhysicalSourceKind), sourceKind)) throw new ArgumentException("Invalid site selection.");
            if (sourceKind != ColonyPhysicalSourceKind.Unknown && String.IsNullOrWhiteSpace(sourceName)) throw new ArgumentException("Physical source name is required.");
            SiteName = siteName; Coordinator = coordinator; Mode = mode; SourceKind = sourceKind; SourceName = sourceName;
        }
    }

    public sealed class DelegatedAlertCard
    {
        public string SiteName { get; internal set; } public string ResidentName { get; internal set; }
        public string SeverityLabel { get; internal set; } public string RemainingFoodDaysText { get; internal set; }
        public string CurrentModeText { get; internal set; } public string PhysicalSourceText { get; internal set; }
        public string NextStepText { get; internal set; } public ReadOnlyCollection<ColonyQuickActionKind> QuickActionKinds { get; internal set; }
        public int AggregatedCount { get; internal set; }
        internal string SortKey; internal float Days; internal LifeAlertSeverity Severity;
    }
    public sealed class RescueEligibilityChecklistItem
    {
        public RescueEligibilityFailure Failure { get; internal set; } public bool Pass { get; internal set; } public bool Evaluated { get; internal set; }
        public string RequirementTitle { get; internal set; } public string ReasonText { get; internal set; } public string NextStepText { get; internal set; }
    }
    public sealed class SpentWitnessRetirementSafetySummary
    {
        public int LiveCount { get; internal set; } public int PendingCommitCount { get; internal set; }
        public int CertifiedDisposedCount { get; internal set; } public int UnresolvedCount { get; internal set; }
        public int UnresolvedStillPresentCount { get; internal set; } public bool CanPrepareNewBatch { get; internal set; }
        public string BlockingReason { get; internal set; } public string WarningText { get; internal set; }
    }
    public sealed class ColonyUiSiteStatus
    {
        public string SiteName { get; internal set; } public string SiteId { get; internal set; }
        public DelegatedOperatingModeLabel Mode { get; internal set; } public string CurrentModeText { get; internal set; }
        public string PhysicalSourceText { get; internal set; } public string NextStepText { get; internal set; }
    }
    public sealed class ColonyUiRouteSummary
    {
        public string RouteId { get; internal set; } public string PhysicalSourceText { get; internal set; }
        public string DestinationSiteId { get; internal set; } public string ItemName { get; internal set; }
        public string StatusText { get; internal set; } public int Capacity { get; internal set; }
    }
    public sealed class ColonyUiRescueSummary
    {
        public string HandoverId { get; internal set; } public string SiteId { get; internal set; }
        public string ResidentName { get; internal set; } public string PhysicalSourceText { get; internal set; }
        public string StatusText { get; internal set; } public string NextStepText { get; internal set; }
    }
    public sealed class DelegatedColonyDashboardProjection
    {
        public ReadOnlyCollection<ColonyUiSiteStatus> SiteStatuses { get; internal set; }
        public ReadOnlyCollection<DelegatedAlertCard> AlertCards { get; internal set; }
        public ReadOnlyCollection<DelegatedAlertCard> ResupplyPriorityList { get; internal set; }
        public ReadOnlyCollection<ColonyUiRescueSummary> ActiveRescueHandovers { get; internal set; }
        public ReadOnlyCollection<ColonyUiRouteSummary> MultiSiteRouteSummaries { get; internal set; }
        public SpentWitnessRetirementSafetySummary WitnessRetirementSafety { get; internal set; }
        public string ProjectionDigest { get; internal set; }
    }
    public static class DelegatedColonyUiProjector
    {
        private static void Language(ColonyUiLanguage language) { if (!Enum.IsDefined(typeof(ColonyUiLanguage), language)) throw new ArgumentOutOfRangeException("language"); }
        private static string T(ColonyUiLanguage l, string en, string ja) { return l == ColonyUiLanguage.Japanese ? ja : en; }
        public static string CurrentMode(DelegatedOperatingModeLabel mode, ColonyUiLanguage language)
        {
            Language(language);
            switch (mode) {
                case DelegatedOperatingModeLabel.FrozenCustody: return T(language, "Frozen custody", "凍結保管");
                case DelegatedOperatingModeLabel.RationAccountingOnly: return T(language, "Ration accounting only; stopping accounting does not safely pause life", "食料会計のみ。会計の停止は生活の安全な停止ではありません");
                case DelegatedOperatingModeLabel.DelegatedLifeActive: return T(language, "Delegated life active (supported activities only)", "生活委任中（対応済みの活動のみ）");
                case DelegatedOperatingModeLabel.SuspendedShortage: return T(language, "Work suspended due to shortage; life is not safely paused", "不足により作業停止中。生活が安全に停止したわけではありません");
                case DelegatedOperatingModeLabel.FaultedRecoveryRequired: return T(language, "Recovery required", "復旧が必要");
                default: throw new ArgumentOutOfRangeException("mode");
            }
        }
        public static string PhysicalSource(ColonyPhysicalSourceKind kind, string name, ColonyUiLanguage language)
        {
            Language(language); if (!Enum.IsDefined(typeof(ColonyPhysicalSourceKind), kind)) throw new ArgumentOutOfRangeException("kind");
            if (kind == ColonyPhysicalSourceKind.Unknown) return T(language, "Physical source not confirmed; check actual stock", "実物の供給元は未確認です。現物を確認してください");
            if (String.IsNullOrWhiteSpace(name)) throw new ArgumentException("Physical source name is required.");
            if (kind == ColonyPhysicalSourceKind.OriginalCaravan) return T(language, "Original caravan: ", "元キャラバン：") + name;
            if (kind == ColonyPhysicalSourceKind.SharedWarehouse) return T(language, "Shared warehouse: ", "共有倉庫：") + name;
            return T(language, "Scheduled route (planned, not stock): ", "定期便（予定であり在庫ではありません）：") + name;
        }
        private static string Action(ColonyQuickActionKind action, ColonyUiLanguage l)
        {
            switch (action) {
                case ColonyQuickActionKind.Resupply: return T(l, "Resupply from confirmed physical stock", "確認済みの現物から補給する");
                case ColonyQuickActionKind.RecoverPendingProof: return T(l, "Recover the pending operation and proof", "未完了の操作と証拠を復旧する");
                case ColonyQuickActionKind.RescueOrReturnResident: return T(l, "Rescue or return the resident", "住民を救援または返還する");
                case ColonyQuickActionKind.ProvideMedicalCare: return T(l, "Provide medical care", "医療を提供する");
                default: return T(l, "Resume maintenance after checking the situation", "状況を確認して維持を再開する");
            }
        }
        private static ColonyQuickActionKind AlertAction(LifeRecommendedAction a)
        {
            switch (a) { case LifeRecommendedAction.SupplyFood: return ColonyQuickActionKind.Resupply; case LifeRecommendedAction.ResumePending: return ColonyQuickActionKind.RecoverPendingProof; case LifeRecommendedAction.RescueOrReturn: return ColonyQuickActionKind.RescueOrReturnResident; case LifeRecommendedAction.ProvideMedicalCare: return ColonyQuickActionKind.ProvideMedicalCare; case LifeRecommendedAction.None: return ColonyQuickActionKind.ResumeMaintenance; default: throw new ArgumentOutOfRangeException("a"); }
        }
        public static string ResupplyBlockingReason(string code, ColonyUiLanguage language)
        {
            Language(language); if (String.IsNullOrWhiteSpace(code)) throw new ArgumentException("Reason code is required.");
            switch (code) {
                case "WorldUnavailable": case "Unlocated": return T(language,"The site is unavailable. Check the world and site.","拠点を確認できません。ワールドと拠点を確認してください。");
                case "ResidentUnavailable": return T(language,"Select a resident in custody at this site.","この拠点で保管中の住民を選んでください。");
                case "NotOriginalCaravan": return T(language,"Choose the resident's original caravan.","住民の元キャラバンを選んでください。");
                case "CityLocked": case "RecipientTransportReserved": case "RecipientPendingCustody": case "RecipientPendingRations": case "SourceNativeCustodyReserved": case "SourceTransportReserved": case "SourcePendingRations": return T(language,"Finish or recover the conflicting operation first.","競合する操作を先に完了または復旧してください。");
                case "SourceIneligible": return T(language,"Choose an eligible member of the original caravan.","元キャラバンの適格な仲間を選んでください。");
                case "HistoricalCargo": case "HistoricalJourneySupply": case "RecipientHistoricalCargo": case "RecipientHistoricalJourneySupply": return T(language,"Review the recorded transport history first.","先に輸送履歴を確認してください。");
                default: return T(language,"Supply is blocked. Check the resident, caravan, food and unfinished operations.","補給できません。住民、キャラバン、食料、未完了の操作を確認してください。");
            }
        }
        public static ReadOnlyCollection<RescueEligibilityChecklistItem> ProjectRescueChecklist(RescueEligibilityReport report, ColonyUiLanguage language)
        {
            Language(language); if (report == null) throw new ArgumentNullException("report");
            HashSet<RescueEligibilityFailure> failures = new HashSet<RescueEligibilityFailure>();
            foreach (RescueEligibilityFailure f in report.Failures) { if (f == RescueEligibilityFailure.None || !Enum.IsDefined(typeof(RescueEligibilityFailure), f) || !failures.Add(f)) throw new ArgumentException("Invalid rescue report."); }
            List<RescueEligibilityChecklistItem> result = new List<RescueEligibilityChecklistItem>();
            foreach (RescueEligibilityFailure f in Enum.GetValues(typeof(RescueEligibilityFailure))) {
                if (f == RescueEligibilityFailure.None) continue;
                string en, ja, nextEn, nextJa;
                switch (f) {
                    case RescueEligibilityFailure.OriginalCaravanStillReachable: en="Original caravan loss confirmed"; ja="元キャラバンの喪失確認"; nextEn="Confirm and record the matching loss, or return to the original caravan."; nextJa="該当する喪失を確認・記録するか、元キャラバンへ返還してください。"; break;
                    case RescueEligibilityFailure.DifferentTile: en="Same location"; ja="同じ地点"; nextEn="Move the rescue caravan to the resident's tile."; nextJa="救援キャラバンを住民と同じ地点へ移動してください。"; break;
                    case RescueEligibilityFailure.RescueCaravanMoving: en="Caravan stopped"; ja="キャラバンの停止"; nextEn="Stop the rescue caravan."; nextJa="救援キャラバンを停止してください。"; break;
                    case RescueEligibilityFailure.NotPlayerOwned: en="Player-owned caravan"; ja="自勢力のキャラバン"; nextEn="Choose your own caravan."; nextJa="自勢力のキャラバンを選んでください。"; break;
                    case RescueEligibilityFailure.MissingHumanEscort: en="Human escort"; ja="人間の護衛"; nextEn="Add a human escort."; nextJa="人間の護衛を加えてください。"; break;
                    case RescueEligibilityFailure.InsufficientCarryCapacity: en="Enough carrying capacity"; ja="十分な積載余力"; nextEn="Free capacity or choose a larger caravan."; nextJa="積載余力を確保するか、より大きなキャラバンを選んでください。"; break;
                    case RescueEligibilityFailure.ExceedsPassengerLimit: en="Passenger space"; ja="乗員の空き"; nextEn="Free a passenger slot."; nextJa="乗員枠を空けてください。"; break;
                    case RescueEligibilityFailure.ActiveLockConflict: en="No conflicting operation"; ja="競合する操作がない"; nextEn="Finish or recover conflicting operations first."; nextJa="競合する操作を先に完了または復旧してください。"; break;
                    case RescueEligibilityFailure.ResidentAlreadyHandedOver: en="Resident still in custody"; ja="住民が保管中"; nextEn="Check the completed handover or return."; nextJa="完了済みの引渡しまたは返還を確認してください。"; break;
                    case RescueEligibilityFailure.CorpseFlagMismatch: en="Transfer matches resident status"; ja="状態に合った移送"; nextEn="Choose the correct living or deceased transfer."; nextJa="生存者または遺体に合った移送を選んでください。"; break;
                    case RescueEligibilityFailure.RescueCaravanSameAsOriginal: en="Alternate rescue caravan"; ja="別の救援キャラバン"; nextEn="Choose a different caravan."; nextJa="別のキャラバンを選んでください。"; break;
                    case RescueEligibilityFailure.InvalidArgument: en="Required information available"; ja="必要情報の確認"; nextEn="Select a resident and a rescue caravan."; nextJa="住民と救援キャラバンを選んでください。"; break;
                    case RescueEligibilityFailure.EngineFaulted: en="Rescue records healthy"; ja="救援記録の健全性"; nextEn="Recover the rescue records before continuing."; nextJa="続行前に救援記録を復旧してください。"; break;
                    default: throw new ArgumentException("Unknown rescue requirement.");
                }
                bool evaluated = !failures.Contains(RescueEligibilityFailure.InvalidArgument) || f == RescueEligibilityFailure.InvalidArgument || f == RescueEligibilityFailure.EngineFaulted;
                bool pass = evaluated && !failures.Contains(f); result.Add(new RescueEligibilityChecklistItem { Failure=f, Pass=pass, Evaluated=evaluated, RequirementTitle=T(language,en,ja), ReasonText=!evaluated ? T(language,"Not checked yet.","まだ確認できません。") : pass ? T(language,"Requirement met.","条件を満たしています。") : T(language,"Requirement not met.","条件を満たしていません。"), NextStepText=!evaluated ? T(language,"Select a resident and rescue caravan first.","先に住民と救援キャラバンを選んでください。") : pass ? T(language,"No action needed.","操作は不要です。") : T(language,nextEn,nextJa) });
            }
            return result.AsReadOnly();
        }
        public static SpentWitnessRetirementSafetySummary ProjectRetirementSafety(SpentWitnessRetirementEngine engine, SpentWitnessConservationReport report, ColonyUiLanguage language)
        {
            Language(language); if (engine == null) throw new ArgumentNullException("engine"); if (report == null) throw new ArgumentNullException("report");
            if (report.UnresolvedStillPresentInHolder == null || report.Violations == null || report.LiveCount < 0 || report.AppliedPendingCommitCount < 0 || report.CertifiedDisposedCount < 0 || report.UnresolvedCount < 0) throw new ArgumentException("Incomplete conservation report.");
            int live=0, pendingCount=0, disposed=0, unresolvedCount=0;
            foreach (SpentFoodWitnessEntry witness in engine.Witnesses) {
                if (witness.SourceStage != SpentWitnessSourceStage.Committed || !witness.SecondProofCommitted || !witness.OwnedByCoreHolder) continue;
                switch (engine.GetDisposition(witness.WitnessRowId)) {
                    case SpentWitnessDisposition.Live: live=checked(live+witness.Count); break;
                    case SpentWitnessDisposition.AppliedPendingCommit: pendingCount=checked(pendingCount+witness.Count); break;
                    case SpentWitnessDisposition.CertifiedDisposed: disposed=checked(disposed+witness.Count); break;
                    case SpentWitnessDisposition.Unresolved: unresolvedCount=checked(unresolvedCount+witness.Count); break;
                    default: throw new ArgumentException("Invalid witness disposition.");
                }
            }
            if (live != report.LiveCount || pendingCount != report.AppliedPendingCommitCount || disposed != report.CertifiedDisposedCount || unresolvedCount != report.UnresolvedCount) throw new ArgumentException("Conservation report does not match the engine.");
            bool unresolved = report.UnresolvedCount > 0 || report.UnresolvedStillPresentInHolder.Count > 0;
            bool pending = report.AppliedPendingCommitCount > 0; bool prepared = false;
            foreach (RetirementBatchRecord batch in engine.Batches) if (batch.Phase == RetirementBatchPhase.Prepared || batch.Phase == RetirementBatchPhase.Applied || batch.Phase == RetirementBatchPhase.HeldUnresolved) prepared = true;
            bool eligible = engine.SelectEligibleLiveWitnessIds(1).Count > 0;
            string reason = engine.IsFaulted || !report.IsBalanced ? T(language,"Records need recovery or conservation review.","記録の復旧または保存数の確認が必要です。") : unresolved ? T(language,"Resolve held witnesses before preparing another batch.","次のバッチの準備前に未解決の証拠を解決してください。") : pending || prepared ? T(language,"Finish the existing batch first.","既存のバッチを先に完了してください。") : engine.SchemaVersion != CoreSchemaMigrationVersion.Core8Retirement ? T(language,"Retirement records require migration.","廃棄記録の移行が必要です。") : !eligible ? T(language,"No eligible live witnesses are available.","対象にできる保管中の証拠がありません。") : String.Empty;
            return new SpentWitnessRetirementSafetySummary { LiveCount=report.LiveCount, PendingCommitCount=report.AppliedPendingCommitCount, CertifiedDisposedCount=report.CertifiedDisposedCount, UnresolvedCount=report.UnresolvedCount, UnresolvedStillPresentCount=report.UnresolvedStillPresentInHolder.Count, CanPrepareNewBatch=reason.Length==0, BlockingReason=reason, WarningText=unresolved ? T(language,"Warning: unresolved witnesses may still exist in the holder. Investigate before disposal.","警告：未解決の証拠が保管場所に残っている可能性があります。廃棄前に調査してください。") : String.Empty };
        }
        public static DelegatedColonyDashboardProjection ProjectDashboard(IEnumerable<ColonyUiSiteInput> sites, MultiSiteLogisticsPlannerEngine logistics, IEnumerable<DelegatedRescueHandoverEngine> rescues, SpentWitnessRetirementEngine retirement, SpentWitnessConservationReport conservation, long currentTick, ColonyUiLanguage language)
        {
            Language(language); if (sites == null || logistics == null || rescues == null || retirement == null || conservation == null) throw new ArgumentNullException("dashboard input"); if (currentTick < 0) throw new ArgumentOutOfRangeException("currentTick");
            List<ColonyUiSiteStatus> statuses = new List<ColonyUiSiteStatus>(); List<DelegatedAlertCard> alerts = new List<DelegatedAlertCard>(); List<DelegatedAlertCard> priorities = new List<DelegatedAlertCard>(); HashSet<string> siteIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (ColonyUiSiteInput site in sites) {
                if (site == null || !siteIds.Add(site.Coordinator.LifeEngine.SiteId)) throw new ArgumentException("Missing or duplicate site.");
                if (site.Coordinator.LifeEngine.ScopeId != logistics.ScopeId || retirement.ScopeId != logistics.ScopeId) throw new ArgumentException("Scope mismatch.");
                DelegatedOperatingModeLabel mode = site.Coordinator.LifeEngine.IsFaulted || site.Coordinator.DeliveryJournal.IsFaulted || logistics.IsFaulted ? DelegatedOperatingModeLabel.FaultedRecoveryRequired : site.Mode;
                string modeText=CurrentMode(mode,language), source=PhysicalSource(site.SourceKind,site.SourceName,language);
                ColonyQuickActionKind defaultAction=mode == DelegatedOperatingModeLabel.FaultedRecoveryRequired ? ColonyQuickActionKind.RecoverPendingProof : mode == DelegatedOperatingModeLabel.SuspendedShortage ? ColonyQuickActionKind.Resupply : ColonyQuickActionKind.ResumeMaintenance;
                statuses.Add(new ColonyUiSiteStatus { SiteId=site.Coordinator.LifeEngine.SiteId, SiteName=site.SiteName, Mode=mode, CurrentModeText=modeText, PhysicalSourceText=source, NextStepText=Action(defaultAction,language) });
                Dictionary<string,DelegatedAlertCard> grouped = new Dictionary<string,DelegatedAlertCard>(StringComparer.Ordinal);
                foreach (LifeAlertSnapshot a in site.Coordinator.LifeEngine.ReadAlerts()) {
                    if (a == null || a.SiteId != site.Coordinator.LifeEngine.SiteId || String.IsNullOrWhiteSpace(a.EntityId) || Single.IsNaN(a.RemainingFoodDays) || Single.IsInfinity(a.RemainingFoodDays) || a.RemainingFoodDays < 0 || a.AggregatedOccurrences < 1 || !Enum.IsDefined(typeof(LifeAlertSeverity),a.Severity)) throw new ArgumentException("Invalid alert.");
                    ColonyQuickActionKind action=AlertAction(a.RecommendedAction); string key=a.EntityId.Length.ToString(CultureInfo.InvariantCulture)+":"+a.EntityId+a.ReasonCode.Length.ToString(CultureInfo.InvariantCulture)+":"+a.ReasonCode;
                    DelegatedAlertCard card;
                    if (grouped.TryGetValue(key,out card)) { card.AggregatedCount=checked(card.AggregatedCount+a.AggregatedOccurrences); if (a.RemainingFoodDays < card.Days) { card.Days=a.RemainingFoodDays; card.RemainingFoodDaysText=a.RemainingFoodDays.ToString("0.##",CultureInfo.InvariantCulture)+T(language," days of food remaining","日分の食料が残っています"); } if (a.Severity > card.Severity || (a.Severity == card.Severity && action < card.QuickActionKinds[0])) { card.Severity=a.Severity; card.SeverityLabel=a.Severity==LifeAlertSeverity.Critical ? T(language,"Critical","危険") : a.Severity==LifeAlertSeverity.Warning ? T(language,"Warning","注意") : T(language,"Information","情報"); card.NextStepText=Action(action,language); card.QuickActionKinds=new List<ColonyQuickActionKind> { action }.AsReadOnly(); } continue; }
                    string severity=a.Severity==LifeAlertSeverity.Critical ? T(language,"Critical","危険") : a.Severity==LifeAlertSeverity.Warning ? T(language,"Warning","注意") : T(language,"Information","情報");
                    card=new DelegatedAlertCard { SiteName=site.SiteName, ResidentName=a.ResidentName, SeverityLabel=severity, RemainingFoodDaysText=a.RemainingFoodDays.ToString("0.##",CultureInfo.InvariantCulture)+T(language," days of food remaining","日分の食料が残っています"), CurrentModeText=modeText, PhysicalSourceText=source, NextStepText=Action(action,language), QuickActionKinds=new List<ColonyQuickActionKind> { action }.AsReadOnly(), AggregatedCount=a.AggregatedOccurrences, SortKey=key, Days=a.RemainingFoodDays, Severity=a.Severity };
                    grouped.Add(key,card); alerts.Add(card); if (a.ReasonCode=="FoodShortage") priorities.Add(card);
                }
            }
            statuses.Sort(delegate(ColonyUiSiteStatus a,ColonyUiSiteStatus b){return StringComparer.Ordinal.Compare(a.SiteId,b.SiteId);});
            List<ColonyUiRouteSummary> routes=new List<ColonyUiRouteSummary>();
            if (!logistics.IsFaulted) foreach (ScheduledRouteSnapshot route in logistics.ReadRoutes()) routes.Add(new ColonyUiRouteSummary { RouteId=route.RouteId, PhysicalSourceText=PhysicalSource(ColonyPhysicalSourceKind.ScheduledRoute,route.RouteId+" / "+route.SourceSiteId,language), DestinationSiteId=route.DestinationSiteId, ItemName=route.ItemDefName, Capacity=route.CapacityLimit, StatusText=!route.Enabled ? T(language,"Disabled","無効") : currentTick < route.DisruptedUntilTick ? T(language,"Disrupted","運行中断") : T(language,"Scheduled; delivery is not confirmed","運行予定。配達は未確認") });
            routes.Sort(delegate(ColonyUiRouteSummary a,ColonyUiRouteSummary b){return StringComparer.Ordinal.Compare(a.RouteId,b.RouteId);});
            List<ColonyUiRescueSummary> active=new List<ColonyUiRescueSummary>(); HashSet<string> rescueSites=new HashSet<string>(StringComparer.Ordinal);
            foreach (DelegatedRescueHandoverEngine rescue in rescues) {
                if (rescue == null || rescue.ScopeId != logistics.ScopeId || !rescueSites.Add(rescue.SiteId)) throw new ArgumentException("Invalid rescue engine.");
                foreach (RescueHandoverRecord h in rescue.Handovers) if (h.Phase==RescueHandoverPhase.Prepared || h.Phase==RescueHandoverPhase.Applied || h.Phase==RescueHandoverPhase.Unresolved) {
                    ImmutableCustodyReceipt receipt=rescue.GetReceipt(h.Manifest.OriginalStoreReceiptId);
                    active.Add(new ColonyUiRescueSummary { HandoverId=h.Manifest.HandoverId, SiteId=rescue.SiteId, ResidentName=receipt.DisplayName, PhysicalSourceText=PhysicalSource(ColonyPhysicalSourceKind.OriginalCaravan,h.Manifest.OriginalCaravanId,language), StatusText=h.Phase==RescueHandoverPhase.Unresolved ? T(language,"Recovery required","復旧が必要") : h.Phase==RescueHandoverPhase.Applied ? T(language,"Applied; confirmation pending","移送済み、確定待ち") : T(language,"Prepared","準備済み"), NextStepText=Action(h.Phase==RescueHandoverPhase.Prepared ? ColonyQuickActionKind.RescueOrReturnResident : ColonyQuickActionKind.RecoverPendingProof,language) });
                }
            }
            active.Sort(delegate(ColonyUiRescueSummary a,ColonyUiRescueSummary b){int c=StringComparer.Ordinal.Compare(a.SiteId,b.SiteId);return c!=0?c:StringComparer.Ordinal.Compare(a.HandoverId,b.HandoverId);});
            Comparison<DelegatedAlertCard> compare=delegate(DelegatedAlertCard a,DelegatedAlertCard b){int c=StringComparer.Ordinal.Compare(a.SiteName,b.SiteName);if(c!=0)return c;c=StringComparer.Ordinal.Compare(a.ResidentName,b.ResidentName);if(c!=0)return c;return StringComparer.Ordinal.Compare(a.SortKey,b.SortKey);}; alerts.Sort(compare); priorities.Sort(delegate(DelegatedAlertCard a,DelegatedAlertCard b){int c=b.Severity.CompareTo(a.Severity);if(c!=0)return c;c=a.Days.CompareTo(b.Days);return c!=0?c:compare(a,b);});
            SpentWitnessRetirementSafetySummary safety=ProjectRetirementSafety(retirement,conservation,language);
            List<string> fields=new List<string>(); fields.Add("ColonyDashboardV1"); fields.Add(((int)language).ToString(CultureInfo.InvariantCulture));
            foreach(ColonyUiSiteStatus s in statuses) { fields.Add(s.SiteId);fields.Add(s.SiteName);fields.Add(s.CurrentModeText);fields.Add(s.PhysicalSourceText);fields.Add(s.NextStepText); }
            foreach(DelegatedAlertCard a in alerts) { fields.Add(a.SiteName);fields.Add(a.ResidentName);fields.Add(a.SeverityLabel);fields.Add(a.RemainingFoodDaysText);fields.Add(a.CurrentModeText);fields.Add(a.PhysicalSourceText);fields.Add(a.NextStepText);fields.Add(a.AggregatedCount.ToString(CultureInfo.InvariantCulture)); }
            foreach(DelegatedAlertCard a in priorities) { fields.Add(a.SiteName); fields.Add(a.SortKey); }
            foreach(ColonyUiRouteSummary x in routes) { fields.Add(x.RouteId);fields.Add(x.PhysicalSourceText);fields.Add(x.DestinationSiteId);fields.Add(x.ItemName);fields.Add(x.StatusText);fields.Add(x.Capacity.ToString(CultureInfo.InvariantCulture)); }
            foreach(ColonyUiRescueSummary x in active) { fields.Add(x.HandoverId);fields.Add(x.SiteId);fields.Add(x.ResidentName);fields.Add(x.PhysicalSourceText);fields.Add(x.StatusText);fields.Add(x.NextStepText); }
            fields.Add(safety.LiveCount.ToString(CultureInfo.InvariantCulture));fields.Add(safety.PendingCommitCount.ToString(CultureInfo.InvariantCulture));fields.Add(safety.CertifiedDisposedCount.ToString(CultureInfo.InvariantCulture));fields.Add(safety.UnresolvedCount.ToString(CultureInfo.InvariantCulture));fields.Add(safety.UnresolvedStillPresentCount.ToString(CultureInfo.InvariantCulture));fields.Add(safety.CanPrepareNewBatch?"1":"0");fields.Add(safety.BlockingReason);fields.Add(safety.WarningText);
            StringBuilder buffer=new StringBuilder(); foreach(string field in fields) { string value=field ?? String.Empty; buffer.Append(value.Length.ToString(CultureInfo.InvariantCulture));buffer.Append(':');buffer.Append(value); }
            string digest; using(SHA256 sha=SHA256.Create()) { byte[] bytes=sha.ComputeHash(Encoding.UTF8.GetBytes(buffer.ToString())); StringBuilder hex=new StringBuilder(); foreach(byte b in bytes) hex.Append(b.ToString("x2",CultureInfo.InvariantCulture));digest=hex.ToString(); }
            return new DelegatedColonyDashboardProjection { SiteStatuses=statuses.AsReadOnly(), AlertCards=alerts.AsReadOnly(), ResupplyPriorityList=priorities.AsReadOnly(), ActiveRescueHandovers=active.AsReadOnly(), MultiSiteRouteSummaries=routes.AsReadOnly(), WitnessRetirementSafety=safety, ProjectionDigest=digest };
        }
    }
}
