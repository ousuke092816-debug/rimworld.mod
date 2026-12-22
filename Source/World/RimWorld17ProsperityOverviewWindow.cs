using System;
using System.Collections.Generic;
using Inheritance.Core;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    // Long-term non-escape Settlement Prosperity & Victory Arc overview window (Design Doc Sec. 9 & Sec. 13).
    // Aggregates live progress across all 6 nations, cultural quests, cooperative tech pacts,
    // city liberations, Lira chronicle milestones, seasonal festivals, and 4-DLC achievements.
    public sealed class RimWorld17ProsperityOverviewWindow : Window
    {
        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private Vector2 scroll;
        public override Vector2 InitialSize { get { return WindowUi.Size(840f, 600f); } }

        public RimWorld17ProsperityOverviewWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = false;
        }

        public static int ComputeProsperityScore(out int alliedNations, out int questsDone, out int techPacts, out int citiesLib, out int chronicles, out int dlcFeats)
        {
            alliedNations = 0;
            RimWorld17TechExchangeController tech = RimWorld17TechExchangeController.Current;
            if (tech != null)
            {
                for (int i = 0; i < CultureKeys.Length; i++)
                {
                    if (tech.GetCultureGoodwill(CultureKeys[i]) >= 75) alliedNations++;
                }
            }
            RimWorld17CulturalQuestBoardController q = RimWorld17CulturalQuestBoardController.Current;
            questsDone = q == null ? 0 : q.CompletedQuestsCount;
            techPacts = tech == null ? 0 : tech.SignedPactCount;
            RimWorld17CityDefenseAndLiberationController def = RimWorld17CityDefenseAndLiberationController.Current;
            citiesLib = def == null ? 0 : def.CitiesLiberatedCount;
            RimWorld17ChronicleDirector chron = RimWorld17ChronicleDirector.Current;
            chronicles = chron == null ? 0 : chron.UnlockedCount;
            RimWorld17FourDlcHubController hub = RimWorld17FourDlcHubController.Current;
            dlcFeats = hub == null ? 0 : (hub.TitlesGrantedCount + hub.GenepacksSynthesizedCount + hub.CeremoniesHostedCount + hub.OrbitalScansCount);

            int score = 0;
            score += Math.Min(250, alliedNations * 50);
            score += Math.Min(200, questsDone * 20);
            score += Math.Min(180, techPacts * 30);
            score += Math.Min(120, citiesLib * 30);
            score += Math.Min(160, chronicles * 20);
            score += Math.Min(90, dlcFeats * 15);
            return Math.Min(1000, score);
        }

        public static string ResolveRankTitle(int score, bool ja)
        {
            if (score >= 850) return ja ? "永遠の故郷（継承圏の星）" : "Eternal Homeland (Star of the Sphere)";
            if (score >= 600) return ja ? "継承圏の礎（大拠点）" : "Pillar of the Inheritance Sphere";
            if (score >= 350) return ja ? "地域圏の要衝" : "Regional Stronghold";
            if (score >= 150) return ja ? "六国に知られる拠点" : "Recognized Frontier Settlement";
            return ja ? "辺境の灯火（開拓期）" : "Frontier Hearth (Founding Era)";
        }

        private bool detailsOpen;
        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, 760f, 340f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            int allied, quests, pacts, liberated, chronicles, dlcFeats;
            int score = ComputeProsperityScore(out allied, out quests, out pacts, out liberated, out chronicles, out dlcFeats);
            string rank = ResolveRankTitle(score, ja);

            RimWorld17DiplomacyWorldEventController dip = RimWorld17DiplomacyWorldEventController.Current;
            RimWorld17CultureCaravanVisitorController vis = RimWorld17CultureCaravanVisitorController.Current;
            RimWorld17ChronicleDirector chron = RimWorld17ChronicleDirector.Current;
            RimWorld17SixNationTreatyController tr = RimWorld17SixNationTreatyController.Current;
            RimWorld17CulturalOrderTerminalController ord = RimWorld17CulturalOrderTerminalController.Current;

            float y = 0f;
            Text.Font = GameFont.Medium;
            WindowUi.Label(new Rect(0, y, inRect.width, 32f),
                ja ? "拠点の歩み" : "Settlement prosperity");
            Text.Font = GameFont.Small;
            y += 38f;

            WindowUi.Label(new Rect(0, y, inRect.width - 206f, 28f),
                (ja ? "拠点称号：" : "Rank: ") + rank);
            y += 32f;

            var button = new Rect(inRect.width - 194f, y - 34f, 182f, 32f);
            TooltipHandler.TipRegion(button, ja ? "達成記録と活動履歴" : "Achievements and history");
            if (WindowUi.ButtonText(button, detailsOpen ? (ja ? "詳細を閉じる ▴" : "Hide details ▴") :
                (ja ? "詳細を開く ▾" : "Show details ▾")))
            { detailsOpen = !detailsOpen; scroll = Vector2.zero; }
            y += 10f;
            var lines = new List<string>();
            if (!detailsOpen)
            {
                lines.Add((ja ? "友好国　" : "Allies   ") + allied + " / 6");
                lines.Add((ja ? "文化依頼　" : "Quests   ") + quests);
                lines.Add((ja ? "技術協定　" : "Tech pacts   ") + pacts);
                lines.Add((ja ? "都市解放　" : "Liberated cities   ") + liberated);
            }
            else if (ja)
            {
                lines.Add("■ 6 つの柱（リアルタイム集計）");
                lines.Add("1. 六国家との同盟・協調（友好75+）： " + allied + " / 6 カ国");
                lines.Add("2. 文化依頼ボードの達成： " + quests + " 件");
                lines.Add("3. 協働技術交流協定の締結： " + pacts + " 種");
                lines.Add("4. 還元群からの都市防衛・解放： " + liberated + " 都市");
                lines.Add("5. リラの年代記マイルストーン： " + chronicles + " 件");
                lines.Add("6. 4 DLC 統合ハブ実績（爵位/ゼノパック/儀礼/軌道）： " + dlcFeats + " 回");
                lines.Add("");
                lines.Add("■ その他の累計活動記録");
                lines.Add("・解決済みの 10 大外交案件： " + (dip == null ? 0 : dip.EventsResolvedCount) + " 件");
                lines.Add("・締結済み六国家条約： " + (tr == null ? 0 : tr.SignedTreatyCount) + " 件（合同評議会：" + (tr == null ? 0 : tr.TotalCouncilSessionsHeld) + " 回）");
                lines.Add("・六文化特注端末の発注： " + (ord == null ? 0 : ord.TotalOrdersPlaced) + " 回（累計 " + (ord == null ? 0 : ord.TotalSilverSpent) + " シルバー）");
                lines.Add("・招致した文化交易商隊： " + (vis == null ? 0 : vis.CaravansSummonedCount) + " 回 ／ 同盟援軍要請： " + (vis == null ? 0 : vis.AlliedAidCalledCount) + " 回");
                lines.Add("・受け取ったリラの季節便： " + (chron == null ? 0 : chron.SeasonalFestivalsSentCount) + " 回");
                lines.Add("");
                lines.Add("■ 次のおすすめ目標");
                if (pacts < 6) lines.Add("→ 「協働技術交流（全6種）」で新たな協働建築・装備を解禁しましょう。");
                if (quests < 12) lines.Add("→ 「文化依頼ボード（12件）」から拠点の余剰資源を納品して友好度と報酬を伸ばしましょう。");
                if (allied < 6) lines.Add("→ 中核都市の「地区マップへ入場」や親善使節・10 大外交イベントで同盟国を増やしましょう。");
                if (score >= 850) lines.Add("★ あなたの拠点は『永遠の故郷』に到達しました！次の世代へと歴史を受け継ぎましょう。");
            }
            else
            {
                lines.Add("■ Six Pillars of Legacy (Live Tally)");
                lines.Add("1. Allied Six-Nation Partners (75+ goodwill): " + allied + " / 6");
                lines.Add("2. Cultural Quests Completed: " + quests);
                lines.Add("3. Cooperative Tech Pacts Signed: " + pacts);
                lines.Add("4. Besieged Cities Liberated: " + liberated);
                lines.Add("5. Lira Chronicle Milestones Unlocked: " + chronicles);
                lines.Add("6. 4-DLC Hub Feats (Titles/Genepacks/Ceremonies/Orbital): " + dlcFeats);
                lines.Add("");
                lines.Add("■ Additional Activity Log");
                lines.Add("- Major Diplomacy Events Resolved: " + (dip == null ? 0 : dip.EventsResolvedCount));
                lines.Add("- Six-Nation Treaties Signed: " + (tr == null ? 0 : tr.SignedTreatyCount) + " (Grand Councils: " + (tr == null ? 0 : tr.TotalCouncilSessionsHeld) + ")");
                lines.Add("- Cultural Orders Placed: " + (ord == null ? 0 : ord.TotalOrdersPlaced) + " (" + (ord == null ? 0 : ord.TotalSilverSpent) + " silver)");
                lines.Add("- Cultural Caravans Summoned: " + (vis == null ? 0 : vis.CaravansSummonedCount) + " | Allied Aid Calls: " + (vis == null ? 0 : vis.AlliedAidCalledCount));
                lines.Add("- Lira Seasonal Letters Received: " + (chron == null ? 0 : chron.SeasonalFestivalsSentCount));
            }

            Rect area = new Rect(0, y, inRect.width, Math.Max(0f, inRect.height - y));
            float viewW = Math.Max(1f, area.width - 20f);
            float hTotal = 20f;
            foreach (string line in lines) hTotal += Math.Max(32f, Text.CalcHeight(line, viewW - 24f) + 10f);
            WindowUi.BeginScrollView(area, ref scroll, new Rect(0, 0, viewW, Math.Max(area.height, hTotal)));
            try
            {
                float cy = 0f;
                for (int i = 0; i < lines.Count; i++)
                {
                    float h = Math.Max(32f, Text.CalcHeight(lines[i], viewW - 24f) + 10f);
                    WindowUi.Label(new Rect(12f, cy, viewW - 24f, h), lines[i]);
                    cy += h;
                }
            }
            finally { Widgets.EndScrollView(); }
        }
    }
}
