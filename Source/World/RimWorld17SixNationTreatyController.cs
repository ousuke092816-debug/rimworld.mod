using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public enum SixNationTreatyKind
    {
        TradeCompact = 0,
        CulturalFellowship = 1,
        MutualDefensePact = 2
    }

    // Live RimWorld 1.7 Six-Nation Bilateral Treaties & Grand Council Session controller (Design Doc Sec. 6 & Sec. 9).
    // Supports signing formal bilateral treaties (Trade Compact, Cultural Fellowship, Mutual Defense Pact)
    // with each of the 6 nations, claiming periodic Trade Compact silver/specialty dividends,
    // and convening the continent-wide Six-Nation Grand Council every 15 days for strategic decrees.
    public sealed class RimWorld17SixNationTreatyController : WorldComponent
    {
        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] CultureJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] CultureEn = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] CulturePascal = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] CultureTradeGoods =
        {
            "INH_Good_StarmoundTablet",
            "INH_Good_IrontreeSap",
            "INH_Good_ForgeIron",
            "INH_Good_WhitecrownTextile",
            "INH_Good_TideringSalt",
            "INH_Good_SkymarkLens"
        };

        private const int DividendCooldownDays = 10;
        private const int CouncilCooldownDays = 15;

        private List<string> signedTreatyKeys = new List<string>();
        private int lastDividendDay = -999;
        private int lastCouncilDay = -999;
        private int totalDividendsClaimed;
        private int totalCouncilSessionsHeld;
        private string lastCouncilDecreeId = "";

        public RimWorld17SixNationTreatyController(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17SixNationTreatyController Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17SixNationTreatyController>(); }
        }

        public int SignedTreatyCount { get { return signedTreatyKeys == null ? 0 : signedTreatyKeys.Count; } }
        public int TotalDividendsClaimed { get { return totalDividendsClaimed; } }
        public int TotalCouncilSessionsHeld { get { return totalCouncilSessionsHeld; } }
        public string LastCouncilDecreeId { get { return lastCouncilDecreeId ?? ""; } }

        public int TradeCompactCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < CultureKeys.Length; i++)
                    if (HasTreaty(CultureKeys[i], SixNationTreatyKind.TradeCompact)) n++;
                return n;
            }
        }

        public bool IsDividendReady
        {
            get
            {
                var host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
                if (host == null || !host.IsEnabled || host.Campaign == null || TradeCompactCount <= 0) return false;
                return (long)CurrentDay() - lastDividendDay >= DividendCooldownDays;
            }
        }

        public bool IsCouncilReady
        {
            get
            {
                RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
                if (host == null || !host.IsEnabled) return false;
                return CurrentDay() - lastCouncilDay >= CouncilCooldownDays;
            }
        }

        public int DaysUntilNextDividend
        {
            get
            {
                if (TradeCompactCount <= 0) return DividendCooldownDays;
                return Math.Max(0, DividendCooldownDays - (CurrentDay() - lastDividendDay));
            }
        }

        public int DaysUntilNextCouncil
        {
            get { return Math.Max(0, CouncilCooldownDays - (CurrentDay() - lastCouncilDay)); }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref signedTreatyKeys, "INH_Treaty_SignedKeys", LookMode.Value);
            if (signedTreatyKeys == null) signedTreatyKeys = new List<string>();
            Scribe_Values.Look(ref lastDividendDay, "INH_Treaty_LastDividendDay", -999);
            Scribe_Values.Look(ref lastCouncilDay, "INH_Treaty_LastCouncilDay", -999);
            Scribe_Values.Look(ref totalDividendsClaimed, "INH_Treaty_DividendsClaimed", 0);
            Scribe_Values.Look(ref totalCouncilSessionsHeld, "INH_Treaty_CouncilSessions", 0);
            Scribe_Values.Look(ref lastCouncilDecreeId, "INH_Treaty_LastCouncilDecree", "");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                var valid = new List<string>();
                foreach (string culture in CultureKeys)
                    for (int i = 0; i < 3; i++)
                    {
                        string key = MakeTreatyKey(culture, (SixNationTreatyKind)i);
                        if (signedTreatyKeys.Contains(key)) valid.Add(key);
                    }
                signedTreatyKeys = valid;
            }
            if (lastCouncilDecreeId == null) lastCouncilDecreeId = "";
        }

        private static string MakeTreatyKey(string cultureKey, SixNationTreatyKind kind)
        {
            return (cultureKey ?? "").ToLowerInvariant() + ":" + ((int)kind).ToString();
        }

        public bool HasTreaty(string cultureKey, SixNationTreatyKind kind)
        {
            if (signedTreatyKeys == null || String.IsNullOrEmpty(cultureKey)) return false;
            return signedTreatyKeys.Contains(MakeTreatyKey(cultureKey, kind));
        }

        public static int RequiredGoodwillFor(SixNationTreatyKind kind)
        {
            if (kind == SixNationTreatyKind.TradeCompact) return 25;
            if (kind == SixNationTreatyKind.CulturalFellowship) return 40;
            return 60;
        }

        public static int CharterSilverFeeFor(SixNationTreatyKind kind)
        {
            if (kind == SixNationTreatyKind.TradeCompact) return 120;
            if (kind == SixNationTreatyKind.CulturalFellowship) return 150;
            return 220;
        }

        public static int IndexOfCulture(string cultureKey)
        {
            for (int i = 0; i < CultureKeys.Length; i++)
                if (String.Equals(CultureKeys[i], cultureKey, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        public int GetGoodwill(string cultureKey)
        {
            RimWorld17TechExchangeController tech = RimWorld17TechExchangeController.Current;
            return tech == null ? 0 : tech.GetCultureGoodwill(cultureKey);
        }

        public string SignTreaty(string cultureKey, SixNationTreatyKind kind, bool paySilverCharterIfBelowGoodwill)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            int idx = IndexOfCulture(cultureKey);
            if (idx < 0) return ja ? "指定された国家が見つかりません。" : "Specified nation was not found.";

            string ck = CultureKeys[idx];
            if ((int)kind < 0 || (int)kind > 2 || HasTreaty(ck, kind))
                return ja ? "この条約はすでに締結済みです。" : "This treaty has already been signed.";

            RimWorld17LiveCampaignController live = RimWorld17LiveCampaignController.Current;
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (live == null || host == null || !host.IsEnabled)
                return ja ? "先に継承圏キャンペーンを開始してください。" : "Activate the Inheritance campaign first.";

            int req = RequiredGoodwillFor(kind);
            int gw;
            if (!RimWorld17TechExchangeController.TryGetCultureGoodwill(ck, out gw))
                return ja ? "友好度を確認できないため決済を中止しました。" : "Goodwill unavailable. No payment made.";
            int fee = CharterSilverFeeFor(kind) + 100 - (RimWorld17ExchangeWorld11.VisitRank(ck) == 4 ? 30 : 0);

            HomePayment payment = HomePayment.Current;
            if (gw < req)
            {
                if (!paySilverCharterIfBelowGoodwill)
                {
                    return ja
                        ? ("友好度が不足しています（現在 " + gw + " / 必要 " + req + "、または条約手付金 " + fee + " シルバー）。")
                        : ("Insufficient goodwill (" + gw + "/" + req + ", or pay " + fee + " silver charter fee).");
                }
                Map home = payment.Home;
                if (home == null) return ja ? "本拠地マップが見つかりません。" : "Player home map is unavailable.";
                int availableSilver = payment.Count(ThingDefOf.Silver);
                if (availableSilver < fee)
                {
                    return ja
                        ? ("友好度 " + gw + "/" + req + " 未達かつシルバー不足（所持 " + availableSilver + " / 必要 " + fee + "）。")
                        : ("Goodwill " + gw + "/" + req + " not met and insufficient silver (" + availableSilver + "/" + fee + ").");
                }
                if (!RimWorld17LiveCampaignController.CanIssue(1)) return ja ? "決済できません。支払元と在庫を確認してください。" : "Payment failed. Check the home map and stock.";
            }

            string pending11 = RimWorld17ExchangeWorld11.Prepare("pact/" + ck + "/" + kind, 24); if (pending11 != null) return pending11;
            if (fee > 0)
            {
                var plan = new Receipt707("sign/" + MakeTreatyKey(ck, kind), ck, "Silver", fee);
                if (kind == SixNationTreatyKind.TradeCompact)
                    plan.Add(CultureTradeGoods[idx], 1, false, null).Add("Silver", 120, false, null);
                else if (kind == SixNationTreatyKind.MutualDefensePact) plan.Add("Steel", 40, false, null);
                if (plan.Lines.Count == 0 ? !payment.Pay(ThingDefOf.Silver, fee) : !PaymentBook707.Dispatch(payment.Home, plan))
                    return ja ? "署名の決済を確認できません。" : "Charter settlement unconfirmed.";
            }
            if (signedTreatyKeys == null) signedTreatyKeys = new List<string>();
            signedTreatyKeys.Add(MakeTreatyKey(ck, kind));

            // Apply tangible RimWorld gameplay effects immediately on signing
            if (kind == SixNationTreatyKind.TradeCompact)
            {
                live.ApplyPaidRelation11(ck, 5);
            }
            else if (kind == SixNationTreatyKind.CulturalFellowship)
            {
                live.ApplyPaidRelation11(ck, 8);
                GrantColonyThought("INH_Thought_" + CulturePascal[idx] + "_TreatyHope");
            }
            else
            {
                live.ApplyPaidRelation11(ck, 10);
            }

            string nationName = ja ? CultureJa[idx] : CultureEn[idx];
            string treatyName = TreatyLabel(kind, ja);
            string msg = ja
                ? (nationName + "と『" + treatyName + "』を正式締結しました！")
                : ("Formally signed " + treatyName + " with " + nationName + "!");

            try
            {
                Find.LetterStack.ReceiveLetter(
                    ja ? ("条約締結：" + nationName + "・" + treatyName) : ("Treaty Signed: " + nationName + " " + treatyName),
                    msg + (ja
                        ? "\n\n通商条約は特注端末の10%割引と10日ごとの配当便、文化交流協定は入植者の士気向上、相互防衛条約は防衛物資と緊急援軍支援をもたらします。"
                        : "\n\nTrade Compacts grant 10% order discounts and 10-day dividend pods, Cultural Fellowships boost morale, and Mutual Defense Pacts deliver defense supplies."),
                    LetterDefOf.PositiveEvent);
            }
            catch (Exception ex) { Log.Warning("[Inheritance.World] SignTreaty letter warning: " + ex.Message); }

            return msg;
        }

        public string ClaimTradeDividends()
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            int compacts = TradeCompactCount;
            if (compacts <= 0)
                return ja ? "先にいずれかの国家と『通商条約』を締結してください。" : "Sign at least one Trade Compact first.";
            if (!IsDividendReady)
            {
                int rem = DaysUntilNextDividend;
                return ja
                    ? ("次回の通商配当便まであと " + rem + " 日です。")
                    : ("Next trade dividend shipment arrives in " + rem + " days.");
            }
            Map home = FindPlayerHomeMap();
            if (home == null) return ja ? "本拠地マップが見つかりません。" : "Player home map is unavailable.";

            var ledger = RimWorld17TradeLedgerAndTariffController.Current;
            if (ledger == null || totalDividendsClaimed < 0 || totalDividendsClaimed == int.MaxValue)
                return ja ? "配当台帳を確認できません。" : "Dividend ledger unavailable.";
            int serial = totalDividendsClaimed + 1;
            int day = CurrentDay();
            var nations = new List<string>();
            int silverTotal = compacts * 140;
            var bundle = new List<Thing>();
            int silverLimit = Math.Max(1, Math.Min(500, ThingDefOf.Silver.stackLimit));
            int remSilver = silverTotal;
            while (remSilver > 0)
            {
                int chunk = Math.Min(remSilver, silverLimit);
                Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                silver.stackCount = chunk;
                bundle.Add(silver);
                remSilver -= chunk;
            }

            for (int i = 0; i < CultureKeys.Length; i++)
            {
                if (!HasTreaty(CultureKeys[i], SixNationTreatyKind.TradeCompact)) continue;
                ThingDef gdef = DefDatabase<ThingDef>.GetNamedSilentFail(CultureTradeGoods[i]);
                if (gdef == null) return ja ? "配当の特産品が見つかりません。" : "Dividend goods unavailable.";
                Thing g = ThingMaker.MakeThing(gdef, GenStuff.DefaultStuffFor(gdef));
                g.stackCount = 1;
                bundle.Add(g);
                nations.Add(CultureKeys[i]);
            }
            if (nations.Count != compacts)
                return ja ? "配当の対象国が変わりました。" : "Dividend nations changed.";

            try
            {
                IntVec3 spot = DropCellFinder.TradeDropSpot(home);
                if (!ledger.TryPostDelivery(false, serial, nations, 140, delegate
                {
                    DropPodUtility.DropThingsNear(spot, home, bundle, 110, false, false, true, false);
                }))
                    return ja ? "配当の記帳を保留中です。" : "Dividend posting blocked.";
            }
            catch (Exception ex)
            {
                Log.Warning("[Inheritance.World] ClaimTradeDividends drop warning: " + ex.Message);
                return ja ? "配当の受付を確認できません。再送を停止しました。" : "Dividend unconfirmed. Resend blocked.";
            }

            lastDividendDay = day;
            totalDividendsClaimed = serial;

            return ja
                ? ("通商条約（" + compacts + "カ国）の定期配当便（シルバー " + silverTotal + "＋各国特産品）を受領しました！")
                : ("Claimed trade compact dividends from " + compacts + " nations (" + silverTotal + " silver + specialty goods)!");
        }

        public string ConveneGrandCouncil(string decreeId)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17LiveCampaignController live = RimWorld17LiveCampaignController.Current;
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (live == null || host == null || !host.IsEnabled)
                return ja ? "先に継承圏キャンペーンを開始してください。" : "Activate the Inheritance campaign first.";
            if (!IsCouncilReady)
            {
                int rem = DaysUntilNextCouncil;
                return ja
                    ? ("次回の六国家合同評議会はあと " + rem + " 日後に招集できます。")
                    : ("Next Six-Nation Grand Council can be convened in " + rem + " days.");
            }

            Map home = FindPlayerHomeMap();
            string d = String.IsNullOrEmpty(decreeId) ? "trade_charter" : decreeId;
            string titleJa;
            string titleEn;
            string effectJa;
            string effectEn;

            if (totalCouncilSessionsHeld == int.MaxValue) return ja ? "評議会記録が上限です。" : "Council record limit reached.";
            string pending11 = RimWorld17ExchangeWorld11.Prepare("council/" + d, 24); if (pending11 != null) return pending11;
            var plan = new Receipt707("council/" + totalCouncilSessionsHeld, d, "Silver", 400);
            if (d == "swarm_containment") plan.Add("Steel", 60, false, null).Add("ComponentIndustrial", 2, false, null);
            else if (d == "frontier_relief") plan.Add("MedicineIndustrial", 8, false, null).Add("MealSurvivalPack", 12, false, null);
            else if (d == "trade_charter") plan.Add("Silver", 320, false, null);
            else if (d != "heritage_charter") return ja ? "無効な議案です。" : "Invalid decree.";
            if (plan.Lines.Count == 0 && !HomePayment.On(home).Pay(ThingDefOf.Silver, 400)) return "開催費のシルバー400が必要です。";
            if (plan.Lines.Count != 0 && !PaymentBook707.Dispatch(home, plan))
                return ja ? "支援の発送を確認できません。" : "Council shipment unconfirmed.";
            lastCouncilDay = CurrentDay();
            totalCouncilSessionsHeld++;
            lastCouncilDecreeId = d;
            if (String.Equals(d, "swarm_containment", StringComparison.Ordinal))
            {
                titleJa = "還元群共同包囲網";
                titleEn = "Joint Swarm Containment";
                RimWorld17CityDefenseAndLiberationController defCtrl = RimWorld17CityDefenseAndLiberationController.Current;
                if (defCtrl != null && defCtrl.ActiveSieges.Count > 0)
                {
                    defCtrl.ActiveSieges[0].severity = Math.Max(1, defCtrl.ActiveSieges[0].severity - 1);
                }
                effectJa = "六国家の共同防衛網を発令！スチール 60・コンポーネント 2 が投下され、包囲都市の防衛猶予が延長されました。";
                effectEn = "Joint containment enacted! 60 Steel and 2 Components delivered and active siege timers extended.";
            }
            else if (String.Equals(d, "heritage_charter", StringComparison.Ordinal))
            {
                titleJa = "文化遺産保護憲章";
                titleEn = "Cultural Heritage Charter";
                for (int i = 0; i < CultureKeys.Length; i++) live.ApplyPaidRelation11(CultureKeys[i], 5);
                GrantColonyThought("INH_Thought_Starmound_TreatyHope");
                effectJa = "六国家すべてと文化保護憲章を採択！全 6 国家の友好度が +5 上昇し、入植者の士気が高まりました。";
                effectEn = "Cultural Heritage Charter adopted! All 6 nations gained +5 goodwill and colonists gained treaty hope.";
            }
            else if (String.Equals(d, "frontier_relief", StringComparison.Ordinal))
            {
                titleJa = "辺境・難民復興基金";
                titleEn = "Frontier & Refugee Relief Fund";
                for (int i = 0; i < CultureKeys.Length; i++) live.ApplyPaidRelation11(CultureKeys[i], 3);
                effectJa = "六国家復興基金から医薬品 8・非常食 12 が届き、全 6 国家の友好度が +3 上昇しました。";
                effectEn = "Relief Fund delivered 8 Industrial Medicine and 12 Survival Meals, raising all 6 nations' goodwill by +3.";
            }
            else
            {
                d = "trade_charter";
                titleJa = "全土通商振興令";
                titleEn = "Continent-Wide Trade Charter";

                for (int i = 0; i < CultureKeys.Length; i++) live.ApplyPaidRelation11(CultureKeys[i], 3);
                effectJa = "全土通商振興令を可決！奨励金 320 シルバーが投下され、全 6 国家の友好度が +3 上昇しました。";
                effectEn = "Trade Charter passed! 320 Silver delivered and all 6 nations gained +3 goodwill.";
            }



            try
            {
                Find.LetterStack.ReceiveLetter(
                    ja ? ("六国家合同評議会：" + titleJa) : ("Six-Nation Grand Council: " + titleEn),
                    ja ? effectJa : effectEn,
                    LetterDefOf.PositiveEvent);
            }
            catch (Exception ex) { Log.Warning("[Inheritance.World] GrandCouncil letter warning: " + ex.Message); }

            return ja ? effectJa : effectEn;
        }

        public static string TreatyLabel(SixNationTreatyKind kind, bool ja)
        {
            if (kind == SixNationTreatyKind.TradeCompact) return ja ? "通商条約" : "Trade Compact";
            if (kind == SixNationTreatyKind.CulturalFellowship) return ja ? "文化交流協定" : "Cultural Fellowship";
            return ja ? "相互防衛条約" : "Mutual Defense Pact";
        }

        private static int CurrentDay()
        {
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host != null && host.IsEnabled && host.Campaign != null) return host.Campaign.CurrentDay;
            return Find.TickManager == null ? 0 : (Find.TickManager.TicksGame / 60000);
        }

        private static Map FindPlayerHomeMap()
        {
            return HomePayment.Current.Home;
        }

        private static void GrantColonyThought(string thoughtDefName)
        {
            try
            {
                ThoughtDef td = DefDatabase<ThoughtDef>.GetNamedSilentFail(thoughtDefName);
                if (td == null) return;
                Map home = FindPlayerHomeMap();
                if (home == null || home.mapPawns == null || home.mapPawns.FreeColonists == null) return;
                foreach (Pawn p in home.mapPawns.FreeColonists)
                {
                    if (p != null && p.needs != null && p.needs.mood != null && p.needs.mood.thoughts != null && p.needs.mood.thoughts.memories != null)
                        p.needs.mood.thoughts.memories.TryGainMemory(td);
                }
            }
            catch (Exception ex) { Log.Warning("[Inheritance.World] GrantColonyThought warning: " + ex.Message); }
        }
    }

    public sealed class RimWorld17SixNationTreatyWindow : Window
    {
        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] CultureJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] CultureEn = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

        private Vector2 scroll;
        private string feedback;
        public override Vector2 InitialSize { get { return !summary.Expanded ? WindowUi.Size(650f, 284f) : WindowUi.Size(920f, 660f); } }

        public RimWorld17SixNationTreatyWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = false;
        }

        private void Report(string msg)
        {
            feedback = msg;
            if (!String.IsNullOrEmpty(msg))
                Messages.Message(msg, MessageTypeDefOf.NeutralEvent, false);
        }

        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        private readonly DashboardSummary summary = new DashboardSummary();

        private string[] SummaryLines(bool ja)
        {
            var ctrl = RimWorld17SixNationTreatyController.Current;
            int signed = ctrl == null ? 0 : ctrl.SignedTreatyCount;
            return new[] { ja ? "外交と条約" : "Diplomacy & treaties",
                signed == 0 ? (ja ? "条約なし（交渉で締結）" : "No treaties · negotiate to sign") :
                    (ja ? "締結済み " : "Signed ") + signed + " / 18",
                signed == 0 ? "" : (ja ? "通商条約 " : "Trade compacts ") + ctrl.TradeCompactCount,
                ja ? "交渉と評議会" : "Treaties & council",
                ctrl == null ? "" : (ja ? "評議会開催 " : "Councils held ") + ctrl.TotalCouncilSessionsHeld };
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                summary.Draw(this, inRect, ref viewportScroll, 850f, 420f, doCloseButton, DrawContents, SummaryLines);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17SixNationTreatyController ctrl = RimWorld17SixNationTreatyController.Current;

            float y = 0f;
            Text.Font = GameFont.Medium;
            WindowUi.Label(new Rect(0, y, inRect.width, 32f),
                ja ? "六国家条約と合同評議会" : "Six-Nation Treaties & Grand Council");
            Text.Font = GameFont.Small;
            y += 36f;

            if (ctrl == null)
            {
                WindowUi.Label(new Rect(0, y, inRect.width, 28f), ja ? "ワールド状態が初期化されていません。" : "World controller is unavailable.");
                return;
            }

            var signedRect = new Rect(0, y, 234f, 26f);
            WindowUi.Label(signedRect, (ja ? "締結済み　" : "Signed   ") + ctrl.SignedTreatyCount + " / 18");
            TooltipHandler.TipRegion(signedRect, (ja ? "通商配当　" : "Dividends   ") + ctrl.TotalDividendsClaimed +
                (ja ? "　合同評議会　" : "   Councils   ") + ctrl.TotalCouncilSessionsHeld);
            WindowUi.Label(new Rect(256f, y, inRect.width - 256f, 26f), ctrl.IsCouncilReady ?
                (ja ? "合同評議会　銀400" : "Grand Council   400 silver") :
                (ja ? "次の評議会まで " + ctrl.DaysUntilNextCouncil + "日" : "Council in " + ctrl.DaysUntilNextCouncil + " days"));
            y += 32f;

            if (!String.IsNullOrEmpty(feedback))
            {
                WindowUi.Label(new Rect(0, y, inRect.width, 24f), feedback);
                y += 26f;
            }

            // Grand Council & Trade Dividend action bar
            string divLabel = ctrl.IsDividendReady
                ? (ja ? ("配当を受領（" + ctrl.TradeCompactCount + "カ国）") : ("Claim Trade Dividends (" + ctrl.TradeCompactCount + ")"))
                : (ja ? ("通商配当（あと" + ctrl.DaysUntilNextDividend + "日）") : ("Dividends (" + ctrl.DaysUntilNextDividend + "d)"));
            float councilWidth = (inRect.width - 250f - 24f) / 4f;
            if (WindowUi.ButtonText(new Rect(0, y, 250f, 30f), divLabel))
                Report(ctrl.ClaimTradeDividends());

            if (WindowUi.ButtonText(new Rect(256f + 0f * (councilWidth + 6f), y, councilWidth, 30f), (ja ? "通商振興" : "Trade")))
                Report(ctrl.ConveneGrandCouncil("trade_charter"));
            if (WindowUi.ButtonText(new Rect(256f + 1f * (councilWidth + 6f), y, councilWidth, 30f), (ja ? "包囲網" : "Swarm")))
                Report(ctrl.ConveneGrandCouncil("swarm_containment"));
            if (WindowUi.ButtonText(new Rect(256f + 2f * (councilWidth + 6f), y, councilWidth, 30f), (ja ? "遺産憲章" : "Heritage")))
                Report(ctrl.ConveneGrandCouncil("heritage_charter"));
            if (WindowUi.ButtonText(new Rect(256f + 3f * (councilWidth + 6f), y, councilWidth, 30f), (ja ? "復興基金" : "Relief")))
                Report(ctrl.ConveneGrandCouncil("frontier_relief"));
            y += 38f;

            Rect listRect = new Rect(0, y, inRect.width, Math.Max(60f, inRect.height - y));
            float viewW = Math.Max(1f, listRect.width - 20f);
            float viewH = Math.Max(listRect.height, CultureKeys.Length * 90f);
            WindowUi.BeginScrollView(listRect, ref scroll, new Rect(0, 0, viewW, viewH));
            try
            {
                float cy = 0f;
                for (int i = 0; i < CultureKeys.Length; i++)
                {
                    string ck = CultureKeys[i];
                    int gw = ctrl.GetGoodwill(ck);
                    Widgets.DrawBoxSolid(new Rect(0, cy, viewW, 82f), new Color(.14f,.17f,.2f,.94f));
                    cy += 10f;
                    WindowUi.Label(new Rect(12, cy, viewW - 24f, 24f),
                        "■ " + (ja ? CultureJa[i] : CultureEn[i]) + (ja ? ("（友好：" + gw + "）") : (" (Goodwill: " + gw + ")")));
                    cy += 30f;

                    float bx = 12f;
                    SixNationTreatyKind[] kinds = { SixNationTreatyKind.TradeCompact, SixNationTreatyKind.CulturalFellowship, SixNationTreatyKind.MutualDefensePact };
                    for (int k = 0; k < kinds.Length; k++)
                    {
                        SixNationTreatyKind tk = kinds[k];
                        bool signed = ctrl.HasTreaty(ck, tk);
                        string lbl = signed
                            ? ("[" + (ja ? "締結済" : "Signed") + "] " + RimWorld17SixNationTreatyController.TreatyLabel(tk, ja))
                            : RimWorld17SixNationTreatyController.TreatyLabel(tk, ja) + (ja ? "　銀" : " Ag ") + (100 + RimWorld17SixNationTreatyController.CharterSilverFeeFor(tk) - (RimWorld17ExchangeWorld11.VisitRank(ck) == 4 ? 30 : 0));
                        if (WindowUi.ButtonText(new Rect(bx, cy, (viewW - 40f) / 3f, 30f), lbl))
                        {
                            Report(ctrl.SignTreaty(ck, tk, true));
                        }
                        bx += (viewW - 16f) / 3f;
                    }
                    cy += 50f;
                }
            }
            finally { Widgets.EndScrollView(); }
        }
    }
}
