using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using UnityEngine;
using Verse;
using K = Inheritance.Core.HubKey;

namespace Inheritance.Colony
{
    // World receives this interface through the existing Core window factory.
    public sealed class RimWorld17DelegatedDashboardWindow : Window, IHubOutposts
    {
        private DelegatedColonyDashboardProjection projection;
        private readonly IEnumerable<RescueEligibilityChecklistItem> checklist;
        public RimWorld17DelegatedDashboardWindow(DelegatedColonyDashboardProjection projection)
            : this(projection, null, ColonyUiLanguage.Japanese) { }
        public RimWorld17DelegatedDashboardWindow(DelegatedColonyDashboardProjection projection,
            IEnumerable<RescueEligibilityChecklistItem> checklist, ColonyUiLanguage language)
        { this.projection = projection; this.checklist = checklist; doCloseX = true; }

        private RimWorld17HubView view;
        private HubNavigation nav;
        public override Vector2 InitialSize { get { return WindowUi.Size(980, 650); } }
        public override void DoWindowContents(Rect rect)
        {
            if (view == null)
            {
                view = new RimWorld17HubView();
                nav = new HubNavigation(K.Sites, true);
            }
            var frame = new HubFrame(nav, Prefs.DevMode, RimWorld17HubView.Translate);
            frame.Badges[0] = AlertCount;
            frame.Card(nav.Page);
            foreach (K key in HubNavigation.Links(nav.Page, frame.Dev, false, false))
                frame.Button(key, delegate { Open(key); });
            Populate(frame);
            if (view.Draw(rect, doCloseButton, frame)) projection = RimWorld17LiveColonyBridge.BuildLiveProjection();
        }

        public int AlertCount
        {
            get
            {
                int n = projection == null || projection.AlertCards == null ? 0 : projection.AlertCards.Count;
                var crises = RimWorld17DelegatedRosterAndCrisisController.Current;
                return n + (crises == null ? 0 : crises.GetActiveCrises().Count);
            }
        }

        private static void Report(string message)
        { Messages.Message(message, MessageTypeDefOf.NeutralEvent, false); }

        public void Open(K key)
        {
            ColonyService service = ColonyMod.Current;
            if (service == null || Find.WindowStack == null) { Report(RimWorld17HubView.Translate(K.NoColony)); return; }
            Window window = null;
            switch (key)
            {
                case K.ColonyOverview: window = new ColonyOverview(service); break;
                case K.DelegatedMaintenance: window = new DelegatedMaintenanceWindow(service); break;
                case K.DelegatedCustody: window = new DelegatedCustodyWindow(service); break;
                case K.DelegatedRosterAndCrisis: window = new RimWorld17DelegatedRosterAndCrisisWindow(); break;
                case K.DelegatedMedicalTriage: window = new RimWorld17DelegatedMedicalTriageWindow(); break;
                case K.DelegatedFacilityUpgrade: window = new RimWorld17DelegatedFacilityUpgradeWindow(); break;
                case K.CaravanLogisticsPlanner: window = new RimWorld17CaravanLogisticsPlannerWindow(); break;
            }
            if (window != null) Find.WindowStack.Add(window);
        }

        private static K Stage(string status)
        {
            switch (status)
            {
                case "Planning": return K.Planning;
                case "Reserved": return K.Reserved;
                case "Departing": return K.Departing;
                case "InTransit": return K.InTransit;
                case "Arriving": return K.Arriving;
                case "Cancelling": return K.Cancelling;
                case "Armed": return K.Armed;
                default: return K.Review;
            }
        }

        private string Site(HubFrame f, string name)
        {
            if (String.IsNullOrEmpty(name)) return f.T(K.Outpost);
            if (projection.SiteStatuses != null)
                foreach (var site in projection.SiteStatuses)
                    if (site != null && name == site.SiteName)
                        return name.StartsWith("Delegated Base ", StringComparison.Ordinal)
                            ? f.T(K.Outpost) + " " + name.Substring(15) : name;
            return f.T(K.Outpost);
        }

        public int SiteCount { get { return projection == null || projection.SiteStatuses == null ? 0 : projection.SiteStatuses.Count; } }

        public void Populate(HubFrame f) { Populate(f, f.Nav.Page); }

        public void Populate(HubFrame f, K page)
        {
            if (page == K.Food)
            {
                Map home = Find.CurrentMap;
                if (home == null || !home.IsPlayerHome) home = Find.AnyPlayerHomeMap;
                var bridge = home == null ? null : home.GetComponent<RimWorld17ColonySpoilageForecastBridge>();
                var stock = bridge == null ? null : bridge.Forecast;
                if (stock == null) { f.Note(K.NoData); return; }
                f.Start(stock.EmergencyRationTriggered, K.Forecast, f.T(K.Forecast, stock.ForecastDays));
                f.Line(K.Stock, f.T(K.Stock, stock.SafeDays, stock.SpoiledQuantity.ToString("0.##")), null,
                    (float)stock.SafeDays / Math.Max(1, stock.ForecastDays));
                return;
            }
            if (ColonyMod.Current == null || projection == null) { f.Note(K.NoColony); return; }
            var logistics = RimWorld17DelegatedLogisticsRuntime.Current;
            if (page == K.Transport)
            {
                var planner = RimWorld17CaravanLogisticsPlannerController.Current;
                if (planner != null) f.Note(K.RouteCount, planner.RouteCount);
                if (projection.MultiSiteRouteSummaries != null)
                    foreach (ColonyUiRouteSummary route in projection.MultiSiteRouteSummaries)
                        if (route != null) f.Note(K.GoalText, Site(f, route.DestinationSiteId), f.T(Stage(route.StatusText)));
                if (logistics != null)
                {
                    f.Card(K.FirstBase);
                    f.Button(K.Supply, delegate { string result = logistics.DispatchRealFoodToFirstDelegatedBase(10);
                        Report(result != null && result.StartsWith("食料を入庫しました", StringComparison.Ordinal) ? f.T(K.Delivered) : result); });
                    f.Button(K.Collect, delegate { Report(logistics.CollectShipmentFromFirstDelegatedBase()); });
                }
                return;
            }
            if (projection.AlertCards != null)
                foreach (DelegatedAlertCard alert in projection.AlertCards)
                    if (alert != null)
                    {
                        f.Start(true, K.Urgent, f.T(K.GoalText, Site(f, alert.SiteName), alert.SeverityLabel));
                        f.Note(K.GoalText, alert.RemainingFoodDaysText, alert.NextStepText);
                    }
            if (page == K.Alerts) return;
            if (projection.SiteStatuses != null)
                foreach (ColonyUiSiteStatus site in projection.SiteStatuses)
                    if (site != null)
                    {
                        f.Start(false, K.Sites, Site(f, site.SiteName));
                        f.Note(K.GoalText, site.CurrentModeText, site.NextStepText);
                    }
            if (checklist != null)
                foreach (RescueEligibilityChecklistItem item in checklist)
                    if (item != null)
                    {
                        f.Card(K.Check);
                        f.Note(K.GoalText, item.RequirementTitle, f.T(item.Evaluated && item.Pass ? K.Done : K.Review));
                        f.Note(K.GoalText, item.ReasonText, item.NextStepText);
                    }
            f.Card(K.Sites);
            f.Button(K.NewBase, delegate { RimWorld17LiveColonyBridge.CreateNextDelegatedBase(); Report(f.T(K.Established)); });
            if (logistics != null)
            {
                f.Card(K.FirstBase);
                f.Button(K.Specialty, delegate { Report(logistics.CycleFirstDelegatedSpecialty()); });
            }
            if (f.Dev)
            {
                f.Card(K.Safety);
                var s = projection.WitnessRetirementSafety;
                if (s != null)
                {
                    f.Note(K.Pending, s.PendingCommitCount, s.UnresolvedCount);
                    f.Note(K.SafetyCount, s.LiveCount, s.CertifiedDisposedCount);
                    f.Note(K.Remaining, s.UnresolvedStillPresentCount);
                    f.Note(s.CanPrepareNewBatch ? K.Permit : K.Block);
                }
                f.Button(K.Register, delegate { if (Prefs.DevMode) Report(RimWorld17LiveColonyBridge.RegisterAllPlayerMaps()); });
            }
        }
    }
}
