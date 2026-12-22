using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI.Group;
using Verse.Grammar;

namespace Inheritance.World
{
    public sealed class ActiveCulturalQuestState : IExposable
    {
        public string questDefName = "";
        public int acceptedDay;
        public int deadlineDay;
        public bool completed;

        public void ExposeData()
        {
            Scribe_Values.Look(ref questDefName, "questDefName", "");
            Scribe_Values.Look(ref acceptedDay, "acceptedDay", 0);
            Scribe_Values.Look(ref deadlineDay, "deadlineDay", 0);
            Scribe_Values.Look(ref completed, "completed", false);
        }
    }

    // Playable RimWorld 1.7 Quest Board runtime backing all 12 CulturalQuestCatalogExporter quests.
    // Supports accepting up to 3 active quests, verifying & consuming real items from player home map,
    // dropping tangible rewards, raising Six-Nation + Faction goodwill, and full Scribe save/reload.
    public sealed class RimWorld17CulturalQuestBoardController : WorldComponent
    {
        public sealed class QuestRequirementSpec
        {
            public readonly string QuestDefName;
            public readonly string CultureKey; // empty = all six nations
            public readonly string RequiredThingDef;
            public readonly int RequiredCount;
            public readonly string RequiredLabelJa;
            public readonly string RequiredLabelEn;
            public readonly int RewardSilver;
            public readonly string BonusThingDef;
            public readonly int BonusCount;
            public readonly int GoodwillReward;
            public readonly int DurationDays;

            public QuestRequirementSpec(
                string questDefName, string cultureKey, string reqDef, int reqCount,
                string reqJa, string reqEn, int rewardSilver, string bonusDef, int bonusCount,
                int goodwillReward, int durationDays)
            {
                QuestDefName = questDefName;
                CultureKey = cultureKey;
                RequiredThingDef = reqDef;
                RequiredCount = reqCount;
                RequiredLabelJa = reqJa;
                RequiredLabelEn = reqEn;
                RewardSilver = rewardSilver;
                BonusThingDef = bonusDef;
                BonusCount = bonusCount;
                GoodwillReward = goodwillReward;
                DurationDays = durationDays;
            }
        }

        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] PascalNames = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

        private static readonly Dictionary<string, QuestRequirementSpec> Requirements = BuildRequirements();

        private static Dictionary<string, QuestRequirementSpec> BuildRequirements()
        {
            var map = new Dictionary<string, QuestRequirementSpec>(StringComparer.Ordinal);
            Add(map, "INH_Quest_Starmound",        "starmound",  "Steel",               35, "スチール",       "Steel",               260, "INH_App_StarmoundMantle",     1, 12, 15);
            Add(map, "INH_Quest_Irontree",         "irontree",   "WoodLog",             60, "木材",           "Wood",                240, "MedicineIndustrial",          5, 12, 15);
            Add(map, "INH_Quest_Forge",            "forge",      "Steel",               45, "スチール",       "Steel",               300, "ComponentIndustrial",         4, 12, 15);
            Add(map, "INH_Quest_Whitecrown",       "whitecrown", "Silver",             120, "シルバー",       "Silver",              280, "INH_App_WhitecrownCoat",      1, 12, 15);
            Add(map, "INH_Quest_Tidering",         "tidering",   "WoodLog",             50, "木材",           "Wood",                260, "Chemfuel",                   60, 12, 15);
            Add(map, "INH_Quest_Skymark",          "skymark",    "Steel",               40, "スチール",       "Steel",               290, "Plasteel",                   25, 12, 15);
            Add(map, "INH_Quest_CoalitionCouncil", "",           "Silver",             180, "シルバー",       "Silver",              420, "Gold",                       25,  6, 20);
            Add(map, "INH_Quest_CoalitionRelief",  "",           "WoodLog",             80, "木材",           "Wood",                380, "MealSurvivalPack",           15,  6, 20);
            Add(map, "INH_Quest_CoalitionDefense", "",           "Steel",               75, "スチール",       "Steel",               450, "ComponentIndustrial",         6,  6, 20);
            Add(map, "INH_Quest_SwarmSurvey",      "",           "Silver",             150, "シルバー",       "Silver",              480, "Plasteel",                   35,  8, 25);
            Add(map, "INH_Quest_SwarmPurification","",           "Steel",               90, "スチール",       "Steel",               550, "MedicineIndustrial",          8,  8, 25);
            Add(map, "INH_Quest_SwarmRecovery",    "",           "WoodLog",             90, "木材",           "Wood",                520, "INH_Exch_CoastalScoutGear",   1,  8, 25);
            return map;
        }

        private static void Add(Dictionary<string, QuestRequirementSpec> map, string q, string c, string reqDef, int reqCnt, string reqJa, string reqEn, int silver, string bonusDef, int bonusCnt, int gw, int days)
        {
            map[q] = new QuestRequirementSpec(q, c, reqDef, reqCnt, reqJa, reqEn, silver, bonusDef, bonusCnt, gw, days);
        }

        private static readonly string[] Prefixes = { "INH_Starmound437a_", "INH_Irontree_", "INH_Forge_",
            "INH_WhitecrownStory_", "INH_Quest_", "INH_Skymark442a_" };
        private static readonly string[][] Cases = {
            new[] { "RuinVigil", "Lanterns", "Chart", "Observatory", "Memory", "Archive" },
            new[] { "GiantTreeWatch", "RootwardPatrol", "SaplingJourney", "NewRootSite", "ForestRecovery", "SeedGathering" },
            new[] { "MasterTrial", "TemperTrial", "RareVein", "VeinConvoy", "CoreRepair", "CoreRenewal" },
            new[] { "CouncilMediation", "RefugeeShelter", "CharterEscort", "DisputedStores", "WitnessRoad", "RenewedOath" },
            new[] { "Tidering" },
            new[] { "TowerMast", "TowerLens", "AirflowRidge", "AirflowSeason", "OrbitalFragments", "OrbitalEcho" }
        };
        private static readonly int[] Rotation = { 3, 0, 1, 2, 4, 5 };
        private static readonly string[][] Heirlooms = {
            new[] { "Stele", "Lamp", "Seal" }, new[] { "Seed", "Root", "Cup" }, new[] { "Hammer", "Tongs", "Gauge" },
            new[] { "Brooch", "Signet", "Ribbon" }, new[] { "Knot", "Shell", "Weight" }, new[] { "Lens", "Compass", "Marker" }
        };
        private const int CaseInterval = 12;
        private int nextCaseDay = 2;
        private int caseCursor;
        private List<int> variants = new List<int>();
        public int NextCaseDay { get { return nextCaseDay; } }
        public int CasesIssued { get { return caseCursor; } }

        private int Variant(int c)
        {
            while (variants.Count < 6) variants.Add(0);
            return Math.Max(0, variants[c]) % Cases[c].Length;
        }

        public bool NextVariant(string id)
        {
            var spec = GetRequirement(id);
            int c = spec == null ? -1 : Array.IndexOf(CultureKeys, spec.CultureKey);
            if (c < 0 || Cases[c].Length == 1 || FindState(id) != null) return false;
            int next = (Variant(c) + 1) % Cases[c].Length;
            variants[c] = next;
            return true;
        }

        public string CaseText(string id, bool title)
        {
            var spec = GetRequirement(id);
            var def = spec == null ? null : CulturalQuestCatalogExporter.Find(id);
            if (def == null) return "";
            bool ja = ReviewedContent.Japanese;
            string fallback = title ? (ja ? def.TitleJa : def.TitleEn) : (ja ? def.DescriptionJa : def.DescriptionEn);
            int c = Array.IndexOf(CultureKeys, spec.CultureKey);
            if (c < 0) return fallback;
            string suffix = title ? (c == 3 ? "_Name" : "_Title") : (c == 1 || c == 2 ? "_Story" : "_Description");
            return ReviewedContent.Text(Prefixes[c] + Cases[c][Variant(c)] + suffix, fallback);
        }

        internal void TryScheduleCase(int day, RimWorld17LiveCampaignController live)
        {
            if (day < nextCaseDay || !live.NoticeAvailable(day) || Find.LetterStack == null || Faction.OfPlayer == null) return;
            Map home = Find.AnyPlayerHomeMap;
            if (home == null) return;
            int c = Rotation[caseCursor % Rotation.Length];
            string id = "INH_Quest_" + PascalNames[c];
            bool open = FindState(id) == null;
            if (c == 0 && !RimWorld17Incident_StarmoundVigil.IsVigilHour(GenLocalDate.HourOfDay(home))) return;
            if (caseCursor >= Rotation.Length && open) NextVariant(id);
            if (live.TryCultureIncident(c, day, home))
            {
                FinishCase(live, day);
                return;
            }
            if (open)
            {
                Find.LetterStack.ReceiveLetter(CaseText(id, true), CaseText(id, false) +
                    (ReviewedContent.Japanese ? "\n\n文化依頼ボードで受注できます。" : "\n\nAvailable on the cultural quest board."), LetterDefOf.NeutralEvent);
                live.RecordNotice(day);
            }
            caseCursor++;
            nextCaseDay = day + CaseInterval;
        }

        private void FinishCase(RimWorld17LiveCampaignController live, int day)
        {
            caseCursor++;
            nextCaseDay = day + CaseInterval;
            live.RecordNotice(day);
        }

        internal bool TryEnvoy(Map home)
        {
            string prefix = Prefixes[3] + Cases[3][Variant(3)];
            RulePackDef pack = DefDatabase<RulePackDef>.GetNamedSilentFail(prefix);
            FactionDef def = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_Whitecrown");
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Villager");
            if (pack == null || def == null || kind == null || Find.FactionManager == null || Faction.OfPlayer == null) return false;
            Faction faction = Find.FactionManager.FirstFactionOfDef(def);
            if (faction == null || faction.IsPlayer || faction.HostileTo(Faction.OfPlayer)) return false;
            IntVec3 meeting = DropCellFinder.TradeDropSpot(home);
            IntVec3 entry;
            if (!meeting.IsValid || !meeting.InBounds(home) || !CellFinder.TryFindRandomEdgeCellWith(
                cell => cell.Standable(home) && home.reachability.CanReach(cell, meeting, Verse.AI.PathEndMode.Touch,
                    TraverseParms.For(TraverseMode.PassDoors)), home, 0f, out entry)) return false;
            GrammarRequest request = new GrammarRequest();
            request.Includes.Add(pack);
            string name = GrammarResolver.Resolve("questName", request);
            string body = GrammarResolver.Resolve("questDescription", request);
            var state = world.GetComponent<WhitecrownCouncilEnvoyState>();
            if (state == null) return false;
            var next = state.ReadModel().Mediate("Starmound", "Irontree", "Whitecrown", 10, true);
            Pawn pawn = PawnGenerator.GeneratePawn(kind, faction);
            if (pawn == null) return false;
            GenSpawn.Spawn(pawn, entry, home);
            LordMaker.MakeNewLord(faction, new LordJob_VisitColony(faction, meeting, 18000), home, new[] { pawn });
            state.StoreModel(next);
            string intro = (ReviewedContent.Japanese ? "白冠の特使 " : "Whitecrown envoy ") + pawn.LabelShort;
            if (ReviewedContent.Japanese)
            {
                name = ReviewedContent.Text(prefix + "_Name", name);
                body = ReviewedContent.Text(prefix + "_Description", body);
            }
            Find.LetterStack.ReceiveLetter(name, intro + "\n\n" + body, LetterDefOf.PositiveEvent, new LookTargets(pawn));
            return true;
        }

        private static IEnumerable<ThingDef> Relics(string culture)
        {
            int c = Array.IndexOf(CultureKeys, culture);
            if (c < 0) yield break;
            foreach (string suffix in Heirlooms[c])
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Heirloom_" + PascalNames[c] + suffix);
                if (def != null) yield return def;
            }
        }

        public static string HeirloomPreview(string culture, bool details)
        {
            return string.Join(details ? "\n\n" : " · ", Relics(culture).Select(d =>
                ReviewedContent.Text(d.defName + "_Label", d.label) +
                (details ? "\n" + ReviewedContent.Text(d.defName + "_Description", d.description) : "")).ToArray());
        }

        private List<ActiveCulturalQuestState> questStates = new List<ActiveCulturalQuestState>();
        public int CompletedQuestsCount { get; private set; }
        public string LastCompletedQuestId { get; private set; }

        public RimWorld17CulturalQuestBoardController(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17CulturalQuestBoardController Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17CulturalQuestBoardController>(); }
        }

        public static QuestRequirementSpec GetRequirement(string questDefName)
        {
            QuestRequirementSpec spec;
            return !String.IsNullOrEmpty(questDefName) && Requirements.TryGetValue(questDefName, out spec) ? spec : null;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref nextCaseDay, "INH_Board_NextCaseDay", 2);
            Scribe_Values.Look(ref caseCursor, "INH_Board_CaseCursor", 0);
            Scribe_Collections.Look(ref variants, "INH_Board_Variants", LookMode.Value);
            if (variants == null) variants = new List<int>();
            if (caseCursor < 0) caseCursor = 0;
            Scribe_Collections.Look(ref questStates, "inhActiveQuestStates", LookMode.Deep);
            if (questStates == null) questStates = new List<ActiveCulturalQuestState>();
            int completed = CompletedQuestsCount;
            string lastId = LastCompletedQuestId;
            Scribe_Values.Look(ref completed, "inhCompletedQuestsCount", 0);
            Scribe_Values.Look(ref lastId, "inhLastCompletedQuestId", null);
            CompletedQuestsCount = completed;
            LastCompletedQuestId = lastId;
        }

        public ActiveCulturalQuestState FindState(string questDefName)
        {
            if (questStates == null || String.IsNullOrEmpty(questDefName)) return null;
            for (int i = 0; i < questStates.Count; i++)
            {
                if (questStates[i] != null && String.Equals(questStates[i].questDefName, questDefName, StringComparison.Ordinal))
                    return questStates[i];
            }
            return null;
        }

        public int ActiveQuestCount
        {
            get
            {
                if (questStates == null) return 0;
                int c = 0;
                for (int i = 0; i < questStates.Count; i++)
                {
                    if (questStates[i] != null && !questStates[i].completed) c++;
                }
                return c;
            }
        }

        public int CountAvailableItemsOnHomeMap(string thingDefName)
        {
            if (String.IsNullOrEmpty(thingDefName)) return 0;
            return HomePayment.Current.Count(DefDatabase<ThingDef>.GetNamedSilentFail(thingDefName));
        }

        private static int BoardDay()
        {
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            return host != null && host.IsEnabled && host.Campaign != null ? host.Campaign.CurrentDay : -1;
        }

        internal static string DeliveryBlock(ActiveCulturalQuestState state, bool ja)
        {
            if (state == null || state.completed || state.deadlineDay == 0) return null;
            PaymentBook707 book = PaymentBook707.Current;
            Receipt707 receipt = book == null ? null : book.Get("B10-" + state.questDefName);
            if (receipt != null && (receipt.Reserved || receipt.Paid || receipt.Returning)) return null;
            int day = BoardDay();
            if (day < 0 || state.deadlineDay < 0)
                return ja ? "期限を確認できません" : "Deadline unavailable";
            if (day >= state.deadlineDay)
                return ja ? "期限切れ" : "Expired";
            return null;
        }

        public int CountDeliverableActiveQuests()
        {
            if (questStates == null || questStates.Count == 0) return 0;
            int ready = 0;
            for (int i = 0; i < questStates.Count; i++)
            {
                ActiveCulturalQuestState st = questStates[i];
                if (st == null || st.completed) continue;
                QuestRequirementSpec spec = GetRequirement(st.questDefName);
                if (spec == null) continue;
                if (CanDeliver(st) && (HasReceipt(st.questDefName) ||
                    CountAvailableItemsOnHomeMap(spec.RequiredThingDef) >= spec.RequiredCount))
                    ready++;
            }
            return ready;
        }

        public string AcceptQuest(string questDefName)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            QuestRequirementSpec spec = GetRequirement(questDefName);
            if (spec == null) return ja ? "不明な依頼です。" : "Unknown quest.";

            ActiveCulturalQuestState existing = FindState(questDefName);
            if (existing != null)
            {
                if (existing.completed) return ja ? "この依頼はすでに完了しています。" : "This quest is already completed.";
                return ja ? "この依頼はすでに受注中です。" : "This quest is already active.";
            }

            if (ActiveQuestCount >= 3)
                return ja ? "同時に受注できる文化依頼は最大 3 件までです。" : "You may hold at most 3 active cultural quests at once.";

            int day = BoardDay();
            if (day < 0 || day > int.MaxValue - spec.DurationDays)
                return ja ? "依頼の期限を設定できません。" : "Cannot determine the quest deadline.";

            ActiveCulturalQuestState state = new ActiveCulturalQuestState();
            state.questDefName = questDefName;
            state.acceptedDay = day;
            state.deadlineDay = day + spec.DurationDays;
            state.completed = false;
            questStates.Add(state);

            string caseTitle = CaseText(questDefName, true);
            Log.Message("[Inheritance-World] Accepted cultural quest: " + questDefName + " (need " + spec.RequiredThingDef + " x" + spec.RequiredCount + ")");
            return ja
                ? ("文化依頼「" + caseTitle + "」を受注しました（納品：" + spec.RequiredLabelJa + " " + spec.RequiredCount + " 個）。")
                : ("Accepted quest '" + caseTitle + "' (deliver " + spec.RequiredCount + " " + spec.RequiredLabelEn + ").");
        }

        public string AbandonQuest(string questDefName)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            ActiveCulturalQuestState st = FindState(questDefName);
            if (st == null || st.completed)
                return ja ? "進行中の依頼が見つかりません。" : "Active quest not found.";
            if (HasReceipt(questDefName)) return ja ? "精算中は破棄できません。" : "Settlement pending.";
            questStates.Remove(st);
            return ja ? "進行中の依頼を破棄しました。" : "Abandoned active cultural quest.";
        }

        public string CompleteQuestWithDelivery(string questDefName)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (Current != this) return ja ? "対象の世界が異なります。" : "World changed.";
            QuestRequirementSpec spec = GetRequirement(questDefName);
            if (spec == null) return ja ? "不明な依頼です。" : "Unknown quest.";

            ActiveCulturalQuestState st = FindState(questDefName);
            if (st == null)
            {
                // Allow direct accept + deliver if player clicks deliver immediately while under cap
                string acc = AcceptQuest(questDefName);
                st = FindState(questDefName);
                if (st == null) return acc;
            }
            if (st.completed) return ja ? "この依頼はすでに完了しています。" : "Quest already completed.";

            PaymentBook707 book = PaymentBook707.Current;
            Map home = Find.AnyPlayerHomeMap;
            if (home == null || book == null || !CanDeliver(st))
                return ja ? "拠点または期限を確認してください。" : "Check the home map and deadline.";
            string player = PaymentBook707.Player();
            if (player == null) return ja ? "外交情報を確認できません。" : "Diplomacy unavailable.";
            int day = RimWorld17LiveCampaignController.CurrentRuntimeHost.Campaign.CurrentDay;
            int c = Array.IndexOf(CultureKeys, spec.CultureKey);
            string terms = player + "/" + st.acceptedDay + "/" + (c < 0 ? -1 : Variant(c)) + "/" + spec.GoodwillReward;
            Receipt707 plan = new Receipt707("B10-" + questDefName, terms, spec.RequiredThingDef, spec.RequiredCount);
            plan.Add("Silver", spec.RewardSilver, false, null).Add(spec.BonusThingDef, spec.BonusCount, false, null);
            if (c >= 0)
            {
                string stamp = CaseText(questDefName, true) + " · Day " + day;
                foreach (string suffix in Heirlooms[c])
                    plan.Add("INH_Heirloom_" + PascalNames[c] + suffix, 1, true, stamp);
            }
            Receipt707 row = book.Open(plan);
            if (row == null) return ja ? "依頼条件不一致" : "Quest terms changed";
            if (!row.Run(home, null) || row.History) return row.Status(ja);
            for (int k = 0; k < CultureKeys.Length; k++)
            {
                if (c >= 0 && k != c) continue;
                if (!row.Relation(CultureKeys[k], spec.GoodwillReward)) return row.Status(ja);
                if (RimWorld17ExchangeWorld11.Independent) continue;
                FactionDef fd = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + PascalNames[k]);
                Faction faction = fd == null || Find.FactionManager == null ? null : Find.FactionManager.FirstFactionOfDef(fd);
                if (faction != null && !faction.IsPlayer && Faction.OfPlayer != null &&
                    !row.Once("faction-" + CultureKeys[k], delegate
                    {
                        faction.TryAffectGoodwillWith(Faction.OfPlayer, spec.GoodwillReward, false, false, null, null);
                    })) return row.Status(ja);
            }

            st.completed = true;
            CompletedQuestsCount++;
            LastCompletedQuestId = questDefName;
            row.History = true;
            RimWorld17VanillaFactionReplacementBridge.OnDelivery(questDefName);
            RimWorld17ChronicleDirector chron = RimWorld17ChronicleDirector.Current;
            if (chron != null)
                try { chron.NotifyMilestoneFlag("first_quest_completed"); }
                catch (Exception e) { Log.Warning(row.Key + " " + e.Message); }
            row.Notify(delegate
            {
                RimWorld17LiveCampaignController live = RimWorld17LiveCampaignController.Current;
                if (Find.LetterStack == null || live == null || !live.NoticeAvailable(day)) return;
                string title = (ja ? "文化依頼達成　" : "Quest completed ") + CaseText(questDefName, true);
                string body = CaseText(questDefName, false) + "\n\n" + row.Status(ja);
                live.RecordNotice(day);
                Find.LetterStack.ReceiveLetter(new TaggedString(title), new TaggedString(body), LetterDefOf.PositiveEvent);
            });
            return row.Status(ja);
        }

        private static bool HasReceipt(string id)
        {
            PaymentBook707 book = PaymentBook707.Current;
            return book != null && book.Get("B10-" + id) != null;
        }

        internal static bool CanDeliver(ActiveCulturalQuestState st)
        {
            return st == null || (!st.completed && DeliveryBlock(st, false) == null);
        }
    }

    // Dedicated interactive UI window for the 12 Six-Nation Cultural Quests.
    public sealed class RimWorld17CulturalQuestBoardWindow : Window
    {
        private Vector2 scroll;
        private string feedback;
        public override Vector2 InitialSize { get { return WindowUi.Size(920f, 660f); } }

        public RimWorld17CulturalQuestBoardWindow()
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
                WindowUi.Draw(inRect, ref viewportScroll, 852f, 410f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17CulturalQuestBoardController ctrl = RimWorld17CulturalQuestBoardController.Current;

            float y = 0f;
            Text.Font = GameFont.Medium;
            WindowUi.Label(new Rect(0, y, inRect.width, 32f), ja ? "継承圏 — 六国家・文化依頼ボード（全 12 件）" : "Inheritance Sphere — Cultural Quest Board (12 Quests)");
            Text.Font = GameFont.Small;
            y += 36f;

            if (ctrl == null)
            {
                WindowUi.Label(new Rect(0, y, inRect.width, 28f), ja ? "ワールドが初期化されていません。" : "World quest controller is unavailable.");
                return;
            }

            WindowUi.Label(new Rect(0, y, inRect.width, 24f),
                (ja ? "受注中：" : "Active: ") + ctrl.ActiveQuestCount + "/3" +
                (ja ? " ｜ 達成済み：" : " | Completed: ") + ctrl.CompletedQuestsCount + "/12");
            y += 26f;

            if (!String.IsNullOrEmpty(feedback))
            {
                WindowUi.Label(new Rect(0, y, inRect.width, 26f), feedback);
                y += 28f;
            }

            Rect listRect = new Rect(0, y, inRect.width, Math.Max(0f, inRect.height - y));
            float viewW = Math.Max(1f, listRect.width - 20f);
            float viewH = Math.Max(listRect.height, CulturalQuestCatalogExporter.Definitions.Count * 190f + 20f);
            WindowUi.BeginScrollView(listRect, ref scroll, new Rect(0, 0, viewW, viewH));
            try
            {
                float cy = 0f;
                foreach (CulturalQuestDefinition q in CulturalQuestCatalogExporter.Definitions)
                {
                    RimWorld17CulturalQuestBoardController.QuestRequirementSpec spec = RimWorld17CulturalQuestBoardController.GetRequirement(q.DefName);
                    if (spec == null) continue;
                    ActiveCulturalQuestState st = ctrl.FindState(q.DefName);
                    int have = ctrl.CountAvailableItemsOnHomeMap(spec.RequiredThingDef);

                    string block = RimWorld17CulturalQuestBoardController.DeliveryBlock(st, ja);
                    string statusTag = st == null
                        ? (ja ? "[受注可能]" : "[Available]")
                        : (st.completed ? (ja ? "[達成済]" : "[Completed]") : (ja ? "[進行中]" : "[Active]"));
                    if (block != null) statusTag = "[" + block + "]";

                    WindowUi.Label(new Rect(0, cy, viewW - 160f, 28f), statusTag + " " + ctrl.CaseText(q.DefName, true));
                    if (st == null && !string.IsNullOrEmpty(spec.CultureKey) && spec.CultureKey != "tidering" &&
                        WindowUi.ButtonText(new Rect(viewW - 150f, cy, 144f, 26f), ja ? "別の案件を見る" : "Next brief"))
                        ctrl.NextVariant(q.DefName);
                    cy += 30f;
                    WindowUi.Label(new Rect(0, cy, viewW, 66f), ctrl.CaseText(q.DefName, false));
                    cy += 66f;
                    string relics = RimWorld17CulturalQuestBoardController.HeirloomPreview(spec.CultureKey, false);
                    if (relics.Length > 0)
                    {
                        Rect preview = new Rect(0, cy, viewW, 24f);
                        WindowUi.Label(preview, (ja ? "家宝　" : "Heirlooms  ") + relics);
                        TooltipHandler.TipRegion(preview, RimWorld17CulturalQuestBoardController.HeirloomPreview(spec.CultureKey, true));
                        cy += 24f;
                    }
                    WindowUi.Label(new Rect(0, cy, viewW, 22f),
                        (ja ? "納品要求：" : "Deliver: ") + (ja ? spec.RequiredLabelJa : spec.RequiredLabelEn) + " " + spec.RequiredCount +
                        (ja ? "（拠点在庫：" : " (Home stock: ") + have + (ja ? "）｜報酬：シルバー " : ") | Reward: ") + spec.RewardSilver +
                        (ja ? "＋特別物資＋友好度 +" : " silver + bonus + goodwill +") + spec.GoodwillReward);
                    cy += 26f;

                    float bx = 0f;
                    if (st == null)
                    {
                        if (WindowUi.ButtonText(new Rect(bx, cy, 130f, 28f), ja ? "依頼を受注" : "Accept Quest"))
                        {
                            feedback = ctrl.AcceptQuest(q.DefName);
                            Messages.Message(feedback, MessageTypeDefOf.NeutralEvent, false);
                        }
                        bx += 138f;
                    }
                    if (RimWorld17CulturalQuestBoardController.CanDeliver(st))
                    {
                        if (WindowUi.ButtonText(new Rect(bx, cy, 175f, 28f), ja ? "拠点在庫から納品・達成" : "Deliver & Complete"))
                        {
                            feedback = ctrl.CompleteQuestWithDelivery(q.DefName);
                        }
                        bx += 183f;
                    }
                    if (st != null && !st.completed)
                    {
                        if (WindowUi.ButtonText(new Rect(bx, cy, 110f, 28f), ja ? "依頼を破棄" : "Abandon"))
                        {
                            feedback = ctrl.AbandonQuest(q.DefName);
                        }
                    }
                    cy += 42f;
                }
            }
            finally { Widgets.EndScrollView(); }
        }
    }
}
