using Inheritance.Core;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using Verse;
using RimWorld;
using RimWorld.Planet;

namespace Inheritance.World
{
    public sealed class GazetteIssueRecord : IExposable
    {
        public int issueNumber;
        public int publishedDay;
        public bool isExtraEdition;
        public string seasonLabelJa;
        public string seasonLabelEn;
        public string headlineJa;
        public string headlineEn;
        public string leadArticleJa;
        public string leadArticleEn;
        public string nationsColumnJa;
        public string nationsColumnEn;
        public string swarmColumnJa;
        public string swarmColumnEn;
        public string marketColumnJa;
        public string marketColumnEn;
        public bool customAiOverrideApplied;
        public string featureKey = "";
        public string bulletinKey = "";

        public GazetteIssueRecord()
        {
            seasonLabelJa = string.Empty;
            seasonLabelEn = string.Empty;
            headlineJa = string.Empty;
            headlineEn = string.Empty;
            leadArticleJa = string.Empty;
            leadArticleEn = string.Empty;
            nationsColumnJa = string.Empty;
            nationsColumnEn = string.Empty;
            swarmColumnJa = string.Empty;
            swarmColumnEn = string.Empty;
            marketColumnJa = string.Empty;
            marketColumnEn = string.Empty;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref featureKey, "INH_Gazette_FeatureKey", "");
            Scribe_Values.Look(ref bulletinKey, "INH_Gazette_BulletinKey", "");
            Scribe_Values.Look(ref issueNumber, "INH_Gazette_IssueNumber", 0);
            Scribe_Values.Look(ref publishedDay, "INH_Gazette_PublishedDay", 0);
            Scribe_Values.Look(ref isExtraEdition, "INH_Gazette_IsExtraEdition", false);
            Scribe_Values.Look(ref seasonLabelJa, "INH_Gazette_SeasonLabelJa", string.Empty);
            Scribe_Values.Look(ref seasonLabelEn, "INH_Gazette_SeasonLabelEn", string.Empty);
            Scribe_Values.Look(ref headlineJa, "INH_Gazette_HeadlineJa", string.Empty);
            Scribe_Values.Look(ref headlineEn, "INH_Gazette_HeadlineEn", string.Empty);
            Scribe_Values.Look(ref leadArticleJa, "INH_Gazette_LeadArticleJa", string.Empty);
            Scribe_Values.Look(ref leadArticleEn, "INH_Gazette_LeadArticleEn", string.Empty);
            Scribe_Values.Look(ref nationsColumnJa, "INH_Gazette_NationsColumnJa", string.Empty);
            Scribe_Values.Look(ref nationsColumnEn, "INH_Gazette_NationsColumnEn", string.Empty);
            Scribe_Values.Look(ref swarmColumnJa, "INH_Gazette_SwarmColumnJa", string.Empty);
            Scribe_Values.Look(ref swarmColumnEn, "INH_Gazette_SwarmColumnEn", string.Empty);
            Scribe_Values.Look(ref marketColumnJa, "INH_Gazette_MarketColumnJa", string.Empty);
            Scribe_Values.Look(ref marketColumnEn, "INH_Gazette_MarketColumnEn", string.Empty);
            Scribe_Values.Look(ref customAiOverrideApplied, "INH_Gazette_CustomAiOverride", false);
        }

        public string GetSeasonLabel(bool ja)
        {
            return ja ? (seasonLabelJa != null ? seasonLabelJa : string.Empty) : (seasonLabelEn != null ? seasonLabelEn : string.Empty);
        }

        public string GetHeadline(bool ja)
        {
            return ja ? (headlineJa != null ? headlineJa : string.Empty) : (headlineEn != null ? headlineEn : string.Empty);
        }

        public string GetLeadArticle(bool ja)
        {
            return ja ? (leadArticleJa != null ? leadArticleJa : string.Empty) : (leadArticleEn != null ? leadArticleEn : string.Empty);
        }

        public string GetNationsColumn(bool ja)
        {
            string column = (ja ? nationsColumnJa : nationsColumnEn) ?? "";
            string notes = GetCultureNotes(ja);
            if (notes.Length != 0) column += "\n\n" + notes;
            string template = ReviewedContent.Text(featureKey);
            if (template.Length == 0) return column;
            string[] parts = featureKey.Split('_');
            if (parts.Length != 4) return column;
            int index = Array.IndexOf(RimWorld17FestivalCalendarAndPlannerController.Names, parts[2]);
            if (index < 0) return column;
            string[] cultures = RimWorld17FestivalCalendarAndPlannerController.Keys;
            string nation = RimWorld17WorldAtlasAndSafetyController.GetNationName(cultures[index], ja);
            string location = parts[3] == "Diplomacy" ?
                RimWorld17WorldAtlasAndSafetyController.GetNationName(cultures[(index + 1) % 6], ja) :
                RimWorld17WorldAtlasAndSafetyController.GetCapitalName(cultures[index], ja);
            return column + (ja ? "\n\n【文化特集】\n" : "\n\n[Culture feature]\n") +
                template.Replace("{0}", GetSeasonLabel(ja)).Replace("{1}", nation).Replace("{2}", location);
        }

        public string GetSwarmColumn(bool ja)
        {
            string column = (ja ? swarmColumnJa : swarmColumnEn) ?? "";
            if (string.IsNullOrEmpty(bulletinKey)) return column;
            string title = ReviewedContent.Text(bulletinKey + "Title");
            string body = ReviewedContent.Text(bulletinKey + "Text");
            return title.Length == 0 || body.Length == 0 ? column : title + "\n" + body + "\n\n" + column;
        }

        public string GetCultureNotes(bool ja)
        {
            return ReviewedContent.Lore("Flavor", issueNumber - 1, ja ? "【文化コラム】" : "[Culture]");
        }

        public string GetMarketNotes(bool ja)
        {
            int index = issueNumber - 1;
            string trade = ReviewedContent.Lore("Trade", index, ja ? "【市況メモ】" : "[Market notes]");
            string diplo = ReviewedContent.Lore("Diplo", index, ja ? "【外交短信】" : "[Diplomatic dispatch]");
            return trade.Length == 0 || diplo.Length == 0 ? trade + diplo : trade + "\n\n" + diplo;
        }

        public string GetMarketColumn(bool ja)
        {
            string column = (ja ? marketColumnJa : marketColumnEn) ?? "";
            string notes = GetMarketNotes(ja);
            return notes.Length == 0 ? column : column + "\n\n" + notes;
        }
    }

    public sealed class RimWorld17SphereGazetteController : WorldComponent
    {
        private const int MaxStoredIssues = 24;
        private const int PublishIntervalDays = 5;
        private const int CheckIntervalTicks = 1500;

        private List<GazetteIssueRecord> issues;
        private int nextIssueNumber;
        private int lastPublishedDay;
        private int tickAccumulator;
        private int lastExtraDay = -1;
        private int reportedThreat = -1;
        private int reportedLiberations;
        private List<string> printed = new List<string>();
        private bool publishing;
        public int PrintedCount { get { return printed == null ? 0 : printed.Count; } }
        private static readonly string[] Topics = { "Diplomacy", "War", "Economy", "Festival",
            "Artisan", "Recovery", "SeasonalHarvest", "SeasonalRoad" };

        private struct NationDisplayMeta
        {
            public string[] CandidateKeys;
            public string NameJa;
            public string NameEn;
            public string PolityJa;
            public string PolityEn;
            public string SeatJa;
            public string SeatEn;

            public NationDisplayMeta(
                string[] candidateKeys,
                string nameJa,
                string nameEn,
                string polityJa,
                string polityEn,
                string seatJa,
                string seatEn)
            {
                CandidateKeys = candidateKeys;
                NameJa = nameJa;
                NameEn = nameEn;
                PolityJa = polityJa;
                PolityEn = polityEn;
                SeatJa = seatJa;
                SeatEn = seatEn;
            }
        }

        private static readonly NationDisplayMeta[] SixNations = new NationDisplayMeta[]
        {
            new NationDisplayMeta(
                new string[] { "starmound", "StarTomb", "star_tomb", "SteleCouncil", "stele_council", "星墓" },
                "星墓", "Starmound",
                "碑原評議会", "Stelefield Council",
                "第一碑庭", "First Stele Court"),
            new NationDisplayMeta(
                new string[] { "irontree", "Ironwood", "ironwood", "IronTree", "iron_tree", "RootSea", "鉄樹" },
                "鉄樹", "Irontree",
                "根海共同体", "Rootsea Commonwealth",
                "万根の庭", "Garden of Ten Thousand Roots"),
            new NationDisplayMeta(
                new string[] { "forge", "Hearth", "hearth", "Furnace", "furnace", "炉" },
                "炉", "Forge",
                "炉路氏族連盟", "Forgeroad Clan League",
                "千炉環", "Thousand-Hearth Ring"),
            new NationDisplayMeta(
                new string[] { "Whitecrown", "whitecrown", "WhiteCrown", "white_crown", "白冠" },
                "白冠", "Whitecrown",
                "白冠諸侯盟約", "Whitecrown Compact",
                "白冠の座", "Seat of Whitecrown"),
            new NationDisplayMeta(
                new string[] { "tidering", "TideRing", "tide_ring", "TideBalance", "潮環" },
                "潮環", "Tidering",
                "潮衡水務連邦", "Tidebalance Hydro-Federation",
                "分水の都", "City of Divided Waters"),
            new NationDisplayMeta(
                new string[] { "skymark", "Skybeacon", "skybeacon", "SkyBeacon", "sky_beacon", "Farbeacon", "空標" },
                "空標", "Skymark",
                "遠標観測同盟", "Farbeacon Observatory League",
                "灯群台", "Lantern Array")
        };

        public static RimWorld17SphereGazetteController Current
        {
            get
            {
                var active = Find.World;
                return active == null ? null : active.GetComponent<RimWorld17SphereGazetteController>();
            }
        }

        public IList<GazetteIssueRecord> Issues
        {
            get
            {
                if (issues == null)
                {
                    issues = new List<GazetteIssueRecord>();
                }
                return issues;
            }
        }

        public GazetteIssueRecord LatestIssue
        {
            get
            {
                if (issues == null || issues.Count == 0)
                {
                    return null;
                }
                return issues[0];
            }
        }

        public RimWorld17SphereGazetteController(RimWorld.Planet.World world)
            : base(world)
        {
            issues = new List<GazetteIssueRecord>();
            nextIssueNumber = 1;
            lastPublishedDay = -PublishIntervalDays;
            tickAccumulator = 0;
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            if (issues == null)
            {
                issues = new List<GazetteIssueRecord>();
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastExtraDay, "INH_Gazette_LastExtraDay", -1);
            Scribe_Values.Look(ref reportedThreat, "INH_Gazette_ReportedThreat", -1);
            Scribe_Values.Look(ref reportedLiberations, "INH_Gazette_ReportedLiberations", 0);
            Scribe_Collections.Look(ref printed, "INH_Gazette_PrintedFeatures", LookMode.Value);
            if (printed == null) printed = new List<string>();
            Scribe_Values.Look(ref nextIssueNumber, "INH_Gazette_NextIssueNumber", 1);
            Scribe_Values.Look(ref lastPublishedDay, "INH_Gazette_LastPublishedDay", -PublishIntervalDays);
            Scribe_Values.Look(ref tickAccumulator, "INH_Gazette_TickAccumulator", 0);
            Scribe_Collections.Look(ref issues, "INH_Gazette_Issues", LookMode.Deep);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (issues == null)
                {
                    issues = new List<GazetteIssueRecord>();
                }
                issues.RemoveAll(delegate(GazetteIssueRecord issue) { return issue == null; });
                nextIssueNumber = Math.Max(1, nextIssueNumber);
                foreach (GazetteIssueRecord issue in issues)
                {
                    if (issue.issueNumber >= nextIssueNumber)
                        nextIssueNumber = issue.issueNumber == int.MaxValue ? int.MaxValue : issue.issueNumber + 1;
                    if (issue.isExtraEdition) lastExtraDay = Math.Max(lastExtraDay, issue.publishedDay);
                    else lastPublishedDay = Math.Max(lastPublishedDay, issue.publishedDay);
                }
                if (issues.Count > MaxStoredIssues) issues.RemoveRange(MaxStoredIssues, issues.Count - MaxStoredIssues);
                if (tickAccumulator < 0 || tickAccumulator >= CheckIntervalTicks) tickAccumulator = 0;
            }
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            if (Find.World != world || Scribe.mode != LoadSaveMode.Inactive || publishing) return;

            tickAccumulator++;
            if (tickAccumulator < CheckIntervalTicks)
            {
                return;
            }
            tickAccumulator = 0;

            int currentDay = ResolveCurrentDay();
            if (issues == null)
            {
                issues = new List<GazetteIssueRecord>();
            }

            var defense = RimWorld17CityDefenseAndLiberationController.Current;
            int points = CurrentThreat();
            bool liberation = defense != null && defense.CitiesLiberatedCount > reportedLiberations;
            if (points >= 0 && (reportedThreat < 0 || points < reportedThreat)) reportedThreat = points;
            if (lastExtraDay < currentDay && (liberation || ThreatCrossed(points)))
                PublishIssueNow(true);
            else if (issues.Count == 0 || (long)currentDay - lastPublishedDay >= PublishIntervalDays)
                PublishIssueNow(false);
        }

        private static int CurrentThreat()
        {
            var host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null || host.Campaign.World == null) return -1;
            var threat = host.Campaign.World.Threat;
            return threat == null ? -1 : threat.ThreatPoints;
        }

        private bool ThreatCrossed(int points)
        {
            return reportedThreat >= 0 && points >= 0 && points / 20 > reportedThreat / 20;
        }

        public GazetteIssueRecord PublishIssueNow(bool isExtraEdition)
        {
            if (issues == null)
            {
                issues = new List<GazetteIssueRecord>();
            }

            int currentDay = ResolveCurrentDay();
            if (Current != this || publishing || currentDay < 0 || Scribe.mode != LoadSaveMode.Inactive ||
                nextIssueNumber < 1 || nextIssueNumber == int.MaxValue) return null;
            if (isExtraEdition && lastExtraDay > currentDay) return null;
            if (isExtraEdition && lastExtraDay == currentDay)
            {
                foreach (GazetteIssueRecord prior in issues)
                    if (prior != null && prior.isExtraEdition && prior.publishedDay == currentDay) return prior;
                return null;
            }
            if (!isExtraEdition && issues.Count > 0 && (long)currentDay - lastPublishedDay < PublishIntervalDays)
                return LatestIssue;

            publishing = true;
            try
            {
                var defense = RimWorld17CityDefenseAndLiberationController.Current;
                int liberatedCities = defense == null ? 0 : defense.CitiesLiberatedCount;
                int points = CurrentThreat();
                bool liberated = isExtraEdition && liberatedCities > reportedLiberations;
                bool warning = isExtraEdition && !liberated && ThreatCrossed(points);
                var rotation = new List<string>(printed);
                GazetteIssueRecord record = BuildIssueRecord(nextIssueNumber, currentDay, isExtraEdition,
                    liberated, warning, liberatedCities, points, rotation);
                issues.Insert(0, record);
                if (issues.Count > MaxStoredIssues) issues.RemoveRange(MaxStoredIssues, issues.Count - MaxStoredIssues);
                printed = rotation;
                nextIssueNumber++;
                if (isExtraEdition) lastExtraDay = currentDay;
                else lastPublishedDay = currentDay;
                if (liberated) reportedLiberations = liberatedCities;
                if (points >= 0 && (warning || !ThreatCrossed(points))) reportedThreat = points;
                return record;
            }
            finally { publishing = false; }
        }

        public void OverrideLatestLeadArticle(string jaText, string enText)
        {
            if (issues == null || issues.Count == 0)
            {
                return;
            }

            GazetteIssueRecord latest = issues[0];
            if (latest == null)
            {
                return;
            }

            bool updated = false;
            if (!string.IsNullOrEmpty(jaText))
            {
                latest.leadArticleJa = jaText;
                updated = true;
            }
            if (!string.IsNullOrEmpty(enText))
            {
                latest.leadArticleEn = enText;
                updated = true;
            }
            if (updated)
            {
                latest.customAiOverrideApplied = true;
            }
        }

        private static int ResolveCurrentDay()
        {
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host != null && host.IsEnabled && host.Campaign != null)
            {
                return host.Campaign.CurrentDay;
            }
            if (Find.TickManager != null)
            {
                return GenDate.DaysPassed;
            }
            return 0;
        }

        private static void ResolveSeasonLabels(int currentDay, out string jaLabel, out string enLabel)
        {
            Season season = Season.Spring;
            if (Find.CurrentMap != null && Find.TickManager != null)
            {
                season = GenLocalDate.Season(Find.CurrentMap);
            }
            else
            {
                int dayInYear = ((currentDay % 60) + 60) % 60;
                if (dayInYear < 15)
                {
                    season = Season.Spring;
                }
                else if (dayInYear < 30)
                {
                    season = Season.Summer;
                }
                else if (dayInYear < 45)
                {
                    season = Season.Fall;
                }
                else
                {
                    season = Season.Winter;
                }
            }

            switch (season)
            {
                case Season.Spring:
                    jaLabel = "春期";
                    enLabel = "Spring";
                    break;
                case Season.Summer:
                case Season.PermanentSummer:
                    jaLabel = "夏期";
                    enLabel = "Summer";
                    break;
                case Season.Fall:
                    jaLabel = "秋期";
                    enLabel = "Autumn";
                    break;
                case Season.Winter:
                case Season.PermanentWinter:
                    jaLabel = "冬期";
                    enLabel = "Winter";
                    break;
                default:
                    jaLabel = "通年";
                    enLabel = "Year-Round";
                    break;
            }
        }

        private string SelectFeature(GazetteIssueRecord issue, InheritanceCampaignFacade campaign, int threat, int sieges, bool liberated, List<string> rotation)
        {
            // Rank all 48 candidates. Keep the archive limit independent of the full rotation.
            int[] standings = new int[6];
            string[] keys = RimWorld17FestivalCalendarAndPlannerController.Keys;
            if (campaign != null && campaign.World != null)
                foreach (var relation in campaign.World.ReadAllRelations())
                {
                    int a = Array.IndexOf(keys, relation.NationA), b = Array.IndexOf(keys, relation.NationB);
                    if (a >= 0) standings[a] += relation.Goodwill;
                    if (b >= 0) standings[b] += relation.Goodwill;
                }
            int seasonal = issue.seasonLabelEn == "Autumn" ? 6 : issue.seasonLabelEn == "Winter" ? 7 :
                issue.seasonLabelEn == "Summer" ? 3 : 2;
            string previous = LatestIssue == null ? "" : LatestIssue.featureKey;
            for (int pass = 0; pass < 2; pass++)
            {
                int best = int.MinValue;
                string selected = "";
                for (int i = 0; i < 6; i++)
                    for (int t = 0; t < Topics.Length; t++)
                    {
                        string key = "INH_GazetteEdition_" + RimWorld17FestivalCalendarAndPlannerController.Names[i] + "_" + Topics[t];
                        if (key == previous || rotation.Contains(key) || ReviewedContent.Text(key).Length == 0) continue;
                        int score = (t == seasonal ? 100 : 0) + (t == 5 && liberated ? 300 : 0) +
                            (t == 1 && (threat >= 40 || sieges > 0) ? 200 : 0) +
                            (t == 1 || t == 5 ? -standings[i] : standings[i]) / 10 +
                            (i == issue.issueNumber % 6 ? 20 : 0) + (t == issue.issueNumber % 8 ? 10 : 0);
                        if (score > best) { best = score; selected = key; }
                    }
                if (selected.Length > 0) { rotation.Add(selected); return selected; }
                if (rotation.Count == 0) break;
                rotation.Clear();
            }
            return "";
        }

        private GazetteIssueRecord BuildIssueRecord(int issueNum, int currentDay, bool isExtraEdition,
            bool liberated, bool warning, int liberatedCities, int points, List<string> rotation)
        {
            GazetteIssueRecord record = new GazetteIssueRecord();
            record.issueNumber = issueNum;
            record.publishedDay = currentDay;
            record.isExtraEdition = isExtraEdition;

            string seasonJa;
            string seasonEn;
            ResolveSeasonLabels(currentDay, out seasonJa, out seasonEn);
            record.seasonLabelJa = seasonJa;
            record.seasonLabelEn = seasonEn;

            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            RimWorld17SixNationTreatyController treatyCtrl = RimWorld17SixNationTreatyController.Current;
            RimWorld17CityDefenseAndLiberationController defCtrl = RimWorld17CityDefenseAndLiberationController.Current;
            RimWorld17CulturalQuestBoardController questCtrl = RimWorld17CulturalQuestBoardController.Current;
            RimWorld17CulturalOrderTerminalController orderCtrl = RimWorld17CulturalOrderTerminalController.Current;
            RimWorld17TechExchangeController techCtrl = RimWorld17TechExchangeController.Current;
            RimWorld17DiplomacyWorldEventController dipCtrl = RimWorld17DiplomacyWorldEventController.Current;
            RimWorld17ChronicleDirector chronCtrl = RimWorld17ChronicleDirector.Current;

            int threatPoints = Math.Max(0, points);
            string threatPhaseText = "Calm";
            bool coalitionActive = false;

            if (host != null && host.IsEnabled && host.Campaign != null && host.Campaign.World != null)
            {
                object worldObj = host.Campaign.World;
                object threatObj = SafeGetPropertyValue(worldObj, "Threat");
                if (threatObj != null)
                {
                    object phaseObj = SafeGetPropertyValue(threatObj, "Phase");
                    if (phaseObj != null)
                    {
                        threatPhaseText = phaseObj.ToString();
                    }
                    coalitionActive = SafeToBool(SafeGetPropertyValue(threatObj, "CoalitionActive"));
                }
            }

            int activeSieges = defCtrl != null ? SafeCountObject(defCtrl.ActiveSieges) : 0;

            int signedTreaties = treatyCtrl != null ? treatyCtrl.SignedTreatyCount : 0;
            int councilSessions = treatyCtrl != null ? treatyCtrl.TotalCouncilSessionsHeld : 0;
            string lastDecreeId = treatyCtrl != null && treatyCtrl.LastCouncilDecreeId != null
                ? treatyCtrl.LastCouncilDecreeId.ToString()
                : string.Empty;

            int completedQuests = questCtrl != null ? questCtrl.CompletedQuestsCount : 0;
            int activeQuests = questCtrl != null ? questCtrl.ActiveQuestCount : 0;

            int totalOrders = orderCtrl != null ? orderCtrl.TotalOrdersPlaced : 0;
            int totalSilverSpent = orderCtrl != null ? SafeToInt(orderCtrl.TotalSilverSpent) : 0;

            int signedPacts = techCtrl != null ? techCtrl.SignedPactCount : 0;
            int eventsResolved = dipCtrl != null ? dipCtrl.EventsResolvedCount : 0;

            int chronicleUnlocked = chronCtrl != null ? chronCtrl.UnlockedCount : 0;
            int festivalsSent = chronCtrl != null ? chronCtrl.SeasonalFestivalsSentCount : 0;

            BuildHeadlineAndLead(
                record,
                currentDay,
                isExtraEdition,
                seasonJa,
                seasonEn,
                activeSieges,
                liberatedCities,
                threatPoints,
                threatPhaseText,
                coalitionActive,
                signedTreaties,
                councilSessions,
                lastDecreeId,
                signedPacts,
                eventsResolved,
                totalOrders,
                totalSilverSpent,
                completedQuests,
                chronicleUnlocked,
                festivalsSent);

            if (liberated) record.bulletinKey = "INH_ReductionCampaign_Liberation_Victory";
            else if (warning) record.bulletinKey = "INH_ReductionCampaign_Defense_Warning";
            record.featureKey = SelectFeature(record, host == null ? null : host.Campaign, threatPoints, activeSieges, liberated, rotation);
            BuildNationsColumn(record, host, treatyCtrl, techCtrl, signedTreaties, councilSessions, eventsResolved);
            BuildSwarmColumn(record, threatPoints, threatPhaseText, coalitionActive, activeSieges, liberatedCities);
            BuildMarketColumn(record, totalOrders, totalSilverSpent, activeQuests, completedQuests, signedPacts, festivalsSent);

            return record;
        }

        private static void BuildHeadlineAndLead(
            GazetteIssueRecord record,
            int currentDay,
            bool isExtraEdition,
            string seasonJa,
            string seasonEn,
            int activeSieges,
            int liberatedCities,
            int threatPoints,
            string threatPhaseText,
            bool coalitionActive,
            int signedTreaties,
            int councilSessions,
            string lastDecreeId,
            int signedPacts,
            int eventsResolved,
            int totalOrders,
            int totalSilverSpent,
            int completedQuests,
            int chronicleUnlocked,
            int festivalsSent)
        {
            string extraTagJa = isExtraEdition ? "【号外】" : string.Empty;
            string extraTagEn = isExtraEdition ? "[EXTRA] " : string.Empty;

            if (activeSieges > 0)
            {
                record.headlineJa = string.Format(
                    "{0}還元群が継承圏 {1} 都市を包囲中 各国防衛網に最大警戒",
                    extraTagJa,
                    activeSieges);
                record.headlineEn = string.Format(
                    "{0}Reduction Swarm Besieges {1} Sphere Cities; Defense Grid on High Alert",
                    extraTagEn,
                    activeSieges);

                record.leadArticleJa = string.Format(
                    "第 {0} 日を迎えた継承圏において、現在 {1} 箇所の都市が還元群の包囲下にあることが確認された。" +
                    "現在の圏内脅威指数は {2}（段階：{3}）に達し、リラ・継ぎ手をはじめとする各地の拠点へ緊急の救援要請が発せられている。" +
                    "これまでに {4} 都市の解放実績が記録されており、連合防衛体制（{5}）のもとで迅速な援軍派遣と物資補給が急務となっている。" +
                    "各国評議会では、包囲解除に向けた防衛協約の運用と前線への特注装備供給が最優先議題として協議されている。",
                    currentDay,
                    activeSieges,
                    threatPoints,
                    TranslateThreatPhaseJa(threatPhaseText),
                    liberatedCities,
                    coalitionActive ? "連合防衛稼働中" : "個別警戒態勢");

                record.leadArticleEn = string.Format(
                    "As the Inheritance Sphere enters Day {0}, scouts confirm that {1} cities remain under active siege by the Reduction Swarm. " +
                    "Regional threat stands at {2} ({3}), prompting urgent dispatches to Lira, the Inheritor and allied outposts across the frontier. " +
                    "With {4} cities previously liberated, rapid relief columns and supply convoys under {5} are urgently needed. " +
                    "Council envoys are prioritizing defense treaty coordination and priority terminal requisitions for frontline garrisons.",
                    currentDay,
                    activeSieges,
                    threatPoints,
                    threatPhaseText,
                    liberatedCities,
                    coalitionActive ? "active coalition defense" : "regional alert status");
            }
            else if (signedTreaties >= 2 || councilSessions > 0 || signedPacts > 0)
            {
                record.headlineJa = string.Format(
                    "{0}六国家の外交・技術連携が進展 条約 {1} 件・協働技術 {2} 件締結",
                    extraTagJa,
                    signedTreaties,
                    signedPacts);
                record.headlineEn = string.Format(
                    "{0}Six-Nation Diplomacy Advances: {1} Treaties and {2} Tech Pacts Active",
                    extraTagEn,
                    signedTreaties,
                    signedPacts);

                string decreeNoteJa = string.IsNullOrEmpty(lastDecreeId)
                    ? "直近の評議会決議は現在整理中である"
                    : string.Format("直近の評議会決議（{0}）が圏内各地へ通達された", lastDecreeId);
                string decreeNoteEn = string.IsNullOrEmpty(lastDecreeId)
                    ? "recent council minutes remain under review"
                    : string.Format("the latest council decree ({0}) has been circulated across member seats", lastDecreeId);

                record.leadArticleJa = string.Format(
                    "継承圏第 {0} 日の定期報告によれば、六国家間では計 {1} 件の条約と {2} 件の協働技術協定が発効し、圏内の連携が着実に深まっている。" +
                    "これまで計 {3} 回の六国家評議会が開催され、{4}。" +
                    "また外交懸案 {5} 件の調停に加え、年代記には {6} 件の重要事跡が新たに刻まれた。" +
                    "リラ・継ぎ手の拠点も各国との信頼蓄積を背景に、安定した情報網と技術交流の恩恵を受けつつある。",
                    currentDay,
                    signedTreaties,
                    signedPacts,
                    councilSessions,
                    decreeNoteJa,
                    eventsResolved,
                    chronicleUnlocked);

                record.leadArticleEn = string.Format(
                    "In the Day {0} diplomatic bulletin, {1} formal treaties and {2} cooperative tech pacts are now active among the Six Nations. " +
                    "Across {3} Six-Nation Council sessions held to date, {4}. " +
                    "Alongside {5} resolved diplomatic incidents, {6} milestone entries have been inscribed in the Sphere Chronicle. " +
                    "Backed by steady goodwill, the settlement of Lira, the Inheritor continues to benefit from broader intelligence and technical exchange.",
                    currentDay,
                    signedTreaties,
                    signedPacts,
                    councilSessions,
                    decreeNoteEn,
                    eventsResolved,
                    chronicleUnlocked);
            }
            else
            {
                record.headlineJa = string.Format(
                    "{0}{1}の継承圏は平穏推移 特注発注 {2} 件・依頼完了 {3} 件を記録",
                    extraTagJa,
                    seasonJa,
                    totalOrders,
                    completedQuests);
                record.headlineEn = string.Format(
                    "{0}{1} Sphere Remains Steady: {2} Terminal Orders and {3} Quests Completed",
                    extraTagEn,
                    seasonEn,
                    totalOrders,
                    completedQuests);

                record.leadArticleJa = string.Format(
                    "{1}を迎えた継承圏第 {0} 日の情勢は総じて平穏に推移しており、主要街道では六文化間の隊商往来が続いている。" +
                    "これまでに文化特注端末を通じて計 {2} 件（総額 {3} シルバー）の発注が行われ、各文化圏の依頼も {4} 件が完了した。" +
                    "季節祝祭の親善使節は延べ {5} 回派遣されており、リラ・継ぎ手の拠点と六国家の友好関係を下支えしている。" +
                    "今のうちに備蓄拡充と条約網の整備を進め、将来の還元群攻勢に備える好機とみられる。",
                    currentDay,
                    seasonJa,
                    totalOrders,
                    totalSilverSpent,
                    completedQuests,
                    festivalsSent);

                record.leadArticleEn = string.Format(
                    "Entering {1} on Day {0}, conditions across the Inheritance Sphere remain largely calm, with regular caravan traffic linking the Six Cultures. " +
                    "A cumulative {2} requisitions totaling {3} silver have been placed via the Cultural Order Terminal, alongside {4} completed cultural quests. " +
                    "With {5} seasonal festival delegations dispatched so far, goodwill between Lira, the Inheritor and neighboring polities remains constructive. " +
                    "Observers recommend using this quiet window to expand stockpiles and formalize treaties ahead of future Reduction Swarm escalations.",
                    currentDay,
                    seasonEn,
                    totalOrders,
                    totalSilverSpent,
                    completedQuests,
                    festivalsSent);
            }
        }

        private static void BuildNationsColumn(
            GazetteIssueRecord record,
            RimWorld17InheritanceRuntimeHost host,
            RimWorld17SixNationTreatyController treatyCtrl,
            RimWorld17TechExchangeController techCtrl,
            int signedTreaties,
            int councilSessions,
            int eventsResolved)
        {
            StringBuilder jaSb = new StringBuilder();
            StringBuilder enSb = new StringBuilder();

            object worldObj = (host != null && host.IsEnabled && host.Campaign != null) ? host.Campaign.World : null;

            for (int i = 0; i < SixNations.Length; i++)
            {
                NationDisplayMeta meta = SixNations[i];
                int goodwill = SafeGetCultureGoodwill(techCtrl, meta.CandidateKeys);
                string capitalNoteJa;
                string capitalNoteEn;
                SafeResolveCapitalStatus(worldObj, meta, out capitalNoteJa, out capitalNoteEn);

                string bandJa = ResolveEstimateBandJa(goodwill);
                string bandEn = ResolveEstimateBandEn(goodwill);

                jaSb.AppendFormat(
                    "■ {0}（{1}）\n  首都：{2}／技術友好度：{3}（推定帯：{4}）\n",
                    meta.NameJa,
                    meta.PolityJa,
                    capitalNoteJa,
                    goodwill,
                    bandJa);

                enSb.AppendFormat(
                    "- {0} ({1})\n  Seat: {2} | Tech Goodwill: {3} ({4})\n",
                    meta.NameEn,
                    meta.PolityEn,
                    capitalNoteEn,
                    goodwill,
                    bandEn);
            }

            string relationNoteJa = ResolveSampleRelationNoteJa(worldObj);
            string relationNoteEn = ResolveSampleRelationNoteEn(worldObj);

            jaSb.AppendFormat(
                "\n[外交評議メモ] 発効条約 {0} 件・評議会 {1} 回・調停案件 {2} 件。\n{3}",
                signedTreaties,
                councilSessions,
                eventsResolved,
                relationNoteJa);

            enSb.AppendFormat(
                "\n[Diplomatic Note] Treaties: {0}, Council Sessions: {1}, Events Resolved: {2}.\n{3}",
                signedTreaties,
                councilSessions,
                eventsResolved,
                relationNoteEn);

            record.nationsColumnJa = jaSb.ToString().TrimEnd() + RimWorld17ExchangeWorld11.Gazette();
            record.nationsColumnEn = enSb.ToString().TrimEnd();
        }

        private static void BuildSwarmColumn(
            GazetteIssueRecord record,
            int threatPoints,
            string threatPhaseText,
            bool coalitionActive,
            int activeSieges,
            int liberatedCities)
        {
            string phaseJa = TranslateThreatPhaseJa(threatPhaseText);
            string adviceJa;
            string adviceEn;

            if (activeSieges > 0)
            {
                adviceJa = "助言：包囲都市への即時救援部隊の編成と、防壁・火力の集中配備を最優先してください。";
                adviceEn = "Advisory: Prioritize immediate relief columns to besieged cities and reinforce perimeter defenses.";
            }
            else if (threatPoints >= 1500)
            {
                adviceJa = "助言：脅威指数が上昇傾向にあります。連合防衛の維持と迎撃用物資の備蓄点検を推奨します。";
                adviceEn = "Advisory: Threat pressure is climbing. Maintain coalition readiness and audit defensive stockpiles.";
            }
            else
            {
                adviceJa = "助言：前線は比較的安定しています。周辺偵察と未締結の防衛協約の検討に適した時期です。";
                adviceEn = "Advisory: Frontier pressure is manageable. Use this interval for reconnaissance and defense pact talks.";
            }

            record.swarmColumnJa = string.Format(
                "・脅威指数：{0} pt（段階：{1}）\n" +
                "・連合防衛：{2}\n" +
                "・現在包囲中：{3} 都市／累計解放：{4} 都市\n\n" +
                "{5}",
                threatPoints,
                phaseJa,
                coalitionActive ? "稼働中" : "待機状態",
                activeSieges,
                liberatedCities,
                adviceJa);

            record.swarmColumnEn = string.Format(
                "- Threat Points: {0} pt (Phase: {1})\n" +
                "- Coalition Defense: {2}\n" +
                "- Active Sieges: {3} | Cities Liberated: {4}\n\n" +
                "{5}",
                threatPoints,
                threatPhaseText,
                coalitionActive ? "Active" : "Standby",
                activeSieges,
                liberatedCities,
                adviceEn);
        }

        private static void BuildMarketColumn(
            GazetteIssueRecord record,
            int totalOrders,
            int totalSilverSpent,
            int activeQuests,
            int completedQuests,
            int signedPacts,
            int festivalsSent)
        {
            string actionJa;
            string actionEn;

            if (activeQuests > 0)
            {
                actionJa = string.Format("注目行動：進行中の文化依頼が {0} 件あります。期限内の完遂で友好度と報酬の積み増しが期待できます。", activeQuests);
                actionEn = string.Format("Recommended Action: {0} cultural quests are currently active. Complete them promptly to boost goodwill and yields.", activeQuests);
            }
            else if (signedPacts < 3)
            {
                actionJa = "注目行動：協働技術協定がまだ少数です。好意的な文化圏と協定を結び研究効率を高めましょう。";
                actionEn = "Recommended Action: Few cooperative tech pacts are signed. Pursue new pacts with friendly cultures to accelerate research.";
            }
            else
            {
                actionJa = "注目行動：特注端末と文化依頼の循環は順調です。季節祝祭への参加でさらなる親善を図りましょう。";
                actionEn = "Recommended Action: Terminal trade and quest flow are healthy. Consider seasonal festival outreach for extra goodwill.";
            }

            record.marketColumnJa = string.Format(
                "・特注端末実績：累計 {0} 回発注（総支出 {1} シルバー）\n" +
                "・文化依頼動向：進行中 {2} 件／完了 {3} 件\n" +
                "・協働技術協定：{4} 件締結／季節祝祭派遣：{5} 回\n\n" +
                "{6}",
                totalOrders,
                totalSilverSpent,
                activeQuests,
                completedQuests,
                signedPacts,
                festivalsSent,
                actionJa);

            record.marketColumnEn = string.Format(
                "- Terminal Orders: {0} placed ({1} silver spent)\n" +
                "- Cultural Quests: {2} active / {3} completed\n" +
                "- Tech Pacts: {4} signed | Festivals Sent: {5}\n\n" +
                "{6}",
                totalOrders,
                totalSilverSpent,
                activeQuests,
                completedQuests,
                signedPacts,
                festivalsSent,
                actionEn);
        }

        private static string TranslateThreatPhaseJa(string phaseText)
        {
            if (string.IsNullOrEmpty(phaseText))
            {
                return "平穏";
            }
            string lower = phaseText.ToLowerInvariant();
            if (lower.IndexOf("crisis") >= 0 || lower.IndexOf("critical") >= 0 || lower.IndexOf("siege") >= 0)
            {
                return "危機・総力警戒";
            }
            if (lower.IndexOf("high") >= 0 || lower.IndexOf("escalat") >= 0 || lower.IndexOf("alert") >= 0)
            {
                return "警戒上昇";
            }
            if (lower.IndexOf("medium") >= 0 || lower.IndexOf("moderate") >= 0 || lower.IndexOf("active") >= 0)
            {
                return "中程度・警戒";
            }
            if (lower.IndexOf("low") >= 0 || lower.IndexOf("calm") >= 0 || lower.IndexOf("dormant") >= 0)
            {
                return "低位・平穏";
            }
            return phaseText;
        }

        private static string ResolveEstimateBandJa(int goodwill)
        {
            if (goodwill >= 60)
            {
                return "高信頼帯（盟友圏）";
            }
            if (goodwill >= 20)
            {
                return "安定友好帯";
            }
            if (goodwill >= -15)
            {
                return "中立・様子見帯";
            }
            return "警戒・緊張帯";
        }

        private static string ResolveEstimateBandEn(int goodwill)
        {
            if (goodwill >= 60)
            {
                return "High Trust Band";
            }
            if (goodwill >= 20)
            {
                return "Friendly Band";
            }
            if (goodwill >= -15)
            {
                return "Neutral Band";
            }
            return "Tense Band";
        }

        private static int SafeGetCultureGoodwill(RimWorld17TechExchangeController techCtrl, string[] candidateKeys)
        {
            if (techCtrl == null || candidateKeys == null)
            {
                return 0;
            }
            for (int i = 0; i < candidateKeys.Length; i++)
            {
                try
                {
                    int val = techCtrl.GetCultureGoodwill(candidateKeys[i]);
                    if (val != 0)
                    {
                        return val;
                    }
                }
                catch
                {
                }
            }
            return 0;
        }

        private static void SafeResolveCapitalStatus(
            object worldObj,
            NationDisplayMeta meta,
            out string noteJa,
            out string noteEn)
        {
            noteJa = meta.SeatJa;
            noteEn = meta.SeatEn;

            if (worldObj == null)
            {
                return;
            }

            MethodInfo method = worldObj.GetType().GetMethod("GetCapitalStatus", BindingFlags.Public | BindingFlags.Instance);
            if (method == null)
            {
                return;
            }

            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length != 1)
            {
                return;
            }

            object argValue = ResolveParameterArgument(parameters[0].ParameterType, meta.CandidateKeys);
            if (argValue == null)
            {
                return;
            }

            try
            {
                object statusObj = method.Invoke(worldObj, new object[] { argValue });
                if (statusObj == null)
                {
                    return;
                }

                object capitalIdObj = SafeGetPropertyValue(statusObj, "CapitalCityId");
                bool temporaryCapital = SafeToBool(SafeGetPropertyValue(statusObj, "TemporaryCapital"));
                bool isExiled = SafeToBool(SafeGetPropertyValue(statusObj, "IsExiled"));

                string capitalName = capitalIdObj != null && !string.IsNullOrEmpty(capitalIdObj.ToString())
                    ? capitalIdObj.ToString()
                    : meta.SeatJa;
                string capitalNameEn = capitalIdObj != null && !string.IsNullOrEmpty(capitalIdObj.ToString())
                    ? capitalIdObj.ToString()
                    : meta.SeatEn;

                if (isExiled)
                {
                    noteJa = string.Format("{0}（亡命状態）", capitalName);
                    noteEn = string.Format("{0} (Exiled)", capitalNameEn);
                }
                else if (temporaryCapital)
                {
                    noteJa = string.Format("{0}（臨時首都）", capitalName);
                    noteEn = string.Format("{0} (Temporary)", capitalNameEn);
                }
                else
                {
                    noteJa = string.Format("{0}（本都維持）", meta.SeatJa);
                    noteEn = string.Format("{0} (Intact)", meta.SeatEn);
                }
            }
            catch
            {
            }
        }

        private static string ResolveSampleRelationNoteJa(object worldObj)
        {
            if (worldObj == null)
            {
                return "推定情報帯：六国家間の詳細電文は次期連絡船で更新予定。";
            }

            MethodInfo method = worldObj.GetType().GetMethod("GetRelation", BindingFlags.Public | BindingFlags.Instance);
            if (method == null)
            {
                return "推定情報帯：各国大使館の定時電文に基づき正常更新中。";
            }

            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length != 2)
            {
                return "推定情報帯：各国大使館の定時電文に基づき正常更新中。";
            }

            object argA = ResolveParameterArgument(parameters[0].ParameterType, SixNations[0].CandidateKeys);
            object argB = ResolveParameterArgument(parameters[1].ParameterType, SixNations[1].CandidateKeys);
            if (argA == null || argB == null)
            {
                return "推定情報帯：各国大使館の定時電文に基づき正常更新中。";
            }

            try
            {
                object relObj = method.Invoke(worldObj, new object[] { argA, argB });
                if (relObj != null)
                {
                    object stanceObj = SafeGetPropertyValue(relObj, "Stance");
                    int relGoodwill = SafeToInt(SafeGetPropertyValue(relObj, "Goodwill"));
                    object causeObj = SafeGetPropertyValue(relObj, "LastCause");
                    string stanceText = stanceObj != null ? stanceObj.ToString() : "Neutral";
                    string causeText = causeObj != null && !string.IsNullOrEmpty(causeObj.ToString())
                        ? causeObj.ToString()
                        : "定例協議";
                    return string.Format(
                        "推定情報帯：{0}—{1}間は「{2}」（好感度 {3}／直近要因：{4}）。",
                        SixNations[0].NameJa,
                        SixNations[1].NameJa,
                        stanceText,
                        relGoodwill,
                        causeText);
                }
            }
            catch
            {
            }

            return "推定情報帯：各国大使館の定時電文に基づき正常更新中。";
        }

        private static string ResolveSampleRelationNoteEn(object worldObj)
        {
            if (worldObj == null)
            {
                return "Intel Band: Detailed six-nation dispatches pending next courier.";
            }

            MethodInfo method = worldObj.GetType().GetMethod("GetRelation", BindingFlags.Public | BindingFlags.Instance);
            if (method == null)
            {
                return "Intel Band: Embassy cables synchronized normally.";
            }

            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length != 2)
            {
                return "Intel Band: Embassy cables synchronized normally.";
            }

            object argA = ResolveParameterArgument(parameters[0].ParameterType, SixNations[0].CandidateKeys);
            object argB = ResolveParameterArgument(parameters[1].ParameterType, SixNations[1].CandidateKeys);
            if (argA == null || argB == null)
            {
                return "Intel Band: Embassy cables synchronized normally.";
            }

            try
            {
                object relObj = method.Invoke(worldObj, new object[] { argA, argB });
                if (relObj != null)
                {
                    object stanceObj = SafeGetPropertyValue(relObj, "Stance");
                    int relGoodwill = SafeToInt(SafeGetPropertyValue(relObj, "Goodwill"));
                    object causeObj = SafeGetPropertyValue(relObj, "LastCause");
                    string stanceText = stanceObj != null ? stanceObj.ToString() : "Neutral";
                    string causeText = causeObj != null && !string.IsNullOrEmpty(causeObj.ToString())
                        ? causeObj.ToString()
                        : "Regular Talks";
                    return string.Format(
                        "Intel Band: {0}-{1} standing at {2} (Goodwill {3}, Last Cause: {4}).",
                        SixNations[0].NameEn,
                        SixNations[1].NameEn,
                        stanceText,
                        relGoodwill,
                        causeText);
                }
            }
            catch
            {
            }

            return "Intel Band: Embassy cables synchronized normally.";
        }

        private static object ResolveParameterArgument(Type paramType, string[] candidateKeys)
        {
            if (paramType == typeof(string))
            {
                return candidateKeys != null && candidateKeys.Length > 0 ? candidateKeys[0] : string.Empty;
            }
            if (paramType.IsEnum && candidateKeys != null)
            {
                string[] enumNames = Enum.GetNames(paramType);
                for (int i = 0; i < candidateKeys.Length; i++)
                {
                    for (int j = 0; j < enumNames.Length; j++)
                    {
                        if (string.Equals(enumNames[j], candidateKeys[i], StringComparison.OrdinalIgnoreCase))
                        {
                            return Enum.Parse(paramType, enumNames[j]);
                        }
                    }
                }
                Array values = Enum.GetValues(paramType);
                if (values.Length > 0)
                {
                    return values.GetValue(0);
                }
            }
            return null;
        }

        private static object SafeGetPropertyValue(object target, string propertyName)
        {
            if (target == null || string.IsNullOrEmpty(propertyName))
            {
                return null;
            }
            try
            {
                PropertyInfo prop = target.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
                if (prop != null)
                {
                    return prop.GetValue(target, null);
                }
                FieldInfo field = target.GetType().GetField(propertyName, BindingFlags.Public | BindingFlags.Instance);
                if (field != null)
                {
                    return field.GetValue(target);
                }
            }
            catch
            {
            }
            return null;
        }

        private static int SafeCountObject(object value)
        {
            if (value == null)
            {
                return 0;
            }
            if (value is int)
            {
                return (int)value;
            }
            ICollection collection = value as ICollection;
            if (collection != null)
            {
                return collection.Count;
            }
            IEnumerable enumerable = value as IEnumerable;
            if (enumerable != null)
            {
                int count = 0;
                IEnumerator enumerator = enumerable.GetEnumerator();
                while (enumerator.MoveNext())
                {
                    count++;
                }
                return count;
            }
            return SafeToInt(value);
        }

        private static int SafeToInt(object value)
        {
            if (value == null)
            {
                return 0;
            }
            try
            {
                return Convert.ToInt32(value);
            }
            catch
            {
                return 0;
            }
        }

        private static bool SafeToBool(object value)
        {
            if (value == null)
            {
                return false;
            }
            try
            {
                return Convert.ToBoolean(value);
            }
            catch
            {
                return false;
            }
        }
    }

    public sealed class RimWorld17SphereGazetteWindow : Window
    {
        private const float SidebarWidth = 200f;
        private const float MainPaperWidth = 820f;
        private const float HeaderHeight = 76f;
        private const float FooterHeight = 40f;

        private static readonly Color PaperBackgroundColor = new Color(0.93f, 0.89f, 0.80f, 1.0f);
        private static readonly Color PaperSidebarColor = new Color(0.87f, 0.82f, 0.72f, 1.0f);
        private static readonly Color PaperCardColor = new Color(0.96f, 0.93f, 0.86f, 1.0f);
        private static readonly Color HeaderNavyColor = new Color(0.11f, 0.16f, 0.24f, 1.0f);
        private static readonly Color HeaderGoldTextColor = new Color(0.92f, 0.79f, 0.45f, 1.0f);
        private static readonly Color InkDarkColor = new Color(0.15f, 0.12f, 0.09f, 1.0f);
        private static readonly Color InkMutedColor = new Color(0.36f, 0.30f, 0.23f, 1.0f);
        private static readonly Color RuleSepiaColor = new Color(0.45f, 0.36f, 0.25f, 0.90f);
        private static readonly Color SelectedIssueColor = new Color(0.76f, 0.68f, 0.52f, 1.0f);
        private static readonly Color ExtraBadgeColor = new Color(0.65f, 0.16f, 0.14f, 1.0f);

        private int selectedIssueIndex;
        private Vector2 sidebarScrollPos;
        private Vector2 paperScrollPos;

        public override Vector2 InitialSize
        {
            get { return WindowUi.Size(1060f, 700f); }
        }

        public RimWorld17SphereGazetteWindow()
        {
            doCloseX = true;
            doCloseButton = false;
            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            selectedIssueIndex = 0;
            sidebarScrollPos = Vector2.zero;
            paperScrollPos = Vector2.zero;
        }

        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, 1024f, 644f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17SphereGazetteController ctrl = RimWorld17SphereGazetteController.Current;

            if (ctrl != null && ctrl.Issues.Count == 0)
            {
                ctrl.PublishIssueNow(false);
            }

            IList<GazetteIssueRecord> issues = ctrl != null ? ctrl.Issues : (IList<GazetteIssueRecord>)new List<GazetteIssueRecord>();
            if (selectedIssueIndex < 0 || selectedIssueIndex >= issues.Count)
            {
                selectedIssueIndex = 0;
            }
            GazetteIssueRecord currentIssue = issues.Count > 0 ? issues[selectedIssueIndex] : null;

            Color prevColor = GUI.color;
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            bool prevWordWrap = Text.WordWrap;

            try
            {
                Widgets.DrawBoxSolid(inRect, PaperBackgroundColor);

                Rect headerRect = new Rect(inRect.x, inRect.y, inRect.width, HeaderHeight);
                DrawMasthead(headerRect, ctrl, currentIssue, ja);

                float bodyY = headerRect.yMax + 8f;
                float bodyHeight = inRect.height - HeaderHeight - FooterHeight - 16f;

                Rect sidebarRect = new Rect(inRect.x, bodyY, SidebarWidth, bodyHeight);
                DrawSidebar(sidebarRect, issues, ja);

                float mainX = sidebarRect.xMax + 10f;
                float mainWidth = Mathf.Min(MainPaperWidth, inRect.xMax - mainX);
                Rect mainRect = new Rect(mainX, bodyY, mainWidth, bodyHeight);
                DrawMainPaper(mainRect, currentIssue, ja);

                Rect footerRect = new Rect(inRect.x, inRect.yMax - FooterHeight, inRect.width, FooterHeight);
                DrawFooter(footerRect, currentIssue, ja);
            }
            finally
            {
                GUI.color = prevColor;
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                Text.WordWrap = prevWordWrap;
            }
        }

        private void DrawMasthead(
            Rect headerRect,
            RimWorld17SphereGazetteController ctrl,
            GazetteIssueRecord issue,
            bool ja)
        {
            Widgets.DrawBoxSolid(headerRect, HeaderNavyColor);

            Rect borderBottom = new Rect(headerRect.x, headerRect.yMax - 3f, headerRect.width, 3f);
            Widgets.DrawBoxSolid(borderBottom, HeaderGoldTextColor);

            Rect leftMetaRect = new Rect(headerRect.x + 12f, headerRect.y + 8f, 220f, headerRect.height - 16f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;

            if (issue != null)
            {
                string extraLabel = issue.isExtraEdition ? (ja ? " [号外]" : " [EXTRA]") : string.Empty;
                string metaText = ja
                    ? string.Format("第 {0} 号{1}\n発行日：Day {2}（{3}）", issue.issueNumber, extraLabel, issue.publishedDay, issue.GetSeasonLabel(true))
                    : string.Format("Issue #{0}{1}\nPublished: Day {2} ({3})", issue.issueNumber, extraLabel, issue.publishedDay, issue.GetSeasonLabel(false));
                WindowUi.Label(leftMetaRect, metaText);
            }
            else
            {
                WindowUi.Label(leftMetaRect, ja ? "発行準備中" : "Preparing Edition");
            }

            Rect titleRect = new Rect(headerRect.x + 240f, headerRect.y + 6f, headerRect.width - 480f, headerRect.height - 14f);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = HeaderGoldTextColor;
            WindowUi.Label(titleRect, ja ? "継承圏報" : "Inheritance Sphere Gazette");

            Rect publishBtnRect = new Rect(headerRect.xMax - 224f, headerRect.y + 18f, 210f, 38f);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            string btnLabel = ja ? "最新号を発行（号外）" : "Publish Extra Edition";
            if (WindowUi.ButtonText(publishBtnRect, btnLabel))
            {
                if (ctrl != null)
                {
                    ctrl.PublishIssueNow(true);
                    selectedIssueIndex = 0;
                    paperScrollPos = Vector2.zero;
                }
            }
        }

        private void DrawSidebar(Rect sidebarRect, IList<GazetteIssueRecord> issues, bool ja)
        {
            Widgets.DrawBoxSolid(sidebarRect, PaperSidebarColor);
            DrawRectBorder(sidebarRect, RuleSepiaColor, 1f);

            Rect titleRect = new Rect(sidebarRect.x + 8f, sidebarRect.y + 6f, sidebarRect.width - 16f, 26f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = InkDarkColor;
            WindowUi.Label(titleRect, ja ? "バックナンバー（24号）" : "Archive (Last 24)");

            Rect ruleRect = new Rect(sidebarRect.x + 8f, titleRect.yMax + 2f, sidebarRect.width - 16f, 1.5f);
            Widgets.DrawBoxSolid(ruleRect, RuleSepiaColor);

            Rect listOutRect = new Rect(sidebarRect.x + 4f, ruleRect.yMax + 6f, sidebarRect.width - 8f, sidebarRect.height - 42f);
            float rowHeight = 36f;
            float viewHeight = Mathf.Max(listOutRect.height, issues.Count * (rowHeight + 4f));
            Rect listViewRect = new Rect(0f, 0f, listOutRect.width - 16f, viewHeight);

            WindowUi.BeginScrollView(listOutRect, ref sidebarScrollPos, listViewRect);
            try
            {
                float curY = 0f;
                for (int i = 0; i < issues.Count; i++)
                {
                    GazetteIssueRecord item = issues[i];
                    if (item == null) continue;
                    Rect rowRect = new Rect(2f, curY, listViewRect.width - 4f, rowHeight);
                    bool isSelected = (i == selectedIssueIndex);

                    Widgets.DrawBoxSolid(rowRect, isSelected ? SelectedIssueColor : PaperCardColor);
                    DrawRectBorder(rowRect, RuleSepiaColor, isSelected ? 1.5f : 1f);

                    if (item.isExtraEdition)
                    {
                        Rect badgeRect = new Rect(rowRect.xMax - 42f, rowRect.y + 6f, 38f, 16f);
                        Widgets.DrawBoxSolid(badgeRect, ExtraBadgeColor);
                        GUI.color = Color.white;
                        Text.Font = GameFont.Tiny;
                        Text.Anchor = TextAnchor.MiddleCenter;
                        WindowUi.Label(badgeRect, ja ? "号外" : "EXT");
                    }

                    Rect labelRect = new Rect(rowRect.x + 6f, rowRect.y + 2f, rowRect.width - (item.isExtraEdition ? 50f : 12f), rowRect.height - 4f);
                    GUI.color = InkDarkColor;
                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    string itemLabel = ja
                        ? string.Format("第 {0} 号 (Day {1})", item.issueNumber, item.publishedDay)
                        : string.Format("Issue #{0} (Day {1})", item.issueNumber, item.publishedDay);
                    WindowUi.Label(labelRect, itemLabel);

                    if (Widgets.ButtonInvisible(rowRect))
                    {
                        selectedIssueIndex = i;
                        paperScrollPos = Vector2.zero;
                    }

                    curY += rowHeight + 4f;
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawMainPaper(Rect mainRect, GazetteIssueRecord issue, bool ja)
        {
            Widgets.DrawBoxSolid(mainRect, PaperCardColor);
            DrawRectBorder(mainRect, RuleSepiaColor, 1.5f);

            if (issue == null)
            {
                GUI.color = InkMutedColor;
                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleCenter;
                WindowUi.Label(mainRect, ja ? "発行済みの新聞記事がありません。" : "No gazette issues published yet.");
                return;
            }

            float innerWidth = mainRect.width - 24f;
            float colGap = 14f;
            float colWidth = (innerWidth - colGap) * 0.5f;

            string headline = issue.GetHeadline(ja);
            string lead = issue.GetLeadArticle(ja);
            string nations = issue.GetNationsColumn(ja);
            string swarm = issue.GetSwarmColumn(ja);
            string market = issue.GetMarketColumn(ja);

            Text.WordWrap = true;

            Text.Font = GameFont.Medium;
            float headlineTextH = Mathf.Max(34f, Text.CalcHeight(headline, innerWidth - 38f));
            float headlineBoxH = headlineTextH + 20f;

            Text.Font = GameFont.Small;
            float leadH = Mathf.Max(60f, Text.CalcHeight(lead, innerWidth - 34f)) + 16f;
            float nationsBodyH = Mathf.Max(120f, Text.CalcHeight(nations, colWidth - 26f)) + 44f;
            float swarmBodyH = Mathf.Max(90f, Text.CalcHeight(swarm, colWidth - 26f)) + 44f;
            float marketBodyH = Mathf.Max(90f, Text.CalcHeight(market, colWidth - 26f)) + 44f;

            float rightColTotalH = swarmBodyH + 10f + marketBodyH;
            float columnsHeight = Mathf.Max(nationsBodyH, rightColTotalH);
            float totalContentHeight = 12f + headlineBoxH + 10f + leadH + 14f + columnsHeight + 16f;

            Rect outRect = new Rect(mainRect.x + 6f, mainRect.y + 6f, mainRect.width - 12f, mainRect.height - 12f);
            Rect viewRect = new Rect(0f, 0f, innerWidth - 16f, Mathf.Max(outRect.height, totalContentHeight));

            WindowUi.BeginScrollView(outRect, ref paperScrollPos, viewRect);
            try
            {
                float contentW = viewRect.width;
                float drawColW = (contentW - colGap) * 0.5f;
                float curY = 8f;

                Rect headlineBoxRect = new Rect(0f, curY, contentW, headlineBoxH);
                Widgets.DrawBoxSolid(headlineBoxRect, PaperBackgroundColor);
                DrawDoubleRuleBorder(headlineBoxRect, RuleSepiaColor);

                Rect headlineLabelRect = new Rect(headlineBoxRect.x + 10f, headlineBoxRect.y + 8f, headlineBoxRect.width - 20f, headlineTextH + 4f);
                GUI.color = InkDarkColor;
                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleCenter;
                WindowUi.Label(headlineLabelRect, headline);
                curY += headlineBoxH + 10f;

                Rect leadBoxRect = new Rect(0f, curY, contentW, leadH);
                Widgets.DrawBoxSolid(leadBoxRect, PaperBackgroundColor);
                DrawRectBorder(leadBoxRect, RuleSepiaColor, 1f);

                Rect leadTextRect = new Rect(leadBoxRect.x + 8f, leadBoxRect.y + 8f, leadBoxRect.width - 16f, leadH - 16f);
                GUI.color = InkDarkColor;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                WindowUi.Label(leadTextRect, lead);
                curY += leadH + 14f;

                Rect midRuleRect = new Rect(0f, curY - 7f, contentW, 1.5f);
                Widgets.DrawBoxSolid(midRuleRect, RuleSepiaColor);

                Rect leftColRect = new Rect(0f, curY, drawColW, columnsHeight);
                DrawNewspaperColumnCard(
                    leftColRect,
                    ja ? "【六国家情勢欄】" : "[SIX NATIONS BRIEF]",
                    nations);

                float rightX = drawColW + colGap;
                Rect swarmRect = new Rect(rightX, curY, drawColW, swarmBodyH);
                DrawNewspaperColumnCard(
                    swarmRect,
                    ja ? "【還元群・辺境警戒欄】" : "[SWARM & FRONTIER WATCH]",
                    swarm);

                Rect marketRect = new Rect(rightX, swarmRect.yMax + 10f, drawColW, marketBodyH);
                DrawNewspaperColumnCard(
                    marketRect,
                    ja ? "【交易・特注市況欄】" : "[TRADE & TERMINAL TRENDS]",
                    market);
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private static void DrawNewspaperColumnCard(Rect rect, string sectionTitle, string bodyText)
        {
            Widgets.DrawBoxSolid(rect, PaperBackgroundColor);
            DrawRectBorder(rect, RuleSepiaColor, 1f);

            Rect headerBand = new Rect(rect.x, rect.y, rect.width, 26f);
            Widgets.DrawBoxSolid(headerBand, HeaderNavyColor);

            Rect titleRect = new Rect(headerBand.x + 8f, headerBand.y + 2f, headerBand.width - 16f, 22f);
            GUI.color = HeaderGoldTextColor;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            WindowUi.Label(titleRect, sectionTitle);

            Rect bodyRect = new Rect(rect.x + 8f, headerBand.yMax + 8f, rect.width - 16f, rect.height - 38f);
            GUI.color = InkDarkColor;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = true;
            WindowUi.Label(bodyRect, bodyText);
        }

        private void DrawFooter(Rect footerRect, GazetteIssueRecord issue, bool ja)
        {
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;

            float btnY = footerRect.y + 4f;
            float btnH = 32f;

            Rect copyBtnRect = new Rect(footerRect.x, btnY, 260f, btnH);
            if (WindowUi.ButtonText(copyBtnRect, ja ? "この記事をクリップボードへコピー" : "Copy Issue to Clipboard"))
            {
                if (issue != null)
                {
                    string formatted = FormatIssueForClipboard(issue, ja);
                    GUIUtility.systemCopyBuffer = formatted;
                    Messages.Message(
                        ja ? "新聞記事をクリップボードへコピーしました。" : "Gazette issue copied to clipboard.",
                        MessageTypeDefOf.TaskCompletion,
                        false);
                }
            }

            Rect treatyBtnRect = new Rect(copyBtnRect.xMax + 10f, btnY, 190f, btnH);
            if (WindowUi.ButtonText(treatyBtnRect, ja ? "六国家条約画面へ" : "Six-Nation Treaties"))
            {
                TryOpenSiblingWindow("Inheritance.World.RimWorld17SixNationTreatyWindow", ja ? "六国家条約画面が見つかりません。" : "Six-Nation Treaty window not found.");
            }

            Rect defBtnRect = new Rect(treatyBtnRect.xMax + 10f, btnY, 190f, btnH);
            if (WindowUi.ButtonText(defBtnRect, ja ? "都市防衛画面へ" : "City Defense"))
            {
                TryOpenSiblingWindow("Inheritance.World.RimWorld17CityDefenseAndLiberationWindow", ja ? "都市防衛画面が見つかりません。" : "City Defense window not found.");
            }

            Rect closeBtnRect = new Rect(footerRect.xMax - 120f, btnY, 120f, btnH);
            if (WindowUi.ButtonText(closeBtnRect, ja ? "閉じる" : "Close"))
            {
                Close();
            }
        }

        private static string FormatIssueForClipboard(GazetteIssueRecord issue, bool ja)
        {
            StringBuilder sb = new StringBuilder();
            if (ja)
            {
                sb.AppendLine("継承圏報");
                sb.AppendFormat("第 {0} 号 / Day {1} ({2})", issue.issueNumber, issue.publishedDay, issue.GetSeasonLabel(true));
                if (issue.isExtraEdition)
                {
                    sb.Append(" [号外]");
                }
                sb.AppendLine();
                sb.AppendLine();
                sb.AppendLine("■ " + issue.GetHeadline(true));
                sb.AppendLine(issue.GetLeadArticle(true));
                sb.AppendLine();
                sb.AppendLine("【六国家情勢欄】");
                sb.AppendLine(issue.GetNationsColumn(true));
                sb.AppendLine();
                sb.AppendLine("【還元群・辺境警戒欄】");
                sb.AppendLine(issue.GetSwarmColumn(true));
                sb.AppendLine();
                sb.AppendLine("【交易・特注市況欄】");
                sb.AppendLine(issue.GetMarketColumn(true));
            }
            else
            {
                sb.AppendLine("Inheritance Sphere Gazette");
                sb.AppendFormat("Issue #{0} / Day {1} ({2})", issue.issueNumber, issue.publishedDay, issue.GetSeasonLabel(false));
                if (issue.isExtraEdition)
                {
                    sb.Append(" [EXTRA]");
                }
                sb.AppendLine();
                sb.AppendLine();
                sb.AppendLine("# " + issue.GetHeadline(false));
                sb.AppendLine(issue.GetLeadArticle(false));
                sb.AppendLine();
                sb.AppendLine("[SIX NATIONS BRIEF]");
                sb.AppendLine(issue.GetNationsColumn(false));
                sb.AppendLine();
                sb.AppendLine("[SWARM & FRONTIER WATCH]");
                sb.AppendLine(issue.GetSwarmColumn(false));
                sb.AppendLine();
                sb.AppendLine("[TRADE & TERMINAL TRENDS]");
                sb.AppendLine(issue.GetMarketColumn(false));
            }
            return sb.ToString();
        }

        private static void TryOpenSiblingWindow(string fullTypeName, string fallbackMessage)
        {
            Type targetType = GenTypes.GetTypeInAnyAssembly(fullTypeName);
            if (targetType == null)
            {
                Messages.Message(fallbackMessage, MessageTypeDefOf.RejectInput, false);
                return;
            }

            try
            {
                Window win = Activator.CreateInstance(targetType) as Window;
                if (win != null && Find.WindowStack != null)
                {
                    Find.WindowStack.Add(win);
                    return;
                }
            }
            catch
            {
            }

            Messages.Message(fallbackMessage, MessageTypeDefOf.RejectInput, false);
        }

        private static void DrawRectBorder(Rect rect, Color color, float thickness)
        {
            Color prev = GUI.color;
            GUI.color = color;
            Widgets.DrawBox(rect, Mathf.RoundToInt(thickness));
            GUI.color = prev;
        }

        private static void DrawDoubleRuleBorder(Rect rect, Color color)
        {
            DrawRectBorder(rect, color, 2f);
            Rect inner = rect.ContractedBy(4f);
            DrawRectBorder(inner, color, 1f);
        }
    }
}
