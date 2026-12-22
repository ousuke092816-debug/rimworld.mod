using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Board = Inheritance.World.RimWorld17HeroBountyDoctrineComponent;
using Governance = Inheritance.World.RimWorld17TerritoryGovernanceAndIndependenceController;

namespace Inheritance.World
{
    [StaticConstructorOnStartup]
    public sealed class RimWorld17HeroBountyDoctrineWindow : Window
    {
        private static readonly Color Panel = new Color(.12f, .16f, .20f);
        private static readonly Color Selected = new Color(.17f, .31f, .34f);
        private static readonly Color Mint = new Color(.48f, .85f, .76f);
        private static readonly Color Gold = new Color(.97f, .80f, .46f);
        private static readonly Color Muted = new Color(.72f, .79f, .85f);
        private static readonly Color Amber = new Color(1f, .56f, .36f);
        private static readonly Color Inset = new Color(.075f, .105f, .135f);
        private static readonly string[] TabsJa = { "英雄名鑑", "圏内依頼掲示板", "国家方針" };
        private static readonly string[] TabsEn = { "National Heroes", "Sphere Bounty Board", "National Doctrine" };
        private static readonly string[] FiltersJa = { "すべて", "募集中", "受注中" };
        private static readonly string[] FiltersEn = { "All", "Available", "Accepted" };
        private static readonly string[] StatusJa = { "本国待機", "共闘中", "加入済み", "決闘中", "敗北" };
        private static readonly string[] StatusEn = { "In nation", "Visiting", "Recruited", "Duel active", "Defeated" };
        private static readonly string[] DoctrineJa = { "未採択", "開拓商業国家", "鉄壁防衛国家", "継承学術国家", "六国融和国家" };
        private static readonly string[] DoctrineEn = { "No doctrine", "Frontier Commerce", "Iron Bastion",
            "Archival Academy", "Six-Nation Harmony" };
        private static readonly string[] EffectsJa = {
            "交渉力 +20%　取引価格改善 +15%　移動速度 +0.25",
            "被ダメージ −10%　射撃精度 +3　近接命中 +3",
            "研究速度 +30%　学習速度 +25%　精神感応性 +15%",
            "社交影響力 +25%　精神崩壊の限界 −6%　作業速度 +8%"
        };
        private static readonly string[] EffectsEn = {
            "Negotiation +20%   ·   Trade price improvement +15%   ·   Move speed +0.25",
            "Incoming damage −10%   ·   Shooting accuracy +3   ·   Melee hit chance +3",
            "Research +30%   ·   Learning +25%   ·   Psychic sensitivity +15%",
            "Social impact +25%   ·   Mental break threshold −6%   ·   Work speed +8%"
        };
        private static readonly string[] FocusJa = { "交易と移動", "拠点の防衛", "研究と育成", "外交と生産" };
        private static readonly string[] FocusEn = { "Trade & travel", "Home defense", "Research & training", "Diplomacy & work" };

        private readonly Vector2[] scroll = new Vector2[3];
        private readonly List<BountyContractRecord> visible = new List<BountyContractRecord>();
        private Vector2 viewport;
        private int tab, filter;
        private bool ja, success;
        private string feedback;
        private Action pending;

        static RimWorld17HeroBountyDoctrineWindow()
        {
            Board.OpenWindowAction = delegate { Find.WindowStack.Add(new RimWorld17HeroBountyDoctrineWindow()); };
            BindVaultHooks();
        }

        // Optional sibling module. Resolve its public delegates once, without a compile-time
        // reference to the vault or a static reference to a component from an old world.
        private static void BindVaultHooks()
        {
            Type vault = typeof(Board).Assembly.GetType("Inheritance.World.RimWorld17AncientVaultComponent");
            if (vault == null || Board.RequestSpawnVaultNear != null) return;
            var spawn = vault.GetField("RegisterSpawnHook");
            var clear = vault.GetField("OnVaultCleared");
            if (spawn == null || !spawn.IsStatic || clear == null || !clear.IsStatic || clear.IsInitOnly ||
                clear.FieldType != typeof(Action<int>)) return;
            Func<int, int> request = spawn.GetValue(null) as Func<int, int>;
            if (request == null) return;
            Action<int> notify = (Action<int>)clear.GetValue(null);
            notify += delegate(int tile) {
                Board board = Board.Current;
                if (board != null) board.NotifyVaultCleared(tile);
            };
            clear.SetValue(null, notify);
            Board.RequestSpawnVaultNear = request;
        }

        public RimWorld17HeroBountyDoctrineWindow() : this(0) { }

        public RimWorld17HeroBountyDoctrineWindow(int initialTab)
        {
            tab = Mathf.Clamp(initialTab, 0, 2);
            doCloseX = true;
            draggable = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize { get { return WindowUi.Size(980f, 680f); } }

        public override void PostOpen()
        {
            base.PostOpen();
            windowRect = WindowUi.ClearLearningHelper(windowRect);
            if (Board.Current != null) Board.Current.RefreshBoard();
        }

        internal static string HeroDoctrineSummary(bool ja)
        {
            Board board = Board.Current;
            if (board == null) return ja ? "英雄の情報なし" : "Heroes unavailable";
            int recruited = 0, visiting = 0;
            foreach (NationalHeroRecord h in board.Model.Heroes)
            {
                if (h.Status == NationalHeroStatus.Recruited) recruited++;
                if (h.Status == NationalHeroStatus.AlliedVisit) visiting++;
            }
            return String.Format(ja ? "加入 {0}/6　共闘 {1}　{2}" : "Recruited {0}/6   ·   Visiting {1}   ·   {2}",
                recruited, visiting, (ja ? DoctrineJa : DoctrineEn)[(int)board.Model.ActiveDoctrine]);
        }

        internal static string BountySummary(bool ja)
        {
            Board board = Board.Current;
            if (board == null) return ja ? "依頼情報なし" : "Board unavailable";
            int available = 0, accepted = 0;
            foreach (BountyContractRecord b in board.Model.Contracts)
            {
                if (b.ExpiryDay <= Governance.Day) continue;
                if (b.Status == BountyStatus.Available) available++;
                if (b.Status == BountyStatus.Accepted) accepted++;
            }
            return String.Format(ja ? "募集中 {0}件　受注中 {1}件" : "{0} available   ·   {1} accepted", available, accepted);
        }

        public override void DoWindowContents(Rect inRect)
        {
            ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            pending = null;
            WindowUi.Draw(inRect, ref viewport, 820f, 480f, doCloseButton, Draw);
            // Never open letters, jump to the world or change a collection inside a scroll view.
            if (pending != null) pending();
        }

        private static void Label(Rect area, string text, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            GUI.color = color;
            Text.Anchor = anchor;
            WindowUi.Label(area, text);
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }

        private static bool Select(Rect area, string text, bool selected)
        {
            Widgets.DrawBoxSolid(area, selected ? Selected : Panel);
            Widgets.DrawHighlightIfMouseover(area);
            Label(area, text, selected ? Mint : Color.white, TextAnchor.MiddleCenter);
            if (selected) Widgets.DrawBoxSolid(new Rect(area.x, area.yMax - 3f, area.width, 3f), Mint);
            return Widgets.ButtonInvisible(area);
        }

        private static void Badge(Rect area, string text, Color color)
        {
            Widgets.DrawBoxSolid(area, Inset);
            Label(area.ContractedBy(2f), text, color, TextAnchor.MiddleCenter);
        }

        private void Result(bool ok, string msg)
        {
            success = ok;
            feedback = msg;
        }

        private void Draw(Rect area)
        {
            Board board = Board.Current;
            Text.WordWrap = false;
            Text.Font = GameFont.Medium;
            Label(new Rect(0f, 0f, 350f, 34f), ja ? "英雄と国家運営" : "Heroes & National Affairs", Gold);
            Text.Font = GameFont.Small;
            Label(new Rect(354f, 0f, area.width - 354f, 34f), tab == 1 ? BountySummary(ja) : HeroDoctrineSummary(ja),
                Muted, TextAnchor.MiddleRight);
            float step = (area.width + 6f) / 3f;
            for (int i = 0; i < 3; i++)
                if (Select(new Rect(i * step, 40f, step - 6f, 36f), (ja ? TabsJa : TabsEn)[i], tab == i) && tab != i)
                {
                    tab = i;
                    feedback = null;
                }

            Rect body = new Rect(0f, 86f, area.width, area.height - 134f);
            if (board == null || Find.TickManager == null || Find.WorldGrid == null || Find.WorldGrid.Surface == null)
            {
                Label(body, ja ? "世界の情報を取得できません。" : "World data unavailable.", Muted, TextAnchor.MiddleCenter);
                return;
            }
            string hint;
            if (tab == 0)
            {
                Heroes(body, board);
                hint = ja ? "共闘は友好度60以上で3日間。正式勧誘には友好度85以上、都市ランク3以上と銀1500が必要です。" :
                    "Aid lasts 3 days at 60+ goodwill. Recruitment needs 85+ goodwill, a tier 3 home and 1,500 silver.";
            }
            else if (tab == 1)
            {
                Bounties(body, board);
                hint = ja ? "掲示板は5日ごとに更新されます。受注した依頼の期限は受注日から10日です。" :
                    "Offers rotate every 5 days. Accepted contracts remain open for 10 days from acceptance.";
            }
            else
            {
                Doctrines(body, board);
                hint = ja ? "すべての本拠地の入植者に適用されます。初回は即時採択、以後は10日ごとに変更可能です。" :
                    "Applies to colonists at every home. Choose freely the first time, then change every 10 days.";
            }
            Text.WordWrap = true;
            Label(new Rect(0f, body.yMax + 2f, area.width, 46f), feedback ?? hint,
                feedback == null ? Muted : success ? Mint : Amber);
        }

        private void Rows(Rect area, int count, float height, Action<Rect, int> draw)
        {
            if (count == 0)
            {
                scroll[tab] = Vector2.zero;
                Label(area, ja ? "該当する依頼はありません。" : "No contracts match this filter.", Muted, TextAnchor.MiddleCenter);
                return;
            }
            Rect view = new Rect(0f, 0f, area.width - 20f, count * height);
            scroll[tab].y = HubLayout.Clamp(scroll[tab].y, view.height, area.height);
            WindowUi.BeginScrollView(area, ref scroll[tab], view);
            try
            {
                for (int i = Math.Max(0, Mathf.FloorToInt(scroll[tab].y / height)); i < count && i * height < scroll[tab].y + area.height; i++)
                {
                    Rect card = new Rect(0f, i * height, view.width, height - 6f);
                    Widgets.DrawBoxSolid(card, Panel);
                    draw(card, i);
                }
            }
            finally { Widgets.EndScrollView(); }
        }

        private static void Stripe(Rect card, string culture)
        {
            int index = Array.IndexOf(Nations11.Keys, culture);
            if (index >= 0)
                Widgets.DrawBoxSolid(new Rect(0f, card.y, 6f, card.height),
                    RimWorld17WorldTerritoryOverlay.TerritoryColor(index, true, false));
        }

        private void Heroes(Rect body, Board board)
        {
            Map home = HomePayment.Capture().Home;
            int tier = Board.CityTier(home);
            Rows(body, board.Model.Heroes.Count, 116f, delegate(Rect card, int i) {
                NationalHeroRecord h = board.Model.Heroes[i];
                Faction nation = Board.Nation(h.CultureId);
                Stripe(card, h.CultureId);
                float x = card.width - 222f, y = card.y;
                bool visitor = h.Status == NationalHeroStatus.AlliedVisit;
                bool returning = h.Status == NationalHeroStatus.InNation && h.VisitEndTick > 0;
                bool free = h.Status == NationalHeroStatus.InNation && !returning && h.CooldownUntilDay <= Governance.Day;
                bool hostile = nation != null && nation.HostileTo(Faction.OfPlayer);
                int goodwill = nation == null ? 0 : nation.PlayerGoodwill;
                Label(new Rect(18f, y + 5f, x - 178f, 30f), h.Name(ja), Color.white);
                Badge(new Rect(x - 154f, y + 6f, 138f, 28f), returning ? (ja ? "帰国待ち" : "Awaiting return") :
                    (ja ? StatusJa : StatusEn)[(int)h.Status],
                    h.Status == NationalHeroStatus.DuelActive ? Amber : visitor || h.Status == NationalHeroStatus.Recruited ? Mint : Gold);
                string relation = nation == null ? (ja ? "連絡不能" : "Unavailable") :
                    String.Format(ja ? "友好度 {0:+0;-0;0}" : "Goodwill {0:+0;-0;0}", goodwill);
                Label(new Rect(18f, y + 37f, x - 34f, 28f),
                    CanonicalCultureNames.Get(h.CultureId, ja) + "   ·   " + relation, hostile ? Amber : Gold);
                string detail;
                if (visitor)
                    detail = String.Format(ja ? "滞在はあと約{0}時間" : "Visit ends in about {0} hours",
                        Mathf.CeilToInt(Math.Max(0, h.VisitEndTick - Governance.Tick) / (float)GenDate.TicksPerHour));
                else if (returning)
                    detail = ja ? "共闘期間が終わり、帰国できる状態になるのを待っています。" :
                        "The visit has ended. The hero will leave when able.";
                else if (h.Status == NationalHeroStatus.InNation && !free)
                    detail = String.Format(ja ? "再要請まであと{0}日" : "Available again in {0} days", h.CooldownUntilDay - Governance.Day);
                else if (h.Status == NationalHeroStatus.Defeated)
                    detail = h.DefeatedCount > 0 ? (ja ? "決闘に勝利し、報酬を受領済みです。" : "Duel won. Reward delivered.") :
                        (ja ? "この英雄は戦死しました。" : "This hero has fallen.");
                else if (h.Status == NationalHeroStatus.Recruited)
                    detail = ja ? "あなたの入植地に所属しています。" : "A permanent member of your colony.";
                else if (hostile || goodwill <= -50 || h.Status == NationalHeroStatus.DuelActive)
                    detail = ja ? "決闘勝利　銀1200 ＋ 文化遺物1点" : "Duel victory   ·   1,200 silver + a cultural heirloom";
                else detail = (ja ? "本拠地の都市ランク " : "Home city tier ") + tier +
                    (ja ? "　共闘後の休養 12日" : "   ·   Rest after a visit 12 days");
                Label(new Rect(18f, y + 70f, x - 34f, 28f), detail, Muted);
                if (nation == null || home == null || (!free && !visitor)) return;
                if (free && (hostile || goodwill <= -50))
                {
                    Label(new Rect(x, y + 10f, 208f, 30f), hostile ? (ja ? "精鋭護衛4名" : "4 elite guards") :
                        (ja ? "敵対化・精鋭護衛4名" : "Starts war · 4 elites"), Amber,
                        TextAnchor.MiddleCenter);
                    if (WindowUi.ButtonText(new Rect(x, y + 53f, 208f, 36f), ja ? "決闘を申し込む" : "Challenge to a duel"))
                        pending = delegate { string msg; Result(board.ChallengeHeroDuel(h.CultureId, ja, out msg), msg); };
                    return;
                }
                if (free && WindowUi.ButtonText(new Rect(x, y + 14f, 208f, 36f), ja ? "3日間の共闘要請" : "Request 3 days of aid",
                    true, true, !hostile && goodwill >= 60))
                    pending = delegate { string msg; Result(board.RequestHeroAlliedAid(h.CultureId, ja, out msg), msg); };
                if (WindowUi.ButtonText(new Rect(x, y + 60f, 208f, 36f), ja ? "正式勧誘（1500銀）" : "Recruit (1,500 silver)",
                    true, true, !hostile && goodwill >= 85 && tier >= 3))
                    pending = delegate { string msg; Result(board.RecruitHero(h.CultureId, ja, out msg), msg); };
            });
        }

        private void Bounties(Rect body, Board board)
        {
            for (int i = 0; i < 3; i++)
                if (Select(new Rect(i * 114f, body.y, 108f, 32f), (ja ? FiltersJa : FiltersEn)[i], filter == i))
                {
                    filter = i;
                    feedback = null;
                    scroll[1] = Vector2.zero;
                }
            int days = Math.Max(0, board.Model.LastBoardRefreshDay + HeroBountyDoctrineModel.BoardInterval - Governance.Day);
            Label(new Rect(350f, body.y, body.width - 484f, 32f),
                String.Format(ja ? "次の更新まで {0}日" : "New offers in {0} days", days), Muted, TextAnchor.MiddleRight);
            if (WindowUi.ButtonText(new Rect(body.xMax - 118f, body.y, 118f, 32f), ja ? "更新" : "Refresh"))
                pending = delegate {
                    board.RefreshBoard();
                    Result(true, BountySummary(ja));
                };

            visible.Clear();
            foreach (BountyContractRecord b in board.Model.Contracts)
            {
                if (!b.Active || b.ExpiryDay <= Governance.Day ||
                    (filter == 1 && b.Status != BountyStatus.Available) || (filter == 2 && b.Status != BountyStatus.Accepted)) continue;
                visible.Add(b);
            }
            Rows(new Rect(0f, body.y + 40f, body.width, body.height - 40f), visible.Count, 142f, delegate(Rect card, int i) {
                BountyContractRecord b = visible[i];
                bool accepted = b.Status == BountyStatus.Accepted;
                bool harmony = board.Model.ActiveDoctrine == NationalDoctrineKind.SixNationHarmony;
                bool lure = accepted && b.Kind == BountyKind.BanditHunt && !b.Cleared && !b.Engaged;
                if (accepted) Widgets.DrawBoxSolid(card, Selected);
                Stripe(card, b.IssuerCultureId);
                float x = card.width - 222f, y = card.y;
                string title = CanonicalCultureNames.Get(b.IssuerCultureId, ja) + "   /   " + (ja ? b.TitleJa : b.TitleEn);
                Label(new Rect(18f, y + 5f, x - 154f, 30f), title, Color.white);
                Badge(new Rect(x - 128f, y + 6f, 114f, 28f),
                    b.Cleared ? (ja ? "目標達成" : "Cleared") : (ja ? FiltersJa : FiltersEn)[accepted ? 2 : 1],
                    accepted ? Mint : Gold);
                Text.WordWrap = true;
                Label(new Rect(18f, y + 36f, x - 32f, 50f), Objective(b), Muted);
                Text.WordWrap = false;
                string reward = String.Format(ja ? "銀 {0}　友好度 +{1}" : "{0} silver   ·   +{1} goodwill",
                    b.Silver(harmony), b.Goodwill(harmony));
                if (b.Kind == BountyKind.AncientVault) reward += ja ? "　遺物1点" : "   ·   1 heirloom";
                if (harmony) reward += ja ? "　融和特典込み" : "   ·   Harmony included";
                Label(new Rect(18f, y + 93f, x - 32f, 30f), reward, Gold);
                int left = b.ExpiryDay - Governance.Day;
                Label(new Rect(x, y + 5f, 208f, 28f), String.Format(ja ? "残り {0}日" : "{0} days left", left),
                    left <= 1 ? Amber : Muted, TextAnchor.MiddleCenter);
                string action = !accepted ? (ja ? "受注する" : "Accept contract") :
                    lure ? (ja ? "山賊首領を誘い出す" : "Lure the warlord") :
                    (ja ? "納品・完了報告" : "Deliver / Report");
                if (WindowUi.ButtonText(new Rect(x, y + 40f, 208f, 36f), action))
                    pending = delegate {
                        string msg;
                        bool ok = accepted ? board.CompleteBounty(b.Id, ja, out msg) : board.AcceptBounty(b.Id, ja, out msg);
                        if (ok && !accepted && filter == 1) { filter = 2; scroll[1] = Vector2.zero; }
                        Result(ok, msg);
                    };
                if (b.TargetTile >= 0 && b.TargetTile < Find.WorldGrid.Surface.TilesCount && !b.Cleared &&
                    WindowUi.ButtonText(new Rect(x, y + 85f, 208f, 36f), ja ? "目標地点を見る" : "View target"))
                    pending = delegate { Jump(b.TargetTile); };
            });
        }

        private string Objective(BountyContractRecord b)
        {
            if (b.Cleared) return ja ? "目標を達成しました。完了報告で報酬を受け取れます。" :
                "Objective complete. Report to claim the reward.";
            if (b.RequestedCount > 0)
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(b.RequestedDefName);
                string item = def == null ? b.RequestedDefName : def.LabelCap.ToString();
                string detail = (ja ? b.DescJa : b.DescEn) + "  " + item + " × " + b.RequestedCount;
                if (b.Kind == BountyKind.WarSupply)
                    detail += String.Format(ja ? "（不足時は銀{0}で代納）" : " (if short, pay {0} silver)", b.SupplyPrice);
                return detail;
            }
            if (b.Kind == BountyKind.BanditHunt && b.Status == BountyStatus.Accepted)
            {
                if (b.RaiderIds.Count > 0)
                    return String.Format(ja ? "襲撃中の混成山賊を全員倒す。残り{0}名。" :
                        "Defeat the mixed bandits attacking your home. {0} remaining.", b.RaiderIds.Count);
                if (!String.IsNullOrEmpty(b.WarlordThingId))
                    return ja ? "本拠地に現れた山賊首領を倒す。" : "Defeat the warlord who attacked your home.";
                int hours = Mathf.CeilToInt(Math.Max(0, b.ArrivalTick - Governance.Tick) / (float)GenDate.TicksPerHour);
                return String.Format(ja ? "今すぐ首領を誘い出すか、約{0}時間後に本拠地で迎撃する。" :
                    "Lure the warlord now or intercept the squad at home in about {0} hours.", hours);
            }
            return (ja ? b.DescJa : b.DescEn) + (b.TargetTile < 0 ? "" : "  #" + b.TargetTile);
        }

        private void Jump(int tile)
        {
            Close();
            var hub = Find.WindowStack.WindowOfType<RimWorld17InheritanceHubWindow>();
            if (hub != null) hub.Close(false);
            var main = Find.WindowStack.WindowOfType<RimWorld17MainTabBridge>();
            if (main != null) main.Close(false);
            CameraJumper.TryJump(new GlobalTargetInfo(new PlanetTile(tile, 0)));
        }

        private void Doctrines(Rect body, Board board)
        {
            int wait = board.Model.SwitchDaysLeft(Governance.Day);
            string timing = wait > 0 ? String.Format(ja ? "方針変更まであと{0}日" : "Next change in {0} days", wait) :
                (ja ? "今すぐ採択できます" : "Ready to adopt");
            Label(new Rect(0f, body.y, body.width, 30f), timing, wait > 0 ? Gold : Mint);
            Rows(new Rect(0f, body.y + 36f, body.width, body.height - 36f), 4, 118f, delegate(Rect card, int i) {
                NationalDoctrineKind kind = (NationalDoctrineKind)(i + 1);
                bool active = board.Model.ActiveDoctrine == kind;
                if (active) Widgets.DrawBoxSolid(card, Selected);
                Widgets.DrawBoxSolid(new Rect(0f, card.y, 6f, card.height), active ? Mint : Gold);
                float x = card.width - 222f, y = card.y;
                Label(new Rect(18f, y + 6f, 222f, 30f), (ja ? DoctrineJa : DoctrineEn)[i + 1], active ? Mint : Gold);
                Label(new Rect(248f, y + 6f, x - 260f, 30f), (ja ? FocusJa : FocusEn)[i], Muted);
                Text.WordWrap = true;
                Label(new Rect(18f, y + 36f, x - 32f, 48f), (ja ? EffectsJa : EffectsEn)[i], Color.white);
                Text.WordWrap = false;
                if (kind == NationalDoctrineKind.SixNationHarmony)
                    Label(new Rect(18f, y + 82f, x - 32f, 26f),
                        ja ? "依頼報酬　銀 +25%　友好度 +5" : "Bounty rewards   ·   +25% silver   ·   +5 goodwill", Mint);
                Badge(new Rect(x, y + 14f, 208f, 28f), active ? (ja ? "採択中" : "Active doctrine") :
                    wait > 0 ? timing : (ja ? "採択可能" : "Available"), active ? Mint : Muted);
                if (!active && WindowUi.ButtonText(new Rect(x, y + 56f, 208f, 36f),
                    ja ? "この方針を採択する" : "Adopt this doctrine", true, true, wait == 0))
                    pending = delegate { string msg; Result(board.SetDoctrine(kind, ja, out msg), msg); };
            });
        }
    }
}
