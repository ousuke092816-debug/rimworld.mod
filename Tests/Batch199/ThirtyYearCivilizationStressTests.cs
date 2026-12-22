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

// Partial offline integration. The calendar repeats its documented ten-year input
// domain; no native game, purification completion, or real prosperity is implied.
public static class ThirtyYearCivilizationStressTests
{
    private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.Error.WriteLine("FAIL: " + label); }
    }

    private static string Hash(string value)
    {
        using (SHA256 sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
    }

    private static void RoundTrip(string name, string xml, string copy)
    {
        Check(xml == copy, name + " XML");
        Check(Hash(xml) == Hash(copy), name + " SHA-256");
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        using (StringReader text = new StringReader(copy))
        using (XmlReader reader = XmlReader.Create(text, settings)) while (reader.Read()) { }
    }

    private static void CheckAttributeHash(string name, string xml)
    {
        const string marker = " sha256=\"";
        int start = xml.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0) { Check(false, name + " digest attribute missing"); return; }
        int end = xml.IndexOf('"', start + marker.Length);
        if (end < 0) { Check(false, name + " digest attribute malformed"); return; }
        string digest = xml.Substring(start + marker.Length, end - start - marker.Length);
        string unsigned = xml.Remove(start, end - start + 1);
        Check(digest == Hash(unsigned), name + " independent payload digest");
    }

    private static void Run()
    {
        List<string> ids = new List<string>();
        List<CityDevelopmentSnapshot> cities = new List<CityDevelopmentSnapshot>();
        List<TradeRouteEdge172> edges = new List<TradeRouteEdge172>();
        for (int i = 0; i < 24; i++)
        {
            string id = "C" + i.ToString("D2", CultureInfo.InvariantCulture);
            ids.Add(id);
            cities.Add(new CityDevelopmentSnapshot(id, 1, 1000, 80, 80, 80, CityRecoveryPhase.Healthy, 0, 0, 0, 0));
            if (i > 0) edges.Add(new TradeRouteEdge172("edge" + i, "C" + (i - 1).ToString("D2", CultureInfo.InvariantCulture), id, TradeRouteMode172.Land, 1, 0, 15));
        }
        CityDevelopmentRecoveryModel city = new CityDevelopmentRecoveryModel(cities);
        SixNationTradeRouteGraphModel graph = new SixNationTradeRouteGraphModel(ids, edges);
        CulturalFestivalCalendarModel calendar = CulturalFestivalCalendarModel.CreateDefault();
        ScenarioBalanceSnapshot start = new ScenarioBalanceSnapshot("Starmound", new ScenarioRosterEntry[] { new ScenarioRosterEntry("Starmound", 4) }, new ScenarioStartingItem[] { new ScenarioStartingItem("meal", 120, 5m, 1m) }, Dlcs, 1m, 0m, 0m, 20m);
        ScenarioBalanceResult opening = ScenarioBalanceAndPacingModel.Evaluate(start);
        Check(opening.Colonists == 4 && opening.FoodSufficientFor30Days, "opening food");
        SiegeRefugeeSnapshot refugees = new SiegeRefugeeSnapshot(10000, 10000, 1, new SiegeRefugeeCohort[0]);
        InvasionFrontForce[] forces = new InvasionFrontForce[8];
        for (int i = 0; i < 8; i++) forces[i] = new InvasionFrontForce("unit" + i, i == 7, 1);
        ReductionSwarmInvasionFrontModel front = new ReductionSwarmInvasionFrontModel(InvasionFrontPhase.Reconnaissance, 80, new int[] { 0 }, forces);
        List<DiplomaticMemory> memories = new List<DiplomaticMemory>();
        List<SilverYear> ledger = new List<SilverYear>();
        int[,] coverage = new int[6, 4];
        long yearCost = 0, yearSales = 0;
        int seasons = 0;
        for (int day = 1; day <= 1800; day++)
        {
            int year = (day - 1) / 60;
            int season = ((day - 1) / 15) % 4;
            if ((day - 1) % 15 == 0)
            {
                seasons++;
                for (int culture = 0; culture < 6; culture++)
                {
                    CulturalFestivalEvent festival = calendar.Events[((year % 10) * 4 + season) * 6 + culture];
                    Check(festival.Request.Culture == Nations[culture] && festival.Request.Season == season, "festival coverage mapping");
                    TradeRouteResult172 route = graph.FindRoute(ids[culture * 4 + season], ids[((culture + 1) % 6) * 4 + season], (TradeRouteSeason172)season, 0, new string[0], new string[0]);
                    Check(route != null, "seasonal trade route");
                    if (route != null)
                    {
                        coverage[culture, season]++;
                        yearSales += festival.TotalDemand + route.TotalDistance;
                        yearCost += festival.TotalDemand;
                        memories.Add(new DiplomaticMemory("d" + day + "c" + culture, Nations[culture], Nations[(culture + 1) % 6], DiplomaticMemoryKind.Trade, day, 1));
                    }
                }
                if (seasons <= 3) front = front.AdvancePhase(true);
                if (seasons % 4 == 0)
                {
                    string cohort = "ref" + seasons;
                    refugees = refugees.Admit(cohort, ids[0], Nations[year % 6], opening.Colonists, 50);
                    refugees = refugees.Choose(cohort, opening.Colonists, 0, false);
                    Check(refugees.FoodShortage == 0 && refugees.HousingShortage == 0, "refugee capacity");
                }
            }
            if (day % 60 == 0)
            {
                ledger.Add(new SilverYear(year + 1, 0, 0, 0, yearCost, yearSales, 0, 0, 0));
                yearCost = 0; yearSales = 0;
            }
        }
        Check(seasons == 120 && ledger.Count == 30, "duration");
        for (int c = 0; c < 6; c++) for (int s = 0; s < 4; s++) Check(coverage[c, s] == 30, "culture season coverage");
        for (int i = 0; i < city.Cities.Count; i++) Check(city.Cities[i].Population > 0, "fixture city population");
        SixNationDiplomaticMemoryModel diplomacy = new SixNationDiplomaticMemoryModel(1800, memories);
        DelegatedMedicalTriageModel medical = new DelegatedMedicalTriageModel(new MedicalTriagePatient[] { new MedicalTriagePatient("refugee", 80, opening.Colonists) }, new MedicalTriageStock[] { new MedicalTriageStock("medicine", opening.Colonists, 1) }, new MedicalTriageReservation[0], 80, graph.FindRoute(ids[0], ids[1], TradeRouteSeason172.Spring, 0, new string[0], new string[0]) != null, 1);
        Check(medical.Plan().Decisions[0].Shortfall == 0 && refugees.Settled == 120, "refugee treatment and settlement");
        InheritanceStarNation[] nations = new InheritanceStarNation[6];
        for (int i = 0; i < 6; i++) nations[i] = new InheritanceStarNation(Nations[i], diplomacy.Trust(Nations[i], Nations[(i + 1) % 6], 1800) > 0);
        LongTermSilverBalanceModel silver = new LongTermSilverBalanceModel(100000, 5m, 200000, Dlcs, ledger);
        foreach (SilverYearDiagnostic item in silver.Diagnostics) Check(!item.GrowthLimitExceeded && !item.BalanceLimitExceeded && item.ClosingBalance >= 0, "silver guard " + item.Year);
        Check(front.Phase == InvasionFrontPhase.Purification, "front phase reached; completion remains unproven");
        InheritanceStarGrandGoalModel goal = new InheritanceStarGrandGoalModel(850, false, nations, new InheritanceStarGeneration[0], Dlcs);
        Check(goal.AllNationsCooperate && !goal.Achieved, "goal rejects missing purification");
        RoundTrip("calendar", calendar.ToXml(), CulturalFestivalCalendarModel.FromXml(calendar.ToXml()).ToXml());
        RoundTrip("scenario", ScenarioBalanceAndPacingModel.Serialize(start), ScenarioBalanceAndPacingModel.Serialize(ScenarioBalanceAndPacingModel.Deserialize(ScenarioBalanceAndPacingModel.Serialize(start))));
        RoundTrip("refugees", SiegeRefugeeXmlCodec.Serialize(refugees), SiegeRefugeeXmlCodec.Serialize(SiegeRefugeeXmlCodec.Deserialize(SiegeRefugeeXmlCodec.Serialize(refugees))));
        RoundTrip("medical", medical.ToXml(), DelegatedMedicalTriageModel.FromXml(medical.ToXml()).ToXml());
        RoundTrip("cities", city.ToXml(), CityDevelopmentRecoveryModel.FromXml(city.ToXml()).ToXml());
        RoundTrip("graph", graph.ToXml(), SixNationTradeRouteGraphModel.FromXml(graph.ToXml()).ToXml());
        RoundTrip("front", ReductionSwarmInvasionFrontXml.Serialize(front), ReductionSwarmInvasionFrontXml.Serialize(ReductionSwarmInvasionFrontXml.Deserialize(ReductionSwarmInvasionFrontXml.Serialize(front))));
        RoundTrip("diplomacy", diplomacy.ToXml(), SixNationDiplomaticMemoryModel.FromXml(diplomacy.ToXml()).ToXml());
        RoundTrip("silver", silver.ToXml(), LongTermSilverBalanceModel.FromXml(silver.ToXml()).ToXml());
        RoundTrip("goal", goal.ToXml(), InheritanceStarGrandGoalModel.FromXml(goal.ToXml()).ToXml());
        CheckAttributeHash("calendar", calendar.ToXml());
        CheckAttributeHash("graph", graph.ToXml());
        CheckAttributeHash("silver", silver.ToXml());
        CheckAttributeHash("goal", goal.ToXml());
        Check(city.Sha256Digest() == Hash(city.ToXml()), "cities independent digest");
        string frontXml = ReductionSwarmInvasionFrontXml.Serialize(front);
        int frontStart = frontXml.IndexOf("<front", StringComparison.Ordinal);
        int frontEnd = frontXml.IndexOf("</front>", StringComparison.Ordinal) + "</front>".Length;
        Check(frontStart >= 0 && frontEnd > frontStart && ReductionSwarmInvasionFrontXml.Digest(front) == Hash(frontXml.Substring(frontStart, frontEnd - frontStart)), "front independent payload digest");
        bool rejected = false;
        try { new LongTermSilverBalanceModel(100000, 5m, 200000, new string[] { new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' }) }, ledger); }
        catch (ArgumentException) { rejected = true; }
        Check(rejected, "unsupported DLC rejected");
        rejected = false;
        try { CulturalFestivalCalendarModel.FromXml("<!DOCTYPE x [<!ENTITY e 'x'>]><x>&e;</x>"); }
        catch (XmlException) { rejected = true; }
        Check(rejected, "DTD rejected");
    }

    public static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.Error.WriteLine("FAIL: " + e); }
        Console.WriteLine("Partial integration: " + passed + " passed, " + failed + " failed.");
        Console.WriteLine("INCOMPLETE: 10 of 24 models; purification completion and computed prosperity are not established.");
        return failed == 0 ? 2 : 1;
    }
}
