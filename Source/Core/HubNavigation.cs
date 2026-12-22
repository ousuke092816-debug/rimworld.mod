using System;
using System.Collections.Generic;

namespace Inheritance.Core
{
    public enum HubKey
    {
        Home,
        Overview,
        Alerts,
        Shortcuts,
        Nations,
        Powers,
        Exchange,
        Treaties,
        Borders,
        Allegiance,
        Colony,
        Growth,
        Sites,
        Transport,
        Food,
        Culture,
        Festivals,
        Relics,
        Genetics,
        Building,
        Craft,
        Defense,
        Threat,
        Relief,
        Retake,
        Records,
        News,
        Lira,
        Library,
        Goals,
        Legacy,
        Guide,
        FourDlcHub,
        CampaignPresetAndBalance,
        FactionSituation,
        Intrigue,
        CulturalQuestBoard,
        TradeLedgerAndTariff,
        CulturalOrderTerminal,
        SixNationTreaty,
        SixNationOfficeAndHonor,
        WorldAtlasAndSafety,
        DistrictEncounterAndHospitality,
        PlayerCityTier,
        ProsperityOverview,
        ColonyOverview,
        DelegatedMaintenance,
        DelegatedCustody,
        DelegatedRosterAndCrisis,
        DelegatedMedicalTriage,
        DelegatedFacilityUpgrade,
        CaravanLogisticsPlanner,
        FestivalCalendarAndPlanner,
        GeneBrowser,
        ArchitectureBlueprintGuide,
        TechExchange,
        TechAndMasterworkBoard,
        OrbitalRelayAndRuins,
        SwarmCampaignCommand,
        CityDefense,
        OccupationAndEvacuation,
        RefugeeAndAsylumCenter,
        SphereGazette,
        Chronicle,
        LiraStoryTheater,
        Codex,
        HomeOnThisWorld,
        SphereAchievements,
        GenerationalLegacyArchive,
        ApprenticeshipAndBonds,
        Title,
        Tooltip,
        NoData,
        Disabled,
        Inactive,
        Fault,
        Day,
        Identity,
        Free,
        Patron,
        Joined,
        Founded,
        Advance,
        Political,
        City,
        CurrentRank,
        NextRank,
        Requirements,
        Top,
        Settle,
        Today,
        AimNation,
        AimRelief,
        AimFood,
        AimDiplomacy,
        AimGrowth,
        AimLegacy,
        Latest,
        Issue,
        Urgent,
        Calm,
        Sieges,
        Occupied,
        OutpostAlerts,
        Letters,
        Reply,
        Relation,
        Capital,
        Charters,
        Territory,
        Focus,
        Send,
        Season,
        Collection,
        Genes,
        GenOff,
        Danger,
        Ritual,
        AidPlan,
        RouteCount,
        Forecast,
        Stock,
        NewBase,
        Specialty,
        Supply,
        Collect,
        FirstBase,
        NoColony,
        Dev,
        Sync,
        Activate,
        Route,
        Trigger,
        Tomorrow,
        Register,
        Safety,
        Pending,
        Return,
        CloseCity,
        Check,
        Done,
        Review,
        NoIssue,
        GoalText,
        Open,
        Negotiating,
        War,
        Purchased,
        Defended,
        Relations,
        Spring,
        Summer,
        Autumn,
        Winter,
        FestivalRow,
        Local,
        AimStart,
        Rank1,
        Rank2,
        Rank3,
        Rank4,
        Rank5,
        Invite,
        Aid,
        AtLimit,
        Planning,
        Reserved,
        Departing,
        InTransit,
        Arriving,
        Cancelling,
        Armed,
        Previous,
        Next,
        Volume,
        Delivered,
        Established,
        Outpost,
        SafetyCount,
        Remaining,
        Permit,
        Block,
        DefenseGoals
    }

    public sealed class HubNavigation
    {
        public static readonly HubKey[][] Sections =
        {
            new HubKey[] { HubKey.Home, HubKey.Overview },
            new HubKey[] { HubKey.Nations, HubKey.Powers, HubKey.Treaties, HubKey.Allegiance },
            new HubKey[] { HubKey.Colony, HubKey.Growth, HubKey.Sites },
            new HubKey[] { HubKey.Culture, HubKey.Festivals, HubKey.Genetics, HubKey.News },
            new HubKey[] { HubKey.DefenseGoals, HubKey.Threat, HubKey.Goals }
        };

        public int Section { get; private set; }
        public HubKey Page { get; private set; }

        public readonly HubKey[][] Groups;
        public HubNavigation(HubKey page) : this(page, false) { }
        public HubNavigation(HubKey page, bool outpostsOnly)
        {
            Groups = outpostsOnly ? new HubKey[][] { new HubKey[] {
                HubKey.Colony, HubKey.Sites, HubKey.Transport, HubKey.Food } } : Sections;
            Select(page);
        }

        public void Select(HubKey key)
        {
            // Preserve older deep links, including alerts and external colony commands.
            if (Groups == Sections)
            {
                switch (key)
                {
                    case HubKey.Shortcuts: key = HubKey.Overview; break;
                    case HubKey.Borders: key = HubKey.Powers; break;
                    case HubKey.Exchange: key = HubKey.Treaties; break;
                    case HubKey.Transport: case HubKey.Food: key = HubKey.Sites; break;
                    case HubKey.Relics: key = HubKey.Festivals; break;
                    case HubKey.Building: case HubKey.Craft: key = HubKey.Genetics; break;
                    case HubKey.Records: case HubKey.Library: case HubKey.Lira: key = HubKey.News; break;
                    case HubKey.Defense: case HubKey.Alerts: case HubKey.Relief: case HubKey.Retake: key = HubKey.Threat; break;
                    case HubKey.Legacy: key = HubKey.Goals; break;
                }
            }
            for (int i = 0; i < Groups.Length; ++i)
            {
                int j = Array.IndexOf(Groups[i], key);
                if (j < 0) continue;
                Section = i;
                Page = Groups[i][Math.Max(1, j)];
                return;
            }
            throw new ArgumentOutOfRangeException("key");
        }

        public static HubKey[] Links(HubKey page, bool dev, bool genetics, bool orbital)
        {
            List<HubKey> result = new List<HubKey>();
            switch (page)
            {
                case HubKey.Shortcuts:
                    result.Add(HubKey.Guide);
                    result.Add(HubKey.FourDlcHub);
                    if (dev) result.Add(HubKey.CampaignPresetAndBalance);
                    break;
                case HubKey.Powers:
                    result.Add(HubKey.FactionSituation);
                    result.Add(HubKey.Intrigue);
                    break;
                case HubKey.Exchange:
                    result.Add(HubKey.CulturalQuestBoard);
                    result.Add(HubKey.TradeLedgerAndTariff);
                    result.Add(HubKey.CulturalOrderTerminal);
                    break;
                case HubKey.Treaties:
                    result.Add(HubKey.SixNationTreaty);
                    result.Add(HubKey.SixNationOfficeAndHonor);
                    break;
                case HubKey.Borders:
                    result.Add(HubKey.WorldAtlasAndSafety);
                    result.Add(HubKey.DistrictEncounterAndHospitality);
                    break;
                case HubKey.Growth:
                    result.Add(HubKey.PlayerCityTier);
                    result.Add(HubKey.ProsperityOverview);
                    break;
                case HubKey.Sites:
                    result.Add(HubKey.ColonyOverview);
                    result.Add(HubKey.DelegatedMaintenance);
                    result.Add(HubKey.DelegatedCustody);
                    result.Add(HubKey.DelegatedRosterAndCrisis);
                    result.Add(HubKey.DelegatedMedicalTriage);
                    result.Add(HubKey.DelegatedFacilityUpgrade);
                    break;
                case HubKey.Transport:
                    result.Add(HubKey.CaravanLogisticsPlanner);
                    break;
                case HubKey.Festivals:
                    result.Add(HubKey.FestivalCalendarAndPlanner);
                    break;
                case HubKey.Genetics:
                    if (genetics) result.Add(HubKey.GeneBrowser);
                    break;
                case HubKey.Building:
                    result.Add(HubKey.ArchitectureBlueprintGuide);
                    break;
                case HubKey.Craft:
                    result.Add(HubKey.TechExchange);
                    result.Add(HubKey.TechAndMasterworkBoard);
                    if (orbital) result.Add(HubKey.OrbitalRelayAndRuins);
                    break;
                case HubKey.Threat:
                    result.Add(HubKey.SwarmCampaignCommand);
                    break;
                case HubKey.Relief:
                    result.Add(HubKey.CityDefense);
                    break;
                case HubKey.Retake:
                    result.Add(HubKey.OccupationAndEvacuation);
                    result.Add(HubKey.RefugeeAndAsylumCenter);
                    break;
                case HubKey.News:
                    result.Add(HubKey.SphereGazette);
                    break;
                case HubKey.Lira:
                    result.Add(HubKey.Chronicle);
                    result.Add(HubKey.LiraStoryTheater);
                    break;
                case HubKey.Library:
                    result.Add(HubKey.Codex);
                    break;
                case HubKey.Goals:
                    result.Add(HubKey.HomeOnThisWorld);
                    result.Add(HubKey.SphereAchievements);
                    break;
                case HubKey.Legacy:
                    result.Add(HubKey.GenerationalLegacyArchive);
                    result.Add(HubKey.ApprenticeshipAndBonds);
                    break;
            }
            return result.ToArray();
        }

        public static bool Development(HubKey key)
        {
            return key == HubKey.Sync || key == HubKey.Tomorrow || key == HubKey.Register ||
                key == HubKey.Trigger || key == HubKey.Activate || key == HubKey.Route ||
                key == HubKey.CampaignPresetAndBalance || key == HubKey.Safety || key == HubKey.Dev;
        }
    }
}
