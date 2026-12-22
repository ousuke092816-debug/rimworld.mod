using System;
using System.Collections.Generic;
using System.Globalization;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class UiWindowLayoutContractTests
    {
        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("ui-layout/" + name, test); };
            string[,] en = { { "Nations", "Cities", "Reduction Swarm and DLC" }, { "Alerts and mode", "Rescue checklist", "Witness safety" } };
            string[,] ja = { { "国家", "都市", "還元群とDLC" }, { "警告と運用", "救助の確認", "証跡の安全" } };
            for (int k = 0; k < 2; k++) for (int t = 0; t < 3; t++)
            {
                int kind = k, tab = t;
                add("title-" + k + "-" + t, delegate { PureAssert.AreEqual(en[kind, tab], UiWindowLayoutContract.TabTitle((UiDashboardKind)kind, tab, false)); PureAssert.AreEqual(ja[kind, tab], UiWindowLayoutContract.TabTitle((UiDashboardKind)kind, tab, true)); PureAssert.AreEqual(ja[kind, tab], UiWindowLayoutContract.HeaderTitle((UiDashboardKind)kind, tab, true)); PureAssert.AreEqual(en[kind, tab], UiWindowLayoutContract.HeaderTitle((UiDashboardKind)kind, tab, false)); });
                for (int d = -5; d <= 5; d++) { int delta = d; add("move-" + k + "-" + t + "-" + d, delegate { PureAssert.AreEqual((tab + delta % 3 + 3) % 3, UiWindowLayoutContract.MoveTab(tab, delta)); }); }
            }
            add("invalid-kind", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { UiWindowLayoutContract.TabTitle((UiDashboardKind)2, 0, false); }); });
            add("invalid-tab", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { UiWindowLayoutContract.TabTitle(UiDashboardKind.World, -1, false); }); });
            add("invalid-high-tab", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { UiWindowLayoutContract.TabTitle(UiDashboardKind.World, 3, false); }); });
            add("select-extremes", delegate { PureAssert.AreEqual(0, UiWindowLayoutContract.SelectTab(Int32.MinValue)); PureAssert.AreEqual(2, UiWindowLayoutContract.SelectTab(Int32.MaxValue)); PureAssert.AreEqual(1, UiWindowLayoutContract.MoveTab(0, Int32.MaxValue)); });
            string[] filters = { null, "", "  ", "alpha", "BETA", "alpha beta", " beta\tALPHA ", "gamma", "alpha gamma", "アルファ" };
            bool[] matches = { true, true, true, true, true, true, true, false, false, true };
            for (int i = 0; i < filters.Length; i++) { int j = i; add("filter-" + i, delegate { PureAssert.AreEqual(matches[j], UiWindowLayoutContract.MatchesFilter("Alpha beta アルファ", filters[j])); }); }
            add("filter-null-text", delegate { PureAssert.IsTrue(UiWindowLayoutContract.MatchesFilter(null, null)); PureAssert.IsFalse(UiWindowLayoutContract.MatchesFilter(null, "x")); });
            add("sort-ordinal", delegate { var input = new string[] { "b", null, "a", "A", "a" }; var a = UiWindowLayoutContract.Sort(input, UiSortOrder.Ascending); var d = UiWindowLayoutContract.Sort(input, UiSortOrder.Descending); string[] expected = { null, "A", "a", "a", "b" }; for (int i = 0; i < expected.Length; i++) { PureAssert.AreEqual(expected[i], a[i]); PureAssert.AreEqual(expected[i], d[4-i]); } PureAssert.AreEqual("b", input[0]); });
            add("sort-invalid", delegate { PureAssert.Throws<ArgumentNullException>(delegate { UiWindowLayoutContract.Sort(null, UiSortOrder.Ascending); }); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { UiWindowLayoutContract.Sort(new string[0], (UiSortOrder)9); }); });
            for (int count = 0; count <= 30; count++) for (int size = 1; size <= 3; size++)
            {
                int n = count, s = size; add("page-" + n + "-" + s, delegate { int pages = (n + s - 1) / s; PureAssert.AreEqual(pages, UiWindowLayoutContract.PageCount(n, s)); int last = Math.Max(0, pages - 1); PureAssert.AreEqual(last, UiWindowLayoutContract.ClampPage(Int32.MaxValue, n, s)); PureAssert.AreEqual(0, UiWindowLayoutContract.ClampPage(-1, n, s)); PureAssert.AreEqual(last * s, UiWindowLayoutContract.PageStart(Int32.MaxValue, n, s)); PureAssert.AreEqual(n - last * s, UiWindowLayoutContract.PageLength(Int32.MaxValue, n, s)); });
            }
            add("pages-large", delegate { PureAssert.AreEqual(Int32.MaxValue, UiWindowLayoutContract.PageCount(Int32.MaxValue, 1)); PureAssert.AreEqual(Int32.MaxValue - 1, UiWindowLayoutContract.PageStart(Int32.MaxValue, Int32.MaxValue, 1)); PureAssert.AreEqual(0, UiWindowLayoutContract.PageLength(0, -1, 10)); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { UiWindowLayoutContract.PageCount(1, 0); }); });
            float[] bad = { -1f, Single.NaN, Single.NegativeInfinity, Single.PositiveInfinity };
            for (int i = 0; i < bad.Length; i++) { float v = bad[i]; add("geometry-invalid-" + i, delegate { PureAssert.AreEqual(0f, UiWindowLayoutContract.ContentHeight(1, v, v, v)); PureAssert.AreEqual(0f, UiWindowLayoutContract.ClampScroll(v, 100, 20)); PureAssert.AreEqual(0f, UiWindowLayoutContract.ViewHeight(v, v)); }); }
            for (int i = 0; i <= 30; i++) { int n = i; add("height-" + n, delegate { PureAssert.AreEqual(n * 10f + Math.Max(0, n - 1) * 2f + 6f, UiWindowLayoutContract.ContentHeight(n, 10, 2, 3)); }); }
            add("height-large", delegate { PureAssert.AreEqual(Single.MaxValue, UiWindowLayoutContract.ContentHeight(Int32.MaxValue, Single.MaxValue, Single.MaxValue, Single.MaxValue)); PureAssert.AreEqual(0f, UiWindowLayoutContract.ContentHeight(-1, 10, 2, 0)); });
            add("viewport-and-clamp", delegate { PureAssert.AreEqual(100f, UiWindowLayoutContract.ViewHeight(20, 100)); PureAssert.AreEqual(100f, UiWindowLayoutContract.ViewHeight(100, 20)); PureAssert.AreEqual(80f, UiWindowLayoutContract.ClampScroll(1000, 100, 20)); PureAssert.AreEqual(12f, UiWindowLayoutContract.ClampScroll(12, 100, 20)); PureAssert.AreEqual(0f, UiWindowLayoutContract.ClampScroll(12, 20, 100)); });
            add("snapshot-culture-and-delimiters", delegate { string a = UiWindowLayoutContract.Snapshot(UiDashboardKind.World, 1, " x:2 ", UiSortOrder.Descending, 99, 17, 5); PureAssert.AreEqual("0:1:3:x:2:1:3:17:5", a); CultureInfo prior = CultureInfo.CurrentCulture; try { CultureInfo.CurrentCulture = new CultureInfo("ja-JP"); PureAssert.AreEqual(a, UiWindowLayoutContract.Snapshot(UiDashboardKind.World, 1, "x:2", UiSortOrder.Descending, 99, 17, 5)); } finally { CultureInfo.CurrentCulture = prior; } PureAssert.AreNotEqual(a, UiWindowLayoutContract.Snapshot(UiDashboardKind.Colony, 1, "x:2", UiSortOrder.Descending, 99, 17, 5)); });
        }
    }
}
