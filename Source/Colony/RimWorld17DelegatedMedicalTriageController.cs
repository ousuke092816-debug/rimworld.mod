using Inheritance.Core;
using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.Colony
{
    public enum DelegatedMedicalCaseKind { Minor, Severe, SeasonalEpidemic }
    public enum DelegatedMedicalCaseStatus { Waiting, HeldUnresolved, Treated, Evacuated }

    public sealed class DelegatedMedicalCaseRecord : IExposable
    {
        public string siteId = "";
        public string siteName = "";
        public int number;
        public DelegatedMedicalCaseKind kind;
        public DelegatedMedicalCaseStatus status;
        public void ExposeData()
        {
            Scribe_Values.Look(ref siteId, "INH_DelMed_siteId", "");
            Scribe_Values.Look(ref siteName, "INH_DelMed_siteName", "");
            Scribe_Values.Look(ref number, "INH_DelMed_number", 0);
            Scribe_Values.Look(ref kind, "INH_DelMed_kind", DelegatedMedicalCaseKind.Minor);
            Scribe_Values.Look(ref status, "INH_DelMed_status", DelegatedMedicalCaseStatus.Waiting);
        }
    }

    public sealed class RimWorld17DelegatedMedicalTriageController : WorldComponent
    {
        private List<DelegatedMedicalCaseRecord> cases = new List<DelegatedMedicalCaseRecord>();
        private List<string> history = new List<string>();
        private int sequence;
        private int cured;
        public RimWorld17DelegatedMedicalTriageController(World world) : base(world) { }
        public static RimWorld17DelegatedMedicalTriageController Current
        { get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17DelegatedMedicalTriageController>(); } }
        public IList<DelegatedMedicalCaseRecord> Cases { get { return cases.AsReadOnly(); } }
        public IList<string> History { get { return history.AsReadOnly(); } }
        public int Cured { get { return cured; } }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref cases, "INH_DelMed_cases", LookMode.Deep);
            Scribe_Collections.Look(ref history, "INH_DelMed_history", LookMode.Value);
            Scribe_Values.Look(ref sequence, "INH_DelMed_sequence", 0);
            Scribe_Values.Look(ref cured, "INH_DelMed_cured", 0);
            if (cases == null) cases = new List<DelegatedMedicalCaseRecord>();
            if (history == null) history = new List<string>();
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                cases.RemoveAll(delegate(DelegatedMedicalCaseRecord c) { return c == null; });
                history.RemoveAll(delegate(string s) { return s == null; });
                while (history.Count > 25) history.RemoveAt(0);
            }
        }
        public static int MedicineChoice(int herbal, int industrial)
        { if (industrial >= 1) return 1; if (herbal >= 2) return 2; return 0; }
        public static bool CanAdjust(DelegatedMedicalCaseStatus status)
        { return status == DelegatedMedicalCaseStatus.HeldUnresolved; }
        public static int StockCount(Map map, string defName)
        {
            return HomePayment.On(map).Count(DefDatabase<ThingDef>.GetNamedSilentFail(defName));
        }
        public bool ReceiveTestCase()
        {
            if (!Verse.Prefs.DevMode) return false;
            RimWorld17DelegatedLogisticsRuntime runtime = RimWorld17DelegatedLogisticsRuntime.Current;
            if (runtime == null) return false;
            var site = runtime.FindFirstDelegatedBase();
            if (site == null || sequence == Int32.MaxValue) return false;
            sequence++;
            DelegatedMedicalCaseRecord c = new DelegatedMedicalCaseRecord();
            c.siteId = site.Id; c.siteName = site.Name; c.number = sequence;
            c.kind = (DelegatedMedicalCaseKind)((sequence - 1) % 3);
            cases.Add(c); return true;
        }
        public bool Adjust(DelegatedMedicalCaseRecord c)
        {
            if (c == null || !cases.Contains(c) || !CanAdjust(c.status)) return false;
            c.status = DelegatedMedicalCaseStatus.Waiting; return true;
        }
        public bool Treat(DelegatedMedicalCaseRecord c)
        {
            if (c == null || !cases.Contains(c) || c.status != DelegatedMedicalCaseStatus.Waiting) return false;
            HomePayment payment = HomePayment.Current;
            Map map = payment.Home;
            int choice = MedicineChoice(StockCount(map, "MedicineHerbal"), StockCount(map, "MedicineIndustrial"));
            if (choice == 0) { c.status = DelegatedMedicalCaseStatus.HeldUnresolved; return false; }
            string defName = choice == 1 ? "MedicineIndustrial" : "MedicineHerbal";
            int left = choice == 1 ? 1 : 2;
            if (!payment.Pay(DefDatabase<ThingDef>.GetNamedSilentFail(defName), left)) return false;
            c.status = DelegatedMedicalCaseStatus.Treated;
            if (cured < Int32.MaxValue) cured++;
            history.Add("#" + c.number + " / " + c.siteName + " / " + defName);
            while (history.Count > 25) history.RemoveAt(0);
            return true;
        }
    }

    public sealed class RimWorld17DelegatedMedicalTriageWindow : Window
    {
        private int tab;
        private Vector2 scroll;
        private string feedback = "";
        public override Vector2 InitialSize { get { return WindowUi.Size(1040f, 680f); } }
        public RimWorld17DelegatedMedicalTriageWindow() { doCloseX = true; }
        private static bool Japanese
        { get { return LanguageDatabase.activeLanguage != null && LanguageDatabase.activeLanguage.folderName != null && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase); } }
        private static string T(string en, string ja) { return Japanese ? ja : en; }
        private static string Kind(DelegatedMedicalCaseKind kind)
        {
            if (kind == DelegatedMedicalCaseKind.Minor) return T("Minor injury", "軽傷");
            if (kind == DelegatedMedicalCaseKind.Severe) return T("Severe injury", "重傷");
            return T("Seasonal epidemic (isolation)", "季節疫病（隔離）");
        }
        private static string Status(DelegatedMedicalCaseStatus status)
        {
            if (status == DelegatedMedicalCaseStatus.Waiting) return T("Waiting", "待機");
            if (status == DelegatedMedicalCaseStatus.HeldUnresolved) return T("Held unresolved", "未解決で保留");
            if (status == DelegatedMedicalCaseStatus.Treated) return T("Treated", "治療済み");
            return T("Evacuated", "搬送済み");
        }
        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        public override void DoWindowContents(Rect rect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                WindowUi.Draw(rect, ref viewportScroll, 780f, 362f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect rect)
        {
            RimWorld17DelegatedMedicalTriageController controller = RimWorld17DelegatedMedicalTriageController.Current;
            if (controller == null) { WindowUi.Label(rect, T("Medical service unavailable.", "医療サービスを利用できません。")); return; }
            if (WindowUi.ButtonText(new Rect(0, 0, 220, 30), T("Cases", "待機症例"))) { tab = 0; scroll = Vector2.zero; }
            if (WindowUi.ButtonText(new Rect(225, 0, 220, 30), T("Medicine and history", "医薬品と履歴"))) { tab = 1; scroll = Vector2.zero; }
            if (Verse.Prefs.DevMode && tab == 0 && WindowUi.ButtonText(new Rect(450, 0, 250, 30), T("Receive test case", "新規症例を受信（テスト）")))
                feedback = controller.ReceiveTestCase() ? T("Case received.", "症例を受信しました。") : T("A delegated base is required.", "委任拠点が必要です。");
            WindowUi.Label(new Rect(0, 34, rect.width, 26), feedback);
            Rect outer = new Rect(0, 62, rect.width, Math.Max(0, rect.height - 62));
            float height = tab == 0 ? Math.Max(outer.height, controller.Cases.Count * 42f + 5f) : Math.Max(outer.height, controller.History.Count * 28f + 100f);
            WindowUi.BeginScrollView(outer, ref scroll, new Rect(0, 0, Math.Max(1, outer.width - 20), height));
            try
            {
                float y = 0;
                if (tab == 0)
                {
                    foreach (DelegatedMedicalCaseRecord c in controller.Cases)
                    {
                        WindowUi.Label(new Rect(0, y, outer.width - 260, 38), "#" + c.number + " " + c.siteName + " / " + Kind(c.kind) + " / " + Status(c.status));
                        if (c.status == DelegatedMedicalCaseStatus.Waiting && WindowUi.ButtonText(new Rect(outer.width - 250, y, 230, 32), T("Treat: 2 herbal or 1 medicine", "治療：薬草2または工業薬1")))
                            feedback = controller.Treat(c) ? T("Treated.", "治療しました。") : T("Insufficient available medicine; held.", "医薬品不足のため保留しました。");
                        if (c.status == DelegatedMedicalCaseStatus.HeldUnresolved && WindowUi.ButtonText(new Rect(outer.width - 250, y, 230, 32), T("Readjust / release", "再調整・予約解放")))
                        { controller.Adjust(c); feedback = T("Returned to waiting; no medicine reserved.", "待機に戻しました。医薬品の予約はありません。"); }
                        y += 42;
                    }
                }
                else
                {
                    Map map = HomePayment.Current.Home;
                    WindowUi.Label(new Rect(0, y, outer.width - 20, 28), T("Available home medicine: Herbal ", "本拠地で使用可能：薬草 ") + RimWorld17DelegatedMedicalTriageController.StockCount(map, "MedicineHerbal") + T(" / Industrial ", " / 工業薬 ") + RimWorld17DelegatedMedicalTriageController.StockCount(map, "MedicineIndustrial")); y += 28;
                    WindowUi.Label(new Rect(0, y, outer.width - 20, 28), T("Total treated: ", "累計治癒数：") + controller.Cured); y += 30;
                    WindowUi.Label(new Rect(0, y, outer.width - 20, 28), T("Treatment history (last 25)", "治療履歴（直近25件）")); y += 28;
                    for (int i = controller.History.Count - 1; i >= 0; i--) { WindowUi.Label(new Rect(0, y, outer.width - 20, 28), controller.History[i]); y += 28; }
                }
            }
            finally { Widgets.EndScrollView(); GUI.color = Color.white; Text.Font = GameFont.Small; }
        }
    }
}
