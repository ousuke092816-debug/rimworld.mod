using System;
using System.Collections.Generic;
using System.Text;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class HomeCharterDefinition
    {
        public readonly string Id;
        public readonly string TitleJa;
        public readonly string TitleEn;
        public readonly string DescriptionJa;
        public readonly string DescriptionEn;

        public HomeCharterDefinition(
            string id,
            string titleJa,
            string titleEn,
            string descriptionJa,
            string descriptionEn)
        {
            Id = id;
            TitleJa = titleJa;
            TitleEn = titleEn;
            DescriptionJa = descriptionJa;
            DescriptionEn = descriptionEn;
        }

        public string GetTitle(bool ja)
        {
            return ja ? TitleJa : TitleEn;
        }

        public string GetDescription(bool ja)
        {
            return ja ? DescriptionJa : DescriptionEn;
        }
    }

    public sealed class HomeStageStatus
    {
        public int StageNumber;
        public string NameJa;
        public string NameEn;
        public string RequirementJa;
        public string RequirementEn;
        public string CurrentValueJa;
        public string CurrentValueEn;
        public bool IsCompleted;

        public string GetName(bool ja)
        {
            return ja ? NameJa : NameEn;
        }

        public string GetRequirement(bool ja)
        {
            return ja ? RequirementJa : RequirementEn;
        }

        public string GetCurrentValue(bool ja)
        {
            return ja ? CurrentValueJa : CurrentValueEn;
        }
    }

    public sealed class HomeStageEvaluation
    {
        public int CurrentDay;
        public string StartRouteName;
        public int HomeMapCount;
        public int TotalColonists;
        public int TotalSilver;
        public float TotalFoodNutrition;

        public int ProsperityScore;
        public string RankTitle;
        public int AlliedNations;
        public int QuestsDone;
        public int TechPacts;
        public int CitiesLiberated;
        public int Chronicles;
        public int DlcFeats;

        public int SignedTreaties;
        public int CouncilSessions;
        public int OrdersPlaced;
        public int DiplomacyEventsResolved;
        public int CaravansSummoned;
        public int AlliedAidCalled;

        public HomeStageStatus[] Stages;
        public int CompletedStageCount;
        public int NextStageIndex;
        public bool IsStage5Reached;
    }

    public sealed class RimWorld17HomeOnThisWorldController : WorldComponent
    {
        public const int RequiredCharterCount = 3;
        public const int StyleSingleMetropolis = 0;
        public const int StyleMultiColonyFederation = 1;
        public const int StyleSixNationArbitrationHub = 2;

        private const float FoodStabilityThreshold = 25f;
        private const int SilverStabilityThreshold = 500;
        private const string FestivalThoughtDefName = "INH_Thought_Starmound_FestivalJoy";

        private static readonly HomeCharterDefinition[] CharterCatalog = new HomeCharterDefinition[]
        {
            new HomeCharterDefinition(
                "charter_open_hearth",
                "開かれた炉端条項",
                "Open Hearth Clause",
                "出身や種族を問わず門戸を開き、ともに暮らしを分かち合う。",
                "Keep the hearth open to all peoples regardless of origin or lineage."),
            new HomeCharterDefinition(
                "charter_living_archive",
                "生きた記録条項",
                "Living Archive Clause",
                "技術・失敗・記憶を独占せず、次世代へ公に継承する。",
                "Preserve techniques, lessons, and memories openly for future generations."),
            new HomeCharterDefinition(
                "charter_mutual_shield",
                "相互防衛と避難条項",
                "Mutual Shield and Refuge Clause",
                "包囲や災害の折りには六国家の民と難民を守り抜く。",
                "Shelter refugees and defend the peoples of the Six Nations in times of crisis."),
            new HomeCharterDefinition(
                "charter_fair_water_trade",
                "公正な水利と交易条項",
                "Fair Water and Trade Clause",
                "資源の独占を排し、持続可能な水利と公正な交易網を築く。",
                "Reject resource monopolies and sustain fair water sharing and trade networks."),
            new HomeCharterDefinition(
                "charter_ethical_genes",
                "選択の遺伝子倫理条項",
                "Ethical Genetics of Choice Clause",
                "改良を強制せず、本人の意思と多様性を尊ぶ。",
                "Never compel biological alteration; honor personal choice and diversity."),
            new HomeCharterDefinition(
                "charter_eternal_home",
                "定住の誓い条項",
                "Oath of Eternal Settlement Clause",
                "逃避ではなく、この星に根を下ろし暮らしを紡ぎ続ける。",
                "Choose permanence over flight, taking lasting root upon this world.")
        };

        private bool ceremonyCompleted;
        private int completedDay;
        private string communityName;
        private int settlementStyleIndex;
        private List<string> selectedCharterIds;
        private List<string> memorialLogEntries;

        public RimWorld17HomeOnThisWorldController(RimWorld.Planet.World world)
            : base(world)
        {
            ceremonyCompleted = false;
            completedDay = 0;
            communityName = string.Empty;
            settlementStyleIndex = StyleSingleMetropolis;
            selectedCharterIds = new List<string>();
            memorialLogEntries = new List<string>();
        }

        public static RimWorld17HomeOnThisWorldController Current
        {
            get
            {
                if (Find.World == null)
                {
                    return null;
                }

                return Find.World.GetComponent<RimWorld17HomeOnThisWorldController>();
            }
        }

        public bool CeremonyCompleted
        {
            get { return ceremonyCompleted; }
        }

        public int CompletedDay
        {
            get { return completedDay; }
        }

        public string CommunityName
        {
            get { return communityName != null ? communityName : string.Empty; }
        }

        public int SettlementStyleIndex
        {
            get { return ClampStyleIndex(settlementStyleIndex); }
        }

        public List<string> SelectedCharterIds
        {
            get
            {
                if (selectedCharterIds == null)
                {
                    selectedCharterIds = new List<string>();
                }

                return selectedCharterIds;
            }
        }

        public List<string> MemorialLogEntries
        {
            get
            {
                if (memorialLogEntries == null)
                {
                    memorialLogEntries = new List<string>();
                }

                return memorialLogEntries;
            }
        }

        public static HomeCharterDefinition[] GetCharterCatalog()
        {
            return CharterCatalog;
        }

        public static HomeCharterDefinition FindCharterById(string charterId)
        {
            if (string.IsNullOrEmpty(charterId))
            {
                return null;
            }

            for (int i = 0; i < CharterCatalog.Length; i++)
            {
                if (string.Equals(CharterCatalog[i].Id, charterId, StringComparison.Ordinal))
                {
                    return CharterCatalog[i];
                }
            }

            return null;
        }

        public static string GetDefaultCommunityName(bool ja)
        {
            return ja ? "継承圏・新故郷" : "New Hearth of the Sphere";
        }

        public static int ClampStyleIndex(int styleIndex)
        {
            if (styleIndex < StyleSingleMetropolis)
            {
                return StyleSingleMetropolis;
            }

            if (styleIndex > StyleSixNationArbitrationHub)
            {
                return StyleSixNationArbitrationHub;
            }

            return styleIndex;
        }

        public static string GetStyleLabel(int styleIndex, bool ja)
        {
            int clamped = ClampStyleIndex(styleIndex);
            if (clamped == StyleSingleMetropolis)
            {
                return ja ? "単一大都市" : "Single Metropolis";
            }

            if (clamped == StyleMultiColonyFederation)
            {
                return ja ? "多拠点連合" : "Multi-Colony Federation";
            }

            return ja ? "六国家仲裁の要衝" : "Six-Nation Arbitration Hub";
        }

        public static string GetStyleDescription(int styleIndex, bool ja)
        {
            int clamped = ClampStyleIndex(styleIndex);
            if (clamped == StyleSingleMetropolis)
            {
                return ja
                    ? "一つの大拠点に技と暮らしを集約し、確かな灯火を掲げる定住のかたち。"
                    : "A single thriving metropolis uniting craft, shelter, and civic life.";
            }

            if (clamped == StyleMultiColonyFederation)
            {
                return ja
                    ? "役割を分担する複数コロニーが結び合い、広い定住圏を支える連合のかたち。"
                    : "A federation of specialized colonies linked across a shared homeland.";
            }

            return ja
                ? "星墓・鉄樹・炉・白冠・潮環・空標の六国家を結び、対話と調停を担う要衝のかたち。"
                : "A civic crossroads mediating trade, peace, and memory among the Six Nations.";
        }

        public string GetResolvedCommunityName(bool ja)
        {
            if (!string.IsNullOrEmpty(communityName))
            {
                string trimmed = communityName.Trim();
                if (trimmed.Length > 0)
                {
                    return trimmed;
                }
            }

            return GetDefaultCommunityName(ja);
        }

        public override void ExposeData()
        {
            base.ExposeData();

            Scribe_Values.Look(ref ceremonyCompleted, "INH_Home_CeremonyCompleted", false);
            Scribe_Values.Look(ref completedDay, "INH_Home_CompletedDay", 0);
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                SavedPlayerText.Verify(communityName);
            }
            Scribe_Values.Look(ref communityName, "INH_Home_CommunityName", string.Empty);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                SavedPlayerText.Verify(communityName);
            }
            Scribe_Values.Look(ref settlementStyleIndex, "INH_Home_SettlementStyleIndex", StyleSingleMetropolis);
            Scribe_Collections.Look(ref selectedCharterIds, "INH_Home_SelectedCharterIds", LookMode.Value);
            Scribe_Collections.Look(ref memorialLogEntries, "INH_Home_MemorialLogEntries", LookMode.Value);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (completedDay < 0)
                {
                    completedDay = 0;
                }

                if (communityName == null)
                {
                    communityName = string.Empty;
                }

                settlementStyleIndex = ClampStyleIndex(settlementStyleIndex);

                if (selectedCharterIds == null)
                {
                    selectedCharterIds = new List<string>();
                }
                else
                {
                    SanitizeCharterIdsInPlace(selectedCharterIds);
                }

                if (memorialLogEntries == null)
                {
                    memorialLogEntries = new List<string>();
                }
            }
        }

        public HomeStageEvaluation EvaluateStages()
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;

            HomeStageEvaluation eval = new HomeStageEvaluation();
            eval.StartRouteName = string.Empty;

            int alliedNations;
            int questsDone;
            int techPacts;
            int citiesLib;
            int chronicles;
            int dlcFeats;
            int prosperityScore = RimWorld17ProsperityOverviewWindow.ComputeProsperityScore(
                out alliedNations,
                out questsDone,
                out techPacts,
                out citiesLib,
                out chronicles,
                out dlcFeats);

            eval.ProsperityScore = prosperityScore;
            string resolvedRank = RimWorld17ProsperityOverviewWindow.ResolveRankTitle(prosperityScore, ja);
            eval.RankTitle = resolvedRank != null ? resolvedRank : string.Empty;
            eval.AlliedNations = alliedNations;
            eval.QuestsDone = questsDone;
            eval.TechPacts = techPacts;
            eval.CitiesLiberated = citiesLib;
            eval.Chronicles = chronicles;
            eval.DlcFeats = dlcFeats;

            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host != null && host.IsEnabled && host.Campaign != null)
            {
                eval.CurrentDay = host.Campaign.CurrentDay;
                object startRouteObj = host.Campaign.StartRoute;
                eval.StartRouteName = startRouteObj != null ? startRouteObj.ToString() : string.Empty;
            }
            else if (Find.TickManager != null)
            {
                int ticks = Find.TickManager.TicksGame;
                eval.CurrentDay = ticks > 0 ? (ticks / GenDate.TicksPerDay) : 0;
            }
            else
            {
                eval.CurrentDay = 0;
            }

            if (eval.CurrentDay < 0)
            {
                eval.CurrentDay = 0;
            }

            RimWorld17SixNationTreatyController treatyCtrl = RimWorld17SixNationTreatyController.Current;
            if (treatyCtrl != null)
            {
                eval.SignedTreaties = treatyCtrl.SignedTreatyCount;
                eval.CouncilSessions = treatyCtrl.TotalCouncilSessionsHeld;
            }

            RimWorld17CulturalOrderTerminalController orderCtrl = RimWorld17CulturalOrderTerminalController.Current;
            if (orderCtrl != null)
            {
                eval.OrdersPlaced = orderCtrl.TotalOrdersPlaced;
            }

            RimWorld17DiplomacyWorldEventController dipCtrl = RimWorld17DiplomacyWorldEventController.Current;
            if (dipCtrl != null)
            {
                eval.DiplomacyEventsResolved = dipCtrl.EventsResolvedCount;
            }

            RimWorld17CultureCaravanVisitorController visCtrl = RimWorld17CultureCaravanVisitorController.Current;
            if (visCtrl != null)
            {
                eval.CaravansSummoned = visCtrl.CaravansSummonedCount;
                eval.AlliedAidCalled = visCtrl.AlliedAidCalledCount;
            }

            CollectHomeMapMetrics(out eval.HomeMapCount, out eval.TotalColonists, out eval.TotalSilver, out eval.TotalFoodNutrition);

            bool stage1 = eval.HomeMapCount >= 1 && eval.TotalColonists >= 3 && eval.CurrentDay >= 1;

            bool resourceOrProgressStable =
                eval.TotalFoodNutrition >= FoodStabilityThreshold
                || eval.TotalSilver >= SilverStabilityThreshold
                || eval.QuestsDone >= 1
                || eval.CurrentDay >= 10;
            bool stage2 = eval.TotalColonists >= 5 && resourceOrProgressStable;

            bool stage3 =
                eval.TechPacts >= 1
                || eval.SignedTreaties >= 1
                || eval.HomeMapCount >= 2
                || eval.ProsperityScore >= 150;

            bool stage4 =
                eval.ProsperityScore >= 350
                || (eval.AlliedNations >= 2 && eval.Chronicles >= 2);

            bool stage5 =
                eval.ProsperityScore >= 600
                || (eval.TotalColonists >= 10 && eval.AlliedNations >= 3)
                || (eval.HomeMapCount >= 2 && eval.SignedTreaties >= 3 && eval.TechPacts >= 2);
            int preset722 = Settings722.Preset;
            bool use722 = host != null && host.IsEnabled && host.Campaign != null && host.Campaign.Simulator.Renew722;
            if (use722)
                stage5 = Balance722.Stage5(eval.CurrentDay,preset722,eval.ProsperityScore,eval.TotalColonists,
                    eval.AlliedNations,eval.HomeMapCount,eval.SignedTreaties,eval.TechPacts);

            HomeStageStatus[] stages = new HomeStageStatus[5];

            stages[0] = new HomeStageStatus();
            stages[0].StageNumber = 1;
            stages[0].NameJa = "① 定住";
            stages[0].NameEn = "1. Settlement";
            stages[0].RequirementJa = "本拠地1+ / 入植者3+ / 1日以上";
            stages[0].RequirementEn = "1+ Home / 3+ Colonists / Day 1+";
            stages[0].CurrentValueJa = string.Format("拠点{0}・{1}名・{2}日目", eval.HomeMapCount, eval.TotalColonists, eval.CurrentDay);
            stages[0].CurrentValueEn = string.Format("{0} home, {1} col., Day {2}", eval.HomeMapCount, eval.TotalColonists, eval.CurrentDay);
            stages[0].IsCompleted = stage1;

            stages[1] = new HomeStageStatus();
            stages[1].StageNumber = 2;
            stages[1].NameJa = "② 自立";
            stages[1].NameEn = "2. Self-Reliance";
            stages[1].RequirementJa = "入植者5+ ＆ 備蓄安定(食料25/銀500/依頼1/10日)";
            stages[1].RequirementEn = "5+ Col. & Stable (Food 25/Ag 500/Quest 1/Day 10)";
            stages[1].CurrentValueJa = string.Format("{0}名・食料{1:F0}・銀{2}", eval.TotalColonists, eval.TotalFoodNutrition, eval.TotalSilver);
            stages[1].CurrentValueEn = string.Format("{0} col., Food {1:F0}, Ag {2}", eval.TotalColonists, eval.TotalFoodNutrition, eval.TotalSilver);
            stages[1].IsCompleted = stage2;

            stages[2] = new HomeStageStatus();
            stages[2].StageNumber = 3;
            stages[2].NameJa = "③ 分担";
            stages[2].NameEn = "3. Specialization";
            stages[2].RequirementJa = "協働技術1+ / 条約1+ / 2拠点+ / 繁栄150+";
            stages[2].RequirementEn = "1+ Pact / 1+ Treaty / 2+ Homes / Score 150+";
            stages[2].CurrentValueJa = string.Format("技術{0}・条約{1}・拠点{2}・繁栄{3}", eval.TechPacts, eval.SignedTreaties, eval.HomeMapCount, eval.ProsperityScore);
            stages[2].CurrentValueEn = string.Format("Pact {0}, Tr {1}, H {2}, Sc {3}", eval.TechPacts, eval.SignedTreaties, eval.HomeMapCount, eval.ProsperityScore);
            stages[2].IsCompleted = stage3;

            stages[3] = new HomeStageStatus();
            stages[3].StageNumber = 4;
            stages[3].NameJa = "④ 継承";
            stages[3].NameEn = "4. Succession";
            stages[3].RequirementJa = "繁栄350+ または (同盟2+ ＆ 年代記2+)";
            stages[3].RequirementEn = "Score 350+ or (2+ Allies & 2+ Chronicles)";
            stages[3].CurrentValueJa = string.Format("繁栄{0}・同盟{1}・年代記{2}", eval.ProsperityScore, eval.AlliedNations, eval.Chronicles);
            stages[3].CurrentValueEn = string.Format("Score {0}, Allies {1}, Chr {2}", eval.ProsperityScore, eval.AlliedNations, eval.Chronicles);
            stages[3].IsCompleted = stage4;

            stages[4] = new HomeStageStatus();
            stages[4].StageNumber = 5;
            stages[4].NameJa = "⑤ 定住圏の確立";
            stages[4].NameEn = "5. Homeland Established";
            stages[4].RequirementJa = "繁栄600+ / 単一(10名+同盟3) / 連合(2拠点+条約3+技術2)";
            stages[4].RequirementEn = "Score 600+ / Metro(10+3 Allies) / Fed(2H+3Tr+2P)";
            stages[4].CurrentValueJa = string.Format("繁栄{0}・{1}名・同盟{2}・拠点{3}", eval.ProsperityScore, eval.TotalColonists, eval.AlliedNations, eval.HomeMapCount);
            stages[4].CurrentValueEn = string.Format("Sc {0}, {1} col., {2} all., {3} H", eval.ProsperityScore, eval.TotalColonists, eval.AlliedNations, eval.HomeMapCount);
            if (use722)
            {
                int goal = Balance722.Target(eval.CurrentDay,preset722);
                stages[4].RequirementJa = "180日以降　繁栄" + goal + " / " + (11+preset722) + "名と同盟3 / 2拠点と条約" + (4+preset722) + "と技術" + (3+preset722);
                stages[4].RequirementEn = "Day 180+ and score " + goal + " / " + (11+preset722) + " people + 3 allies / 2 bases + " + (4+preset722) + " treaties + " + (3+preset722) + " pacts";
                stages[4].CurrentValueJa += "・条約" + eval.SignedTreaties + "・技術" + eval.TechPacts;
                stages[4].CurrentValueEn += ", treaties " + eval.SignedTreaties + ", pacts " + eval.TechPacts;
            }
            stages[4].IsCompleted = stage5;

            eval.Stages = stages;
            eval.IsStage5Reached = stage5;

            int completedCount = 0;
            int nextIndex = -1;
            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i].IsCompleted)
                {
                    completedCount++;
                }
                else if (nextIndex < 0)
                {
                    nextIndex = i;
                }
            }

            eval.CompletedStageCount = completedCount;
            eval.NextStageIndex = nextIndex;

            return eval;
        }

        public bool EnactHomelandCeremony(string name, int styleIndex, List<string> charterIds)
        {
            string statusMessage;
            return EnactHomelandCeremonyInternal(name, styleIndex, charterIds, false, out statusMessage);
        }

        public bool EnactHomelandCeremonyWithFeedback(
            string name,
            int styleIndex,
            List<string> charterIds,
            bool allowDevEarlyDeclaration,
            out string statusMessage)
        {
            return EnactHomelandCeremonyInternal(name, styleIndex, charterIds, allowDevEarlyDeclaration, out statusMessage);
        }

        private bool EnactHomelandCeremonyInternal(
            string name,
            int styleIndex,
            List<string> charterIds,
            bool allowDevEarlyDeclaration,
            out string statusMessage)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;

            if (ceremonyCompleted)
            {
                statusMessage = ja
                    ? "《この星の家》到達儀式はすでに執り行われています。"
                    : "The Home on This World ceremony has already been enacted.";
                return false;
            }

            string trimmedName;
            if (!SavedPlayerText.TryRequired(name, 48, out trimmedName))
            {
                statusMessage = ja
                    ? "共同体の名称を入力してください。"
                    : "Please enter a name for your community.";
                return false;
            }

            List<string> validatedCharters = ExtractValidUniqueCharters(charterIds);
            if (validatedCharters.Count != RequiredCharterCount)
            {
                statusMessage = ja
                    ? string.Format("共同体憲章をちょうど {0} 条選択してください。", RequiredCharterCount)
                    : string.Format("Please select exactly {0} community charter clauses.", RequiredCharterCount);
                return false;
            }

            HomeStageEvaluation eval = EvaluateStages();
            if (!eval.IsStage5Reached)
            {
                if (Prefs.DevMode && allowDevEarlyDeclaration)
                {
                    List<string> draft = BuildMemorialHistoryLines(eval, trimmedName, ClampStyleIndex(styleIndex),
                        validatedCharters, true, ja);
                    statusMessage = string.Join(Environment.NewLine, draft.ToArray());
                    return false;
                }
                statusMessage = ja
                    ? "第 5 段階「定住圏の確立」の条件を満たしてから儀式を執り行えます。"
                    : "Reach Stage 5 (Homeland Established) before enacting the ceremony.";
                return false;
            }

            ceremonyCompleted = true;
            completedDay = eval.CurrentDay;
            communityName = trimmedName;
            settlementStyleIndex = ClampStyleIndex(styleIndex);

            selectedCharterIds = new List<string>(validatedCharters.Count);
            for (int i = 0; i < validatedCharters.Count; i++)
            {
                selectedCharterIds.Add(validatedCharters[i]);
            }

            memorialLogEntries = BuildMemorialHistoryLines(eval, communityName, settlementStyleIndex, selectedCharterIds, false, ja);

            int moodGrantedCount = GrantFestivalJoyToColonists();
            SendLiraCelebrationLetter(eval, communityName, settlementStyleIndex, selectedCharterIds, false, moodGrantedCount, ja);

            statusMessage = ja
                ? string.Format("《この星の家》到達儀式を執り行い、共同体「{0}」の憲章を刻銘しました。", communityName)
                : string.Format("Enacted Home on This World and inscribed the charter of \"{0}\".", communityName);

            return true;
        }

        public string BuildMemorialClipboardText(bool ja)
        {
            StringBuilder sb = new StringBuilder();
            string resolvedName = GetResolvedCommunityName(ja);
            string styleLabel = GetStyleLabel(settlementStyleIndex, ja);

            if (ja)
            {
                sb.AppendLine("========================================");
                sb.AppendLine("《この星の家》記念碑プレート — 継承圏");
                sb.AppendLine("========================================");
                sb.AppendLine("共同体名: " + resolvedName);
                sb.AppendLine(string.Format("制定日: 第 {0} 日 / 発展スタイル: {1}", completedDay, styleLabel));
                sb.AppendLine();
                sb.AppendLine("[ 共同体憲章 3 条 ]");
            }
            else
            {
                sb.AppendLine("========================================");
                sb.AppendLine("Home on This World Memorial Plaque — Inheritance Sphere");
                sb.AppendLine("========================================");
                sb.AppendLine("Community: " + resolvedName);
                sb.AppendLine(string.Format("Enacted: Day {0} / Civic Path: {1}", completedDay, styleLabel));
                sb.AppendLine();
                sb.AppendLine("[ Three Clauses of the Community Charter ]");
            }

            List<string> ids = SelectedCharterIds;
            for (int i = 0; i < ids.Count; i++)
            {
                HomeCharterDefinition def = FindCharterById(ids[i]);
                if (def != null)
                {
                    sb.AppendLine(string.Format("{0}. {1} — {2}", i + 1, def.GetTitle(ja), def.GetDescription(ja)));
                }
            }

            sb.AppendLine();
            sb.AppendLine(ja ? "[ リラ・継ぎ手の碑文 ]" : "[ Inscription by Lira, the Inheritor ]");
            sb.AppendLine(GetLiraInscription(ja));
            sb.AppendLine();
            sb.AppendLine(ja ? "[ 歴史ハイライト年表 ]" : "[ Historical Chronicle ]");

            List<string> logs = MemorialLogEntries;
            for (int i = 0; i < logs.Count; i++)
            {
                sb.AppendLine("- " + logs[i]);
            }

            sb.AppendLine();
            sb.AppendLine(ja
                ? "この星での暮らしはこれからも続きます。"
                : "Life upon this world continues onward from here.");

            return sb.ToString();
        }

        public static string GetLiraInscription(bool ja)
        {
            if (ja)
            {
                return "「星墓の記憶、鉄樹の根、炉の火、白冠の知、潮環の道、空標の風——そのすべてが交わる場所に、あなたたちは逃げるためではなく生きるための家を築いた。継承圏の名において、この灯火が幾世代も消えぬことを願う。」 — リラ・継ぎ手";
            }

            return "\"Where the memory of Starmound, the roots of Irontree, the fire of Forge, the wisdom of Whitecrown, the tides of Tidering, and the winds of Skymark meet, you built a home not for flight, but for living. In the name of the Inheritance Sphere, may this hearth endure across generations.\" — Lira, the Inheritor";
        }

        private static void CollectHomeMapMetrics(
            out int homeMapCount,
            out int totalColonists,
            out int totalSilver,
            out float totalFoodNutrition)
        {
            homeMapCount = 0;
            totalColonists = 0;
            totalSilver = 0;
            totalFoodNutrition = 0f;

            List<Map> maps = Find.Maps;
            if (maps == null)
            {
                return;
            }

            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                if (map == null || !map.IsPlayerHome)
                {
                    continue;
                }

                homeMapCount++;

                if (map.mapPawns != null && map.mapPawns.FreeColonists != null)
                {
                    totalColonists += map.mapPawns.FreeColonists.Count;
                }

                if (map.listerThings != null)
                {
                    List<Thing> silverThings = map.listerThings.ThingsOfDef(ThingDefOf.Silver);
                    if (silverThings != null)
                    {
                        for (int s = 0; s < silverThings.Count; s++)
                        {
                            Thing silver = silverThings[s];
                            if (silver != null)
                            {
                                totalSilver += silver.stackCount;
                            }
                        }
                    }
                }

                if (map.resourceCounter != null)
                {
                    totalFoodNutrition += map.resourceCounter.TotalHumanEdibleNutrition;
                }
            }
        }

        private static List<string> BuildMemorialHistoryLines(
            HomeStageEvaluation eval,
            string resolvedName,
            int styleIndex,
            List<string> charterIds,
            bool isEarlyDevRun,
            bool ja)
        {
            List<string> lines = new List<string>();
            string styleLabel = GetStyleLabel(styleIndex, ja);

            if (ja)
            {
                lines.Add(isEarlyDevRun
                    ? string.Format("【試覧・未保存】第 {0} 日　共同体「{1}」（{2}）の憲章案", eval.CurrentDay, resolvedName, styleLabel)
                    : string.Format("第 {0} 日：共同体「{1}」が《この星の家》到達儀式を執り行う（{2}）。", eval.CurrentDay, resolvedName, styleLabel));

                if (!string.IsNullOrEmpty(eval.StartRouteName))
                {
                    lines.Add(string.Format("歩みの起点：開始ルート「{0}」より定住圏を築き上げる。", eval.StartRouteName));
                }

                lines.Add(string.Format("暮らしの規模：本拠地 {0} 拠点・自由入植者 {1} 名・備蓄食料 {2:F0} 栄養・シルバー {3}。", eval.HomeMapCount, eval.TotalColonists, eval.TotalFoodNutrition, eval.TotalSilver));
                lines.Add(string.Format("継承圏の繁栄：繁栄スコア {0}（称号：{1}）。", eval.ProsperityScore, eval.RankTitle));
                lines.Add(string.Format("六国家との絆：同盟 {0} カ国・締結条約 {1} 件・評議会開催 {2} 回・解放都市 {3}。", eval.AlliedNations, eval.SignedTreaties, eval.CouncilSessions, eval.CitiesLiberated));
                lines.Add(string.Format("知と技の継承：協働技術 {0} 件・文化依頼達成 {1} 件・特注発注 {2} 件・年代記記録 {3} 件。", eval.TechPacts, eval.QuestsDone, eval.OrdersPlaced, eval.Chronicles));
                lines.Add(string.Format("往来と調停：外交事案解決 {0} 件・招致キャラバン {1} 回・同盟援軍要請 {2} 回。", eval.DiplomacyEventsResolved, eval.CaravansSummoned, eval.AlliedAidCalled));

                for (int i = 0; i < charterIds.Count; i++)
                {
                    HomeCharterDefinition def = FindCharterById(charterIds[i]);
                    if (def != null)
                    {
                        lines.Add(string.Format(isEarlyDevRun ? "憲章案第 {0} 条「{1}」" : "憲章第 {0} 条「{1}」を制定。", i + 1, def.TitleJa));
                    }
                }
            }
            else
            {
                lines.Add(isEarlyDevRun
                    ? string.Format("[Unsaved preview] Day {0}, draft charter for \"{1}\" ({2})", eval.CurrentDay, resolvedName, styleLabel)
                    : string.Format("Day {0}: \"{1}\" enacted the Home on This World ceremony ({2}).", eval.CurrentDay, resolvedName, styleLabel));

                if (!string.IsNullOrEmpty(eval.StartRouteName))
                {
                    lines.Add(string.Format("Origin Path: Grew into a homeland from route \"{0}\".", eval.StartRouteName));
                }

                lines.Add(string.Format("Living Scale: {0} home settlement(s), {1} free colonists, {2:F0} food nutrition, {3} silver.", eval.HomeMapCount, eval.TotalColonists, eval.TotalFoodNutrition, eval.TotalSilver));
                lines.Add(string.Format("Sphere Prosperity: Score {0} (Rank: {1}).", eval.ProsperityScore, eval.RankTitle));
                lines.Add(string.Format("Six-Nation Ties: {0} allied nations, {1} signed treaties, {2} council sessions, {3} liberated cities.", eval.AlliedNations, eval.SignedTreaties, eval.CouncilSessions, eval.CitiesLiberated));
                lines.Add(string.Format("Knowledge & Craft: {0} tech pacts, {1} cultural quests, {2} custom orders, {3} chronicle milestones.", eval.TechPacts, eval.QuestsDone, eval.OrdersPlaced, eval.Chronicles));
                lines.Add(string.Format("Exchange & Diplomacy: {0} diplomatic events resolved, {1} caravans summoned, {2} allied aid calls.", eval.DiplomacyEventsResolved, eval.CaravansSummoned, eval.AlliedAidCalled));

                for (int i = 0; i < charterIds.Count; i++)
                {
                    HomeCharterDefinition def = FindCharterById(charterIds[i]);
                    if (def != null)
                    {
                        lines.Add(string.Format(isEarlyDevRun ? "Draft clause {0}: \"{1}\"" : "Enacted Charter Clause {0}: \"{1}\".", i + 1, def.TitleEn));
                    }
                }
            }

            return lines;
        }

        private static int GrantFestivalJoyToColonists()
        {
            ThoughtDef joyDef = DefDatabase<ThoughtDef>.GetNamedSilentFail(FestivalThoughtDefName);
            if (joyDef == null)
            {
                return 0;
            }

            List<Map> maps = Find.Maps;
            if (maps == null)
            {
                return 0;
            }

            int granted = 0;
            for (int m = 0; m < maps.Count; m++)
            {
                Map map = maps[m];
                if (map == null || !map.IsPlayerHome || map.mapPawns == null || map.mapPawns.FreeColonists == null)
                {
                    continue;
                }

                List<Pawn> colonists = map.mapPawns.FreeColonists;
                for (int p = 0; p < colonists.Count; p++)
                {
                    Pawn pawn = colonists[p];
                    if (pawn == null || pawn.Dead)
                    {
                        continue;
                    }

                    if (pawn.needs != null
                        && pawn.needs.mood != null
                        && pawn.needs.mood.thoughts != null
                        && pawn.needs.mood.thoughts.memories != null)
                    {
                        pawn.needs.mood.thoughts.memories.TryGainMemory(joyDef);
                        granted++;
                    }
                }
            }

            return granted;
        }

        private static void SendLiraCelebrationLetter(
            HomeStageEvaluation eval,
            string resolvedName,
            int styleIndex,
            List<string> charterIds,
            bool isEarlyDevRun,
            int moodGrantedCount,
            bool ja)
        {
            if (Find.LetterStack == null)
            {
                return;
            }

            string styleLabel = GetStyleLabel(styleIndex, ja);
            StringBuilder body = new StringBuilder();

            if (ja)
            {
                body.AppendLine(string.Format("リラ・継ぎ手より、共同体「{0}」のみなさんへ。", resolvedName));
                body.AppendLine();
                body.AppendLine(string.Format("第 {0} 日、あなたたちは《この星の家》の到達儀式を執り行い、「{1}」としてこの星に揺るぎない根を下ろしました。", eval.CurrentDay, styleLabel));
                body.AppendLine("星墓の記録者も、鉄樹の守り手も、炉の職人たちも、白冠の学徒も、潮環の航海者も、空標の風読みも、そして還元群の脅威を乗り越えてきた日々の営みも、すべてがこの記念碑に刻まれています。");
                body.AppendLine();
                body.AppendLine("【制定された共同体憲章 3 条】");
                for (int i = 0; i < charterIds.Count; i++)
                {
                    HomeCharterDefinition def = FindCharterById(charterIds[i]);
                    if (def != null)
                    {
                        body.AppendLine(string.Format("・第 {0} 条：{1} — {2}", i + 1, def.TitleJa, def.DescriptionJa));
                    }
                }

                body.AppendLine();
                body.AppendLine(string.Format("到達時の実績：繁栄スコア {0}（{1}）／入植者 {2} 名／同盟 {3} カ国／条約 {4} 件／解放都市 {5}／協働技術 {6} 件。", eval.ProsperityScore, eval.RankTitle, eval.TotalColonists, eval.AlliedNations, eval.SignedTreaties, eval.CitiesLiberated, eval.TechPacts));
                if (moodGrantedCount > 0)
                {
                    body.AppendLine(string.Format("祝祭の喜びが本拠地の入植者 {0} 名に広がっています。", moodGrantedCount));
                }

                if (isEarlyDevRun)
                {
                    body.AppendLine("（開発者モードによる早期宣言として実行されました）");
                }

                body.AppendLine();
                body.AppendLine("惑星を去る必要はありません。この星の家での暮らしは、これからもあなたの思うままに続いていきます。");

                string title = string.Format("《この星の家》到達：{0}", resolvedName);
                Find.LetterStack.ReceiveLetter(title, body.ToString(), LetterDefOf.PositiveEvent);
            }
            else
            {
                body.AppendLine(string.Format("From Lira, the Inheritor, to the people of \"{0}\":", resolvedName));
                body.AppendLine();
                body.AppendLine(string.Format("On Day {0}, you enacted the Home on This World ceremony and established your community as a {1}.", eval.CurrentDay, styleLabel));
                body.AppendLine("The archivists of Starmound, wardens of Irontree, smiths of Forge, scholars of Whitecrown, voyagers of Tidering, and wind-readers of Skymark all witness the enduring hearth you raised beyond the trials of the Reduction Swarm.");
                body.AppendLine();
                body.AppendLine("[ Enacted Three-Clause Community Charter ]");
                for (int i = 0; i < charterIds.Count; i++)
                {
                    HomeCharterDefinition def = FindCharterById(charterIds[i]);
                    if (def != null)
                    {
                        body.AppendLine(string.Format("- Clause {0}: {1} — {2}", i + 1, def.TitleEn, def.DescriptionEn));
                    }
                }

                body.AppendLine();
                body.AppendLine(string.Format("Record at Enactment: Prosperity {0} ({1}), {2} colonists, {3} allied nations, {4} treaties, {5} liberated cities, {6} tech pacts.", eval.ProsperityScore, eval.RankTitle, eval.TotalColonists, eval.AlliedNations, eval.SignedTreaties, eval.CitiesLiberated, eval.TechPacts));
                if (moodGrantedCount > 0)
                {
                    body.AppendLine(string.Format("Festival joy has lifted the spirits of {0} colonist(s).", moodGrantedCount));
                }

                if (isEarlyDevRun)
                {
                    body.AppendLine("(Executed via Developer Mode early declaration preview.)");
                }

                body.AppendLine();
                body.AppendLine("There is no need to leave this planet behind. Your life and stewardship upon this world continue for as long as you wish.");

                string title = string.Format("Home on This World: {0}", resolvedName);
                Find.LetterStack.ReceiveLetter(title, body.ToString(), LetterDefOf.PositiveEvent);
            }
        }

        private static List<string> ExtractValidUniqueCharters(List<string> source)
        {
            List<string> result = new List<string>();
            if (source == null)
            {
                return result;
            }

            for (int i = 0; i < source.Count; i++)
            {
                string id = source[i];
                if (FindCharterById(id) == null)
                {
                    continue;
                }

                if (!ContainsOrdinal(result, id))
                {
                    result.Add(id);
                }
            }

            return result;
        }

        private static void SanitizeCharterIdsInPlace(List<string> list)
        {
            List<string> cleaned = ExtractValidUniqueCharters(list);
            list.Clear();
            for (int i = 0; i < cleaned.Count && i < RequiredCharterCount; i++)
            {
                list.Add(cleaned[i]);
            }
        }

        private static bool ContainsOrdinal(List<string> list, string value)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], value, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }

    public sealed class RimWorld17HomeOnThisWorldWindow : Window
    {
        private const float WindowWidth = 1040f;
        private const float WindowHeight = 680f;

        private static readonly Color PanelBgColor = new Color(0.11f, 0.12f, 0.14f, 0.94f);
        private static readonly Color CardBgColor = new Color(0.15f, 0.17f, 0.20f, 0.96f);
        private static readonly Color CardDoneBgColor = new Color(0.14f, 0.23f, 0.17f, 0.96f);
        private static readonly Color CardNextBgColor = new Color(0.24f, 0.21f, 0.13f, 0.96f);
        private static readonly Color CardSelectedBgColor = new Color(0.18f, 0.26f, 0.22f, 0.96f);
        private static readonly Color MemorialBgColor = new Color(0.13f, 0.12f, 0.09f, 0.98f);

        private static readonly Color BorderSubtleColor = new Color(0.32f, 0.35f, 0.40f, 0.85f);
        private static readonly Color BorderDoneColor = new Color(0.45f, 0.78f, 0.52f, 0.95f);
        private static readonly Color BorderGoldColor = new Color(0.88f, 0.74f, 0.36f, 0.98f);
        private static readonly Color BorderGoldInnerColor = new Color(0.62f, 0.50f, 0.24f, 0.85f);

        private static readonly Color TextGoldColor = new Color(0.96f, 0.85f, 0.48f, 1f);
        private static readonly Color TextDoneColor = new Color(0.62f, 0.92f, 0.68f, 1f);
        private static readonly Color TextMutedColor = new Color(0.74f, 0.77f, 0.82f, 1f);
        private static readonly Color TextWarnColor = new Color(0.95f, 0.66f, 0.40f, 1f);

        private string draftCommunityName;
        private int draftStyleIndex;
        private List<string> draftCharterIds;
        private Vector2 leftScrollPos;
        private Vector2 rightScrollPos;
        private bool draftInitialized;

        public RimWorld17HomeOnThisWorldWindow()
        {
            doCloseX = true;
            resizeable = true;
            draggable = true;
            absorbInputAroundWindow = false;
            closeOnClickedOutside = false;

            draftCommunityName = string.Empty;
            draftStyleIndex = RimWorld17HomeOnThisWorldController.StyleSingleMetropolis;
            draftCharterIds = new List<string>();
            leftScrollPos = Vector2.zero;
            rightScrollPos = Vector2.zero;
            draftInitialized = false;
        }

        public override Vector2 InitialSize
        {
            get { return !summary.Expanded ? WindowUi.Size(650f, 284f) : WindowUi.Size(WindowWidth, WindowHeight); }
        }

        private Vector2 viewportScroll;

        private readonly DashboardSummary summary = new DashboardSummary();

        private string[] SummaryLines(bool ja)
        {
            var ctrl = RimWorld17HomeOnThisWorldController.Current;
            var eval = ctrl == null ? null : ctrl.EvaluateStages();
            string next = "";
            if (eval != null)
                foreach (var stage in eval.Stages)
                    if (!stage.IsCompleted) { next = stage.GetRequirement(ja); break; }
            return new[] { ja ? "《この星の家》" : "A Home on This World",
                eval == null ? "—" : ctrl.CeremonyCompleted ? (ja ? "儀式完了" : "Ceremony complete") :
                    (ja ? "達成 " : "Stages complete ") + eval.CompletedStageCount + " / " + eval.Stages.Length,
                eval == null ? "" : String.Format(ja ? "入植者 {0}名　同盟 {1}国" : "{0} colonists   {1} allies",
                    eval.TotalColonists, eval.AlliedNations), ja ? "条件と儀式" : "Stages & ceremony", next };
        }

        public override void DoWindowContents(Rect inRect)
        {
            summary.Draw(this, inRect, ref viewportScroll, 1004f, 624f, doCloseButton, DrawContents, SummaryLines);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            bool prevWrap = Text.WordWrap;
            Color prevColor = GUI.color;

            try
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                RimWorld17HomeOnThisWorldController ctrl = RimWorld17HomeOnThisWorldController.Current;

                if (ctrl == null)
                {
                    DrawUnavailableState(inRect, ja);
                    return;
                }

                EnsureDraftInitialized(ctrl, ja);

                HomeStageEvaluation eval = ctrl.EvaluateStages();

                float y = inRect.y;

                Rect headerRect = new Rect(inRect.x, y, inRect.width, 44f);
                DrawHeader(headerRect, ctrl, eval, ja);
                y += 48f;

                Rect progressRect = new Rect(inRect.x, y, inRect.width, 120f);
                DrawFiveStageProgress(progressRect, eval, ja);
                y += 128f;

                float bodyHeight = Mathf.Max(200f, inRect.yMax - y);
                float gap = 12f;
                float leftWidth = Mathf.Floor((inRect.width - gap) * 0.48f);
                float rightWidth = inRect.width - gap - leftWidth;

                Rect leftPane = new Rect(inRect.x, y, leftWidth, bodyHeight);
                Rect rightPane = new Rect(inRect.x + leftWidth + gap, y, rightWidth, bodyHeight);

                DrawLeftCharterPane(leftPane, ctrl, eval, ja);
                DrawRightMemorialPane(rightPane, ctrl, eval, ja);
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                Text.WordWrap = prevWrap;
                GUI.color = prevColor;
            }
        }

        private void EnsureDraftInitialized(RimWorld17HomeOnThisWorldController ctrl, bool ja)
        {
            if (draftInitialized && !ctrl.CeremonyCompleted)
            {
                return;
            }

            if (ctrl.CeremonyCompleted)
            {
                draftCommunityName = ctrl.GetResolvedCommunityName(ja);
                draftStyleIndex = ctrl.SettlementStyleIndex;
                draftCharterIds.Clear();
                List<string> saved = ctrl.SelectedCharterIds;
                for (int i = 0; i < saved.Count; i++)
                {
                    draftCharterIds.Add(saved[i]);
                }

                draftInitialized = true;
                return;
            }

            draftCommunityName = ctrl.GetResolvedCommunityName(ja);
            draftStyleIndex = ctrl.SettlementStyleIndex;
            draftCharterIds.Clear();
            List<string> existing = ctrl.SelectedCharterIds;
            for (int i = 0; i < existing.Count; i++)
            {
                draftCharterIds.Add(existing[i]);
            }

            draftInitialized = true;
        }

        private static void DrawUnavailableState(Rect rect, bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = TextMutedColor;
            string message = ja
                ? "ワールドがまだ読み込まれていません。セーブデータ読み込み後に《この星の家》画面を開いてください。"
                : "No active world is loaded yet. Open Home on This World after loading a save.";
            WindowUi.Label(rect.ContractedBy(24f), message);
        }

        private static void DrawHeader(
            Rect rect,
            RimWorld17HomeOnThisWorldController ctrl,
            HomeStageEvaluation eval,
            bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawColoredBorder(rect, ctrl.CeremonyCompleted ? BorderGoldColor : BorderSubtleColor, 1);

            Rect titleRect = new Rect(rect.x + 12f, rect.y + 4f, rect.width * 0.60f - 10f, 36f);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = TextGoldColor;
            string title = ja
                ? "《この星の家》と共同体憲章"
                : "Home on This World — Ceremony & Charter";
            WindowUi.Label(titleRect, title);

            Rect badgeRect = new Rect(rect.xMax - rect.width * 0.38f - 12f, rect.y + 5f, rect.width * 0.38f, 34f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = ctrl.CeremonyCompleted ? TextDoneColor : TextMutedColor;
            string badgeText;
            if (ctrl.CeremonyCompleted)
            {
                badgeText = ja
                    ? string.Format("儀式完了 (第{0}日) ｜ 繁栄 {1} ({2})", ctrl.CompletedDay, eval.ProsperityScore, eval.RankTitle)
                    : string.Format("Enacted (Day {0}) | Score {1} ({2})", ctrl.CompletedDay, eval.ProsperityScore, eval.RankTitle);
            }
            else
            {
                badgeText = ja
                    ? string.Format("進捗 {0}/5 段階 ｜ 繁栄 {1} ({2})", eval.CompletedStageCount, eval.ProsperityScore, eval.RankTitle)
                    : string.Format("Progress {0}/5 Stages | Score {1} ({2})", eval.CompletedStageCount, eval.ProsperityScore, eval.RankTitle);
            }

            WindowUi.Label(badgeRect, badgeText);
        }

        private static void DrawFiveStageProgress(Rect rect, HomeStageEvaluation eval, bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawColoredBorder(rect, BorderSubtleColor, 1);

            if (eval.Stages == null || eval.Stages.Length == 0)
            {
                return;
            }

            int count = eval.Stages.Length;
            float pad = 8f;
            float gap = 8f;
            float cardWidth = (rect.width - pad * 2f - gap * (count - 1)) / count;
            float cardHeight = rect.height - pad * 2f;

            for (int i = 0; i < count; i++)
            {
                HomeStageStatus st = eval.Stages[i];
                bool isNext = !st.IsCompleted && eval.NextStageIndex == i;

                Rect cardRect = new Rect(
                    rect.x + pad + i * (cardWidth + gap),
                    rect.y + pad,
                    cardWidth,
                    cardHeight);

                Color bg = st.IsCompleted
                    ? CardDoneBgColor
                    : (isNext ? CardNextBgColor : CardBgColor);
                Color border = st.IsCompleted
                    ? BorderDoneColor
                    : (isNext ? BorderGoldColor : BorderSubtleColor);

                Widgets.DrawBoxSolid(cardRect, bg);
                DrawColoredBorder(cardRect, border, isNext ? 2 : 1);

                Rect inner = cardRect.ContractedBy(6f);

                Rect topRow = new Rect(inner.x, inner.y, inner.width, 22f);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = st.IsCompleted ? TextDoneColor : (isNext ? TextGoldColor : Color.white);
                WindowUi.Label(new Rect(topRow.x, topRow.y, topRow.width - 48f, topRow.height), st.GetName(ja));

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleRight;
                string tag = st.IsCompleted
                    ? (ja ? "[達成]" : "[Done]")
                    : (isNext ? (ja ? "[目標]" : "[Next]") : (ja ? "[未達]" : "[Lock]"));
                WindowUi.Label(new Rect(topRow.xMax - 44f, topRow.y, 44f, topRow.height), tag);

                Rect reqRect = new Rect(inner.x, inner.y + 24f, inner.width, 40f);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.WordWrap = true;
                GUI.color = TextMutedColor;
                WindowUi.Label(reqRect, st.GetRequirement(ja));

                Rect curRect = new Rect(inner.x, inner.yMax - 24f, inner.width, 24f);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.LowerLeft;
                GUI.color = st.IsCompleted ? TextDoneColor : Color.white;
                WindowUi.Label(curRect, st.GetCurrentValue(ja));
            }
        }

        private void DrawLeftCharterPane(
            Rect rect,
            RimWorld17HomeOnThisWorldController ctrl,
            HomeStageEvaluation eval,
            bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawColoredBorder(rect, BorderSubtleColor, 1);

            Rect inner = rect.ContractedBy(10f);
            float y = inner.y;

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = TextGoldColor;
            WindowUi.Label(new Rect(inner.x, y, inner.width, 24f),
                ja ? "共同体名と憲章（3 条）の制定" : "Community Name & Charter (3 Clauses)");
            y += 26f;

            // 共同体名入力
            Text.Font = GameFont.Tiny;
            GUI.color = TextMutedColor;
            WindowUi.Label(new Rect(inner.x, y, inner.width, 18f),
                ja ? "共同体の名称（記念碑に刻まれます）" : "Community Name (Inscribed on Memorial)");
            y += 19f;

            Rect nameFieldRect = new Rect(inner.x, y, inner.width, 28f);
            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            if (ctrl.CeremonyCompleted)
            {
                Widgets.DrawBoxSolid(nameFieldRect, CardBgColor);
                DrawColoredBorder(nameFieldRect, BorderGoldInnerColor, 1);
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = TextGoldColor;
                WindowUi.Label(nameFieldRect.ContractedBy(6f, 0f), ctrl.GetResolvedCommunityName(ja));
            }
            else
            {
                string edited = Widgets.TextField(nameFieldRect, draftCommunityName);
                draftCommunityName = SavedPlayerText.Draft(draftCommunityName, edited, 48);
            }

            y += 34f;

            // 発展スタイル選択 3 ボタン
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = TextMutedColor;
            WindowUi.Label(new Rect(inner.x, y, inner.width, 18f),
                ja ? "発展スタイル（どの形でも到達できます）" : "Civic Settlement Style (All Paths Eligible)");
            y += 19f;

            float styleGap = 6f;
            float styleBtnW = (inner.width - styleGap * 2f) / 3f;
            for (int s = 0; s < 3; s++)
            {
                Rect btnRect = new Rect(inner.x + s * (styleBtnW + styleGap), y, styleBtnW, 28f);
                bool selected = draftStyleIndex == s;
                Widgets.DrawBoxSolid(btnRect, selected ? CardSelectedBgColor : CardBgColor);
                DrawColoredBorder(btnRect, selected ? BorderGoldColor : BorderSubtleColor, selected ? 2 : 1);

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = selected ? TextGoldColor : Color.white;
                WindowUi.Label(btnRect, RimWorld17HomeOnThisWorldController.GetStyleLabel(s, ja));

                if (!ctrl.CeremonyCompleted && Widgets.ButtonInvisible(btnRect))
                {
                    draftStyleIndex = s;
                }
            }

            y += 32f;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = true;
            GUI.color = TextMutedColor;
            Rect styleDescRect = new Rect(inner.x, y, inner.width, 32f);
            WindowUi.Label(styleDescRect, RimWorld17HomeOnThisWorldController.GetStyleDescription(draftStyleIndex, ja));
            y += 34f;

            // 憲章リスト見出し
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = draftCharterIds.Count == RimWorld17HomeOnThisWorldController.RequiredCharterCount
                ? TextDoneColor
                : TextGoldColor;
            string charterHeader = ja
                ? string.Format("共同体憲章　{0} / 3", draftCharterIds.Count)
                : string.Format("Community Charter   {0} / 3", draftCharterIds.Count);
            WindowUi.Label(new Rect(inner.x, y, inner.width, 20f), charterHeader);
            y += 22f;

            float footerHeight = 64f;
            float scrollHeight = Mathf.Max(80f, inner.yMax - footerHeight - y);
            Rect scrollOuter = new Rect(inner.x, y, inner.width, scrollHeight);

            HomeCharterDefinition[] catalog = RimWorld17HomeOnThisWorldController.GetCharterCatalog();
            float cardH = 42f;
            float cardGap = 8f;
            float contentH = catalog.Length * (cardH + cardGap) + 4f;
            Rect scrollView = new Rect(0f, 0f, scrollOuter.width - 16f, contentH);

            WindowUi.BeginScrollView(scrollOuter, ref leftScrollPos, scrollView);
            try
            {
                for (int i = 0; i < catalog.Length; i++)
                {
                    HomeCharterDefinition option = catalog[i];
                    bool isSelected = ContainsCharter(draftCharterIds, option.Id);
                    Rect itemRect = new Rect(0f, i * (cardH + cardGap), scrollView.width, cardH);

                    Widgets.DrawBoxSolid(itemRect, isSelected ? CardSelectedBgColor : CardBgColor);
                    DrawColoredBorder(itemRect, isSelected ? BorderDoneColor : BorderSubtleColor, isSelected ? 2 : 1);

                    Rect checkRect = new Rect(itemRect.x + 8f, itemRect.y + 6f, 28f, 22f);
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = isSelected ? TextDoneColor : TextMutedColor;
                    WindowUi.Label(checkRect, isSelected ? "[✓]" : "[ ]");

                    Rect titleR = new Rect(itemRect.x + 38f, itemRect.y + 11f, itemRect.width - 46f, 20f);
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    GUI.color = isSelected ? TextGoldColor : Color.white;
                    WindowUi.Label(titleR, option.GetTitle(ja));

                    TooltipHandler.TipRegion(itemRect, option.GetDescription(ja));

                    if (!ctrl.CeremonyCompleted && Widgets.ButtonInvisible(itemRect))
                    {
                        ToggleDraftCharter(option.Id, ja);
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }

            // 下部実行ボタンエリア
            Rect footerRect = new Rect(inner.x, inner.yMax - footerHeight + 6f, inner.width, footerHeight - 6f);
            DrawCeremonyActionFooter(footerRect, ctrl, eval, ja);
        }

        private void ToggleDraftCharter(string charterId, bool ja)
        {
            int existingIndex = -1;
            for (int i = 0; i < draftCharterIds.Count; i++)
            {
                if (string.Equals(draftCharterIds[i], charterId, StringComparison.Ordinal))
                {
                    existingIndex = i;
                    break;
                }
            }

            if (existingIndex >= 0)
            {
                draftCharterIds.RemoveAt(existingIndex);
                return;
            }

            if (draftCharterIds.Count >= RimWorld17HomeOnThisWorldController.RequiredCharterCount)
            {
                string msg = ja
                    ? "憲章は 3 条まで選択できます。別の条項を選ぶには、先に 1 条解除してください。"
                    : "You may select up to 3 clauses. Deselect one clause before choosing another.";
                Messages.Message(msg, MessageTypeDefOf.RejectInput, false);
                return;
            }

            draftCharterIds.Add(charterId);
        }

        private void DrawCeremonyActionFooter(
            Rect rect,
            RimWorld17HomeOnThisWorldController ctrl,
            HomeStageEvaluation eval,
            bool ja)
        {
            Rect hintRect = new Rect(rect.x, rect.y, rect.width, 20f);
            Rect buttonRect = new Rect(rect.x, rect.y + 22f, rect.width, 34f);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;

            if (ctrl.CeremonyCompleted)
            {
                GUI.color = TextDoneColor;
                WindowUi.Label(hintRect,
                    ja ? "憲章と記念碑が刻銘されました。このまま永遠に運営を続けられます。"
                       : "Charter and memorial inscribed. You may continue playing indefinitely.");

                Widgets.DrawBoxSolid(buttonRect, CardDoneBgColor);
                DrawColoredBorder(buttonRect, BorderDoneColor, 1);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = TextDoneColor;
                WindowUi.Label(buttonRect,
                    ja ? string.Format("《この星の家》儀式完了（第 {0} 日制定）", ctrl.CompletedDay)
                       : string.Format("Ceremony Enacted (Day {0})", ctrl.CompletedDay));
                return;
            }

            string checkedName;
            bool hasName = SavedPlayerText.TryRequired(draftCommunityName, 48, out checkedName);
            bool hasCharters = draftCharterIds.Count == RimWorld17HomeOnThisWorldController.RequiredCharterCount;
            bool devEarlyAllowed = !eval.IsStage5Reached && Prefs.DevMode;
            bool canEnact = hasName && hasCharters && (eval.IsStage5Reached || devEarlyAllowed);

            string hintText;
            if (!hasName)
            {
                GUI.color = TextWarnColor;
                hintText = ja ? "共同体名を入力してください。" : "Enter a community name.";
            }
            else if (!hasCharters)
            {
                GUI.color = TextWarnColor;
                int remain = RimWorld17HomeOnThisWorldController.RequiredCharterCount - draftCharterIds.Count;
                hintText = ja
                    ? string.Format("あと {0} 条の憲章を選択してください。", remain)
                    : string.Format("Select {0} more charter clause(s).", remain);
            }
            else if (!eval.IsStage5Reached && !Prefs.DevMode)
            {
                GUI.color = TextWarnColor;
                hintText = ja
                    ? "第 5 段階「定住圏の確立」を満たすと正式執行できます。"
                    : "Reach Stage 5 (Homeland Established) to enact the ceremony.";
            }
            else if (devEarlyAllowed)
            {
                GUI.color = TextGoldColor;
                hintText = ja
                    ? "DevMode 有効：未到達段階ですが早期宣言（プレビュー）を実行できます。"
                    : "DevMode active: You may run an early preview declaration.";
            }
            else
            {
                GUI.color = TextDoneColor;
                hintText = ja
                    ? "準備完了！儀式を終えたあとも惑星を去らず暮らしを続けられます。"
                    : "Ready! Your colony continues onward on this world after the ceremony.";
            }

            WindowUi.Label(hintRect, hintText);

            string buttonLabel;
            if (devEarlyAllowed)
            {
                buttonLabel = ja
                    ? "[Dev] 《この星の家》憲章案を試覧（保存なし）"
                    : "[Dev] Preview charter without saving";
            }
            else
            {
                buttonLabel = ja
                    ? "《この星の家》到達儀式を執り行う"
                    : "Enact Home on This World Ceremony";
            }

            if (canEnact)
            {
                GUI.color = Color.white;
                if (WindowUi.ButtonText(buttonRect, buttonLabel))
                {
                    string statusMessage;
                    bool ok = ctrl.EnactHomelandCeremonyWithFeedback(
                        draftCommunityName,
                        draftStyleIndex,
                        draftCharterIds,
                        devEarlyAllowed,
                        out statusMessage);

                    if (devEarlyAllowed && !ok && Find.WindowStack != null)
                    {
                        Find.WindowStack.Add(new Dialog_MessageBox(statusMessage));
                        return;
                    }
                    Messages.Message(
                        statusMessage,
                        ok ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput,
                        false);

                    if (ok)
                    {
                        draftInitialized = false;
                    }
                }
            }
            else
            {
                Widgets.DrawBoxSolid(buttonRect, CardBgColor);
                DrawColoredBorder(buttonRect, BorderSubtleColor, 1);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = TextMutedColor;
                WindowUi.Label(buttonRect, buttonLabel);
            }
        }

        private void DrawRightMemorialPane(
            Rect rect,
            RimWorld17HomeOnThisWorldController ctrl,
            HomeStageEvaluation eval,
            bool ja)
        {
            if (ctrl.CeremonyCompleted)
            {
                DrawCompletedMemorialPlaque(rect, ctrl, ja);
            }
            else
            {
                DrawPreCeremonyGuidePane(rect, eval, ja);
            }
        }

        private void DrawPreCeremonyGuidePane(Rect rect, HomeStageEvaluation eval, bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawColoredBorder(rect, BorderSubtleColor, 1);

            Rect inner = rect.ContractedBy(10f);
            float y = inner.y;

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = TextGoldColor;
            WindowUi.Label(new Rect(inner.x, y, inner.width, 24f),
                ja ? "現在の拠点実績と《この星の家》到達ガイド" : "Current Record & Path to Home on This World");
            y += 28f;

            Rect scrollOuter = new Rect(inner.x, y, inner.width, Mathf.Max(100f, inner.yMax - y));
            float contentHeight = 520f;
            Rect scrollView = new Rect(0f, 0f, scrollOuter.width - 16f, contentHeight);

            WindowUi.BeginScrollView(scrollOuter, ref rightScrollPos, scrollView);
            try
            {
                float cy = 0f;
                float w = scrollView.width;

                // 拠点実績サマリー
                Rect summaryBox = new Rect(0f, cy, w, 178f);
                Widgets.DrawBoxSolid(summaryBox, CardBgColor);
                DrawColoredBorder(summaryBox, BorderSubtleColor, 1);

                Rect sIn = summaryBox.ContractedBy(8f);
                float sy = sIn.y;

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                WindowUi.Label(new Rect(sIn.x, sy, sIn.width, 22f),
                    ja ? "拠点・継承圏の実測サマリー" : "Live Colony & Sphere Metrics");
                sy += 24f;

                float halfW = (sIn.width - 8f) * 0.5f;
                DrawMetricRow(new Rect(sIn.x, sy, halfW, 20f), ja ? "経過日数" : "Current Day", string.Format("{0}", eval.CurrentDay));
                DrawMetricRow(new Rect(sIn.x + halfW + 8f, sy, halfW, 20f), ja ? "繁栄スコア" : "Prosperity", string.Format("{0} ({1})", eval.ProsperityScore, eval.RankTitle));
                sy += 22f;

                DrawMetricRow(new Rect(sIn.x, sy, halfW, 20f), ja ? "本拠地 / 入植者" : "Homes / Colonists", string.Format("{0} / {1}", eval.HomeMapCount, eval.TotalColonists));
                DrawMetricRow(new Rect(sIn.x + halfW + 8f, sy, halfW, 20f), ja ? "食料栄養 / シルバー" : "Food / Silver", string.Format("{0:F0} / {1}", eval.TotalFoodNutrition, eval.TotalSilver));
                sy += 22f;

                DrawMetricRow(new Rect(sIn.x, sy, halfW, 20f), ja ? "同盟国 / 解放都市" : "Allies / Cities", string.Format("{0} / {1}", eval.AlliedNations, eval.CitiesLiberated));
                DrawMetricRow(new Rect(sIn.x + halfW + 8f, sy, halfW, 20f), ja ? "締結条約 / 評議会" : "Treaties / Councils", string.Format("{0} / {1}", eval.SignedTreaties, eval.CouncilSessions));
                sy += 22f;

                DrawMetricRow(new Rect(sIn.x, sy, halfW, 20f), ja ? "協働技術 / 年代記" : "Tech Pacts / Chronicles", string.Format("{0} / {1}", eval.TechPacts, eval.Chronicles));
                DrawMetricRow(new Rect(sIn.x + halfW + 8f, sy, halfW, 20f), ja ? "文化依頼 / 特注発注" : "Quests / Orders", string.Format("{0} / {1}", eval.QuestsDone, eval.OrdersPlaced));
                sy += 22f;

                DrawMetricRow(new Rect(sIn.x, sy, halfW, 20f), ja ? "外交事案解決" : "Diplomacy Resolved", string.Format("{0}", eval.DiplomacyEventsResolved));
                DrawMetricRow(new Rect(sIn.x + halfW + 8f, sy, halfW, 20f), ja ? "キャラバン / 同盟援軍" : "Caravans / Aid", string.Format("{0} / {1}", eval.CaravansSummoned, eval.AlliedAidCalled));

                cy += 188f;

                // 第5段階 到達経路ガイド
                Rect pathBox = new Rect(0f, cy, w, 224f);
                Widgets.DrawBoxSolid(pathBox, CardBgColor);
                DrawColoredBorder(pathBox, eval.IsStage5Reached ? BorderDoneColor : BorderGoldInnerColor, 1);

                Rect pIn = pathBox.ContractedBy(8f);
                float py = pIn.y;

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = eval.IsStage5Reached ? TextDoneColor : TextGoldColor;
                WindowUi.Label(new Rect(pIn.x, py, pIn.width, 22f),
                    eval.IsStage5Reached
                        ? (ja ? "《この星の家》到達条件を満たしています！" : "You meet the requirements for Home on This World!")
                        : (ja ? "《この星の家》まであと何が必要か（3 経路いずれかで到達）" : "What Is Needed for Home on This World (Any 1 of 3 Paths)"));
                py += 26f;

                bool pathScoreDone = eval.ProsperityScore >= 600;
                string pathScoreDetail = ja
                    ? string.Format("経路 A（繁栄達成）：繁栄スコア 600 以上 — 現在 {0}（あと {1}）", eval.ProsperityScore, Mathf.Max(0, 600 - eval.ProsperityScore))
                    : string.Format("Path A (Prosperity): Score 600+ — Now {0} ({1} remaining)", eval.ProsperityScore, Mathf.Max(0, 600 - eval.ProsperityScore));
                DrawPathRow(new Rect(pIn.x, py, pIn.width, 46f), pathScoreDone, pathScoreDetail, Mathf.Clamp01(eval.ProsperityScore / 600f));
                py += 52f;

                bool pathMetroDone = eval.TotalColonists >= 10 && eval.AlliedNations >= 3;
                string pathMetroDetail = ja
                    ? string.Format("経路 B（単一大都市）：入植者 10 名以上({0}/10) ＆ 同盟 3 カ国以上({1}/3)", eval.TotalColonists, eval.AlliedNations)
                    : string.Format("Path B (Single Metropolis): 10+ Colonists ({0}/10) & 3+ Allies ({1}/3)", eval.TotalColonists, eval.AlliedNations);
                float metroPct = 0.5f * Mathf.Clamp01(eval.TotalColonists / 10f) + 0.5f * Mathf.Clamp01(eval.AlliedNations / 3f);
                DrawPathRow(new Rect(pIn.x, py, pIn.width, 46f), pathMetroDone, pathMetroDetail, metroPct);
                py += 52f;

                bool pathFedDone = eval.HomeMapCount >= 2 && eval.SignedTreaties >= 3 && eval.TechPacts >= 2;
                string pathFedDetail = ja
                    ? string.Format("経路 C（多拠点連合）：2 拠点以上({0}/2) ＆ 条約 3 件以上({1}/3) ＆ 協働技術 2 件以上({2}/2)", eval.HomeMapCount, eval.SignedTreaties, eval.TechPacts)
                    : string.Format("Path C (Multi-Colony): 2+ Homes ({0}/2), 3+ Treaties ({1}/3), 2+ Tech Pacts ({2}/2)", eval.HomeMapCount, eval.SignedTreaties, eval.TechPacts);
                float fedPct = (Mathf.Clamp01(eval.HomeMapCount / 2f) + Mathf.Clamp01(eval.SignedTreaties / 3f) + Mathf.Clamp01(eval.TechPacts / 2f)) / 3f;
                DrawPathRow(new Rect(pIn.x, py, pIn.width, 46f), pathFedDone, pathFedDetail, fedPct);

                cy += 234f;

                // リラの言葉（プレビュー）
                Rect quoteBox = new Rect(0f, cy, w, 88f);
                Widgets.DrawBoxSolid(quoteBox, MemorialBgColor);
                DrawColoredBorder(quoteBox, BorderGoldInnerColor, 1);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;
                Text.WordWrap = true;
                GUI.color = TextGoldColor;
                string previewNote = ja
                    ? "儀式を執り行っても惑星脱出やリセットは起きません。左ペインで共同体名と憲章 3 条を定めれば、あなたの拠点の歩みを刻む記念碑プレートが完成します。"
                    : "Enacting the ceremony does not end or reset your save. Choose your community name and three charter clauses on the left to inscribe your lasting memorial plaque.";
                WindowUi.Label(quoteBox.ContractedBy(10f), previewNote);
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawCompletedMemorialPlaque(Rect rect, RimWorld17HomeOnThisWorldController ctrl, bool ja)
        {
            Widgets.DrawBoxSolid(rect, MemorialBgColor);
            DrawColoredBorder(rect, BorderGoldColor, 2);
            DrawColoredBorder(rect.ContractedBy(4f), BorderGoldInnerColor, 1);

            Rect inner = rect.ContractedBy(14f);
            float footerH = 66f;
            Rect scrollOuter = new Rect(inner.x, inner.y, inner.width, Mathf.Max(120f, inner.height - footerH));

            List<string> charterIds = ctrl.SelectedCharterIds;
            List<string> logs = ctrl.MemorialLogEntries;

            float viewW = scrollOuter.width - 16f;
            Text.Font = GameFont.Tiny;
            Text.WordWrap = true;
            float logsTotalHeight = 0f;
            for (int i = 0; i < logs.Count; i++)
            {
                string measureEntry = "• " + logs[i];
                logsTotalHeight += Mathf.Max(20f, Text.CalcHeight(measureEntry, viewW - 8f) + 4f);
            }

            float estimatedHeight = 140f + charterIds.Count * 46f + 132f + logsTotalHeight + 24f;
            Rect scrollView = new Rect(0f, 0f, viewW, Mathf.Max(scrollOuter.height, estimatedHeight));

            WindowUi.BeginScrollView(scrollOuter, ref rightScrollPos, scrollView);
            try
            {
                float cy = 0f;

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = TextMutedColor;
                WindowUi.Label(new Rect(0f, cy, viewW, 18f),
                    ja ? "— 継承圏・到達記念碑プレート —" : "— Inheritance Sphere Memorial Plaque —");
                cy += 20f;

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = TextGoldColor;
                WindowUi.Label(new Rect(0f, cy, viewW, 34f), ctrl.GetResolvedCommunityName(ja));
                cy += 34f;

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = TextDoneColor;
                string metaLine = ja
                    ? string.Format("第 {0} 日制定 ｜ {1}", ctrl.CompletedDay, RimWorld17HomeOnThisWorldController.GetStyleLabel(ctrl.SettlementStyleIndex, true))
                    : string.Format("Enacted Day {0} | {1}", ctrl.CompletedDay, RimWorld17HomeOnThisWorldController.GetStyleLabel(ctrl.SettlementStyleIndex, false));
                WindowUi.Label(new Rect(0f, cy, viewW, 20f), metaLine);
                cy += 26f;

                // 区切り線
                Widgets.DrawBoxSolid(new Rect(12f, cy, viewW - 24f, 1f), BorderGoldInnerColor);
                cy += 10f;

                // 憲章 3 条
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = TextGoldColor;
                WindowUi.Label(new Rect(0f, cy, viewW, 22f),
                    ja ? "制定された共同体憲章（3 条）" : "Enacted Community Charter (3 Clauses)");
                cy += 24f;

                for (int i = 0; i < charterIds.Count; i++)
                {
                    HomeCharterDefinition def = RimWorld17HomeOnThisWorldController.FindCharterById(charterIds[i]);
                    if (def == null)
                    {
                        continue;
                    }

                    Rect clauseRect = new Rect(0f, cy, viewW, 42f);
                    Widgets.DrawBoxSolid(clauseRect, CardBgColor);
                    DrawColoredBorder(clauseRect, BorderGoldInnerColor, 1);

                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.UpperLeft;
                    Text.WordWrap = true;
                    GUI.color = TextGoldColor;
                    WindowUi.Label(new Rect(clauseRect.x + 8f, clauseRect.y + 4f, clauseRect.width - 16f, 18f),
                        string.Format("{0}. {1}", i + 1, def.GetTitle(ja)));

                    GUI.color = TextMutedColor;
                    WindowUi.Label(new Rect(clauseRect.x + 8f, clauseRect.y + 21f, clauseRect.width - 16f, 18f),
                        def.GetDescription(ja));
                    cy += 46f;
                }

                cy += 6f;

                // リラ・継ぎ手の碑文
                Rect liraBox = new Rect(0f, cy, viewW, 88f);
                Widgets.DrawBoxSolid(liraBox, new Color(0.18f, 0.16f, 0.11f, 0.95f));
                DrawColoredBorder(liraBox, BorderGoldColor, 1);

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;
                Text.WordWrap = true;
                GUI.color = TextGoldColor;
                WindowUi.Label(liraBox.ContractedBy(8f), RimWorld17HomeOnThisWorldController.GetLiraInscription(ja));
                cy += 98f;

                // 歴史ハイライト年表
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = TextGoldColor;
                WindowUi.Label(new Rect(0f, cy, viewW, 22f),
                    ja ? "拠点の歴史ハイライト年表" : "Historical Chronicle Highlights");
                cy += 24f;

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.WordWrap = true;
                GUI.color = Color.white;

                for (int i = 0; i < logs.Count; i++)
                {
                    string entry = "• " + logs[i];
                    float h = Mathf.Max(20f, Text.CalcHeight(entry, viewW - 8f) + 4f);
                    WindowUi.Label(new Rect(4f, cy, viewW - 8f, h), entry);
                    cy += h;
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }

            // 下部フッター：コピーボタン＋継続メッセージ
            Rect footerRect = new Rect(inner.x, inner.yMax - footerH + 6f, inner.width, footerH - 6f);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = TextDoneColor;
            WindowUi.Label(new Rect(footerRect.x, footerRect.y, footerRect.width, 20f),
                ja ? "この星での暮らしはこれからも続きます。" : "Life upon this world continues onward from here.");

            Rect copyBtnRect = new Rect(footerRect.x, footerRect.y + 24f, footerRect.width, 32f);
            GUI.color = Color.white;
            string copyLabel = ja ? "記念碑テキストをコピー" : "Copy Memorial Text";
            if (WindowUi.ButtonText(copyBtnRect, copyLabel))
            {
                GUIUtility.systemCopyBuffer = ctrl.BuildMemorialClipboardText(ja);
                Messages.Message(
                    ja ? "記念碑プレートのテキストをクリップボードへコピーしました。" : "Copied memorial plaque text to clipboard.",
                    MessageTypeDefOf.PositiveEvent,
                    false);
            }
        }

        private static void DrawMetricRow(Rect rect, string label, string value)
        {
            Text.Font = GameFont.Tiny;
            Text.WordWrap = false;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = TextMutedColor;
            WindowUi.Label(new Rect(rect.x, rect.y, rect.width * 0.56f, rect.height), label);

            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = Color.white;
            WindowUi.Label(new Rect(rect.x + rect.width * 0.56f, rect.y, rect.width * 0.44f, rect.height), value);
        }

        private static void DrawPathRow(Rect rect, bool completed, string label, float progress)
        {
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = true;
            GUI.color = completed ? TextDoneColor : Color.white;
            string prefix = completed ? "[✓] " : "[ ] ";
            WindowUi.Label(new Rect(rect.x, rect.y, rect.width, 28f), prefix + label);

            Rect barBg = new Rect(rect.x, rect.y + 30f, rect.width, 10f);
            Widgets.DrawBoxSolid(barBg, new Color(0.08f, 0.09f, 0.11f, 1f));
            Rect barFill = new Rect(barBg.x + 1f, barBg.y + 1f, Mathf.Max(0f, (barBg.width - 2f) * Mathf.Clamp01(progress)), barBg.height - 2f);
            Widgets.DrawBoxSolid(barFill, completed ? BorderDoneColor : BorderGoldColor);
        }

        private static void DrawColoredBorder(Rect rect, Color color, int thickness)
        {
            Color prev = GUI.color;
            GUI.color = color;
            Widgets.DrawBox(rect, thickness);
            GUI.color = prev;
        }

        private static bool ContainsCharter(List<string> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], id, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}