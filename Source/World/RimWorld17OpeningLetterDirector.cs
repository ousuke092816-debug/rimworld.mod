using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // Delivers a one-time localized welcome letter from Storyteller Lira tailored to the chosen
    // Inheritance Sphere origin scenario (Design Doc Sec. 4 — 8 routes) after live game start.
    public sealed class RimWorld17OpeningLetterDirector : WorldComponent
    {
        private bool welcomeLetterSent;
        private int nextAttempt;
        public bool WelcomeLetterSent { get { return welcomeLetterSent; } }
        public string LastWelcomeRouteId { get; private set; }

        public RimWorld17OpeningLetterDirector(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17OpeningLetterDirector Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17OpeningLetterDirector>(); }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref welcomeLetterSent, "inhOpeningWelcomeSent", false);
            string route = LastWelcomeRouteId;
            Scribe_Values.Look(ref route, "inhOpeningWelcomeRoute", null);
            LastWelcomeRouteId = route;
        }

        public override void WorldComponentTick()
        {
            if (welcomeLetterSent || Scribe.mode != LoadSaveMode.Inactive || Find.TickManager == null) return;
            if (Find.TickManager.TicksGame < 120) return;

            // Never inject unexpected letters into isolated automated smoke probes unless explicitly triggered.
            if (GenCommandLine.CommandLineArgPassed("inh-prototype-save") ||
                GenCommandLine.CommandLineArgPassed("inh-prototype-load") ||
                GenCommandLine.CommandLineArgPassed("inh-soak-probe") ||
                GenCommandLine.CommandLineArgPassed("inh-soak-reload") ||
                GenCommandLine.CommandLineArgPassed("inh-deep-probe") ||
                GenCommandLine.CommandLineArgPassed("inh-ultra-probe") ||
                GenCommandLine.CommandLineArgPassed("inh-gameplay-probe") ||
                GenCommandLine.CommandLineArgPassed("inh-gameplay-reload"))
                return;

            if (Find.TickManager.TicksGame < nextAttempt) return;
            nextAttempt = Find.TickManager.TicksGame + 2500;
            var host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null || host.Campaign.StartRoute == null) return;
            string route = host.Campaign.StartRoute.Id;
            SendOpeningLetter(route);
        }

        public bool SendOpeningLetter(string routeId)
        {
            if (welcomeLetterSent) return false;
            if (Find.LetterStack == null) return false;
            string route = String.IsNullOrEmpty(routeId) ? DetectScenarioRoute() : routeId.Trim().ToLowerInvariant();


            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            string title, body;
            BuildLetterText(route, ja, out title, out body);

            var stack = Find.LetterStack;
            Map home = Find.AnyPlayerHomeMap;
            LookTargets target = home != null ? new LookTargets(home.Center, home) : LookTargets.Invalid;
            Letter letter = LetterMaker.MakeLetter(title, body, LetterDefOf.PositiveEvent, target);
            try { stack.ReceiveLetter(letter); }
            catch (Exception ex) { Log.Warning("[Inheritance] Opening letter: " + ex.Message); }
            if (stack != Find.LetterStack || !stack.LettersListForReading.Contains(letter)) return false;
            LastWelcomeRouteId = route == "four-fires-one-home" ? "mixed_four" :
                route == "six-hands-home" ? "mixed_six" : route;
            welcomeLetterSent = true;
            Log.Message("[Inheritance-World] Storyteller Lira opening welcome letter sent for route=" + route);
            return true;
        }

        internal static string DetectScenarioRoute()
        {
            try
            {
                Scenario sc = Find.Scenario;
                if (sc != null && !String.IsNullOrEmpty(sc.name))
                {
                    string n = sc.name.ToLowerInvariant();
                    if (n.IndexOf("irontree") >= 0 || n.IndexOf("鉄樹") >= 0) return "irontree";
                    if (n.IndexOf("forge") >= 0 || n.IndexOf("炉") >= 0) return "forge";
                    if (n.IndexOf("whitecrown") >= 0 || n.IndexOf("白冠") >= 0) return "whitecrown";
                    if (n.IndexOf("tidering") >= 0 || n.IndexOf("潮環") >= 0) return "tidering";
                    if (n.IndexOf("skymark") >= 0 || n.IndexOf("空標") >= 0) return "skymark";
                    if (n.IndexOf("six") >= 0 || n.IndexOf("六つの手") >= 0) return "mixed_six";
                    if (n.IndexOf("four") >= 0 || n.IndexOf("四つの火") >= 0) return "mixed_four";
                }
            }
            catch { }
            return "starmound";
        }

        private static void BuildLetterText(string route, bool ja, out string title, out string body)
        {
            string guideJa = "\n\n【最初の一歩】\n1. 下部メインタブ『継承圏・世界』を開き、24都市と6勢力圏の3D領土表示を確認しましょう。\n2. 近くの都市から『地区マップへ入場』すると、現地市場のアニメ種族商人と実地取引ができます。\n3. 文化依頼ボード・協働技術交流・委任拠点を使って、次の世代へ残す故郷を育ててください。";
            string guideEn = "\n\n[First Steps]\n1. Open the 'Inheritance World' main tab to inspect the 24 cities and toggle the 3D territory overlay.\n2. Click 'Enter District Map' on any city to trade directly with anime-species merchants.\n3. Use Cultural Quests, Cooperative Tech Exchange, and Delegated Outposts to build a lasting homeland.";

            switch (route)
            {
                case "irontree":
                    title = ja ? "リラより：鉄樹・新しい根のはじまり" : "From Lira: Irontree — New Roots";
                    body = (ja ? "根海共同体の苗木と薬草を携えた一行が、新たな森の地に根を下ろしました。" : "Carrying living saplings and herbal stock from the Rootsea Community, your settlers have planted new roots.") + (ja ? guideJa : guideEn);
                    break;
                case "forge":
                    title = ja ? "リラより：炉・船を降りた氏族の初火" : "From Lira: Forge — First Hearth Ashore";
                    body = (ja ? "炉路氏族連盟の職人と鍛冶工具がこの地に降り立ち、最初の炉に火が灯りました。" : "Smiths and heavy tooling of the Furnace Clan League have kindled their first hearth on the frontier.") + (ja ? guideJa : guideEn);
                    break;
                case "whitecrown":
                    title = ja ? "リラより：白冠・旗のない領地の夜明け" : "From Lira: Whitecrown — Bannerless March";
                    body = (ja ? "白冠諸侯盟約の街道護衛たちが、新たな領地の礎を築くため陣を張りました。" : "Highway wardens of the Whitecrown Coalition have staked a new march along the cold frontier.") + (ja ? guideJa : guideEn);
                    break;
                case "tidering":
                    title = ja ? "リラより：潮環・干上がった水路の再興" : "From Lira: Tidering — Restoring the Channels";
                    body = (ja ? "潮衡水務連邦の技術者たちが、乾いた土地に再び清らかな水路を引く挑戦を始めました。" : "Waterway engineers of the Tidebalance Federation have begun restoring clean channels to a dry frontier.") + (ja ? guideJa : guideEn);
                    break;
                case "skymark":
                    title = ja ? "リラより：空標・途絶えた観測網の再接続" : "From Lira: Skymark — Relighting the Beacons";
                    body = (ja ? "遠標観測同盟の観測隊が、途絶えた長距離通信網を再び結ぶため新拠点を拓きました。" : "Surveyors of the Farbeacon Alliance have established a new station to relink the horizon relay network.") + (ja ? guideJa : guideEn);
                    break;
                case "four-fires-one-home":
                case "mixed_four":
                    title = ja ? "リラより：四つの火、ひとつの家" : "From Lira: Four Fires, One Hearth";
                    body = (ja ? "異なる四つの文化を背負う仲間たちが手を取り合い、垣根を越えた共同拠点の歴史が始まります。" : "Settlers from four distinct cultures have joined hands to forge a shared homeland beyond old borders.") + (ja ? guideJa : guideEn);
                    break;
                case "six-hands-home":
                case "mixed_six":
                    title = ja ? "リラより：六つの手で築く家" : "From Lira: A Home Built by Six Hands";
                    body = (ja ? "星墓・鉄樹・炉・白冠・潮環・空標——六文化すべての代表が一つの灯の下に集いました。" : "Representatives of all six cultures — Starmound, Irontree, Forge, Whitecrown, Tidering, and Skymark — have gathered under one roof.") + (ja ? guideJa : guideEn);
                    break;
                default:
                    title = ja ? "リラより：星墓・最後の記録守の旅立ち" : "From Lira: Starmound — Keepers of the Stele";
                    body = (ja ? "碑原評議会の記録と金継ぎの技を受け継ぐ者たちが、新たな碑庭を築く地へ降り立ちました。" : "Bearers of the Stele Council's archives and kintsugi craft have arrived to found a new sanctuary.") + (ja ? guideJa : guideEn);
                    break;
            }
        }
    }
}
