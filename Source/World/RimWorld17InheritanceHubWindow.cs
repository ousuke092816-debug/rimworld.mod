using System;
using Inheritance.Core;
using RimWorld;
using UnityEngine;
using Verse;
using K = Inheritance.Core.HubKey;

namespace Inheritance.World
{
    public class RimWorld17InheritanceHubWindow : Window
    {
        private readonly HubPresenter presenter;
        public RimWorld17InheritanceHubWindow() : this(K.Overview, null) { }
        public RimWorld17InheritanceHubWindow(K page, WorldUiDashboardProjection projection)
        {
            presenter = new HubPresenter(page, projection);
            doCloseX = true;
        }
        public override void PostOpen()
        {
            base.PostOpen();
            windowRect = WindowUi.ClearLearningHelper(windowRect);
        }

        public override Vector2 InitialSize { get { return HubPresenter.Size; } }
        public override void DoWindowContents(Rect rect) { presenter.Draw(rect, doCloseButton); }
    }

    internal sealed partial class HubPresenter
    {
        private readonly RimWorld17HubView view = new RimWorld17HubView();
        private readonly HubNavigation nav;
        private readonly WorldUiDashboardProjection supplied;
        private HubFrame frame;
        private K page;
        private bool ja;
        private int tick;
        private int sampledAt;
        private Map map;
        private RimWorld.Planet.World world;
        private IHubOutposts outposts;
        private WorldUiDashboardProjection projection;
        private int route;
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        public static Vector2 Size
        { get { return WindowUi.Size(1180f, Math.Max(320, Math.Min(760, UI.screenHeight - 46))); } }

        public HubPresenter(K page, WorldUiDashboardProjection projection)
        { nav = new HubNavigation(page); supplied = projection; }

        public void Draw(Rect rect, bool close)
        {
            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            bool japanese = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (frame == null || page != nav.Page || frame.Dev != Prefs.DevMode || ja != japanese ||
                Find.World != world || Find.CurrentMap != map || now < tick || now - tick >= 60 || unchecked(Environment.TickCount - sampledAt) >= 1200)
            {
                if (page != nav.Page || ja != japanese || world != Find.World || map != Find.CurrentMap ||
                    (frame != null && frame.Dev != Prefs.DevMode)) toolsOpen = false;
                page = nav.Page;
                tick = now;
                sampledAt = Environment.TickCount;
                ja = japanese;
                world = Find.World;
                map = Find.CurrentMap;
                var next = new HubFrame(nav, Prefs.DevMode, RimWorld17HubView.Translate);
                Populate(next);

                frame = next;
            }
            if (view.Draw(rect, close, frame)) frame = null;
        }

        private bool toolsOpen;

        private void ToggleTools()
        {
            toolsOpen = !toolsOpen;
            frame = null;
        }

        private static void Report(string text)
        { Messages.Message(text, MessageTypeDefOf.NeutralEvent, false); }

        private void Open(K key)
        {
            if (Find.WindowStack == null || (HubNavigation.Development(key) && !Prefs.DevMode)) return;
            Window detail;
            switch (key)
            {
                case K.Guide: detail = new RimWorld17CodexWindow(); break;
                case K.FourDlcHub: detail = new RimWorld17FourDlcHubWindow(); break;
                case K.CampaignPresetAndBalance: detail = new RimWorld17CampaignPresetAndBalanceWindow(); break;
                case K.FactionSituation: detail = new RimWorld17FactionSituationWindow(); break;
                case K.Intrigue: detail = new RimWorld17IntrigueWindow(); break;
                case K.CulturalQuestBoard: detail = new RimWorld17CulturalQuestBoardWindow(); break;
                case K.TradeLedgerAndTariff: detail = new RimWorld17TradeLedgerAndTariffWindow(); break;
                case K.CulturalOrderTerminal: detail = new RimWorld17CulturalOrderTerminalWindow(); break;
                case K.SixNationTreaty: detail = new RimWorld17SixNationTreatyWindow(); break;
                case K.SixNationOfficeAndHonor: detail = new RimWorld17SixNationOfficeAndHonorWindow(); break;
                case K.WorldAtlasAndSafety: detail = new RimWorld17WorldAtlasAndSafetyWindow(); break;
                case K.DistrictEncounterAndHospitality: detail = new RimWorld17DistrictEncounterAndHospitalityWindow(); break;
                case K.PlayerCityTier: detail = new RimWorld17PlayerCityTierWindow(); break;
                case K.ProsperityOverview: detail = new RimWorld17ProsperityOverviewWindow(); break;
                case K.FestivalCalendarAndPlanner: detail = new RimWorld17FestivalCalendarAndPlannerWindow(); break;
                case K.GeneBrowser: detail = new RimWorld17GeneBrowserWindow(); break;
                case K.ArchitectureBlueprintGuide: detail = new RimWorld17ArchitectureBlueprintGuideWindow(); break;
                case K.TechExchange: detail = new RimWorld17TechExchangeWindow(); break;
                case K.TechAndMasterworkBoard: detail = new RimWorld17TechAndMasterworkBoardWindow(); break;
                case K.OrbitalRelayAndRuins: detail = new RimWorld17OrbitalRelayAndRuinsWindow(); break;
                case K.SwarmCampaignCommand: detail = new RimWorld17SwarmCampaignCommandWindow(); break;
                case K.CityDefense: detail = new RimWorld17CityDefenseWindow(); break;
                case K.OccupationAndEvacuation: detail = new RimWorld17OccupationAndEvacuationWindow(); break;
                case K.RefugeeAndAsylumCenter: detail = new RimWorld17RefugeeAndAsylumCenterWindow(); break;
                case K.SphereGazette: detail = new RimWorld17SphereGazetteWindow(); break;
                case K.Chronicle: detail = new RimWorld17ChronicleWindow(); break;
                case K.LiraStoryTheater: detail = new RimWorld17LiraStoryTheaterWindow(); break;
                case K.Codex: detail = new RimWorld17CodexWindow(); break;
                case K.HomeOnThisWorld: detail = new RimWorld17HomeOnThisWorldWindow(); break;
                case K.SphereAchievements: detail = new RimWorld17SphereAchievementsWindow(); break;
                case K.GenerationalLegacyArchive: detail = new RimWorld17GenerationalLegacyArchiveWindow(); break;
                case K.ApprenticeshipAndBonds: detail = new RimWorld17ApprenticeshipAndBondsWindow(); break;
                default:
                    if (outposts != null) outposts.Open(key);
                    else Report(RimWorld17HubView.Translate(K.NoColony));
                    return;
            }
            Find.WindowStack.Add(detail);
        }

        private void Links(HubFrame f, K source)
        {
            foreach (K key in HubNavigation.Links(source, f.Dev, RimWorld17CampaignPresetAndBalanceController.UseBiotech(),
                RimWorld17CampaignPresetAndBalanceController.UseOdyssey()))
            {
                if (HubNavigation.Development(key)) f.Card(K.Dev);
                f.Button(key, delegate { Open(key); });
            }
        }

        private void Recovery(HubFrame f, bool active)
        {
            var ctrl = RimWorld17LiveCampaignController.Current;
            if (!f.Dev || ctrl == null) return;
            f.Card(K.Dev);
            if (!active)
            {
                string key = Cultures[route];
                f.Line(K.Route, f.T(K.Route, CanonicalCultureNames.Get(key, ja)),
                    delegate { if (Prefs.DevMode) route = (route + 1) % Cultures.Length; }, -1f);
                f.Button(K.Activate, delegate { if (Prefs.DevMode) ctrl.ActivateCampaign(key); });
                return;
            }
            f.Button(K.Sync, delegate { if (Prefs.DevMode) ctrl.SyncPlanetCities(); });
            f.Button(K.Trigger, delegate { if (Prefs.DevMode) Report(ctrl.TriggerNextLiraSignatureEvent()); });
            f.Button(K.Tomorrow, delegate { if (Prefs.DevMode) Report(ctrl.AdvanceOneDayNow()); });
        }
    }
    // Keep the disclosure control outside the scrolling detail canvas.
    internal sealed class DashboardSummary
    {
        internal bool Expanded { get; private set; }
        internal Rect[] Bounds { get; private set; }
        internal void Toggle(Window owner)
        {
            Expanded = !Expanded;
            Vector2 center = owner.windowRect.center;
            Vector2 size = owner.InitialSize;
            owner.windowRect = new Rect(Mathf.Clamp(center.x - size.x / 2, 0, UI.screenWidth - size.x),
                Mathf.Clamp(center.y - size.y / 2, 0, UI.screenHeight - size.y), size.x, size.y);
        }

        internal void Draw(Window owner, Rect rect, ref Vector2 scroll, float width, float height, bool close,
            Action<Rect> details, Func<bool, string[]> summary)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            bool wrap = Text.WordWrap;
            bool open = Expanded;
            var strip = new Rect(rect.x, rect.y + 20, rect.width, 38);
            var toggle = new Rect(strip.xMax - 218, strip.y, 218, strip.height);
            string[] lines = summary(ja);
            var title = new Rect(strip.x + 12, strip.y, strip.width - 242, strip.height);
            var panel = new Rect(rect.x, strip.yMax + 12, rect.width, 116);
            var hero = new Rect(panel.x + 12, panel.y + 12, panel.width - 24, 46);
            var note = new Rect(hero.x, hero.yMax + 6, hero.width, 36);
            Bounds = open ? new[] { title, toggle } : new[] { title, toggle, hero, note };
            try
            {
                Text.WordWrap = false;
                Text.Anchor = TextAnchor.MiddleLeft;
                Text.Font = GameFont.Tiny;
                GUI.color = new Color(.74f,.8f,.84f);
                WindowUi.Label(title, lines[0]);
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                if (WindowUi.ButtonText(toggle, open ? (ja ? "詳細を閉じる ▴" : "Hide details ▴") :
                    lines[3] + " ▾")) Toggle(owner);
                if (open)
                {
                    Text.Anchor = TextAnchor.UpperLeft;
                    Text.WordWrap = true;
                    WindowUi.Draw(new Rect(rect.x, rect.y + 48, rect.width, rect.height - 48),
                        ref scroll, width, height, close, details);
                    return;
                }
                scroll = Vector2.zero;
                Widgets.DrawBoxSolid(panel, new Color(.14f,.17f,.20f,.95f));
                Widgets.DrawBoxSolid(new Rect(panel.x, panel.y, 3, panel.height), new Color(.51f,.84f,.76f));
                Text.Font = GameFont.Medium;
                GUI.color = new Color(.97f,.79f,.49f);
                WindowUi.Label(hero, lines[1]);
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
                WindowUi.Label(note, lines[2]);
                if (lines.Length > 4 && !String.IsNullOrEmpty(lines[4])) TooltipHandler.TipRegion(panel, lines[4]);
            }
            finally
            {
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.WordWrap = wrap;
            }
        }
    }
}
