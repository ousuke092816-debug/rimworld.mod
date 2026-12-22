using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Governance = Inheritance.World.RimWorld17TerritoryGovernanceAndIndependenceController;
using Theater = Inheritance.World.RimWorld17LiveWarTheaterComponent;

namespace Inheritance.World
{
    [StaticConstructorOnStartup]
    internal static class StrategicWarDiplomacyStartup
    {
        static StrategicWarDiplomacyStartup()
        {
            RimWorld17LiveWarTheaterComponent.OpenTheaterWindow = delegate {
                Find.WindowStack.Add(new RimWorld17StrategicWarDiplomacyWindow());
            };
        }
    }

    public sealed class RimWorld17StrategicWarDiplomacyWindow : Window
    {
        private static readonly string[] TabsJa = { "稼働中の世界部隊", "出兵要請・目標指定", "停戦仲介・大連合", "還元群の大巣域" };
        private static readonly string[] TabsEn = { "Active Parties", "Call to Arms", "Ceasefire & Coalition", "Radius-3 Hive Cluster" };
        private static readonly string[] RolesJa = { "戦団", "商隊", "斥候", "援軍", "還元群侵攻群", "使節", "混成山賊" };
        private static readonly string[] RolesEn = { "Warband", "Traders", "Scouts", "Reinforcements", "Reduction Swarm column", "Envoys", "Mixed bandits" };
        private static readonly string[] RingsJa = { "中心ボス", "内郭", "中間", "外周" };
        private static readonly string[] RingsEn = { "Core boss", "Inner", "Middle", "Outer" };
        private static readonly Color Panel = new Color(.12f, .16f, .20f);
        private static readonly Color Selected = new Color(.17f, .31f, .34f);
        private static readonly Color Mint = new Color(.48f, .85f, .76f);
        private static readonly Color Gold = new Color(.97f, .80f, .46f);
        private static readonly Color Muted = new Color(.72f, .79f, .85f);
        private static readonly Color Amber = new Color(1f, .56f, .36f);
        private const int DispatchCost = 300;

        private Vector2 viewport, parties, targets, wars, chronicle, hives;
        private int tab, nation = -1;
        private bool ja, success;
        private string feedback;
        private HomePayment payment;
        private Action pending;

        public RimWorld17StrategicWarDiplomacyWindow() : this(0) { }

        public RimWorld17StrategicWarDiplomacyWindow(int initialTab)
        {
            tab = Mathf.Clamp(initialTab, 0, 3);
            doCloseX = true;
            draggable = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize { get { return WindowUi.Size(960f, 680f); } }

        public override void PostOpen()
        {
            base.PostOpen();
            windowRect = WindowUi.ClearLearningHelper(windowRect);
            payment = HomePayment.Capture();
        }

        internal static string PartySummary(bool japanese)
        {
            Theater theater = Theater.Current;
            if (theater == null) return japanese ? "戦線情報なし" : "Theater unavailable";
            return String.Format(japanese ? "稼働部隊 {0} / {1}　　{2}" : "Active parties {0} / {1}     {2}",
                theater.Model.Parties.Count, LiveWarTheaterModel.MaxActiveParties, Coalition(theater.Model, japanese));
        }

        private static string Coalition(LiveWarTheaterModel model, bool japanese)
        {
            int day = Governance.Day;
            if (!model.IsCoalitionActive(day)) return japanese ? "大連合未結成" : "No active coalition";
            return String.Format(japanese ? "大連合の休戦　残り {0} 日" : "Coalition truce · {0} days left", model.CoalitionEndDay - day);
        }

        private static string Shield(SwarmHiveClusterModel model)
        {
            return Mathf.RoundToInt(model.BossDamageReductionRatio() * 100f) + "%";
        }

        internal static string HiveSummary(bool japanese)
        {
            var cluster = RimWorld17SwarmHiveClusterComponent.Current;
            if (cluster == null) return japanese ? "大巣域の情報なし" : "Hive data unavailable";
            var model = cluster.Model;
            if (!model.Generated) return japanese ? "大巣域（半径3タイル）未偵察" : "Radius-3 hive · Unscouted";
            int remaining = model.TotalRemainingSatelliteTiles() + (model.BossDefeated ? 0 : 1);
            return String.Format(japanese ? "大巣域（半径3タイル）残り {0} タイル　　原初還元王の障壁 {1}" :
                "Radius-3 hive · {0} tiles left     Overmind shield {1}", remaining, Shield(model));
        }

        public override void DoWindowContents(Rect inRect)
        {
            ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            pending = null;
            WindowUi.Draw(inRect, ref viewport, 820f, 496f, doCloseButton, DrawContents);
            // Start map changes and world commands only after all scroll views have closed.
            if (pending != null) pending();
        }

        private void DrawContents(Rect area)
        {
            Text.WordWrap = false;
            Text.Font = GameFont.Medium;
            Label(new Rect(0f, 0f, area.width, 32f), ja ? "戦線と戦略外交" : "War Fronts & Strategic Diplomacy", Gold);
            Text.Font = GameFont.Small;
            float step = (area.width + 6f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                Rect box = new Rect(i * step, 38f, step - 6f, 34f);
                if (Selectable(box, i == tab) && i != tab)
                {
                    tab = i;
                    feedback = null;
                }
                Label(box, (ja ? TabsJa : TabsEn)[i], i == tab ? Mint : Color.white, TextAnchor.MiddleCenter);
                if (i == tab) Widgets.DrawBoxSolid(new Rect(box.x, box.yMax - 3f, box.width, 3f), Mint);
            }

            Rect body = new Rect(0f, 82f, area.width, area.height - 132f);
            Theater theater = Theater.Current;
            string hint;
            if (Find.World == null || Find.WorldObjects == null || Find.WorldGrid == null || Find.WorldGrid.Surface == null ||
                Find.TickManager == null || (tab != 3 && theater == null))
                hint = ja ? "世界の情報を取得できません。" : "World data is unavailable.";
            else if (tab == 0)
            {
                DrawParties(body, theater);
                hint = ja ? "敵部隊の5タイル以内にキャラバンがいると迎撃できます。" :
                    "Move a caravan within 5 tiles to intercept a hostile force.";
            }
            else if (tab == 1)
            {
                DrawDispatch(body, theater);
                hint = ja ? "友好度35以上の国、庇護国、所属国に要請できます。出兵には同盟と共通の敵が必要です。" :
                    "Eligible at 35 goodwill or through affiliation. Dispatch requires an alliance and a common enemy.";
            }
            else if (tab == 2)
            {
                DrawDiplomacy(body, theater);
                hint = ja ? "大連合が成立すると、6国は戦団を呼び戻し、10日間休戦します。" :
                    "Forming a coalition recalls warbands fighting other nations and begins a 10-day truce.";
            }
            else
            {
                DrawHive(body);
                hint = ja ? "巣の3タイル以内から突入できます。周囲の巣を掃討すると原初還元王の障壁が弱まります。" :
                    "Assault from within 3 tiles. Clearing satellite hives weakens the Overmind's shield.";
            }
            Text.WordWrap = true;
            Label(new Rect(0f, body.yMax + 4f, area.width, 46f), feedback ?? hint,
                feedback == null ? Muted : success ? Mint : Amber);
        }

        private static void Label(Rect rect, string text, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            GUI.color = color;
            Text.Anchor = anchor;
            WindowUi.Label(rect, text);
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }

        private static bool Selectable(Rect rect, bool selected)
        {
            Widgets.DrawBoxSolid(rect, selected ? Selected : Panel);
            Widgets.DrawHighlightIfMouseover(rect);
            return Widgets.ButtonInvisible(rect);
        }

        private static void Bar(Rect rect, float ratio, Color color)
        {
            Widgets.DrawBoxSolid(rect, new Color(.06f, .09f, .12f));
            rect.width *= Mathf.Clamp01(ratio);
            if (rect.width > 0f) Widgets.DrawBoxSolid(rect, color);
        }

        private static void Rows(Rect area, ref Vector2 offset, int count, float height, string empty, Action<int, Rect> draw)
        {
            if (count == 0)
            {
                offset = Vector2.zero;
                Label(area, empty, Muted, TextAnchor.MiddleCenter);
                return;
            }
            Rect view = new Rect(0f, 0f, area.width - 20f, count * height);
            offset.y = HubLayout.Clamp(offset.y, view.height, area.height);
            Widgets.BeginScrollView(area, ref offset, view);
            try
            {
                int first = Math.Max(0, Mathf.FloorToInt(offset.y / height));
                for (int i = first; i < count && i * height < offset.y + area.height; i++)
                {
                    Rect row = new Rect(0f, i * height, view.width, height - 4f);
                    Widgets.DrawBoxSolid(row, Panel);
                    draw(i, row);
                }
            }
            finally { Widgets.EndScrollView(); }
        }

        private static Color NationColor(int index)
        {
            if (index == 6) return new Color32(230, 36, 75, 255);
            if (index == 7) return new Color32(255, 176, 60, 255);
            return RimWorld17WorldTerritoryOverlay.TerritoryColor(index, true, false);
        }

        private string NationName(int index)
        {
            if (index == 6) return ja ? "還元群" : "Reduction Swarm";
            if (index == 7) return ja ? "無籍の混成略奪団" : "Mixed-Species Raiders";
            return CanonicalCultureNames.Get(Nations11.Keys[index], ja);
        }

        private static bool ValidTile(int tile)
        {
            return tile >= 0 && tile < Find.WorldGrid.Surface.TilesCount;
        }

        private static Caravan Nearest(int tile, bool hive)
        {
            if (!ValidTile(tile)) return null;
            var location = new PlanetTile(tile, 0);
            Caravan nearest = null;
            float best = Single.MaxValue;
            foreach (Caravan caravan in Find.WorldObjects.Caravans)
            {
                if (!caravan.Spawned || !caravan.IsPlayerControlled || !caravan.Tile.Valid ||
                    caravan.Tile.Layer != Find.WorldGrid.Surface) continue;
                if (caravan.Tile == location) return caravan;
                // Match each component's own range test, including the hive's exact hex cutoff.
                float distance = hive ? Find.WorldGrid.TraversalDistanceBetween(location, caravan.Tile, true, 3) :
                    Find.WorldGrid.ApproxDistanceInTiles(caravan.Tile, location);
                if (distance < 0f || (hive && distance == 0f) || distance > (hive ? 3f : 5f) || distance >= best) continue;
                best = distance;
                nearest = caravan;
            }
            return nearest;
        }

        private void LeaveForMap()
        {
            Close();
            var hub = Find.WindowStack.WindowOfType<RimWorld17InheritanceHubWindow>();
            if (hub != null) hub.Close(false);
            var mainTab = Find.WindowStack.WindowOfType<RimWorld17MainTabBridge>();
            if (mainTab != null) mainTab.Close(false);
        }

        private void MapButton(Rect box, string text, int tile)
        {
            if (WindowUi.ButtonText(box, text, true, true, ValidTile(tile)))
                pending = delegate {
                    LeaveForMap();
                    CameraJumper.TryJump(new GlobalTargetInfo(new PlanetTile(tile, 0)));
                };
        }

        private void Result(bool ok, string message, bool battle = false)
        {
            success = ok;
            feedback = message;
            if (ok && battle)
            {
                LeaveForMap();
                Messages.Message(message, MessageTypeDefOf.NeutralEvent, false);
            }
        }

        private void DrawParties(Rect body, Theater theater)
        {
            var list = theater.Model.Parties;
            Label(new Rect(body.x, body.y, body.width, 36f), PartySummary(ja), Gold);
            Rows(new Rect(body.x, body.y + 42f, body.width, body.height - 42f), ref parties, list.Count, 64f,
                ja ? "現在、移動中の部隊はありません。" : "No parties are on the move.", delegate(int i, Rect row) {
                    TheaterPartyRecord p = list[i];
                    Widgets.DrawBoxSolid(new Rect(0f, row.y, 5f, row.height), NationColor(p.NationIndex));
                    string role = (ja ? RolesJa : RolesEn)[(int)p.Kind];
                    string title = p.Kind == TheaterPartyKind.SwarmColumn ? role : NationName(p.NationIndex) + " · " + role;
                    Label(new Rect(16f, row.y + 4f, row.width - 374f, 26f), title + "  #" + p.Id, Color.white);
                    Label(new Rect(row.xMax - 354f, row.y + 4f, 124f, 26f), (ja ? "戦力 " : "Power ") + p.CombatPower, Gold);
                    Settlement target = ValidTile(p.DestinationTile) ?
                        Find.WorldObjects.SettlementAt(new PlanetTile(p.DestinationTile, 0)) : null;
                    string destination = (target == null ? "" : target.Label + "  ") + "#" + p.DestinationTile;
                    Label(new Rect(16f, row.y + 30f, row.width - 374f, 26f), (ja ? "目標 " : "Target ") + destination, Muted);
                    Label(new Rect(row.xMax - 354f, row.y + 30f, 124f, 26f), ArrivalTime(p), Muted);
                    MapButton(new Rect(row.xMax - 228f, row.y + 13f, 66f, 34f), ja ? "地図" : "Map", p.CurrentTile);
                    Caravan caravan = Nearest(p.CurrentTile, false);
                    if (caravan == null) return;
                    Rect action = new Rect(row.xMax - 154f, row.y + 13f, 146f, 34f);
                    TooltipHandler.TipRegion(action, caravan.Label);
                    if (WindowUi.ButtonText(action, ja ? "迎撃 / 介入" : "Intercept / intervene"))
                        pending = delegate {
                            string message;
                            bool ok = theater.TryInterceptPartyWithCaravan(p.Id, caravan, ja, out message);
                            Result(ok, message, true);
                        };
                });
        }

        private string ArrivalTime(TheaterPartyRecord party)
        {
            float steps = party.RemainingSteps();
            if (steps == 0 && ValidTile(party.CurrentTile) && ValidTile(party.DestinationTile))
                steps = Find.WorldGrid.ApproxDistanceInTiles(new PlanetTile(party.CurrentTile, 0), new PlanetTile(party.DestinationTile, 0));
            float days = Math.Max(0f, steps - party.SegmentProgress) / party.TilesPerDay;
            return days < 1f ? String.Format(ja ? "あと約{0}時間" : "ETA {0} h", Mathf.CeilToInt(days * 24f)) :
                String.Format(ja ? "あと約{0:0.0}日" : "ETA {0:0.0} d", days);
        }

        private static Faction NationFaction(int index)
        {
            Faction faction = Governance.NationFaction(Nations11.Keys[index]);
            return faction == null || faction.deactivated ? null : faction;
        }

        private static bool Eligible(int index, Faction faction)
        {
            var governance = Governance.Instance;
            var state = governance == null ? null : governance.State;
            return (faction != null && faction.PlayerGoodwill >= 35) ||
                (state != null && state.Bound && state.Patron == Nations11.Keys[index]);
        }

        // A campaign truce overrides vanilla hostility, just as it does for the theater.
        private static bool Opposed(LiveWarTheaterModel model, int a, int b)
        {
            if (a == b || model.IsCoalitionActive(Governance.Day)) return false;
            var campaign = RimWorld17ExchangeWorld11.Campaign;
            if (campaign != null)
            {
                var relation = campaign.World.GetRelation(Nations11.Keys[a], Nations11.Keys[b]);
                if (relation.CoalitionCeasefire || relation.Stance == DiplomacyStance.Truce ||
                    relation.Stance == DiplomacyStance.NonAggression || relation.Stance == DiplomacyStance.Allied) return false;
                if (relation.Stance == DiplomacyStance.Hostile) return true;
            }
            Faction left = NationFaction(a), right = NationFaction(b);
            return left != null && right != null && left.HostileTo(right);
        }

        private string Garrison(LiveWarTheaterModel model, Settlement city)
        {
            int tile = city.Tile.tileId;
            SettlementGarrisonRecord record;
            if (model.Garrisons.TryGetValue(tile, out record)) return record.CombatPower.ToString();

            // Preview the same starting strength as the theater without registering a garrison on repaint.
            CityRank rank = CityRank.Frontier;
            TerritorySite site;
            int owner, tier;
            var overlay = RimWorld17WorldTerritoryOverlay.Current;
            if (overlay != null && overlay.TrySite(tile, out site)) rank = site.Rank;
            else if (RimWorld17CityRankIconResolver.TryLocal(city, out owner, out tier) ||
                RimWorld17CityRankIconResolver.TryCity(city.def.defName, out owner, out tier)) rank = (CityRank)(tier - 1);
            return (ja ? "推定 " : "est. ") + LiveWarTheaterModel.DefaultGarrisonForRank(rank);
        }

        private void DrawNations(Rect area)
        {
            if (nation < 0)
            {
                for (int i = 0; i < Nations11.Keys.Length; i++)
                {
                    Faction candidate = NationFaction(i);
                    if (candidate == null || !Eligible(i, candidate)) continue;
                    if (nation < 0) nation = i;
                    if (candidate.PlayerRelationKind == FactionRelationKind.Ally) { nation = i; break; }
                }
                if (nation < 0) nation = 0;
            }

            float step = area.height / Nations11.Keys.Length;
            for (int i = 0; i < Nations11.Keys.Length; i++)
            {
                Faction faction = NationFaction(i);
                Rect box = new Rect(area.x, area.y + step * i, area.width, step - 5f);
                if (Selectable(box, nation == i) && nation != i)
                {
                    nation = i;
                    targets = Vector2.zero;
                    feedback = null;
                }
                Widgets.DrawBoxSolid(new Rect(box.x, box.y, 5f, box.height), NationColor(i));
                float y = box.center.y - 24f;
                Label(new Rect(box.x + 14f, y, 116f, 24f), NationName(i), nation == i ? Gold : Color.white);
                bool eligible = Eligible(i, faction);
                Rect badge = new Rect(box.x + 130f, y, box.width - 140f, 24f);
                Widgets.DrawBoxSolid(badge, new Color(.06f, .09f, .12f));
                Label(badge,
                    eligible ? (ja ? "資格あり" : "Eligible") : (ja ? "条件未達" : "Ineligible"),
                    eligible ? Mint : Muted, TextAnchor.MiddleCenter);
                string goodwill = faction == null ? (ja ? "未接触" : "Unknown") :
                    String.Format(ja ? "友好度 {0:+0;-0;0}" : "Goodwill {0:+0;-0;0}", faction.PlayerGoodwill);
                if (faction != null && faction.PlayerRelationKind == FactionRelationKind.Ally)
                    goodwill += ja ? "　同盟国" : "    Ally";
                Label(new Rect(box.x + 14f, y + 24f, box.width - 22f, 24f), goodwill, Muted);
            }
        }

        private void DrawDispatch(Rect body, Theater theater)
        {
            const float left = 230f;
            Label(new Rect(body.x, body.y, left, 30f), ja ? "要請先" : "Request aid from", Gold);
            DrawNations(new Rect(body.x, body.y + 34f, left, body.height - 34f));
            var model = theater.Model;
            Faction ally = NationFaction(nation);
            string unavailable = null;
            if (model.IsCoalitionActive(Governance.Day)) unavailable = ja ? "大連合の休戦中" : "Coalition truce";
            else if (!Eligible(nation, ally)) unavailable = ja ? "要請資格なし" : "Ineligible";
            else if (ally == null || ally.PlayerRelationKind != FactionRelationKind.Ally)
                unavailable = ja ? "同盟が必要" : "Alliance required";
            bool[] rivals = new bool[Nations11.Keys.Length];
            for (int i = 0; i < rivals.Length; i++) rivals[i] = Opposed(model, nation, i);
            var towns = new List<Settlement>();
            foreach (Settlement city in Find.WorldObjects.Settlements)
            {
                if (!city.Spawned || !city.Tile.Valid || city.Tile.Layer != Find.WorldGrid.Surface) continue;
                int rival = RimWorld17VanillaFactionReplacementBridge.Nation(city.Faction);
                if (rival < 0 || rival >= rivals.Length || rival == nation) continue;
                if (rivals[rival] || city.Faction.HostileTo(Faction.OfPlayer)) towns.Add(city);
            }

            Rect list = new Rect(body.x + left + 16f, body.y + 34f, body.width - left - 16f, body.height - 34f);
            Label(new Rect(list.x, body.y, list.width, 30f),
                (ja ? "目標候補　" : "Rival and hostile settlements   ") + towns.Count, Gold);
            Rows(list, ref targets, towns.Count, 64f, ja ? "該当する目標はありません。" : "No rival or hostile settlements.",
                delegate(int i, Rect row) {
                    Settlement city = towns[i];
                    int rival = RimWorld17VanillaFactionReplacementBridge.Nation(city.Faction);
                    Widgets.DrawBoxSolid(new Rect(0f, row.y, 5f, row.height), NationColor(rival));
                    Label(new Rect(14f, row.y + 4f, row.width - 210f, 26f), NationName(rival) + " · " + city.Label, Color.white);
                    Label(new Rect(14f, row.y + 30f, row.width - 210f, 26f), "#" + city.Tile.tileId +
                        (ja ? "　守備戦力 " : "    Garrison ") + Garrison(model, city), Muted);
                    string reason = unavailable;
                    if (reason == null && (!rivals[rival] || !city.Faction.HostileTo(Faction.OfPlayer)))
                        reason = ja ? "共通の敵ではありません" : "Not a common enemy";
                    Rect action = new Rect(row.xMax - 188f, row.y + (reason == null ? 14f : 3f), 180f, 32f);
                    if (WindowUi.ButtonText(action, ja ? "300銀で出兵要請" : "Dispatch for 300 silver", true, true, reason == null) &&
                        reason == null)
                        pending = delegate { Dispatch(theater, city); };
                    if (reason != null)
                        Label(new Rect(action.x, action.yMax, action.width, 24f), reason, Muted, TextAnchor.MiddleCenter);
                });
        }

        private void Dispatch(Theater theater, Settlement target)
        {
            if (payment.Count(ThingDefOf.Silver) < DispatchCost)
            {
                Result(false, ja ? "本拠地に使用可能な銀が300必要です。" : "You need 300 available silver at home.");
                return;
            }

            // The component launches synchronously but does not collect silver. Never charge a failed route.
            var model = theater.Model;
            string before = model.ToXml();
            string message;
            if (!theater.TryCallToArms(nation, target, ja, out message))
            {
                Result(false, message);
                return;
            }
            if (payment.Pay(ThingDefOf.Silver, DispatchCost))
            {
                Result(true, message);
                return;
            }

            // If the debit fails, undo the launch, including its garrison, war and chronicle changes.
            var prior = LiveWarTheaterModel.FromXml(before);
            model.Parties.RemoveRange(prior.Parties.Count, model.Parties.Count - prior.Parties.Count);
            model.NextPartyId = prior.NextPartyId;
            model.Garrisons.Clear();
            foreach (var entry in prior.Garrisons) model.Garrisons.Add(entry.Key, entry.Value);
            model.ExhaustionPairs.Clear();
            model.ExhaustionPairs.AddRange(prior.ExhaustionPairs);
            model.ChronicleLog.Clear();
            model.ChronicleLog.AddRange(prior.ChronicleLog);
            Result(false, ja ? "銀の支払いができず、出兵を取り消しました。" : "Payment failed. Dispatch cancelled.");
        }

        private static List<WarExhaustionRecord> ActiveWars(LiveWarTheaterModel model)
        {
            // Mediation also accepts hostile pairs that have not yet fought their first battle.
            var active = new List<WarExhaustionRecord>();
            for (int a = 0; a < Nations11.Keys.Length; a++)
            {
                for (int b = a + 1; b < Nations11.Keys.Length; b++)
                {
                    WarExhaustionRecord record = null;
                    foreach (var pair in model.ExhaustionPairs)
                        if (pair.NationA == a && pair.NationB == b) { record = pair; break; }
                    if ((record != null && record.ActiveWar) || Opposed(model, a, b))
                        active.Add(record ?? new WarExhaustionRecord { NationA = a, NationB = b });
                }
            }
            return active;
        }

        private void DrawDiplomacy(Rect body, Theater theater)
        {
            var model = theater.Model;
            Rect card = new Rect(body.x, body.y, body.width, 56f);
            Widgets.DrawBoxSolid(card, Panel);
            Label(new Rect(card.x + 12f, card.y, 306f, card.height),
                ja ? "対還元群 臨時大連合" : "Temporary anti-Swarm coalition", Gold);
            Label(new Rect(card.x + 320f, card.y, card.width - 544f, card.height), Coalition(model, ja), Mint);
            if (!model.IsCoalitionActive(Governance.Day) &&
                WindowUi.ButtonText(new Rect(card.xMax - 214f, card.y + 10f, 202f, 36f), ja ? "大連合を提唱" : "Propose coalition"))
                pending = delegate {
                    string message;
                    bool ok = theater.TryCallAntiSwarmCoalition(ja, out message);
                    Result(ok, message);
                    if (ok) chronicle = Vector2.zero;
                };

            var pairs = ActiveWars(model);
            float warHeight = Mathf.Floor((body.height - 128f) * .52f);
            Label(new Rect(body.x, card.yMax + 2f, body.width, 32f),
                (ja ? "交戦中の国家と戦争疲弊度　" : "Active wars and exhaustion   ") + pairs.Count, Gold);
            Rect middle = new Rect(body.x, card.yMax + 36f, body.width, warHeight);
            Rows(middle, ref wars, pairs.Count, 48f, ja ? "現在、国家間の戦争はありません。" : "No active wars between nations.",
                delegate(int i, Rect row) {
                    WarExhaustionRecord pair = pairs[i];
                    int a = pair.NationA, b = pair.NationB;
                    Label(new Rect(12f, row.y, 258f, row.height), NationName(a) + "  /  " + NationName(b), Color.white);
                    Bar(new Rect(274f, row.center.y - 4f, row.width - 512f, 8f), pair.Exhaustion / 100f, Amber);
                    Label(new Rect(row.xMax - 232f, row.y, 56f, row.height), pair.Exhaustion + "%", Amber, TextAnchor.MiddleRight);
                    if (WindowUi.ButtonText(new Rect(row.xMax - 162f, row.y + 6f, 154f, 32f),
                        ja ? "停戦仲介" : "Mediate ceasefire"))
                        pending = delegate {
                            string message;
                            bool ok = theater.TryMediateCeasefire(a, b, ja, out message);
                            Result(ok, message);
                            if (ok) chronicle = Vector2.zero;
                        };
                });

            Label(new Rect(body.x, middle.yMax + 2f, body.width, 32f),
                ja ? "戦線クロニクル（最新 15 件）" : "Frontline chronicle · Latest 15", Gold);
            var log = model.ChronicleLog;
            Rect bottom = new Rect(body.x, middle.yMax + 36f, body.width, body.yMax - middle.yMax - 36f);
            Text.WordWrap = true;
            Rows(bottom, ref chronicle, Math.Min(15, log.Count), 52f,
                ja ? "戦線の記録はまだありません。" : "No events recorded yet.", delegate(int i, Rect row) {
                    Label(new Rect(12f, row.y, row.width - 24f, row.height), log[i], i == 0 ? Mint : Color.white);
                });
        }

        private string RingName(int distance)
        {
            return (ja ? RingsJa : RingsEn)[distance] + " (r=" + distance + ")";
        }

        private void DrawHive(Rect body)
        {
            var cluster = RimWorld17SwarmHiveClusterComponent.Current;
            if (cluster == null)
            {
                Label(body, HiveSummary(ja), Muted, TextAnchor.MiddleCenter);
                return;
            }
            SwarmHiveClusterModel model = cluster.Model;
            if (!model.Generated)
            {
                Label(new Rect(body.x, body.center.y - 64f, body.width, 40f),
                    ja ? "還元群の大巣域はまだ発見されていません。" : "The Reduction Swarm hive has not been located yet.",
                    Gold, TextAnchor.MiddleCenter);
                if (WindowUi.ButtonText(new Rect(body.center.x - 160f, body.center.y, 320f, 40f),
                    ja ? "周辺の大巣域を偵察する" : "Scout for a nearby hive cluster"))
                    pending = delegate {
                        cluster.EnsureClusterGenerated(true);
                        if (!model.Generated) Result(false, ja ? "大巣域を発見できませんでした。" : "No suitable hive site was found.");
                        else feedback = null;
                    };
                return;
            }

            int[] counts = new int[4];
            var remaining = new List<HiveTileNode>();
            foreach (HiveTileNode node in model.Nodes)
            {
                if (node.Cleared) continue;
                counts[node.RingDistance]++;
                remaining.Add(node);
            }
            remaining.Sort(delegate(HiveTileNode a, HiveTileNode b) {
                int ring = b.RingDistance.CompareTo(a.RingDistance);
                return ring == 0 ? a.Tile.CompareTo(b.Tile) : ring;
            });

            float step = (body.width + 6f) / 4f;
            for (int ring = 3; ring >= 0; ring--)
            {
                Rect box = new Rect(body.x + (3 - ring) * step, body.y, step - 6f, 44f);
                Widgets.DrawBoxSolid(box, Panel);
                Label(new Rect(box.x + 10f, box.y, box.width - 56f, box.height), RingName(ring), Muted);
                Label(new Rect(box.xMax - 42f, box.y, 32f, box.height), counts[ring].ToString(),
                    counts[ring] > 0 ? Gold : Mint, TextAnchor.MiddleRight);
            }

            Rect shield = new Rect(body.x, body.y + 50f, body.width, 84f);
            Widgets.DrawBoxSolid(shield, Panel);
            Label(new Rect(shield.x + 12f, shield.y + 4f, shield.width - 258f, 28f),
                (ja ? "原初還元王の外殻連帯障壁　ダメージ軽減率 " : "Overmind shield · Damage reduction ") + Shield(model), Gold);
            Bar(new Rect(shield.x + 12f, shield.y + 36f, shield.width - 258f, 7f), model.BossDamageReductionRatio(), Amber);
            string interval = model.BossDefeated ? (ja ? "原初還元王を討滅しました。" : "The Overmind has fallen.") :
                String.Format(ja ? "増援間隔 {0} ティック" : "Reinforcements every {0} ticks", model.BossReinforcementIntervalTicks());
            Label(new Rect(shield.x + 12f, shield.y + 48f, shield.width - 258f, 28f), interval, Muted);
            MapButton(new Rect(shield.xMax - 230f, shield.y + 23f, 218f, 38f),
                ja ? "中心コアを地図で見る" : "Show core on map", model.CenterTile);

            Label(new Rect(body.x, shield.yMax + 2f, body.width, 32f),
                (ja ? "未掃討タイル　" : "Uncleared tiles   ") + remaining.Count, Gold);
            Rows(new Rect(body.x, shield.yMax + 36f, body.width, body.height - 170f), ref hives, remaining.Count, 48f,
                ja ? "大巣域はすべて掃討されました。" : "The entire hive cluster is clear.", delegate(int i, Rect row) {
                    HiveTileNode node = remaining[i];
                    Label(new Rect(12f, row.y, 262f, row.height), RingName(node.RingDistance) + "    #" + node.Tile,
                        node.RingDistance == 0 ? Amber : Color.white);
                    Label(new Rect(280f, row.y, row.width - 600f, row.height), (ja ? "守備戦力 " : "Garrison ") + node.GarrisonPower, Muted);
                    MapButton(new Rect(row.xMax - 308f, row.y + 6f, 142f, 32f), ja ? "地図で見る" : "Show on map", node.Tile);
                    Caravan caravan = Nearest(node.Tile, true);
                    if (caravan == null) return;
                    Rect action = new Rect(row.xMax - 158f, row.y + 6f, 150f, 32f);
                    TooltipHandler.TipRegion(action, caravan.Label);
                    if (WindowUi.ButtonText(action, ja ? "突入・掃討" : "Assault hive"))
                        pending = delegate {
                            string message;
                            bool ok = cluster.TryAssaultTile(node.Tile, caravan, ja, out message);
                            Result(ok, message, true);
                        };
                });
        }
    }
}
