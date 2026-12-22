using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

public static class FacilityLinkThroughputAndPowerModelTests
{
    private static int passed, failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (XmlException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (OverflowException) { Check(true, name); }
    }
    private static FacilityBuildingSnapshot B(string id, string name, bool on)
    { string def = "INH_Arch_" + name; return new FacilityBuildingSnapshot(id, def, FacilityLinkThroughputAndPowerModel.ExpectedWorkToBuild(def), on); }
    private static FacilityScenarioSnapshot S(string[] dlcs, FacilityBuildingSnapshot[] bs, FacilityTargetSnapshot[] ts, FacilityLinkSnapshot[] ls, int power)
    { return new FacilityScenarioSnapshot(dlcs, bs, ts, ls, power); }
    private static FacilityScenarioSnapshot Empty(int power)
    { return S(new string[0], new FacilityBuildingSnapshot[0], new FacilityTargetSnapshot[0], new FacilityLinkSnapshot[0], power); }
    private static FacilityScenarioSnapshot Sample()
    {
        return S(new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" },
            new FacilityBuildingSnapshot[] { B("z", "ForgeGenerator", true), B("a", "TideringPurifier", true), B("b", "StarmoundArchive", true) },
            new FacilityTargetSnapshot[] { new FacilityTargetSnapshot("t2", "HospitalBed", 1), new FacilityTargetSnapshot("t1", "SimpleResearchBench", 1) },
            new FacilityLinkSnapshot[] { new FacilityLinkSnapshot("b", "t1", 7m), new FacilityLinkSnapshot("a", "t2", 6m) }, 0);
    }
    private static FacilityEvaluation One(string facility, string target, decimal distance, bool operating, int limit, int power)
    {
        return FacilityLinkThroughputAndPowerModel.Evaluate(S(new string[0], new FacilityBuildingSnapshot[] { B("b", facility, operating) },
            new FacilityTargetSnapshot[] { new FacilityTargetSnapshot("t", target, limit) }, new FacilityLinkSnapshot[] { new FacilityLinkSnapshot("b", "t", distance) }, power));
    }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
        using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
        return doc;
    }
    private static string Rehash(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement; root.RemoveAttribute("sha256");
        byte[] bytes = Encoding.UTF8.GetBytes(doc.OuterXml); StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(bytes)) hash.Append(b.ToString("x2"));
        root.SetAttribute("sha256", hash.ToString()); return doc.OuterXml;
    }
    private static void Mutate(string xml, string xpath, string attribute, string value, string name)
    {
        XmlDocument doc = Parse(xml); XmlElement node = (XmlElement)doc.SelectSingleNode(xpath); node.SetAttribute(attribute, value);
        string tampered = Rehash(doc); Reject(delegate { FacilityLinkThroughputAndPowerModel.Deserialize(tampered); }, name);
    }
    private static void Run()
    {
        string[] names = { "StarmoundSteleWall", "StarmoundArchive", "StarmoundRepairBench", "StarmoundAnchorLamp", "IrontreeGreenhouse", "IrontreeFence", "IrontreeBed", "IrontreeVat", "ForgeFurnace", "ForgeShieldWall", "ForgeAnvil", "ForgeGenerator", "WhitecrownWatchtower", "WhitecrownTable", "WhitecrownRack", "WhitecrownFloor", "TideringPurifier", "TideringSeawall", "TideringBasin", "TideringRack", "SkymarkTower", "SkymarkSignal", "SkymarkFrame", "SkymarkBench" };
        int[] works = { 500,1040,1580,620,500,1040,1580,620,500,1040,1580,620,500,1040,1580,620,500,1040,1580,620,500,1040,1580,620 };
        for (int i = 0; i < names.Length; i++) Check(FacilityLinkThroughputAndPowerModel.ExpectedWorkToBuild("INH_Arch_" + names[i]) == works[i], "work " + names[i]);
        for (int i = 0; i < names.Length; i++) {
            FacilityScenarioSnapshot on = S(new string[0], new FacilityBuildingSnapshot[] { B("b", names[i], true) }, new FacilityTargetSnapshot[0], new FacilityLinkSnapshot[0], 1000);
            FacilityScenarioSnapshot off = S(new string[0], new FacilityBuildingSnapshot[] { B("b", names[i], false) }, new FacilityTargetSnapshot[0], new FacilityLinkSnapshot[0], 1000);
            FacilityEvaluation active = FacilityLinkThroughputAndPowerModel.Evaluate(on), inactive = FacilityLinkThroughputAndPowerModel.Evaluate(off);
            int consumed = i == 3 ? 25 : i == 4 ? 220 : i == 16 ? 85 : 0;
            int generated = i == 11 ? 850 : 0;
            Check(active.Valid && active.ConsumedWatts == consumed && active.GeneratedWatts == generated && active.NetWatts == 1000 + generated - consumed && active.TotalWorkToBuild == works[i], "operating power " + names[i]);
            Check(inactive.Valid && inactive.ConsumedWatts == 0 && inactive.GeneratedWatts == 0 && inactive.NetWatts == 1000 && inactive.TotalWorkToBuild == works[i], "inactive power " + names[i]);
        }
        string[] facilities = { "StarmoundArchive", "StarmoundRepairBench", "IrontreeBed", "IrontreeVat", "ForgeAnvil", "WhitecrownRack", "TideringPurifier", "TideringRack", "SkymarkTower", "SkymarkBench" };
        string[] targets = { "SimpleResearchBench", "TableMachining", "HospitalBed", "ElectricSmithy", "FueledSmithy", "HandTailoringBench", "Bed", "ElectricTailoringBench", "HiTechResearchBench", "TableMachining" };
        int[] distances = { 7,5,4,5,5,5,6,5,8,5 };
        decimal[] offsets = { .12m,.10m,.06m,.08m,.10m,.08m,.05m,.08m,.10m,.10m };
        for (int i = 0; i < facilities.Length; i++) {
            FacilityEvaluation e = One(facilities[i], targets[i], distances[i], true, 1, 85);
            Check(e.Valid && e.Targets[0].Offset == offsets[i] && e.Targets[0].LinkCount == 1 && e.Targets[0].WithinLimit, "compatible " + facilities[i]);
            e = One(facilities[i], targets[i], distances[i] + .01m, true, 1, 85);
            Check(!e.Valid && e.Targets[0].Offset == 0m && e.Issues[0].StartsWith("Distance exceeded:"), "distance " + facilities[i]);
            e = One(facilities[i], targets[i], 0m, false, 1, 0);
            Check(e.Valid && e.Targets[0].Offset == 0m, "off " + facilities[i]);
        }
        string[] allTargets = { "SimpleResearchBench", "HiTechResearchBench", "TableMachining", "ElectricSmithy", "FueledSmithy", "HandTailoringBench", "ElectricTailoringBench", "HospitalBed", "Bed" };
        for (int i = 0; i < facilities.Length; i++) for (int j = 0; j < allTargets.Length; j++) {
            bool research = i == 0 || i == 8, medical = i == 2 || i == 6;
            bool compatible = research ? j < 2 : medical ? j >= 7 : j >= 2 && j < 7;
            FacilityEvaluation e = One(facilities[i], allTargets[j], 0, true, 1, 85);
            Check(e.Valid == compatible && e.Targets[0].Offset == (compatible ? offsets[i] : 0m), "compatibility " + facilities[i] + " " + allTargets[j]);
        }
        FacilityEvaluation sample = FacilityLinkThroughputAndPowerModel.Evaluate(Sample());
        Check(sample.Valid && sample.GeneratedWatts == 850 && sample.ConsumedWatts == 85 && sample.NetWatts == 765 && sample.TotalWorkToBuild == 2160, "sample power and work");
        Check(sample.Targets[0].TargetId == "t1" && sample.Targets[1].TargetId == "t2", "sorted targets");
        Check(!One("StarmoundArchive", "Bed", 0m, true, 1, 0).Valid, "incompatible");
        Check(!One("ForgeFurnace", "Bed", 0m, true, 1, 0).Valid, "nonfacility");
        FacilityEvaluation limit = One("StarmoundArchive", "SimpleResearchBench", 0m, true, 0, 0);
        Check(!limit.Valid && !limit.Targets[0].WithinLimit && limit.Targets[0].Offset == .12m, "target limit preserves offset");
        FacilityEvaluation deficit = One("TideringPurifier", "Bed", 0m, true, 1, 84);
        Check(!deficit.Valid && deficit.NetWatts == -1 && deficit.Targets[0].Offset == .05m, "deficit");
        Check(One("TideringPurifier", "Bed", 0m, true, 1, 85).Valid, "exact power");
        FacilityScenarioSnapshot multi = S(new string[0], new FacilityBuildingSnapshot[] { B("b", "StarmoundArchive", true) }, new FacilityTargetSnapshot[] { new FacilityTargetSnapshot("t1", "SimpleResearchBench", 1), new FacilityTargetSnapshot("t2", "HiTechResearchBench", 1) }, new FacilityLinkSnapshot[] { new FacilityLinkSnapshot("b", "t1", 0), new FacilityLinkSnapshot("b", "t2", 0) }, 0);
        Check(!FacilityLinkThroughputAndPowerModel.Evaluate(multi).Valid, "facility simultaneous limit");
        FacilityScenarioSnapshot mismatch = S(new string[0], new FacilityBuildingSnapshot[] { new FacilityBuildingSnapshot("b", "INH_Arch_ForgeGenerator", 1, true) }, new FacilityTargetSnapshot[0], new FacilityLinkSnapshot[0], 0);
        Check(!FacilityLinkThroughputAndPowerModel.Evaluate(mismatch).Valid && FacilityLinkThroughputAndPowerModel.Evaluate(mismatch).TotalWorkToBuild == 1, "work mismatch");
        Check(FacilityLinkThroughputAndPowerModel.Evaluate(Empty(100000000)).NetWatts == 100000000, "max supply");
        Check(new FacilityBuildingSnapshot(new string('a', 128), "INH_Arch_ForgeGenerator", 10000000, false).WorkToBuild == 10000000, "max id and work");
        Check(new FacilityTargetSnapshot("t", "Bed", 10000).LinkLimit == 10000 && new FacilityLinkSnapshot("a", "b", 100000m).Distance == 100000m, "max limit and distance");
        Reject(delegate { new FacilityBuildingSnapshot(null, "INH_Arch_ForgeGenerator", 1, true); }, "null id");
        Reject(delegate { new FacilityBuildingSnapshot("", "INH_Arch_ForgeGenerator", 1, true); }, "empty id");
        Reject(delegate { new FacilityBuildingSnapshot(new string('a', 129), "INH_Arch_ForgeGenerator", 1, true); }, "long id");
        Reject(delegate { new FacilityBuildingSnapshot("a|b", "INH_Arch_ForgeGenerator", 1, true); }, "invalid id");
        Reject(delegate { new FacilityBuildingSnapshot("b", "Anomaly", 1, true); }, "unknown building");
        Reject(delegate { new FacilityBuildingSnapshot("b", "INH_Arch_ForgeGenerator", 0, true); }, "zero work");
        Reject(delegate { new FacilityBuildingSnapshot("b", "INH_Arch_ForgeGenerator", 10000001, true); }, "excess work");
        Reject(delegate { new FacilityTargetSnapshot("t", "Anomaly", 1); }, "unknown target");
        Reject(delegate { new FacilityTargetSnapshot("t", "Bed", -1); }, "negative limit");
        Reject(delegate { new FacilityTargetSnapshot("t", "Bed", 10001); }, "excess limit");
        Reject(delegate { new FacilityLinkSnapshot("b", "t", -1); }, "negative distance");
        Reject(delegate { new FacilityLinkSnapshot("b", "t", 100001); }, "excess distance");
        Reject(delegate { Empty(-1); }, "negative power");
        Reject(delegate { Empty(100000001); }, "excess power");
        Reject(delegate { S(new string[] { "Anomaly" }, new FacilityBuildingSnapshot[0], new FacilityTargetSnapshot[0], new FacilityLinkSnapshot[0], 0); }, "Anomaly DLC");
        Reject(delegate { S(new string[] { "Royalty", "Royalty" }, new FacilityBuildingSnapshot[0], new FacilityTargetSnapshot[0], new FacilityLinkSnapshot[0], 0); }, "duplicate DLC");
        Reject(delegate { S(null, new FacilityBuildingSnapshot[0], new FacilityTargetSnapshot[0], new FacilityLinkSnapshot[0], 0); }, "null DLCs");
        Reject(delegate { S(new string[0], null, new FacilityTargetSnapshot[0], new FacilityLinkSnapshot[0], 0); }, "null buildings");
        Reject(delegate { S(new string[0], new FacilityBuildingSnapshot[0], null, new FacilityLinkSnapshot[0], 0); }, "null targets");
        Reject(delegate { S(new string[0], new FacilityBuildingSnapshot[0], new FacilityTargetSnapshot[0], null, 0); }, "null links");
        Reject(delegate { S(new string[0], new FacilityBuildingSnapshot[] { B("b", "ForgeGenerator", true), B("b", "ForgeGenerator", true) }, new FacilityTargetSnapshot[0], new FacilityLinkSnapshot[0], 0); }, "duplicate buildings");
        Reject(delegate { S(new string[0], new FacilityBuildingSnapshot[] { null }, new FacilityTargetSnapshot[0], new FacilityLinkSnapshot[0], 0); }, "null building");
        Reject(delegate { S(new string[0], new FacilityBuildingSnapshot[0], new FacilityTargetSnapshot[] { null }, new FacilityLinkSnapshot[0], 0); }, "null target");
        Reject(delegate { S(new string[0], new FacilityBuildingSnapshot[0], new FacilityTargetSnapshot[0], new FacilityLinkSnapshot[] { null }, 0); }, "null link");
        Reject(delegate { S(new string[0], new FacilityBuildingSnapshot[0], new FacilityTargetSnapshot[] { new FacilityTargetSnapshot("t", "Bed", 1), new FacilityTargetSnapshot("t", "Bed", 1) }, new FacilityLinkSnapshot[0], 0); }, "duplicate target");
        Reject(delegate { S(new string[0], new FacilityBuildingSnapshot[] { B("b", "IrontreeBed", true) }, new FacilityTargetSnapshot[] { new FacilityTargetSnapshot("t", "Bed", 1) }, new FacilityLinkSnapshot[] { new FacilityLinkSnapshot("b", "t", 0), new FacilityLinkSnapshot("b", "t", 1) }, 0); }, "duplicate link");
        Reject(delegate { S(new string[0], new FacilityBuildingSnapshot[] { B("b", "ForgeGenerator", true) }, new FacilityTargetSnapshot[] { new FacilityTargetSnapshot("b", "Bed", 1) }, new FacilityLinkSnapshot[0], 0); }, "cross-kind duplicate");
        Reject(delegate { S(new string[0], new FacilityBuildingSnapshot[0], new FacilityTargetSnapshot[0], new FacilityLinkSnapshot[] { new FacilityLinkSnapshot("b", "t", 0) }, 0); }, "dangling link");
        Reject(delegate { FacilityLinkThroughputAndPowerModel.Evaluate(null); }, "null evaluation");
        Reject(delegate { FacilityLinkThroughputAndPowerModel.Serialize(null); }, "null serialize");
        Reject(delegate { FacilityLinkThroughputAndPowerModel.Digest(null); }, "null digest");
        Reject(delegate { FacilityLinkThroughputAndPowerModel.Deserialize(null); }, "null XML");
        string xml = FacilityLinkThroughputAndPowerModel.Serialize(Sample());
        Check(Rehash(Parse(xml)) == xml, "independent canonical digest");
        FacilityScenarioSnapshot round = FacilityLinkThroughputAndPowerModel.Deserialize(xml);
        Check(FacilityLinkThroughputAndPowerModel.Serialize(round) == xml, "exact XML round trip");
        Check(round.ActiveDlcs.Count == 4 && round.Buildings.Count == 3 && round.Targets.Count == 2 && round.Links.Count == 2 && round.ExternalSupplyWatts == 0, "round trip fields");
        Check(FacilityLinkThroughputAndPowerModel.Digest(round) == FacilityLinkThroughputAndPowerModel.Digest(Sample()), "round trip digest");
        Reject(delegate { FacilityLinkThroughputAndPowerModel.Deserialize(xml.Replace("distance=\"7\"", "distance=\"6\"")); }, "digest mismatch");
        Mutate(xml, "/facilityScenario", "version", "2", "version rehashed");
        Mutate(xml, "/facilityScenario", "extra", "x", "extra root attribute rehashed");
        Mutate(xml, "/facilityScenario", "externalSupplyWatts", "-1", "power rehashed");
        Mutate(xml, "/facilityScenario/dlcs/dlc", "name", "Anomaly", "Anomaly rehashed");
        Mutate(xml, "/facilityScenario/buildings/building", "work", "0", "work rehashed");
        Mutate(xml, "/facilityScenario/buildings/building", "operating", "maybe", "boolean rehashed");
        Mutate(xml, "/facilityScenario/targets/target", "limit", "-1", "limit rehashed");
        Mutate(xml, "/facilityScenario/links/link", "distance", "-1", "distance rehashed");
        Mutate(xml, "/facilityScenario/links/link", "target", "missing", "dangling rehashed");
        XmlDocument altered = Parse(xml); altered.SelectSingleNode("/facilityScenario/buildings/building").AppendChild(altered.CreateElement("unexpected"));
        string nested = Rehash(altered); Reject(delegate { FacilityLinkThroughputAndPowerModel.Deserialize(nested); }, "nested element rehashed");
        altered = Parse(xml); altered.DocumentElement.AppendChild(altered.CreateElement("extra"));
        string extra = Rehash(altered); Reject(delegate { FacilityLinkThroughputAndPowerModel.Deserialize(extra); }, "extra section rehashed");
        altered = Parse(xml); XmlNode first = altered.DocumentElement.FirstChild; altered.DocumentElement.RemoveChild(first); altered.DocumentElement.AppendChild(first);
        string reordered = Rehash(altered); Reject(delegate { FacilityLinkThroughputAndPowerModel.Deserialize(reordered); }, "reordered sections rehashed");
        Reject(delegate { FacilityLinkThroughputAndPowerModel.Deserialize("<!DOCTYPE facilityScenario [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml); }, "DTD injection");
        Reject(delegate { FacilityLinkThroughputAndPowerModel.Deserialize(""); }, "empty XML");
    }
    public static int Main()
    {
        try { Run(); } catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("FacilityLinkThroughputAndPowerModelTests: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
