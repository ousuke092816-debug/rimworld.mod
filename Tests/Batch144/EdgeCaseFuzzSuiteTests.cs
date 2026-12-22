using System;
using System.Collections.Generic;
using Inheritance.Core;
using Inheritance.Colony;
using Inheritance.World;

internal static class EdgeCaseFuzzSuiteTests
{
    private static int passed, failed;
    private static readonly Random Random = new Random(1442026);
    private static readonly string Excluded = new string(new char[] { (char)65, (char)110, (char)111, (char)109, (char)97, (char)108, (char)121 });
    private delegate void Parse(string xml);
    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.Error.WriteLine("FAIL: " + label); }
    }
    private static void Reject(Action action, string label)
    {
        try { action(); Check(false, label + " accepted"); }
        catch (ArgumentException) { Check(true, label); }
        catch (FormatException) { Check(true, label); }
        catch (InvalidOperationException) { Check(true, label); }
        catch (System.Xml.XmlException) { Check(true, label); }
    }
    private static void MalformedXml()
    {
        Parse[] readers = {
            delegate(string s) { CitySpecialtyMarketXmlCodec.Deserialize(s); },
            delegate(string s) { LiraSeasonalChronicleXml.Deserialize(s); },
            delegate(string s) { CultureBackstoryAndNamingModel.Deserialize(s); },
            delegate(string s) { CulturalQuestEconomyXml.Decode(s); },
            delegate(string s) { CooperativeTechExchangeGraphModel.FromXml(s); },
            delegate(string s) { CitySiegeLiberationPlanXml.Deserialize(s); },
            delegate(string s) { FourDlcLiveHubXml.Deserialize(s); },
            delegate(string s) { SpecialtyLogisticsModel.Deserialize(s); },
            delegate(string s) { TenDiplomacyEventMatrixModel.Deserialize(s); },
            delegate(string s) { TerritoryBiomeClusteringModel.Deserialize(s); },
            delegate(string s) { ReductionSwarmSevenUnitXmlCodec.Deserialize(s); },
            delegate(string s) { WorkshopPackageAuditXml.Read(s); }
        };
        for (int model = 0; model < readers.Length; model++)
        {
            Parse reader = readers[model];
            for (int n = 0; n < 12; n++)
            {
                string value = Random.Next(1, Int32.MaxValue).ToString();
                string xml;
                switch (n % 4)
                {
                    case 0: xml = "<snapshot value=\"" + value + "\""; break;
                    case 1: xml = "<snapshot><unknown>" + value + "</unknown></snapshot>"; break;
                    case 2: xml = "<!DOCTYPE snapshot [<!ENTITY e SYSTEM 'file:///missing'>]><snapshot>&e;</snapshot>"; break;
                    default: xml = "<snapshot version=\"" + value + "\"/>"; break;
                }
                string label = "reader " + model + " invalid XML " + n;
                Reject(delegate { reader(xml); }, label);
            }
        }
    }
    private static void DlcMatrix()
    {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        HubAction[] actions = { HubAction.Title, HubAction.Permit, HubAction.Genepack, HubAction.Ceremony, HubAction.OrbitalScan };
        int[] bits = { 1, 1, 4, 2, 8 };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> enabled = new List<string>();
            for (int bit = 0; bit < 4; bit++) if ((mask & (1 << bit)) != 0) enabled.Add(names[bit]);
            Check(FourDlcLiveHubContractModel.MaskFromDlcs(enabled) == mask, "mask " + mask);
            HubSnapshot state = new HubSnapshot(mask, new HubRecord[0]);
            for (int a = 0; a < actions.Length; a++)
                Check(state.IsAvailable(actions[a]) == ((mask & bits[a]) != 0), "availability " + mask + "/" + a);
            string xml = FourDlcLiveHubXml.Serialize(state);
            Check(FourDlcLiveHubXml.Serialize(FourDlcLiveHubXml.Deserialize(xml)) == xml, "hub round trip " + mask);
            string changed = xml.Replace("sha256=\"", "sha256=\"0");
            Check(changed != xml, "hub mutation applied " + mask);
            Reject(delegate { FourDlcLiveHubXml.Deserialize(changed); }, "hub checksum " + mask);
            List<string> injected = new List<string>(enabled); injected.Add(Excluded);
            Reject(delegate { FourDlcLiveHubContractModel.MaskFromDlcs(injected); }, "excluded DLC " + mask);
        }
        int[] invalid = { Int32.MinValue, -1, 16, 17, Int32.MaxValue };
        foreach (int number in invalid) { int value = number; Reject(delegate { new HubSnapshot(value, new HubRecord[0]); }, "mask boundary " + value); }
        Reject(delegate { new HubRecord(Excluded, HubAction.Permit, "starmound", 0, new int[0]); }, "excluded ID");
    }
    private static void SwarmBoundaries()
    {
        SevenUnitSpec spec = ReductionSwarmSevenUnitModel.CreateDefault(SevenUnitThreat.Low).Entries[0].Spec;
        int[] valid = { 0, 1, 9999, 10000 };
        foreach (int value in valid) Check(new SevenUnitEntry(spec, value).Count == value, "entry boundary " + value);
        int[] invalid = { Int32.MinValue, -1, 10001, Int32.MaxValue };
        foreach (int number in invalid) { int value = number; Reject(delegate { new SevenUnitEntry(spec, value); }, "entry boundary " + value); }
        for (int n = 0; n < 4; n++)
        {
            ReductionSwarmSevenUnitModel state = ReductionSwarmSevenUnitModel.CreateDefault((SevenUnitThreat)n);
            string xml = ReductionSwarmSevenUnitXmlCodec.Serialize(state);
            Check(ReductionSwarmSevenUnitXmlCodec.Serialize(ReductionSwarmSevenUnitXmlCodec.Deserialize(xml)) == xml, "swarm round trip " + n);
            string mutated = xml.Replace("sha256=\"", "sha256=\"0");
            Check(mutated != xml, "swarm mutation applied " + n);
            Reject(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(mutated); }, "swarm checksum " + n);
        }
        Reject(delegate { new SevenUnitSpec(SevenUnitKind.Glider, "x", Excluded, "z", 0, 0, 0); }, "excluded swarm field");
    }
    public static int Main()
    {
        try { MalformedXml(); DlcMatrix(); SwarmBoundaries(); }
        catch (Exception ex) { failed++; Console.Error.WriteLine("Unexpected: " + ex); }
        Console.WriteLine("Batch 144b: " + passed + " passed, " + failed + " failed; seed 1442026");
        return failed == 0 ? 0 : 1;
    }
}
