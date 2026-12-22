using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using K = Inheritance.Core.HubKey;
using Tier = Inheritance.World.RimWorld17PlayerCityTierController;

namespace Inheritance.World
{
    internal sealed partial class HubPresenter
    {
        partial void Government(HubFrame f, bool details, ref bool connected);
        partial void DiplomaticExchange(HubFrame f, string nation, ref bool connected);
        partial void Goodwill(HubFrame f, string nation);

        private void Identity(HubFrame f, bool details)
        {
            bool connected = false;
            Government(f, details, ref connected);
            if (!connected) f.Note(details ? K.Disabled : K.NoData);
        }

        private string AffiliationSummaryText(HubFrame f)
        {
            if (!RimWorld17TerritoryGovernanceAndIndependenceController.Active)
                return f.T(K.Free);
            var state = RimWorld17TerritoryGovernanceAndIndependenceController.Instance.State;
            if (state.Founded) return f.T(K.Founded);
            if (state.Bound && TerritoryGovernanceState.Nation(state.Patron))
                return f.T(state.Status == Affiliation.Member ? K.Joined : K.Patron,
                    CanonicalCultureNames.Get(state.Patron, ja));
            return f.T(K.Free);
        }

        private void GatherColonyMetrics(out int colonists, out int silver, out int wealth, out float foodDays, out int homeCount, out int cityTier, out string cityName)
        {
            colonists = 0;
            silver = 0;
            wealth = 0;
            foodDays = 0f;
            homeCount = 0;
            cityTier = 1;
            cityName = "";
            if (Find.Maps != null)
            {
                for (int i = 0; i < Find.Maps.Count; i++)
                {
                    Map m = Find.Maps[i];
                    if (m == null || !m.IsPlayerHome) continue;
                    homeCount++;
                    if (m.mapPawns != null) colonists += m.mapPawns.FreeColonistsCount;
                    if (m.resourceCounter != null)
                    {
                        silver += m.resourceCounter.Silver;
                        float nut = m.resourceCounter.TotalHumanEdibleNutrition;
                        if (nut > 0f) foodDays += nut;
                    }
                    if (m.wealthWatcher != null) wealth += Mathf.RoundToInt(m.wealthWatcher.WealthTotal);
                }
            }
            if (colonists > 0) foodDays = foodDays / (colonists * 1.6f);
            else foodDays = 0f;

            var ctrl = Tier.TryGetCurrent();
            Map primary = map != null && map.IsPlayerHome ? map : Find.AnyPlayerHomeMap;
            if (ctrl != null && primary != null)
            {
                var rec = ctrl.FindRecordByMapId(primary.uniqueID);
                int tier = rec == null ? 1 : rec.CurrentTier;
                int shown = tier;
                ShownTier(primary, ref shown);
                cityTier = shown;
                cityName = primary.Parent == null ? "" : primary.Parent.Label;
            }
        }

        private int[] CountNationSettlements()
        {
            int[] counts = new int[Cultures.Length];
            if (Find.WorldObjects == null || Find.WorldObjects.Settlements == null) return counts;
            var list = Find.WorldObjects.Settlements;
            for (int i = 0; i < list.Count; i++)
            {
                Settlement s = list[i];
                if (s == null || s.Faction == null) continue;
                for (int n = 0; n < Cultures.Length; n++)
                {
                    Faction nf = RimWorld17TerritoryGovernanceAndIndependenceController.NationFaction(Cultures[n]);
                    if (nf != null && s.Faction == nf)
                    {
                        counts[n]++;
                        break;
                    }
                }
            }
            return counts;
        }

        private void AddSixNationRows(HubFrame f, bool withBars)
        {
            int[] siteCounts = CountNationSettlements();
            for (int i = 0; i < Cultures.Length; i++)
            {
                string key = Cultures[i];
                string name = CanonicalCultureNames.Get(key, ja);
                Faction faction = RimWorld17TerritoryGovernanceAndIndependenceController.NationFaction(key);
                int gw = faction == null ? 0 : faction.PlayerGoodwill;
                string stance;
                if (faction == null) stance = ja ? "未接触" : "Unknown";
                else if (faction.PlayerRelationKind == FactionRelationKind.Ally) stance = ja ? "友好" : "Ally";
                else if (faction.PlayerRelationKind == FactionRelationKind.Hostile) stance = ja ? "敵対" : "Hostile";
                else stance = ja ? "中立" : "Neutral";

                string left = siteCounts[i] > 0
                    ? String.Format(ja ? "{0}　（{1} 拠点）" : "{0}  ({1} sites)", name, siteCounts[i])
                    : name;
                string right = String.Format("{0} ({1:+#;-#;0})  ›", stance, gw);
                float progress = withBars ? Mathf.Clamp01((gw + 100f) / 200f) : -1f;

                Color32 c = RimWorld17WorldTerritoryOverlay.TerritoryColor(i, true, false);
                HubRow row = f.Line(K.Powers, left, delegate { Open(K.FactionSituation); }, progress);
                if (row != null)
                {
                    row.WithSwatch(c.r / 255f, c.g / 255f, c.b / 255f);
                    row.RightText = right;
                    row.SingleLine = true;
                    row.KeepVisible = true;
                    row.Tip = ja
                        ? String.Format("{0}：関係 {1}（{2}）・保有拠点 {3} 箇所。クリックで勢力情勢の詳細を開きます。", name, gw, stance, siteCounts[i])
                        : String.Format("{0}: Goodwill {1} ({2}), {3} settlements. Click to open full faction details.", name, gw, stance, siteCounts[i]);
                }
            }
        }

        private void PopulateBanner(HubFrame f)
        {
            int colonists, silver, wealth, homeCount, cityTier;
            float foodDays;
            string cityName;
            GatherColonyMetrics(out colonists, out silver, out wealth, out foodDays, out homeCount, out cityTier, out cityName);

            f.HeaderTitle = ja ? "継承圏" : "Inheritance";
            int day = projection == null ? 0 : projection.CampaignDay;
            string aff = AffiliationSummaryText(f);
            string rankLabel = Rank(f, cityTier);
            f.HeaderMeta = String.Format(
                ja ? "Day {0}  ｜  {1}  ｜  {2}（位 {3}）  ｜  入植者 {4} 名" : "Day {0}  |  {1}  |  {2} (Tier {3})  |  {4} colonists",
                day, aff, rankLabel, cityTier, colonists);

            var overlay = RimWorld17WorldTerritoryOverlay.Current;
            bool on = overlay != null && overlay.Mode != WorldTerritoryOverlayMode.Off;
            f.HeaderToggleLabel = ja ? (on ? "領土色：ON" : "領土色：OFF") : (on ? "Territory: ON" : "Territory: OFF");
            f.HeaderToggleAction = delegate
            {
                var ov = RimWorld17WorldTerritoryOverlay.Current;
                if (ov != null) ov.ToggleTerritoryColor();
                else Report(f.T(K.Disabled));
            };
        }

        private void NextAction(HubFrame f, K destination, string title, string hint)
        {
            f.StartFull(false, destination, title);
            HubRow action = f.Line(destination, hint, delegate { nav.Select(destination); }, -1f);
            if (action != null) action.RightText = f.T(destination) + "  ›";
        }

        private void Populate(HubFrame f)
        {
            var host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host != null && host.IsFaulted)
            { f.Start(true, K.Fault, f.T(K.Fault)); return; }

            projection = supplied;
            if (projection == null && RimWorld17MainTabBridge.WorldProjection != null)
                projection = RimWorld17MainTabBridge.WorldProjection();
            if (projection != null && projection.IsFaulted)
            { f.Start(true, K.Fault, f.T(K.Fault)); return; }

            PopulateBanner(f);

            var factory = RimWorld17MainTabBridge.ColonyWindowFactory;
            outposts = world == null || factory == null ? null : factory() as IHubOutposts;
            if (projection == null && nav.Section != 2)
            {
                f.Card(K.Title);
                f.Note(K.Inactive);
                f.Jump(K.Sites, K.Sites);
                if (world != null && host != null) Recovery(f, false);
                return;
            }

            int letters = 0;
            if (Find.LetterStack != null && Find.LetterStack.LettersListForReading != null)
                foreach (Letter letter in Find.LetterStack.LettersListForReading)
                {
                    var request = letter as RimWorld17DiplomacyChoiceLetter;
                    if (request != null && !request.resolved) letters++;
                }
            var defense = RimWorld17CityDefenseAndLiberationController.Current;
            int sieges = defense == null ? 0 : defense.ActiveSieges.Count;
            var occupation = RimWorld17OccupationAndEvacuationController.Current;
            int occupied = occupation == null ? 0 : occupation.OccupiedCities.Count;
            var swarm = RimWorld17SwarmCampaignCommandController.Current;
            bool danger = swarm != null && swarm.GetCurrentStage() >= 3;
            int alerts = outposts == null ? 0 : outposts.AlertCount;
            var gazette = RimWorld17SphereGazetteController.Current;
            int issues = gazette == null ? 0 : gazette.Issues.Count;

            f.Badges[1] = letters;
            f.Badges[2] = alerts;
            f.Badges[4] = sieges + occupied + (danger ? 1 : 0);
            f.Badges[0] = letters + alerts + f.Badges[4];
            if (issues > 0 && projection != null && gazette.LatestIssue != null &&
                gazette.LatestIssue.publishedDay == projection.CampaignDay) f.Badges[3] = 1;
            var festival = RimWorld17FestivalCalendarAndPlannerController.Current;
            if (festival != null && festival.History != null)
                foreach (var entry in festival.History)
                    if (entry != null && entry.Tick / GenDate.TicksPerDay == tick / GenDate.TicksPerDay) f.Badges[3]++;

            var treaty = RimWorld17SixNationTreatyController.Current;
            int signed = treaty == null ? 0 : treaty.SignedTreatyCount;
            var latest = gazette == null ? null : gazette.LatestIssue;
            string headline = latest == null ? null : latest.GetHeadline(ja);

            int colonists, silver, wealth, homeCount, cityTier;
            float foodDays;
            string cityName;
            GatherColonyMetrics(out colonists, out silver, out wealth, out foodDays, out homeCount, out cityTier, out cityName);

            int friends = 0, enemies = 0;
            for (int n = 0; n < Cultures.Length; n++)
            {
                var nf = RimWorld17TerritoryGovernanceAndIndependenceController.NationFaction(Cultures[n]);
                if (nf == null) continue;
                if (nf.PlayerRelationKind == FactionRelationKind.Ally) friends++;
                if (nf.PlayerRelationKind == FactionRelationKind.Hostile) enemies++;
            }

            switch (page)
            {
                case K.Overview:
                {
                    // Row 1 Left: Colony & Allegiance Summary
                    f.Start(false, K.Identity, ja ? "自勢力・所属" : "Colony & Allegiance");
                    HubRow affRow = f.Line(K.Identity, AffiliationSummaryText(f), null, -1f);
                    if (affRow != null) { affRow.Hero = true; affRow.RightText = Rank(f, cityTier) + (ja ? "（位 " + cityTier + "）" : " · T" + cityTier); }
                    HubRow kpiRow = f.Line(K.Growth,
                        String.Format(ja ? "入植者 {0} 名　｜　銀 {1:N0}　｜　食料 約{2:0.0}日分" : "{0} colonists  |  {1:N0} silver  |  ~{2:0.0}d food",
                            colonists, silver, foodDays), null, -1f);
                    if (kpiRow != null) kpiRow.Muted = true;
                    HubRow affBtn = f.Line(K.Allegiance, ja ? "所属・都市の位を確認" : "Allegiance & city rank", delegate { nav.Select(K.Allegiance); }, -1f);
                    if (affBtn != null) affBtn.RightText = ja ? "開く ›" : "Open ›";

                    // Row 1 Right: Current Goals
                    f.Start(false, K.Today, ja ? "いまの目標" : "Current Goals");
                    var progress = RimWorld17ExchangeWorld11.Current;
                    if (progress != null && RimWorld17TerritoryGovernanceAndIndependenceController.Active)
                    {
                        var state = RimWorld17TerritoryGovernanceAndIndependenceController.Instance.State;
                        var home = Find.AnyPlayerHomeMap;
                        var town = home == null ? null : home.Parent as Settlement;
                        var guidance = progress.HomeGoals(state.Owner, town != null && town.namedByPlayer &&
                            town.HasName && Faction.OfPlayer.HasName, state.Chosen);
                        int shown = 0;
                        foreach (string goal in guidance.Goals)
                        {
                            if (shown == 3) break;
                            K target = guidance.Targets[shown++];
                            HubRow gr = f.Line(K.Today, goal, delegate { nav.Select(target); }, -1f);
                            if (gr != null) gr.RightText = "›";
                        }
                    }
                    else
                    {
                        int added = 0;
                        foreach (K goal in HubGoals.Choose(sieges, alerts, letters, danger, Find.AnyPlayerHomeMap != null, projection.CampaignDay))
                        {
                            if (added++ >= 3) break;
                            f.Jump(goal, HubGoals.Target(goal));
                        }
                    }

                    // Row 2 FullWidth: Six Nations Quick Table
                    f.StartFull(false, K.Powers, String.Format(
                        ja ? "6 国家 クイック状況　（友好 {0} ／ 敵対 {1} ／ 条約 {2}）" : "Six Nations Overview  ({0} allies / {1} hostile / {2} treaties)",
                        friends, enemies, signed));
                    AddSixNationRows(f, false);

                    // Row 3 Left: Status & Latest Gazette
                    bool urgent = f.Badges[0] > 0;
                    f.Start(urgent, K.Latest, ja ? "世界状況・最新継承圏報" : "Status & Latest Gazette");
                    if (urgent)
                    {
                        K target = sieges + occupied > 0 || danger ? K.Threat : alerts > 0 ? K.Sites : K.Treaties;
                        string warning = sieges > 0 ? f.T(K.Sieges, sieges) : occupied > 0 ? f.T(K.Occupied, occupied) :
                            danger ? swarm.GetStageName(swarm.GetCurrentStage(), ja) : alerts > 0 ?
                            f.T(K.OutpostAlerts, alerts) : f.T(K.Letters, letters);
                        HubRow wr = f.Line(K.Urgent, warning, delegate { nav.Select(target); }, -1f);
                        if (wr != null) wr.RightText = ja ? "対応 ›" : "Act ›";
                    }
                    else
                    {
                        HubRow calm = f.Line(K.Calm, ja ? "現在、緊急警報はありません" : "No urgent alerts", null, -1f);
                        if (calm != null) calm.RightText = ja ? "平穏" : "Calm";
                    }
                    HubRow newsRow = f.Line(K.Issue,
                        String.IsNullOrEmpty(headline) ? (ja ? "最新号はまだ発行されていません" : "No gazette issue published yet") : headline,
                        delegate { Open(K.SphereGazette); }, -1f);
                    if (newsRow != null) newsRow.RightText = String.IsNullOrEmpty(headline)
                        ? (ja ? "一覧へ ›" : "Archive ›") : (ja ? "読む ›" : "Read ›");

                    // Row 3 Right: Quick Shortcuts
                    f.Start(false, K.Shortcuts, ja ? "主要画面へ移動" : "Quick Navigation");
                    HubRow b1 = f.Line(K.Powers, ja ? "6国の勢力・実測比較" : "Faction power comparison", delegate { Open(K.FactionSituation); }, -1f);
                    if (b1 != null) b1.RightText = ja ? "開く ›" : "Open ›";
                    HubRow b2 = f.Line(K.Goals, ja ? "勝利ルートと長期目標" : "Victory paths & goals", delegate { nav.Select(K.Goals); }, -1f);
                    if (b2 != null) b2.RightText = ja ? "開く ›" : "Open ›";
                    break;
                }

                case K.Powers:
                {
                    f.StartFull(false, K.Powers, String.Format(
                        ja ? "6 国家 勢力・関係一覧　（友好 {0} ／ 敵対 {1}）" : "Six Nations Relations  ({0} allies / {1} hostile)",
                        friends, enemies));
                    AddSixNationRows(f, true);

                    f.StartFull(false, K.Powers, RimWorld17StrategicWarDiplomacyWindow.PartySummary(ja));
                    f.Line(K.Powers, ja ? "戦線と戦略外交（部隊・出兵・停戦・大巣域）" : "Strategic diplomacy (parties, dispatch, ceasefires & hive)",
                        delegate { Find.WindowStack.Add(new RimWorld17StrategicWarDiplomacyWindow()); }, -1f);

                    f.StartFull(false, K.Powers, RimWorld17HeroBountyDoctrineWindow.HeroDoctrineSummary(ja));
                    HubRow hb1 = f.Line(K.Powers, ja ? "6国家の英雄名鑑・共闘/勧誘・国家方針（ドクトリン）" : "National heroes (aid, recruit, duels) & national doctrine",
                        delegate { Find.WindowStack.Add(new RimWorld17HeroBountyDoctrineWindow(0)); }, -1f);
                    if (hb1 != null) hb1.RightText = ja ? "開く ›" : "Open ›";
                    HubRow hb2 = f.Line(K.Powers, RimWorld17HeroBountyDoctrineWindow.BountySummary(ja),
                        delegate { Find.WindowStack.Add(new RimWorld17HeroBountyDoctrineWindow(1)); }, -1f);
                    if (hb2 != null) hb2.RightText = ja ? "掲示板 ›" : "Board ›";

                    f.Start(false, K.FactionSituation, ja ? "詳細比較（実数データ）" : "Detailed Power Comparison");
                    HubRow fn = f.Line(K.Powers, ja ? "6国と自勢力の人口・資産・軍事・兵站を実数で比較" : "Compare population, wealth, military & logistics", null, -1f);
                    if (fn != null) fn.Muted = true;
                    HubRow fb = f.Line(K.FactionSituation, ja ? "勢力情勢を開く" : "Open Faction Situation", delegate { Open(K.FactionSituation); }, -1f);
                    if (fb != null) fb.RightText = ja ? "詳細 ›" : "Open ›";

                    f.Start(false, K.Borders, ja ? "世界地図・国境安全度" : "World Atlas & Borders");
                    HubRow bn = f.Line(K.Borders, ja ? "各地域の安全度・交易路・国境摩擦を確認" : "Inspect regional safety, trade roads & borders", null, -1f);
                    if (bn != null) bn.Muted = true;
                    HubRow bb = f.Line(K.WorldAtlasAndSafety, ja ? "世界地図・安全度を開く" : "Open World Atlas", delegate { Open(K.WorldAtlasAndSafety); }, -1f);
                    if (bb != null) bb.RightText = ja ? "詳細 ›" : "Open ›";
                    break;
                }

                case K.Treaties:
                {
                    f.Start(false, K.Treaties, ja ? "条約・評議会" : "Treaties & Council");
                    HubRow tr = f.Line(K.Charters, signed == 0 ? (ja ? "締結済み条約なし" : "No active treaties") : f.T(K.Charters, signed), null, -1f);
                    if (tr != null) { tr.Hero = true; tr.RightText = letters > 0 ? f.T(K.Letters, letters) : (ja ? "未回答 0" : "0 pending"); }
                    HubRow tn = f.Line(K.Treaties, ja ? "贈与・要請達成・見返り付き協定で友好を深めます" : "Build relations via real gifts, quests, and trade-offs", null, -1f);
                    if (tn != null) tn.Muted = true;
                    HubRow tb = f.Line(K.SixNationTreaty, ja ? "条約・評議会を開く" : "Open Treaties", delegate { Open(K.SixNationTreaty); }, -1f);
                    if (tb != null) tb.RightText = ja ? "開く ›" : "Open ›";

                    f.Start(false, K.Exchange, ja ? "交易・依頼・文化交流" : "Trade & Requests");
                    HubRow en = f.Line(K.Exchange, ja ? "キャラバンで街道を旅して他国都市と交易・訪問" : "Travel roads by caravan to trade & visit foreign cities", null, -1f);
                    if (en != null) en.Muted = true;
                    HubRow eb1 = f.Line(K.TradeLedgerAndTariff, ja ? "交易台帳・関税を開く" : "Open Trade Ledger", delegate { Open(K.TradeLedgerAndTariff); }, -1f);
                    if (eb1 != null) eb1.RightText = ja ? "開く ›" : "Open ›";
                    HubRow eb2 = f.Line(K.CulturalQuestBoard, ja ? "文化依頼ボードを開く" : "Open Quest Board", delegate { Open(K.CulturalQuestBoard); }, -1f);
                    if (eb2 != null) eb2.RightText = ja ? "開く ›" : "Open ›";
                    break;
                }

                case K.Allegiance:
                {
                    f.Start(false, K.Identity, ja ? "現在の所属と統治" : "Allegiance & Sovereignty");
                    HubRow ar = f.Line(K.Identity, AffiliationSummaryText(f), null, -1f);
                    if (ar != null) ar.Hero = true;
                    if (RimWorld17TerritoryGovernanceAndIndependenceController.Active)
                    {
                        var st = RimWorld17TerritoryGovernanceAndIndependenceController.Instance.State;
                        string ownerTxt = TerritoryGovernanceState.Nation(st.Owner)
                            ? (ja ? "着陸領土の統治国：" : "Territory owner: ") + CanonicalCultureNames.Get(st.Owner, ja)
                            : (ja ? "着陸領土：中立・辺境地帯" : "Territory: Neutral frontier");
                        HubRow ow = f.Line(K.Local, ownerTxt, null, -1f);
                        if (ow != null) ow.Muted = true;
                        if (st.Home >= 0)
                        {
                            HubRow ab = f.Line(K.Political, ja ? "所属変更・独立交渉を開く" : "Open Affiliation & Independence",
                                delegate { if (RimWorld17TerritoryGovernanceAndIndependenceController.Active) RimWorld17TerritoryGovernanceAndIndependenceController.Instance.Open(); }, -1f);
                            if (ab != null) ab.RightText = ja ? "開く ›" : "Open ›";
                        }
                    }

                    f.Start(false, K.SixNationOfficeAndHonor, ja ? "6 国家 官位・栄誉" : "Offices & Honors");
                    HubRow on = f.Line(K.Political, ja ? "実績と信頼を積むことで各国の官位へ昇進できます" : "Earn standing through deeds to advance in national offices", null, -1f);
                    if (on != null) on.Muted = true;
                    HubRow ob = f.Line(K.SixNationOfficeAndHonor, ja ? "官位・栄誉画面を開く" : "Open Office & Honor", delegate { Open(K.SixNationOfficeAndHonor); }, -1f);
                    if (ob != null) ob.RightText = ja ? "開く ›" : "Open ›";
                    break;
                }

                case K.Growth:
                {
                    f.Start(false, K.City, ja ? "自都市の位と昇格" : "City Tier & Promotion");
                    float tierRatio = 1f;
                    string nextHint = ja ? "最高位（位 5）に到達済み" : "Maximum Tier 5 reached";
                    var ctrl = Tier.TryGetCurrent();
                    Map primary = map != null && map.IsPlayerHome ? map : Find.AnyPlayerHomeMap;
                    if (ctrl != null && primary != null && cityTier < 5)
                    {
                        var gate = Tier.GetThreshold(cityTier + 1);
                        var m = ctrl.MeasureMap(primary);
                        tierRatio = Tier.ComputeRequirementProgressRatio(m, gate);
                        nextHint = gate.MinSilver > 0
                            ? String.Format(ja ? "次：{0}（入植者 {1}・ベッド {2}・銀 {3:N0}）" : "Next: {0} ({1} pawns, {2} beds, {3:N0} silver)",
                                Rank(f, cityTier + 1), gate.MinColonists, gate.MinBeds, gate.MinSilver)
                            : String.Format(ja ? "次：{0}（入植者 {1}・ベッド {2}）" : "Next: {0} ({1} pawns, {2} beds)",
                                Rank(f, cityTier + 1), gate.MinColonists, gate.MinBeds);
                    }
                    HubRow cr = f.Line(K.CurrentRank, Rank(f, cityTier) + (ja ? "（位 " + cityTier + " / 5）" : " · Tier " + cityTier + " / 5"), null, tierRatio);
                    if (cr != null) cr.Hero = true;
                    HubRow ch = f.Line(K.NextRank, nextHint, null, -1f);
                    if (ch != null) ch.Muted = true;
                    HubRow cb = f.Line(K.PlayerCityTier, ja ? "都市の位・昇格条件を開く" : "Open City Tier", delegate { Open(K.PlayerCityTier); }, -1f);
                    if (cb != null) cb.RightText = ja ? "開く ›" : "Open ›";

                    f.Start(false, K.Growth, ja ? "自拠点の実測データ" : "Colony Live Metrics");
                    HubRow m1 = f.Line(K.Growth, ja ? "入植者数" : "Colonists", null, -1f);
                    if (m1 != null) m1.RightText = colonists + (ja ? " 名" : "");
                    HubRow m2 = f.Line(K.Growth, ja ? "総資産 ／ シルバー" : "Wealth / Silver", null, -1f);
                    if (m2 != null) m2.RightText = String.Format("{0:N0} / {1:N0}", wealth, silver);
                    HubRow m3 = f.Line(K.Growth, ja ? "備蓄食料の目安" : "Food Reserve", null, -1f);
                    if (m3 != null) m3.RightText = String.Format(ja ? "約 {0:0.0} 日分" : "~{0:0.0} days", foodDays);
                    HubRow mb = f.Line(K.ProsperityOverview, ja ? "長期繁栄・マイルストーンを開く" : "Open Prosperity", delegate { Open(K.ProsperityOverview); }, -1f);
                    if (mb != null) mb.RightText = ja ? "開く ›" : "Open ›";

                    f.StartFull(false, K.City, ja ? "都市位 1〜5 昇格ロードマップ" : "City Tier 1–5 Roadmap");
                    for (int t = 1; t <= 5; t++)
                    {
                        var th = Tier.GetThreshold(t);
                        string cond = t == 1
                            ? (ja ? "初期段階（開拓拠点の設立）" : "Starting settlement")
                            : (th.MinSilver > 0
                                ? String.Format(ja ? "入植者 {0}・ベッド {1}・銀 {2:N0}" : "{0} pawns, {1} beds, {2:N0} silver", th.MinColonists, th.MinBeds, th.MinSilver)
                                : String.Format(ja ? "入植者 {0}・ベッド {1}" : "{0} pawns, {1} beds", th.MinColonists, th.MinBeds));
                        string label = String.Format(ja ? "位 {0}　{1}　—　{2}" : "Tier {0}  {1}  —  {2}", t, Rank(f, t), cond);
                        string stateTxt = t < cityTier ? (ja ? "達成済" : "Done") : (t == cityTier ? (ja ? "現在" : "Current") : (ja ? "未到達" : "Locked"));
                        HubRow trRow = f.Line(K.PlayerCityTier, label, delegate { Open(K.PlayerCityTier); }, -1f);
                        if (trRow != null)
                        {
                            trRow.RightText = stateTxt + "  ›";
                            trRow.KeepVisible = true;
                            if (t > cityTier) trRow.Muted = true;
                        }
                    }
                    break;
                }

                case K.Sites:
                {
                    int siteCount = outposts == null ? 0 : outposts.SiteCount;
                    f.Start(alerts > 0, K.Sites, ja ? "委任拠点" : "Delegated Outposts");
                    HubRow sr = f.Line(K.Sites, siteCount == 0 ? (ja ? "委任拠点 0 箇所" : "0 outposts") : (siteCount + (ja ? " 箇所稼働中" : " active")), null, -1f);
                    if (sr != null) { sr.Hero = true; sr.RightText = alerts > 0 ? f.T(K.OutpostAlerts, alerts) : (ja ? "警報 0" : "0 alerts"); }
                    HubRow sn = f.Line(K.Sites, siteCount == 0
                        ? (ja ? "別マップへ前哨基地を設立すると委任管理が解放されます" : "Establish a second outpost to manage delegated sites")
                        : (ja ? "各委任拠点の補給・医療・人員シフトを管理します" : "Manage supply, medical triage, and shifts"), null, -1f);
                    if (sn != null) sn.Muted = true;
                    HubRow sb = f.Line(K.ColonyOverview, ja ? "委任拠点ダッシュボードを開く" : "Open Outposts", delegate { Open(K.ColonyOverview); }, -1f);
                    if (sb != null) sb.RightText = ja ? "開く ›" : "Open ›";

                    f.Start(false, K.Transport, ja ? "キャラバン・輸送計画" : "Caravan & Logistics");
                    HubRow tn = f.Line(K.Transport, ja ? "街道を使った都市訪問・交易・拠点間補給ルートを計画" : "Plan highway caravan visits, trade, and resupply", null, -1f);
                    if (tn != null) tn.Muted = true;
                    HubRow tb = f.Line(K.CaravanLogisticsPlanner, ja ? "キャラバン輸送計画を開く" : "Open Caravan Planner", delegate { Open(K.CaravanLogisticsPlanner); }, -1f);
                    if (tb != null) tb.RightText = ja ? "開く ›" : "Open ›";
                    break;
                }

                case K.Festivals:
                {
                    int held = festival == null || festival.History == null ? 0 : festival.History.Count;
                    f.Start(false, K.Festivals, ja ? "24 季節祭事" : "24 Seasonal Festivals");
                    HubRow fr = f.Line(K.Festivals, held == 0 ? (ja ? "未開催（年4季節×6文化）" : "0 held (24 seasonal)") : (ja ? "開催済み " + held + " 回" : held + " held"), null, -1f);
                    if (fr != null) fr.Hero = true;
                    HubRow fn = f.Line(K.Festivals, ja ? "季節ごとの文化祭事を計画・開催して交流を深めます" : "Plan and host seasonal festivals across six cultures", null, -1f);
                    if (fn != null) fn.Muted = true;
                    HubRow fb = f.Line(K.FestivalCalendarAndPlanner, ja ? "祭事カレンダーを開く" : "Open Festival Calendar", delegate { Open(K.FestivalCalendarAndPlanner); }, -1f);
                    if (fb != null) fb.RightText = ja ? "開く ›" : "Open ›";

                    f.Start(false, K.Relics, ja ? "18 継承遺物・文化図鑑" : "18 Heirlooms & Codex");
                    HubRow rn = f.Line(K.Relics, ja ? "6国家の継承遺物・世界設定・伝承を閲覧します" : "Browse 18 generational heirlooms and cultural lore", null, -1f);
                    if (rn != null) rn.Muted = true;
                    HubRow rb = f.Line(K.Codex, ja ? "継承圏図鑑を開く" : "Open Sphere Codex", delegate { Open(K.Codex); }, -1f);
                    if (rb != null) rb.RightText = ja ? "開く ›" : "Open ›";

                    f.StartFull(false, K.Festivals, ja ? "6 国家の固有文化・季節祭事（各 4 祭事 ／ 3 継承遺物）" : "Six Cultural Traditions (4 Festivals & 3 Heirlooms Each)");
                    string[] themesJa = new string[]
                    {
                        "星墓 — 星霊記録・追悼と祈念の祭事",
                        "鉄樹 — 生木鍛冶・森と共鳴する工匠の祭事",
                        "炉 — 高熱鋳造・機工と炉火の継承祭",
                        "白冠 — 氷晶観測・静謐と星見の祝祭",
                        "潮環 — 遠洋航海・潮汐と港市の交易祭",
                        "空標 — 高地測量・風と空路の灯火祭"
                    };
                    string[] themesEn = new string[]
                    {
                        "Starmound — Stellar archives & remembrance rites",
                        "Irontree — Living timber-craft & forge festivals",
                        "Furnace — Hearth-smithing & foundry rites",
                        "Whitecrown — Glacial optics & starlight vigils",
                        "Tideloop — Deep-sea navigation & port fairs",
                        "Skybeacon — Highland wind-craft & beacon rites"
                    };
                    for (int ci = 0; ci < Cultures.Length; ci++)
                    {
                        Color32 cc = RimWorld17WorldTerritoryOverlay.TerritoryColor(ci, true, false);
                        HubRow crRow = f.Line(K.FestivalCalendarAndPlanner, ja ? themesJa[ci] : themesEn[ci], delegate { Open(K.FestivalCalendarAndPlanner); }, -1f);
                        if (crRow != null)
                        {
                            crRow.WithSwatch(cc.r / 255f, cc.g / 255f, cc.b / 255f);
                            crRow.RightText = ja ? "4 祭事・3 遺物 ›" : "4 Rites · 3 Relics ›";
                            crRow.KeepVisible = true;
                        }
                    }
                    break;
                }

                case K.Genetics:
                {
                    f.Start(false, K.Genetics, ja ? "遺伝子・ゼノタイプ" : "Genes & Xenotypes");
                    bool bio = RimWorld17CampaignPresetAndBalanceController.UseBiotech();
                    HubRow gr = f.Line(K.Genetics, bio ? (ja ? "308 遺伝子 ／ 16 ゼノタイプ" : "308 Genes / 16 Xenotypes") : (ja ? "Biotech 未導入" : "Biotech inactive"), null, -1f);
                    if (gr != null) gr.Hero = true;
                    HubRow gn = f.Line(K.Genetics, ja ? "6種族と専門系統の遺伝子・代謝バランスを確認" : "Inspect six-species genes and metabolism parity", null, -1f);
                    if (gn != null) gn.Muted = true;
                    if (bio)
                    {
                        HubRow gb = f.Line(K.GeneBrowser, ja ? "遺伝子ブラウザを開く" : "Open Gene Browser", delegate { Open(K.GeneBrowser); }, -1f);
                        if (gb != null) gb.RightText = ja ? "開く ›" : "Open ›";
                    }

                    f.Start(false, K.Building, ja ? "6文化の建築・技術・名工" : "Architecture & Tech");
                    HubRow bn = f.Line(K.Building, ja ? "各国の建築様式・固有装備・技術交換を確認" : "Review cultural architecture, gear, and tech exchange", null, -1f);
                    if (bn != null) bn.Muted = true;
                    HubRow bb1 = f.Line(K.ArchitectureBlueprintGuide, ja ? "建築設計図ガイドを開く" : "Open Blueprint Guide", delegate { Open(K.ArchitectureBlueprintGuide); }, -1f);
                    if (bb1 != null) bb1.RightText = ja ? "開く ›" : "Open ›";
                    HubRow bb2 = f.Line(K.TechExchange, ja ? "技術交換を開く" : "Open Tech Exchange", delegate { Open(K.TechExchange); }, -1f);
                    if (bb2 != null) bb2.RightText = ja ? "開く ›" : "Open ›";
                    break;
                }

                case K.News:
                {
                    f.Start(false, K.Latest, ja ? "継承圏報（ニュース）" : "Sphere Gazette");
                    HubRow nr = f.Line(K.Latest, String.IsNullOrEmpty(headline) ? (ja ? "まだ発行されていません" : "No issue yet") : headline, null, -1f);
                    if (nr != null) { nr.Hero = true; nr.RightText = issues + (ja ? " 号" : " issues"); }
                    HubRow nb = f.Line(K.SphereGazette, ja ? "継承圏報のアーカイブ" : "Sphere Gazette archive", delegate { Open(K.SphereGazette); }, -1f);
                    if (nb != null) nb.RightText = issues == 0 ? (ja ? "開く ›" : "Open ›") : (ja ? "読む ›" : "Read ›");

                    f.Start(false, K.News, ja ? "年代記・リラの語り" : "Chronicle & Lira");
                    HubRow cn = f.Line(K.News, ja ? "世界の出来事・リラの手紙・文学記録を振り返ります" : "Review world chronicle, Lira's letters, and stories", null, -1f);
                    if (cn != null) cn.Muted = true;
                    HubRow cb1 = f.Line(K.Chronicle, ja ? "年代記を開く" : "Open Chronicle", delegate { Open(K.Chronicle); }, -1f);
                    if (cb1 != null) cb1.RightText = ja ? "開く ›" : "Open ›";
                    HubRow cb2 = f.Line(K.LiraStoryTheater, ja ? "リラ物語劇場を開く" : "Open Lira Theater", delegate { Open(K.LiraStoryTheater); }, -1f);
                    if (cb2 != null) cb2.RightText = ja ? "開く ›" : "Open ›";
                    break;
                }

                case K.Threat:
                {
                    int stage = swarm == null ? 0 : swarm.GetCurrentStage();
                    int tp = swarm == null ? 0 : swarm.ThreatPoints;
                    float tpRatio = stage < 2 ? 0f : (float)tp / Math.Max(1, RimWorld17SwarmCampaignCommandController.MaxThreatPoints);
                    f.Start(danger, K.Threat, ja ? "還元群 警戒ステータス" : "Reduction Swarm Threat");
                    HubRow tr = f.Line(K.Threat, stage < 2
                        ? (ja ? "未出現（第 2 段階から）" : "Dormant (Stage 2+)")
                        : swarm.GetStageName(stage, ja), null, tpRatio);
                    if (tr != null)
                    {
                        tr.Hero = true;
                        tr.RightText = stage < 2
                            ? (ja ? "第 1 段階・待機" : "Stage 1 · Idle")
                            : String.Format(ja ? "脅威 {0}" : "Threat {0}", tp);
                    }
                    HubRow tb = f.Line(K.SwarmCampaignCommand, ja ? "還元群対策本部を開く" : "Open Swarm Command", delegate { Open(K.SwarmCampaignCommand); }, -1f);
                    if (tb != null) tb.RightText = ja ? "開く ›" : "Open ›";

                    f.Start(sieges + occupied > 0, K.Sieges, ja ? "都市防衛・包囲・難民" : "City Defense & Relief");
                    HubRow dr = f.Line(K.Sieges, sieges == 0 && occupied == 0
                        ? (ja ? "包囲・占領なし" : "No active sieges")
                        : String.Format(ja ? "包囲 {0} 件 ／ 占領 {1} 都市" : "{0} sieges / {1} occupied", sieges, occupied), null, -1f);
                    if (dr != null) dr.Hero = true;
                    HubRow db1 = f.Line(K.CityDefense, ja ? "都市防衛・救援を開く" : "Open City Defense", delegate { Open(K.CityDefense); }, -1f);
                    if (db1 != null) db1.RightText = ja ? "開く ›" : "Open ›";
                    HubRow db2 = f.Line(K.RefugeeAndAsylumCenter, ja ? "難民支援センターを開く" : "Open Refugee Center", delegate { Open(K.RefugeeAndAsylumCenter); }, -1f);
                    if (db2 != null) db2.RightText = ja ? "開く ›" : "Open ›";

                    f.StartFull(false, K.Threat, RimWorld17StrategicWarDiplomacyWindow.HiveSummary(ja));
                    f.Line(K.Threat, ja ? "還元群の大巣域を確認" : "Inspect the Reduction Swarm hive",
                        delegate { Find.WindowStack.Add(new RimWorld17StrategicWarDiplomacyWindow(3)); }, -1f);

                    f.StartFull(false, K.Threat, ja ? "還元群の警戒段階（第 1〜第 5 段階）" : "Reduction Swarm Escalation (Stages 1–5)");
                    int effectiveStage = Math.Max(1, Math.Min(5, stage == 0 ? 1 : stage));
                    string[] stagesJa = new string[]
                    {
                        "第 1 段階：平穏期 — 開拓と備蓄・6国家との外交準備",
                        "第 2 段階：前兆期 — 辺境に還元群の偵察個体が出現",
                        "第 3 段階：侵攻期 — 各国都市への包囲・防衛戦が本格化",
                        "第 4 段階：総力期 — 6国家協調・広域支援網の維持が必須",
                        "第 5 段階：決戦期 — 星の存続を懸けた最終防衛フェーズ"
                    };
                    string[] stagesEn = new string[]
                    {
                        "Stage 1: Calm — establish your colony and build alliances",
                        "Stage 2: Omen — Swarm scouts begin probing frontier routes",
                        "Stage 3: Incursion — coordinated sieges threaten regional cities",
                        "Stage 4: Total War — six-nation defense network under heavy pressure",
                        "Stage 5: Endgame — final stand to safeguard the world"
                    };
                    for (int si = 1; si <= 5; si++)
                    {
                        string stTag = si < effectiveStage ? (ja ? "通過済" : "Past") : (si == effectiveStage ? (ja ? "現在" : "Now") : (ja ? "未到達" : "Later"));
                        HubRow sr = f.Line(K.SwarmCampaignCommand, ja ? stagesJa[si - 1] : stagesEn[si - 1], delegate { Open(K.SwarmCampaignCommand); }, -1f);
                        if (sr != null)
                        {
                            sr.RightText = stTag + "  ›";
                            sr.KeepVisible = true;
                            if (si > effectiveStage) sr.Muted = true;
                        }
                    }
                    break;
                }

                case K.Goals:
                {
                    var victory = RimWorld17HomeOnThisWorldController.Current;
                    var status = victory == null ? null : victory.EvaluateStages();
                    int doneStages = status == null ? 0 : status.CompletedStageCount;
                    int totalStages = status == null || status.Stages == null ? 4 : Math.Max(1, status.Stages.Length);

                    f.StartFull(false, K.Goals, ja ? "3 つの到達ルート（長期目標）" : "Three Paths to Legacy");
                    HubRow g1 = f.Line(K.HomeOnThisWorld, ja ? "① 《この星の家》 — 世代を越えて星に根を下ろす" : "1. Home on This World — build a lasting generational home",
                        delegate { Open(K.HomeOnThisWorld); }, (float)doneStages / totalStages);
                    if (g1 != null) { g1.RightText = String.Format("{0} / {1}  ›", doneStages, totalStages); g1.KeepVisible = true; }

                    bool founded = RimWorld17TerritoryGovernanceAndIndependenceController.Active &&
                        RimWorld17TerritoryGovernanceAndIndependenceController.Instance.State.Founded;
                    HubRow g2 = f.Line(K.Founded, ja ? "② 独立建国（第 7 勢力化） — 自治権購入または独立戦争勝利" : "2. Independent Nation — purchase autonomy or win independence",
                        delegate { nav.Select(K.Allegiance); }, founded ? 1f : -1f);
                    if (g2 != null) { g2.RightText = (founded ? (ja ? "建国済" : "Founded") : AffiliationSummaryText(f)) + "  ›"; g2.KeepVisible = true; }

                    HubRow g3 = f.Line(K.Treaties, ja ? "③ 6 国協調連合 — 6 国家との友好と条約で還元群を退ける" : "3. Six-Nation Coalition — unite all six nations against the Swarm",
                        delegate { Open(K.SixNationTreaty); }, friends / 6f);
                    if (g3 != null) { g3.RightText = String.Format(ja ? "友好 {0} / 6  ›" : "{0} / 6 allies  ›", friends); g3.KeepVisible = true; }

                    f.Start(false, K.Legacy, ja ? "実績・世代アーカイブ" : "Achievements & Legacy");
                    HubRow lb1 = f.Line(K.SphereAchievements, ja ? "継承圏の実績を開く" : "Open Achievements", delegate { Open(K.SphereAchievements); }, -1f);
                    if (lb1 != null) lb1.RightText = ja ? "開く ›" : "Open ›";
                    HubRow lb2 = f.Line(K.GenerationalLegacyArchive, ja ? "世代アーカイブを開く" : "Open Legacy Archive", delegate { Open(K.GenerationalLegacyArchive); }, -1f);
                    if (lb2 != null) lb2.RightText = ja ? "開く ›" : "Open ›";

                    f.Start(false, K.Goals, ja ? "現在の到達サマリー" : "Current Campaign Standing");
                    HubRow gs1 = f.Line(K.Goals, ja ? "経過日数 ／ 都市の位" : "Campaign Day / City Tier", null, -1f);
                    if (gs1 != null) gs1.RightText = String.Format(ja ? "Day {0} ／ 位 {1}" : "Day {0} / Tier {1}", projection.CampaignDay, cityTier);
                    HubRow gs2 = f.Line(K.Goals, ja ? "友好国 ／ 締結条約" : "Allied Nations / Treaties", null, -1f);
                    if (gs2 != null) gs2.RightText = String.Format(ja ? "{0} 国 ／ {1} 件" : "{0} / {1}", friends, signed);
                    break;
                }
            }

            if (page == K.Treaties && signed == 0)
                NextAction(f, K.Powers, ja ? "交渉相手を選ぶ" : "Choose a negotiating partner",
                    ja ? "6か国の友好度を比べて、関係を深める国を選びましょう。" : "Compare goodwill across the six nations to decide whom to approach.");
            else if (page == K.Allegiance)
                NextAction(f, K.Powers, ja ? "所属先を検討する" : "Compare allegiances",
                    ja ? "各国の領土と自拠点との関係を確認できます。" : "Check each nation's holdings and relations with your colony.");
            else if (page == K.Sites && (outposts == null || outposts.SiteCount == 0))
                NextAction(f, K.Growth, ja ? "前哨基地の設立準備" : "Prepare for an outpost",
                    ja ? "人員を送り出す前に、入植者の数と備蓄食料を確認しましょう。" : "Check your population and food reserves before sending out a team.");
            else if (page == K.Genetics)
                NextAction(f, K.Festivals, ja ? "文化の背景を調べる" : "Explore the six cultures",
                    ja ? "種族ごとの暮らしや伝承は、祭事と継承遺物の一覧から調べられます。" : "Explore each culture through its seasonal festivals and heirlooms.");
            else if (page == K.News && issues == 0)
                NextAction(f, K.Overview, ja ? "初号の発行まで" : "Before the first issue",
                    ja ? "最新の警報と外交状況はホームから確認できます。" : "Check the overview for current alerts and diplomatic relations.");

            foreach (var card in f.Cards)
            {
                for (int i = 0; i < card.Rows.Count; ++i)
                {
                    var row = card.Rows[i];
                    row.SingleLine = true;
                    if (i == 0 && card.Rows.Count > 1 && row.Click == null) row.Heading = true;
                    if (row.Click != null && row.Tip == null) row.Tip = row.Text;
                    if (row.Key == K.Issue && latest != null && !String.IsNullOrEmpty(latest.GetLeadArticle(ja)))
                        row.Tip = row.Text + "\n" + latest.GetLeadArticle(ja);
                }
            }

            if (page == K.Overview) return;
            HubCard moreCard = new HubCard(false) { FullWidth = true };
            moreCard.Rows.Add(new HubRow(K.Review,
                (ja ? "その他の詳細ツール" : "More tools") + (toolsOpen ? " ▴" : " ▾"), ToggleTools, -1)
                { Disclosure = true, Tip = f.T(page), SingleLine = true });
            f.Cards.Add(moreCard);
            if (!toolsOpen) return;
            switch (page)
            {
                case K.Powers:
                    f.Card(K.Shortcuts);
                    Links(f, K.Shortcuts);
                    Links(f, K.Powers);
                    Recovery(f, true);
                    Nations(f, letters, K.Powers);
                    f.Card(K.Borders);
                    Links(f, K.Borders);
                    Borders(f);
                    break;
                case K.Treaties:
                    f.Card(K.Exchange);
                    Links(f, K.Exchange);
                    Links(f, K.Treaties);
                    Nations(f, letters, K.Exchange);
                    break;
                case K.Allegiance: f.Card(K.Identity); Identity(f, true); break;
                case K.Growth: f.Card(K.Growth); Links(f, K.Growth); Cities(f, false); break;
                case K.Sites:
                    foreach (K key in new[] { K.Sites, K.Transport, K.Food })
                    {
                        f.Card(key);
                        Links(f, key);
                        if (outposts != null) outposts.Populate(f, key);
                        else f.Note(K.NoColony);
                    }
                    break;
                case K.Festivals:
                    f.Card(K.Festivals);
                    Calendar(f, festival);
                    f.Card(K.Relics);
                    Heirlooms(f);
                    break;
                case K.Genetics: f.Card(K.Craft); Links(f, K.Craft); Genes(f); break;
                case K.News:
                    f.Card(K.Library);
                    Links(f, K.Lira);
                    Links(f, K.Library);
                    Headlines(f, gazette, issues);
                    Read(f);
                    break;
                case K.Threat:
                    Warnings(f, letters, alerts, sieges, occupied, danger);
                    Links(f, K.Retake);
                    if (swarm != null)
                    {
                        f.Card(K.Threat);
                        f.Note(K.Danger, swarm.ThreatPoints, RimWorld17SwarmCampaignCommandController.MaxThreatPoints);
                        for (int i = 1; i <= 4; i++) f.Line(K.Threat, swarm.GetStageName(i, ja), null, -1);
                    }
                    if (projection.SwarmBanner != null) f.Line(K.AidPlan, projection.SwarmBanner.RecommendedPrepText, null, -1);
                    break;
                case K.Goals: f.Card(K.Legacy); Links(f, K.Goals); Links(f, K.Legacy); Goals(f); break;
            }
        }

        private void Tile(HubFrame f, K heading, string text, K target)
        {
            f.Card(heading);
            Quiet(f, target, text, target, false);
        }

        private void Quiet(HubFrame f, K key, string text, K target, bool standalone = true)
        {
            if (standalone) f.Cards.Add(new HubCard(false));
            f.Line(key, text, delegate {
                if (target == K.Sites || target == K.Exchange) ToggleTools();
                else Open(target);
            }, -1);
        }

        private static void Warnings(HubFrame f, int letters, int alerts, int sieges, int occupied, bool danger)
        {
            f.Start(f.Badges[0] > 0, K.Urgent, f.T(K.Urgent));
            if (f.Badges[0] == 0) f.Note(K.Calm);
            if (sieges > 0) f.Line(K.Sieges, f.T(K.Sieges, sieges), delegate { f.Nav.Select(K.Relief); }, -1);
            if (occupied > 0) f.Line(K.Occupied, f.T(K.Occupied, occupied), delegate { f.Nav.Select(K.Retake); }, -1);
            if (danger) f.Jump(K.AidPlan, K.Threat);
            if (alerts > 0) f.Line(K.OutpostAlerts, f.T(K.OutpostAlerts, alerts), delegate { f.Nav.Select(K.Sites); }, -1);
            if (letters > 0) f.Line(K.Letters, f.T(K.Letters, letters), delegate { f.Nav.Select(K.Exchange); }, -1);
        }

        private void Headlines(HubFrame f, RimWorld17SphereGazetteController gazette, int limit)
        {
            f.Card(K.Latest);
            int shown = 0;
            if (gazette != null)
                foreach (GazetteIssueRecord issue in gazette.Issues)
                {
                    if (shown >= limit) break;
                    if (issue == null || String.IsNullOrEmpty(issue.GetHeadline(ja))) continue;
                    f.Note(K.Issue, issue.issueNumber, issue.GetHeadline(ja));
                    if (!String.IsNullOrEmpty(issue.GetLeadArticle(ja)))
                        f.Line(K.News, issue.GetLeadArticle(ja), null, -1);
                    shown++;
                }
            if (shown == 0) f.Note(K.NoIssue);
        }

        private static string Rank(HubFrame f, int tier)
        {
            K[] names = { K.Rank1, K.Rank2, K.Rank3, K.Rank4, K.Rank5 };
            return f.T(names[Math.Max(1, Math.Min(tier, names.Length)) - 1]);
        }

        partial void ShownTier(Map home, ref int shown);

        private void Cities(HubFrame f, bool one)
        {
            var ctrl = Tier.TryGetCurrent();
            if (ctrl == null || Find.AnyPlayerHomeMap == null) { f.Note(K.Settle); return; }
            List<Map> homes = ctrl.GetPlayerHomeMaps();
            if (one)
            {
                Map selected = map != null && map.IsPlayerHome ? map : Find.AnyPlayerHomeMap;
                homes = new List<Map> { selected };
            }
            foreach (Map home in homes)
            {
                if (home == null) continue;
                var rec = ctrl.FindRecordByMapId(home.uniqueID);
                int tier = rec == null ? 1 : rec.CurrentTier;
                string name = home.Parent == null ? f.T(K.City) : home.Parent.Label;
                int shown = tier;
                ShownTier(home, ref shown);
                if (one)
                {
                    f.Line(K.CurrentRank, Rank(f, shown) + (ja ? "（位 " + shown + "）" : " · Tier " + shown),
                        delegate { Open(K.PlayerCityTier); }, -1);
                    var row = f.Cards[0].Rows[f.Cards[0].Rows.Count - 1];
                    row.Tip = name;
                    if (tier < 5 && shown < 5)
                    {
                        var next = Tier.GetThreshold(tier + 1);
                        row.Tip += "\n" + f.T(K.Requirements, next.MinColonists, next.MinBeds, next.MinFoodNutrition,
                            next.MinProductionAndResearch, next.MinCulturalBuildings, next.MinSilver);
                        if (next.Tier == 5) row.Tip += "\n" + ctrl.MeasureMap(home).LegacyRequirements(ja);
                    }
                    return;
                }
                f.Card(K.CurrentRank, name, Rank(f, shown));
                if (shown >= 5 || tier >= 5) f.Note(K.Top);
                else
                {
                    var gate = Tier.GetThreshold(tier + 1);
                    var metrics = ctrl.MeasureMap(home);
                    f.Line(K.NextRank, f.T(K.NextRank, Rank(f, tier + 1)), null, Tier.ComputeRequirementProgressRatio(metrics, gate));
                    if (gate.Tier == 5)
                        f.Cards[f.Cards.Count - 1].Rows[0].Tip = metrics.LegacyRequirements(ja);
                    f.Note(K.Requirements, gate.MinColonists, gate.MinBeds, gate.MinFoodNutrition,
                        gate.MinProductionAndResearch, gate.MinCulturalBuildings, gate.MinSilver);
                }
                if (rec != null && (int)rec.Specialization != 0)
                {
                    f.Line(K.Growth, Tier.GetSpecializationName(rec.Specialization, ja), null, -1);
                    if (!one) f.Line(K.Growth, Tier.GetSpecializationSummary(rec.Specialization, ja), null, -1);
                }
            }
        }

        private int volume;
        private void Read(HubFrame f)
        {
            var library = LiteraryExpansionCatalog.Current();
            if (library.Count == 0) { f.Note(K.NoData); return; }
            volume = Math.Min(volume, library.Count - 1);
            f.Card(K.Volume, volume + 1, library.Count);
            f.Button(K.Previous, delegate { volume = (volume + library.Count - 1) % library.Count; });
            f.Button(K.Next, delegate { volume = (volume + 1) % library.Count; });
            f.Start(false, K.Library, library[volume].Title);
            foreach (string text in library[volume].Read()) f.Line(K.Library, text, null, -1);
        }

        private void Goals(HubFrame f)
        {
            f.Card(K.Advance);
            Identity(f, true);
            var controller = RimWorld17HomeOnThisWorldController.Current;
            if (controller == null) { f.Note(K.NoData); return; }
            var e = controller.EvaluateStages();
            f.Card(K.HomeOnThisWorld);
            f.Line(K.Ritual, f.T(K.Ritual, e.CompletedStageCount, e.Stages.Length), null,
                (float)e.CompletedStageCount / Math.Max(1, e.Stages.Length));
            foreach (HomeStageStatus stage in e.Stages)
            {
                f.Start(false, K.Goals, stage.GetName(ja));
                f.Note(K.GoalText, stage.GetRequirement(ja), stage.GetCurrentValue(ja));
                if (stage.IsCompleted) f.Note(K.Done);
            }
        }
    }
}
