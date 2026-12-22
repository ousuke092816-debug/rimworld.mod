using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.World;

internal static class CitySiegeLiberationPlanTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Names = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };

    private static void Check(bool condition, string description)
    {
        if (condition) { passed++; return; }
        failed++;
        Console.WriteLine("FAIL: " + description);
    }

    private static void Reject<T>(Action action, string description) where T : Exception
    {
        try { action(); Check(false, description + " did not throw"); }
        catch (T) { Check(true, description); }
        catch (Exception ex) { Check(false, description + " threw " + ex.GetType().Name); }
    }

    private static List<SiegePlanCity> Cities(long residents, SiegePlanSafety safety)
    {
        List<SiegePlanCity> result = new List<SiegePlanCity>();
        foreach (string name in Names)
            for (int tier = 1; tier <= 4; tier++)
                result.Add(new SiegePlanCity(name + "-" + tier, residents, safety, false, -1, 0));
        return result;
    }

    private static CitySiegeLiberationPlanModel State(long steel, long silver)
    {
        return new CitySiegeLiberationPlanModel(Cities(10, SiegePlanSafety.SafeHinterland), steel, silver, 0, 240);
    }

    private static SiegePlanCity Find(CitySiegeLiberationPlanModel state, string id)
    {
        foreach (SiegePlanCity city in state.Cities) if (city.Id == id) return city;
        throw new Exception("Missing test city");
    }

    private static void TestCitiesAndAlerts()
    {
        CitySiegeLiberationPlanModel source = State(30, 150);
        Check(source.Cities.Count == 24 && source.InitialPopulation == 240, "initial state");
        List<SiegePlanCity> reversed = Cities(10, SiegePlanSafety.SafeHinterland);
        reversed.Reverse();
        CitySiegeLiberationPlanModel ordered = new CitySiegeLiberationPlanModel(reversed, 30, 150, 0, 240);
        Check(CitySiegeLiberationPlanXml.Serialize(source) == CitySiegeLiberationPlanXml.Serialize(ordered), "canonical city order");
        reversed.Clear();
        Check(ordered.Cities.Count == 24, "input list copied");
        Reject<NotSupportedException>(delegate { source.Cities.Clear(); }, "cities read-only");

        foreach (string name in Names)
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                string id = name + "-" + tier;
                CitySiegeLiberationPlanModel alert = source.IssueAlert(id, 0, 1);
                Check(Find(alert, id).Alert && Find(alert, id).Safety == SiegePlanSafety.WarZone, "alert " + id);
                Check(!Find(source, id).Alert, "original unchanged " + id);
            }
        }
        for (int safety = 0; safety <= 4; safety++)
        {
            SiegePlanSafety normal = (SiegePlanSafety)safety;
            CitySiegeLiberationPlanModel state = new CitySiegeLiberationPlanModel(Cities(10, normal), 30, 150, 0, 240);
            CitySiegeLiberationPlanModel alert = state.IssueAlert("forge-1", Int32.MaxValue, 3);
            Check(Find(state, "forge-1").Safety == normal, "normal safety " + safety);
            Check(Find(alert, "forge-1").Safety == SiegePlanSafety.WarZone, "alert safety " + safety);
            Check(Find(alert.Relieve("forge-1", SiegePlanRelief.SteelAirlift, 0), "forge-1").Safety == normal, "restored safety " + safety);
        }
        for (int severity = 1; severity <= 3; severity++)
            Check(Find(source.IssueAlert("forge-1", 0, severity), "forge-1").Severity == severity, "severity " + severity);
        Reject<InvalidOperationException>(delegate { source.IssueAlert("forge-1", 0, 1).IssueAlert("forge-1", 1, 2); }, "duplicate alert");
        Reject<ArgumentOutOfRangeException>(delegate { source.IssueAlert("forge-1", -1, 1); }, "negative day");
        Reject<ArgumentOutOfRangeException>(delegate { source.IssueAlert("forge-1", 0, 0); }, "severity below minimum");
        Reject<ArgumentOutOfRangeException>(delegate { source.IssueAlert("forge-1", 0, 4); }, "severity above maximum");
    }

    private static void TestRelief()
    {
        CitySiegeLiberationPlanModel alert = State(30, 150).IssueAlert("forge-1", 5, 2);
        CitySiegeLiberationPlanModel air = alert.Relieve("forge-1", SiegePlanRelief.SteelAirlift, 0);
        Check(air.Steel == 0 && air.Silver == 150 && !Find(air, "forge-1").Alert, "airlift exact cost and clear");
        Check(Find(air, "forge-1").AlertDay == -1 && Find(air, "forge-1").Severity == 0, "alert fields reset");
        CitySiegeLiberationPlanModel funds = alert.Relieve("forge-1", SiegePlanRelief.ReliefFunds, 0);
        Check(funds.Silver == 0 && funds.Steel == 30 && !Find(funds, "forge-1").Alert, "funds exact cost and clear");
        CitySiegeLiberationPlanModel shelter = alert.Relieve("forge-1", SiegePlanRelief.RefugeeShelter, 10);
        Check(shelter.Sheltered == 10 && Find(shelter, "forge-1").Residents == 0 && shelter.InitialPopulation == 240, "shelter all residents and conserve");
        Check(shelter.Steel == 30 && shelter.Silver == 150, "shelter no resource cost");
        CitySiegeLiberationPlanModel one = alert.Relieve("forge-1", SiegePlanRelief.RefugeeShelter, 1);
        Check(one.Sheltered == 1 && Find(one, "forge-1").Residents == 9, "shelter minimum");
        Check(alert.Steel == 30 && alert.Silver == 150 && Find(alert, "forge-1").Residents == 10 && Find(alert, "forge-1").Alert, "alert snapshot unchanged");
        Reject<InvalidOperationException>(delegate { State(30, 150).Relieve("forge-1", SiegePlanRelief.SteelAirlift, 0); }, "relief without alert");
        Reject<InvalidOperationException>(delegate { State(29, 150).IssueAlert("forge-1", 0, 1).Relieve("forge-1", SiegePlanRelief.SteelAirlift, 0); }, "insufficient steel");
        Reject<InvalidOperationException>(delegate { State(30, 149).IssueAlert("forge-1", 0, 1).Relieve("forge-1", SiegePlanRelief.ReliefFunds, 0); }, "insufficient funds");
        Reject<ArgumentOutOfRangeException>(delegate { alert.Relieve("forge-1", (SiegePlanRelief)0, 0); }, "operation below range");
        Reject<ArgumentOutOfRangeException>(delegate { alert.Relieve("forge-1", (SiegePlanRelief)4, 0); }, "operation above range");
        Reject<ArgumentOutOfRangeException>(delegate { alert.Relieve("forge-1", SiegePlanRelief.RefugeeShelter, 0); }, "zero refugees");
        Reject<ArgumentOutOfRangeException>(delegate { alert.Relieve("forge-1", SiegePlanRelief.RefugeeShelter, -1); }, "negative refugees");
        Reject<ArgumentOutOfRangeException>(delegate { alert.Relieve("forge-1", SiegePlanRelief.RefugeeShelter, 11); }, "excess refugees");
        Reject<ArgumentOutOfRangeException>(delegate { alert.Relieve("forge-1", SiegePlanRelief.SteelAirlift, 1); }, "airlift with refugees");
        Reject<ArgumentOutOfRangeException>(delegate { alert.Relieve("forge-1", SiegePlanRelief.ReliefFunds, 1); }, "funds with refugees");
    }

    private static void TestInvalidInputs()
    {
        Reject<ArgumentNullException>(delegate { new SiegePlanCity(null, 0, SiegePlanSafety.Neutral, false, -1, 0); }, "null id");
        Reject<ArgumentException>(delegate { new SiegePlanCity("", 0, SiegePlanSafety.Neutral, false, -1, 0); }, "empty id");
        string excluded = new String(new char[] { (char)65, (char)110, (char)111, (char)109, (char)97, (char)108, (char)121, '-', '1' });
        Reject<ArgumentException>(delegate { new SiegePlanCity(excluded, 0, SiegePlanSafety.Neutral, false, -1, 0); }, "excluded id");
        Reject<ArgumentException>(delegate { new SiegePlanCity("forge-0", 0, SiegePlanSafety.Neutral, false, -1, 0); }, "tier below range");
        Reject<ArgumentException>(delegate { new SiegePlanCity("forge-5", 0, SiegePlanSafety.Neutral, false, -1, 0); }, "tier above range");
        Reject<ArgumentException>(delegate { new SiegePlanCity("Forge-1", 0, SiegePlanSafety.Neutral, false, -1, 0); }, "case sensitive id");
        Reject<ArgumentOutOfRangeException>(delegate { new SiegePlanCity("forge-1", -1, SiegePlanSafety.Neutral, false, -1, 0); }, "negative residents");
        Reject<ArgumentOutOfRangeException>(delegate { new SiegePlanCity("forge-1", 0, (SiegePlanSafety)(-1), false, -1, 0); }, "safety below range");
        Reject<ArgumentOutOfRangeException>(delegate { new SiegePlanCity("forge-1", 0, (SiegePlanSafety)5, false, -1, 0); }, "safety above range");
        Reject<ArgumentException>(delegate { new SiegePlanCity("forge-1", 0, SiegePlanSafety.Neutral, false, 0, 0); }, "inactive day");
        Reject<ArgumentException>(delegate { new SiegePlanCity("forge-1", 0, SiegePlanSafety.Neutral, false, -1, 1); }, "inactive severity");
        Reject<ArgumentNullException>(delegate { new CitySiegeLiberationPlanModel(null, 0, 0, 0, 0); }, "null cities");
        Reject<ArgumentException>(delegate { new CitySiegeLiberationPlanModel(new List<SiegePlanCity>(), 0, 0, 0, 0); }, "empty cities");
        List<SiegePlanCity> duplicate = Cities(0, SiegePlanSafety.Neutral); duplicate[1] = duplicate[0];
        Reject<ArgumentException>(delegate { new CitySiegeLiberationPlanModel(duplicate, 0, 0, 0, 0); }, "duplicate city");
        List<SiegePlanCity> nullCity = Cities(0, SiegePlanSafety.Neutral); nullCity[0] = null;
        Reject<ArgumentException>(delegate { new CitySiegeLiberationPlanModel(nullCity, 0, 0, 0, 0); }, "null city");
        Reject<ArgumentOutOfRangeException>(delegate { new CitySiegeLiberationPlanModel(Cities(0, SiegePlanSafety.Neutral), -1, 0, 0, 0); }, "negative steel");
        Reject<ArgumentOutOfRangeException>(delegate { new CitySiegeLiberationPlanModel(Cities(0, SiegePlanSafety.Neutral), 0, -1, 0, 0); }, "negative silver");
        Reject<ArgumentOutOfRangeException>(delegate { new CitySiegeLiberationPlanModel(Cities(0, SiegePlanSafety.Neutral), 0, 0, -1, 0); }, "negative sheltered");
        Reject<ArgumentOutOfRangeException>(delegate { new CitySiegeLiberationPlanModel(Cities(0, SiegePlanSafety.Neutral), 0, 0, 0, -1); }, "negative initial population");
        Reject<ArgumentException>(delegate { new CitySiegeLiberationPlanModel(Cities(1, SiegePlanSafety.Neutral), 0, 0, 0, 23); }, "population mismatch");
        Reject<OverflowException>(delegate { new CitySiegeLiberationPlanModel(Cities(Int64.MaxValue, SiegePlanSafety.Neutral), 0, 0, 0, Int64.MaxValue); }, "population overflow");
        CitySiegeLiberationPlanModel empty = new CitySiegeLiberationPlanModel(Cities(0, SiegePlanSafety.Neutral), 0, 0, 0, 0);
        Check(empty.InitialPopulation == 0 && empty.Cities.Count == 24, "zero boundary state");
    }

    private static void RoundTrip(CitySiegeLiberationPlanModel state, string description)
    {
        string xml = CitySiegeLiberationPlanXml.Serialize(state);
        CitySiegeLiberationPlanModel loaded = CitySiegeLiberationPlanXml.Deserialize(xml);
        Check(xml == CitySiegeLiberationPlanXml.Serialize(loaded), description + " exact XML");
        Check(CitySiegeLiberationPlanXml.Digest(state) == CitySiegeLiberationPlanXml.Digest(loaded), description + " digest");
        Check(state.Steel == loaded.Steel && state.Silver == loaded.Silver && state.Sheltered == loaded.Sheltered && state.InitialPopulation == loaded.InitialPopulation, description + " resources");
        for (int i = 0; i < state.Cities.Count; i++)
        {
            SiegePlanCity a = state.Cities[i]; SiegePlanCity b = loaded.Cities[i];
            Check(a.Id == b.Id && a.Residents == b.Residents && a.NormalSafety == b.NormalSafety && a.Safety == b.Safety && a.Alert == b.Alert && a.AlertDay == b.AlertDay && a.Severity == b.Severity, description + " city " + a.Id);
        }
    }

    private static void TestXml()
    {
        CitySiegeLiberationPlanModel state = State(60, 300).IssueAlert("forge-1", 12, 3).IssueAlert("skymark-4", 13, 1);
        RoundTrip(state, "active alerts");
        RoundTrip(state.Relieve("forge-1", SiegePlanRelief.RefugeeShelter, 7), "shelter and alert");
        RoundTrip(state.Relieve("forge-1", SiegePlanRelief.SteelAirlift, 0), "airlift");
        RoundTrip(state.Relieve("forge-1", SiegePlanRelief.ReliefFunds, 0), "funds");
        string xml = CitySiegeLiberationPlanXml.Serialize(state);
        Check(CitySiegeLiberationPlanXml.Digest(state).Length == 64, "SHA-256 hex length");
        Reject<ArgumentNullException>(delegate { CitySiegeLiberationPlanXml.Serialize(null); }, "null state");
        Reject<ArgumentNullException>(delegate { CitySiegeLiberationPlanXml.Deserialize(null); }, "null xml");
        Reject<XmlException>(delegate { CitySiegeLiberationPlanXml.Deserialize(""); }, "empty xml");
        Reject<FormatException>(delegate { CitySiegeLiberationPlanXml.Deserialize(xml.Replace("steel=\"60\"", "steel=\"61\"")); }, "resource tampering");
        Reject<FormatException>(delegate { CitySiegeLiberationPlanXml.Deserialize(xml.Replace("severity=\"3\"", "severity=\"2\"")); }, "city tampering");
        Reject<FormatException>(delegate { CitySiegeLiberationPlanXml.Deserialize(xml.Replace("sha256=\"", "sha256=\"0")); }, "digest tampering");
        Reject<FormatException>(delegate { CitySiegeLiberationPlanXml.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version tampering");
        Reject<FormatException>(delegate { CitySiegeLiberationPlanXml.Deserialize(xml.Replace("<siegePlan ", "<siegePlan extra=\"x\" ")); }, "extra attribute");
        Reject<FormatException>(delegate { CitySiegeLiberationPlanXml.Deserialize(xml + " "); }, "noncanonical trailing whitespace");
        Reject<XmlException>(delegate { CitySiegeLiberationPlanXml.Deserialize("<!DOCTYPE snapshot [<!ENTITY x 'bad'>]>" + xml); }, "DTD injection");
        Reject<XmlException>(delegate { CitySiegeLiberationPlanXml.Deserialize("<!DOCTYPE snapshot SYSTEM 'file:///no-such-file'>" + xml); }, "external DTD injection");
    }

    private static int Main()
    {
        try { TestCitiesAndAlerts(); TestRelief(); TestInvalidInputs(); TestXml(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
