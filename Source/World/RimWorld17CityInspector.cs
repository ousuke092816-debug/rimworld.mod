using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Icons = Inheritance.World.RimWorld17CityRankIconResolver;

namespace Inheritance.World
{
    public sealed partial class RimWorld17WorldTerritoryOverlay
    {
        // Optional hand-off to the country-specific Stage 11B screen.
        public static Action<string> OpenDiplomacy;
        public static Func<string, int> NationGoodwill;
        private static readonly FieldInfo ControlsRow = typeof(WorldGlobalControls).GetField(
            "rowVisibility", BindingFlags.Instance | BindingFlags.NonPublic);
        private readonly List<Rect> placed = new List<Rect>(7);
        private int etaTile = -1, etaOrigin = -1, etaTick, etaTicks;
        private int lastDraw = -1;

        private static bool Japanese
        {
            get
            {
                return LanguageDatabase.activeLanguage != null && LanguageDatabase.activeLanguage.folderName != null &&
                    LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase);
            }
        }

        public void DrawPlaySettings(WidgetRow row, bool ja)
        {
            bool show = pressure;
            row.ToggleableIcon(ref show, TexButton.ShowPollutionOverlay,
                ja ? "還元群圧力" : "Reduction Swarm pressure", SoundDefOf.Mouseover_ButtonToggle);
            Pressure = show;
        }

        // Above the city inspector, away from the bottom globe controls,
        // starting site navigation, and the top-right Learning Helper box.
        public static Rect TerritoryButtonRect(int width, bool landing)
        {
            bool helperVisible = Prefs.AdaptiveTrainingEnabled;
            float offset = helperVisible ? 376f : (landing ? 254f : 168f);
            return new Rect(Mathf.Max(12f, width - offset), 12f, 148f, 36f);
        }

        private void TerritoryButton(bool ja, bool landing)
        {
            Rect rect = TerritoryButtonRect(UI.screenWidth, landing);
            bool on = mode != WorldTerritoryOverlayMode.Off;
            Event ev = Event.current;
            if (ev.type == EventType.MouseDown && rect.Contains(ev.mousePosition) && (ev.button == 0 || ev.button == 1))
            {
                if (ev.button == 0) ToggleTerritoryColor();
                else NextTerritoryStyle();
                ev.Use();
                return;
            }
            if (ev.type == EventType.Repaint)
            {
                Widgets.ButtonText(rect, (ja ? "領土色：" : "Territory: ") + (on ? "ON" : "OFF"));
                Widgets.DrawBoxSolid(new Rect(rect.x + 4f, rect.y + 5f, 4f, rect.height - 10f),
                    on ? new Color(.46f,.89f,.73f) : Color.gray);
            }
            TooltipHandler.TipRegion(rect, (ja ? "左クリックで表示切替。オンのとき右クリックで変更。\n" :
                "Left click to toggle. Right click while on to change style.\n") + ModeLabel(lastStyle, ja));
        }

        private void Controls(bool ja)
        {
            // Read the native row's end point. Never advance or change the game's row.
            WidgetRow native = ControlsRow == null || world.UI.globalControls == null ? null :
                ControlsRow.GetValue(world.UI.globalControls) as WidgetRow;
            float x = UI.screenWidth - 146f, y = UI.screenHeight - 66f;
            if (native != null && native.FinalY > UI.screenHeight / 2f && native.FinalY <= UI.screenHeight - 20f)
            {
                x = Mathf.Min(x, native.FinalX);
                y = native.FinalY;
            }
            DrawPlaySettings(new WidgetRow(Mathf.Max(60f, x), y, UIDirection.LeftThenUp, 80f, 4f), ja);
        }

        private void CountryNames(bool ja)
        {
            if (mode == WorldTerritoryOverlayMode.Off || Event.current.type != EventType.Repaint) return;
            placed.Clear();
            placed.Add(TerritoryButtonRect(UI.screenWidth, Verse.Current.ProgramState == ProgramState.Entry));
            TextAnchor old = Text.Anchor;
            try
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                for (int n = 0; n < 7; n++)
                {
                    if (Labels[n] < 0) continue;
                    Vector3 pos = world.grid.Surface.GetTileCenter(Labels[n]) + world.grid.Surface.Origin;
                    if (WorldRendererUtility.HiddenBehindTerrainNow(pos)) continue;
                    Vector2 p = GenWorldUI.WorldToUIPosition(pos);
                    string name = ja ? Icons.Japanese[n] : Icons.Nations[n];
                    float w = Text.CalcSize(name).x + 24f;
                    Rect r = new Rect(p.x - w / 2f, p.y - 35f, w, 24f);
                    if (r.x < 0 || r.y < 0 || r.xMax > UI.screenWidth || r.yMax > UI.screenHeight - 50f) continue;
                    bool overlaps = false;
                    foreach (Rect prior in placed) if (prior.Overlaps(r)) overlaps = true;
                    if (overlaps) continue;
                    placed.Add(r);
                    Widgets.DrawBoxSolid(r, new Color(0.035f,0.05f,0.075f,0.84f));
                    Widgets.DrawBoxSolid(new Rect(r.x,r.yMax-3f,w,3f), Palette[n]);
                    Color saved = GUI.color;
                    try
                    {
                        GUI.color = Color.black;
                        Widgets.Label(new Rect(r.x+1f,r.y+2f,w,24f), name);
                        GUI.color = Color.white;
                        Widgets.Label(r, name);
                    }
                    finally { GUI.color = saved; }
                }
            }
            finally { Text.Anchor = old; }
        }

        private void CityIcons(bool ja)
        {
            foreach (TerritorySite s in cities.Values)
            {
                Settlement city;
                settlements.TryGetValue(s.Tile, out city);
                if (city is RimWorld17RankedSettlement || (city != null && city.Destroyed)) continue;
                Vector3 pos = world.grid.Surface.GetTileCenter(s.Tile) + world.grid.Surface.Origin;
                if (WorldRendererUtility.HiddenBehindTerrainNow(pos)) continue;
                Rect rect;
                if (city != null)
                {
                    float amount = ExpandableWorldObjectsUtility.TransitionPct(city);
                    if (amount <= 0.01f || Event.current.type != EventType.Repaint) continue;
                    rect = ExpandableWorldObjectsUtility.ExpandedIconScreenRect(city, 1f);
                    float size = Mathf.Max(rect.width, s.Rank == CityRank.Capital ? 36f : 30f) * amount;
                    rect = new Rect(rect.center.x - size/2f, rect.center.y - size/2f, size, size);
                    Widgets.DrawBoxSolid(rect.ContractedBy(2f), new Color(0.045f,0.06f,0.09f,amount));
                }
                else
                {
                    Vector2 p = GenWorldUI.WorldToUIPosition(pos);
                    rect = new Rect(p.x - 13f, p.y - 13f, 26f, 26f);
                    TooltipHandler.TipRegion(rect, Icons.Label(s.Rank, s.Tier, ja));
                    if (Widgets.ButtonInvisible(rect))
                    {
                        Find.WorldSelector.ClearSelection();
                        Find.WorldSelector.SelectedTile = new PlanetTile(s.Tile, 0);
                    }
                }
                if (Event.current.type == EventType.Repaint)
                    GUI.DrawTexture(rect, Icons.ExpandingIcon(s.Rank, s.Tier));
            }
        }

        // Native startup pages can be obscured by the learning readout even
        // before play starts. Move a centered page only while setting up a game.
        private static void LayoutStartingPages()
        {
            WindowStack stack = Find.WindowStack;
            if (stack == null) return;
            for (int i = 0; i < stack.Count; ++i)
            {
                Window page = stack[i];
                if (!(page is Page_ConfigureStartingPawns || page is Dialog_CreateXenotype ||
                    page is Page_ChooseIdeoPreset || page is Page_ConfigureIdeo || page is Page_ConfigureFluidIdeo))
                    continue;
                Rect bounds = page.windowRect;
                if (Mathf.Abs(bounds.center.x - UI.screenWidth / 2f) > 2f) continue;
                Rect placedPage = Inheritance.Core.WindowUi.ClearLearningHelper(bounds);
                // These pages have fixed-size content. Never shrink or clip it.
                if (placedPage.size == bounds.size) page.windowRect = placedPage;
            }
        }

        public override void WorldComponentOnGUI()
        {
            bool landing = Verse.Current.ProgramState == ProgramState.Entry;
            if ((landing || Find.GameInitData != null) && Event.current.type == EventType.Layout)
                LayoutStartingPages();
            if (painter == null || world.UI == null || !(landing ? WorldRendererUtility.WorldRendered : WorldRendererUtility.WorldSelected) ||
                PlanetLayer.Selected != world.grid.Surface || Find.UIRoot.screenshotMode.FiltersCurrentEvent) return;
            if (Event.current.type == EventType.Repaint)
            {
                // 1.7.5041 calls WorldOnGUI once in UIRoot and again after native icons in
                // UIRoot_Play. Paint over the vanilla player marker only on the latter pass.
                if (Find.UIRoot is UIRoot_Play && lastDraw != Time.frameCount)
                {
                    lastDraw = Time.frameCount;
                    return;
                }
            }
            bool ja = Japanese;
            TerritoryButton(ja, landing);
            if (Event.current.type == EventType.Used) return;
            CountryNames(ja);
            if (Find.WorldRoutePlanner.Active || Find.WorldTargeter.IsTargeting) return;
            CityIcons(ja);
            if (!landing) Controls(ja);
            if (Verse.Current.ProgramState == ProgramState.Playing && Find.WorldSelector.NumSelectedObjects <= 1)
            {
                WorldObject obj = Find.WorldSelector.SingleSelectedObject;
                PlanetTile tile = obj == null ? Find.WorldSelector.SelectedTile : obj.Tile;
                TerritorySite site;
                if (tile.Valid && tile == new PlanetTile(tile.tileId, 0) && cities.TryGetValue(tile.tileId, out site)
                    && (obj == null || obj is Settlement)) Inspector(site, ja);
            }
        }

        private int Arrival(Map home, int tile)
        {
            if (home == null || home.Tile == new PlanetTile(tile,0) || home.Tile.Layer != world.grid.Surface) return -1;
            int now = Find.TickManager.TicksGame;
            if (etaTile == tile && etaOrigin == home.Tile.tileId && now >= etaTick && now - etaTick < 2500) return etaTicks;
            etaTile = tile;
            etaOrigin = home.Tile.tileId;
            etaTick = now;
            etaTicks = -1;
            PlanetTile target = new PlanetTile(tile, 0);
            using (WorldPath path = home.Tile.Layer.Pather.FindPath(home.Tile, target, null))
            {
                if (path.Found)
                    etaTicks = CaravanArrivalTimeEstimator.EstimatedTicksToArrive(home.Tile, target, path, 0,
                        CaravanTicksPerMoveUtility.DefaultTicksPerMove, Find.TickManager.TicksAbs);
            }
            return etaTicks;
        }

        private static void Send(Map home, int tile)
        {
            var dialog = new Dialog_FormCaravan(home);
            Find.WindowStack.Add(dialog);
            // PostOpen starts the planner and inserts the origin exactly once.
            if (Find.WorldRoutePlanner.Active)
                Find.WorldRoutePlanner.TryAddWaypoint(new PlanetTile(tile, 0), true);
        }

        private static string Events(int n, string id, bool occupied, bool ja)
        {
            var events = new List<string>();
            var siege = RimWorld17CityDefenseAndLiberationController.Current;
            if (siege != null && siege.IsCityUnderSiege(id)) events.Add(ja ? "包囲中" : "Siege");
            if (occupied) events.Add(ja ? "占領下" : "Occupied");
            var festival = RimWorld17FestivalCalendarAndPlannerController.Current;
            if (festival != null && festival.History != null)
            foreach (PlannedFestivalRecord f in festival.History)
            {
                if (f != null && f.Culture == n && f.Tick / 60000 == Find.TickManager.TicksGame / 60000)
                { events.Add(ja ? "本日祭事" : "Festival today"); break; }
            }
            var board = RimWorld17CulturalQuestBoardController.Current;
            var q = board == null ? null : board.FindState("INH_Quest_" + Icons.Nations[n]);
            if (q != null && !q.completed) events.Add(ja ? "依頼あり" : "Quest");
            return events.Count == 0 ? (ja ? "平常" : "Quiet") : String.Join(" / ", events.ToArray());
        }

        private static void Line(Rect r, string value)
        {
            if (Text.CalcSize(value).x > r.width) TooltipHandler.TipRegion(r, value);
            Widgets.Label(r, value.Truncate(r.width));
        }

        private void Inspector(TerritorySite s, bool ja)
        {
            int nation = s.Owner;
            bool unaligned = s.Rank >= CityRank.Delegated && PlayerAt(s.Tile) < 0;
            string key = Icons.Nations[nation].ToLowerInvariant();
            string country = unaligned ? (ja ? "無所属" : "Unaffiliated") : ja ? Icons.Japanese[nation] : Icons.Nations[nation];
            string rank = Icons.Label(s.Rank, s.Tier, ja);
            string name = country, specialty = "—", status = "—", goodwill = "—";
            Settlement city;
            if (settlements.TryGetValue(s.Tile, out city)) name = city.LabelCap;
            int n, tier;
            if (Icons.TryLocal(city, out n, out tier))
            {
                name = LocalNames.Localize(city.Name, ja);
                var profile = RimWorld17CityDistrictLoreTable.Get(Icons.Nations[n].ToLowerInvariant() + "-" + tier);
                ThingDef goods = DefDatabase<ThingDef>.GetNamedSilentFail(profile.SpecialtyDefName);
                if (goods != null) specialty = goods.LabelCap;
                status = city.Faction.HostileTo(Faction.OfPlayer) ? (ja ? "敵対中" : "Hostile") :
                    (ja ? "交易拠点" : "Trading post");
            }
            else if (city != null && Icons.TryCity(city.def.defName, out n, out tier))
            {
                string id = Icons.Nations[n].ToLowerInvariant() + "-" + tier;
                var profile = RimWorld17CityDistrictLoreTable.Get(id);
                name = ja ? profile.NameJa : profile.NameEn;
                ThingDef goods = DefDatabase<ThingDef>.GetNamedSilentFail(profile.SpecialtyDefName);
                if (goods != null) specialty = goods.LabelCap;
                status = Events(n, id, s.Occupied, ja);
            }
            var treaties = RimWorld17SixNationTreatyController.Current;
            if (nation < 6 && !unaligned && (NationGoodwill != null || treaties != null))
                goodwill = (NationGoodwill == null ? treaties.GetGoodwill(key) : NationGoodwill(key)).ToString("+0;-0;0");
            Map home = Find.AnyPlayerHomeMap;
            foreach (Map map in Find.Maps)
                if (map.IsPlayerHome && map.Tile.Layer == world.grid.Surface && map.Tile.tileId != s.Tile) { home = map; break; }
            int ticks = Arrival(home, s.Tile);
            string days = ticks < 0 ? (ja ? "経路なし" : "No route") :
                (ja ? "約" : "~") + Math.Max(0.1f,ticks / 60000f).ToString("0.0") + (ja ? "日" : " d");
            Rect panel = new Rect(UI.screenWidth - 328f, 64f, 312f, 192f);
            Widgets.DrawWindowBackground(panel);
            float x = panel.x + 10f, y = panel.y + 7f;
            GUI.DrawTexture(new Rect(x, y, 40f, 40f), Icons.ExpandingIcon(s.Rank, s.Tier));
            Line(new Rect(x+48f,y,242f,23f), name);
            Line(new Rect(x+48f,y+22f,242f,23f), country + "   " + rank);
            Line(new Rect(x,y+47f,292f,23f), (ja ? "関係値 " : "Goodwill ") + goodwill +
                (ja ? "　キャラバン " : "   Caravan ") + days);
            if (home != null) TooltipHandler.TipRegion(new Rect(x,y+47f,292f,23f),
                (ja ? "標準速度での目安　出発地 " : "Default speed from ") + home.Parent.LabelCap);
            Line(new Rect(x,y+70f,292f,23f), (ja ? "名物　" : "Specialty   ") + specialty);
            Line(new Rect(x,y+93f,292f,23f), (ja ? "近況　" : "News   ") + status);
            Rect send = new Rect(x,y+126f,149f,42f);
            Rect talk = new Rect(x+155f,y+126f,137f,42f);
            bool enabled = GUI.enabled;
            try
            {
                GUI.enabled = enabled && ticks >= 0;
                if (Widgets.ButtonText(send, ja ? "キャラバンを送る" : "Send caravan")) Send(home, s.Tile);
                GUI.enabled = enabled && !unaligned && nation < 6;
                if (Widgets.ButtonText(talk, ja ? "外交を開く" : "Diplomacy"))
                {
                    if (OpenDiplomacy != null) OpenDiplomacy(key);
                    else Find.WindowStack.Add(new RimWorld17SixNationTreatyWindow());
                }
            }
            finally { GUI.enabled = enabled; }
            if (Mouse.IsOver(panel) && Event.current.type == EventType.MouseDown) Event.current.Use();
        }
    }
}