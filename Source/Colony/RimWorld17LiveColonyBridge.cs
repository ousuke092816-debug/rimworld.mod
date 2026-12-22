using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using Inheritance.Core;
using RimWorld;
using Verse;

namespace Inheritance.Colony
{
    // Live playable RimWorld 1.7 bridge between ColonyService, RimWorld17ColonyMapHost,
    // RimWorld17ColonyAlertsBridge, and RimWorld17DelegatedDashboardWindow.
    public static class RimWorld17LiveColonyBridge
    {
        private static ColonyUiLanguage ResolveLanguage()
        {
            return LanguageDatabase.activeLanguage != null &&
                LanguageDatabase.activeLanguage.folderName != null &&
                LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase)
                ? ColonyUiLanguage.Japanese
                : ColonyUiLanguage.English;
        }

        private static string T(ColonyUiLanguage lang, string en, string ja)
        {
            return lang == ColonyUiLanguage.Japanese ? ja : en;
        }

        private static string MaintenanceStep(string problem, ColonyUiLanguage lang)
        {
            if (problem == "Pending")
                return T(lang, "Check and recover pending proof before resuming.", "保留中の証跡を確認し、復旧後に再開してください。");
            if (problem == "DayGap")
                return T(lang, "Review unpaid days before resuming. Skipped days stay unpaid.", "未処理日を確認してから再開してください。過去の分は徴収されません。");
            if (problem == "Shortage")
                return T(lang, "Check the food carried by the resident and replenish it if needed.", "住民の所持食料を確認し、不足分を補ってください。");
            return T(lang, "Check the resident and maintenance status before resuming.", "住民と維持費の状態を確認してから再開してください。");
        }

        private static bool NeedsReview(DelegatedMaintenanceSnapshot plan)
        {
            return plan.Stage == DelegatedMaintenanceStage.Held || plan.Stage == DelegatedMaintenanceStage.Stopped ||
                plan.Problem == "Pending" || plan.Problem == "DayGap" || plan.Problem == "Shortage";
        }

        public static DelegatedColonyDashboardProjection BuildLiveProjection()
        {
            ColonyUiLanguage lang = ResolveLanguage();
            ColonyService service = ColonyMod.Current;
            var sites = new List<ColonyUiSiteStatus>();
            var alerts = new List<DelegatedAlertCard>();
            var rescues = new List<ColonyUiRescueSummary>();
            var routes = new List<ColonyUiRouteSummary>();

            int pendingCount = 0;
            int liveCount = 0;

            if (service != null)
            {
                DelegatedMaintenanceSnapshot[] maint = SafeMaintenance(service);
                RationSupplyTransferSnapshot[] supplyTransfers = SafeSupplyTransfers(service);

                foreach (BaseSnapshot b in service.Bases)
                {
                    if (b == null) continue;
                    bool hasActive = false;
                    string problem = null;
                    int priority = 0;
                    foreach (DelegatedMaintenanceSnapshot plan in maint)
                    {
                        if (plan == null || plan.CityId != b.Id) continue;
                        if (plan.Stage == DelegatedMaintenanceStage.Active) hasActive = true;
                        if (!NeedsReview(plan)) continue;
                        int rank = plan.Problem == "Pending" ? 4 : plan.Problem == "DayGap" ? 3 :
                            plan.Problem == "Shortage" ? 2 : 1;
                        if (rank > priority) { priority = rank; problem = plan.Problem; }
                    }
                    DelegatedOperatingModeLabel mode = problem == "Shortage" ? DelegatedOperatingModeLabel.SuspendedShortage :
                        priority > 0 ? DelegatedOperatingModeLabel.FaultedRecoveryRequired :
                        hasActive ? DelegatedOperatingModeLabel.RationAccountingOnly : DelegatedOperatingModeLabel.FrozenCustody;

                    string sourceText = b.Mode == BaseMode.Direct
                        ? T(lang, "Direct player map (Colonists: " + b.Colonists + ", Steel: " + b.PhysicalSteel + ")", "直接拠点マップ（入植者：" + b.Colonists + "／スチール：" + b.PhysicalSteel + "）")
                        : T(lang, "Delegated ledger site", "委任台帳拠点");

                    string nextStep = priority > 0
                        ? MaintenanceStep(problem, lang)
                        : b.Mode == BaseMode.Direct
                            ? T(lang, "Use Transport or Custody to supply delegated bases.", "実物輸送または保管から委任拠点へ補給できます。")
                            : T(lang, "Assign residents or deliver supplies via Transport.", "輸送・保管から住民配置や補給を行えます。");

                    sites.Add(new ColonyUiSiteStatus
                    {
                        SiteId = b.Id,
                        SiteName = b.Name,
                        Mode = mode,
                        CurrentModeText = DelegatedColonyUiProjector.CurrentMode(mode, lang),
                        PhysicalSourceText = sourceText,
                        NextStepText = nextStep
                    });
                }

                foreach (DelegatedMaintenanceSnapshot m in maint)
                {
                    if (m == null) continue;
                    liveCount++;
                    if (!NeedsReview(m)) continue;
                    bool shortage = m.Problem == "Shortage";
                    bool pending = m.Problem == "Pending";
                    if (pending) pendingCount++;
                    double days = m.DailyDemand > 0f && m.AvailableNutrition >= 0f && !Single.IsInfinity(m.DailyDemand)
                        ? (double)m.AvailableNutrition / m.DailyDemand : -1d;
                    string daysText = days >= 0d && !Double.IsInfinity(days)
                        ? days.ToString("0.0", CultureInfo.InvariantCulture) + T(lang, " days", " 日分")
                        : T(lang, "Unknown", "不明");
                    var quickActions = new List<ColonyQuickActionKind>();
                    if (shortage) quickActions.Add(ColonyQuickActionKind.Resupply);
                    if (pending) quickActions.Add(ColonyQuickActionKind.RecoverPendingProof);
                    if (!pending && (m.Stage == DelegatedMaintenanceStage.Held || m.Stage == DelegatedMaintenanceStage.Stopped))
                        quickActions.Add(ColonyQuickActionKind.ResumeMaintenance);

                    alerts.Add(new DelegatedAlertCard
                    {
                        SiteName = ResolveBaseName(service, m.CityId),
                        ResidentName = String.IsNullOrEmpty(m.Name) ? m.EntityId : m.Name,
                        SeverityLabel = shortage ? T(lang, "Critical", "危険") : T(lang, "Warning", "警戒"),
                        RemainingFoodDaysText = daysText,
                        CurrentModeText = DelegatedColonyUiProjector.CurrentMode(shortage ? DelegatedOperatingModeLabel.SuspendedShortage : DelegatedOperatingModeLabel.FaultedRecoveryRequired, lang),
                        PhysicalSourceText = T(lang, "Food carried by the resident", "住民の所持食料"),
                        NextStepText = MaintenanceStep(m.Problem, lang),
                        QuickActionKinds = quickActions.AsReadOnly(),
                        AggregatedCount = 1
                    });
                }

                foreach (TransportSnapshot t in service.Transports)
                {
                    if (t == null || t.Stage == TransportStage.Arrived || t.Stage == TransportStage.Cancelled) continue;
                    routes.Add(new ColonyUiRouteSummary
                    {
                        RouteId = t.Cause,
                        PhysicalSourceText = ResolveBaseName(service, t.SourceId),
                        DestinationSiteId = ResolveBaseName(service, t.DestinationId),
                        ItemName = "Abstract cargo",
                        StatusText = t.Stage.ToString(),
                        Capacity = (int)Math.Min(Int32.MaxValue, t.Amount)
                    });
                }

                foreach (RationSupplyTransferSnapshot st in supplyTransfers)
                {
                    if (st == null) continue;
                    if (st.ArmProofStage == OperationStage.Prepared || st.ArmProofStage == OperationStage.Applying ||
                        st.DisarmProofStage == OperationStage.Prepared || st.DisarmProofStage == OperationStage.Applying)
                        pendingCount++;
                    if (st.Stage == RationSupplyTransferStage.Armed)
                    {
                        routes.Add(new ColonyUiRouteSummary
                        {
                            RouteId = st.Id,
                            PhysicalSourceText = T(lang, "Armed supply transfer", "準備済み補給輸送"),
                            DestinationSiteId = ResolveBaseName(service, st.CityId),
                            ItemName = T(lang, "Food rations", "食料補給"),
                            StatusText = st.Stage.ToString(),
                            Capacity = 1
                        });
                    }
                }
            }

            SpentWitnessRetirementSafetySummary safety = new SpentWitnessRetirementSafetySummary
            {
                LiveCount = liveCount,
                PendingCommitCount = pendingCount,
                CertifiedDisposedCount = 0,
                UnresolvedCount = pendingCount,
                UnresolvedStillPresentCount = pendingCount,
                CanPrepareNewBatch = false,
                BlockingReason = pendingCount > 0
                    ? T(lang, "Pending operations must be resolved before witness retirement.", "保留中の操作を解決してから証跡退役を準備してください。")
                    : T(lang, "Explicit operator review is required before witness retirement.", "証跡退役には担当者の明示確認が必要です。"),
                WarningText = T(lang, "Never discard live ration witness records automatically.", "有効な食料証跡は自動廃棄されません。")
            };

            return new DelegatedColonyDashboardProjection
            {
                SiteStatuses = sites.AsReadOnly(),
                AlertCards = alerts.AsReadOnly(),
                ResupplyPriorityList = alerts.FindAll(delegate(DelegatedAlertCard card)
                {
                    return card.QuickActionKinds.Contains(ColonyQuickActionKind.Resupply);
                }).AsReadOnly(),
                ActiveRescueHandovers = rescues.AsReadOnly(),
                MultiSiteRouteSummaries = routes.AsReadOnly(),
                WitnessRetirementSafety = safety,
                ProjectionDigest = "live-" + sites.Count.ToString(CultureInfo.InvariantCulture) + "-" + alerts.Count.ToString(CultureInfo.InvariantCulture)
            };
        }

        public static IEnumerable<RoutingAlert> BuildLiveRoutingAlerts()
        {
            var result = new List<RoutingAlert>();
            ColonyService service = ColonyMod.Current;
            if (service == null) return result;

            foreach (DelegatedMaintenanceSnapshot m in SafeMaintenance(service))
            {
                if (m == null) continue;
                if (m.Problem == "DayGap")
                {
                    result.Add(new RoutingAlert("maint-days-" + m.Id, m.CityId, RoutingPriority.High, RoutingAction.ReviewMaintenanceDays));
                }
                else if (m.Problem == "Shortage")
                {
                    result.Add(new RoutingAlert("maint-shortage-" + m.Id, m.CityId, RoutingPriority.Critical, RoutingAction.OpenResupply));
                }
                else if (String.Equals(m.Problem, "Pending", StringComparison.Ordinal))
                {
                    result.Add(new RoutingAlert("maint-pending-" + m.Id, m.CityId, RoutingPriority.High, RoutingAction.OpenPendingRecovery));
                }
            }

            foreach (PhysicalTransportSnapshot p in SafePhysicalTransports(service))
            {
                if (p != null && p.Stage == PhysicalStage.NeedsAttention)
                    result.Add(new RoutingAlert("phys-attn-" + p.Cause, p.DestinationId ?? p.SourceId ?? "colony", RoutingPriority.High, RoutingAction.OpenPendingRecovery));
            }

            foreach (RationSupplyTransferSnapshot st in SafeSupplyTransfers(service))
            {
                if (st != null && st.Stage == RationSupplyTransferStage.Armed)
                    result.Add(new RoutingAlert("supply-armed-" + st.Id, st.CityId ?? "colony", RoutingPriority.Medium, RoutingAction.OpenResupply));
            }

            return result;
        }

        public static string RegisterAllPlayerMaps()
        {
            ColonyUiLanguage lang = ResolveLanguage();
            ColonyService service = ColonyMod.Current;
            if (service == null) return T(lang, "Colony service is not ready.", "拠点サービスが未初期化です。");
            int count = 0;
            if (Find.Maps != null)
            {
                foreach (Map map in Find.Maps.Where(ColonyService.IsRegisteredHome))
                {
                    service.RegisterDirectMap(map);
                    count++;
                }
            }
            return T(lang, "Registered direct player maps: " + count, "直接拠点マップを登録しました：" + count + "件");
        }

        public static string CreateNextDelegatedBase()
        {
            ColonyUiLanguage lang = ResolveLanguage();
            ColonyService service = ColonyMod.Current;
            if (service == null) return T(lang, "Colony service is not ready.", "拠点サービスが未初期化です。");
            int existing = service.Bases.Count(b => b.Mode == BaseMode.Delegated);
            int nextNum = existing + 1;
            string key = "delegated-site-" + nextNum.ToString(CultureInfo.InvariantCulture);
            string name = T(lang, "Delegated Base " + nextNum.ToString(CultureInfo.InvariantCulture), "委任拠点 " + nextNum.ToString(CultureInfo.InvariantCulture));
            string id = service.RegisterDelegatedBase(key, name);
            return T(lang, "Created delegated base: " + name + " (" + id + ")", "委任拠点を新設しました：" + name + "（" + id + "）");
        }

        // Idempotent arrival credit bridge: credits delivered rations into a delegated base's
        // abstract food ledger once per delivery cause without duplicating stock on replay.
        public static string CreditSupplyArrivalToDelegatedBase(string deliveryCause, string targetBaseId, string itemKey, long quantity)
        {
            if (String.IsNullOrWhiteSpace(deliveryCause)) throw new ArgumentException("Delivery cause is required.", "deliveryCause");
            if (String.IsNullOrWhiteSpace(targetBaseId)) throw new ArgumentException("Target base ID is required.", "targetBaseId");
            if (String.IsNullOrWhiteSpace(itemKey)) throw new ArgumentException("Item key is required.", "itemKey");
            if (quantity <= 0) throw new ArgumentOutOfRangeException("quantity");
            ColonyService service = ColonyMod.Current;
            if (service == null) throw new InvalidOperationException("Colony service is not ready.");
            return service.RegisterAbstractStock("supply-arrival/" + deliveryCause, targetBaseId, itemKey, quantity);
        }

        private static string ResolveBaseName(ColonyService service, string baseId)
        {
            if (service == null || String.IsNullOrEmpty(baseId)) return baseId ?? "";
            BaseSnapshot found = service.Bases.FirstOrDefault(b => b.Id == baseId);
            return found == null ? baseId : found.Name;
        }

        private static DelegatedMaintenanceSnapshot[] SafeMaintenance(ColonyService service)
        {
            try { return service.DelegatedMaintenance ?? new DelegatedMaintenanceSnapshot[0]; }
            catch { return new DelegatedMaintenanceSnapshot[0]; }
        }

        private static PhysicalTransportSnapshot[] SafePhysicalTransports(ColonyService service)
        {
            try { return service.PhysicalTransports.ToArray(); }
            catch { return new PhysicalTransportSnapshot[0]; }
        }

        private static RationSupplyTransferSnapshot[] SafeSupplyTransfers(ColonyService service)
        {
            try { return service.DelegatedSupplyTransfers ?? new RationSupplyTransferSnapshot[0]; }
            catch { return new RationSupplyTransferSnapshot[0]; }
        }
    }
}
