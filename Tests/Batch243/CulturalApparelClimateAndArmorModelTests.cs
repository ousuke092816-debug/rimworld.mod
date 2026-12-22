using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

public static class CulturalApparelClimateAndArmorModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Ids = {
        "INH_App_StarmoundArmor", "INH_App_StarmoundMantle", "INH_App_IrontreeCoat", "INH_App_IrontreeHood",
        "INH_App_ForgeArmor", "INH_App_ForgeMask", "INH_App_WhitecrownCoat", "INH_App_WhitecrownHelm",
        "INH_App_TideringCoat", "INH_App_TideringBoots", "INH_App_SkymarkCoat", "INH_App_SkymarkGoggles" };
    private static readonly string[] DlcNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool condition, string name)
    {
        if (condition) { passed++; return; }
        failed++; Console.WriteLine("FAIL: " + name);
    }
    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + name); }
        catch (T) { passed++; }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + name + " threw " + e.GetType().Name); }
    }
    private static CulturalApparelProtection Protection(CulturalApparelBodyPart part, decimal sharp, decimal blunt, decimal heat)
    { return new CulturalApparelProtection(part, sharp, blunt, heat); }
    private static CulturalApparelMeasurement Item(string id, decimal min, decimal max, decimal penalty, decimal cost, decimal utility, params CulturalApparelProtection[] parts)
    { return new CulturalApparelMeasurement(id, min, max, penalty, cost, utility, parts); }
    private static List<CulturalApparelMeasurement> Items()
    {
        List<CulturalApparelMeasurement> items = new List<CulturalApparelMeasurement>();
        foreach (string id in Ids)
            items.Add(Item(id, -10, 30, 0.2m, 10, 20,
                Protection(CulturalApparelBodyPart.Torso, 0.5m, 0.4m, 0.3m),
                Protection(CulturalApparelBodyPart.Head, 0.6m, 0.5m, 0.4m)));
        return items;
    }
    private static CulturalApparelClimateAndArmorModel Model(int mask)
    {
        List<string> dlcs = new List<string>();
        for (int i = 0; i < DlcNames.Length; i++) if ((mask & (1 << i)) != 0) dlcs.Add(DlcNames[i]);
        return new CulturalApparelClimateAndArmorModel(Items(), dlcs);
    }
    private static CulturalApparelCriteria Criteria(decimal cold, decimal heat, decimal work, decimal sharp, decimal blunt, decimal armorHeat, decimal efficiencyMin, decimal efficiencyMax)
    { return new CulturalApparelCriteria(cold, heat, work, sharp, blunt, armorHeat, efficiencyMin, efficiencyMax); }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
        using (StringReader input = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
        return doc;
    }
    private static string Rehash(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        root.RemoveAttribute("sha256");
        byte[] digest;
        using (SHA256 sha = SHA256.Create()) digest = sha.ComputeHash(Encoding.UTF8.GetBytes(doc.OuterXml));
        StringBuilder result = new StringBuilder();
        foreach (byte b in digest) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        root.SetAttribute("sha256", result.ToString());
        return doc.OuterXml;
    }
    private static void Mutate(string original, string name, Action<XmlDocument> mutation)
    {
        XmlDocument doc = Parse(original); mutation(doc);
        string xml = Rehash(doc);
        Reject<Exception>(delegate { CulturalApparelClimateAndArmorModel.FromXml(xml); }, "rehashed " + name);
    }
    private static XmlElement Element(XmlDocument doc, string path) { return (XmlElement)doc.SelectSingleNode(path); }

    private static void TestNormal()
    {
        Check(CulturalApparelClimateAndArmorModel.Catalogue.Count == 12, "catalogue count");
        for (int i = 0; i < Ids.Length; i++) Check(CulturalApparelClimateAndArmorModel.Catalogue[i] == Ids[i], "catalogue " + i);
        for (int mask = 0; mask < 16; mask++)
        {
            CulturalApparelClimateAndArmorModel m = Model(mask);
            string xml = m.ToXml();
            CulturalApparelClimateAndArmorModel round = CulturalApparelClimateAndArmorModel.FromXml(xml);
            Check(round.ToXml() == xml, "round-trip XML " + mask);
            Check(round.Digest == m.Digest && m.Digest.Length == 64, "round-trip digest " + mask);
            Check(round.Measurements.Count == 12, "round-trip count " + mask);
            for (int i = 0; i < DlcNames.Length; i++) Check(round.Dlcs.Contains(DlcNames[i]) == ((mask & (1 << i)) != 0), "DLC subset " + mask + "/" + i);
            foreach (CulturalApparelMeasurement item in round.Measurements)
            {
                Check(Array.IndexOf(Ids, item.Id) >= 0 && item.MinimumTemperature == -10 && item.MaximumTemperature == 30 && item.WorkPenalty == 0.2m && item.Cost == 10 && item.Utility == 20 && item.UtilityPerCost == 2, "measurement fields " + item.Id);
                Check(item.Protections.Count == 2 && item.Protections[0].Part == CulturalApparelBodyPart.Head && item.Protections[0].Sharp == 0.6m && item.Protections[0].Blunt == 0.5m && item.Protections[0].Heat == 0.4m && item.Protections[1].Part == CulturalApparelBodyPart.Torso && item.Protections[1].Sharp == 0.5m && item.Protections[1].Blunt == 0.4m && item.Protections[1].Heat == 0.3m, "protection fields " + item.Id);
            }
        }
        foreach (CulturalApparelBodyPart p in Enum.GetValues(typeof(CulturalApparelBodyPart)))
            Check(Protection(p, 0, 1, 2).Part == p, "body part " + p);
        CulturalApparelClimateAndArmorModel model = Model(15);
        Check(model.Evaluate(Criteria(-10, 30, 0.2m, 0.5m, 0.4m, 0.3m, 2, 2)).Count == 0, "inclusive finding boundaries");
        ReadOnlyCollection<CulturalApparelFinding> findings = model.Evaluate(Criteria(-11, 31, 0.1m, 0.7m, 0.6m, 0.5m, 3, 4));
        Check(findings.Count == 120, "all low efficiency findings");
        Dictionary<string, int> counts = new Dictionary<string, int>();
        foreach (CulturalApparelFinding f in findings)
        {
            if (!counts.ContainsKey(f.Metric)) counts.Add(f.Metric, 0);
            counts[f.Metric]++;
            bool partMetric = f.Metric == "Sharp" || f.Metric == "Blunt" || f.Metric == "HeatArmor";
            Check(f.Part.HasValue == partMetric && Array.IndexOf(Ids, f.Id) >= 0 && f.Actual != f.Limit, "finding fields " + f.Metric);
            if (f.Metric == "Cold") Check(f.Actual == -10 && f.Limit == -11, "cold values");
            if (f.Metric == "Heat") Check(f.Actual == 30 && f.Limit == 31, "heat values");
            if (f.Metric == "WorkPenalty") Check(f.Actual == 0.2m && f.Limit == 0.1m, "work values");
            if (f.Metric == "EfficiencyMinimum") Check(f.Actual == 2 && f.Limit == 3, "low efficiency values");
            if (f.Metric == "Sharp") Check(f.Actual == (f.Part == CulturalApparelBodyPart.Head ? 0.6m : 0.5m) && f.Limit == 0.7m, "sharp values");
            if (f.Metric == "Blunt") Check(f.Actual == (f.Part == CulturalApparelBodyPart.Head ? 0.5m : 0.4m) && f.Limit == 0.6m, "blunt values");
            if (f.Metric == "HeatArmor") Check(f.Actual == (f.Part == CulturalApparelBodyPart.Head ? 0.4m : 0.3m) && f.Limit == 0.5m, "heat armor values");
        }
        foreach (string metric in new string[] { "Cold", "Heat", "WorkPenalty", "EfficiencyMinimum" }) Check(counts.ContainsKey(metric) && counts[metric] == 12, metric + " count");
        foreach (string metric in new string[] { "Sharp", "Blunt", "HeatArmor" }) Check(counts.ContainsKey(metric) && counts[metric] == 24, metric + " count");
        findings = model.Evaluate(Criteria(-10, 30, 0.2m, 0, 0, 0, 0, 1));
        Check(findings.Count == 12, "high efficiency count");
        foreach (CulturalApparelFinding f in findings) Check(f.Metric == "EfficiencyMaximum" && !f.Part.HasValue && f.Actual == 2 && f.Limit == 1, "high efficiency fields");
        List<CulturalApparelMeasurement> reversed = Items(); reversed.Reverse();
        Check(new CulturalApparelClimateAndArmorModel(reversed, new string[] { "Odyssey", "Biotech", "Ideology", "Royalty" }).ToXml() == model.ToXml(), "canonical ordering");
        Reject<NotSupportedException>(delegate { ((IList<CulturalApparelMeasurement>)model.Measurements).Add(Items()[0]); }, "read-only measurements");
        Reject<NotSupportedException>(delegate { ((IList<string>)model.Dlcs).Add("Royalty"); }, "read-only DLCs");
        Reject<NotSupportedException>(delegate { ((IList<CulturalApparelProtection>)model.Measurements[0].Protections).Clear(); }, "read-only protections");
    }

    private static void TestInvalid()
    {
        CulturalApparelProtection p = Protection(CulturalApparelBodyPart.Head, 0, 0, 0);
        Check(Item(Ids[0], -200, 200, 0, 0.000001m, 1000000000m, p).UtilityPerCost == 1000000000000000m, "numeric extrema");
        Check(Item(Ids[0], 200, 200, 1, 1000000000m, 0, p).UtilityPerCost == 0, "other extrema");
        Check(Criteria(-200, 200, 1, 2, 2, 2, 0, 1000000000000000m) != null, "criteria extrema");
        Reject<ArgumentOutOfRangeException>(delegate { Protection((CulturalApparelBodyPart)99, 0, 0, 0); }, "unknown body part");
        foreach (decimal v in new decimal[] { -0.000001m, 2.000001m })
        {
            decimal value = v;
            Reject<ArgumentOutOfRangeException>(delegate { Protection(CulturalApparelBodyPart.Head, value, 0, 0); }, "sharp out of range");
            Reject<ArgumentOutOfRangeException>(delegate { Protection(CulturalApparelBodyPart.Head, 0, value, 0); }, "blunt out of range");
            Reject<ArgumentOutOfRangeException>(delegate { Protection(CulturalApparelBodyPart.Head, 0, 0, value); }, "heat armor out of range");
        }
        Reject<ArgumentNullException>(delegate { Item(null, 0, 0, 0, 1, 0, p); }, "null ID");
        Reject<ArgumentException>(delegate { Item("Anomaly", 0, 0, 0, 1, 0, p); }, "unknown ID");
        Reject<ArgumentOutOfRangeException>(delegate { Item(Ids[0], -201, 0, 0, 1, 0, p); }, "minimum temperature low");
        Reject<ArgumentOutOfRangeException>(delegate { Item(Ids[0], 201, 201, 0, 1, 0, p); }, "minimum temperature high");
        Reject<ArgumentOutOfRangeException>(delegate { Item(Ids[0], -200, -201, 0, 1, 0, p); }, "maximum temperature low");
        Reject<ArgumentOutOfRangeException>(delegate { Item(Ids[0], 0, 201, 0, 1, 0, p); }, "maximum temperature high");
        Reject<ArgumentException>(delegate { Item(Ids[0], 1, 0, 0, 1, 0, p); }, "reversed temperature");
        foreach (decimal value in new decimal[] { -0.000001m, 1.000001m })
            Reject<ArgumentOutOfRangeException>(delegate { Item(Ids[0], 0, 0, value, 1, 0, p); }, "work range");
        foreach (decimal value in new decimal[] { 0, 1000000000.000001m })
            Reject<ArgumentOutOfRangeException>(delegate { Item(Ids[0], 0, 0, 0, value, 0, p); }, "cost range");
        foreach (decimal value in new decimal[] { -0.000001m, 1000000000.000001m })
            Reject<ArgumentOutOfRangeException>(delegate { Item(Ids[0], 0, 0, 0, 1, value, p); }, "utility range");
        Reject<ArgumentNullException>(delegate { new CulturalApparelMeasurement(Ids[0], 0, 0, 0, 1, 0, null); }, "null protections");
        Reject<ArgumentException>(delegate { Item(Ids[0], 0, 0, 0, 1, 0); }, "empty protections");
        Reject<ArgumentException>(delegate { Item(Ids[0], 0, 0, 0, 1, 0, p, p); }, "duplicate protections");
        Reject<ArgumentException>(delegate { Item(Ids[0], 0, 0, 0, 1, 0, p, null); }, "null protection");
        Reject<ArgumentNullException>(delegate { new CulturalApparelClimateAndArmorModel(null, new string[0]); }, "null measurements");
        Reject<ArgumentNullException>(delegate { new CulturalApparelClimateAndArmorModel(Items(), null); }, "null DLCs");
        Reject<ArgumentException>(delegate { new CulturalApparelClimateAndArmorModel(new CulturalApparelMeasurement[0], new string[0]); }, "incomplete items");
        List<CulturalApparelMeasurement> duplicate = Items(); duplicate[1] = duplicate[0];
        Reject<ArgumentException>(delegate { new CulturalApparelClimateAndArmorModel(duplicate, new string[0]); }, "duplicate item");
        duplicate = Items(); duplicate[1] = null;
        Reject<ArgumentException>(delegate { new CulturalApparelClimateAndArmorModel(duplicate, new string[0]); }, "null item");
        Reject<ArgumentException>(delegate { new CulturalApparelClimateAndArmorModel(Items(), new string[] { "Anomaly" }); }, "Anomaly DLC");
        Reject<ArgumentException>(delegate { new CulturalApparelClimateAndArmorModel(Items(), new string[] { "royalty" }); }, "DLC case");
        Reject<ArgumentException>(delegate { new CulturalApparelClimateAndArmorModel(Items(), new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject<ArgumentNullException>(delegate { new CulturalApparelClimateAndArmorModel(Items(), new string[] { null }); }, "null DLC");
        Reject<ArgumentNullException>(delegate { Model(0).Evaluate(null); }, "null criteria");
        Reject<ArgumentException>(delegate { Criteria(1, 0, 0, 0, 0, 0, 0, 1); }, "reversed criteria temperature");
        Reject<ArgumentException>(delegate { Criteria(0, 1, 0, 0, 0, 0, 2, 1); }, "reversed efficiency");
        foreach (decimal v in new decimal[] { -201, 201 })
        {
            decimal value = v;
            Reject<ArgumentOutOfRangeException>(delegate { Criteria(value, 0, 0, 0, 0, 0, 0, 1); }, "criteria cold range");
            Reject<ArgumentOutOfRangeException>(delegate { Criteria(0, value, 0, 0, 0, 0, 0, 1); }, "criteria heat range");
        }
        foreach (decimal v in new decimal[] { -0.000001m, 1.000001m }) { decimal value = v; Reject<ArgumentOutOfRangeException>(delegate { Criteria(0, 1, value, 0, 0, 0, 0, 1); }, "criteria work range"); }
        foreach (decimal v in new decimal[] { -0.000001m, 2.000001m })
        {
            decimal value = v;
            Reject<ArgumentOutOfRangeException>(delegate { Criteria(0, 1, 0, value, 0, 0, 0, 1); }, "criteria sharp range");
            Reject<ArgumentOutOfRangeException>(delegate { Criteria(0, 1, 0, 0, value, 0, 0, 1); }, "criteria blunt range");
            Reject<ArgumentOutOfRangeException>(delegate { Criteria(0, 1, 0, 0, 0, value, 0, 1); }, "criteria heat armor range");
        }
        foreach (decimal v in new decimal[] { -0.000001m, 1000000000000000.000001m })
        {
            decimal value = v;
            Reject<ArgumentOutOfRangeException>(delegate { Criteria(0, 1, 0, 0, 0, 0, value, 1000000000000000m); }, "minimum efficiency range");
            Reject<ArgumentOutOfRangeException>(delegate { Criteria(0, 1, 0, 0, 0, 0, 0, value); }, "maximum efficiency range");
        }
    }

    private static void TestXml()
    {
        string xml = Model(15).ToXml();
        Check(Rehash(Parse(xml)) == xml, "independent digest calculation");
        XmlDocument valid = Parse(xml); Element(valid, "/culturalApparel/measurements/apparel").SetAttribute("cost", "11");
        string changed = Rehash(valid);
        Check(CulturalApparelClimateAndArmorModel.FromXml(changed).ToXml() == changed, "valid rehashed change accepted");
        Reject<ArgumentNullException>(delegate { CulturalApparelClimateAndArmorModel.FromXml(null); }, "null XML");
        Reject<ArgumentException>(delegate { CulturalApparelClimateAndArmorModel.FromXml("  "); }, "empty XML");
        Reject<FormatException>(delegate { CulturalApparelClimateAndArmorModel.FromXml(xml.Replace("cost=\"10\"", "cost=\"11\"")); }, "digest mismatch");
        Reject<XmlException>(delegate { CulturalApparelClimateAndArmorModel.FromXml("<!DOCTYPE culturalApparel [<!ENTITY x 'injected'>]>" + xml); }, "DTD injection");
        Mutate(xml, "version", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); });
        Mutate(xml, "extra root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); });
        Mutate(xml, "missing root attribute", delegate(XmlDocument d) { d.DocumentElement.RemoveAttribute("version"); });
        Mutate(xml, "extra group", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("extra")); });
        Mutate(xml, "group attribute", delegate(XmlDocument d) { Element(d, "/culturalApparel/dlcs").SetAttribute("extra", "x"); });
        Mutate(xml, "DLC Anomaly", delegate(XmlDocument d) { Element(d, "/culturalApparel/dlcs/dlc").SetAttribute("name", "Anomaly"); });
        Mutate(xml, "duplicate DLC", delegate(XmlDocument d) { XmlElement e = Element(d, "/culturalApparel/dlcs/dlc"); e.ParentNode.AppendChild(e.CloneNode(true)); });
        Mutate(xml, "DLC element", delegate(XmlDocument d) { Element(d, "/culturalApparel/dlcs").AppendChild(d.CreateElement("other")); });
        Mutate(xml, "DLC content", delegate(XmlDocument d) { Element(d, "/culturalApparel/dlcs/dlc").AppendChild(d.CreateElement("extra")); });
        Mutate(xml, "unknown item", delegate(XmlDocument d) { Element(d, "/culturalApparel/measurements/apparel").SetAttribute("id", "unknown"); });
        Mutate(xml, "extra apparel attribute", delegate(XmlDocument d) { Element(d, "/culturalApparel/measurements/apparel").SetAttribute("extra", "1"); });
        Mutate(xml, "missing apparel attribute", delegate(XmlDocument d) { Element(d, "/culturalApparel/measurements/apparel").RemoveAttribute("cost"); });
        Mutate(xml, "invalid decimal", delegate(XmlDocument d) { Element(d, "/culturalApparel/measurements/apparel").SetAttribute("utility", "NaN"); });
        Mutate(xml, "zero cost", delegate(XmlDocument d) { Element(d, "/culturalApparel/measurements/apparel").SetAttribute("cost", "0"); });
        Mutate(xml, "reversed temperature", delegate(XmlDocument d) { Element(d, "/culturalApparel/measurements/apparel").SetAttribute("minTemperature", "31"); });
        Mutate(xml, "missing item", delegate(XmlDocument d) { XmlElement e = Element(d, "/culturalApparel/measurements/apparel"); e.ParentNode.RemoveChild(e); });
        Mutate(xml, "duplicate item", delegate(XmlDocument d) { XmlElement e = Element(d, "/culturalApparel/measurements/apparel"); e.ParentNode.AppendChild(e.CloneNode(true)); });
        Mutate(xml, "extra protection attribute", delegate(XmlDocument d) { Element(d, "//protection").SetAttribute("extra", "1"); });
        Mutate(xml, "missing protection attribute", delegate(XmlDocument d) { Element(d, "//protection").RemoveAttribute("heat"); });
        Mutate(xml, "numeric body part", delegate(XmlDocument d) { Element(d, "//protection").SetAttribute("part", "0"); });
        Mutate(xml, "bad body part", delegate(XmlDocument d) { Element(d, "//protection").SetAttribute("part", "Anomaly"); });
        Mutate(xml, "armor out of range", delegate(XmlDocument d) { Element(d, "//protection").SetAttribute("sharp", "2.1"); });
        Mutate(xml, "duplicate body part", delegate(XmlDocument d) { XmlElement e = Element(d, "//protection"); e.ParentNode.AppendChild(e.CloneNode(true)); });
        Mutate(xml, "protection child", delegate(XmlDocument d) { Element(d, "//protection").AppendChild(d.CreateElement("extra")); });
        Mutate(xml, "unexpected text", delegate(XmlDocument d) { Element(d, "/culturalApparel/measurements").AppendChild(d.CreateTextNode("bad")); });
        Mutate(xml, "unexpected apparel element", delegate(XmlDocument d) { Element(d, "/culturalApparel/measurements").AppendChild(d.CreateElement("extra")); });
    }
    public static int Main()
    {
        try { TestNormal(); TestInvalid(); TestXml(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
