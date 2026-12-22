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
    // Live playable RimWorld 1.7 campaign controller that connects
    // RimWorld17InheritanceRuntimeHost, 24 planet city WorldObjects, daily AI/event
    // progression, and interactive dashboard commands without breaking legacy Schema-9 saves.
    public sealed partial class RimWorld17LiveCampaignController : WorldComponent
    {
        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] PascalNames = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] LiraSignatureEventDefs =
        {
            "INH_Lira_ArchiveSurvey",
            "INH_Lira_SeedSupply",
            "INH_Lira_ForgeContract",
            "INH_Lira_WhitecrownTreaty",
            "INH_Lira_TideringFloodRelief",
            "INH_Lira_SkymarkSignal"
        };

        private Dictionary<string, int> cityTileCache = new Dictionary<string, int>(StringComparer.Ordinal);
        private bool autoActivationChecked;
        private bool planetCitiesSynced;
        private bool cityLayoutEstablished;
        private long actionSequence;
        private InheritanceCampaignFacade restoredCampaign;
        private bool inheritanceOnlyWorldMode = true;
        private int liraEventCursor;
        private readonly int[] lastLiraDays = { -1, -1, -1, -1, -1, -1 };
        private int pendingLiraDay = -1;
        private int lastContentDay = -1;
        public static List<string> ActivePacks()
        {
            var packs = new List<string>();
            if (ModsConfig.RoyaltyActive) packs.Add("Royalty");
            if (ModsConfig.IdeologyActive) packs.Add("Ideology");
            if (ModsConfig.BiotechActive) packs.Add("Biotech");
            if (ModsConfig.OdysseyActive) packs.Add("Odyssey");
            return packs;
        }

        private static readonly string[] CultureIncidents = {
            "StarmoundNightVigil437a", "IrontreeGroveBlessing", "ForgeMasterworkTrial",
            "WhitecrownCouncilEnvoy", "TideringTradeConvoy", "SkymarkObservatorySignal"
        };
        private int cultureMask;
        private int lastCulture = -1;
        public int CultureIncidentMask { get { return cultureMask; } }

        internal bool TryCultureIncident(int index, int day, Map home)
        {
            if (!NoticeAvailable(day) || lastCulture == index || home == null || !home.IsPlayerHome) return false;
            var incident = DefDatabase<IncidentDef>.GetNamedSilentFail("INH_Incident_" + CultureIncidents[index]);
            if (incident == null || incident.Worker == null) return false;
            var parms = StorytellerUtility.DefaultParmsNow(incident.category, home);
            parms.points = Math.Max(300f, parms.points);
            if (!incident.Worker.CanFireNow(parms) || !incident.Worker.TryExecute(parms)) return false;
            lastCulture = index;
            cultureMask |= 1 << index;
            IncidentsTriggered++;
            Log.Message("[Inheritance] " + incident.defName + " day=" + day);
            return true;
        }

        internal bool NoticeAvailable(int day) { return day >= 0 && lastContentDay < day && pendingLiraDay != day; }
        internal void RecordNotice(int day) { lastContentDay = day; }

        public long LastHeartbeatTick { get; private set; }
        public int DailyAdvancesExecuted { get; private set; }
        public int IncidentsTriggered { get; private set; }
        public int SyncedPlanetCityCount { get { return lastSyncTick < 0 ? CountExistingPlanetCities() : syncedCityCount; } }
        private int syncedCityCount;
        public bool InheritanceOnlyWorldMode { get { return inheritanceOnlyWorldMode; } }

        public RimWorld17LiveCampaignController(RimWorld.Planet.World world) : base(world) { }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref inheritanceOnlyWorldMode, "inhOnlyWorldMode", true);
            ExposeTributeRefund();
            ExposeSeedLayout();
            Scribe_Values.Look(ref lastBridgeDay, "INH_Live_BridgeDay", -1);
            Scribe_Values.Look(ref lastConflictDay, "INH_Live_ConflictDayV1", -1);
            Scribe_Values.Look(ref storyFaultDay, "INH_Live_StoryFaultDayV1", -1);
            Scribe_Values.Look(ref questFaultDay, "INH_Live_QuestFaultDayV1", -1);
            Scribe_Values.Look(ref lastCulture, "INH_Live_LastCulture", -1);
            Scribe_Values.Look(ref cultureMask, "INH_Live_CultureMask", 0);
            Scribe_Values.Look(ref lastContentDay, "INH_Reviewed_LastNoticeDay", -1);
            Scribe_Values.Look(ref liraEventCursor, "inhLiraEventCursor", 0);
            Scribe_Values.Look(ref actionSequence, "INH_Live_ActionSequence", 0L, true);
            if (Scribe.mode == LoadSaveMode.LoadingVars) restoredCampaign = null;
            Scribe_Values.Look(ref pendingLiraDay, "INH_Lira_PendingDay", -1);
            for (int i = 0; i < LiraSignatureEventDefs.Length; i++)
                Scribe_Values.Look(ref lastLiraDays[i], "INH_LastDay_" + LiraSignatureEventDefs[i], -1);
            Scribe_Values.Look(ref cityLayoutEstablished, "inhCityLayoutEstablished", false);
        }

        public string ToggleInheritanceOnlyWorldMode()
        {
            if (!Prefs.DevMode) return "開発者モード専用です。";
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            inheritanceOnlyWorldMode = !inheritanceOnlyWorldMode;
            Log.Message("[Inheritance-World] InheritanceOnlyWorldMode toggled to " + inheritanceOnlyWorldMode);
            if (inheritanceOnlyWorldMode)
            {
                return ja
                    ? "継承圏オンリー世界モードを ON にしました（6国家＋還元群中心・旧敵抑制）。"
                    : "Inheritance-Only World Mode enabled (Six Nations + Reduction Swarm focus).";
            }
            return ja
                ? "継承圏オンリー世界モードを OFF にしました（バニラ勢力・通常イベント併用）。"
                : "Inheritance-Only World Mode disabled (vanilla factions & events enabled).";
        }

        internal bool CanDispatchLira(string defName)
        {
            int index = Array.IndexOf(LiraSignatureEventDefs, defName);
            RimWorld17InheritanceRuntimeHost host = CurrentRuntimeHost;
            if (index < 0 || host == null || !host.IsEnabled || host.IsFaulted || host.Campaign == null
                || Find.TickManager == null || Find.TickManager.TicksGame < 0) return false;
            int day = host.Campaign.CurrentDay;
            if (!NoticeAvailable(day)) return false;
            // A thrown drop call may already have dispatched items. Hold one full cycle.
            if (pendingLiraDay != -1 && (pendingLiraDay < 0 || (long)day - pendingLiraDay < 8)) return false;
            for (int i = 0; i < lastLiraDays.Length; i++)
            {
                int last = lastLiraDays[i];
                if (last != -1 && (last < 0 || (long)day - last < (i == index ? 8 : 3))) return false;
            }
            var pacing = RimWorld17LiraPacingRuntimeBridge.Current;
            var state = pacing == null ? null : pacing.State;
            return state != null && state.CooldownRemaining == 0;
        }

        internal bool TryReserveLira(string defName)
        {
            if (!CanDispatchLira(defName)) return false;
            pendingLiraDay = CurrentRuntimeHost.Campaign.CurrentDay;
            return true;
        }

        internal void CommitLira(string defName)
        {
            lastLiraDays[Array.IndexOf(LiraSignatureEventDefs, defName)] = pendingLiraDay;
            RecordNotice(pendingLiraDay);
            pendingLiraDay = -1;
        }
        public string TriggerNextLiraSignatureEvent()
        {
            if (!Prefs.DevMode) return string.Empty;
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            Map targetMap = Find.AnyPlayerHomeMap;
            if (targetMap == null)
                return ja ? "プレイヤーのホーム拠点マップが存在しません。" : "No player home map available.";

            int index = (int)(Math.Abs((long)liraEventCursor) % LiraSignatureEventDefs.Length);
            string defName = LiraSignatureEventDefs[index];

            IncidentDef inc = DefDatabase<IncidentDef>.GetNamedSilentFail(defName);
            if (inc == null || inc.defName != defName || !(inc.Worker is RimWorld17LiraEventWorker))
                return ja ? ("リラの固有イベント定義が見つかりません：" + defName) : ("Lira signature event def not found: " + defName);

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(inc.category, targetMap);
            parms.forced = true;
            bool ok = CanDispatchLira(defName) && inc.Worker.TryExecute(parms);
            if (ok)
            {
                liraEventCursor = (index + 1) % LiraSignatureEventDefs.Length;
                IncidentsTriggered++;
            }
            return ok
                ? (ja ? ("ストーリーテラー《リラ》の固有イベント「" + inc.label + "」を発生させました。") : ("Triggered Storyteller Lira event: " + inc.label))
                : (ja ? ("リラの固有イベントを実行できませんでした：" + defName) : ("Could not execute Lira event: " + defName));
        }

        public static RimWorld17LiveCampaignController Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17LiveCampaignController>(); }
        }

        public static RimWorld17InheritanceRuntimeHost CurrentRuntimeHost
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17InheritanceRuntimeHost>(); }
        }

        public override void WorldComponentTick()
        {
            if (Scribe.mode != LoadSaveMode.Inactive || Find.TickManager == null) return;
            bool reviewDue = Find.TickManager.TicksGame % 2500 == 0;
            if (autoActivationChecked && planetCitiesSynced && !reviewDue) return;
            RimWorld17InheritanceRuntimeHost host = world.GetComponent<RimWorld17InheritanceRuntimeHost>();
            if (host == null) return;

            if (!autoActivationChecked)
            {
                if (seededLayout && !host.IsEnabled)
                {
                    CoreWorldComponent core = world.GetComponent<CoreWorldComponent>();
                    if (core == null || !core.IsReady) return;
                }
                autoActivationChecked = true;
                TryAutoActivate(host);
            }

            if (!host.IsEnabled || host.Campaign == null || host.Scheduler == null) return;
            int tick = Find.TickManager.TicksGame;
            if (!planetCitiesSynced && (lastSyncTick < 0 || (tick != lastSyncTick && tick > 0 && tick % 15000 == 0)))
            {
                TryDayStep("city sync", host.Campaign.CurrentDay, delegate { SyncPlanetCities(); });
            }
            if (reviewDue && host.Scheduler.GetFault(RuntimeTickSubsystem.WorldDaily) == null)
                UpdateReviewedContent(host.Campaign);
        }

        private int lastSyncTick = -1;
        private int storyFaultDay = -1;
        private int questFaultDay = -1;

        private static bool TryDayStep(string name, int day, Action action)
        {
            try { action(); return true; }
            catch (Exception ex)
            {
                Log.Error("[Inheritance] " + name + " day=" + day + " " + ex);
                return false;
            }
        }

        private void UpdateReviewedContent(InheritanceCampaignFacade campaign)
        {
            int day = campaign.CurrentDay;
            if (day > storyFaultDay && !TryDayStep("story", day, delegate
            {
                var theater = world.GetComponent<RimWorld17LiraStoryTheaterController>();
                if (theater != null) theater.UnlockScenario(campaign, this);
            })) storyFaultDay = day;
            if (planetCitiesSynced && (day > lastBridgeDay || (day == lastBridgeDay && Find.TickManager != null && Find.TickManager.TicksGame < 60000)))
                TryDayStep("bridges", day, delegate { RefreshWorldBridges(campaign); });
            if (day > questFaultDay && NoticeAvailable(day) && !TryDayStep("quest", day, delegate
            {
                var board = world.GetComponent<RimWorld17CulturalQuestBoardController>();
                if (board != null) board.TryScheduleCase(day, this);
            })) questFaultDay = day;
        }

        private void TryAutoActivate(RimWorld17InheritanceRuntimeHost host)
        {
            if (host.IsEnabled || host.IsFaulted) return;
            // Never alter isolated legacy smoke test saves unless explicitly running live gameplay probe.
            if (GenCommandLine.CommandLineArgPassed("inh-prototype-save") ||
                GenCommandLine.CommandLineArgPassed("inh-prototype-load") ||
                GenCommandLine.CommandLineArgPassed("inh-soak-probe") ||
                GenCommandLine.CommandLineArgPassed("inh-soak-reload") ||
                GenCommandLine.CommandLineArgPassed("inh-deep-probe") ||
                GenCommandLine.CommandLineArgPassed("inh-ultra-probe"))
                return;

            CoreWorldComponent core = world.GetComponent<CoreWorldComponent>();
            bool sixNations = core != null && core.IsReady && core.Header != null && core.Header.WorldMode == "six-nations";
            if (!sixNations && !GenCommandLine.CommandLineArgPassed("inh-gameplay-probe")) return;

            ActivateCampaign(RimWorld17OpeningLetterDirector.DetectScenarioRoute());
        }

        public bool ActivateCampaign(string startRouteId)
        {
            RimWorld17InheritanceRuntimeHost host = world.GetComponent<RimWorld17InheritanceRuntimeHost>();
            if (host == null || host.IsFaulted) return false;
            if (host.IsEnabled)
            {
                SyncPlanetCities();
                return true;
            }

            string route = NormalizeCultureRoute(String.IsNullOrEmpty(startRouteId)
                ? RimWorld17OpeningLetterDirector.DetectScenarioRoute() : startRouteId);
            CoreWorldComponent core = world.GetComponent<CoreWorldComponent>();
            string scope = SanitizeToken(core != null && core.Header != null ? core.Header.SaveScopeId : null, "live_world_" + world.info.persistentRandomValue.ToString(CultureInfo.InvariantCulture));
            string seed = SanitizeToken(world.info.seedString, "seed_175036");
            int nowTick = Find.TickManager == null ? 0 : Math.Max(0, Find.TickManager.TicksGame);

            try
            {
                RuntimeTickSchedulerEngine scheduler = new RuntimeTickSchedulerEngine(nowTick, 5, 60000, 2500, 60000, 2500, 250);
                InheritanceCampaignFacade campaign = new InheritanceCampaignFacade(scope, seed, route);
                int seedInt = Math.Abs(world.info.persistentRandomValue);
                if (seedInt == 0) seedInt = 175036;
                CulturalEventDirectorEngine director = new CulturalEventDirectorEngine(new CulturalEventDirectorConfig(seedInt, EventDirectorPacingMode.Standard, 1, 5, 4, 2));

                BindLiveHandlers(scheduler, campaign, director);
                host.Initialize(scheduler, campaign, director);
                TryDayStep("city sync", campaign.CurrentDay, delegate { SyncPlanetCities(); });

                Log.Message("[Inheritance-World] Live 1.7 campaign activated; route=" + route + "; planetCities=" + SyncedPlanetCityCount);
                return true;
            }
            catch (Exception ex)
            {
                Log.Error("[Inheritance-World] Live campaign activation failed: " + ex);
                return false;
            }
        }

        public static void BindLiveHandlers(RuntimeTickSchedulerEngine scheduler, InheritanceCampaignFacade campaign, CulturalEventDirectorEngine director)
        {
            if (scheduler == null) return;

            // WorldDaily (60000 ticks = 1 day): Six-Nation AI & Diplomacy daily turn
            scheduler.SetHandler(RuntimeTickSubsystem.WorldDaily, delegate(long tick)
            {
                if (campaign == null) throw new InvalidOperationException("Missing daily campaign.");
                int before = campaign.CurrentDay;
                try
                {
                    campaign.AdvanceCampaignDays(1);
                    if ((long)campaign.CurrentDay != (long)before + 1)
                        throw new InvalidOperationException("Campaign clock did not advance by one day.");
                }
                catch (Exception ex)
                {
                    Log.Error("[Inheritance] WorldDaily day=" + before + " tick=" + tick + " " + ex);
                    throw new WorldDayFailure(before, ex);
                }
                NotifyCompletedDay(campaign, tick);
            });

            // AiUpdate (2500 ticks): Strategic telemetry & heartbeat
            scheduler.SetHandler(RuntimeTickSubsystem.AiUpdate, delegate(long tick)
            {
                RimWorld17LiveCampaignController ctrl = Current;
                if (ctrl != null) ctrl.LastHeartbeatTick = tick;
            });

            // CulturalEvent (60000 ticks = 1 day): Cultural Event Director -> Real RimWorld Incidents
            scheduler.SetHandler(RuntimeTickSubsystem.CulturalEvent, delegate(long tick)
            {
                if (campaign == null || director == null) return;
                RimWorld17LiveCampaignController ctrl = Current;
                if (ctrl != null) ctrl.EvaluateAndFireCulturalEvents(campaign, director);
            });

            // SwarmPressure (2500 ticks): Reduction Swarm threat monitoring heartbeat
            scheduler.SetHandler(RuntimeTickSubsystem.SwarmPressure, delegate(long tick)
            {
                RimWorld17LiveCampaignController ctrl = Current;
                if (ctrl != null) ctrl.LastHeartbeatTick = tick;
            });

            // DelegatedLife (250 ticks): Planet city / colony live tick heartbeat
            scheduler.SetHandler(RuntimeTickSubsystem.DelegatedLife, delegate(long tick)
            {
                RimWorld17LiveCampaignController ctrl = Current;
                if (ctrl != null) ctrl.LastHeartbeatTick = tick;
            });
        }

        private static void NotifyCompletedDay(InheritanceCampaignFacade campaign, long tick)
        {
            int day = campaign.CurrentDay;
            TryDayStep("reviewed content", day, delegate
            {
                var ctrl = Current;
                if (ctrl == null) return;
                ctrl.DailyAdvancesExecuted++;
                ctrl.LastHeartbeatTick = tick;
                ctrl.UpdateReviewedContent(campaign);
            });
            TryDayStep("diplomacy", day, delegate
            {
                var diplomacy = RimWorld17DiplomacyWorldEventController.Current;
                if (diplomacy != null) diplomacy.OnCampaignDayAdvanced(day);
            });
            TryDayStep("chronicle", day, delegate
            {
                var chronicle = RimWorld17ChronicleDirector.Current;
                if (chronicle != null) chronicle.EvaluateDailyMilestones(campaign);
            });
            TryDayStep("siege", day, delegate
            {
                var siege = RimWorld17CityDefenseAndLiberationController.Current;
                if (siege != null) siege.OnCampaignDayAdvanced(day);
            });
        }

        // Explicit recovery only. The caller has checked the failed turn against its journal.
        internal void ReconcileDailyFailure(int before)
        {
            var host = CurrentRuntimeHost;
            if (Scribe.mode != LoadSaveMode.Inactive || Current != this || host == null || !host.IsEnabled ||
                host.Campaign == null || host.Scheduler == null) throw new InvalidOperationException("Campaign unavailable.");
            host.Campaign.VerifyCampaignConsistency();
            int actual = host.Campaign.CurrentDay;
            host.Scheduler.ReconcileWorldDay(before, actual);
            if (actual != before) NotifyCompletedDay(host.Campaign, host.Scheduler.GetCursor(RuntimeTickSubsystem.WorldDaily));
        }
        public string AdvanceOneDayNow()
        {
            if (!Prefs.DevMode) return string.Empty;
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17InheritanceRuntimeHost host = CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null || host.Director == null)
                return ja ? "キャンペーンが未開始です。" : "Campaign is not active.";
            if (host.Scheduler == null || host.Scheduler.GetFault(RuntimeTickSubsystem.WorldDaily) != null)
                return ja ? "日次処理の照合が必要です。" : "Reconcile the failed day first.";

            try
            {
                host.Campaign.AdvanceCampaignDays(1);
                DailyAdvancesExecuted++;
                RimWorld17DiplomacyWorldEventController diplomacy = RimWorld17DiplomacyWorldEventController.Current;
                if (diplomacy != null) diplomacy.OnCampaignDayAdvanced(host.Campaign.CurrentDay);
                int fired = EvaluateAndFireCulturalEvents(host.Campaign, host.Director);
                return ja
                    ? "1日進行しました（経過日数：" + host.Campaign.CurrentDay + "／イベント発生：" + fired + "件）。"
                    : "Advanced 1 day (Campaign day: " + host.Campaign.CurrentDay + ", events fired: " + fired + ").";
            }
            catch (Exception ex)
            {
                return (ja ? "進行失敗：" : "Advance failed: ") + ex.Message;
            }
        }

        public int EvaluateAndFireCulturalEvents(InheritanceCampaignFacade campaign, CulturalEventDirectorEngine director)
        {
            if (campaign == null || director == null || Find.LetterStack == null) return 0;
            Map targetMap = Find.AnyPlayerHomeMap;
            if (targetMap == null || !targetMap.IsPlayerHome) return 0;
            try
            {
                int day = campaign.CurrentDay;
                bool available = NoticeAvailable(day);
                UpdateReviewedContent(campaign);
                if (!NoticeAvailable(day)) return available ? 1 : 0;
                int avgRel = 0;
                var rels = campaign.World.ReadAllRelations();
                if (rels.Count > 0) avgRel = Math.Max(-100, Math.Min(100, (int)(rels.Sum(r => (long)r.Goodwill) / rels.Count)));
                int threat = Math.Max(0, Math.Min(100, campaign.World.Threat == null ? 0 : campaign.World.Threat.ThreatPoints));
                int occupied = campaign.World.BaselineCities.Count(c => campaign.World.GetCityGovernanceStatus(c.CityId, campaign.CurrentTick) == CityGovernanceStatus.Occupied);
                DlcEnvironmentSnapshot dlc = RimWorld17CrossModBridgeHub.GetCurrentDlcSnapshot();
                int dlcMask =
                    (dlc.ActiveSupportedDlcs.Contains(SupportedDlcKind.Royalty) ? 1 : 0) |
                    (dlc.ActiveSupportedDlcs.Contains(SupportedDlcKind.Ideology) ? 2 : 0) |
                    (dlc.ActiveSupportedDlcs.Contains(SupportedDlcKind.Biotech) ? 4 : 0) |
                    (dlc.ActiveSupportedDlcs.Contains(SupportedDlcKind.Odyssey) ? 8 : 0);
                int directMaps = Find.Maps == null ? 0 : Find.Maps.Count(m => m != null && m.IsPlayerHome);

                CulturalEventTriggerContext ctx = new CulturalEventTriggerContext(day, CultureKeys, avgRel, threat, occupied, dlcMask, directMaps, 0);
                var scheduled = director.EvaluateDay(ctx);
                int firedCount = 0;

                foreach (ScheduledCulturalEvent ev in scheduled)
                {
                    if (ev == null) continue;
                    string defName = "INH_Event_" + ev.Category.ToString();
                    IncidentDef incDef = DefDatabase<IncidentDef>.GetNamedSilentFail(defName);
                    if (incDef != null && targetMap != null)
                    {
                        IncidentParms parms = StorytellerUtility.DefaultParmsNow(incDef.category, targetMap);
                        parms.points = Math.Max(150f, parms.points);
                        if (ev.Category == CulturalEventCategory.SwarmRaidPressure)
                        {
                            var command = world.GetComponent<RimWorld17SwarmCampaignCommandController>();
                            float points = StorytellerUtility.DefaultThreatPointsNow(targetMap);
                            if (command != null && command.GetCurrentStage() == 4) points = Math.Max(6001f, points);
                            parms.points = Math.Max(parms.points, points);
                        }
                        if (incDef.Worker != null && incDef.Worker.TryExecute(parms))
                        {
                            firedCount++;
                            IncidentsTriggered++;
                            RecordNotice(day);
                            break;
                        }
                    }
                }
                return firedCount;
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("[Inheritance] Cultural event director evaluation failed: " + ex.Message, 183721103);
                return 0;
            }
        }

        public int SyncPlanetCities()
        {
            lastSyncTick = Find.TickManager == null ? -1 : Find.TickManager.TicksGame;
            planetCitiesSynced = false;
            indexedSettlements = -1;
            cityTileCache.Clear();
            syncedCityCount = 0;
            if (Find.WorldObjects == null || world == null || world.grid == null) return 0;

            // Index already-placed INH_City_* WorldObjects to remain 100% idempotent across reloads.
            var existingByDef = new Dictionary<string, Settlement>(StringComparer.Ordinal);
            foreach (WorldObject wo in Find.WorldObjects.AllWorldObjects)
            {
                Settlement s = wo as Settlement;
                if (s != null && s.def != null && s.def.defName != null && s.def.defName.StartsWith("INH_City_", StringComparison.Ordinal))
                {
                    if (!existingByDef.ContainsKey(s.def.defName))
                        existingByDef.Add(s.def.defName, s);
                }
            }

            bool populate = !seededLayout && !cityLayoutEstablished && existingByDef.Count == 0;
            // Build biome-preferred 6 territories + clustered 24 city tile plan (Design Doc Sec. 3)
            var preferredTiles = new Dictionary<string, int>(StringComparer.Ordinal);
            var preferredNames = new Dictionary<string, string>(StringComparer.Ordinal);
            WorldStateComponent legacyWorld = WorldMod.CurrentWorld;
            if (legacyWorld != null && legacyWorld.IsReady)
            {
                foreach (CitySnapshot c in legacyWorld.Cities)
                {
                    string cid = c.CultureKey + "-" + c.Level.ToString(CultureInfo.InvariantCulture);
                    if (!preferredTiles.ContainsKey(cid))
                    {
                        preferredTiles[cid] = c.Tile;
                        preferredNames[cid] = c.Name;
                    }
                }
            }

            // A populated world still needs its faction checks, tile cache and overlay.
            // Only missing settlements need a placement plan. Build it before any mutations.
            Dictionary<string, int> biomeClusterTiles = null;
            for (int n = 0; !seededLayout && n < CultureKeys.Length && biomeClusterTiles == null; n++)
            {
                for (int tier = 1; tier <= 4; tier++)
                {
                    if (existingByDef.ContainsKey("INH_City_" + PascalNames[n] + "_Tier" + tier.ToString(CultureInfo.InvariantCulture))) continue;
                    biomeClusterTiles = ComputeSixTerritoriesAndCityPlan(preferredTiles);
                    break;
                }
            }

            // Populate canonical city names (Design Doc Sec. 3: 第一碑庭 / 万根の庭 / 千炉環 / 白冠の座 / 分水の都 / 灯群台 etc.)
            bool jaLang = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            string[,] canonicalNamesJa = {
                { "碑守村", "石庫町", "修碑市", "第一碑庭" },
                { "苗根村", "樹液町", "種環市", "万根の庭" },
                { "鉱炉村", "鍛路町", "工廠市", "千炉環" },
                { "角旗村", "街道町", "城塞市", "白冠の座" },
                { "水取村", "配水町", "浄水市", "分水の都" },
                { "遠見村", "中継町", "観測市", "灯群台" }
            };

            List<int> fallbackTiles = null;
            int fallbackCursor = 0;

            for (int n = 0; n < CultureKeys.Length; n++)
            {
                string culture = CultureKeys[n];
                string pascal = PascalNames[n];
                FactionDef fDef = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + pascal);
                Faction faction = EnsureFactionExists(fDef);

                for (int tier = 1; tier <= 4; tier++)
                {
                    string cityId = culture + "-" + tier.ToString(CultureInfo.InvariantCulture);
                    string woDefName = "INH_City_" + pascal + "_Tier" + tier.ToString(CultureInfo.InvariantCulture);

                    Settlement existing;
                    if (existingByDef.TryGetValue(woDefName, out existing))
                    {
                        if (existing.Faction == null)
                        {
                            if (faction != null) existing.SetFaction(faction);
                            else continue; // A missing provider must not delete or reassign an existing city.
                        }
                        continue;
                    }

                    if (!populate || faction == null) continue;
                    WorldObjectDef woDef = DefDatabase<WorldObjectDef>.GetNamedSilentFail(woDefName);
                    if (woDef == null || woDef.worldObjectClass == null || !typeof(Settlement).IsAssignableFrom(woDef.worldObjectClass)) continue;

                    int tileId = -1;
                    int planned;
                    if (biomeClusterTiles.TryGetValue(cityId, out planned) && IsFreeBuildableTile(planned))
                    {
                        tileId = planned;
                    }
                    else if (preferredTiles.TryGetValue(cityId, out planned) && IsFreeBuildableTile(planned))
                    {
                        tileId = planned;
                    }
                    else
                    {
                        if (fallbackTiles == null) fallbackTiles = CollectSpreadLandTiles(48);
                        while (fallbackCursor < fallbackTiles.Count)
                        {
                            int candidate = fallbackTiles[fallbackCursor++];
                            if (IsFreeBuildableTile(candidate)) { tileId = candidate; break; }
                        }
                    }

                    if (tileId < 0) continue;

                    Settlement settlement = WorldObjectMaker.MakeWorldObject(woDef) as Settlement;
                    if (settlement == null) continue;
                    settlement.Tile = new PlanetTile(tileId, 0);
                    settlement.SetFaction(faction);
                    string cityName;
                    if (preferredNames.TryGetValue(cityId, out cityName) && !String.IsNullOrEmpty(cityName))
                        settlement.Name = cityName;
                    else if (jaLang)
                        settlement.Name = canonicalNamesJa[n, tier - 1];
                    else
                        settlement.Name = CanonicalCultureNames.Get(culture, false) + " T" + tier.ToString(CultureInfo.InvariantCulture);

                    Find.WorldObjects.Add(settlement);
                    existingByDef[woDefName] = settlement;
                }
            }

            cityTileCache = ReadCityIndex();
            if (cityTileCache.Count != 0) cityLayoutEstablished = true;
            // Refresh 3D World Map Territory & Safety overlay from the actual synced cities
            RefreshTerritoryOverlay();

            if (Find.World != null && Find.World.renderer != null)
            {
                try { Find.World.renderer.SetAllLayersDirty(); } catch { }
            }

            var tiles = new HashSet<int>();
            foreach (int tile in cityTileCache.Values)
                if (world.grid.Surface != null && tile >= 0 && tile < world.grid.Surface.TilesCount) tiles.Add(tile);
            planetCitiesSynced = tiles.Count == 24 && cityTileCache.Count == 24;
            syncedCityCount = tiles.Count;
            return syncedCityCount;
        }

        private Dictionary<string, int> ComputeSixTerritoriesAndCityPlan(Dictionary<string, int> legacyPreferred)
        {
            var plan = new Dictionary<string, int>(StringComparer.Ordinal);
            if (world == null || world.grid == null || world.grid.Surface == null) return plan;
            var surface = world.grid.Surface;
            int totalTiles = surface.TilesCount;
            var buildable = new List<int>();
            for (int i = 0; i < totalTiles; i++)
            {
                if (IsBuildableLandTile(i)) buildable.Add(i);
            }
            if (buildable.Count < 24) return plan;

            // Sample up to 600 evenly distributed candidate land tiles for fast deterministic center selection
            int sampleStep = Math.Max(1, buildable.Count / 600);
            var samples = new List<int>();
            for (int i = 0; i < buildable.Count; i += sampleStep) samples.Add(buildable[i]);

            int seedBias = Math.Abs(world.info == null ? 175037 : world.info.persistentRandomValue);
            int[] capitalTiles = new int[CultureKeys.Length];
            Vector3[] capitalDirs = new Vector3[CultureKeys.Length];

            // Order cultures deterministically by world seed so directions are NOT fixed every playthrough
            int startOffset = seedBias % CultureKeys.Length;
            var chosenCenters = new List<Vector3>();
            for (int step = 0; step < CultureKeys.Length; step++)
            {
                int cIdx = (startOffset + step) % CultureKeys.Length;
                string capKey = CultureKeys[cIdx] + "-4";
                int legacyCap;
                if (legacyPreferred != null && legacyPreferred.TryGetValue(capKey, out legacyCap) && IsBuildableLandTile(legacyCap))
                {
                    capitalTiles[cIdx] = legacyCap;
                    capitalDirs[cIdx] = surface.GetTileCenter(legacyCap).normalized;
                    chosenCenters.Add(capitalDirs[cIdx]);
                    continue;
                }

                int bestTile = samples[0];
                float bestScore = -1e9f;
                for (int s = 0; s < samples.Count; s++)
                {
                    int tid = samples[s];
                    Vector3 dir = surface.GetTileCenter(tid).normalized;
                    float minDist = 2.0f;
                    for (int p = 0; p < chosenCenters.Count; p++)
                    {
                        float d = Vector3.Distance(dir, chosenCenters[p]);
                        if (d < minDist) minDist = d;
                    }
                    // Strong separation + biome preference (Design Doc Sec. 3) + subtle deterministic tie-breaker
                    float pref = ScoreTileForCulture(tid, cIdx);
                    float tie = (((tid * 2654435761u) ^ (uint)(seedBias + cIdx * 97)) % 1000u) * 0.0005f;
                    float total = pref + (chosenCenters.Count == 0 ? 0f : Math.Min(1.35f, minDist) * 16.0f) + tie;
                    if (total > bestScore)
                    {
                        bestScore = total;
                        bestTile = tid;
                    }
                }
                capitalTiles[cIdx] = bestTile;
                capitalDirs[cIdx] = surface.GetTileCenter(bestTile).normalized;
                chosenCenters.Add(capitalDirs[cIdx]);
            }

            // Cluster each nation's 4 cities inside its own territory with healthy spacing
            var used = new HashSet<int>();
            for (int cIdx = 0; cIdx < CultureKeys.Length; cIdx++)
            {
                string culture = CultureKeys[cIdx];
                int cap = capitalTiles[cIdx];
                if (!IsFreeBuildableTile(cap))
                {
                    cap = FindNearestFreeBuildable(capitalDirs[cIdx], buildable, used);
                }
                if (cap >= 0)
                {
                    plan[culture + "-4"] = cap;
                    used.Add(cap);
                }
                Vector3 capDir = cap >= 0 ? surface.GetTileCenter(cap).normalized : capitalDirs[cIdx];
                // Pick Tier 3, Tier 2, Tier 1 inside a ~0.10..0.38 angular radius ring around capital
                float[] targetRadii = { 0.30f, 0.21f, 0.13f }; // Tier 1, 2, 3
                for (int tier = 3; tier >= 1; tier--)
                {
                    float wantR = targetRadii[tier - 1];
                    int bestCity = -1;
                    float bestCityScore = -1e9f;
                    for (int i = 0; i < buildable.Count; i += Math.Max(1, buildable.Count / 1800))
                    {
                        int tid = buildable[i];
                        if (used.Contains(tid) || !IsFreeBuildableTile(tid)) continue;
                        Vector3 dir = surface.GetTileCenter(tid).normalized;
                        float dSelf = Vector3.Distance(dir, capDir);
                        if (dSelf < 0.06f || dSelf > 0.45f) continue;
                        // Must remain closer to own capital than any rival capital (respect borderlands!)
                        bool closerToOwn = true;
                        for (int o = 0; o < CultureKeys.Length; o++)
                        {
                            if (o == cIdx) continue;
                            if (Vector3.Distance(dir, capitalDirs[o]) < dSelf * 1.08f) { closerToOwn = false; break; }
                        }
                        if (!closerToOwn) continue;
                        float minUsed = 1.0f;
                        foreach (int u in used)
                        {
                            float du = Vector3.Distance(dir, surface.GetTileCenter(u).normalized);
                            if (du < minUsed) minUsed = du;
                        }
                        if (minUsed < 0.05f) continue;
                        float score = ScoreTileForCulture(tid, cIdx) - Math.Abs(dSelf - wantR) * 18.0f + Math.Min(0.15f, minUsed) * 10.0f;
                        if (score > bestCityScore)
                        {
                            bestCityScore = score;
                            bestCity = tid;
                        }
                    }
                    if (bestCity >= 0)
                    {
                        plan[culture + "-" + tier.ToString(CultureInfo.InvariantCulture)] = bestCity;
                        used.Add(bestCity);
                    }
                }
            }

            return plan;
        }

        private int FindNearestFreeBuildable(Vector3 targetDir, List<int> buildable, HashSet<int> used)
        {
            var surface = world.grid.Surface;
            int best = -1;
            float bestD = 1e9f;
            for (int i = 0; i < buildable.Count; i++)
            {
                int tid = buildable[i];
                if (used.Contains(tid) || !IsFreeBuildableTile(tid)) continue;
                float d = Vector3.Distance(surface.GetTileCenter(tid).normalized, targetDir);
                if (d < bestD) { bestD = d; best = tid; }
            }
            return best;
        }

        private float ScoreTileForCulture(int tileId, int cultureIndex)
        {
            if (world == null || world.grid == null || world.grid.Surface == null) return 0f;
            var surface = world.grid.Surface;
            SurfaceTile st = surface[tileId];
            if (st == null || st.PrimaryBiome == null) return -100f;
            string b = st.PrimaryBiome.defName ?? "";
            float score = 0f;
            bool isCoastal = false;
            var neighbors = new List<PlanetTile>(8);
            surface.GetTileNeighbors(new PlanetTile(tileId, 0), neighbors);
            for (int k = 0; k < neighbors.Count; k++)
            {
                Tile nt = surface[neighbors[k].tileId];
                if (nt != null && nt.WaterCovered) { isCoastal = true; break; }
            }
            bool hasRiver = st.Rivers != null && st.Rivers.Count > 0;

            switch (cultureIndex)
            {
                case 0: // Starmound: highlands, mountains, dry plateaus
                    if (st.hilliness == Hilliness.Mountainous) score += 6f;
                    else if (st.hilliness == Hilliness.LargeHills) score += 4f;
                    if (st.elevation > 900f) score += 3f;
                    if (b == "AridShrubland" || b == "Desert") score += 3f;
                    break;
                case 1: // Irontree: forests, rivers, wet lush lands
                    if (b == "TemperateForest" || b == "TropicalRainforest" || b == "TemperateSwamp" || b == "TropicalSwamp" || b == "BorealForest") score += 5f;
                    if (st.rainfall > 1200f) score += 3f;
                    if (hasRiver) score += 3f;
                    break;
                case 2: // Forge: resource-rich hills, arid wastes, coast
                    if (st.hilliness == Hilliness.LargeHills || st.hilliness == Hilliness.SmallHills) score += 5f;
                    if (b == "Desert" || b == "AridShrubland" || b == "ExtremeDesert") score += 3f;
                    if (isCoastal) score += 2f;
                    break;
                case 3: // Whitecrown: plains, cold lands, open steppes
                    if (b == "BorealForest" || b == "Tundra" || b == "ColdBog" || b == "TemperateForest") score += 5f;
                    if (st.temperature < 6f) score += 3f;
                    if (st.hilliness == Hilliness.Flat || st.hilliness == Hilliness.SmallHills) score += 2f;
                    break;
                case 4: // Tidering: estuaries, coasts, rivers, irrigated plains
                    if (isCoastal) score += 6f;
                    if (hasRiver) score += 4f;
                    if (st.temperature > 5f && st.temperature < 28f) score += 2f;
                    break;
                case 5: // Skymark: plateaus, dry hills, clear foothills
                    if (st.elevation > 1000f) score += 5f;
                    if (st.hilliness == Hilliness.SmallHills || st.hilliness == Hilliness.LargeHills) score += 3f;
                    if (st.rainfall < 1000f) score += 2f;
                    break;
            }
            return score;
        }

        public void RefreshTerritoryOverlay()
        {
            RimWorld17WorldTerritoryOverlay overlay = RimWorld17WorldTerritoryOverlay.Current;
            if (overlay == null || world == null || world.grid == null || world.grid.Surface == null) return;

            if (seededLayout && seedOwners == null) return;
            var surface = world.grid.Surface;
            int totalTiles = surface.TilesCount;
            int[] cultureMap = new int[totalTiles];
            int[] politicalMap = new int[totalTiles];
            byte[] safetyMap = new byte[totalTiles];
            for (int i = 0; i < totalTiles; i++) { cultureMap[i] = -1; politicalMap[i] = -1; safetyMap[i] = 0; }

            cityTileCache = ReadCityIndex();
            // Gather live capital centers & city positions
            var cityCoords = new List<Vector3>();
            var cityCulture = new List<int>();
            var cityController = new List<int>();
            var cityOccupied = new List<bool>();

            RimWorld17InheritanceRuntimeHost host = CurrentRuntimeHost;
            InheritanceCampaignFacade camp = host == null ? null : host.Campaign;

            int swarmThreat = camp == null || camp.World == null || camp.World.Threat == null ? 0 : camp.World.Threat.ThreatPoints;

            for (int n = 0; n < CultureKeys.Length; n++)
            {
                for (int tier = 1; tier <= 4; tier++)
                {
                    string cid = CultureKeys[n] + "-" + tier.ToString(CultureInfo.InvariantCulture);
                    int tid;
                    if (!cityTileCache.TryGetValue(cid, out tid) || tid < 0 || tid >= totalTiles) continue;
                    cityCoords.Add(surface.GetTileCenter(tid).normalized);
                    cityCulture.Add(n);
                    int ctrlIdx = n;
                    bool occ = false;
                    if (camp != null && camp.World != null)
                    {
                        occ = camp.World.GetCityGovernanceStatus(cid, camp.CurrentTick) == CityGovernanceStatus.Occupied;
                    }
                    if (occ)
                    {
                        int owner = Array.IndexOf(CultureKeys, camp.World.GetCityController(cid, camp.CurrentTick));
                        if (owner >= 0) ctrlIdx = owner;
                    }
                    cityController.Add(ctrlIdx);
                    cityOccupied.Add(occ);
                }
            }

            if (cityCoords.Count == 0)
            {
                if (seededLayout) PublishSeedOverlay();
                else overlay.SetTerritoryData(cultureMap, politicalMap, safetyMap);
                return;
            }

            // Compute influence radius around cities, leaving neutral borderlands & unclaimed frontier
            const float MaxInfluenceRadius = 0.24f;
            const float BorderGapMargin = 0.025f;

            for (int tid = 0; tid < totalTiles; tid++)
            {
                if (seededLayout)
                {
                    int nation = SeedNationAt(tid);
                    if (nation < 0) continue;
                    cultureMap[tid] = politicalMap[tid] = nation;
                }
                Tile t = surface[tid];
                if (t == null || t.WaterCovered) continue;
                Vector3 dir = surface.GetTileCenter(tid).normalized;

                float bestD = 1e9f;
                int bestCity = -1;
                float secondNationD = 1e9f;

                for (int i = 0; i < cityCoords.Count; i++)
                {
                    if (seededLayout && cityCulture[i] != cultureMap[tid]) continue;
                    float d = Vector3.Distance(dir, cityCoords[i]);
                    if (d < bestD)
                    {
                        if (bestCity >= 0 && cityCulture[bestCity] != cityCulture[i])
                            secondNationD = Math.Min(secondNationD, bestD);
                        bestD = d;
                        bestCity = i;
                    }
                    else if (bestCity >= 0 && cityCulture[bestCity] != cityCulture[i] && d < secondNationD)
                    {
                        secondNationD = d;
                    }
                }

                if (bestCity < 0 || (!seededLayout && bestD > MaxInfluenceRadius)) continue;

                // Neutral border strip between rival territories (Design Doc Sec. 3)
                bool isBorderStrip = !seededLayout && (secondNationD - bestD) < BorderGapMargin;
                if (!isBorderStrip)
                {
                    cultureMap[tid] = cityCulture[bestCity];
                    politicalMap[tid] = cityController[bestCity];
                }

                // Regional safety classification (Design Doc Sec. 3)
                if (cityOccupied[bestCity])
                {
                    safetyMap[tid] = (byte)RegionalSafetyLevel.WarZone;
                }
                else if (swarmThreat >= 60 && bestD > MaxInfluenceRadius * 0.78f)
                {
                    safetyMap[tid] = (byte)RegionalSafetyLevel.SwarmInfested;
                }
                else if (isBorderStrip || (secondNationD - bestD) < 0.06f)
                {
                    safetyMap[tid] = (byte)RegionalSafetyLevel.AlertZone;
                }
                else
                {
                    safetyMap[tid] = (byte)RegionalSafetyLevel.SafeHinterland;
                }
            }

            overlay.SetTerritoryData(cultureMap, politicalMap, safetyMap);
        }

        private bool IsBuildableLandTile(int tileId)
        {
            if (world == null || world.grid == null || world.grid.Surface == null) return false;
            var surface = world.grid.Surface;
            if (tileId < 0 || tileId >= surface.TilesCount) return false;
            Tile t = surface[tileId];
            return t != null && !t.WaterCovered && t.PrimaryBiome != null && !t.PrimaryBiome.impassable && t.PrimaryBiome.canBuildBase && t.hilliness != Hilliness.Impassable;
        }

        private static Faction EnsureFactionExists(FactionDef fDef)
        {
            if (fDef == null || Find.FactionManager == null) return null;
            Faction existing = Find.FactionManager.FirstFactionOfDef(fDef);
            if (existing != null) return existing;
            try
            {
                Faction created = FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(fDef));
                if (created != null)
                {
                    Find.FactionManager.Add(created);
                    foreach (Faction other in Find.FactionManager.AllFactionsListForReading)
                    {
                        if (other != null && other.def != null && other != created)
                        {
                            try { created.TryMakeInitialRelationsWith(other); } catch { }
                        }
                    }
                    return created;
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[Inheritance-World] Auto-create faction failed for " + fDef.defName + ": " + ex.Message);
            }
            return null;
        }

        private bool IsFreeBuildableTile(int tileId)
        {
            if (world == null || world.grid == null || world.grid.Surface == null) return false;
            var surface = world.grid.Surface;
            if (tileId < 0 || tileId >= surface.TilesCount) return false;
            Tile t = surface[tileId];
            if (t == null || t.WaterCovered || t.PrimaryBiome == null || t.PrimaryBiome.impassable || !t.PrimaryBiome.canBuildBase || t.hilliness == Hilliness.Impassable)
                return false;
            PlanetTile pt = new PlanetTile(tileId, 0);
            return !Find.WorldObjects.AnyWorldObjectAt(pt);
        }

        private List<int> CollectSpreadLandTiles(int desiredCount)
        {
            var buildable = new List<int>();
            var surface = world.grid.Surface;
            for (int i = 0; i < surface.TilesCount; i++)
            {
                if (IsFreeBuildableTile(i)) buildable.Add(i);
            }
            var picked = new List<int>();
            if (buildable.Count == 0) return picked;
            int step = Math.Max(1, buildable.Count / Math.Max(1, desiredCount));
            for (int i = 0; i < buildable.Count && picked.Count < desiredCount; i += step)
                picked.Add(buildable[i]);
            return picked;
        }

        private int indexedSettlements = -1;
        internal void InvalidateCityIndex() { indexedSettlements = -1; }

        private Dictionary<string, int> CityIndex()
        {
            if (Find.WorldObjects == null || indexedSettlements != Find.WorldObjects.Settlements.Count)
                cityTileCache = ReadCityIndex();
            return cityTileCache;
        }

        private Dictionary<string, int> ReadCityIndex()
        {
            var index = new Dictionary<string, int>(StringComparer.Ordinal);
            if (Find.WorldObjects == null || world == null || world.grid == null || world.grid.Surface == null) return index;
            indexedSettlements = Find.WorldObjects.Settlements.Count;
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int n = 0; n < CultureKeys.Length; n++)
                for (int tier = 1; tier <= 4; tier++)
                    names.Add("INH_City_" + PascalNames[n] + "_Tier" + tier, CultureKeys[n] + "-" + tier);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var invalid = new HashSet<string>(StringComparer.Ordinal);
            var occupied = new Dictionary<int, string>();
            foreach (WorldObject wo in Find.WorldObjects.AllWorldObjects)
            {
                Settlement city = wo as Settlement;
                string id, other;
                if (city == null || city.def == null || city.def.defName == null || !names.TryGetValue(city.def.defName, out id)) continue;
                if (!seen.Add(id)) invalid.Add(id);
                int tile = city.Tile.tileId;
                if (!city.Tile.Valid || tile < 0 || tile >= world.grid.Surface.TilesCount || city.Tile != new PlanetTile(tile, 0)) continue;
                if (occupied.TryGetValue(tile, out other)) { invalid.Add(other); invalid.Add(id); }
                occupied[tile] = id;
                if (city.Faction != null) index[id] = tile;
            }
            foreach (string id in invalid) index.Remove(id);
            return index;
        }

        private int CountExistingPlanetCities()
        {
            return CityIndex().Count;
        }

        public bool TryGetCityTile(string cityId, out int tileId)
        {
            if (!String.IsNullOrEmpty(cityId) && CityIndex().TryGetValue(cityId, out tileId)) return true;
            tileId = -1;
            return false;
        }

        public bool FocusCityOnWorldMap(string cityId)
        {
            int tileId;
            if (!TryGetCityTile(cityId, out tileId)) return false;
            try
            {
                CameraJumper.TryJump(new GlobalTargetInfo(new PlanetTile(tileId, 0)));
                return true;
            }
            catch { return false; }
        }

        private static readonly string[] LivePrefixes =
            { "ui-enter-", "ui-depart-", "ui-autoenter-", "ui-envoy-", "ui-dip-" };

        private static long Suffix(string cause)
        {
            if (String.IsNullOrEmpty(cause)) return 0L;
            foreach (string prefix in LivePrefixes)
            {
                if (!cause.StartsWith(prefix, StringComparison.Ordinal)) continue;
                int dash = cause.IndexOf('-', prefix.Length);
                if (dash <= prefix.Length || dash == cause.Length - 1) return 0L;
                int tick;
                long n;
                string time = cause.Substring(prefix.Length, dash - prefix.Length);
                string number = cause.Substring(dash + 1);
                if (Int32.TryParse(time, NumberStyles.None, CultureInfo.InvariantCulture, out tick) &&
                    time == tick.ToString(CultureInfo.InvariantCulture) &&
                    Int64.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out n) &&
                    n > 0L && number == n.ToString(CultureInfo.InvariantCulture)) return n;
                break;
            }
            return 0L;
        }

        private bool HasCapacity(int requested)
        {
            if (requested <= 0 || HomePayment.Busy || Scribe.mode != LoadSaveMode.Inactive ||
                Find.TickManager == null || Find.TickManager.TicksGame < 0 || actionSequence < 0L) return false;
            RimWorld17InheritanceRuntimeHost host = CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null ||
                host.Campaign.Visits == null || host.Campaign.World == null) return false;
            InheritanceCampaignFacade campaign = host.Campaign;
            if (restoredCampaign != campaign)
            {
                long high = actionSequence;
                foreach (VisitOperation op in campaign.Visits.Journal)
                {
                    if (op == null) return false;
                    high = Math.Max(high, Suffix(op.Cause));
                }
                foreach (WorldGrowthOperation op in campaign.World.Journal)
                {
                    if (op == null) return false;
                    high = Math.Max(high, Suffix(op.Cause));
                }
                actionSequence = high;
                restoredCampaign = campaign;
            }
            return actionSequence <= Int64.MaxValue - requested;
        }

        internal static bool CanIssue(int requested)
        {
            RimWorld17LiveCampaignController instance = Current;
            return instance != null && instance.HasCapacity(requested);
        }

        private string NextCause(string prefix)
        {
            if (!HasCapacity(1)) throw new InvalidOperationException("Action ID unavailable.");
            actionSequence = checked(actionSequence + 1L);
            int tick = Find.TickManager.TicksGame;
            return prefix + "-" + tick.ToString(CultureInfo.InvariantCulture) + "-" + actionSequence.ToString(CultureInfo.InvariantCulture);
        }

        internal static string GetPlayerNationId(InheritanceCampaignFacade campaign)
        {
            if (RimWorld17TerritoryGovernanceAndIndependenceController.Active) return TerritoryGovernanceState.PlayerKey;
            if (campaign != null && campaign.StartRoute != null && !String.IsNullOrEmpty(campaign.StartRoute.Id))
            {
                string id = campaign.StartRoute.Id.ToLowerInvariant();
                if (Array.IndexOf(CultureKeys, id) >= 0) return id;
            }
            return "starmound";
        }

        public string ImproveNationRelation(string targetNationId, int goodwillGain)
        {
            if (!Prefs.DevMode) return "贈り物や協定を選んでください。";
            return ApplyPaidRelation11(targetNationId, goodwillGain);
        }

        internal string ApplyPaidRelation11(string targetNationId, int goodwillGain)
        {
            if (RimWorld17ExchangeWorld11.Independent)
                return RimWorld17ExchangeWorld11.PaidNative(targetNationId, RimWorld17CampaignPresetAndBalanceController.GoodwillGain(goodwillGain));
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17InheritanceRuntimeHost host = CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null)
                return ja ? "キャンペーンが未開始です。" : "Campaign is not active.";
            if (String.IsNullOrEmpty(targetNationId))
                return ja ? "対象国家が指定されていません。" : "Target nation not specified.";

            string playerNation = GetPlayerNationId(host.Campaign);
            if (String.Equals(playerNation, targetNationId, StringComparison.Ordinal))
                return ja ? "自国に対して外交使節は送れません。" : "Cannot send a diplomatic envoy to your own nation.";

            try
            {
                // Journal operations cannot be ahead of the campaign, even between daily ticks.
                long tick = host.Campaign.CurrentTick;
                DiplomacyRelationSnapshot rel = host.Campaign.World.GetRelation(playerNation, targetNationId);
                goodwillGain = RimWorld17CampaignPresetAndBalanceController.GoodwillGain(goodwillGain);
                int nextGoodwill = (int)Math.Max(-100L, Math.Min(100L, (long)rel.Goodwill + goodwillGain));
                bool inTruce = rel.Stance == DiplomacyStance.Truce && tick < rel.TruceUntilTick;
                DiplomacyStance nextStance = inTruce ? DiplomacyStance.Truce :
                    nextGoodwill >= 75 ? DiplomacyStance.Allied : nextGoodwill >= 20 ? DiplomacyStance.NonAggression :
                    nextGoodwill >= -20 ? DiplomacyStance.Neutral : DiplomacyStance.Tense;
                long duration = inTruce ? checked(rel.TruceUntilTick - tick) : 0L;
                host.Campaign.World.ChangeDiplomacy(NextCause("ui-dip"), playerNation, targetNationId, nextStance, goodwillGain, duration, tick);
                string targetName = CanonicalCultureNames.Get(targetNationId, ja);
                return ja
                    ? targetName + "へ親善使節を派遣しました（友好度 " + rel.Goodwill + " → " + nextGoodwill + "）。"
                    : "Sent goodwill envoy to " + targetName + " (relation " + rel.Goodwill + " -> " + nextGoodwill + ").";
            }
            catch (Exception ex)
            {
                return (ja ? "外交操作に失敗しました：" : "Diplomatic action failed: ") + ex.Message;
            }
        }

        internal bool CheckDistrict(string cityId, string visit, string culture, bool negotiation)
        {
            if (RimWorld17TerritoryGovernanceAndIndependenceController.Active) return false;
            var host = CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null) return false;
            try
            {
                var campaign = host.Campaign;
                string visitor = GetPlayerNationId(campaign);
                var access = campaign.Visits.EvaluateAccess(campaign.World, visitor, cityId, campaign.CurrentTick);
                if (!access.EntryAllowed || (negotiation && (visitor == access.HostNationId || culture != access.HostNationId))) return false;
                if (visit == null) return !negotiation;
                if (String.IsNullOrEmpty(visit) || visit != FindActiveVisitSessionId(cityId)) return false;
                foreach (VisitOperation row in campaign.Visits.Journal)
                    if (row.Kind == "enter" && row.Id == visit)
                        return row.D == cityId && row.A == "player-envoy-" + cityId && row.B == visitor && row.C == access.HostNationId;
            }
            catch (Exception ex) { Log.Warning(ex.Message); }
            return false;
        }

        internal int ApplyVisitGoodwill(string cityId, string visit, string culture, int requested)
        {
            if (!CheckDistrict(cityId, visit, culture, true)) return 0;
            var campaign = CurrentRuntimeHost.Campaign;
            string visitor = GetPlayerNationId(campaign);
            int prior = campaign.World.GetRelation(visitor, culture).Goodwill;
            if (prior >= 100) return 0;
            ImproveNationRelation(culture, Math.Min(requested, 100 - prior));
            return Math.Max(0, campaign.World.GetRelation(visitor, culture).Goodwill - prior);
        }
        public string FindActiveVisitSessionId(string cityId)
        {
            RimWorld17InheritanceRuntimeHost host = CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null || String.IsNullOrEmpty(cityId)) return null;
            List<VisitOperation> journal = host.Campaign.Visits.Journal.ToList();
            VisitOperation active = journal.FirstOrDefault(x => x.Kind == "enter" && x.D == cityId && !journal.Any(y => (y.Kind == "depart" || y.Kind == "expel") && y.A == x.Id));
            return active == null ? null : active.Id;
        }

        public string ToggleDistrictVisit(string cityId)
        {
            if (!Prefs.DevMode || RimWorld17TerritoryGovernanceAndIndependenceController.Active) return "キャラバンで都市まで移動してください。";
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17InheritanceRuntimeHost host = CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null)
                return ja ? "キャンペーンが未開始です。" : "Campaign is not active.";

            try
            {
                // Journal operations cannot be ahead of the campaign, even between daily ticks.
                long tick = host.Campaign.CurrentTick;
                string existingSession = FindActiveVisitSessionId(cityId);
                if (existingSession != null)
                {
                    host.Campaign.Visits.DepartCity(NextCause("ui-depart"), existingSession, tick);
                    return ja ? "都市 " + cityId + " から使節団が帰還しました。" : "Envoy party departed city " + cityId + ".";
                }

                string playerNation = GetPlayerNationId(host.Campaign);
                string partyId = "player-envoy-" + cityId;
                DistrictVisitSessionSnapshot snap = host.Campaign.Visits.EnterCity(host.Campaign.World, NextCause("ui-enter"), partyId, playerNation, cityId, tick);
                return ja ? "都市 " + cityId + " の地区訪問を開始しました（セッション：" + snap.Id + "）。" : "Entered city " + cityId + " district visit (session: " + snap.Id + ").";
            }
            catch (Exception ex)
            {
                return (ja ? "訪問操作に失敗しました：" : "Visit action failed: ") + ex.Message;
            }
        }

        public string ExecuteCityEnvoyAction(string cityId, EnvoyActionKind actionKind)
        {
            if (!Prefs.DevMode || RimWorld17TerritoryGovernanceAndIndependenceController.Active) return "都市に到着してから交渉してください。";
            if (actionKind == EnvoyActionKind.SubmitTribute)
                return RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese
                    ? "貢物には銀100の支払確認が必要です。" : "Confirm payment of 100 silver for tribute.";
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17InheritanceRuntimeHost host = CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null)
                return ja ? "キャンペーンが未開始です。" : "Campaign is not active.";

            try
            {
                // Journal operations cannot be ahead of the campaign, even between daily ticks.
                long tick = host.Campaign.CurrentTick;
                string sessionId = FindActiveVisitSessionId(cityId);
                if (!HasCapacity(sessionId == null ? 2 : 1))
                    return ja ? "操作番号を発行できません。" : "Action ID unavailable.";
                if (sessionId == null)
                {
                    string playerNation = GetPlayerNationId(host.Campaign);
                    DistrictVisitSessionSnapshot entered = host.Campaign.Visits.EnterCity(host.Campaign.World, NextCause("ui-autoenter"), "player-envoy-" + cityId, playerNation, cityId, tick);
                    sessionId = entered.Id;
                }

                string envoyCause = NextCause("ui-envoy");
                CityDistrictKind district;
                string targetKey = null;
                int silver;
                switch (actionKind)
                {
                    case EnvoyActionKind.PurchaseBlueprint:
                        district = CityDistrictKind.ArchiveHall;
                        targetKey = "bp-" + cityId + "-" + actionSequence.ToString(CultureInfo.InvariantCulture);
                        silver = 250;
                        break;
                    case EnvoyActionKind.RequestEmergencyAid:
                        district = CityDistrictKind.SanctuaryWard;
                        silver = 0;
                        break;
                    case EnvoyActionKind.HostCulturalFestival:
                        district = CityDistrictKind.CouncilSeat;
                        silver = 200;
                        break;
                    case EnvoyActionKind.NegotiateTradeCharter:
                        district = CityDistrictKind.MarketSquare;
                        silver = 150;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException("actionKind");
                }

                EnvoyActionRecordSnapshot rec = host.Campaign.Visits.ExecuteEnvoyAction(host.Campaign.World, envoyCause, sessionId, actionKind, district, targetKey, silver, tick);
                return ja
                    ? "使節行動「" + actionKind + "」を実行しました（友好度変化：" + rec.GoodwillDelta + "）。"
                    : "Executed envoy action " + actionKind + " (goodwill delta: " + rec.GoodwillDelta + ").";
            }
            catch (Exception ex)
            {
                return (ja ? "使節行動を実行できません：" : "Cannot execute envoy action: ") + ex.Message;
            }
        }

        private static string NormalizeCultureRoute(string route)
        {
            if (!String.IsNullOrEmpty(route))
            {
                string lower = route.Trim().ToLowerInvariant();
                if (lower == "mixed_four") return "four-fires-one-home";
                if (lower == "mixed_six") return "six-hands-home";
                lower = lower.Replace('_', '-');
                if (lower == "four-fires-one-home" || lower == "six-hands-home" || Array.IndexOf(CultureKeys, lower) >= 0) return lower;
            }
            return "starmound";
        }

        private static string SanitizeToken(string raw, string fallback)
        {
            if (String.IsNullOrEmpty(raw)) return fallback;
            var chars = new List<char>(raw.Length);
            for (int i = 0; i < raw.Length && chars.Count < 64; i++)
            {
                char c = raw[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')
                    chars.Add(c);
                else
                    chars.Add('_');
            }
            return chars.Count == 0 ? fallback : new string(chars.ToArray());
        }
    }
}
