using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class CultureTradeBalanceRecord : IExposable
    {
        public string culture = "";
        public long purchases;
        public long sales;
        public long dividends;
        public int transactions;
        public void ExposeData()
        {
            Scribe_Values.Look(ref culture, "INH_TradeLedger_Culture", "");
            Scribe_Values.Look(ref purchases, "INH_TradeLedger_Purchases", 0L);
            Scribe_Values.Look(ref sales, "INH_TradeLedger_Sales", 0L);
            Scribe_Values.Look(ref dividends, "INH_TradeLedger_Dividends", 0L);
            Scribe_Values.Look(ref transactions, "INH_TradeLedger_Transactions", 0);
        }
    }

    public sealed class TradeLedgerHistoryRecord : IExposable
    {
        public string culture = "";
        public string kind = "";
        public long amount;
        public int tick;
        public bool sample;
        public void ExposeData()
        {
            Scribe_Values.Look(ref culture, "INH_TradeLedger_Culture", "");
            Scribe_Values.Look(ref kind, "INH_TradeLedger_Kind", "");
            Scribe_Values.Look(ref amount, "INH_TradeLedger_Amount", 0L);
            Scribe_Values.Look(ref tick, "INH_TradeLedger_Tick", 0);
            Scribe_Values.Look(ref sample, "INH_TradeLedger_Sample", false);
        }
    }

    public sealed class RimWorld17TradeLedgerAndTariffController : WorldComponent
    {
        public static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private List<CultureTradeBalanceRecord> balances = new List<CultureTradeBalanceRecord>();
        private List<TradeLedgerHistoryRecord> history = new List<TradeLedgerHistoryRecord>();
        private int postedOrder;
        private int postedDividend;
        private int pendingOrder;
        private int pendingDividend;
        private bool posting;
        private List<Order722> orders722 = new List<Order722>();
        private Order722 Slot722(int culture)
        {
            if (culture < 0 || culture >= 6) throw new ArgumentOutOfRangeException("culture");
            if (orders722 == null) orders722 = new List<Order722>();
            while (orders722.Count < 6) orders722.Add(new Order722());
            return orders722[culture];
        }
        public bool Reserve722(int from,int to,long id,string city,int price,int season,int goodwill,ref long wallet,ref long reserve)
        {
            return Slot722(to).Issue(id,from,to,city,price,season,goodwill,Find.TickManager.TicksGame,ref wallet,ref reserve);
        }
        public bool Deliver722(int to,long id,string city,ref long wallet)
        {
            return Slot722(to).Settle(id,city,Find.TickManager.TicksGame,ref wallet);
        }
        public bool Cancel722(int to,long id,string city,ref long wallet,ref long reserve)
        {
            return Slot722(to).Cancel(id,city,ref wallet,ref reserve);
        }
        public RimWorld17TradeLedgerAndTariffController(RimWorld.Planet.World world) : base(world) { }
        public static RimWorld17TradeLedgerAndTariffController Current { get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17TradeLedgerAndTariffController>(); } }
        public IList<TradeLedgerHistoryRecord> History { get { EnsureLists(); return history.AsReadOnly(); } }
        private void EnsureLists()
        {
            if (balances == null) balances = new List<CultureTradeBalanceRecord>();
            if (history == null) history = new List<TradeLedgerHistoryRecord>();
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref balances, "INH_TradeLedger_Balances", LookMode.Deep);
            Scribe_Collections.Look(ref history, "INH_TradeLedger_History", LookMode.Deep);
            Scribe_Values.Look(ref postedOrder, "INH_TradeLedger_PostedOrder", 0);
            Scribe_Values.Look(ref postedDividend, "INH_TradeLedger_PostedDividend", 0);
            Scribe_Values.Look(ref pendingOrder, "INH_TradeLedger_PendingOrder", 0);
            Scribe_Values.Look(ref pendingDividend, "INH_TradeLedger_PendingDividend", 0);
            Scribe_Collections.Look(ref orders722, "INH722_Orders", LookMode.Deep);
            EnsureLists();
        }
        public static int DiscountPercent(int goodwill) { return Math.Max(0, Math.Min(25, goodwill / 4)); }
        public static long BuyPrice(long basePrice, int tariffPercent, int discountPercent)
        {
            return Inheritance.Core.Balance722.CheckTotal(new TradeLedgerTariffAndBalanceModel(discountPercent, new string[0], new TradeLedgerTransaction[0]).PlayerBuyPrice(basePrice, tariffPercent));
        }
        public CultureTradeBalanceRecord Balance(string culture)
        {
            TradeLedgerTariffAndBalanceModel.ValidateCulture(culture);
            EnsureLists();
            foreach (CultureTradeBalanceRecord entry in balances) if (entry != null && entry.culture == culture) return entry;
            CultureTradeBalanceRecord result = new CultureTradeBalanceRecord(); result.culture = culture; balances.Add(result); return result;
        }
        public void RecordTransaction(string culture, string kind, long amount, bool sample)
        {
            if (sample && !Verse.Prefs.DevMode) return;
            TradeLedgerTariffAndBalanceModel.ValidateCulture(culture);
            if (kind != "buy" && kind != "sell" && kind != "dividend") throw new ArgumentException("Invalid transaction kind.", "kind");
            if (amount <= 0 || amount > 1000000000L) throw new ArgumentOutOfRangeException("amount");
            EnsureLists();
            if (!sample)
            {
                if (posting) throw new InvalidOperationException("A trade is in progress.");
                CultureTradeBalanceRecord b = Balance(culture);
                long total = checked((kind == "buy" ? b.purchases : kind == "sell" ? b.sales : b.dividends) + amount);
                int count = checked(b.transactions + 1);
                if (kind == "buy") b.purchases = total; else if (kind == "sell") b.sales = total; else b.dividends = total;
                b.transactions = count;
            }
            TradeLedgerHistoryRecord item = new TradeLedgerHistoryRecord(); item.culture = culture; item.kind = kind; item.amount = amount; item.sample = sample;
            item.tick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            history.Add(item); while (history.Count > 30) history.RemoveAt(0);
        }

        // One serial per confirmed order or shipment. A shipment posts all nations together.
        // A throw after dispatch starts leaves its serial pending, including across saves.
        internal bool TryPostDelivery(bool order, int serial, List<string> nations, int amount, Action dispatch)
        {
            int last = order ? postedOrder : postedDividend;
            if (posting || dispatch == null || last < 0 || serial <= last ||
                (order ? pendingOrder : pendingDividend) != 0 || amount < 1 || amount > 1000000000 ||
                nations == null || nations.Count < 1 || nations.Count > Cultures.Length ||
                (order ? nations.Count != 1 : amount != 140)) return false;
            EnsureLists();
            var rows = new List<CultureTradeBalanceRecord>();
            var entries = new List<TradeLedgerHistoryRecord>();
            foreach (string key in nations)
            {
                if (Array.IndexOf(Cultures, key) < 0) return false;
                CultureTradeBalanceRecord row = null;
                foreach (CultureTradeBalanceRecord candidate in balances)
                {
                    if (candidate == null || candidate.culture != key) continue;
                    if (row != null) return false;
                    row = candidate;
                }
                if (row == null) row = new CultureTradeBalanceRecord { culture = key };
                foreach (CultureTradeBalanceRecord other in rows) if (other.culture == key) return false;
                long sum = order ? row.purchases : row.dividends;
                if (sum < 0 || sum > long.MaxValue - amount || row.transactions < 0 ||
                    row.transactions == int.MaxValue) return false;
                rows.Add(row);
                entries.Add(new TradeLedgerHistoryRecord { culture = key, kind = order ? "buy" : "dividend",
                    amount = amount, tick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame });
            }

            posting = true;
            try
            {
                if (order) pendingOrder = serial;
                else pendingDividend = serial;
                dispatch();
                foreach (CultureTradeBalanceRecord row in rows)
                {
                    if (!balances.Contains(row)) balances.Add(row);
                    if (order) row.purchases += amount;
                    else row.dividends += amount;
                    row.transactions++;
                }
                history.AddRange(entries);
                while (history.Count > 30) history.RemoveAt(0);
                if (order) { postedOrder = serial; pendingOrder = 0; }
                else { postedDividend = serial; pendingDividend = 0; }
                return true;
            }
            finally { posting = false; }
        }
        public void RecordSampleTransaction(string culture) { RecordTransaction(culture, "buy", 100, true); }
    }

    public sealed class RimWorld17TradeLedgerAndTariffWindow : Window
    {
        private static readonly string[] En = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Ja = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private int tab;
        private Vector2 scroll;
        public override Vector2 InitialSize { get { return WindowUi.Size(1060f, 680f); } }
        public RimWorld17TradeLedgerAndTariffWindow() { doCloseX = true; }
        private static string T(string en, string ja) { return RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese ? ja : en; }
        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect rect)
        {
            WindowUi.Draw(rect, ref viewportScroll, 720f, 310f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect rect)
        {
            try
            {
                if (WindowUi.ButtonText(new Rect(0, 0, 240, 30), T("Balance and tariff", "収支と関税"))) { tab = 0; scroll = Vector2.zero; }
                if (WindowUi.ButtonText(new Rect(245, 0, 240, 30), T("Routes and history", "交易路と履歴"))) { tab = 1; scroll = Vector2.zero; }
                RimWorld17TradeLedgerAndTariffController c = RimWorld17TradeLedgerAndTariffController.Current;
                if (c == null) { WindowUi.Label(new Rect(0, 40, rect.width, 30), T("World unavailable", "世界を取得できません")); return; }
                Rect area = new Rect(0, 38, rect.width, rect.height - 38);
                float height = tab == 0 ? 690f : 260f + c.History.Count * 28f;
                WindowUi.BeginScrollView(area, ref scroll, new Rect(0, 0, area.width - 20, Math.Max(area.height, height)));
                try { if (tab == 0) DrawBalances(c, area.width - 20); else DrawHistory(c, area.width - 20); }
                finally { Widgets.EndScrollView(); }
            }
            finally { GUI.color = Color.white; Text.Font = GameFont.Small; }
        }
        private static void DrawBalances(RimWorld17TradeLedgerAndTariffController c, float width)
        {
            Map map = Find.AnyPlayerHomeMap;
            string silver = map == null || map.resourceCounter == null ? T("Unavailable", "取得不可") : map.resourceCounter.Silver.ToString();
            WindowUi.Label(new Rect(0, 0, width, 28), T("Home silver: ", "本拠地のシルバー：") + silver + T(" | Estimated discounts", "｜割引率は目安です"));
            long max = 1;
            for (int i = 0; i < 6; i++) { CultureTradeBalanceRecord b = c.Balance(RimWorld17TradeLedgerAndTariffController.Cultures[i]); max = Math.Max(max, Math.Max(b.purchases, Math.Max(b.sales, b.dividends))); }
            for (int i = 0; i < 6; i++)
            {
                string key = RimWorld17TradeLedgerAndTariffController.Cultures[i]; CultureTradeBalanceRecord b = c.Balance(key);
                RimWorld17TechExchangeController tech = RimWorld17TechExchangeController.Current;
                int goodwill = tech == null ? 0 : tech.GetCultureGoodwill(key);
                float y = 35 + i * 105;
                WindowUi.Label(new Rect(0, y, width - 170, 25), T(En[i], Ja[i]) + "  " + T("Goodwill ", "友好度 ") + goodwill + "  " + T("Estimated tariff discount ", "関税割引目安 ") + RimWorld17TradeLedgerAndTariffController.DiscountPercent(goodwill) + "%  " + T("Transactions ", "取引回数 ") + b.transactions);
                if (Verse.Prefs.DevMode && WindowUi.ButtonText(new Rect(width - 165, y, 160, 28), T("Sample entry", "テスト記帳"))) c.RecordSampleTransaction(key);
                Bar(y + 30, width, b.purchases, max, T("Buy", "購入"), new Color(0.5f, 0.35f, 0.25f));
                Bar(y + 52, width, b.sales, max, T("Sell", "売却"), new Color(0.25f, 0.5f, 0.3f));
                Bar(y + 74, width, b.dividends, max, T("Dividend", "配当"), new Color(0.3f, 0.4f, 0.6f));
            }
        }
        private static void Bar(float y, float width, long value, long max, string label, Color color)
        {
            float barWidth = Math.Max(0f, width - 300f);
            Widgets.DrawBoxSolid(new Rect(115, y + 3, barWidth * (float)((double)Math.Max(0L, value) / max), 14), color);
            WindowUi.Label(new Rect(0, y, 110, 22), label);
            WindowUi.Label(new Rect(width - 175, y, 170, 22), value.ToString());
        }
        private static void DrawHistory(RimWorld17TradeLedgerAndTariffController c, float width)
        {
            WindowUi.Label(new Rect(0, 0, width, 28), T("Seasonal route planning suggestions (check local conditions)", "季節別交易路の計画目安（現地状況を確認）"));
            string[] routes = { T("Spring: reopen land routes after winter", "春：冬季閉鎖後の陸路を確認"), T("Summer: consider sea routes", "夏：海路を検討"), T("Autumn: stock supplies before winter", "秋：冬に備えて物資を確保"), T("Winter: prefer sheltered routes", "冬：安全な経路を優先") };
            for (int i = 0; i < routes.Length; i++) WindowUi.Label(new Rect(0, 30 + i * 28, width, 26), routes[i]);
            WindowUi.Label(new Rect(0, 150, width, 28), T("Recent entries (up to 30)", "直近の記帳（最大30件）"));
            IList<TradeLedgerHistoryRecord> history = c.History;
            for (int i = history.Count - 1; i >= 0; i--)
            {
                TradeLedgerHistoryRecord h = history[i]; if (h == null) continue;
                int index = Array.IndexOf(RimWorld17TradeLedgerAndTariffController.Cultures, h.culture);
                string name = index < 0 ? h.culture : T(En[index], Ja[index]);
                string kind = h.kind == "buy" ? T("Buy", "購入") : h.kind == "sell" ? T("Sell", "売却") : T("Dividend", "配当");
                WindowUi.Label(new Rect(0, 180 + (history.Count - 1 - i) * 28, width, 26), T("Day ", "経過日数 ") + (h.tick / 60000) + "  " + name + "  " + kind + "  " + h.amount + (h.sample ? T(" (sample)", "（テスト）") : ""));
            }
        }
    }
}
