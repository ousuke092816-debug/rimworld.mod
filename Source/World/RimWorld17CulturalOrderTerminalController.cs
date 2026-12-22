using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    // Live RimWorld 1.7 Six-Culture Special Order & Drop-Pod Delivery Terminal (Design Doc Sec. 7 & Sec. 12).
    // Lets players browse all 36 cultural weapons, apparel, and specialty trade goods across the 6 nations,
    // purchase them directly with home-map Silver (with goodwill + Trade Compact discount up to 25% — arbitrage-safe),
    // and receive real custom-textured items via drop pods (Good quality when Trade Compact is active).
    public sealed class RimWorld17CulturalOrderTerminalController : WorldComponent
    {
        public sealed class CatalogOrderEntry
        {
            public readonly string CultureKey;
            public readonly string DefName;
            public readonly string CategoryJa;
            public readonly string CategoryEn;

            public CatalogOrderEntry(string cultureKey, string defName, string catJa, string catEn)
            {
                CultureKey = cultureKey;
                DefName = defName;
                CategoryJa = catJa;
                CategoryEn = catEn;
            }
        }

        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] CultureJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] CultureEn = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

        private static readonly CatalogOrderEntry[] Catalog = new CatalogOrderEntry[]
        {
            // Starmound
            new CatalogOrderEntry("starmound", "INH_Wep_StarmoundHammer",   "近接武器", "Melee"),
            new CatalogOrderEntry("starmound", "INH_Wep_StarmoundEchoGun",  "射撃武器", "Ranged"),
            new CatalogOrderEntry("starmound", "INH_App_StarmoundArmor",    "防具",     "Armor"),
            new CatalogOrderEntry("starmound", "INH_App_StarmoundMantle",   "衣服",     "Apparel"),
            new CatalogOrderEntry("starmound", "INH_Good_StarmoundTablet",  "特産品",   "Trade Good"),
            new CatalogOrderEntry("starmound", "INH_Good_StarmoundSalt",    "特産品",   "Trade Good"),
            // Irontree
            new CatalogOrderEntry("irontree",  "INH_Wep_IrontreeSpear",     "近接武器", "Melee"),
            new CatalogOrderEntry("irontree",  "INH_Wep_IrontreeBlowgun",   "射撃武器", "Ranged"),
            new CatalogOrderEntry("irontree",  "INH_App_IrontreeCoat",      "衣服",     "Apparel"),
            new CatalogOrderEntry("irontree",  "INH_App_IrontreeHood",      "衣服",     "Apparel"),
            new CatalogOrderEntry("irontree",  "INH_Good_IrontreeSap",      "特産品",   "Trade Good"),
            new CatalogOrderEntry("irontree",  "INH_Good_IrontreeFungus",   "特産品",   "Trade Good"),
            // Forge
            new CatalogOrderEntry("forge",     "INH_Wep_ForgeMaul",         "近接武器", "Melee"),
            new CatalogOrderEntry("forge",     "INH_Wep_ForgeShotgun",      "射撃武器", "Ranged"),
            new CatalogOrderEntry("forge",     "INH_App_ForgeArmor",        "防具",     "Armor"),
            new CatalogOrderEntry("forge",     "INH_App_ForgeMask",         "防具",     "Armor"),
            new CatalogOrderEntry("forge",     "INH_Good_ForgeIron",        "特産品",   "Trade Good"),
            new CatalogOrderEntry("forge",     "INH_Good_ForgeCeramic",     "特産品",   "Trade Good"),
            // Whitecrown
            new CatalogOrderEntry("whitecrown","INH_Wep_WhitecrownSpear",   "近接武器", "Melee"),
            new CatalogOrderEntry("whitecrown","INH_Wep_WhitecrownBow",     "射撃武器", "Ranged"),
            new CatalogOrderEntry("whitecrown","INH_App_WhitecrownHelm",    "防具",     "Armor"),
            new CatalogOrderEntry("whitecrown","INH_App_WhitecrownCoat",    "衣服",     "Apparel"),
            new CatalogOrderEntry("whitecrown","INH_Good_WhitecrownTextile","特産品",   "Trade Good"),
            new CatalogOrderEntry("whitecrown","INH_Good_WhitecrownMeat",   "特産品",   "Trade Good"),
            // Tidering
            new CatalogOrderEntry("tidering",  "INH_Wep_TideringHarpoon",   "近接武器", "Melee"),
            new CatalogOrderEntry("tidering",  "INH_Wep_TideringWaterJet",  "射撃武器", "Ranged"),
            new CatalogOrderEntry("tidering",  "INH_App_TideringCoat",      "衣服",     "Apparel"),
            new CatalogOrderEntry("tidering",  "INH_App_TideringBoots",     "衣服",     "Apparel"),
            new CatalogOrderEntry("tidering",  "INH_Good_TideringSalt",     "特産品",   "Trade Good"),
            new CatalogOrderEntry("tidering",  "INH_Good_TideringMembrane", "特産品",   "Trade Good"),
            // Skymark
            new CatalogOrderEntry("skymark",   "INH_Wep_SkymarkSword",      "近接武器", "Melee"),
            new CatalogOrderEntry("skymark",   "INH_Wep_SkymarkRifle",      "射撃武器", "Ranged"),
            new CatalogOrderEntry("skymark",   "INH_App_SkymarkGoggles",    "防具",     "Armor"),
            new CatalogOrderEntry("skymark",   "INH_App_SkymarkCoat",       "衣服",     "Apparel"),
            new CatalogOrderEntry("skymark",   "INH_Good_SkymarkLens",      "特産品",   "Trade Good"),
            new CatalogOrderEntry("skymark",   "INH_Good_SkymarkFrameGood", "特産品",   "Trade Good")
        };

        private int totalOrdersPlaced;
        private int totalSilverSpent;
        private List<string> orderedDefHistory = new List<string>();
        private HomeDeliveryPayment orderPayment = new HomeDeliveryPayment();

        public RimWorld17CulturalOrderTerminalController(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17CulturalOrderTerminalController Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17CulturalOrderTerminalController>(); }
        }

        public static CatalogOrderEntry[] AllEntries { get { return Catalog; } }
        public int TotalOrdersPlaced { get { return totalOrdersPlaced; } }
        public int TotalSilverSpent { get { return totalSilverSpent; } }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref totalOrdersPlaced, "INH_Order_TotalPlaced", 0);
            Scribe_Values.Look(ref totalSilverSpent, "INH_Order_TotalSilverSpent", 0);
            Scribe_Deep.Look(ref orderPayment, "inh_orderPayment");
            if (orderPayment == null) orderPayment = new HomeDeliveryPayment();
            Scribe_Collections.Look(ref orderedDefHistory, "INH_Order_DefHistory", LookMode.Value);
            if (orderedDefHistory == null) orderedDefHistory = new List<string>();
        }

        public int ComputeDiscountPercent(string cultureKey)
        {
            int gw;
            if (!RimWorld17TechExchangeController.TryGetCultureGoodwill(cultureKey, out gw)) return 0;
            return DiscountFor(cultureKey, gw);
        }

        private static int DiscountFor(string cultureKey, int gw)
        {
            int disc = 0;
            if (gw >= 75) disc += 15;
            else if (gw >= 40) disc += 10;
            else if (gw >= 15) disc += 5;

            RimWorld17SixNationTreatyController treaty = RimWorld17SixNationTreatyController.Current;
            if (treaty != null && treaty.HasTreaty(cultureKey, SixNationTreatyKind.TradeCompact))
                disc += 10;

            return Math.Min(25, disc);
        }

        public int ComputePriceSilver(string cultureKey, ThingDef def)
        {
            return RimWorld17ExchangeWorld11.LocalPrice(cultureKey, PriceFor(def, ComputeDiscountPercent(cultureKey)));
        }

        private static int PriceFor(ThingDef def, int disc)
        {
            if (def == null) return 250;
            float baseMv = def.BaseMarketValue > 1f ? def.BaseMarketValue : 200f;
            // Enforce the shared pre-tax floor even at the largest discount.
            double gross = baseMv * 1.25;
            double net = gross * (1.0 - (disc / 100.0));
            return checked((int)Inheritance.Core.Balance722.CheckTotal(checked((long)Math.Max(60.0,Math.Max(Math.Ceiling(baseMv),Math.Round(net))))));
        }

        public int GetHomeSilverAvailable()
        {
            return HomeDeliveryPayment.Available(FindPlayerHomeMap(), ThingDefOf.Silver);
        }

        public string PlaceCulturalOrder(string defName)
        {
            return PlaceCulturalOrder(defName, FindPlayerHomeMap(), -1);
        }

        internal string PlaceCulturalOrder(string defName, Map home, int quote)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            CatalogOrderEntry entry = null;
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (String.Equals(Catalog[i].DefName, defName, StringComparison.Ordinal))
                {
                    entry = Catalog[i];
                    break;
                }
            }
            if (entry == null)
                return ja ? "指定された文化特注品がカタログにありません。" : "Requested item is not in the cultural catalog.";

            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(entry.DefName);
            if (def == null)
                return ja ? ("アイテム定義が未ロードです：" + entry.DefName) : ("ThingDef is not loaded: " + entry.DefName);

            if (orderPayment.Blocked) return orderPayment.Status(ja);
            if (!HomeDeliveryPayment.IsHome(home))
                return ja ? "本拠地マップが見つかりません。" : "Player home map is unavailable.";

            int goodwill;
            var ledger = RimWorld17TradeLedgerAndTariffController.Current;
            if (ledger == null || !RimWorld17TechExchangeController.TryGetCultureGoodwill(entry.CultureKey, out goodwill))
                return ja ? "取引情報を確認できません。" : "Trade information unavailable.";
            int price = RimWorld17ExchangeWorld11.LocalPrice(entry.CultureKey, PriceFor(def, DiscountFor(entry.CultureKey, goodwill)));
            if (!RimWorld17LiveCampaignController.CanIssue(1) || (quote >= 0 && quote != price) || totalOrdersPlaced == Int32.MaxValue ||
                totalSilverSpent > Int32.MaxValue - price) return orderPayment.Status(ja);
            int avail = HomeDeliveryPayment.Available(home, ThingDefOf.Silver);
            if (avail < price)
            {
                return ja
                    ? ("シルバーが不足しています（所持 " + avail + " / 価格 " + price + "）。")
                    : ("Insufficient silver (" + avail + " / " + price + ").");
            }

            bool hasCompact;
            try
            {
                Thing item = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
                if (item == null) return orderPayment.Status(ja);
                item.stackCount = 1;
                RimWorld17SixNationTreatyController treaty = RimWorld17SixNationTreatyController.Current;
                hasCompact = treaty != null && treaty.HasTreaty(entry.CultureKey, SixNationTreatyKind.TradeCompact);
                CompQuality quality = item.TryGetComp<CompQuality>();
                if (quality != null)
                    quality.SetQuality(hasCompact ? QualityCategory.Good : QualityCategory.Normal, ArtGenerationContext.Outsider);
                if (!orderPayment.Ship(home, price, "order", entry.CultureKey + "/" + entry.DefName, item, delegate
                {
                    if (!ledger.TryPostDelivery(true, totalOrdersPlaced + 1, new List<string> { entry.CultureKey }, price, delegate { }))
                        throw new InvalidOperationException("Order posting failed.");
                    totalOrdersPlaced++;
                    totalSilverSpent += price;
                    if (orderedDefHistory == null) orderedDefHistory = new List<string>();
                    if (!orderedDefHistory.Contains(entry.DefName)) orderedDefHistory.Add(entry.DefName);
                })) return orderPayment.Status(ja);
            }
            catch (Exception) { return orderPayment.Status(ja); }



            string itemLabel = !String.IsNullOrEmpty(def.label) ? def.label : def.defName;
            return ja
                ? ("特注の発送を受け付けました " + itemLabel + " 銀" + price + (hasCompact ? "（通商条約）" : ""))
                : ("Order accepted for " + itemLabel + " at " + price + " silver" + (hasCompact ? " (Trade Compact)" : ""));
        }

        public static string CultureDisplayName(string cultureKey, bool ja)
        {
            for (int i = 0; i < CultureKeys.Length; i++)
                if (String.Equals(CultureKeys[i], cultureKey, StringComparison.OrdinalIgnoreCase))
                    return ja ? CultureJa[i] : CultureEn[i];
            return cultureKey ?? "";
        }

        internal static Map FindPlayerHomeMap()
        {
            return HomePayment.Current.Home;
        }
    }

    public sealed class RimWorld17CulturalOrderTerminalWindow : Window
    {
        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private int selectedCultureIndex;
        private Vector2 scroll;
        private string feedback;
        public override Vector2 InitialSize { get { return WindowUi.Size(900f, 640f); } }

        public RimWorld17CulturalOrderTerminalWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = false;
        }

        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        public override void DoWindowContents(Rect inRect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                WindowUi.Draw(inRect, ref viewportScroll, 820f, 400f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17CulturalOrderTerminalController ctrl = RimWorld17CulturalOrderTerminalController.Current;

            float y = 0f;
            Text.Font = GameFont.Medium;
            WindowUi.Label(new Rect(0, y, inRect.width, 32f),
                ja ? "継承圏 — 六文化 特注品・装備発注端末" : "Inheritance Sphere — Cultural Order & Supply Terminal");
            Text.Font = GameFont.Small;
            y += 36f;

            if (ctrl == null)
            {
                WindowUi.Label(new Rect(0, y, inRect.width, 28f), ja ? "端末コントローラが初期化されていません。" : "Order controller unavailable.");
                return;
            }

            Map orderHome = RimWorld17CulturalOrderTerminalController.FindPlayerHomeMap();
            int homeSilver = HomeDeliveryPayment.Available(orderHome, ThingDefOf.Silver);
            string curCulture = CultureKeys[selectedCultureIndex];
            int disc = ctrl.ComputeDiscountPercent(curCulture);
            WindowUi.Label(new Rect(0, y, inRect.width, 24f),
                ja
                    ? ("拠点所持シルバー：" + homeSilver + " ｜ 選択国家割引：-" + disc + "% ｜ 累計発注：" + ctrl.TotalOrdersPlaced + " 回（総額 " + ctrl.TotalSilverSpent + " 銀）")
                    : ("Home Silver: " + homeSilver + " | Nation Discount: -" + disc + "% | Total Orders: " + ctrl.TotalOrdersPlaced + " (" + ctrl.TotalSilverSpent + " silver)"));
            y += 28f;

            if (!String.IsNullOrEmpty(feedback))
            {
                WindowUi.Label(new Rect(0, y, inRect.width, 24f), feedback);
                y += 26f;
            }

            // 6 culture selector tabs
            float tabW = inRect.width / 6f;
            for (int i = 0; i < CultureKeys.Length; i++)
            {
                string cname = RimWorld17CulturalOrderTerminalController.CultureDisplayName(CultureKeys[i], ja);
                if (WindowUi.ButtonText(new Rect(i * tabW, y, tabW - 4f, 30f), selectedCultureIndex == i ? ("[" + cname + "]") : cname))
                {
                    selectedCultureIndex = i;
                    scroll = Vector2.zero;
                }
            }
            y += 38f;

            var items = new List<RimWorld17CulturalOrderTerminalController.CatalogOrderEntry>();
            RimWorld17CulturalOrderTerminalController.CatalogOrderEntry[] all = RimWorld17CulturalOrderTerminalController.AllEntries;
            for (int i = 0; i < all.Length; i++)
                if (String.Equals(all[i].CultureKey, curCulture, StringComparison.OrdinalIgnoreCase)) items.Add(all[i]);

            Rect listRect = new Rect(0, y, inRect.width, Math.Max(60f, inRect.height - y));
            float viewW = Math.Max(1f, listRect.width - 20f);
            float viewH = Math.Max(listRect.height, items.Count * 72f + 10f);
            WindowUi.BeginScrollView(listRect, ref scroll, new Rect(0, 0, viewW, viewH));
            try
            {
                float cy = 0f;
                for (int i = 0; i < items.Count; i++)
                {
                    RimWorld17CulturalOrderTerminalController.CatalogOrderEntry e = items[i];
                    ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(e.DefName);
                    string label = (td != null && !String.IsNullOrEmpty(td.label)) ? td.label : e.DefName;
                    int price = ctrl.ComputePriceSilver(e.CultureKey, td);

                    WindowUi.Label(new Rect(0, cy, viewW - 220f, 26f),
                        "[" + (ja ? e.CategoryJa : e.CategoryEn) + "] " + label + (ja ? (" — " + price + " シルバー") : (" — " + price + " silver")));
                    string desc = td != null && !String.IsNullOrEmpty(td.description) ? td.description : "";
                    WindowUi.Label(new Rect(0, cy + 26f, viewW - 220f, 32f), desc);

                    bool canAfford = td != null && homeSilver >= price;
                    string btnText = canAfford
                        ? (ja ? ("ポッド発注（" + price + "銀）") : ("Order (" + price + " Ag)"))
                        : (ja ? ("残高不足（" + price + "銀）") : ("Need " + price + " Ag"));
                    if (WindowUi.ButtonText(new Rect(viewW - 210f, cy + 8f, 205f, 34f), btnText))
                    {
                        feedback = ctrl.PlaceCulturalOrder(e.DefName, orderHome, price);
                        Messages.Message(feedback, MessageTypeDefOf.NeutralEvent, false);
                    }
                    cy += 64f;
                    Widgets.DrawLineHorizontal(0, cy, viewW);
                    cy += 8f;
                }
            }
            finally { Widgets.EndScrollView(); }
        }
    }
}
