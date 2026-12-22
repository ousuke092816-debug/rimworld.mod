using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class ActiveCitySiegeAlert : IExposable
    {
        public string cityId = "";
        public string cultureKey = "starmound";
        public string cityDisplayName = "";
        public int startedDay;
        public int severity = 1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref cityId, "cityId", "");
            Scribe_Values.Look(ref cultureKey, "cultureKey", "starmound");
            Scribe_Values.Look(ref cityDisplayName, "cityDisplayName", "");
            Scribe_Values.Look(ref startedDay, "startedDay", 0);
            Scribe_Values.Look(ref severity, "severity", 1);
        }
    }

    // Live RimWorld 1.7 City Siege Defense, Relief Airlift & Liberation controller (Design Doc Sec. 6 & Sec. 11).
    // Integrates directly with the 3D World Territory Safety overlay (turns besieged cities red WarZone until liberated).
    public sealed class RimWorld17CityDefenseAndLiberationController : WorldComponent
    {
        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] PascalNames = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

        private List<ActiveCitySiegeAlert> activeSieges = new List<ActiveCitySiegeAlert>();
        private int siegeCursor;
        private int lastScheduledSiegeDay = -1;
        public int CitiesLiberatedCount { get; private set; }
        public int RefugeesShelteredCount { get; private set; }

        public RimWorld17CityDefenseAndLiberationController(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17CityDefenseAndLiberationController Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17CityDefenseAndLiberationController>(); }
        }

        public List<ActiveCitySiegeAlert> ActiveSieges { get { return activeSieges; } }

        public bool IsCityUnderSiege(string cityId)
        {
            if (activeSieges == null || String.IsNullOrEmpty(cityId)) return false;
            for (int i = 0; i < activeSieges.Count; i++)
            {
                if (activeSieges[i] != null && String.Equals(activeSieges[i].cityId, cityId, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref activeSieges, "inhActiveCitySieges", LookMode.Deep);
            if (activeSieges == null) activeSieges = new List<ActiveCitySiegeAlert>();
            Scribe_Values.Look(ref siegeCursor, "inhSiegeCursor", 0);
            Scribe_Values.Look(ref lastScheduledSiegeDay, "INH_LastScheduledSiegeDay", -1);
            int lib = CitiesLiberatedCount;
            int refug = RefugeesShelteredCount;
            Scribe_Values.Look(ref lib, "inhCitiesLiberatedCount", 0);
            Scribe_Values.Look(ref refug, "inhRefugeesShelteredCount", 0);
            CitiesLiberatedCount = lib;
            RefugeesShelteredCount = refug;
        }

        public void OnCampaignDayAdvanced(int currentDay)
        {
            if (!CanScheduleSiege(currentDay)) return;
            IssueSiege(currentDay, false);
        }

        private bool CanScheduleSiege(int day)
        {
            if (day <= 0 || day % 12 != 0 || day <= lastScheduledSiegeDay || activeSieges.Count >= 2)
                return false;
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null || host.Campaign.CurrentDay != day)
                return false;
            foreach (ActiveCitySiegeAlert alert in activeSieges)
                if (alert != null && alert.startedDay == day) return false;
            return true;
        }

        public string TriggerNextCitySiegeAlert()
        {
            if (!Prefs.DevMode) return string.Empty;
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            int day = host != null && host.Campaign != null ? host.Campaign.CurrentDay : 0;
            return IssueSiege(day, true);
        }

        private string IssueSiege(int day, bool preview)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (activeSieges.Count >= 2)
                return ja ? "包囲警報を追加できません。" : "No siege slot available.";
            int cursor = (int)(Math.Abs((long)siegeCursor) % (CultureKeys.Length * 3));
            int cIdx = cursor % CultureKeys.Length;
            int tier = 1 + cursor / CultureKeys.Length;

            string culture = CultureKeys[cIdx];
            string cityId = culture + "-" + tier.ToString(CultureInfo.InvariantCulture);
            if (IsCityUnderSiege(cityId))
            {
                cityId = culture + "-" + (tier == 3 ? "2" : (tier + 1).ToString(CultureInfo.InvariantCulture));
                if (IsCityUnderSiege(cityId))
                    return ja ? "対象都市はすでに包囲警報中です。" : "Target city already has an active siege alert.";
            }

            string displayName = ResolveCityDisplayName(cityId, culture, ja);
            if (activeSieges.Count >= 2 || (preview ? !Prefs.DevMode : !CanScheduleSiege(day)))
                return string.Empty;

            ActiveCitySiegeAlert alert = new ActiveCitySiegeAlert();
            alert.cityId = cityId;
            alert.cultureKey = culture;
            alert.cityDisplayName = displayName;
            alert.startedDay = day;
            alert.severity = tier;
            activeSieges.Add(alert);
            Milestones.Play(Milestone.Siege);
            siegeCursor = (cursor + 1) % (CultureKeys.Length * 3);
            if (!preview) lastScheduledSiegeDay = day;

            RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
            if (liveCtrl != null)
            {
                try { liveCtrl.RefreshTerritoryOverlay(); } catch { }
            }

            if (Find.LetterStack != null)
            {
                int tileId;
                LookTargets target = (liveCtrl != null && liveCtrl.TryGetCityTile(cityId, out tileId))
                    ? new LookTargets(new GlobalTargetInfo(new PlanetTile(tileId, 0)))
                    : LookTargets.Invalid;
                string title = ja ? ("都市包囲警報：" + displayName) : ("City Siege Alert: " + displayName);
                string body = ja
                    ? ("還元群の先遣隊が「" + displayName + "」周辺を包囲しています。世界タブの『都市防衛・救援作戦』から緊急物資空輸または避難難民の保護を実行できます（3D 安全度マップが警戒赤表示に更新されました）。")
                    : ("Reduction Swarm vanguard forces are besieging " + displayName + ". Open 'City Defense & Relief' in the World tab to airlift defense supplies or shelter refugees.");
                Find.LetterStack.ReceiveLetter(new TaggedString(title), new TaggedString(body), LetterDefOf.ThreatSmall, target);
            }

            Log.Message("[Inheritance-World] City siege alert issued: " + cityId + " (" + displayName + ")");
            return ja
                ? ("都市「" + displayName + "」に包囲警報が発令されました（3D 安全度マップ更新済）。")
                : ("Issued siege alert for " + displayName + " (3D safety overlay updated).");
        }

        public string LiberateCityBySteelAirlift(string cityId)
        {
            return ExecuteLiberation(cityId, "Steel", 30, 15, 350, "Plasteel", 20);
        }

        public string LiberateCityBySilverAid(string cityId)
        {
            return ExecuteLiberation(cityId, "Silver", 150, 12, 200, "ComponentIndustrial", 3);
        }

        public string ShelterRefugeesFromSiege(string cityId)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            ActiveCitySiegeAlert alert = FindAlert(cityId);
            if (alert == null) return ja ? "該当する包囲警報が見つかりません。" : "Siege alert not found.";

            string pending11 = RimWorld17ExchangeWorld11.Prepare("shelter/" + alert.startedDay + "/" + cityId, 6); if (pending11 != null) return pending11;
            if (!TryRelief(alert, "Shelter", 60, 8, "MedicineIndustrial", 4, "Pemmican", 40))
                return ja ? "救援を開始できません。記録を確認してください。" : "Relief unavailable. Check order.";
            RefreshOverlay();

            Log.Message("[Inheritance-World] Sheltered refugees & relieved siege at " + cityId);
            return ja
                ? ("「" + alert.cityDisplayName + "」の避難民を保護しました。物資は発送記録で管理します。")
                : ("Sheltered refugees from " + alert.cityDisplayName + ". Supplies recorded separately.");
        }

        private string ExecuteLiberation(string cityId, string costDef, int costCount, int goodwillGain, int rewardSilver, string bonusDef, int bonusCount)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            ActiveCitySiegeAlert alert = FindAlert(cityId);
            if (alert == null) return ja ? "該当する包囲警報が見つかりません。" : "Siege alert not found.";

            HomePayment payment = HomePayment.Current;
            Map homeMap = payment.Home;
            ThingDef item = DefDatabase<ThingDef>.GetNamedSilentFail(costDef);
            if (homeMap == null) return ja ? "空輸元のホーム拠点マップが見つかりません。" : "No player home map available.";

            int have = payment.Count(item);
            if (have < costCount)
            {
                return ja
                    ? ("空輸資材が不足しています：" + costDef + "（現在 " + have + " / 必要 " + costCount + "）。")
                    : ("Insufficient airlift resource: " + costDef + " (" + have + "/" + costCount + ").");
            }

            string pending11 = RimWorld17ExchangeWorld11.Prepare("rescue/" + alert.startedDay + "/" + cityId + "/" + costDef, 6); if (pending11 != null) return pending11;
            if (!TryRelief(alert, costDef, costCount, goodwillGain, "Silver", rewardSilver, bonusDef, bonusCount))
                return ja ? "救援を開始できません。記録を確認してください。" : "Relief unavailable. Check order.";
            RefreshOverlay();

            Log.Message("[Inheritance-World] Liberated besieged city " + cityId + " using " + costDef + " x" + costCount);
            return ja
                ? ("都市「" + alert.cityDisplayName + "」を解放しました。報酬の発送を登録しました。")
                : ("Liberated " + alert.cityDisplayName + ". Rewards registered.");
        }

        private ActiveCitySiegeAlert FindAlert(string cityId)
        {
            for (int i = 0; i < activeSieges.Count; i++)
            {
                if (activeSieges[i] != null && String.Equals(activeSieges[i].cityId, cityId, StringComparison.Ordinal))
                    return activeSieges[i];
            }
            return null;
        }

        private static string ResolveCityDisplayName(string cityId, string culture, bool ja)
        {
            RimWorld17LiveCampaignController live = RimWorld17LiveCampaignController.Current;
            int tileId;
            if (live != null && live.TryGetCityTile(cityId, out tileId) && Find.WorldObjects != null)
            {
                PlanetTile pt = new PlanetTile(tileId, 0);
                foreach (WorldObject wo in Find.WorldObjects.AllWorldObjects)
                {
                    Settlement s = wo as Settlement;
                    if (s != null && s.Tile == pt && !String.IsNullOrEmpty(s.Name)) return s.Name;
                }
            }
            return CanonicalCultureNames.Get(culture, ja) + " (" + cityId + ")";
        }

        private static void ApplyFactionGoodwill(string cultureKey, int gain)
        {
            int idx = Array.IndexOf(CultureKeys, cultureKey);
            if (idx >= 0 && Find.FactionManager != null && Faction.OfPlayer != null)
            {
                FactionDef fd = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + PascalNames[idx]);
                Faction f = fd == null ? null : Find.FactionManager.FirstFactionOfDef(fd);
                if (f != null && !f.IsPlayer) { try { f.TryAffectGoodwillWith(Faction.OfPlayer, gain, false, false, null, null); } catch { } }
            }
        }

        private static void RefreshOverlay()
        {
            RimWorld17LiveCampaignController ctrl = RimWorld17LiveCampaignController.Current;
            if (ctrl != null) { try { ctrl.RefreshTerritoryOverlay(); } catch { } }
        }

        private static int CountHomeItem(Map map, string defName)
        {
            ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (td == null) return 0;
            int total = 0;
            foreach (Thing t in map.listerThings.ThingsOfDef(td))
                if (t != null && !t.Destroyed && t.Spawned && !t.IsForbidden(Faction.OfPlayer)) total += t.stackCount;
            return total;
        }

        private bool TryRelief(ActiveCitySiegeAlert alert, string tactic, int cost, int gain, string reward, int amount, string bonus, int count)
        {
            var live = RimWorld17LiveCampaignController.Current;
            var dispatcher = world.GetComponent<RimWorld17SwarmLiberationRewardDispatcher>();
            var adaptation = RimWorld17SwarmAdaptationGameBridge.Current;
            Map home = Find.AnyPlayerHomeMap;
            int tile;
            if (home == null || !home.IsPlayerHome || dispatcher == null || dispatcher.Pending || adaptation == null ||
                live == null || !live.TryGetCityTile(alert.cityId, out tile) || tile < 0 ||
                !alert.cityId.StartsWith(alert.cultureKey + "-", StringComparison.Ordinal) ||
                CitiesLiberatedCount < 0 || CitiesLiberatedCount == Int32.MaxValue) return false;
            string id = "relief-" + (CitiesLiberatedCount + 1).ToString(CultureInfo.InvariantCulture) + "-" + alert.cityId;
            var cities = new List<SiegePlanCity>();
            foreach (string culture in CultureKeys)
                for (int tier = 1; tier <= 4; tier++)
                {
                    string key = culture + "-" + tier.ToString(CultureInfo.InvariantCulture);
                    var siege = key == alert.cityId ? null : FindAlert(key);
                    cities.Add(new SiegePlanCity(key, 0, SiegePlanSafety.Neutral, siege != null,
                        siege == null ? -1 : siege.startedDay, siege == null ? 0 : siege.severity));
                }
            var plan = new CitySiegeLiberationPlanModel(cities, 0, 0, 0, 0);
            var front = new ReductionSwarmFrontlineModel();
            front.AddNode(tile, alert.severity, 0, 0);
            front.PreparePurification(id, tile, PurificationForce.Player, tactic, alert.severity);
            var result = front.Execute(id);
            var packs = RimWorld17LiveCampaignController.ActivePacks();
            if (!dispatcher.TryStart(plan, alert.cityId, front, id, packs, home, tactic, cost, reward, amount, gain, bonus, count))
                return false;
            activeSieges.Remove(alert);
            CitiesLiberatedCount++;
            Milestones.Play(Milestone.Liberation);
            if (tactic == "Shelter") RefugeesShelteredCount++;
            try { adaptation.RecordOperation(result); }
            catch (Exception ex) { Log.Warning(id + " " + ex.Message); }
            if (!RimWorld17ExchangeWorld11.Independent) ApplyFactionGoodwill(alert.cultureKey, gain);
            dispatcher.Dispatch();
            return true;
        }
    }

    public sealed class RimWorld17CityDefenseWindow : Window
    {
        private Vector2 scroll;
        private string feedback;
        public override Vector2 InitialSize { get { return WindowUi.Size(860f, 560f); } }

        public RimWorld17CityDefenseWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = false;
        }

        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        public override void DoWindowContents(Rect inRect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                WindowUi.Draw(inRect, ref viewportScroll, 793f, 385f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17CityDefenseAndLiberationController ctrl = RimWorld17CityDefenseAndLiberationController.Current;

            float y = 0f;
            Text.Font = GameFont.Medium;
            WindowUi.Label(new Rect(0, y, inRect.width, 32f), ja ? "都市防衛・救援・解放作戦" : "City Siege Defense & Liberation Operations");
            Text.Font = GameFont.Small;
            y += 36f;

            if (ctrl == null) return;

            WindowUi.Label(new Rect(0, y, Prefs.DevMode ? inRect.width - 240f : inRect.width, 26f),
                (ja ? "現在包囲中：" : "Active Sieges: ") + ctrl.ActiveSieges.Count +
                (ja ? " ｜ 累計解放都市：" : " | Liberated: ") + ctrl.CitiesLiberatedCount +
                (ja ? " ｜ 保護難民回：" : " | Refugees Sheltered: ") + ctrl.RefugeesShelteredCount);
            if (Prefs.DevMode && WindowUi.ButtonText(new Rect(inRect.width - 230f, y - 2f, 226f, 28f), ja ? "包囲警報を発生（試遊）" : "Trigger Siege Alert"))
            {
                feedback = ctrl.TriggerNextCitySiegeAlert();
                Messages.Message(feedback, MessageTypeDefOf.NeutralEvent, false);
            }
            y += 32f;

            if (!String.IsNullOrEmpty(feedback))
            {
                WindowUi.Label(new Rect(0, y, inRect.width, 26f), feedback);
                y += 28f;
            }

            if (ctrl.ActiveSieges.Count == 0)
            {
                WindowUi.Label(new Rect(0, y + 8f, inRect.width, 30f),
                    ja ? "現在、包囲されている友好都市はありません。六国家の街道は平穏です。" : "No cities are currently under siege. Regional routes are peaceful.");
                return;
            }

            Rect area = new Rect(0, y, inRect.width, Math.Max(0f, inRect.height - y));
            float viewW = Math.Max(1f, area.width - 20f);
            float viewH = Math.Max(area.height, ctrl.ActiveSieges.Count * 96f + 16f);
            WindowUi.BeginScrollView(area, ref scroll, new Rect(0, 0, viewW, viewH));
            try
            {
                float cy = 0f;
                foreach (ActiveCitySiegeAlert s in ctrl.ActiveSieges.ToList())
                {
                    if (s == null) continue;
                    string nation = CanonicalCultureNames.Get(s.cultureKey, ja);
                    WindowUi.Label(new Rect(0, cy, viewW, 24f),
                        (ja ? "[包囲中] " : "[BESIEGED] ") + s.cityDisplayName + " (" + nation + " / " + s.cityId + ")");
                    cy += 26f;

                    var rewards = Find.World.GetComponent<RimWorld17SwarmLiberationRewardDispatcher>();
                    if (rewards == null || rewards.Pending || !ctrl.ActiveSieges.Contains(s))
                    {
                        WindowUi.Label(new Rect(0, cy, viewW, 30f), ja ? "救援の記録を確認してください。" : "Check pending relief.");
                        cy += 58f;
                        continue;
                    }
                    float bx = 0f;
                    if (WindowUi.ButtonText(new Rect(bx, cy, 245f, 30f), ja ? "防衛資材空輸（スチール30・友好+15）" : "Airlift Defense (30 Steel, +15)"))
                    {
                        feedback = ctrl.LiberateCityBySteelAirlift(s.cityId);
                        Messages.Message(feedback, MessageTypeDefOf.NeutralEvent, false);
                    }
                    bx += 252f;
                    if (WindowUi.ButtonText(new Rect(bx, cy, 235f, 30f), ja ? "救援資金拠出（シルバー150・友好+12）" : "Send Relief Funds (150 Silver, +12)"))
                    {
                        feedback = ctrl.LiberateCityBySilverAid(s.cityId);
                        Messages.Message(feedback, MessageTypeDefOf.NeutralEvent, false);
                    }
                    bx += 242f;
                    if (WindowUi.ButtonText(new Rect(bx, cy, 220f, 30f), ja ? "難民保護（ペミカン60）" : "Shelter Refugees (60 pemmican, +8)"))
                    {
                        feedback = ctrl.ShelterRefugeesFromSiege(s.cityId);
                        Messages.Message(feedback, MessageTypeDefOf.NeutralEvent, false);
                    }
                    cy += 58f;
                }
            }
            finally { Widgets.EndScrollView(); }
        }
    }
}
