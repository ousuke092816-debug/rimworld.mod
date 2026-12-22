using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class AncientSiteSurveyRecord : IExposable
    {
        public int culture;
        public int progress;
        public bool discovered;
        public bool rewardPending;

        public void ExposeData()
        {
            Scribe_Values.Look(ref culture, "INH_Orbital_Culture", 0);
            Scribe_Values.Look(ref progress, "INH_Orbital_Progress", 0);
            Scribe_Values.Look(ref discovered, "INH_Orbital_Discovered", false);
            Scribe_Values.Look(ref rewardPending, "INH_Orbital_RewardPending", false);
        }
    }

    public sealed class RimWorld17OrbitalRelayAndRuinsController : WorldComponent
    {
        private List<AncientSiteSurveyRecord> sites = new List<AncientSiteSurveyRecord>();
        private static readonly string[] NamesJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] NamesEn = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

        public RimWorld17OrbitalRelayAndRuinsController(RimWorld.Planet.World world) : base(world) { }
        public static RimWorld17OrbitalRelayAndRuinsController Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17OrbitalRelayAndRuinsController>(); }
        }
        public static int AdvanceProgress(int progress)
        {
            return Math.Min  (100, Math.Max(0, progress) > 65 ? 100 : Math.Max(0, progress) + 35);
        }
        public static int DropBatchSize(int remaining, int stackLimit)
        {
            return Math.Max(0, Math.Min(remaining, Math.Min(500, Math.Max(1, stackLimit))));
        }
        public static void ValidateDlc(string dlc)
        {
            if (String.Equals(dlc, "Anomaly", StringComparison.OrdinalIgnoreCase) || String.Equals(dlc, "Ludeon.RimWorld.Anomaly", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Unsupported DLC", "dlc");
        }
        public static string CultureName(int index, bool ja)
        {
            if (index < 0 || index >= NamesEn.Length) return "";
            return ja ? NamesJa[index] : NamesEn[index];
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref sites, "INH_Orbital_Sites", LookMode.Deep);
            if (sites == null) sites = new List<AncientSiteSurveyRecord>();
        }
        public AncientSiteSurveyRecord GetSite(int culture)
        {
            if (culture < 0 || culture >= 6) return null;
            if (sites == null) sites = new List<AncientSiteSurveyRecord>();
            for (int i = 0; i < sites.Count; i++)
                if (sites[i] != null && sites[i].culture == culture) return sites[i];
            AncientSiteSurveyRecord site = new AncientSiteSurveyRecord();
            site.culture = culture;
            sites.Add(site);
            return site;
        }
        public int DiscoveryCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < 6; i++) if (GetSite(i).discovered) count++;
                return count;
            }
        }
        public void Scan()
        {
            if (!Verse.Prefs.DevMode) return;
            for (int i = 0; i < 6; i++) GetSite(i).discovered = true;
        }
        public void Survey(int culture, bool ja)
        {
            if (!Verse.Prefs.DevMode) return;
            AncientSiteSurveyRecord site = GetSite(culture);
            if (site == null || !site.discovered || site.progress >= 100) return;
            site.progress = AdvanceProgress(site.progress);
            if (site.progress < 100) return;
            site.rewardPending = true;
            if (Find.LetterStack != null)
                Find.LetterStack.ReceiveLetter(ja ? "古代遺跡の調査完了" : "Ancient site surveyed", (ja ? CultureName(culture, true) + "の遺跡の調査が完了しました。回収資材は拠点で受け取れます。" : "The " + CultureName(culture, false) + " ruins have been surveyed. Recovered materials can be claimed at a home map."), LetterDefOf.PositiveEvent);
            ClaimReward(culture);
        }
        public bool ClaimReward(int culture)
        {
            AncientSiteSurveyRecord site = GetSite(culture);
            Map map = Find.AnyPlayerHomeMap;
            if (site == null || !site.rewardPending || map == null || ThingDefOf.Steel == null) return false;
            IntVec3 spot = DropCellFinder.TradeDropSpot(map);
            if (!spot.IsValid || !spot.InBounds(map)) spot = map.Center;
            if (!spot.IsValid || !spot.InBounds(map)) return false;
            var plan = new Receipt707("ruins/" + culture, "survey", null, 0).Add("Steel", 500, false, null);
            if (!PaymentBook707.Dispatch(map, plan)) return false;
            site.rewardPending = false;
            return true;
        }
    }

    public sealed class RimWorld17OrbitalRelayAndRuinsWindow : Window
    {
        private int tab;
        private Vector2 scroll;
        public override Vector2 InitialSize { get { return WindowUi.Size(1060f, 680f); } }
        public RimWorld17OrbitalRelayAndRuinsWindow() { doCloseX = true; }
        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, 680f, 325f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17OrbitalRelayAndRuinsController ctrl = RimWorld17OrbitalRelayAndRuinsController.Current;
            try
            {
                if (ctrl == null) { WindowUi.Label(inRect, ja ? "ワールドを利用できません。" : "World unavailable."); return; }
                if (WindowUi.ButtonText(new Rect(0f, 0f, 220f, 30f), ja ? "遺跡調査" : "Site survey")) tab = 0;
                if (WindowUi.ButtonText(new Rect(225f, 0f, 220f, 30f), ja ? "遺物アーカイブ" : "Relic archive")) tab = 1;
                string mode = Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseOdyssey() ? (ja ? "軌道リレー走査モード" : "Orbital relay scan mode") : (ja ? "地上の広域測量" : "Ground wide-area survey mode (base game)");
                WindowUi.Label(new Rect(0f, 36f, inRect.width, 28f), mode + (ja ? "　累計発見数：" : "  Discoveries: ") + ctrl.DiscoveryCount);
                if (Verse.Prefs.DevMode && tab == 0 && WindowUi.ButtonText(new Rect(0f, 66f, 220f, 30f), ja ? "6文化圏を走査" : "Scan six cultures")) ctrl.Scan();
                Rect area = new Rect(0f, 104f, inRect.width, Math.Max(0f, inRect.height - 104f));
                float width = Math.Max(1f, area.width - 20f);
                WindowUi.BeginScrollView(area, ref scroll, new Rect(0f, 0f, width, Math.Max(area.height, 520f)));
                try
                {
                    float y = 0f;
                    if (tab == 1)
                    {
                        WindowUi.Label(new Rect(0f, y, width, 48f), ja ? "グラヴ技術メモ：各遺跡の記録を照合し、古代の移動技術を研究する。" : "Grav technology notes: compare site records to study ancient transport technology.");
                        y += 55f;
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        AncientSiteSurveyRecord site = ctrl.GetSite(i);
                        string name = RimWorld17OrbitalRelayAndRuinsController.CultureName(i, ja);
                        string status = !site.discovered ? (ja ? "未発見" : "Undiscovered") : (ja ? "調査 " : "Survey ") + site.progress + "%";
                        WindowUi.Label(new Rect(0f, y, width - 210f, 28f), name + " — " + status);
                        if (Verse.Prefs.DevMode && tab == 0 && site.discovered && site.progress < 100 && WindowUi.ButtonText(new Rect(width - 200f, y, 190f, 28f), ja ? "調査を進める (+35%)" : "Survey (+35%)")) ctrl.Survey(i, ja);
                        if (site.rewardPending && WindowUi.ButtonText(new Rect(width - 200f, y + 30f, 190f, 28f), ja ? "資材を受け取る" : "Claim materials")) ctrl.ClaimReward(i);
                        if (tab == 1 && site.progress >= 100) WindowUi.Label(new Rect(20f, y + 30f, width - 230f, 28f), ja ? "回収遺物：古代の技術記録" : "Recovered relic: ancient technical record");
                        y += 72f;
                    }
                }
                finally { Widgets.EndScrollView(); }
            }
            finally { GUI.color = Color.white; Text.Font = GameFont.Small; }
        }
    }
}
