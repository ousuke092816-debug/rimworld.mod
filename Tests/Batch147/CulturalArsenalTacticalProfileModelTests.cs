using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

internal static class Batch147Tests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Melee = { "Hammer", "Spear", "Maul", "Spear", "Harpoon", "Sword" };
    private static readonly string[] Ranged = { "EchoGun", "Blowgun", "Shotgun", "Bow", "WaterJet", "Rifle" };
    private static readonly string[] Roles = { "Echo", "Blowgun", "Shotgun", "Longbow", "WaterJet", "Sniper" };
    private static readonly double[] Ranges = { 30, 22, 16, 31, 23, 40 };
    private static readonly string[,] Apparel = { { "Armor", "Mantle" }, { "Coat", "Hood" }, { "Armor", "Mask" }, { "Coat", "Helm" }, { "Coat", "Boots" }, { "Coat", "Goggles" } };
    private static readonly string[,] Buildings = { { "SteleWall", "Archive", "RepairBench", "AnchorLamp" }, { "Greenhouse", "Fence", "Bed", "Vat" }, { "Furnace", "ShieldWall", "Anvil", "Generator" }, { "Watchtower", "Table", "Rack", "Floor" }, { "Purifier", "Seawall", "Basin", "Rack" }, { "Tower", "Signal", "Frame", "Bench" } };
    private static readonly string[] AllDlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool condition, string message)
    {
        if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + message); }
    }
    private static void Reject(Action action, string message)
    {
        try { action(); Check(false, message); }
        catch (ArgumentException) { Check(true, message); }
        catch (FormatException) { Check(true, message); }
        catch (XmlException) { Check(true, message); }
    }
    private static ArsenalMeasurement Measurement(ArsenalItemSpec item)
    {
        if (item.Kind == ArsenalItemKind.Melee) return new ArsenalMeasurement(item.Id, 10, 12, 2, 0.5, 3, 0, 0);
        if (item.Kind == ArsenalItemKind.Ranged) return new ArsenalMeasurement(item.Id, 10, 12, 2, 0.5, 3, item.ExpectedRange, 0);
        return new ArsenalMeasurement(item.Id, 10, 0, 0, 0, 0, 0, 5);
    }
    private static List<ArsenalMeasurement> Measurements()
    {
        List<ArsenalMeasurement> result = new List<ArsenalMeasurement>();
        foreach (ArsenalItemSpec item in CulturalArsenalTacticalProfileModel.Catalogue) result.Add(Measurement(item));
        return result;
    }
    private static List<ArsenalBounds> CompleteBounds()
    {
        List<ArsenalBounds> result = new List<ArsenalBounds>();
        for (int i = 0; i < 4; i++)
        {
            ArsenalItemKind kind = (ArsenalItemKind)i;
            result.Add(new ArsenalBounds(kind, "Cost", 10, 10));
            result.Add(new ArsenalBounds(kind, "Efficiency", 0, 1));
            if (i < 2) result.Add(new ArsenalBounds(kind, "Dps", 4, 4));
            else result.Add(new ArsenalBounds(kind, "Utility", 5, 5));
            if (i == 1) result.Add(new ArsenalBounds(kind, "Range", 16, 40));
        }
        return result;
    }
    private static CulturalArsenalTacticalProfileModel Model()
    { return new CulturalArsenalTacticalProfileModel(Measurements(), CompleteBounds(), AllDlcs); }

    private static XmlDocument Load(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
        using (StringReader input = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
        return doc;
    }
    private static string Rehash(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        root.RemoveAttribute("sha256");
        string payload = doc.OuterXml;
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(new UTF8Encoding(false, true).GetBytes(payload));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
        root.SetAttribute("sha256", hex.ToString());
        return doc.OuterXml;
    }
    private static void MutateReject(string xml, Action<XmlDocument> mutation, string message)
    {
        XmlDocument doc = Load(xml); mutation(doc); string mutated = Rehash(doc);
        Reject(delegate { CulturalArsenalTacticalProfileModel.FromXml(mutated); }, message);
    }
    private static void CatalogueTests()
    {
        Check(CulturalArsenalTacticalProfileModel.Catalogue.Count == 48, "48 catalogue items");
        for (int i = 0; i < 6; i++)
        {
            string culture = Cultures[i];
            ArsenalItemSpec melee = CulturalArsenalTacticalProfileModel.Find("INH_Wep_" + culture + Melee[i]);
            ArsenalItemSpec ranged = CulturalArsenalTacticalProfileModel.Find("INH_Wep_" + culture + Ranged[i]);
            Check(melee != null && melee.Culture == culture && melee.Kind == ArsenalItemKind.Melee && melee.Role == "Melee" && melee.ExpectedRange == 0, culture + " melee");
            Check(ranged != null && ranged.Culture == culture && ranged.Kind == ArsenalItemKind.Ranged && ranged.Role == Roles[i] && ranged.ExpectedRange == Ranges[i], culture + " ranged");
            for (int j = 0; j < 2; j++)
            {
                ArsenalItemSpec a = CulturalArsenalTacticalProfileModel.Find("INH_App_" + culture + Apparel[i, j]);
                Check(a != null && a.Kind == ArsenalItemKind.Apparel && a.Culture == culture && a.Role == Apparel[i, j] && a.ExpectedRange == 0, culture + " apparel " + j);
            }
            for (int j = 0; j < 4; j++)
            {
                ArsenalItemSpec b = CulturalArsenalTacticalProfileModel.Find("INH_Arch_" + culture + Buildings[i, j]);
                Check(b != null && b.Kind == ArsenalItemKind.Building && b.Culture == culture && b.Role == Buildings[i, j] && b.ExpectedRange == 0, culture + " building " + j);
            }
        }
        Check(CulturalArsenalTacticalProfileModel.Find("unknown") == null, "unknown lookup");
        Reject(delegate { CulturalArsenalTacticalProfileModel.Find(null); }, "null lookup");
        Reject(delegate { CulturalArsenalTacticalProfileModel.Find(" "); }, "blank lookup");
    }
    private static void MeasurementTests()
    {
        foreach (ArsenalItemSpec spec in CulturalArsenalTacticalProfileModel.Catalogue)
        {
            ArsenalMeasurement m = Measurement(spec);
            bool weapon = spec.Kind == ArsenalItemKind.Melee || spec.Kind == ArsenalItemKind.Ranged;
            Check(m.Dps == (weapon ? 4 : 0) && m.CostEfficiency == (weapon ? 0.4 : 0.5), spec.Id + " calculation");
        }
        string melee = "INH_Wep_StarmoundHammer"; string ranged = "INH_Wep_StarmoundEchoGun"; string apparel = "INH_App_StarmoundArmor";
        Check(new ArsenalMeasurement(melee, 0.000001, 1, 1, 0, 0.000001, 0, 0).Dps == 0, "lower valid bounds");
        Check(new ArsenalMeasurement(ranged, 1000000000, 1000000, 10000, 1, 1000000, 10000, 0).Dps == 10000, "upper valid bounds");
        Check(new ArsenalMeasurement(apparel, 1, 0, 0, 0, 0, 0, 1000000).CostEfficiency == 1000000, "utility upper bound");
        Reject(delegate { new ArsenalMeasurement(null, 1, 1, 1, 1, 1, 0, 0); }, "null id");
        Reject(delegate { new ArsenalMeasurement("", 1, 1, 1, 1, 1, 0, 0); }, "empty id");
        Reject(delegate { new ArsenalMeasurement("unknown", 1, 1, 1, 1, 1, 0, 0); }, "unknown id");
        Reject(delegate { new ArsenalMeasurement("Ano" + "maly", 1, 1, 1, 1, 1, 0, 0); }, "excluded id");
        Reject(delegate { new ArsenalMeasurement(melee, 0, 1, 1, 1, 1, 0, 0); }, "zero cost");
        Reject(delegate { new ArsenalMeasurement(melee, 1000000001, 1, 1, 1, 1, 0, 0); }, "excess cost");
        Reject(delegate { new ArsenalMeasurement(melee, Double.NaN, 1, 1, 1, 1, 0, 0); }, "NaN cost");
        Reject(delegate { new ArsenalMeasurement(melee, 1, Double.PositiveInfinity, 1, 1, 1, 0, 0); }, "infinite damage");
        Reject(delegate { new ArsenalMeasurement(melee, 1, 0, 1, 1, 1, 0, 0); }, "zero weapon damage");
        Reject(delegate { new ArsenalMeasurement(melee, 1, 1000001, 1, 1, 1, 0, 0); }, "damage upper overflow");
        Reject(delegate { new ArsenalMeasurement(melee, 1, 1, 0, 1, 1, 0, 0); }, "zero hits");
        Reject(delegate { new ArsenalMeasurement(melee, 1, 1, 10001, 1, 1, 0, 0); }, "hits upper overflow");
        Reject(delegate { new ArsenalMeasurement(melee, 1, 1, 1, -0.1, 1, 0, 0); }, "negative probability");
        Reject(delegate { new ArsenalMeasurement(melee, 1, 1, 1, 1.01, 1, 0, 0); }, "probability overflow");
        Reject(delegate { new ArsenalMeasurement(melee, 1, 1, 1, 1, 0, 0, 0); }, "zero weapon cycle");
        Reject(delegate { new ArsenalMeasurement(melee, 1, 1, 1, 1, 1000001, 0, 0); }, "cycle overflow");
        Reject(delegate { new ArsenalMeasurement(melee, 1, 1, 1, 1, 1, 1, 0); }, "melee range");
        Reject(delegate { new ArsenalMeasurement(ranged, 1, 1, 1, 1, 1, 0, 0); }, "zero ranged range");
        Reject(delegate { new ArsenalMeasurement(ranged, 1, 1, 1, 1, 1, 10001, 0); }, "range overflow");
        Reject(delegate { new ArsenalMeasurement(melee, 1, 1, 1, 1, 1, 0, 1); }, "weapon utility");
        Reject(delegate { new ArsenalMeasurement(apparel, 1, 1, 0, 0, 0, 0, 1); }, "nonweapon damage");
        Reject(delegate { new ArsenalMeasurement(apparel, 1, 0, 1, 0, 0, 0, 1); }, "nonweapon hits");
        Reject(delegate { new ArsenalMeasurement(apparel, 1, 0, 0, 1, 0, 0, 1); }, "nonweapon probability");
        Reject(delegate { new ArsenalMeasurement(apparel, 1, 0, 0, 0, 1, 0, 1); }, "nonweapon cycle");
        Reject(delegate { new ArsenalMeasurement(apparel, 1, 0, 0, 0, 0, 1, 1); }, "nonweapon range");
        Reject(delegate { new ArsenalMeasurement(apparel, 1, 0, 0, 0, 0, 0, -1); }, "negative utility");
        Reject(delegate { new ArsenalMeasurement(apparel, 1, 0, 0, 0, 0, 0, 1000001); }, "utility overflow");
    }
    private static void ModelTests()
    {
        List<ArsenalMeasurement> m = Measurements(); List<ArsenalBounds> b = CompleteBounds();
        CulturalArsenalTacticalProfileModel model = new CulturalArsenalTacticalProfileModel(m, b, AllDlcs);
        Check(model.HasCompleteBounds && model.FindOutliers().Count == 0, "complete inclusive bounds");
        Check(model.Dlcs.Count == 4 && model.Measurements.Count == 48 && model.Bounds.Count == 13, "snapshot counts");
        m.Clear(); b.Clear(); Check(model.Measurements.Count == 48 && model.Bounds.Count == 13, "input lists copied");
        Check(!new CulturalArsenalTacticalProfileModel(Measurements(), new ArsenalBounds[0], new string[0]).HasCompleteBounds, "incomplete bounds");
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> d = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) d.Add(AllDlcs[i]);
            CulturalArsenalTacticalProfileModel subset = new CulturalArsenalTacticalProfileModel(Measurements(), CompleteBounds(), d);
            Check(subset.Dlcs.Count == d.Count && CulturalArsenalTacticalProfileModel.FromXml(subset.ToXml()).ToXml() == subset.ToXml(), "DLC subset " + mask);
        }
        List<ArsenalMeasurement> changed = Measurements();
        int index = changed.FindIndex(delegate(ArsenalMeasurement x) { return x.Id == "INH_Wep_StarmoundEchoGun"; });
        changed[index] = new ArsenalMeasurement(changed[index].Id, 11, 12, 2, 0.5, 3, 29, 0);
        CulturalArsenalTacticalProfileModel outlierModel = new CulturalArsenalTacticalProfileModel(changed, CompleteBounds(), AllDlcs);
        bool range = false; bool cost = false;
        foreach (ArsenalOutlier o in outlierModel.FindOutliers())
        {
            if (o.Id == changed[index].Id && o.Metric == "ExpectedRange" && o.Value == 29 && o.Minimum == 30 && o.Maximum == 30) range = true;
            if (o.Id == changed[index].Id && o.Metric == "Cost" && o.Value == 11 && o.Minimum == 10 && o.Maximum == 10) cost = true;
        }
        Check(range && cost, "range and cost outliers");
        string[][] metrics = { new string[] { "Cost", "Dps", "Efficiency" }, new string[] { "Cost", "Dps", "Efficiency", "Range" }, new string[] { "Cost", "Efficiency", "Utility" }, new string[] { "Cost", "Efficiency", "Utility" } };
        for (int kindIndex = 0; kindIndex < 4; kindIndex++)
        {
            ArsenalItemKind kind = (ArsenalItemKind)kindIndex;
            foreach (string metric in metrics[kindIndex])
            {
                int expected = kindIndex < 2 ? 6 : kindIndex == 2 ? 12 : 24;
                CulturalArsenalTacticalProfileModel low = new CulturalArsenalTacticalProfileModel(Measurements(), new ArsenalBounds[] { new ArsenalBounds(kind, metric, 100, 200) }, AllDlcs);
                CulturalArsenalTacticalProfileModel high = new CulturalArsenalTacticalProfileModel(Measurements(), new ArsenalBounds[] { new ArsenalBounds(kind, metric, 0, 0) }, AllDlcs);
                bool allLow = low.FindOutliers().Count == expected;
                bool allHigh = high.FindOutliers().Count == expected;
                foreach (ArsenalOutlier o in low.FindOutliers()) if (o.Metric != metric || o.Value >= o.Minimum || o.Minimum != 100 || o.Maximum != 200) allLow = false;
                foreach (ArsenalOutlier o in high.FindOutliers()) if (o.Metric != metric || o.Value <= o.Maximum || o.Minimum != 0 || o.Maximum != 0) allHigh = false;
                Check(allLow, kind + " " + metric + " below bounds");
                Check(allHigh, kind + " " + metric + " above bounds");
            }
        }
        Reject(delegate { new ArsenalBounds((ArsenalItemKind)9, "Cost", 0, 1); }, "invalid kind");
        Reject(delegate { new ArsenalBounds(ArsenalItemKind.Melee, null, 0, 1); }, "null metric");
        Reject(delegate { new ArsenalBounds(ArsenalItemKind.Melee, "", 0, 1); }, "empty metric");
        Reject(delegate { new ArsenalBounds(ArsenalItemKind.Melee, "Range", 0, 1); }, "inapplicable metric");
        Reject(delegate { new ArsenalBounds(ArsenalItemKind.Apparel, "Dps", 0, 1); }, "nonweapon dps bounds");
        Reject(delegate { new ArsenalBounds(ArsenalItemKind.Melee, "Cost", -1, 1); }, "negative minimum");
        Reject(delegate { new ArsenalBounds(ArsenalItemKind.Melee, "Cost", 2, 1); }, "reversed bounds");
        Reject(delegate { new ArsenalBounds(ArsenalItemKind.Melee, "Cost", 0, Double.NaN); }, "NaN bounds");
        Reject(delegate { new CulturalArsenalTacticalProfileModel(null, CompleteBounds(), AllDlcs); }, "null measurements");
        Reject(delegate { new CulturalArsenalTacticalProfileModel(Measurements(), null, AllDlcs); }, "null bounds");
        Reject(delegate { new CulturalArsenalTacticalProfileModel(Measurements(), CompleteBounds(), null); }, "null dlcs");
        Reject(delegate { new CulturalArsenalTacticalProfileModel(new ArsenalMeasurement[0], CompleteBounds(), AllDlcs); }, "missing measurements");
        List<ArsenalMeasurement> dup = Measurements(); dup.Add(dup[0]);
        Reject(delegate { new CulturalArsenalTacticalProfileModel(dup, CompleteBounds(), AllDlcs); }, "duplicate measurements");
        List<ArsenalMeasurement> nil = Measurements(); nil[0] = null;
        Reject(delegate { new CulturalArsenalTacticalProfileModel(nil, CompleteBounds(), AllDlcs); }, "null measurement");
        List<ArsenalBounds> bd = CompleteBounds(); bd.Add(bd[0]);
        Reject(delegate { new CulturalArsenalTacticalProfileModel(Measurements(), bd, AllDlcs); }, "duplicate bounds");
        Reject(delegate { new CulturalArsenalTacticalProfileModel(Measurements(), new ArsenalBounds[] { null }, AllDlcs); }, "null bound");
        Reject(delegate { new CulturalArsenalTacticalProfileModel(Measurements(), CompleteBounds(), new string[] { null }); }, "null DLC");
        Reject(delegate { new CulturalArsenalTacticalProfileModel(Measurements(), CompleteBounds(), new string[] { "" }); }, "empty DLC");
        Reject(delegate { new CulturalArsenalTacticalProfileModel(Measurements(), CompleteBounds(), new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { new CulturalArsenalTacticalProfileModel(Measurements(), CompleteBounds(), new string[] { "royalty" }); }, "wrong DLC case");
        Reject(delegate { new CulturalArsenalTacticalProfileModel(Measurements(), CompleteBounds(), new string[] { "Ano" + "maly" }); }, "excluded DLC");
    }
    private static void XmlTests()
    {
        CulturalArsenalTacticalProfileModel model = Model(); string xml = model.ToXml();
        CulturalArsenalTacticalProfileModel copy = CulturalArsenalTacticalProfileModel.FromXml(xml);
        Check(copy.ToXml() == xml && copy.Digest == model.Digest, "exact XML and digest round trip");
        Check(Rehash(Load(xml)) == xml, "independent digest calculation");
        Reject(delegate { CulturalArsenalTacticalProfileModel.FromXml(null); }, "null XML");
        Reject(delegate { CulturalArsenalTacticalProfileModel.FromXml(""); }, "empty XML");
        Reject(delegate { CulturalArsenalTacticalProfileModel.FromXml(new string('x', 1000001)); }, "oversized XML");
        Reject(delegate { CulturalArsenalTacticalProfileModel.FromXml("<!DOCTYPE arsenal [<!ENTITY x 'x'>]>" + xml); }, "DTD injection");
        Reject(delegate { CulturalArsenalTacticalProfileModel.FromXml(xml.Replace("cost=\"10\"", "cost=\"11\"")); }, "stale digest");
        MutateReject(xml, delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); }, "rehashed version");
        MutateReject(xml, delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "1"); }, "rehashed extra root attribute");
        MutateReject(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/arsenal/item")).SetAttribute("extra", "1"); }, "rehashed extra item attribute");
        MutateReject(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/arsenal/item")).SetAttribute("cost", "0"); }, "rehashed invalid cost");
        MutateReject(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/arsenal/item")).RemoveAttribute("cost"); }, "rehashed missing cost");
        MutateReject(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/arsenal/item")).SetAttribute("cost", "10.0"); }, "rehashed noncanonical numeric spelling");
        MutateReject(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/arsenal/dlc")).SetAttribute("name", "Ano" + "maly"); }, "rehashed excluded DLC");
        MutateReject(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/arsenal/bound")).SetAttribute("kind", "99"); }, "rehashed invalid kind");
        MutateReject(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/arsenal/bound")).SetAttribute("min", "999"); }, "rehashed invalid interval");
        MutateReject(xml, delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("unknown")); }, "rehashed extra element");
        MutateReject(xml, delegate(XmlDocument d) { XmlNode item = d.SelectSingleNode("/arsenal/item"); d.DocumentElement.AppendChild(item.CloneNode(true)); }, "rehashed duplicate item");
        MutateReject(xml, delegate(XmlDocument d) { XmlNode item = d.SelectSingleNode("/arsenal/item"); item.ParentNode.RemoveChild(item); }, "rehashed missing item");
        MutateReject(xml, delegate(XmlDocument d) { XmlNode item = d.SelectSingleNode("/arsenal/item"); item.AppendChild(d.CreateElement("extra")); }, "rehashed nested element");
        MutateReject(xml, delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateComment("extra")); }, "rehashed comment");
        MutateReject(xml, delegate(XmlDocument d) { XmlNode item = d.SelectSingleNode("/arsenal/item"); d.DocumentElement.AppendChild(item); }, "rehashed reordered item");
        XmlDocument validChange = Load(xml); ((XmlElement)validChange.SelectSingleNode("/arsenal/item")).SetAttribute("cost", "11");
        string validXml = Rehash(validChange);
        Check(CulturalArsenalTacticalProfileModel.FromXml(validXml).ToXml() == validXml, "valid changed payload with recomputed digest is accepted");
    }
    public static int Main()
    {
        try { CatalogueTests(); MeasurementTests(); ModelTests(); XmlTests(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 147b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
