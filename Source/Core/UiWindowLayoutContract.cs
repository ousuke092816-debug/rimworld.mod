using System;
using System.Collections.Generic;
using System.Globalization;

namespace Inheritance.Core
{
    public enum UiDashboardKind { World, Colony }
    public enum UiSortOrder { Ascending, Descending }

    // No game dependencies; indices and page numbers are zero-based.
    public static class UiWindowLayoutContract
    {
        private static readonly string[,] English = { { "Nations", "Cities", "Reduction Swarm and DLC" }, { "Alerts and mode", "Rescue checklist", "Witness safety" } };
        private static readonly string[,] Japanese = { { "国家", "都市", "還元群とDLC" }, { "警告と運用", "救助の確認", "証跡の安全" } };
        public const int TabCount = 3;
        private static int Kind(UiDashboardKind kind)
        {
            if (kind != UiDashboardKind.World && kind != UiDashboardKind.Colony) throw new ArgumentOutOfRangeException("kind");
            return (int)kind;
        }
        public static string TabTitle(UiDashboardKind kind, int tab, bool japanese)
        {
            int k = Kind(kind);
            if (tab < 0 || tab >= TabCount) throw new ArgumentOutOfRangeException("tab");
            return japanese ? Japanese[k, tab] : English[k, tab];
        }
        public static string HeaderTitle(UiDashboardKind kind, int tab, bool japanese) { return TabTitle(kind, tab, japanese); }
        public static int SelectTab(int tab) { return Math.Max(0, Math.Min(TabCount - 1, tab)); }
        public static int MoveTab(int tab, int delta)
        {
            long value = (long)SelectTab(tab) + delta;
            return (int)((value % TabCount + TabCount) % TabCount);
        }
        public static string NormalizeFilter(string filter) { return String.IsNullOrWhiteSpace(filter) ? "" : filter.Trim(); }
        // All whitespace-separated tokens must occur, independently of culture and case.
        public static bool MatchesFilter(string text, string filter)
        {
            string[] tokens = NormalizeFilter(filter).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            string value = text ?? "";
            foreach (string token in tokens) if (value.IndexOf(token, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }
        public static List<string> Sort(IEnumerable<string> values, UiSortOrder order)
        {
            if (values == null) throw new ArgumentNullException("values");
            if (order != UiSortOrder.Ascending && order != UiSortOrder.Descending) throw new ArgumentOutOfRangeException("order");
            List<string> result = new List<string>(values);
            result.Sort(delegate(string a, string b) { return order == UiSortOrder.Ascending ? StringComparer.Ordinal.Compare(a, b) : StringComparer.Ordinal.Compare(b, a); });
            return result;
        }
        private static float NonNegative(float value) { return Single.IsNaN(value) || Single.IsInfinity(value) || value < 0f ? 0f : value; }
        public static float ContentHeight(int count, float rowHeight, float spacing, float padding)
        {
            double n = Math.Max(0, count);
            double height = n * NonNegative(rowHeight) + Math.Max(0d, n - 1d) * NonNegative(spacing) + 2d * NonNegative(padding);
            return (float)Math.Min(height, Single.MaxValue);
        }
        public static float ViewHeight(float content, float viewport) { return Math.Max(NonNegative(content), NonNegative(viewport)); }
        public static float ClampScroll(float offset, float content, float viewport)
        {
            return Math.Min(NonNegative(offset), Math.Max(0f, NonNegative(content) - NonNegative(viewport)));
        }
        public static int PageCount(int count, int pageSize)
        {
            if (pageSize <= 0) throw new ArgumentOutOfRangeException("pageSize");
            return count <= 0 ? 0 : 1 + (count - 1) / pageSize;
        }
        public static int ClampPage(int page, int count, int pageSize)
        {
            int pages = PageCount(count, pageSize);
            return pages == 0 ? 0 : Math.Max(0, Math.Min(page, pages - 1));
        }
        public static int PageStart(int page, int count, int pageSize) { return ClampPage(page, count, pageSize) * pageSize; }
        public static int PageLength(int page, int count, int pageSize) { return Math.Min(pageSize, Math.Max(0, count - PageStart(page, count, pageSize))); }
        public static string Snapshot(UiDashboardKind kind, int tab, string filter, UiSortOrder order, int page, int count, int pageSize)
        {
            Kind(kind);
            if (order != UiSortOrder.Ascending && order != UiSortOrder.Descending) throw new ArgumentOutOfRangeException("order");
            string f = NormalizeFilter(filter);
            return ((int)kind).ToString(CultureInfo.InvariantCulture) + ":" + SelectTab(tab).ToString(CultureInfo.InvariantCulture) + ":" + f.Length.ToString(CultureInfo.InvariantCulture) + ":" + f + ":" + ((int)order).ToString(CultureInfo.InvariantCulture) + ":" + ClampPage(page, count, pageSize).ToString(CultureInfo.InvariantCulture) + ":" + Math.Max(0, count).ToString(CultureInfo.InvariantCulture) + ":" + pageSize.ToString(CultureInfo.InvariantCulture);
        }
    }
}
