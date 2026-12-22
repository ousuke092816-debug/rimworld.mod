using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class EightScenarioStartingWealthAndRosterModelTests
{
    private static int assertions, failures;
    private static void Check(bool condition, string label) { assertions++; if (!condition) { failures++; Console.WriteLine("FAIL: " + label); } }
    private static void Reject(Action action, string label) { assertions++; try { action(); failures++; Console.WriteLine("FAIL: " + label); } catch (ArgumentException) { } catch (FormatException) { } catch (System.Xml.XmlException) { } }
    private static StartingRosterPerson Person(string id) { return new StartingRosterPerson(id, new StartingRosterSkill[] { new StartingRosterSkill("Craft", 10), new StartingRosterSkill("Art", 4) }); }
    private static StartingWealthSnapshot Make(string scenario, int count, string[] dlcs)
    {
        List<StartingRosterPerson> people = new List<StartingRosterPerson>();
        for (int i = count - 1; i >= 0; i--) people.Add(Person("P" + i));
        return new StartingWealthSnapshot(scenario, people, new StartingWealthItem[] { new StartingWealthItem("Wood", 2, 5, 4, 2), new StartingWealthItem("Steel", 3, 10, 0, 0) }, dlcs, 2, 1);
    }
    private static string Redigest(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</model>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2"));
        return "<model digest=\"" + hash.ToString() + "\">" + payload + "</model>";
    }
    private static void Main()
    {
        string[] names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "SixCultureMixed", "FrontierTradingParty" };
        int[] counts = { 4, 5, 4, 5, 4, 4, 8, 6 };
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int i = 0; i < names.Length; i++)
        {
            StartingWealthSnapshot s = Make(names[i], counts[i], dlcs);
            StartingWealthEvaluation e = EightScenarioStartingWealthAndRosterModel.Evaluate(s);
            Check(s.Roster.Count == counts[i] && s.Scenario == names[i], names[i] + " roster");
            Check(e.Wealth == 40 && e.FoodDays == 4m / counts[i] && e.MedicineDays == 4m / counts[i], names[i] + " totals");
            Check(e.MeanSkills["Craft"] == 10 && e.MeanSkills["Art"] == 4 && e.SkillBias == 6, names[i] + " skills");
            string xml = EightScenarioStartingWealthAndRosterModel.Serialize(s);
            StartingWealthSnapshot round = EightScenarioStartingWealthAndRosterModel.Deserialize(xml);
            Check(EightScenarioStartingWealthAndRosterModel.Serialize(round) == xml, names[i] + " exact XML roundtrip");
            Check(round.Dlcs.Count == 4 && round.Items.Count == 2 && round.Roster[0].Skills.Count == 2, names[i] + " fields");
            int wrong = counts[i] - 1; string scenario = names[i];
            Reject(delegate { Make(scenario, wrong, dlcs); }, names[i] + " wrong count");
        }
        StartingWealthSnapshot sample = Make("Starmound", 4, dlcs);
        string original = EightScenarioStartingWealthAndRosterModel.Serialize(sample);
        Check(sample.Roster[0].Id == "P0" && sample.Items[0].Id == "Steel" && sample.Dlcs[0] == "Biotech" && sample.Roster[0].Skills[0].Id == "Art", "sorted collections");
        Check(EightScenarioStartingWealthAndRosterModel.SchemaVersion == 9, "version");
        Check(new StartingWealthItem("a", 1, 0, 0, 0).Quantity == 1, "minimum item");
        Check(new StartingWealthItem(new string('a', 128), 100000, 100000, 0.000001m, 100000).Quantity == 100000, "maximum item");
        Check(new StartingRosterSkill("a", 0).Level == 0 && new StartingRosterSkill("b", 20).Level == 20, "skill limits");
        Check(Make("Forge", 4, new string[0]).Dlcs.Count == 0, "empty DLC");
        for (int i = 0; i < dlcs.Length; i++) Check(Make("Forge", 4, new string[] { dlcs[i] }).Dlcs.Count == 1, "individual DLC " + dlcs[i]);
        Reject(delegate { new StartingWealthItem("a", 0, 0, 0, 0); }, "quantity zero");
        Reject(delegate { new StartingWealthItem("a", 100001, 0, 0, 0); }, "quantity high");
        Reject(delegate { new StartingWealthItem("a", 1, -1, 0, 0); }, "negative value");
        Reject(delegate { new StartingWealthItem("a", 1, 100001, 0, 0); }, "value high");
        Reject(delegate { new StartingWealthItem("a", 1, 0, 0.0000001m, 0); }, "precision");
        Reject(delegate { new StartingWealthItem(null, 1, 0, 0, 0); }, "null id");
        Reject(delegate { new StartingWealthItem("", 1, 0, 0, 0); }, "empty id");
        Reject(delegate { new StartingWealthItem(new string('a', 129), 1, 0, 0, 0); }, "long id");
        Reject(delegate { new StartingWealthItem("bad id", 1, 0, 0, 0); }, "invalid id");
        Reject(delegate { new StartingRosterSkill("a", -1); }, "skill negative");
        Reject(delegate { new StartingRosterSkill("a", 21); }, "skill high");
        Reject(delegate { new StartingRosterPerson("a", null); }, "null skills");
        Reject(delegate { new StartingRosterPerson("a", new StartingRosterSkill[0]); }, "empty skills");
        Reject(delegate { new StartingRosterPerson("a", new StartingRosterSkill[] { new StartingRosterSkill("A", 1), new StartingRosterSkill("a", 2) }); }, "duplicate skills");
        Reject(delegate { Make("Unknown", 4, dlcs); }, "unknown scenario");
        Reject(delegate { Make("Forge", 4, new string[] { "Anomaly" }); }, "excluded DLC");
        Reject(delegate { Make("Forge", 4, new string[] { "royalty" }); }, "DLC case");
        Reject(delegate { Make("Forge", 4, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { EightScenarioStartingWealthAndRosterModel.Evaluate(null); }, "null evaluation");
        Reject(delegate { EightScenarioStartingWealthAndRosterModel.Deserialize(null); }, "null XML");
        Reject(delegate { EightScenarioStartingWealthAndRosterModel.Deserialize(""); }, "empty XML");
        Reject(delegate { EightScenarioStartingWealthAndRosterModel.Deserialize(original.Replace("quantity=\"2\"", "quantity=\"3\"")); }, "tampered payload");
        Reject(delegate { EightScenarioStartingWealthAndRosterModel.Deserialize(original.Replace("digest=\"", "digest=\"0")); }, "tampered digest");
        Reject(delegate { EightScenarioStartingWealthAndRosterModel.Deserialize(Redigest(original.Replace("version=\"9\"", "version=\"8\""))); }, "redigested version");
        Reject(delegate { EightScenarioStartingWealthAndRosterModel.Deserialize(Redigest(original.Replace("id=\"Royalty\"", "id=\"Anomaly\""))); }, "redigested excluded DLC");
        Reject(delegate { EightScenarioStartingWealthAndRosterModel.Deserialize(Redigest(original.Replace("quantity=\"2\"", "quantity=\"0\""))); }, "redigested invalid quantity");
        Reject(delegate { EightScenarioStartingWealthAndRosterModel.Deserialize(Redigest(original.Replace("<items>", "<items extra=\"x\">"))); }, "redigested extra attribute");
        Reject(delegate { EightScenarioStartingWealthAndRosterModel.Deserialize("<!DOCTYPE model [<!ENTITY x 'test'>]>" + original); }, "DTD injection");
        Console.WriteLine("Assertions: " + assertions + "; failed: " + failures);
        if (failures != 0) Environment.Exit(1);
    }
}
