using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;
using Inheritance.Colony;

// Offline synthetic orchestration; the individual models are not a shared game save.
public static class TwentyYearGrandCampaignStressTests
{
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static int passed, failed;

    private static void Check(bool ok, string label)
    {
        if (ok) passed++;
        else { failed++; Console.Error.WriteLine("FAIL: " + label); }
    }

    private static string Hash(string value)
    {
        using (SHA256 sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
    }

    private static void RoundTrip(string label, string xml, string restored)
    {
        Check(xml == restored, label + " XML");
        Check(Hash(xml) == Hash(restored), label + " SHA-256");
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        using (StringReader text = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(text, settings))
            while (reader.Read()) { }
    }

    private static void RejectInvalidDlc()
    {
        bool rejected = false;
        string forbidden = new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' });
        try { OpeningChronicleCatalogue.ValidateDlcs(new string[] { forbidden }); }
        catch (ArgumentException) { rejected = true; }
        Check(rejected, "unsupported DLC rejected");
    }

    private static void StaticModels()
    {
        List<MetabolismXenotype> genes = new List<MetabolismXenotype>();
        for (int i = 0; i < 16; i++) genes.Add(new MetabolismXenotype("x" + i.ToString("D2", CultureInfo.InvariantCulture), i < 6, new MetabolismGene[] { new MetabolismGene("base", -4, new string[0]) }));
        XenotypeMetabolismBalanceModel metabolism = new XenotypeMetabolismBalanceModel(genes, new MetabolismGene[0]);
        Check(metabolism.Assess().Count == 16, "metabolism catalogue");
        RoundTrip("metabolism", metabolism.ToXml(), XenotypeMetabolismBalanceModel.FromXml(metabolism.ToXml()).ToXml());
        List<ArsenalMeasurement> measurements = new List<ArsenalMeasurement>();
        foreach (ArsenalItemSpec item in CulturalArsenalTacticalProfileModel.Catalogue)
        {
            if (item.Kind == ArsenalItemKind.Melee) measurements.Add(new ArsenalMeasurement(item.Id, 10, 12, 2, 0.5, 3, 0, 0));
            else if (item.Kind == ArsenalItemKind.Ranged) measurements.Add(new ArsenalMeasurement(item.Id, 10, 12, 2, 0.5, 3, item.ExpectedRange, 0));
            else measurements.Add(new ArsenalMeasurement(item.Id, 10, 0, 0, 0, 0, 0, 5));
        }
        List<ArsenalBounds> bounds = new List<ArsenalBounds>();
        for (int i = 0; i < 4; i++)
        {
            ArsenalItemKind kind = (ArsenalItemKind)i;
            bounds.Add(new ArsenalBounds(kind, "Cost", 10, 10));
            bounds.Add(new ArsenalBounds(kind, "Efficiency", 0, 1));
            if (i < 2) bounds.Add(new ArsenalBounds(kind, "Dps", 4, 4));
            else bounds.Add(new ArsenalBounds(kind, "Utility", 5, 5));
            if (i == 1) bounds.Add(new ArsenalBounds(kind, "Range", 16, 40));
        }
        CulturalArsenalTacticalProfileModel arsenal = new CulturalArsenalTacticalProfileModel(measurements, bounds, Dlcs);
        Check(arsenal.FindOutliers().Count == 0, "arsenal supplied bounds");
        string[] catalogue = CulturalOrderEconomyModel.CatalogueDefNames();
        for (int n = 0; n < 6; n++) for (int i = 0; i < 4; i++) Check(CulturalArsenalTacticalProfileModel.Find(catalogue[n * 6 + i]) != null, "order references arsenal");
        RoundTrip("arsenal", arsenal.ToXml(), CulturalArsenalTacticalProfileModel.FromXml(arsenal.ToXml()).ToXml());
        string root = ModLoadOrderDiagnosticsModel.ImplicitRootXml;
        string[] packages = { "inheritance.core", "inheritance.world", "inheritance.colony" };
        ModLoadOrderDiagnosticsModel load = ModLoadOrderDiagnosticsModel.Create(15, false, packages, root, root, root);
        Check(load.DlcMask == 15 && load.Diagnose().Count == 0, "load order");
        RoundTrip("load order", load.ToXml(), ModLoadOrderDiagnosticsModel.FromXml(load.ToXml()).ToXml());
        string[] skills = { "Shooting", "Melee", "Construction", "Mining", "Cooking", "Plants", "Animals", "Crafting", "Artistic", "Medical", "Social", "Intellectual" };
        List<BackstorySkillWorkTags> maps = new List<BackstorySkillWorkTags>();
        foreach (string skill in skills) maps.Add(new BackstorySkillWorkTags(skill, new string[] { "Work_" + skill }));
        BackstoryCompatibilitySnapshot stories = new BackstoryCompatibilitySnapshot(BackstoryTraitCompatibilityModel.CreateDefaultStories(), new BackstoryCompatibilityTrait[] { new BackstoryCompatibilityTrait("Capable", new string[0], new string[0], new BackstorySkillOffset[0]) }, maps);
        foreach (string culture in Names) Check(BackstoryTraitCompatibilityModel.Evaluate(stories, culture + "_Guard_Childhood", culture + "_Guard_Adulthood", new string[] { "Capable" }).Compatible, "culture backstory " + culture);
        RoundTrip("backstory", BackstoryCompatibilityXml.Serialize(stories), BackstoryCompatibilityXml.Serialize(BackstoryCompatibilityXml.Deserialize(BackstoryCompatibilityXml.Serialize(stories))));
        List<ArtAtlasObservation> assets = new List<ArtAtlasObservation>();
        foreach (ArtAtlasSpec spec in ArtAssetManifestAndAtlasModel.CreateCatalog()) assets.Add(new ArtAtlasObservation(spec.Path, spec.Reference, spec.Width, spec.Height, true, spec.RequireTransparentPixel ? 1 : 0, new string('A', 64)));
        ArtAtlasSnapshot atlas = new ArtAtlasSnapshot(assets);
        RoundTrip("atlas", ArtAtlasSnapshotXml.Serialize(atlas), ArtAtlasSnapshotXml.Serialize(ArtAtlasSnapshotXml.Deserialize(ArtAtlasSnapshotXml.Serialize(atlas))));
        List<WorkshopMetadataInput> metadata = new List<WorkshopMetadataInput>();
        foreach (string package in packages) metadata.Add(new WorkshopMetadataInput(package, "<ModMetaData><packageId>" + package + "</packageId></ModMetaData>", root, new byte[] { 1 }, "English", "Japanese"));
        WorkshopMetadataSnapshot workshop = new WorkshopMetadataSnapshot(metadata, 1, 30);
        Check(!WorkshopMetadataValidator.Inspect(workshop).Passed, "synthetic incomplete metadata remains invalid");
        RoundTrip("workshop", WorkshopMetadataXml.Write(workshop), WorkshopMetadataXml.Write(WorkshopMetadataXml.Read(WorkshopMetadataXml.Write(workshop))));
    }

    private static string Run(bool reload)
    {
        OpeningChronicleCatalogue.ValidateDlcs(Dlcs);
        RejectInvalidDlc();
        StaticModels();
        int[,] coverage = new int[6, 4];
        TradeCaravanNation[] nations = new TradeCaravanNation[6];
        for (int i = 0; i < 6; i++) nations[i] = new TradeCaravanNation(Names[i], 50);
        TradeCaravanScheduleModel trade = new TradeCaravanScheduleModel(nations, -1, -1);
        SixNationTreatyAndCouncilBalanceModel council = new SixNationTreatyAndCouncilBalanceModel(10000, new int[] { 50, 50, 50, 50, 50, 50 });
        for (int i = 0; i < 6; i++) council.Sign(Names[i], BalanceTreaty.Trade, false, 0);
        MultiYearDiplomacyStabilityModel diplomacy = new MultiYearDiplomacyStabilityModel(new int[15]);
        DistrictEconomyFlowModel economy = new DistrictEconomyFlowModel(100000, Dlcs, new DistrictEconomyEvent[0]);
        LiveSidebarAlertModel sidebar = new LiveSidebarAlertModel();
        DelegatedIncidentRecoveryModel incidents = new DelegatedIncidentRecoveryModel();
        OpeningLetterAndMilestoneDirectorModel chronicle = OpeningLetterAndMilestoneDirectorModel.Create("mixed_six");
        ProsperityVictoryArcAuditModel prosperity = new ProsperityVictoryArcAuditModel(Dlcs);
        OpeningChronicleTemplate letter;
        chronicle = chronicle.TryOpening(120, false, false, out letter);
        Check(letter != null, "opening");
        int seasons = 0;
        for (int day = 1; day <= 1200; day++)
        {
            int season = ((day - 1) / 15) % 4;
            int year = (day - 1) / 60;
            if (day <= 600 && day % 5 == 0)
                diplomacy = diplomacy.Advance(diplomacy.NextEventId, 0, 0);
            if ((day - 1) % 15 == 0)
            {
                seasons++;
                chronicle = chronicle.TryFestival(year, (OpeningChronicleSeason)season, day * 60000, true, false, out letter);
                Check(letter != null, "festival " + day);
                council.ClaimDividend(day);
                for (int n = 0; n < 6; n++)
                {
                    if (n != (year + season) % 6) continue;
                    int goodwill = council.Goodwill(Names[n]);
                    trade = trade.WithGoodwill(Names[n], goodwill);
                    TradeCaravanVisit visit = trade.Visit(Names[n], (long)day * 60000, (TradeCaravanSeason)season, day + n);
                    trade = visit.State;
                    coverage[n, season]++;
                    Check(visit.Stock.Count == 3, "trade stock " + day + "/" + Names[n]);
                    AlliedReinforcementScoreModel reinforcement = new AlliedReinforcementScoreModel("aid-" + day + "-" + n, (AlliedReinforcementCulture)n, 100, season * 10, goodwill, Dlcs);
                    RoundTrip("reinforcement", reinforcement.ToXml(), AlliedReinforcementScoreModel.FromXml(reinforcement.ToXml()).ToXml());
                }
                int city = ((year + season) % 6) * 4 + season;
                RelayCultureConfiguration[] configs = new RelayCultureConfiguration[6];
                RelayNetworkLink[] links = new RelayNetworkLink[6];
                RelayScanRequest[] scans = new RelayScanRequest[6];
                for (int n = 0; n < 6; n++)
                {
                    configs[n] = new RelayCultureConfiguration(Names[n], true, true, 100, true, true, 200);
                    links[n] = new RelayNetworkLink(Names[n] + "/Ground", Names[n] + "/Orbital");
                    scans[n] = new RelayScanRequest("scan-" + n, Names[n], council.Goodwill(Names[n]));
                }
                OdysseyOrbitalRelayNetworkModel relay = new OdysseyOrbitalRelayNetworkModel(true, configs, links, scans);
                Check(relay.Connected(Names[city / 4]), "relay connected");
                RoundTrip("relay", OdysseyOrbitalRelayNetworkXml.Serialize(relay), OdysseyOrbitalRelayNetworkXml.Serialize(OdysseyOrbitalRelayNetworkXml.Deserialize(OdysseyOrbitalRelayNetworkXml.Serialize(relay))));
                economy = economy.Apply(new DistrictEconomyEvent("visit-" + day, DistrictAction.Visit, day, city, DistrictMerchant.Caravan, 0));
                List<CulturalOrderQuoteInput> quotes = new List<CulturalOrderQuoteInput>();
                string[] defs = CulturalOrderEconomyModel.CatalogueDefNames();
                for (int i = 0; i < defs.Length; i++) quotes.Add(new CulturalOrderQuoteInput(defs[i], 200f, 200m, council.Goodwill(Names[i / 6]), true, true));
                CulturalOrderEconomyModel orders = new CulturalOrderEconomyModel(quotes);
                Check(orders.AllNoProfitUnderAssumptions, "order margin " + day);
                RoundTrip("orders", orders.ToXml(), CulturalOrderEconomyModel.FromXml(orders.ToXml()).ToXml());
                SeasonalFoodSite site = new SeasonalFoodSite(Names[city / 4], SeasonalFoodSpecialty.Farming, 2, 100, 1, 2, 3, 4, 125, new SeasonalFoodShipment[0]);
                SeasonalFoodAndHeatingModel food = new SeasonalFoodAndHeatingModel(day - 1, new SeasonalFoodSite[] { site });
                Check((int)food.Season == season, "season alignment " + day);
                RoundTrip("food", SeasonalFoodAndHeatingXmlCodec.Serialize(food), SeasonalFoodAndHeatingXmlCodec.Serialize(SeasonalFoodAndHeatingXmlCodec.Deserialize(SeasonalFoodAndHeatingXmlCodec.Serialize(food))));
                sidebar.Evaluate(day * 60000, new SidebarAlertInput(new string[0], food.Assess(site.Id).ShortfallBeforeNextArrival ? new string[] { site.Id } : new string[0], new string[] { Names[city / 4] }));
            }
            if (day % 60 == 0)
            {
                List<ProsperityPillarSnapshot> pillars = new List<ProsperityPillarSnapshot>();
                for (int p = 0; p < 6; p++)
                {
                    int budget = ProsperityPillarSnapshot.Budget((ProsperityPillar)p);
                    pillars.Add(new ProsperityPillarSnapshot((ProsperityPillar)p, Math.Min(budget, day / 10), budget));
                }
                prosperity.Observe(new ProsperityObservation(day, pillars));
                string id = "incident-" + day.ToString(CultureInfo.InvariantCulture);
                incidents.RegisterHeld(id, Names[(day / 60 - 1) % 6], "order-" + day, IncidentRecoveryKind.Medical, "medicine", 3, "actor", day);
                incidents.RecordEvidence(id, "evidence", 1, true, "actor", day);
                incidents.Resolve(id, "actor", day);
                Check(incidents.GetIncident(id).Consumed + incidents.GetIncident(id).Released == 3, "incident conservation " + day);
                RoundTrip("trade", trade.ToXml(), TradeCaravanScheduleModel.FromXml(trade.ToXml()).ToXml());
                RoundTrip("council", council.ToXml(), SixNationTreatyAndCouncilBalanceModel.FromXml(council.ToXml()).ToXml());
                RoundTrip("diplomacy", diplomacy.Serialize(), MultiYearDiplomacyStabilityModel.Deserialize(diplomacy.Serialize()).Serialize());
                RoundTrip("economy", DistrictEconomyFlowXml.Serialize(economy), DistrictEconomyFlowXml.Serialize(DistrictEconomyFlowXml.Deserialize(DistrictEconomyFlowXml.Serialize(economy))));
                RoundTrip("chronicle", chronicle.ToXml(), OpeningLetterAndMilestoneDirectorModel.FromXml(chronicle.ToXml()).ToXml());
                RoundTrip("prosperity", ProsperityVictoryArcXml.Serialize(prosperity), ProsperityVictoryArcXml.Serialize(ProsperityVictoryArcXml.Deserialize(ProsperityVictoryArcXml.Serialize(prosperity))));
                RoundTrip("incidents", incidents.ToXml(), DelegatedIncidentRecoveryModel.FromXml(incidents.ToXml()).ToXml());
                RoundTrip("sidebar", sidebar.ToXml(), LiveSidebarAlertModel.FromXml(sidebar.ToXml()).ToXml());
                SaveForwardSnapshot save = new SaveForwardSnapshot(9, "123456789abcdef0123456789abcdef0", day, "six-nations", new string[] { "INH_campaign" }, Dlcs);
                RoundTrip("save header", SaveMigrationForwardCompatModel.Serialize(save), SaveMigrationForwardCompatModel.Serialize(SaveMigrationForwardCompatModel.Deserialize(SaveMigrationForwardCompatModel.Serialize(save))));
                string councilXml = council.ToXml();
                int start = councilXml.IndexOf("<balance", StringComparison.Ordinal);
                int end = councilXml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
                Check(start >= 0 && end > start && council.Digest == Hash(councilXml.Substring(start, end - start)), "independent council digest " + day);
                if (day == 60)
                {
                    bool badHashRejected = false;
                    try { SixNationTreatyAndCouncilBalanceModel.FromXml(councilXml.Replace("digest=\"", "digest=\"0")); }
                    catch (FormatException) { badHashRejected = true; }
                    Check(badHashRejected, "changed digest rejected");
                    bool dtdRejected = false;
                    try { SixNationTreatyAndCouncilBalanceModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'bad'>]>" + councilXml); }
                    catch (XmlException) { dtdRejected = true; }
                    Check(dtdRejected, "DTD rejected");
                }
                if (reload)
                {
                    trade = TradeCaravanScheduleModel.FromXml(trade.ToXml());
                    council = SixNationTreatyAndCouncilBalanceModel.FromXml(councilXml);
                    diplomacy = MultiYearDiplomacyStabilityModel.Deserialize(diplomacy.Serialize());
                    economy = DistrictEconomyFlowXml.Deserialize(DistrictEconomyFlowXml.Serialize(economy));
                    chronicle = OpeningLetterAndMilestoneDirectorModel.FromXml(chronicle.ToXml());
                    prosperity = ProsperityVictoryArcXml.Deserialize(ProsperityVictoryArcXml.Serialize(prosperity));
                    incidents = DelegatedIncidentRecoveryModel.FromXml(incidents.ToXml());
                    sidebar = LiveSidebarAlertModel.FromXml(sidebar.ToXml());
                }
            }
        }
        Check(seasons == 80, "80 seasons");
        for (int n = 0; n < 6; n++) for (int s = 0; s < 4; s++) Check(coverage[n, s] >= 3, "culture and season " + n + "/" + s);
        Check(diplomacy.Complete && diplomacy.Day == 600, "diplomacy model horizon");
        Console.WriteLine("Simulated days=1200 seasons=" + seasons + " culture-season pairs=24; diplomacy horizon=600 days");
        return Hash(trade.ToXml() + council.ToXml() + diplomacy.Serialize() + DistrictEconomyFlowXml.Serialize(economy) + chronicle.ToXml() + ProsperityVictoryArcXml.Serialize(prosperity) + incidents.ToXml() + sidebar.ToXml());
    }

    public static int Main()
    {
        try
        {
            string first = Run(true);
            string second = Run(false);
            Check(first == second, "reloaded and continuous run SHA-256");
            Console.WriteLine("Final state SHA-256: " + first);
        }
        catch (Exception ex) { failed++; Console.Error.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 164 partial: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
