using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Colony;

public static class SeasonalFoodAndHeatingModelTests
{
    private static int passed;
    private static int failed;
    private static readonly SeasonalFoodShipment[] Empty = new SeasonalFoodShipment[0];

    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name + " accepted"); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (OverflowException) { Check(true, name); }
        catch (XmlException) { Check(true, name); }
        catch (NotSupportedException) { Check(true, name); }
    }

    private static SeasonalFoodSite Site(string id, SeasonalFoodSpecialty specialty, int residents, long stock, int spring, int summer, int autumn, int winter, int heat, IEnumerable<SeasonalFoodShipment> shipments)
    { return new SeasonalFoodSite(id, specialty, residents, stock, spring, summer, autumn, winter, heat, shipments); }

    private static SeasonalFoodSite Basic(long stock, IEnumerable<SeasonalFoodShipment> shipments)
    { return Site("site", SeasonalFoodSpecialty.Farming, 2, stock, 1, 2, 3, 4, 125, shipments); }

    private static SeasonalFoodAndHeatingModel Model(int day, SeasonalFoodSite site)
    { return new SeasonalFoodAndHeatingModel(day, new SeasonalFoodSite[] { site }); }

    private static string Rehash(string xml)
    {
        const string pattern = " sha256=\"[0-9a-f]{64}\"";
        if (Regex.Matches(xml, pattern).Count != 1) throw new InvalidOperationException("Expected exactly one digest");
        string unsigned = Regex.Replace(xml, pattern, "");
        StringBuilder hex = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(unsigned))) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return Regex.Replace(xml, pattern, " sha256=\"" + hex.ToString() + "\"");
    }

    private static void Mutate(string xml, string from, string to, string name)
    {
        Check(xml.Contains(from), name + " mutation source exists");
        string changed = xml.Replace(from, to);
        Check(changed != xml, name + " changed");
        string rehashed = Rehash(changed);
        Reject(delegate { SeasonalFoodAndHeatingXmlCodec.Deserialize(rehashed); }, name + " rehashed rejection");
    }

    private static void SeasonsAndAlerts()
    {
        int[] days = { 0, 14, 15, 29, 30, 44, 45, 59, 60, 1000000 };
        SeasonalFoodSeason[] seasons = { SeasonalFoodSeason.Spring, SeasonalFoodSeason.Spring, SeasonalFoodSeason.Summer, SeasonalFoodSeason.Summer, SeasonalFoodSeason.Autumn, SeasonalFoodSeason.Autumn, SeasonalFoodSeason.Winter, SeasonalFoodSeason.Winter, SeasonalFoodSeason.Spring, SeasonalFoodSeason.Autumn };
        for (int i = 0; i < days.Length; i++) Check(SeasonalFoodAndHeatingModel.SeasonAt(days[i]) == seasons[i], "season boundary " + days[i]);
        for (int kind = 0; kind < 5; kind++)
        {
            SeasonalFoodSite s = Site("site", (SeasonalFoodSpecialty)kind, 2, 20, 1, 2, 3, 4, 125, Empty);
            for (int season = 0; season < 4; season++)
            {
                SeasonalFoodAndHeatingModel m = Model(season * 15, s);
                SeasonalFoodAssessment a = m.Assess("site");
                Check(s.DailyFood((SeasonalFoodSeason)season) == 2 * (season + 1), "daily rate matrix");
                Check(a.DailyFood == 2 * (season + 1), "assessment rate matrix");
                Check(a.HeatingWatts == (season == 3 ? 125 : 0), "heating matrix");
                Check(!a.NextArrivalDay.HasValue && !a.ShortfallBeforeNextArrival, "no arrival matrix");
                string xml = SeasonalFoodAndHeatingXmlCodec.Serialize(m);
                Check(SeasonalFoodAndHeatingXmlCodec.Serialize(SeasonalFoodAndHeatingXmlCodec.Deserialize(xml)) == xml, "matrix XML round trip");
            }
        }
        long[] stock = { 0, 1, 2, 3, 6, 7, 14, 15 };
        FoodReserveAlert[] expected = { FoodReserveAlert.Emergency, FoodReserveAlert.Emergency, FoodReserveAlert.Emergency, FoodReserveAlert.ThreeDays, FoodReserveAlert.ThreeDays, FoodReserveAlert.SevenDays, FoodReserveAlert.SevenDays, FoodReserveAlert.None };
        for (int i = 0; i < stock.Length; i++) Check(Model(0, Basic(stock[i], Empty)).Assess("site").Alert == expected[i], "alert boundary " + stock[i]);
        Check(Model(0, Site("z", SeasonalFoodSpecialty.Medical, 0, 0, 2, 2, 2, 2, 0, Empty)).Assess("z").Alert == FoodReserveAlert.None, "zero residents");
        Check(Model(0, Site("z", SeasonalFoodSpecialty.Medical, 5, 0, 0, 0, 0, 0, 0, Empty)).Assess("z").Alert == FoodReserveAlert.None, "zero rate");
        Check(Site("max", SeasonalFoodSpecialty.Trading, 100000, 1000000000000L, 100000, 100000, 100000, 100000, 1000000000, Empty).DailyFood(SeasonalFoodSeason.Winter) == 10000000000L, "maximum multiplication uses long");
    }

    private static void ShipmentsAndSnapshot()
    {
        SeasonalFoodShipment late = new SeasonalFoodShipment("z", 10, 15, 2);
        SeasonalFoodShipment early = new SeasonalFoodShipment("a", 20, 15, 1);
        List<SeasonalFoodShipment> input = new List<SeasonalFoodShipment>(); input.Add(late); input.Add(early);
        SeasonalFoodSite s = Basic(2, input);
        SeasonalFoodAndHeatingModel m = Model(14, s);
        input.Clear();
        Check(s.Shipments.Count == 2 && s.Shipments[0].Id == "a" && s.Shipments[1].Id == "z", "shipments copied and sorted");
        Check(late.ArrivalDay == 17 && early.ArrivalDay == 16, "delay included");
        Check(m.Assess("site").NextArrivalDay == 16 && m.Assess("site").ShortfallBeforeNextArrival, "shortage across season");
        Check(!Model(14, Basic(6, new SeasonalFoodShipment[] { early })).Assess("site").ShortfallBeforeNextArrival, "exact stock across season");
        Check(Model(14, Basic(5, new SeasonalFoodShipment[] { early })).Assess("site").ShortfallBeforeNextArrival, "one below stock across season");
        Check(!Model(14, Basic(0, new SeasonalFoodShipment[] { new SeasonalFoodShipment("now", 1, 14, 0) })).Assess("site").ShortfallBeforeNextArrival, "arrival before consumption");
        SeasonalFoodSite other = Site("A", SeasonalFoodSpecialty.Mining, 3, 44, 4, 5, 6, 7, 8, Empty);
        List<SeasonalFoodSite> sites = new List<SeasonalFoodSite>(); sites.Add(s); sites.Add(other);
        SeasonalFoodAndHeatingModel multi = new SeasonalFoodAndHeatingModel(14, sites); sites.Clear();
        Check(multi.Sites.Count == 2 && multi.Sites[0].Id == "A" && multi.Sites[1].Id == "site", "sites copied and sorted");
        Reject(delegate { multi.Sites.Add(other); }, "sites read-only");
        Reject(delegate { s.Shipments.Clear(); }, "shipments read-only");
        string xml = SeasonalFoodAndHeatingXmlCodec.Serialize(multi);
        SeasonalFoodAndHeatingModel copy = SeasonalFoodAndHeatingXmlCodec.Deserialize(xml);
        Check(SeasonalFoodAndHeatingXmlCodec.Serialize(copy) == xml, "full XML exact round trip");
        Check(copy.StateDigest == multi.StateDigest && copy.Day == 14 && copy.Season == SeasonalFoodSeason.Spring, "model fields round trip");
        SeasonalFoodSite c = copy.Sites[1];
        Check(c.Id == s.Id && c.Specialty == s.Specialty && c.Residents == s.Residents && c.FoodStock == s.FoodStock, "site identity round trip");
        Check(c.SpringRate == 1 && c.SummerRate == 2 && c.AutumnRate == 3 && c.WinterRate == 4 && c.WinterHeatingWatts == 125, "site rates round trip");
        Check(c.Shipments.Count == 2 && c.Shipments[0].Id == "a" && c.Shipments[0].Food == 20 && c.Shipments[0].ScheduledDay == 15 && c.Shipments[0].DelayDays == 1 && c.Shipments[0].ArrivalDay == 16, "shipment fields round trip");
        Check(c.Shipments[1].Id == "z" && c.Shipments[1].Food == 10 && c.Shipments[1].ScheduledDay == 15 && c.Shipments[1].DelayDays == 2, "second shipment round trip");
        SeasonalFoodShipment max = new SeasonalFoodShipment(new string('x', 128), 1000000000L, 990000, 10000);
        Check(max.ArrivalDay == 1000000 && max.Food == 1000000000L, "shipment upper bounds");
        SeasonalFoodAndHeatingModel escaped = Model(0, Site("a&<\"b", SeasonalFoodSpecialty.Forging, 1, 1, 1, 1, 1, 1, 0, new SeasonalFoodShipment[] { new SeasonalFoodShipment("p&<\"", 1, 0, 0) }));
        string escapedXml = SeasonalFoodAndHeatingXmlCodec.Serialize(escaped);
        SeasonalFoodAndHeatingModel decoded = SeasonalFoodAndHeatingXmlCodec.Deserialize(escapedXml);
        Check(decoded.Sites[0].Id == "a&<\"b" && decoded.Sites[0].Shipments[0].Id == "p&<\"", "escaped identifiers round trip");
        Check(SeasonalFoodAndHeatingXmlCodec.Serialize(decoded) == escapedXml, "escaped XML exact round trip");
    }

    private static void InvalidInputs()
    {
        string excluded = "Ano" + "maly";
        string[] badIds = { null, "", " ", " leading", "trailing ", new string('x', 129), "x\u0001", excluded, "x" + excluded.ToUpperInvariant() + "x" };
        foreach (string id in badIds)
        {
            string value = id;
            Reject(delegate { new SeasonalFoodShipment(value, 1, 0, 0); }, "shipment invalid ID");
            Reject(delegate { Site(value, SeasonalFoodSpecialty.Farming, 1, 1, 1, 1, 1, 1, 1, Empty); }, "site invalid ID");
            Reject(delegate { Model(0, Basic(1, Empty)).Assess(value); }, "assess invalid ID");
        }
        Reject(delegate { new SeasonalFoodShipment("p", 0, 0, 0); }, "zero food");
        Reject(delegate { new SeasonalFoodShipment("p", 1000000001L, 0, 0); }, "food above maximum");
        Reject(delegate { new SeasonalFoodShipment("p", 1, -1, 0); }, "negative scheduled day");
        Reject(delegate { new SeasonalFoodShipment("p", 1, 1000001, 0); }, "scheduled day above maximum");
        Reject(delegate { new SeasonalFoodShipment("p", 1, 0, -1); }, "negative delay");
        Reject(delegate { new SeasonalFoodShipment("p", 1, 0, 10001); }, "delay above maximum");
        Reject(delegate { new SeasonalFoodShipment("p", 1, 999999, 2); }, "arrival above maximum");
        Reject(delegate { SeasonalFoodAndHeatingModel.SeasonAt(-1); }, "negative day");
        Reject(delegate { SeasonalFoodAndHeatingModel.SeasonAt(1000001); }, "day above maximum");
        Reject(delegate { Basic(1, Empty).DailyFood((SeasonalFoodSeason)4); }, "unknown season");
        Reject(delegate { Site("s", (SeasonalFoodSpecialty)5, 1, 1, 1, 1, 1, 1, 1, Empty); }, "unknown specialty");
        Reject(delegate { Site("s", SeasonalFoodSpecialty.Farming, -1, 1, 1, 1, 1, 1, 1, Empty); }, "negative residents");
        Reject(delegate { Site("s", SeasonalFoodSpecialty.Farming, 100001, 1, 1, 1, 1, 1, 1, Empty); }, "residents maximum");
        Reject(delegate { Basic(-1, Empty); }, "negative stock");
        Reject(delegate { Basic(1000000000001L, Empty); }, "stock maximum");
        for (int field = 0; field < 5; field++)
        {
            int index = field;
            foreach (int bad in new int[] { -1, field == 4 ? 1000000001 : 100001 })
            {
                int[] values = { 1, 1, 1, 1, 1 }; values[index] = bad;
                Reject(delegate { Site("s", SeasonalFoodSpecialty.Farming, 1, 1, values[0], values[1], values[2], values[3], values[4], Empty); }, "invalid rate or heat " + field);
            }
        }
        Reject(delegate { Basic(1, null); }, "null shipments");
        Reject(delegate { Basic(1, new SeasonalFoodShipment[] { null }); }, "null shipment");
        SeasonalFoodShipment p = new SeasonalFoodShipment("p", 1, 0, 0);
        Reject(delegate { Basic(1, new SeasonalFoodShipment[] { p, p }); }, "duplicate shipments");
        Reject(delegate { new SeasonalFoodAndHeatingModel(0, null); }, "null sites");
        Reject(delegate { new SeasonalFoodAndHeatingModel(0, new SeasonalFoodSite[0]); }, "empty sites");
        Reject(delegate { new SeasonalFoodAndHeatingModel(0, new SeasonalFoodSite[] { null }); }, "null site");
        SeasonalFoodSite s = Basic(1, Empty);
        Reject(delegate { new SeasonalFoodAndHeatingModel(0, new SeasonalFoodSite[] { s, s }); }, "duplicate sites");
        Reject(delegate { Model(1, Basic(1, new SeasonalFoodShipment[] { p })); }, "past shipment");
        Reject(delegate { Model(0, s).Assess("unknown"); }, "unknown site");
        Reject(delegate { SeasonalFoodAndHeatingXmlCodec.Serialize(null); }, "null serialize");
        Reject(delegate { SeasonalFoodAndHeatingXmlCodec.ComputeDigest(null); }, "null digest");
        Reject(delegate { SeasonalFoodAndHeatingXmlCodec.Deserialize(null); }, "null XML");
        Reject(delegate { SeasonalFoodAndHeatingXmlCodec.Deserialize(""); }, "empty XML");
        Reject(delegate { SeasonalFoodAndHeatingXmlCodec.Deserialize(new string('x', 10000001)); }, "oversized XML");
        List<SeasonalFoodShipment> shipments = new List<SeasonalFoodShipment>();
        List<SeasonalFoodSite> sites = new List<SeasonalFoodSite>();
        for (int i = 0; i < 10000; i++)
        {
            string id = "id" + i.ToString(CultureInfo.InvariantCulture);
            shipments.Add(new SeasonalFoodShipment(id, 1, 0, 0));
            sites.Add(Site(id, SeasonalFoodSpecialty.Farming, 0, 0, 0, 0, 0, 0, 0, Empty));
        }
        Check(Basic(0, shipments).Shipments.Count == 10000, "maximum shipment count");
        Check(new SeasonalFoodAndHeatingModel(0, sites).Sites.Count == 10000, "maximum site count");
        shipments.Add(new SeasonalFoodShipment("overflow", 1, 0, 0));
        sites.Add(Basic(0, Empty));
        Reject(delegate { Basic(0, shipments); }, "shipment count overflow");
        Reject(delegate { new SeasonalFoodAndHeatingModel(0, sites); }, "site count overflow");
    }

    private static void XmlMutations()
    {
        SeasonalFoodShipment p = new SeasonalFoodShipment("p", 5, 3, 1);
        string xml = SeasonalFoodAndHeatingXmlCodec.Serialize(Model(0, Basic(10, new SeasonalFoodShipment[] { p })));
        Reject(delegate { SeasonalFoodAndHeatingXmlCodec.Deserialize(xml.Replace("stock=\"10\"", "stock=\"11\"")); }, "unhashed valid edit");
        string validEdit = Rehash(xml.Replace("stock=\"10\"", "stock=\"11\""));
        Check(SeasonalFoodAndHeatingXmlCodec.Deserialize(validEdit).Sites[0].FoodStock == 11, "valid rehashed edit accepted; digest is not authentication");
        Mutate(xml, "version=\"1\"", "version=\"2\"", "version");
        Mutate(xml, "day=\"0\"", "day=\"01\"", "noncanonical day");
        Mutate(xml, "day=\"0\"", "day=\"1000001\"", "day range");
        Mutate(xml, "version=\"1\"", "version=\"1\" extra=\"x\"", "extra root attribute");
        Mutate(xml, "id=\"site\"", "id=\"\"", "empty site id");
        Mutate(xml, "id=\"site\"", "id=\"Ano" + "maly\"", "excluded site id");
        Mutate(xml, "specialty=\"Farming\"", "specialty=\"5\"", "invalid specialty");
        Mutate(xml, "residents=\"2\"", "residents=\"100001\"", "residents range");
        Mutate(xml, "stock=\"10\"", "stock=\"-1\"", "negative stock");
        Mutate(xml, "spring=\"1\"", "spring=\"01\"", "noncanonical rate");
        Mutate(xml, "heatingWatts=\"125\"", "heatingWatts=\"1000000001\"", "heat range");
        Mutate(xml, "food=\"5\"", "food=\"0\"", "shipment food range");
        Mutate(xml, "delayDays=\"1\"", "delayDays=\"10001\"", "delay range");
        Mutate(xml, "<shipment ", "<unknown ", "unknown element");
        Mutate(xml, " />", " extra=\"x\" />", "extra shipment attribute");
        Mutate(xml, " />", ">text</shipment>", "shipment content");
        Mutate(xml, "</seasonalFoodHeating>", "<site /></seasonalFoodHeating>", "extra invalid site");
        Mutate(xml, "</site>", "<shipment id=\"p\" food=\"5\" scheduledDay=\"3\" delayDays=\"1\" /></site>", "duplicate shipment XML");
        Reject(delegate { SeasonalFoodAndHeatingXmlCodec.Deserialize("<!DOCTYPE seasonalFoodHeating [<!ENTITY x SYSTEM 'file:///c:/secret'>]>" + xml); }, "DTD injection");
    }

    public static int Main()
    {
        try { SeasonsAndAlerts(); ShipmentsAndSnapshot(); InvalidInputs(); XmlMutations(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED " + ex); }
        Console.WriteLine("Batch 156b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
