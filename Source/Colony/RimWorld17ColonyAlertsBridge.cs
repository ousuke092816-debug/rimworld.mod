using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace Inheritance.Colony
{
    public sealed class RimWorld17ColonyAlertsBridge : Alert
    {
        public static Func<IEnumerable<RoutingAlert>> AlertProvider;
        public static Func<RoutingDashboard, bool> OpenDashboard;
        private bool hasCachedFrame;
        private int cachedFrame;
        private RoutedAlert cachedAlert;

        private RoutedAlert Current()
        {
            int frame = Time.frameCount;
            if (hasCachedFrame && cachedFrame == frame) return cachedAlert;
            hasCachedFrame = true;
            cachedFrame = frame;
            cachedAlert = null;
            try {
                IEnumerable<RoutingAlert> input = AlertProvider == null ? null : AlertProvider();
                if (input != null) {
                    var alerts = MainTabAndAlertRoutingModel.Aggregate(input);
                    if (alerts.Count != 0) cachedAlert = alerts[0];
                }
            } catch (Exception ex) {
                Log.ErrorOnce("[Inheritance] Alert evaluation failed: " + ex, 183720501);
            }
            return cachedAlert;
        }
        private static bool Japanese()
        { return LanguageDatabase.activeLanguage != null && LanguageDatabase.activeLanguage.folderName != null && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase); }
        public override AlertReport GetReport()
        {
            RoutedAlert alert = Current();
            if (alert == null) return AlertReport.Inactive;
            switch (alert.Priority) {
                case RoutingPriority.Critical: defaultPriority = AlertPriority.Critical; break;
                case RoutingPriority.High: defaultPriority = AlertPriority.High; break;
                case RoutingPriority.Medium: defaultPriority = AlertPriority.Medium; break;
                default: defaultPriority = AlertPriority.Medium; break;
            }
            return true;
        }
        public override string GetLabel()
        {
            RoutedAlert alert = Current();
            return alert == null ? String.Empty : MainTabAndAlertRoutingModel.Title(alert, Japanese());
        }
        public override TaggedString GetExplanation()
        {
            RoutedAlert alert = Current();
            return alert == null ? (TaggedString)String.Empty : (TaggedString)MainTabAndAlertRoutingModel.Tooltip(alert, Japanese());
        }
        protected override void OnClick()
        {
            try {
                RoutedAlert alert = Current();
                if (alert != null) {
                    RoutingDashboard dash = MainTabAndAlertRoutingModel.DashboardFor(alert.Action);
                    if (OpenDashboard != null) OpenDashboard(dash);
                    else RimWorld17CrossModBridgeHub.OpenDashboard(dash);
                }
            } catch (Exception ex) {
                Log.ErrorOnce("[Inheritance] Alert dashboard could not be opened: " + ex, 183720502);
            }
        }
    }
}

