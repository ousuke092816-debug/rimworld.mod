using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using Inheritance.World;

public static class CaravanSupplyLineAndAmbushRiskModelTests
{
    static int passed, failed;
    static void Check(bool ok, string label) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + label); } }
    static void Reject(Action a, string label) { try { a(); Check(false, label); } catch (Exception) { Check(true, label); } }
    static CaravanSupplyRouteLeg Leg(string id, int from, int to, int distance, int terrain, int seasonal, int threat, int escape)
    { return new CaravanSupplyRouteLeg(id, from, to, distance, terrain, seasonal, threat, escape); }
    static CaravanSupplyLineAndAmbushRiskModel Model(CaravanSupplyRouteLeg[] legs, SupplyRouteSeason season, int escort, int supply, string[] dlcs)
    { return new CaravanSupplyLineAndAmbushRiskModel(legs, season, escort, supply, dlcs); }
    static XmlDocument Parse(string xml)
    {
        XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null;
        XmlDocument d = new XmlDocument(); d.XmlResolver = null;
        using (StringReader input = new StringReader(xml)) using (XmlReader r = XmlReader.Create(input, s)) d.Load(r);
        return d;
    }
    static void Run()
    {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        CaravanSupplyRouteLeg[] legs = { Leg("a&b", 1, 2, 11, 20, 7, 10, 3), Leg("two", 2, 3, 5, 0, 0, 0, 2) };
        for (int season = 0; season < 4; season++) for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(names[i]);
            CaravanSupplyLineAndAmbushRiskModel m = Model(legs, (SupplyRouteSeason)season, 2, 13, dlcs.ToArray());
            int difficulty = season == 3 ? 27 : season == 1 ? 22 : 24;
            long time = (11L * (100 + difficulty) + 9) / 10;
            int risk = (int)(((800 + difficulty * 10 - 20) * time + 99) / 100);
            Check(m.DifficultyAt(0) == difficulty && m.TravelHundredthsAt(0) == time, "difficulty/time");
            Check(m.EncounterBasisPointsAt(0) == risk && m.EncounterBasisPointsAt(1) == 0, "risk");
            Check(m.TotalTravelHundredths == time + 50 && m.ExpectedEncounterBasisPoints == risk && m.AnyEncounterBasisPoints == risk, "totals");
            Check(m.SafeWithdrawalCostAt(1) == 43 + ((time + 50) * 13 + 99) / 100, "withdrawal");
            CaravanSupplyLineAndAmbushRiskModel copy = CaravanSupplyLineAndAmbushRiskModel.FromXml(m.ToXml());
            Check(copy.ToXml() == m.ToXml() && copy.IntegrityDigest == m.IntegrityDigest, "xml roundtrip");
            Check(copy.Legs.Count == 2 && copy.Legs[0].Id == "a&b" && copy.EnabledDlcs.Count == dlcs.Count && copy.Season == m.Season && copy.EscortStrength == 2 && copy.DailySupplyCost == 13, "fields");
        }
        CaravanSupplyLineAndAmbushRiskModel max = Model(new CaravanSupplyRouteLeg[] { Leg("max", 0, 1, 10000, 100, 100, 100, 1000000) }, SupplyRouteSeason.Winter, 0, 1000000, names);
        Check(max.DifficultyAt(0) == 200 && max.TravelHundredthsAt(0) == 300000 && max.EncounterBasisPointsAt(0) == 9500, "maximum");
        Check(max.SafeWithdrawalCostAt(0) == 13000000000L, "long withdrawal");
        CaravanSupplyLineAndAmbushRiskModel zero = Model(new CaravanSupplyRouteLeg[] { Leg("z", 0, 1, 1, 0, 0, 0, 0) }, SupplyRouteSeason.Summer, 1000, 0, new string[0]);
        Check(zero.TravelHundredthsAt(0) == 10 && zero.AnyEncounterBasisPoints == 0 && zero.SafeWithdrawalCostAt(0) == 0, "minimum");
        Reject(delegate { Leg("", 0, 1, 1, 0, 0, 0, 0); }, "empty id");
        Reject(delegate { Leg("x", 0, 0, 1, 0, 0, 0, 0); }, "same tile");
        Reject(delegate { Leg("x", 0, 1, 0, 0, 0, 0, 0); }, "distance low");
        Reject(delegate { Leg("x", 0, 1, 10001, 0, 0, 0, 0); }, "distance high");
        Reject(delegate { Leg("x", 0, 1, 1, 101, 0, 0, 0); }, "terrain high");
        Reject(delegate { Leg("x", 0, 1, 1, 0, -1, 0, 0); }, "seasonal low");
        Reject(delegate { Leg("x", 0, 1, 1, 0, 0, 101, 0); }, "threat high");
        Reject(delegate { Leg("x", 0, 1, 1, 0, 0, 0, 1000001); }, "escape high");
        Reject(delegate { Model(new CaravanSupplyRouteLeg[0], SupplyRouteSeason.Spring, 0, 0, names); }, "empty route");
        Reject(delegate { Model(new CaravanSupplyRouteLeg[] { legs[0], Leg("x", 4, 5, 1, 0, 0, 0, 0) }, SupplyRouteSeason.Spring, 0, 0, names); }, "disconnected");
        Reject(delegate { Model(new CaravanSupplyRouteLeg[] { legs[0], Leg("x", 2, 1, 1, 0, 0, 0, 0) }, SupplyRouteSeason.Spring, 0, 0, names); }, "cycle");
        Reject(delegate { Model(new CaravanSupplyRouteLeg[] { legs[0], Leg("a&b", 2, 3, 1, 0, 0, 0, 0) }, SupplyRouteSeason.Spring, 0, 0, names); }, "duplicate id");
        Reject(delegate { Model(legs, (SupplyRouteSeason)4, 0, 0, names); }, "bad season");
        Reject(delegate { Model(legs, SupplyRouteSeason.Spring, 1001, 0, names); }, "escort high");
        Reject(delegate { Model(legs, SupplyRouteSeason.Spring, 0, -1, names); }, "supply low");
        Reject(delegate { Model(legs, SupplyRouteSeason.Spring, 0, 0, new string[] { "Anomaly" }); }, "Anomaly");
        Reject(delegate { Model(legs, SupplyRouteSeason.Spring, 0, 0, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { zero.DifficultyAt(-1); }, "index low"); Reject(delegate { zero.SafeWithdrawalCostAt(1); }, "index high");
        string xml = max.ToXml();
        string[] rootAttributes = { "version", "season", "escort", "dailySupply", "sha256" };
        foreach (string attr in rootAttributes) { XmlDocument d = Parse(xml); d.DocumentElement.SetAttribute(attr, "invalid"); string changed = d.OuterXml; Reject(delegate { CaravanSupplyLineAndAmbushRiskModel.FromXml(changed); }, "root " + attr); }
        string[] legAttributes = { "id", "from", "to", "distance", "terrain", "seasonal", "threat", "escape" };
        foreach (string attr in legAttributes) { XmlDocument d = Parse(xml); ((XmlElement)d.GetElementsByTagName("Leg")[0]).SetAttribute(attr, "invalid"); string changed = d.OuterXml; Reject(delegate { CaravanSupplyLineAndAmbushRiskModel.FromXml(changed); }, "leg " + attr); }
        { XmlDocument d = Parse(xml); ((XmlElement)d.GetElementsByTagName("Dlc")[0]).SetAttribute("name", "Anomaly"); string changed = d.OuterXml; Reject(delegate { CaravanSupplyLineAndAmbushRiskModel.FromXml(changed); }, "dlc mutation"); }
        Reject(delegate { CaravanSupplyLineAndAmbushRiskModel.FromXml("<!DOCTYPE CaravanSupplyLine [<!ENTITY x 'x'>]>" + xml); }, "DTD");
        Reject(delegate { CaravanSupplyLineAndAmbushRiskModel.FromXml(xml.Replace("distance=\"10000\"", "distance=\"9999\"")); }, "valid field digest mismatch");
        Reject(delegate { CaravanSupplyLineAndAmbushRiskModel.FromXml(xml.Replace("<Leg ", "<Extra/><Leg ")); }, "extra element");
    }
    public static int Main() { try { Run(); } catch (Exception e) { failed++; Console.WriteLine(e); } Console.WriteLine("passed=" + passed + " failed=" + failed); return failed == 0 ? 0 : 1; }
}
