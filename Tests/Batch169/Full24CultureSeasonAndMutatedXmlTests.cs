using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;
using Inheritance.Colony;
using Inheritance.World;

internal static class Full24CultureSeasonAndMutatedXmlTests
{
    private static int passed, failed;
    private static readonly string[] Names = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
    private static readonly string Excluded = new string(new char[] { (char)65, (char)110, (char)111, (char)109, (char)97, (char)108, (char)121 });
    private delegate void Read(string xml);
    private sealed class Sample
    {
        internal string Name, Xml, Mode;
        internal Read Reader;
        internal Sample(string name, string xml, string mode, Read reader) { Name = name; Xml = xml; Mode = mode; Reader = reader; }
    }
    private static void Check(bool condition, string label)
    {
        if (condition) passed++; else { failed++; Console.Error.WriteLine("FAIL: " + label); }
    }
    private static void Reject(Read reader, string xml, string label)
    {
        try { reader(xml); Check(false, label + " accepted"); }
        catch (ArgumentException) { Check(true, label); }
        catch (FormatException) { Check(true, label); }
        catch (InvalidOperationException) { Check(true, label); }
        catch (XmlException) { Check(true, label); }
        catch (OverflowException) { Check(true, label); }
        catch (InvalidDataException) { Check(true, label); }
    }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
        using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
        return doc;
    }
    private static string Hash(string value)
    {
        using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
    }
    private static string Rehash(XmlDocument doc, string mode)
    {
        XmlElement root = doc.DocumentElement;
        string attribute = mode == "quest" ? "digest" : "sha256";
        string payload;
        if (mode == "whole")
        {
            XmlDocument copy = Parse(doc.OuterXml); copy.DocumentElement.RemoveAttribute(attribute); payload = copy.OuterXml;
        }
        else payload = (mode == "quest" ? "CulturalQuestEconomy-v1:" : "") + root.InnerXml;
        root.SetAttribute(attribute, Hash(payload));
        return doc.OuterXml;
    }
    private static List<Sample> MakeSamples()
    {
        List<Sample> s = new List<Sample>();
        List<SpecialtyCityInput> marketInputs = new List<SpecialtyCityInput>();
        List<SiegePlanCity> cities = new List<SiegePlanCity>();
        for (int c = 0; c < 6; c++) for (int t = 1; t <= 4; t++)
        {
            marketInputs.Add(new SpecialtyCityInput((SpecialtyCulture)c, t, 0, false));
            cities.Add(new SiegePlanCity(Names[c] + "-" + t.ToString(CultureInfo.InvariantCulture), 10, SiegePlanSafety.SafeHinterland, false, -1, 0));
        }
        s.Add(new Sample("market", CitySpecialtyMarketXmlCodec.Serialize(new CitySpecialtyMarketModel(1, SpecialtySeason.Spring, marketInputs)), "whole", delegate(string x) { CitySpecialtyMarketXmlCodec.Deserialize(x); }));
        LiraSeasonalChronicleModel chronicle = LiraSeasonalChronicleModel.Empty().WithFestival(LiraSeasonalCatalogue.CreateFestival(0, LiraSeason.Spring, LiraCulture.Starmound)).WithMilestone(LiraSeasonalCatalogue.CreateMilestone(1, 60));
        s.Add(new Sample("chronicle", LiraSeasonalChronicleXml.Serialize(chronicle), "whole", delegate(string x) { LiraSeasonalChronicleXml.Deserialize(x); }));
        s.Add(new Sample("backstory", CultureBackstoryAndNamingModel.Serialize(CultureBackstoryAndNamingModel.CreateDefault()), "body", delegate(string x) { CultureBackstoryAndNamingModel.Deserialize(x); }));
        CulturalQuestEconomyModel quest = new CulturalQuestEconomyModel(new CulturalEconomyItem[] { new CulturalEconomyItem("Steel", 1000), new CulturalEconomyItem("WoodLog", 1000), new CulturalEconomyItem("Silver", 1000) });
        quest.Accept(CulturalQuestEconomyModel.Catalog[0].Id, 1);
        s.Add(new Sample("quest", CulturalQuestEconomyXml.Encode(quest), "quest", delegate(string x) { CulturalQuestEconomyXml.Decode(x); }));
        Dictionary<string, IEnumerable<string>> graph = new Dictionary<string, IEnumerable<string>>();
        graph.Add(CooperativeTechExchangeGraphModel.Pacts[1].ResearchId, new string[] { CooperativeTechExchangeGraphModel.Pacts[0].ResearchId });
        CooperativeTechExchangeGraphModel exchange = new CooperativeTechExchangeGraphModel(150, graph).Sign(CooperativeTechExchangeGraphModel.Pacts[0].ResearchId, 10, 10);
        s.Add(new Sample("exchange", exchange.ToXml(), "body", delegate(string x) { CooperativeTechExchangeGraphModel.FromXml(x); }));
        s.Add(new Sample("siege", CitySiegeLiberationPlanXml.Serialize(new CitySiegeLiberationPlanModel(cities, 100, 100, 0, 240)), "body", delegate(string x) { CitySiegeLiberationPlanXml.Deserialize(x); }));
        HubSnapshot hub = new HubSnapshot(15, new HubRecord[0]).Append(new HubRecord("gene", HubAction.Genepack, "forge", 0, new int[] { 1, 2 }));
        s.Add(new Sample("hub", FourDlcLiveHubXml.Serialize(hub), "body", delegate(string x) { FourDlcLiveHubXml.Deserialize(x); }));
        SpecialtyLogisticsModel logistics = new SpecialtyLogisticsModel(new SpecialtyItem[] { new SpecialtyItem("RawRice", 100) }, new SpecialtySite[] { new SpecialtySite("mine", SpecialtyKind.Mining) }).Produce("production", "mine", 0);
        s.Add(new Sample("logistics", logistics.Serialize(), "body", delegate(string x) { SpecialtyLogisticsModel.Deserialize(x); }));
        TenDiplomacyEventMatrixModel diplomacy = new TenDiplomacyEventMatrixModel().IssueNext().IssueNext();
        s.Add(new Sample("diplomacy", diplomacy.Serialize(), "whole", delegate(string x) { TenDiplomacyEventMatrixModel.Deserialize(x); }));
        List<TerritoryProfile> profiles = new List<TerritoryProfile>(); List<TerritoryTile> tiles = new List<TerritoryTile>();
        for (int i = 0; i < 6; i++)
        {
            profiles.Add(new TerritoryProfile(((LiraCulture)i).ToString(), "Temperate", i, 0, false, false));
            int[] distances = new int[6]; for (int j = 0; j < 6; j++) distances[j] = i == j ? 0 : 10;
            tiles.Add(new TerritoryTile(i, "Temperate", 0, false, false, distances));
        }
        s.Add(new Sample("territory", TerritoryBiomeClusteringModel.Serialize(TerritoryBiomeClusteringModel.Create(profiles, tiles, 1, 0, 1, 2, 3)), "body", delegate(string x) { TerritoryBiomeClusteringModel.Deserialize(x); }));
        s.Add(new Sample("swarm", ReductionSwarmSevenUnitXmlCodec.Serialize(ReductionSwarmSevenUnitModel.CreateDefault(SevenUnitThreat.High)), "body", delegate(string x) { ReductionSwarmSevenUnitXmlCodec.Deserialize(x); }));
        WorkshopPackageAuditSnapshot workshop = new WorkshopPackageAuditSnapshot(new WorkshopAuditFile[] { new WorkshopAuditFile("Inheritance.Core/a.txt", Encoding.UTF8.GetBytes("content")), new WorkshopAuditFile("Inheritance.Core/b.txt", Encoding.UTF8.GetBytes("other")) }, true);
        s.Add(new Sample("workshop", WorkshopPackageAuditXml.Write(workshop), "whole", delegate(string x) { WorkshopPackageAuditXml.Read(x); }));
        return s;
    }
    private static SiegePlanCity City(CitySiegeLiberationPlanModel state, string id)
    {
        foreach (SiegePlanCity city in state.Cities) if (city.Id == id) return city;
        throw new InvalidOperationException("Missing city: " + id);
    }
    private static void Integration()
    {
        SpecialtyLogisticsModel logistics = new SpecialtyLogisticsModel(
            new SpecialtyItem[] { new SpecialtyItem("RawRice", 1000) },
            new SpecialtySite[] { new SpecialtySite("mine", SpecialtyKind.Mining), new SpecialtySite("trade", SpecialtyKind.Trading) });
        logistics = logistics.Produce("initial-mine", "mine", 0).Produce("initial-trade", "trade", 0);
        long seedSteel = logistics.Produced("Steel"), seedSilver = logistics.Produced("Silver");
        CulturalQuestEconomyModel quests = new CulturalQuestEconomyModel(new CulturalEconomyItem[] {
            new CulturalEconomyItem("Steel", 10000 + seedSteel), new CulturalEconomyItem("WoodLog", 10000), new CulturalEconomyItem("Silver", 10000 + seedSilver) });
        List<SiegePlanCity> cities = new List<SiegePlanCity>();
        foreach (string nation in Names) for (int tier = 1; tier <= 4; tier++)
            cities.Add(new SiegePlanCity(nation + "-" + tier, 10, SiegePlanSafety.SafeHinterland, false, -1, 0));
        CitySiegeLiberationPlanModel siege = new CitySiegeLiberationPlanModel(cities, 0, 0, 0, 240);
        LiraSeasonalChronicleModel chronicle = LiraSeasonalChronicleModel.Empty();
        TenDiplomacyEventMatrixModel diplomacy = new TenDiplomacyEventMatrixModel();
        int mask = FourDlcLiveHubContractModel.MaskFromDlcs(new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" });
        HubSnapshot hub = new HubSnapshot(mask, new HubRecord[0]);
        int[] seenDiplomacy = new int[10], festivals = new int[6]; bool[,] seen = new bool[6, 4];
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
                int nation = (year + season) % 6;
                chronicle = chronicle.WithFestival(LiraSeasonalCatalogue.CreateFestival(year, (LiraSeason)season, (LiraCulture)nation));
                LiraFestival actual = chronicle.Festivals[chronicle.Festivals.Count - 1];
                Check((int)actual.Culture == nation && (int)actual.Season == season, "festival identity " + day);
                seen[(int)actual.Culture, (int)actual.Season] = true;
                festivals[nation]++;
                hub = hub.Append(new HubRecord("ceremony-" + day, HubAction.Ceremony, Names[nation], 0, new int[0]));
            }
            if (day % 60 == 0)
            {
                int years = day / 60;
                if (years == 1 || years == 3 || years == 5) chronicle = chronicle.WithMilestone(LiraSeasonalCatalogue.CreateMilestone(years, day));
                int nation = (years - 1) % 6;
                hub = hub.Append(new HubRecord("title-" + day, HubAction.Title, Names[nation], 1, new int[0]));
                hub = hub.Append(new HubRecord("permit-" + day, HubAction.Permit, Names[nation], 0, new int[0]));
                hub = hub.Append(new HubRecord("gene-" + day, HubAction.Genepack, Names[nation], 0, new int[] { years }));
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
                string city = Names[index] + "-1";
                siege = siege.IssueAlert(city, day, 2);
                Check(City(siege, city).Alert, "siege " + city);
            }
            if (day >= 151 && day <= 451 && day % 60 == 31)
            {
                int index = (day - 151) / 60;
                string city = Names[index] + "-1";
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
                int goodwill = diplomacy.GoodwillFor(Names[n]) + quests.Snapshot().Goodwill[Names[n]];
                inputs.Add(new SpecialtyCityInput((SpecialtyCulture)n, tier, Math.Min(100, goodwill), City(siege, Names[n] + "-" + tier).Alert));
            }
            CitySpecialtyMarketModel market = new CitySpecialtyMarketModel(day, (SpecialtySeason)season, inputs);
            Check(market.Cities.Count == 24 && market.Day == day, "market day " + day);
            for (int n = 0; n < 6; n++)
                Check(market.Cities[n * 4].Input.Besieged == City(siege, Names[n] + "-1").Alert &&
                    market.Cities[n * 4].Input.Friendship == Math.Min(100, diplomacy.GoodwillFor(Names[n]) + quests.Snapshot().Goodwill[Names[n]]), "market inputs " + day + "/" + n);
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
        for (int c = 0; c < 6; c++) for (int s = 0; s < 4; s++) Check(seen[c, s], "reached " + Names[c] + "/" + (LiraSeason)s);
        try { FourDlcLiveHubContractModel.MaskFromDlcs(new string[] { Excluded }); Check(false, "excluded DLC accepted"); }
        catch (ArgumentException) { Check(true, "excluded DLC rejected"); }
        Check(funded && seedSteel == 90 && seedSilver == 320, "production funds quest inventory");
        Check(quests.Snapshot().Completed.Count == 12 && quests.Snapshot().Active.Count == 0, "all quests completed");
        Check(siege.Steel == quests.Count("Steel") - 180 && siege.Silver == quests.Count("Silver"), "quest resources fund six liberations");
        Check(chronicle.Festivals.Count == 40 && chronicle.Milestones.Count == 3, "ten year chronicle");
        Check(diplomacy.ResolvedCount == 120 && diplomacy.Unread.Count == 0, "diplomacy resolved");
        for (int i = 0; i < 10; i++) Check(seenDiplomacy[i] == 12, "diplomacy coverage " + i);
        for (int i = 0; i < 6; i++) Check(festivals[i] > 0 && !City(siege, Names[i] + "-1").Alert, "nation coverage " + Names[i]);
        Check(hub.Mask == 15 && hub.History.Count == 80 && hub.AvailableHistory().Count == 80, "four hub histories");
        Check(logistics.HomeFood("RawRice") == 900 && logistics.Produced("Steel") == 1890 && logistics.Produced("Silver") == 6720, "ten year logistics totals");
    }
    private static string ElementPath(XmlElement element)
    {
        string path = "";
        XmlNode node = element;
        while (node is XmlElement)
        {
            path = "/" + node.Name + path;
            node = node.ParentNode;
        }
        return path;
    }
    private static void Mutate(Sample sample)
    {
        sample.Reader(sample.Xml);
        Check(Rehash(Parse(sample.Xml), sample.Mode) == sample.Xml, sample.Name + " independent digest");
        Reject(sample.Reader, "<!DOCTYPE root [<!ENTITY x SYSTEM 'file:///missing'>]>" + sample.Xml, sample.Name + " DTD");
        XmlDocument baseline = Parse(sample.Xml); XmlNodeList all = baseline.SelectNodes("//*");
        HashSet<string> fields = new HashSet<string>(); HashSet<string> elements = new HashSet<string>();
        for (int index = 0; index < all.Count; index++)
        {
            XmlElement element = (XmlElement)all[index]; string path = ElementPath(element);
            if (index != 0 && elements.Add(path))
            {
                XmlDocument changed = Parse(sample.Xml); XmlElement target = (XmlElement)changed.SelectNodes("//*")[index];
                XmlElement bad = changed.CreateElement("unexpected"); bad.InnerText = target.InnerText; target.ParentNode.ReplaceChild(bad, target);
                Reject(sample.Reader, Rehash(changed, sample.Mode), sample.Name + " element " + path);
                if (element.ChildNodes.Count == 1 && element.FirstChild.NodeType == XmlNodeType.Text)
                {
                    changed = Parse(sample.Xml); target = (XmlElement)changed.SelectNodes("//*")[index]; target.InnerText = Excluded;
                    Reject(sample.Reader, Rehash(changed, sample.Mode), sample.Name + " invalid text " + path);
                }
            }
            foreach (XmlAttribute attribute in element.Attributes)
            {
                string key = path + "/@" + attribute.Name;
                if (!fields.Add(key)) continue;
                XmlDocument changed = Parse(sample.Xml); XmlElement target = (XmlElement)changed.SelectNodes("//*")[index];
                if (index == 0 && (attribute.Name == "sha256" || attribute.Name == "digest"))
                {
                    target.SetAttribute(attribute.Name, "0"); Reject(sample.Reader, changed.OuterXml, sample.Name + " digest");
                }
                else
                {
                    target.RemoveAttribute(attribute.Name);
                    Reject(sample.Reader, Rehash(changed, sample.Mode), sample.Name + " missing " + key);
                    changed = Parse(sample.Xml); target = (XmlElement)changed.SelectNodes("//*")[index];
                    target.SetAttribute(attribute.Name, Excluded);
                    Reject(sample.Reader, Rehash(changed, sample.Mode), sample.Name + " invalid " + key);
                }
            }
        }
        Console.WriteLine(sample.Name + ": " + fields.Count + " attribute paths, " + elements.Count + " child paths");
    }
    private static void DigestIsNotAuthentication(Sample sample)
    {
        XmlDocument changed = Parse(sample.Xml);
        XmlElement record = changed.SelectSingleNode("/snapshot/hub/record") as XmlElement;
        Check(record != null, "valid rehashed edit fixture");
        if (record == null) return;
        record.SetAttribute("id", "gene-altered");
        Reject(sample.Reader, changed.OuterXml, "valid edit with stale digest");
        string rehashed = Rehash(changed, sample.Mode);
        HubSnapshot loaded = FourDlcLiveHubXml.Deserialize(rehashed);
        Check(loaded.History.Count == 1 && loaded.History[0].Id == "gene-altered", "valid rehashed edit accepted; digest is not authentication");
    }
    private static void Structural(Sample sample, string duplicatePath, string orderPath, string boundaryPath, string boundaryAttribute, string boundaryValue)
    {
        XmlDocument doc = Parse(sample.Xml); XmlNode node = doc.SelectSingleNode(duplicatePath);
        Check(node != null, sample.Name + " duplicate fixture");
        if (node != null)
        {
            node.ParentNode.InsertAfter(node.CloneNode(true), node);
            Reject(sample.Reader, Rehash(doc, sample.Mode), sample.Name + " duplicate");
        }
        doc = Parse(sample.Xml); XmlNode parent = doc.SelectSingleNode(orderPath);
        Check(parent != null && parent.ChildNodes.Count >= 2, sample.Name + " order fixture");
        if (parent != null && parent.ChildNodes.Count >= 2)
        {
            parent.InsertBefore(parent.ChildNodes[1], parent.ChildNodes[0]);
            Reject(sample.Reader, Rehash(doc, sample.Mode), sample.Name + " order");
        }
        doc = Parse(sample.Xml); XmlElement element = doc.SelectSingleNode(boundaryPath) as XmlElement;
        Check(element != null && element.HasAttribute(boundaryAttribute), sample.Name + " boundary fixture");
        if (element != null && element.HasAttribute(boundaryAttribute))
        {
            element.SetAttribute(boundaryAttribute, boundaryValue);
            Reject(sample.Reader, Rehash(doc, sample.Mode), sample.Name + " boundary");
        }
    }
    private static void StructuralCases(List<Sample> samples)
    {
        Structural(samples[0], "/citySpecialtyMarket/city[1]", "/citySpecialtyMarket", "/citySpecialtyMarket/city[1]", "tier", "5");
        Structural(samples[1], "/liraChronicle/festivals/festival", "/liraChronicle", "/liraChronicle/festivals/festival", "year", "-1");
        Structural(samples[2], "/snapshot/catalog/story[1]", "/snapshot/catalog", "/snapshot/catalog/story[1]/skill", "offset", "999999999999999999999");
        Structural(samples[3], "/CulturalQuestEconomy/State/Inventory/Item[1]", "/CulturalQuestEconomy/State", "/CulturalQuestEconomy/State/Inventory/Item[1]", "count", "-1");
        Structural(samples[4], "/exchange/state/research[1]", "/exchange/state", "/exchange/state", "initialSilver", "-1");
        Structural(samples[5], "/snapshot/siegePlan/city[1]", "/snapshot/siegePlan", "/snapshot/siegePlan/city[1]", "residents", "-1");
        Structural(samples[6], "/snapshot/hub/record[1]", "/snapshot/hub/record[1]", "/snapshot/hub", "mask", "16");
        Structural(samples[7], "/snapshot/logistics/inventory/food[1]", "/snapshot/logistics", "/snapshot/logistics/inventory/food[1]", "quantity", "-1");
        Structural(samples[8], "/diplomacy/command[1]", "/diplomacy", "/diplomacy/command[1]", "id", "0");
        Structural(samples[9], "/snapshot/territory/profile[1]", "/snapshot/territory", "/snapshot/territory", "min", "0");
        Structural(samples[10], "/snapshot/swarm/unit[1]", "/snapshot/swarm", "/snapshot/swarm/unit[1]", "count", "10001");
        Structural(samples[11], "/workshopAudit/file[1]", "/workshopAudit", "/workshopAudit", "complete", "2");
    }
    public static int Main()
    {
        try { Integration(); List<Sample> samples = MakeSamples(); Check(samples.Count == 12, "12 model fixtures"); foreach (Sample sample in samples) Mutate(sample); StructuralCases(samples); DigestIsNotAuthentication(samples[6]); }
        catch (Exception ex) { failed++; Console.Error.WriteLine("Unexpected: " + ex); }
        Console.WriteLine("Batch 169b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
