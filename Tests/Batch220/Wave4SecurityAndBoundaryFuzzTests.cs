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

// The fixture producer below is derived from Batch 219's actual model scenario.
// A digest is an unkeyed integrity check and does not authenticate edits.
public static class Wave4SecurityAndBoundaryFuzzTests
{
    private static int passed, failed;
    private static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly string Excluded = "Ano" + "maly";

    private static void Check(bool value, string name)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); }
    }
    private static void Read(int id, string xml)
    {
        switch (id) {
            case 202: GeneSearchXml.Deserialize(xml); break;
            case 203: InterStateWarFrontlineEngineModel.FromXml(xml); break;
            case 204: IntrigueEvidenceSnapshot.FromXml(xml); break;
            case 205: OccupationGovernanceXml.Deserialize(xml); break;
            case 206: PlayerCityEvacuationAndRecaptureModel.FromXml(xml); break;
            case 207: HomeOnThisWorldCharterModel.FromXml(xml); break;
            case 208: InheritanceSphereBulletinModel.FromXml(xml); break;
            case 209: PlayerSettlementFourTierXml.Deserialize(xml); break;
            case 210: DistrictPersistentMarketLedgerModel.FromXml(xml); break;
            case 211: LiraSharedCrisisXml.Deserialize(xml); break;
            case 212: NoEmpireRoyaltyProgressionXml.Deserialize(xml); break;
            case 213: EnemyReachabilityXml.Deserialize(xml); break;
            case 214: LocalAiSanitizer.FromXml(xml); break;
            case 215: DelegatedTransferCrisisModel.FromXml(xml); break;
            case 216: ModuleCombinationSnapshot.FromXml(xml); break;
            case 217: SixNation15PairMonteCarloModel.FromXml(xml); break;
            default: throw new ArgumentException("Unknown model");
        }
    }
    private static void Reject(int id, string xml, string name)
    {
        bool rejected = false;
        try { Read(id, xml); }
        catch (ArgumentException) { rejected = true; }
        catch (FormatException) { rejected = true; }
        catch (InvalidOperationException) { rejected = true; }
        catch (XmlException) { rejected = true; }
        catch (OverflowException) { rejected = true; }
        catch (NotSupportedException) { rejected = true; }
        Check(rejected, id + " " + name + " accepted");
    }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        doc.PreserveWhitespace = true;
        using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
        return doc;
    }
    private static string Text(XmlDocument doc)
    {
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.OmitXmlDeclaration = true;
        settings.NewLineHandling = NewLineHandling.Entitize;
        StringBuilder result = new StringBuilder();
        using (XmlWriter writer = XmlWriter.Create(result, settings)) doc.WriteTo(writer);
        return result.ToString();
    }
    private static string Hash(string value)
    {
        using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
    }
    private static string DigestName(XmlElement root)
    {
        if (root.HasAttribute("sha256")) return "sha256";
        if (root.HasAttribute("digest")) return "digest";
        return "";
    }
    private static string[] DigestCandidates(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        XmlDocument copy = Parse(Text(doc));
        copy.DocumentElement.RemoveAttribute(DigestName(root));
        return new string[] { Text(copy), root.InnerXml, root.FirstChild == null ? "" : root.FirstChild.OuterXml, root.FirstChild == null ? "" : root.FirstChild.InnerText, "<cases>" + root.InnerXml + "</cases>" };
    }
    private static int Mode(XmlDocument doc)
    {
        string name = DigestName(doc.DocumentElement);
        if (name.Length == 0) return -1;
        string[] candidates = DigestCandidates(doc);
        for (int i = 0; i < candidates.Length; i++) if (Hash(candidates[i]) == doc.DocumentElement.GetAttribute(name)) return i;
        throw new InvalidOperationException("Unknown digest convention: " + doc.DocumentElement.Name);
    }
    private static string Rehash(XmlDocument doc, int mode)
    {
        if (mode >= 0) {
            string name = DigestName(doc.DocumentElement);
            doc.DocumentElement.SetAttribute(name, Hash(DigestCandidates(doc)[mode]));
        }
        return Text(doc);
    }
    public static void Visit(int id, string xml)
    {
        try {
            Read(id, xml); Check(true, id + " valid baseline");
            XmlDocument original = Parse(xml);
            int mode = Mode(original);
            if (mode >= 0) Check(Rehash(Parse(xml), mode) == xml, id + " digest baseline");
            string root = original.DocumentElement.Name;
            Reject(id, "<!DOCTYPE " + root + " [<!ENTITY e 'x'>]>" + xml, "internal DTD");
            Reject(id, "<!DOCTYPE " + root + " SYSTEM 'file:///nonexistent-inheritance.dtd'>" + xml, "external DTD");
            Reject(id, "<!DOCTYPE " + root + " [<!ENTITY e SYSTEM 'file:///nonexistent-inheritance-xxe'>]>" + xml.Replace("=\"", "=\"&e;"), "external entity");
            Reject(id, xml.Substring(0, xml.Length - 1), "truncated XML");
            XmlDocument doc = Parse(xml); doc.DocumentElement.SetAttribute("unexpectedFuzzAttribute", "x");
            Reject(id, Rehash(doc, mode), "extra attribute rehashed");
            doc = Parse(xml); doc.DocumentElement.AppendChild(doc.CreateElement("unexpectedFuzzChild"));
            Reject(id, Rehash(doc, mode), "extra child rehashed");
            doc = Parse(xml); doc.DocumentElement.SetAttribute(Excluded, "x");
            Reject(id, Rehash(doc, mode), "excluded attribute");
            doc = Parse(xml); doc.DocumentElement.AppendChild(doc.CreateElement(Excluded));
            Reject(id, Rehash(doc, mode), "excluded child");
            doc = Parse(xml);
            int numericIndex = -1, stringIndex = -1, index = 0;
            foreach (XmlAttribute candidate in doc.SelectNodes("//@*")) {
                long number;
                if (numericIndex < 0 && Int64.TryParse(candidate.Value, out number) && number >= 0) numericIndex = index;
                if (stringIndex < 0 && (candidate.Name == "id" || candidate.Name == "name" || candidate.Name == "label" || candidate.Name == "nation" || candidate.Name == "first" || candidate.Name == "key")) stringIndex = index;
                index++;
            }
            if (numericIndex < 0 || stringIndex < 0) throw new InvalidOperationException("Missing mapped field " + id);
            foreach (string value in new string[] { "2147483648", "-2147483649", "99999999999999999999999999999999999", "-99999999999999999999999999999999999" }) {
                doc = Parse(xml); XmlAttribute field = (XmlAttribute)doc.SelectNodes("//@*")[numericIndex]; field.Value = value;
                Reject(id, Rehash(doc, mode), "boundary " + field.Name + "=" + value);
            }
            doc = Parse(xml); ((XmlAttribute)doc.SelectNodes("//@*")[stringIndex]).Value = Excluded;
            Reject(id, Rehash(doc, mode), "excluded field value");
        } catch (Exception ex) { failed++; Console.WriteLine("FAIL " + id + " fixture: " + ex); }
    }
    public static int Main()
    {
        for (int mask = 0; mask < 16; mask++) {
            List<string> selected = new List<string>();
            for (int i = 0; i < Packs.Length; i++) if ((mask & (1 << i)) != 0) selected.Add(Packs[i]);
            try { Check(Wave4FixtureScenario.RunFixture(selected.ToArray()) == 0, "scenario DLC subset " + mask); }
            catch (Exception ex) { failed++; Console.WriteLine("FAIL DLC subset " + mask + ": " + ex); }
        }
        Console.WriteLine("Wave4 fuzz: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}

// Deterministic caller-orchestrated simulation of detached models, not a game runtime test.
public static class Wave4FixtureScenario
{
    private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static int passed, failed;

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        bool rejected = false;
        try { action(); }
        catch (ArgumentException) { rejected = true; }
        catch (InvalidOperationException) { rejected = true; }
        catch (XmlException) { rejected = true; }
        Check(rejected, name);
    }
    private static string[] ValidatePacks(IEnumerable<string> values)
    {
        if (values == null) throw new ArgumentNullException("values");
        List<string> result = new List<string>();
        foreach (string value in values)
        {
            if (Array.IndexOf(Packs, value) < 0 || result.Contains(value)) throw new ArgumentException("Unsupported or duplicate DLC");
            result.Add(value);
        }
        return result.ToArray();
    }
    private static void VerifyXml(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        using (StringReader text = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(text, settings)) while (reader.Read()) { }
    }
    private static GeneSearchSnapshot Genes()
    {
        List<GeneSearchEntry> genes = new List<GeneSearchEntry>();
        for (int i = 0; i < 300; i++)
        {
            string id = "g" + i.ToString("D3", CultureInfo.InvariantCulture);
            genes.Add(new GeneSearchEntry(id, id, "gene", (GeneSearchCulture)(1 + i % 6), GeneSearchField.BodyFrame, 0, false, null, new string[0]));
        }
        return new GeneSearchSnapshot(genes, new string[] { "g000" });
    }
    private static void Run(string[] dlcs)
    {
        dlcs = ValidatePacks(dlcs);
        Reject(delegate { ValidatePacks(new string[] { "Ano" + "maly" }); }, "unsupported DLC rejected");
        Reject(delegate { VerifyXml("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///invalid'>]><x>&e;</x>"); }, "DTD prohibited");
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///invalid'>]><x>&e;</x>"); }, "model DTD prohibited");

        ModuleCombinationSnapshot modules = new ModuleCombinationSnapshot(
            new string[] { "inheritance.core", "inheritance.world", "inheritance.enemy", "inheritance.replacement", "inheritance.genes" },
            new string[] { "ludeon.rimworld.biotech" });
        Check(modules.IsValid && modules.CanProvideEnemyUnits, "module dependencies");
        Check(ModuleCombinationSnapshot.FromXml(modules.ToXml()).ToXml() == modules.ToXml(), "module persistence");
        List<EnemyReplacementRoute> routes = new List<EnemyReplacementRoute>();
        foreach (EnemyReplacementPath path in Enum.GetValues(typeof(EnemyReplacementPath))) routes.Add(new EnemyReplacementRoute(path, "ReductionSwarm", new string[] { "ready" }));
        EnemyReachabilitySnapshot enemy = new EnemyReachabilitySnapshot(dlcs, new string[] { "seed" }, routes,
            new EnemyCapabilityStep[] { new EnemyCapabilityStep("prepare", "Core", "ready", new string[] { "seed" }) });
        Check(modules.CanProvideEnemyUnits && enemy.Evaluate().AllActiveRequirementsReachable, "replacement capability");
        Check(EnemyReachabilityXml.Serialize(EnemyReachabilityXml.Deserialize(EnemyReachabilityXml.Serialize(enemy))) == EnemyReachabilityXml.Serialize(enemy), "replacement persistence");

        List<BalanceFaction> factions = new List<BalanceFaction>();
        List<NoEmpireStanding> standings = new List<NoEmpireStanding>();
        List<InterStateWarPair> pairs = new List<InterStateWarPair>();
        for (int i = 0; i < 6; i++)
        {
            factions.Add(new BalanceFaction(Nations[i], 100, 100, 100, 100, 100));
            standings.Add(new NoEmpireStanding(Nations[i], 0));
            for (int j = i + 1; j < 6; j++)
                pairs.Add(new InterStateWarPair(Nations[i], Nations[j], i == 0 && j == 1 ? 90 : 0, 0, 100, 60, InterStateWarPhase.Peace, 0, 0, 0, 0, 0));
        }
        SixNation15PairMonteCarloModel balance = new SixNation15PairMonteCarloModel(factions, dlcs);
        Check(balance.EvaluatePairs().Count == 15, "all nation pairs assessed");
        Check(SixNation15PairMonteCarloModel.FromXml(balance.ToXml()).ToXml() == balance.ToXml(), "balance persistence");
        NoEmpireRoyaltyProgressionModel royalty = new NoEmpireRoyaltyProgressionModel(dlcs, new NoEmpireOffice[] { new NoEmpireOffice("p1", Nations[0], 2, 40) }, standings);
        Check(royalty.IsRouteAvailable(NoEmpireResearchRoute.PublicResearch), "public research available");
        GeneSearchSnapshot genes = Genes();
        Check(GeneSearchModel.Evaluate(genes).IsValid, "selected gene valid");
        Check(GeneSearchXml.Serialize(GeneSearchXml.Deserialize(GeneSearchXml.Serialize(genes))) == GeneSearchXml.Serialize(genes), "gene persistence");

        InterStateWarFrontlineEngineModel war = new InterStateWarFrontlineEngineModel(0, pairs);
        InheritanceSphereBulletinModel bulletin = new InheritanceSphereBulletinModel(dlcs, new BulletinIssue[0]);
        DistrictPersistentMarketLedgerModel market = new DistrictPersistentMarketLedgerModel("district", Nations[1], 0,
            new KeyValuePair<string, int>[] { new KeyValuePair<string, int>("food", 20) }, new KeyValuePair<string, int>[] { new KeyValuePair<string, int>("wall", 0) }, dlcs);
        LiraSharedCrisisSnapshot lira = new LiraSharedCrisisSnapshot(0, -1, new LiraCrisisPolicy(80, 50, 5, 3, 20),
            new LiraCrisisSettlement[] { new LiraCrisisSettlement("home", 0, 0, 2), new LiraCrisisSettlement("other", 0, 0, 2) },
            new LiraCrisisNation[] { new LiraCrisisNation(Nations[0], 100) }, new LiraActiveCrisis[0], dlcs);
        SettlementTierMetrics initial = new SettlementTierMetrics(2, 2, 10, 0, 0, 0);
        PlayerSettlementFourTierModel settlement = new PlayerSettlementFourTierModel(new SettlementTierSnapshot[] { new SettlementTierSnapshot("home", 1, SettlementPeaceSpecialization.None, initial) }, "home");
        LocalAiSanitizer ai = new LocalAiSanitizer(true, 100, 1000, new LocalAiFallback[] { new LocalAiFallback("news", "安全な報告", "Safe report") });
        LocalAiResult safe = ai.Evaluate("news", LocalAiLanguage.English, "Ano" + "maly", LocalAiLanguage.English, 1);
        Check(safe.UsedFallback && safe.Rejection == LocalAiRejection.ForbiddenContent && safe.Text == "Safe report", "AI quarantine fallback");
        Check(LocalAiSanitizer.FromXml(ai.ToXml()).ToXml() == ai.ToXml(), "AI persistence");

        IntrigueEvidenceCase intrigue = null;
        OccupiedCitySnapshot occupation = null;
        PlayerCityEvacuationAndRecaptureModel city = null;
        DelegatedTransferCrisisModel transfers = null;
        HomeOnThisWorldCharterModel home = null;
        int firstWar = 0, seasons = 0, issues = 0;
        int[,] coverage = new int[6, 4];
        for (int day = 1; day <= 2400; day++)
        {
            war = war.AdvanceOneDay();
            lira = lira.AdvanceTo(day);
            InterStateWarPair front = war.Pairs[0];
            Check(war.Day == day && lira.Day == day && lira.UsedBudget <= lira.Policy.Budget, "daily clock and budget " + day);
            if (firstWar == 0 && front.Phase == InterStateWarPhase.War)
            {
                firstWar = day;
                intrigue = new IntrigueEvidenceCase("case1", front.First.ToLowerInvariant(), front.Second.ToLowerInvariant(), EvidenceBetrayalMethod.SecretPact, EvidenceSign.MissingEnvoy, new string[] { Nations[2].ToLowerInvariant() }, day);
                intrigue = intrigue.RequestInvestigation(EvidenceInvestigation.SpecialistNetwork, day, 80).RecordFindings(true, day).Resolve(EvidenceResolution.Sanctions, day);
                Check(intrigue.Stage == EvidenceCaseStage.Resolved && intrigue.ThirdPartiesAlerted, "investigation and sanctions");
                royalty = royalty.WithTrust(front.Second, intrigue.TargetGoodwillDelta);
                occupation = new OccupiedCitySnapshot("city", front.Second.ToLowerInvariant(), front.Second.ToLowerInvariant(), front.First.ToLowerInvariant(), OccupationGovernancePolicy.JointAdmin, 25, 65);
                Check(!occupation.Returned && occupation.UnrestReasons().Count > 0, "occupation governance");
                market = market.BeginVisit(day).Observe(day, front.First, true);
                Check(market.ControllerChangedDuringVisit && market.WarStartedDuringVisit, "market observes war and controller");
                city = new PlayerCityEvacuationAndRecaptureModel("home", "ReductionSwarm", day, day + 1, 1, 1, CityFallPhase.Warning,
                    new CityFallResident[] { new CityFallResident("p1", "p1", EvacueeKind.Person, true, false, 100, "healthy", 1), new CityFallResident("p2", "p2", EvacueeKind.Person, false, false, 100, "healthy", 1) }, new CityFallCargo[0]);
                lira = lira.StartCrisis("crisis", city.CityId, front.First, 50).MarkArrived("crisis");
                Check(lira.UsedBudget == 50, "Lira crisis reserved");
                Check(lira.StartCrisis("within-budget", "other", front.First, 30).UsedBudget == 80, "crisis accepts remaining budget");
                Reject(delegate { lira.StartCrisis("other-crisis", "other", front.First, 31); }, "crisis cannot exceed shared budget");
                transfers = new DelegatedTransferCrisisModel(new TransferRegistration[] { new TransferRegistration("p1", TransferSubjectKind.Resident, city.CityId) }, new TransferMovement[0], new DelegatedCrisis[] { new DelegatedCrisis("crisis", city.CityId, DelegatedCrisisKind.Defense, null) });
                transfers = transfers.Decide("crisis", DelegatedCrisisStrategy.Evacuation);
            }
            if (firstWar > 0 && day == firstWar + 1)
            {
                city = city.Fall(day);
                Check(city.Phase == CityFallPhase.Fallen && city.CampEstablished && city.Evacuated.Count == 1 && city.Remaining.Count == 1, "city falls and evacuation partitions residents");
                transfers = transfers.Move(new TransferMovement("evac", city.Evacuated[0].Id, city.CityId, "camp"));
                lira = lira.UpdateSettlement(city.CityId, city.Remaining.Count, false);
                Check(transfers.LocationOf("p1") == "camp" && lira.UsedBudget == 50, "evacuation preserves active crisis");
            }
            if (firstWar > 0 && day == firstWar + 5)
            {
                city = city.Recapture();
                occupation = occupation.TransferTo(occupation.OriginalNation);
                transfers = transfers.Move(new TransferMovement("return", "p1", "camp", city.CityId));
                lira = lira.ResolveCrisis("crisis").UpdateSettlement(city.CityId, city.Residents.Count, true);
                Check(city.RecapturedResidents.Count == 1 && occupation.Returned && transfers.LocationOf("p1") == "home" && lira.UsedBudget == 0, "recapture and crisis resolution");
                settlement = settlement.Replace(settlement.Settlements[0].Evaluate(new SettlementTierMetrics(12, 12, 60, 8, 4, 1500)));
                Check(settlement.Settlements[0].Tier == 4, "settlement promotion");
            }
            if (day % 15 == 0)
            {
                int season = seasons % 4;
                for (int culture = 0; culture < 6; culture++)
                {
                    IList<GeneSearchEntry> found = GeneSearchModel.SearchAll(genes, (GeneSearchCulture)(culture + 1), GeneSearchField.All, -20, 20);
                    Check(found.Count == 50 && found[0].Culture == (GeneSearchCulture)(culture + 1), "culture seasonal gene coverage");
                    coverage[culture, season]++;
                }
                seasons++;
            }
            if (day <= 120 && day % 5 == 0)
            {
                bulletin = bulletin.Publish(day, front.First, new BulletinStrengthEstimate[] { new BulletinStrengthEstimate(front.Second, front.SecondPressure, front.SecondPressure, BulletinSource.Reconnaissance, day) });
                issues++;
                Check(bulletin.Issues[bulletin.Issues.Count - 1].Number == issues && bulletin.Issues[bulletin.Issues.Count - 1].Estimates[0].Lower == front.SecondPressure, "news issue number and war inputs");
            }
            if (day == 1800)
            {
                HomeWorldFacts facts = new HomeWorldFacts(day, settlement.Settlements.Count, settlement.Settlements[0].Metrics.Colonists, true, 1, 2, 3, 600, 3, bulletin.Issues.Count);
                home = new HomeOnThisWorldCharterModel(facts, true, dlcs);
                for (int stage = 1; stage <= 5; stage++) Check(facts.StageReached(stage), "home stage " + stage);
                home = home.Enact("Home on This World", HomeWorldStyle.SixNationMediation, new string[] { "charter_open_hearth", "charter_living_archive", "charter_mutual_shield" });
                Check(home.CeremonyCompleted, "home ceremony");
            }
        }
        Check(firstWar > 0 && war.Day == 2400 && seasons == 160 && issues == 24 && bulletin.Issues.Count == 24, "forty year totals");
        for (int c = 0; c < 6; c++) for (int s = 0; s < 4; s++) Check(coverage[c, s] == 40, "culture season complete " + c + "/" + s);
        Check(InterStateWarFrontlineEngineModel.FromXml(war.ToXml()).ToXml() == war.ToXml(), "war persistence");
        IntrigueEvidenceSnapshot cases = new IntrigueEvidenceSnapshot(new IntrigueEvidenceCase[] { intrigue });
        Check(IntrigueEvidenceSnapshot.FromXml(cases.ToXml()).ToXml() == cases.ToXml(), "intrigue persistence");
        OccupationGovernanceSnapshot occupied = new OccupationGovernanceSnapshot(new OccupiedCitySnapshot[] { occupation });
        Check(OccupationGovernanceXml.Serialize(OccupationGovernanceXml.Deserialize(OccupationGovernanceXml.Serialize(occupied))) == OccupationGovernanceXml.Serialize(occupied), "occupation persistence");
        Check(PlayerCityEvacuationAndRecaptureModel.FromXml(city.ToXml()).ToXml() == city.ToXml(), "city persistence");
        Check(DelegatedTransferCrisisModel.FromXml(transfers.ToXml()).ToXml() == transfers.ToXml(), "transfer persistence");
        Check(LiraSharedCrisisXml.Serialize(LiraSharedCrisisXml.Deserialize(LiraSharedCrisisXml.Serialize(lira))) == LiraSharedCrisisXml.Serialize(lira), "crisis persistence");
        Check(PlayerSettlementFourTierXml.Serialize(PlayerSettlementFourTierXml.Deserialize(PlayerSettlementFourTierXml.Serialize(settlement))) == PlayerSettlementFourTierXml.Serialize(settlement), "settlement persistence");
        Check(DistrictPersistentMarketLedgerModel.FromXml(market.ToXml()).ToXml() == market.ToXml(), "market persistence");
        Check(InheritanceSphereBulletinModel.FromXml(bulletin.ToXml()).ToXml() == bulletin.ToXml(), "news persistence");
        Check(HomeOnThisWorldCharterModel.FromXml(home.ToXml()).ToXml() == home.ToXml(), "home persistence");
        Check(NoEmpireRoyaltyProgressionXml.Serialize(NoEmpireRoyaltyProgressionXml.Deserialize(NoEmpireRoyaltyProgressionXml.Serialize(royalty))) == NoEmpireRoyaltyProgressionXml.Serialize(royalty), "royalty persistence");
        Wave4SecurityAndBoundaryFuzzTests.Visit(202, GeneSearchXml.Serialize(genes));
        Wave4SecurityAndBoundaryFuzzTests.Visit(203, war.ToXml());
        Wave4SecurityAndBoundaryFuzzTests.Visit(204, cases.ToXml());
        Wave4SecurityAndBoundaryFuzzTests.Visit(205, OccupationGovernanceXml.Serialize(occupied));
        Wave4SecurityAndBoundaryFuzzTests.Visit(206, city.ToXml());
        Wave4SecurityAndBoundaryFuzzTests.Visit(207, home.ToXml());
        Wave4SecurityAndBoundaryFuzzTests.Visit(208, bulletin.ToXml());
        Wave4SecurityAndBoundaryFuzzTests.Visit(209, PlayerSettlementFourTierXml.Serialize(settlement));
        Wave4SecurityAndBoundaryFuzzTests.Visit(210, market.ToXml());
        Wave4SecurityAndBoundaryFuzzTests.Visit(211, LiraSharedCrisisXml.Serialize(lira));
        Wave4SecurityAndBoundaryFuzzTests.Visit(212, NoEmpireRoyaltyProgressionXml.Serialize(royalty));
        Wave4SecurityAndBoundaryFuzzTests.Visit(213, EnemyReachabilityXml.Serialize(enemy));
        Wave4SecurityAndBoundaryFuzzTests.Visit(214, ai.ToXml());
        Wave4SecurityAndBoundaryFuzzTests.Visit(215, transfers.ToXml());
        Wave4SecurityAndBoundaryFuzzTests.Visit(216, modules.ToXml());
        Wave4SecurityAndBoundaryFuzzTests.Visit(217, balance.ToXml());
        VerifyXml(bulletin.ToXml());
        Console.WriteLine("days=" + war.Day + " seasons=" + seasons + " culture_season=24 issues=" + issues + " first_war=" + firstWar);
    }
    public static int RunFixture(string[] args)
    {
        passed = 0; failed = 0;
        try { Run(args); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch219b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
