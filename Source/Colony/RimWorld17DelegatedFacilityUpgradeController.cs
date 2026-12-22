using Inheritance.Core;
using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.Colony
{
    public sealed class DelegatedSiteUpgradeRecord : IExposable
    {
        public string siteId = string.Empty;
        public int tier = 1;
        public int steelInvested;
        public int silverInvested;
        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref siteId, "INH_DelUpgr_SiteId", string.Empty, false);
            Scribe_Values.Look<int>(ref tier, "INH_DelUpgr_Tier", 1, false);
            Scribe_Values.Look<int>(ref steelInvested, "INH_DelUpgr_Steel", 0, false);
            Scribe_Values.Look<int>(ref silverInvested, "INH_DelUpgr_Silver", 0, false);
        }
    }

    public sealed class RimWorld17DelegatedFacilityUpgradeController : WorldComponent
    {
        private static readonly string[] ids = { "site_frontier_agri", "site_ridge_mine", "site_anvil_forge", "site_crossroad_trade", "site_sanctuary_med" };
        private List<DelegatedSiteUpgradeRecord> records = new List<DelegatedSiteUpgradeRecord>();
        private List<string> logs = new List<string>();
        public RimWorld17DelegatedFacilityUpgradeController(World world) : base(world) { }
        public static RimWorld17DelegatedFacilityUpgradeController Current
        { get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17DelegatedFacilityUpgradeController>(); } }
        public static int ClampTier(int tier) { return Math.Max(1, Math.Min(3, tier)); }
        public static float Efficiency(int tier) { tier = ClampTier(tier); return tier == 1 ? 1f : tier == 2 ? 1.35f : 1.75f; }
        public static int SteelCost(int tier) { return tier == 1 ? 60 : tier == 2 ? 120 : 0; }
        public static int SilverCost(int index, int tier) { return Inheritance.Core.Balance722.Silver(index,tier); }
        public static string SiteId(int index) { return index >= 0 && index < ids.Length ? ids[index] : null; }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look<DelegatedSiteUpgradeRecord>(ref records, "INH_DelUpgr_Records", LookMode.Deep);
            Scribe_Collections.Look<string>(ref logs, "INH_DelUpgr_Logs", LookMode.Value);
            if (records == null) records = new List<DelegatedSiteUpgradeRecord>();
            if (logs == null) logs = new List<string>();
        }
        private DelegatedSiteUpgradeRecord Record(int index)
        {
            string id = SiteId(index);
            if (id == null) return null;
            if (records == null) records = new List<DelegatedSiteUpgradeRecord>();
            foreach (DelegatedSiteUpgradeRecord record in records)
                if (record != null && record.siteId == id) return record;
            DelegatedSiteUpgradeRecord created = new DelegatedSiteUpgradeRecord();
            created.siteId = id;
            records.Add(created);
            return created;
        }
        public int Tier(int index) { DelegatedSiteUpgradeRecord r = Record(index); return r == null ? 1 : ClampTier(r.tier); }
        public int TotalTier { get { int n = 0; for (int i = 0; i < ids.Length; i++) n += Tier(i); return n; } }
        public long TotalSteel { get { long n = 0; for (int i = 0; i < ids.Length; i++) n += Math.Max(0, Record(i).steelInvested); return n; } }
        public long TotalSilver { get { long n = 0; for (int i = 0; i < ids.Length; i++) n += Math.Max(0, Record(i).silverInvested); return n; } }
        public List<string> RecentLogs() { if (logs == null) logs = new List<string>(); return new List<string>(logs); }
        public bool TryUpgrade(int index)
        {
            DelegatedSiteUpgradeRecord r = Record(index);
            if (r == null) return false;
            int tier = ClampTier(r.tier);
            if (tier >= 3) return false;
            int steel = SteelCost(tier), silver = SilverCost(index,tier);
            if (!HomePayment.Current.PayPair(ThingDefOf.Steel, steel, ThingDefOf.Silver, silver)) return false;
            r.tier = tier + 1;
            r.steelInvested += steel;
            r.silverInvested += silver;
            if (logs == null) logs = new List<string>();
            int tick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            logs.Add("Tick " + tick + " | " + r.siteId + " | Tier " + r.tier + " | Steel " + steel + " / Silver " + silver);
            while (logs.Count > 25) logs.RemoveAt(0);
            return true;
        }
    }

    public sealed class RimWorld17DelegatedFacilityUpgradeWindow : Window
    {
        private static readonly string[] en = { "Agriculture", "Mining", "Forging", "Trade", "Medicine" };
        private static readonly string[] ja = { "農業", "採掘", "鍛造", "交易", "医薬" };
        private int tab;
        private Vector2 scroll;
        private string feedback;
        public override Vector2 InitialSize { get { return WindowUi.Size(1040f, 680f); } }
        public RimWorld17DelegatedFacilityUpgradeWindow() { doCloseX = true; }
        private static bool Japanese { get { return LanguageDatabase.activeLanguage != null && LanguageDatabase.activeLanguage.folderName != null && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase); } }
        private static string T(string english, string japanese) { return Japanese ? japanese : english; }
        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        public override void DoWindowContents(Rect rect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                WindowUi.Draw(rect, ref viewportScroll, 780f, 360f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect rect)
        {
            try
            {
                RimWorld17DelegatedFacilityUpgradeController controller = RimWorld17DelegatedFacilityUpgradeController.Current;
                if (controller == null) { WindowUi.Label(new Rect(0, 0, rect.width, 30), T("World unavailable", "ワールドを利用できません")); return; }
                if (WindowUi.ButtonText(new Rect(0, 0, 220, 32), T("Facilities", "施設"))) { tab = 0; scroll = Vector2.zero; }
                if (WindowUi.ButtonText(new Rect(225, 0, 220, 32), T("Ledger", "台帳"))) { tab = 1; scroll = Vector2.zero; }
                if (!String.IsNullOrEmpty(feedback)) WindowUi.Label(new Rect(455, 0, rect.width - 455, 32), feedback);
                Rect view = new Rect(0, 40, rect.width, rect.height - 40);
                Rect content = new Rect(0, 0, Math.Max(1, view.width - 20), tab == 0 ? 650 : 850);
                WindowUi.BeginScrollView(view, ref scroll, content);
                try
                {
                    if (tab == 0)
                    {
                        for (int i = 0; i < 5; i++)
                        {
                            int tier = controller.Tier(i);
                            float y = i * 100f;
                            WindowUi.Label(new Rect(0, y, content.width, 30), (Japanese ? ja[i] : en[i]) + T("  |  Tier ", "  |  段階 ") + tier + "  |  x" + RimWorld17DelegatedFacilityUpgradeController.Efficiency(tier).ToString("0.00"));
                            string cost = tier == 3 ? T("Maximum tier", "最高段階") : T("Next: Steel ", "次段階: 鋼 ") + RimWorld17DelegatedFacilityUpgradeController.SteelCost(tier) + T(" + Silver ", " + 銀 ") + RimWorld17DelegatedFacilityUpgradeController.SilverCost(i,tier);
                            WindowUi.Label(new Rect(0, y + 34, content.width - 210, 30), cost);
                            if (tier < 3 && WindowUi.ButtonText(new Rect(content.width - 200, y + 30, 200, 32), T("Upgrade", "拡張"))) feedback = controller.TryUpgrade(i) ? T("Upgrade complete", "拡張しました") : T("Insufficient resources or no home map", "資材不足または本拠地なし");
                        }
                        WindowUi.Label(new Rect(0,500,content.width,38),T("No shipment while suspended. Resume from the roster.","休止中は出荷しません。名簿で再開できます。"));
                        for (int p = 100; p <= 150; p += 25)
                            WindowUi.Label(new Rect(0,540+(p-100)*1.2f,content.width,30),
                                p + T("% rice per person, initial / weekly  ","%　1人分の米の調達目安　初期 / 週　") +
                                Inheritance.Core.Balance722.Initial(p) + " / " + Inheritance.Core.Balance722.Weekly(p));
                    }
                    else
                    {
                        WindowUi.Label(new Rect(0, 0, content.width, 30), T("Total tiers: ", "合計段階: ") + controller.TotalTier);
                        WindowUi.Label(new Rect(0, 35, content.width, 30), T("Investment: Steel ", "投資総額: 鋼 ") + controller.TotalSteel + T(" / Silver ", " / 銀 ") + controller.TotalSilver);
                        List<string> logs = controller.RecentLogs();
                        for (int i = logs.Count - 1, row = 0; i >= 0 && row < 25; i--, row++) WindowUi.Label(new Rect(0, 80 + row * 28, content.width, 28), logs[i]);
                    }
                }
                finally { Widgets.EndScrollView(); }
            }
            finally { GUI.color = Color.white; Text.Font = GameFont.Small; }
        }
    }
}
