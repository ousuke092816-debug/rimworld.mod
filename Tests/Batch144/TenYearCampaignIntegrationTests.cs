using System;
using System.Collections.Generic;
using Inheritance.World;
using Inheritance.Colony;

internal static class TenYearCampaignIntegrationTests
{
    private static int passed, failed;
    private static readonly string[] Nations = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.Error.WriteLine("FAIL: " + name); }
    }
    private static SiegePlanCity City(CitySiegeLiberationPlanModel state, string id)
    {
        foreach (SiegePlanCity city in state.Cities) if (city.Id == id) return city;
        throw new InvalidOperationException("Missing city: " + id);
    }
    private static void Run()
    {
        SpecialtyLogisticsModel logistics = new SpecialtyLogisticsModel(
            new SpecialtyItem[] { new SpecialtyItem("RawRice", 1000) },
            new SpecialtySite[] { new SpecialtySite("mine", SpecialtyKind.Mining), new SpecialtySite("trade", SpecialtyKind.Trading) });
        logistics = logistics.Produce("initial-mine", "mine", 0).Produce("initial-trade", "trade", 0);
        long seedSteel = logistics.Produced("Steel"), seedSilver = logistics.Produced("Silver");
        CulturalQuestEconomyModel quests = new CulturalQuestEconomyModel(new CulturalEconomyItem[] {
            new CulturalEconomyItem("Steel", 10000 + seedSteel), new CulturalEconomyItem("WoodLog", 10000), new CulturalEconomyItem("Silver", 10000 + seedSilver) });
        List<SiegePlanCity> cities = new List<SiegePlanCity>();
        foreach (string nation in Nations) for (int tier = 1; tier <= 4; tier++)
            cities.Add(new SiegePlanCity(nation + "-" + tier, 10, SiegePlanSafety.SafeHinterland, false, -1, 0));
        CitySiegeLiberationPlanModel siege = new CitySiegeLiberationPlanModel(cities, 0, 0, 0, 240);
        LiraSeasonalChronicleModel chronicle = LiraSeasonalChronicleModel.Empty();
        TenDiplomacyEventMatrixModel diplomacy = new TenDiplomacyEventMatrixModel();
        int mask = FourDlcLiveHubContractModel.MaskFromDlcs(new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" });
        HubSnapshot hub = new HubSnapshot(mask, new HubRecord[0]);
        int[] seenDiplomacy = new int[10], festivals = new int[6];
        bool funded = false;
        for (int day = 1; day <= 600; day++)
        {
            int season = ((day - 1) / 15) % 4, year = (day - 1) / 60;
            if (day % 5 == 0)
            {
                diplomacy = diplomacy.IssueAutomatic(day);
                TenDiplomacyLetter letter = diplomacy.Unread[0];
                int index = Int32.Parse(letter.EventId.Substring(1)) - 1;
                seenDiplomacy[index]++;
                TenDiplomacyOutcome outcome = TenDiplomacyEventCatalog.GetOutcome(letter.EventId, 0);
                int before = diplomacy.RewardTotal(outcome.Reward);
                diplomacy = diplomacy.Resolve(letter.Id, 0);
                Check(diplomacy.RewardTotal(outcome.Reward) == before + outcome.RewardCount, "diplomatic reward day " + day);
            }
            if ((day - 1) % 15 == 0)
            {
                int nation = ((day - 1) / 15) % 6;
                chronicle = chronicle.WithFestival(LiraSeasonalCatalogue.CreateFestival(year, (LiraSeason)season, (LiraCulture)nation));
                festivals[nation]++;
                hub = hub.Append(new HubRecord("ceremony-" + day, HubAction.Ceremony, Nations[nation], 0, new int[0]));
            }
            if (day % 60 == 0)
            {
                int years = day / 60;
                if (years == 1 || years == 3 || years == 5) chronicle = chronicle.WithMilestone(LiraSeasonalCatalogue.CreateMilestone(years, day));
                int nation = (years - 1) % 6;
                hub = hub.Append(new HubRecord("title-" + day, HubAction.Title, Nations[nation], 1, new int[0]));
                hub = hub.Append(new HubRecord("permit-" + day, HubAction.Permit, Nations[nation], 0, new int[0]));
                hub = hub.Append(new HubRecord("gene-" + day, HubAction.Genepack, Nations[nation], 0, new int[] { years }));
                hub = hub.Append(new HubRecord("scan-" + day, HubAction.OrbitalScan, "", 0, new int[0]));
            }
            if (day <= 120 && day % 10 == 0)
            {
                int index = day / 10 - 1;
                string id = CulturalQuestEconomyModel.Catalog[index].Id;
                quests.Accept(id, day); quests.Complete(id, "quest-" + day, day);
                Check(quests.Snapshot().Completed.Count == index + 1, "quest completed " + id);
            }
            if (day == 130)
            {
                siege = new CitySiegeLiberationPlanModel(cities, quests.Count("Steel"), quests.Count("Silver"), 0, 240);
                funded = true;
            }
            if (day >= 150 && day <= 450 && day % 60 == 30)
            {
                int index = (day - 150) / 60;
                string city = Nations[index] + "-1";
                siege = siege.IssueAlert(city, day, 2);
                Check(City(siege, city).Alert, "siege " + city);
            }
            if (day >= 151 && day <= 451 && day % 60 == 31)
            {
                int index = (day - 151) / 60;
                string city = Nations[index] + "-1";
                long before = siege.Steel;
                siege = siege.Relieve(city, SiegePlanRelief.SteelAirlift, 0);
                Check(!City(siege, city).Alert && siege.Steel == before - 30, "liberation " + city);
            }
            if (day % 30 == 0)
            {
                long tick = (long)day * 60000;
                logistics = logistics.Dispatch("food-" + day, "mine", "RawRice", 5, tick);
                logistics = logistics.Consume("eat-" + day, "mine", 5, tick);
                logistics = logistics.Produce("mine-" + day, "mine", tick).Produce("trade-" + day, "trade", tick);
                Check(logistics.SiteFood("mine") == 0, "food conservation " + day);
            }
            List<SpecialtyCityInput> inputs = new List<SpecialtyCityInput>();
            for (int n = 0; n < 6; n++) for (int tier = 1; tier <= 4; tier++)
            {
                int goodwill = diplomacy.GoodwillFor(Nations[n]) + quests.Snapshot().Goodwill[Nations[n]];
                inputs.Add(new SpecialtyCityInput((SpecialtyCulture)n, tier, Math.Min(100, goodwill), City(siege, Nations[n] + "-" + tier).Alert));
            }
            CitySpecialtyMarketModel market = new CitySpecialtyMarketModel(day, (SpecialtySeason)season, inputs);
            Check(market.Cities.Count == 24 && market.Day == day, "market day " + day);
            for (int n = 0; n < 6; n++)
                Check(market.Cities[n * 4].Input.Besieged == City(siege, Nations[n] + "-1").Alert &&
                    market.Cities[n * 4].Input.Friendship == Math.Min(100, diplomacy.GoodwillFor(Nations[n]) + quests.Snapshot().Goodwill[Nations[n]]), "market inputs " + day + "/" + n);
            if (day % 60 == 0 || day == 150 || day == 151)
            {
                string xml = CitySpecialtyMarketXmlCodec.Serialize(market);
                Check(xml == CitySpecialtyMarketXmlCodec.Serialize(CitySpecialtyMarketXmlCodec.Deserialize(xml)), "market XML " + day);
                xml = logistics.Serialize(); SpecialtyLogisticsModel loadedLogistics = SpecialtyLogisticsModel.Deserialize(xml); Check(xml == loadedLogistics.Serialize(), "logistics XML " + day);
                long nextTick = (long)(day + 3) * 60000;
                Check(logistics.Produce("probe", "mine", nextTick).Serialize() == loadedLogistics.Produce("probe", "mine", nextTick).Serialize(), "logistics continuation " + day);
                logistics = loadedLogistics;
                xml = diplomacy.Serialize(); TenDiplomacyEventMatrixModel loadedDiplomacy = TenDiplomacyEventMatrixModel.Deserialize(xml); Check(xml == loadedDiplomacy.Serialize(), "diplomacy XML " + day);
                TenDiplomacyEventMatrixModel nextDiplomacy = diplomacy.IssueNext(), loadedNextDiplomacy = loadedDiplomacy.IssueNext();
                Check(nextDiplomacy.Resolve(nextDiplomacy.Unread[0].Id, 1).Serialize() == loadedNextDiplomacy.Resolve(loadedNextDiplomacy.Unread[0].Id, 1).Serialize(), "diplomacy continuation " + day);
                diplomacy = loadedDiplomacy;
                xml = CulturalQuestEconomyXml.Encode(quests); CulturalQuestEconomyModel loadedQuests = CulturalQuestEconomyXml.Decode(xml); Check(xml == CulturalQuestEconomyXml.Encode(loadedQuests), "quest XML " + day);
                if (day == 60)
                {
                    CulturalQuestEconomyModel probe = quests;
                    string nextQuest = CulturalQuestEconomyModel.Catalog[6].Id;
                    probe.Accept(nextQuest, day + 1); probe.Complete(nextQuest, "probe", day + 1);
                    loadedQuests.Accept(nextQuest, day + 1); loadedQuests.Complete(nextQuest, "probe", day + 1);
                    Check(CulturalQuestEconomyXml.Encode(probe) == CulturalQuestEconomyXml.Encode(loadedQuests), "quest continuation");
                    loadedQuests = CulturalQuestEconomyXml.Decode(xml);
                }
                quests = loadedQuests;
                xml = CitySiegeLiberationPlanXml.Serialize(siege); CitySiegeLiberationPlanModel loadedSiege = CitySiegeLiberationPlanXml.Deserialize(xml); Check(xml == CitySiegeLiberationPlanXml.Serialize(loadedSiege), "siege XML " + day);
                string probeCity = City(siege, "skymark-4").Alert ? "forge-4" : "skymark-4";
                Check(CitySiegeLiberationPlanXml.Serialize(siege.IssueAlert(probeCity, day + 1, 1)) == CitySiegeLiberationPlanXml.Serialize(loadedSiege.IssueAlert(probeCity, day + 1, 1)), "siege continuation " + day);
                siege = loadedSiege;
                xml = LiraSeasonalChronicleXml.Serialize(chronicle); LiraSeasonalChronicleModel loadedChronicle = LiraSeasonalChronicleXml.Deserialize(xml); Check(xml == LiraSeasonalChronicleXml.Serialize(loadedChronicle), "chronicle XML " + day);
                LiraFestival probeFestival = LiraSeasonalCatalogue.CreateFestival(100, LiraSeason.Spring, LiraCulture.Forge);
                Check(LiraSeasonalChronicleXml.Serialize(chronicle.WithFestival(probeFestival)) == LiraSeasonalChronicleXml.Serialize(loadedChronicle.WithFestival(probeFestival)), "chronicle continuation " + day);
                chronicle = loadedChronicle;
                xml = FourDlcLiveHubXml.Serialize(hub); HubSnapshot loadedHub = FourDlcLiveHubXml.Deserialize(xml); Check(xml == FourDlcLiveHubXml.Serialize(loadedHub), "hub XML " + day);
                HubRecord probeHub = new HubRecord("probe", HubAction.Permit, "forge", 0, new int[0]);
                Check(FourDlcLiveHubXml.Serialize(hub.Append(probeHub)) == FourDlcLiveHubXml.Serialize(loadedHub.Append(probeHub)), "hub continuation " + day);
                hub = loadedHub;
            }
            long population = siege.Sheltered;
            foreach (SiegePlanCity city in siege.Cities) population += city.Residents;
            Check(population == 240 && siege.InitialPopulation == 240, "population day " + day);
        }
        Check(funded && seedSteel == 90 && seedSilver == 320, "production funds quest inventory");
        Check(quests.Snapshot().Completed.Count == 12 && quests.Snapshot().Active.Count == 0, "all quests completed");
        Check(siege.Steel == quests.Count("Steel") - 180 && siege.Silver == quests.Count("Silver"), "quest resources fund six liberations");
        Check(chronicle.Festivals.Count == 40 && chronicle.Milestones.Count == 3, "ten year chronicle");
        Check(diplomacy.ResolvedCount == 120 && diplomacy.Unread.Count == 0, "diplomacy resolved");
        for (int i = 0; i < 10; i++) Check(seenDiplomacy[i] == 12, "diplomacy coverage " + i);
        for (int i = 0; i < 6; i++) Check(festivals[i] > 0 && !City(siege, Nations[i] + "-1").Alert, "nation coverage " + Nations[i]);
        Check(hub.Mask == 15 && hub.History.Count == 80 && hub.AvailableHistory().Count == 80, "four hub histories");
        Check(logistics.HomeFood("RawRice") == 900 && logistics.Produced("Steel") == 1890 && logistics.Produced("Silver") == 6720, "ten year logistics totals");
    }
    public static int Main()
    {
        try { Run(); } catch (Exception ex) { failed++; Console.Error.WriteLine("Unexpected: " + ex); }
        Console.WriteLine("Batch 144a: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
