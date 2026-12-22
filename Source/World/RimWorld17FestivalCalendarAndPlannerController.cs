using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class PlannedFestivalRecord : IExposable
    {
        public int Season;
        public int Culture;
        public int Tick;
        public int Goodwill;
        public void ExposeData()
        {
            Scribe_Values.Look(ref Season, "INH_FestivalPlan_Season", 0);
            Scribe_Values.Look(ref Culture, "INH_FestivalPlan_Culture", 0);
            Scribe_Values.Look(ref Tick, "INH_FestivalPlan_Tick", 0);
            Scribe_Values.Look(ref Goodwill, "INH_FestivalPlan_Goodwill", 0);
        }
    }

    public sealed class RimWorld17FestivalCalendarAndPlannerController : WorldComponent
    {
        public static readonly string[] Keys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        public static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        public static readonly string[] NamesJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private List<PlannedFestivalRecord> history = new List<PlannedFestivalRecord>();
        private int total;
        private static readonly string[] Seasons = { "Spring", "Summer", "Autumn", "Winter" };
        private List<int> scores = new List<int>(new int[24]);
        public RimWorld17FestivalCalendarAndPlannerController(RimWorld.Planet.World world) : base(world) { }
        public static RimWorld17FestivalCalendarAndPlannerController Current { get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17FestivalCalendarAndPlannerController>(); } }
        public int Total { get { return total; } }
        public List<PlannedFestivalRecord> History { get { return history; } }
        public static int Guest(int culture) { if (culture < 0 || culture >= 6) throw new ArgumentOutOfRangeException("culture"); return (culture + 1) % 6; }
        public static int RequiredSilver(int season) { if (season < 0 || season >= 4) throw new ArgumentOutOfRangeException("season"); return 100; }
        public int BestIndex() { int best = -1; for (int i = 0; i < scores.Count; i++) if (scores[i] > 0 && (best < 0 || scores[i] > scores[best])) best = i; return best; }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref total, "INH_FestivalPlan_Total", 0);
            Scribe_Collections.Look(ref history, "INH_FestivalPlan_History", LookMode.Deep);
            Scribe_Collections.Look(ref scores, "INH_FestivalPlan_Scores", LookMode.Value);
            if (history == null) history = new List<PlannedFestivalRecord>();
            if (scores == null) scores = new List<int>();
            while (scores.Count < 24) scores.Add(0);
        }
        private static void Apply(int index, int gain)
        {
            RimWorld17LiveCampaignController live = RimWorld17LiveCampaignController.Current;
            if (live != null) live.ApplyPaidRelation11(Keys[index], gain);
            if (RimWorld17ExchangeWorld11.Independent) return;
            if (Find.FactionManager == null || Faction.OfPlayer == null) return;
            FactionDef def = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + Names[index]);
            Faction faction = def == null ? null : Find.FactionManager.FirstFactionOfDef(def);
            if (faction != null && !faction.IsPlayer) faction.TryAffectGoodwillWith(Faction.OfPlayer, gain, false, false, null, null);
        }
        public bool Hold(int season, int culture)
        {
            if (season < 0 || season >= 4 || culture < 0 || culture >= 6) return false;
            var live = RimWorld17LiveCampaignController.Current;
            int day = RimWorld17LiraStoryTheaterController.ResolveCurrentCampaignDay();
            if (live == null || !live.NoticeAvailable(day)) return false;
            int need = RequiredSilver(season);
            int guest = Guest(culture);
            HomePayment payment = HomePayment.Current;
            Map map = payment.Home;
            string pending11 = RimWorld17ExchangeWorld11.Prepare("festival/" + season + "/" + culture, 12); if (pending11 != null) { Messages.Message(pending11, MessageTypeDefOf.NeutralEvent, false); return false; }
            if (!RimWorld17LiveCampaignController.CanIssue(2) || !payment.Pay(ThingDefOf.Silver, need)) return false;
            Apply(culture, 6); Apply(guest, 3);
            if (history == null) history = new List<PlannedFestivalRecord>();
            if (scores == null) scores = new List<int>();
            while (scores.Count < 24) scores.Add(0);
            scores[season * 6 + culture] += 9;
            total++;
            history.Add(new PlannedFestivalRecord { Season = season, Culture = culture, Tick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame, Goodwill = 9 });
            if (history.Count > 25) history.RemoveAt(0);
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            live.RecordNotice(day);
            string key = "INH_FourSeasonFestival_" + Names[culture] + "_" + Seasons[season];
            ThoughtDef thought = DefDatabase<ThoughtDef>.GetNamedSilentFail(key + "_Thought");
            TaleDef tale = DefDatabase<TaleDef>.GetNamedSilentFail(key + "_Tale");
            Pawn witness = null;
            if (map.mapPawns != null && map.mapPawns.FreeColonistsSpawned != null)
                foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
                {
                    if (pawn == null || pawn.Dead) continue;
                    if (witness == null) witness = pawn;
                    if (thought != null && pawn.needs != null && pawn.needs.mood != null &&
                        pawn.needs.mood.thoughts != null && pawn.needs.mood.thoughts.memories != null)
                        pawn.needs.mood.thoughts.memories.TryGainMemory(thought);
                }
            if (tale != null && witness != null && Find.TaleManager != null && tale.taleClass == typeof(Tale_SinglePawn))
                TaleRecorder.RecordTale(tale, witness);
            if (Find.LetterStack != null)
                Find.LetterStack.ReceiveLetter(ReviewedContent.Text(key + "_LetterLabel", ja ? "文化祭の開催" : "Cultural festival"),
                    ReviewedContent.Text(key + "_LetterText", ja ? NamesJa[culture] + "の文化祭が開催されました。" :
                    "The " + Names[culture] + " festival was held."), LetterDefOf.PositiveEvent);
            return true;
        }
    }

    public sealed class RimWorld17FestivalCalendarAndPlannerWindow : Window
    {
        private int tab;
        private Vector2 scroll;
        private static readonly string[] Seasons = { "Spring", "Summer", "Autumn", "Winter" };
        private static readonly string[] SeasonsJa = { "春", "夏", "秋", "冬" };
        public override Vector2 InitialSize { get { return WindowUi.Size(1060f, 680f); } }
        public RimWorld17FestivalCalendarAndPlannerWindow() { doCloseX = true; doCloseButton = true; absorbInputAroundWindow = true; }
        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        public override void DoWindowContents(Rect rect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                WindowUi.Draw(rect, ref viewportScroll, 760f, 330f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect rect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17FestivalCalendarAndPlannerController ctrl = RimWorld17FestivalCalendarAndPlannerController.Current;
            if (WindowUi.ButtonText(new Rect(0, 0, 200, 32), ja ? "祭典カレンダー" : "Festival calendar")) { tab = 0; scroll = Vector2.zero; }
            if (WindowUi.ButtonText(new Rect(210, 0, 200, 32), ja ? "開催アルバム" : "Festival album")) { tab = 1; scroll = Vector2.zero; }
            if (ctrl == null) { WindowUi.Label(new Rect(0, 45, rect.width, 30), ja ? "世界がありません" : "World unavailable"); return; }
            Rect area = new Rect(0, 42, rect.width, rect.height - 82);
            WindowUi.BeginScrollView(area, ref scroll, new Rect(0, 0, area.width - 20, tab == 0 ? 24 * 42 : Math.Max(area.height, 1100)));
            try
            {
                if (tab == 0)
                {
                    for (int s = 0; s < 4; s++) for (int c = 0; c < 6; c++)
                    {
                        int g = RimWorld17FestivalCalendarAndPlannerController.Guest(c);
                        string label = (ja ? SeasonsJa[s] + "・" + RimWorld17FestivalCalendarAndPlannerController.NamesJa[c] + "祭典" : Seasons[s] + " · " + RimWorld17FestivalCalendarAndPlannerController.Names[c] + " festival") + (ja ? "   シルバー 100   主催 +6 / 招待 " + RimWorld17FestivalCalendarAndPlannerController.NamesJa[g] + " +3" : "   Silver 100   Host +6 / Guest " + RimWorld17FestivalCalendarAndPlannerController.Names[g] + " +3");
                        float y = (s * 6 + c) * 42;
                        WindowUi.Label(new Rect(0, y, area.width - 260, 36), label);
                        if (WindowUi.ButtonText(new Rect(area.width - 245, y, 220, 32), ja ? "文化祭を開催する" : "Hold festival"))
                            if (paymentHome.Count(ThingDefOf.Silver) < 100) Messages.Message(ja ? "本日の通知枠、本拠地、シルバー100を確認してください。" : "Requires a free daily notice, a home and 100 silver.", MessageTypeDefOf.RejectInput, false); else ctrl.Hold(s, c);
                    }
                }
                else
                {
                    int best = ctrl.BestIndex();
                    WindowUi.Label(new Rect(0, 0, area.width - 25, 35), (ja ? "累計開催数: " : "Total festivals: ") + ctrl.Total);
                    WindowUi.Label(new Rect(0, 35, area.width - 25, 35), (ja ? "最多友好獲得祭典: " : "Most goodwill earned: ") + (best < 0 ? "—" : (ja ? SeasonsJa[best / 6] + "・" + RimWorld17FestivalCalendarAndPlannerController.NamesJa[best % 6] : Seasons[best / 6] + " · " + RimWorld17FestivalCalendarAndPlannerController.Names[best % 6])));
                    int row = 0;
                    for (int i = ctrl.History.Count - 1; i >= 0 && row < 25; i--)
                    {
                        PlannedFestivalRecord r = ctrl.History[i];
                        if (r == null || r.Season < 0 || r.Season >= 4 || r.Culture < 0 || r.Culture >= 6) continue;
                        WindowUi.Label(new Rect(0, 75 + row * 38, area.width - 25, 34), (ja ? SeasonsJa[r.Season] + "・" + RimWorld17FestivalCalendarAndPlannerController.NamesJa[r.Culture] : Seasons[r.Season] + " · " + RimWorld17FestivalCalendarAndPlannerController.Names[r.Culture]) + "  |  tick " + r.Tick + "  |  +" + r.Goodwill);
                        row++;
                    }
                }
            }
            finally { Widgets.EndScrollView(); GUI.color = Color.white; Text.Font = GameFont.Small; }
        }
    }
}
