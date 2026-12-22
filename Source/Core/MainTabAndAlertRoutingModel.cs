using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace Inheritance.Core
{
    public enum RoutingPriority { Critical, High, Medium, Low }
    public enum RoutingAction { OpenResupply, OpenPendingRecovery, OpenRescueHandover, OpenWorldDiplomacy, OpenSwarmAlert, ReviewMaintenanceDays }
    public enum RoutingDashboard { World, Colony }

    // EventId identifies an active condition, not a tick or an occurrence counter.
    public sealed class RoutingAlert
    {
        public readonly string EventId, TargetId;
        public readonly RoutingPriority Priority;
        public readonly RoutingAction Action;
        public RoutingAlert(string eventId, string targetId, RoutingPriority priority, RoutingAction action)
        {
            if (String.IsNullOrWhiteSpace(eventId)) throw new ArgumentException("Event ID is required.", "eventId");
            if (String.IsNullOrWhiteSpace(targetId)) throw new ArgumentException("Target ID is required.", "targetId");
            if (!Enum.IsDefined(typeof(RoutingPriority), priority)) throw new ArgumentOutOfRangeException("priority");
            if (!Enum.IsDefined(typeof(RoutingAction), action)) throw new ArgumentOutOfRangeException("action");
            EventId = eventId; TargetId = targetId; Priority = priority; Action = action;
        }
    }

    public sealed class RoutedAlert
    {
        public readonly string TargetId;
        public readonly RoutingPriority Priority;
        public readonly RoutingAction Action;
        public readonly int Count;
        internal RoutedAlert(string targetId, RoutingPriority priority, RoutingAction action, int count)
        { TargetId = targetId; Priority = priority; Action = action; Count = count; }
    }

    public static class MainTabAndAlertRoutingModel
    {
        public static RoutingDashboard DashboardFor(RoutingAction action)
        {
            switch (action) {
                case RoutingAction.OpenResupply: case RoutingAction.OpenPendingRecovery: case RoutingAction.OpenRescueHandover:
                case RoutingAction.ReviewMaintenanceDays: return RoutingDashboard.Colony;
                case RoutingAction.OpenWorldDiplomacy: case RoutingAction.OpenSwarmAlert: return RoutingDashboard.World;
                default: throw new ArgumentOutOfRangeException("action");
            }
        }
        public static ReadOnlyCollection<RoutedAlert> Aggregate(IEnumerable<RoutingAlert> alerts)
        {
            if (alerts == null) throw new ArgumentNullException("alerts");
            Dictionary<string, RoutingAlert> unique = new Dictionary<string, RoutingAlert>(StringComparer.Ordinal);
            foreach (RoutingAlert a in alerts) {
                if (a == null) continue;
                RoutingAlert old;
                if (unique.TryGetValue(a.EventId, out old)) {
                    if (old.Action != a.Action || !String.Equals(old.TargetId, a.TargetId, StringComparison.Ordinal))
                        throw new ArgumentException("An event ID cannot identify different targets or actions.", "alerts");
                    if (a.Priority < old.Priority) unique[a.EventId] = a;
                } else unique.Add(a.EventId, a);
            }
            List<RoutedAlert> result = new List<RoutedAlert>();
            foreach (RoutingAlert a in unique.Values) {
                int index = result.FindIndex(delegate(RoutedAlert x) { return x.Action == a.Action && String.Equals(x.TargetId, a.TargetId, StringComparison.Ordinal); });
                if (index < 0) result.Add(new RoutedAlert(a.TargetId, a.Priority, a.Action, 1));
                else { RoutedAlert x = result[index]; result[index] = new RoutedAlert(x.TargetId, a.Priority < x.Priority ? a.Priority : x.Priority, x.Action, checked(x.Count + 1)); }
            }
            result.Sort(delegate(RoutedAlert a, RoutedAlert b) { int c = a.Priority.CompareTo(b.Priority); if (c != 0) return c; c = a.Action.CompareTo(b.Action); return c != 0 ? c : StringComparer.Ordinal.Compare(a.TargetId, b.TargetId); });
            return result.AsReadOnly();
        }
        public static string Title(RoutedAlert alert, bool japanese)
        {
            if (alert == null) return String.Empty;
            switch (alert.Action) {
                case RoutingAction.OpenResupply: return japanese ? "補給が必要" : "Resupply needed";
                case RoutingAction.OpenPendingRecovery: return japanese ? "未完了操作の復旧" : "Pending recovery";
                case RoutingAction.ReviewMaintenanceDays: return japanese ? "維持費の未処理日を確認" : "Review unpaid maintenance days";
                case RoutingAction.OpenRescueHandover: return japanese ? "救援・引渡し" : "Rescue handover";
                case RoutingAction.OpenWorldDiplomacy: return japanese ? "世界外交" : "World diplomacy";
                case RoutingAction.OpenSwarmAlert: return japanese ? "群体の警戒" : "Swarm alert";
                default: throw new ArgumentOutOfRangeException("alert");
            }
        }
        public static string Tooltip(RoutedAlert alert, bool japanese)
        {
            if (alert == null) return String.Empty;
            return Title(alert, japanese) + (japanese ? "\n対象：" : "\nTarget: ") + alert.TargetId + (japanese ? "\n件数：" : "\nConditions: ") + alert.Count.ToString(CultureInfo.InvariantCulture);
        }
    }
}
