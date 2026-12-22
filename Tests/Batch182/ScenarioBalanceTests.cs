using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class ScenarioBalanceTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
    }
    private static ScenarioBalanceSnapshot Make(string origin, IEnumerable<ScenarioRosterEntry> roster,
        IEnumerable<ScenarioStartingItem> items, IEnumerable<string> dlcs, decimal need, decimal production, decimal loss, decimal hazard)
    {
        return new ScenarioBalanceSnapshot(origin, roster, items, dlcs, need, production, loss, hazard);
    }
    private static ScenarioRosterEntry[] Single(int count) { return new ScenarioRosterEntry[] { new ScenarioRosterEntry("Starmound", count) }; }
    private static ScenarioStartingItem[] Food(int quantity, decimal nutrition) { return new ScenarioStartingItem[] { new ScenarioStartingItem("meal", quantity, 5m, nutrition) }; }
    private static ScenarioBalanceSnapshot Standard() { return Make("Starmound", Single(4), Food(120, 1m), Dlcs, 1m, 0m, 0m, 20m); }
    private static string HashPayload(string payload)
    {
        using (SHA256 hash = SHA256.Create())
        {
            StringBuilder result = new StringBuilder();
            foreach (byte b in hash.ComputeHash(Encoding.UTF8.GetBytes(payload))) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return result.ToString();
        }
    }
    private static string Rehash(string payload) { return "<balance digest=\"" + HashPayload(payload) + "\">" + payload + "</balance>"; }
    private static void BadPayload(string payload, string oldText, string newText, string name)
    {
        Check(payload.Contains(oldText), "mutation fixture " + name);
        string mutated = payload.Replace(oldText, newText);
        Reject(delegate { ScenarioBalanceAndPacingModel.Deserialize(Rehash(mutated)); }, name);
    }
    public static int Main()
    {
        foreach (string culture in Cultures)
        {
            for (int count = 4; count <= 5; count++)
            {
                ScenarioBalanceSnapshot s = Make(culture, new ScenarioRosterEntry[] { new ScenarioRosterEntry(culture, count) }, Food(120, 1m), Dlcs, 1m, 0m, 0m, 20m);
                ScenarioBalanceResult r = ScenarioBalanceAndPacingModel.Evaluate(s);
                Check(r.Colonists == count && r.StartingValue == 600m && r.StartingNutrition == 120m, culture + " totals " + count);
                Check(r.FirstShortageDay == (count == 4 ? 0m : 25m) && r.TotalNutritionShortfall == (count == 4 ? 0m : 30m), culture + " shortage " + count);
                string xml = ScenarioBalanceAndPacingModel.Serialize(s);
                Check(ScenarioBalanceAndPacingModel.Serialize(ScenarioBalanceAndPacingModel.Deserialize(xml)) == xml, culture + " roundtrip " + count);
            }
        }
        List<ScenarioRosterEntry> mixed = new List<ScenarioRosterEntry>();
        for (int i = 0; i < Cultures.Length; i++) mixed.Add(new ScenarioRosterEntry(Cultures[i], i < 2 ? 2 : 1));
        ScenarioBalanceSnapshot m = Make("SixCultureMixed", mixed, Food(120, 1m), Dlcs, 1m, 0m, 0m, 0m);
        ScenarioBalanceResult mr = ScenarioBalanceAndPacingModel.Evaluate(m);
        Check(mr.Colonists == 8 && mr.FirstShortageDay == 16m && mr.TotalNutritionShortfall == 120m && mr.DifficultyIndex == 25m, "mixed calculation");
        Check(ScenarioBalanceAndPacingModel.Serialize(ScenarioBalanceAndPacingModel.Deserialize(ScenarioBalanceAndPacingModel.Serialize(m))) == ScenarioBalanceAndPacingModel.Serialize(m), "mixed roundtrip");
        ScenarioBalanceSnapshot trading = Make("FrontierTradingParty", new ScenarioRosterEntry[] { new ScenarioRosterEntry("Forge", 2), new ScenarioRosterEntry("Skymark", 4) }, Food(120, 1m), new string[0], 1m, 0m, 2m, 0m);
        ScenarioBalanceResult tr = ScenarioBalanceAndPacingModel.Evaluate(trading);
        Check(tr.Colonists == 6 && tr.FirstShortageDay == 16m && tr.TotalNutritionShortfall == 90m && tr.DifficultyIndex == 25m, "trading calculation");
        Check(ScenarioBalanceAndPacingModel.Serialize(ScenarioBalanceAndPacingModel.Deserialize(ScenarioBalanceAndPacingModel.Serialize(trading))) == ScenarioBalanceAndPacingModel.Serialize(trading), "trading roundtrip");
        ScenarioBalanceResult exact = ScenarioBalanceAndPacingModel.Evaluate(Standard());
        Check(exact.FoodSufficientFor30Days && exact.FirstShortageDay == 0m && exact.TotalNutritionShortfall == 0m && exact.DifficultyIndex == 10m, "exact day 30");
        ScenarioBalanceResult dry = ScenarioBalanceAndPacingModel.Evaluate(Make("Starmound", Single(4), Food(1, 0m), new string[0], 1m, 0m, 100m, 100m));
        Check(!dry.FoodSufficientFor30Days && dry.FirstShortageDay == 1m && dry.TotalNutritionShortfall == 120m && dry.DifficultyIndex == 100m, "stock floor and difficulty maximum");
        ScenarioBalanceResult produced = ScenarioBalanceAndPacingModel.Evaluate(Make("Starmound", Single(4), Food(1, 0m), new string[0], 1m, 6m, 2m, 0m));
        Check(produced.FoodSufficientFor30Days && produced.DifficultyIndex == 0m, "production before consumption");
        Check(new ScenarioRosterEntry("Forge", 1).Count == 1 && new ScenarioRosterEntry("Forge", 8).Count == 8, "roster bounds");
        Check(new ScenarioStartingItem(new string('x', 128), 100000, 100000m, 10000m).Quantity == 100000, "item upper bounds");
        Check(Make("Starmound", Single(4), Food(1, 0m), new string[0], 0.001m, 100000m, 100000m, 100m).DailyNutritionPerPerson == 0.001m, "snapshot bounds");
        Check(Make("Starmound", Single(4), Food(1, 0m), new string[0], 100m, 0m, 0m, 0m).DailyNutritionPerPerson == 100m, "need upper bound");
        List<ScenarioStartingItem> thousand = new List<ScenarioStartingItem>();
        for (int i = 0; i < 1000; i++) thousand.Add(new ScenarioStartingItem("item" + i.ToString(CultureInfo.InvariantCulture), 1, 0m, 0m));
        Check(Make("Starmound", Single(4), thousand, new string[0], 1m, 0m, 0m, 0m).Items.Count == 1000, "1000 items");
        thousand.Add(new ScenarioStartingItem("overflow", 1, 0m, 0m));
        Reject(delegate { Make("Starmound", Single(4), thousand, Dlcs, 1m, 0m, 0m, 0m); }, "1001 items");
        Reject(delegate { new ScenarioRosterEntry(null, 1); }, "null culture");
        Reject(delegate { new ScenarioRosterEntry("", 1); }, "empty culture");
        Reject(delegate { new ScenarioRosterEntry("forge", 1); }, "culture case");
        Reject(delegate { new ScenarioRosterEntry("Forge", 0); }, "roster underflow");
        Reject(delegate { new ScenarioRosterEntry("Forge", 9); }, "roster overflow");
        Reject(delegate { new ScenarioStartingItem(null, 1, 0m, 0m); }, "null item id");
        Reject(delegate { new ScenarioStartingItem("", 1, 0m, 0m); }, "empty item id");
        Reject(delegate { new ScenarioStartingItem(new string('x', 129), 1, 0m, 0m); }, "long item id");
        Reject(delegate { new ScenarioStartingItem("bad id", 1, 0m, 0m); }, "item id syntax");
        Reject(delegate { new ScenarioStartingItem("x", 0, 0m, 0m); }, "quantity underflow");
        Reject(delegate { new ScenarioStartingItem("x", 100001, 0m, 0m); }, "quantity overflow");
        Reject(delegate { new ScenarioStartingItem("x", 1, -1m, 0m); }, "negative value");
        Reject(delegate { new ScenarioStartingItem("x", 1, 100001m, 0m); }, "value overflow");
        Reject(delegate { new ScenarioStartingItem("x", 1, 0m, -1m); }, "negative nutrition");
        Reject(delegate { new ScenarioStartingItem("x", 1, 0m, 10001m); }, "nutrition overflow");
        Reject(delegate { new ScenarioStartingItem("x", 1, 0.0000001m, 0m); }, "decimal precision");
        Reject(delegate { Make(null, Single(4), Food(1, 1m), Dlcs, 1m, 0m, 0m, 0m); }, "null origin");
        Reject(delegate { Make("", Single(4), Food(1, 1m), Dlcs, 1m, 0m, 0m, 0m); }, "empty origin");
        Reject(delegate { Make("Starmound", null, Food(1, 1m), Dlcs, 1m, 0m, 0m, 0m); }, "null roster");
        Reject(delegate { Make("Starmound", Single(4), null, Dlcs, 1m, 0m, 0m, 0m); }, "null items");
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), null, 1m, 0m, 0m, 0m); }, "null dlcs");
        Reject(delegate { Make("Starmound", new ScenarioRosterEntry[0], Food(1, 1m), Dlcs, 1m, 0m, 0m, 0m); }, "empty roster");
        Reject(delegate { Make("Starmound", Single(4), new ScenarioStartingItem[0], Dlcs, 1m, 0m, 0m, 0m); }, "empty items");
        Reject(delegate { Make("Starmound", new ScenarioRosterEntry[] { null }, Food(1, 1m), Dlcs, 1m, 0m, 0m, 0m); }, "null roster entry");
        Reject(delegate { Make("Starmound", Single(4), new ScenarioStartingItem[] { null }, Dlcs, 1m, 0m, 0m, 0m); }, "null item entry");
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), new string[] { null }, 1m, 0m, 0m, 0m); }, "null dlc");
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), new string[] { "" }, 1m, 0m, 0m, 0m); }, "empty dlc");
        Reject(delegate { Make("Starmound", new ScenarioRosterEntry[] { new ScenarioRosterEntry("Starmound", 4), new ScenarioRosterEntry("Starmound", 1) }, Food(1, 1m), Dlcs, 1m, 0m, 0m, 0m); }, "duplicate roster");
        Reject(delegate { Make("Starmound", Single(4), new ScenarioStartingItem[] { new ScenarioStartingItem("a", 1, 0m, 0m), new ScenarioStartingItem("A", 1, 0m, 0m) }, Dlcs, 1m, 0m, 0m, 0m); }, "duplicate items case insensitive");
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), new string[] { "Royalty", "Royalty" }, 1m, 0m, 0m, 0m); }, "duplicate dlc");
        Reject(delegate { Make("Starmound", Single(3), Food(1, 1m), Dlcs, 1m, 0m, 0m, 0m); }, "single count");
        Reject(delegate { Make("Forge", Single(4), Food(1, 1m), Dlcs, 1m, 0m, 0m, 0m); }, "single mismatch");
        Reject(delegate { Make("SixCultureMixed", Single(8), Food(1, 1m), Dlcs, 1m, 0m, 0m, 0m); }, "mixed incomplete");
        Reject(delegate { Make("FrontierTradingParty", Single(5), Food(1, 1m), Dlcs, 1m, 0m, 0m, 0m); }, "trading count");
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), Dlcs, 0m, 0m, 0m, 0m); }, "need underflow");
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), Dlcs, 101m, 0m, 0m, 0m); }, "need overflow");
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), Dlcs, 1m, -1m, 0m, 0m); }, "production underflow");
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), Dlcs, 1m, 100001m, 0m, 0m); }, "production overflow");
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), Dlcs, 1m, 0m, -1m, 0m); }, "loss underflow");
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), Dlcs, 1m, 0m, 100001m, 0m); }, "loss overflow");
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), Dlcs, 1m, 0m, 0m, -1m); }, "hazard underflow");
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), Dlcs, 1m, 0m, 0m, 101m); }, "hazard overflow");
        string forbidden = "Anom" + "aly";
        Reject(delegate { Make("Starmound", Single(4), Food(1, 1m), new string[] { forbidden }, 1m, 0m, 0m, 0m); }, "unsupported dlc");
        Reject(delegate { new ScenarioStartingItem("x" + forbidden.ToLowerInvariant(), 1, 0m, 0m); }, "unsupported identifier");
        Reject(delegate { ScenarioBalanceAndPacingModel.Evaluate(null); }, "null evaluation");
        Reject(delegate { ScenarioBalanceAndPacingModel.Digest(null); }, "null digest");
        Reject(delegate { ScenarioBalanceAndPacingModel.Serialize(null); }, "null serialization");
        Reject(delegate { ScenarioBalanceAndPacingModel.Deserialize(null); }, "null xml");
        Reject(delegate { ScenarioBalanceAndPacingModel.Deserialize(""); }, "empty xml");
        Reject(delegate { ScenarioBalanceAndPacingModel.Deserialize(new string('x', 2000001)); }, "xml length");
        string document = ScenarioBalanceAndPacingModel.Serialize(Standard());
        int start = document.IndexOf('>') + 1;
        string payload = document.Substring(start, document.Length - start - "</balance>".Length);
        Check(Rehash(payload) == document, "independent payload digest");
        BadPayload(payload, "version=\"1\"", "version=\"2\"", "version");
        BadPayload(payload, "origin=\"Starmound\"", "origin=\"Forge\"", "origin roster mismatch");
        BadPayload(payload, "dailyNeed=\"1\"", "dailyNeed=\"0\"", "invalid need");
        BadPayload(payload, "hazard=\"20\"", "hazard=\"101\"", "invalid hazard");
        BadPayload(payload, "count=\"4\"", "count=\"3\"", "invalid count");
        BadPayload(payload, "quantity=\"120\"", "quantity=\"0\"", "invalid quantity");
        BadPayload(payload, "nutrition=\"1\"", "nutrition=\"1.0000001\"", "invalid precision");
        BadPayload(payload, "<roster>", "<roster extra=\"x\">", "extra attribute");
        BadPayload(payload, "<items>", "<items><unexpected />", "unexpected child");
        BadPayload(payload, "<dlcs>", "<dlcs><dlc id=\"Royalty\" />", "duplicate dlc xml");
        BadPayload(payload, "id=\"Royalty\"", "id=\"" + forbidden + "\"", "unsupported dlc xml");
        BadPayload(payload, "</roster>", "<entry culture=\"Starmound\" count=\"1\" /></roster>", "duplicate roster xml");
        BadPayload(payload, "<items>", "<items><item id=\"meal\" quantity=\"1\" value=\"0\" nutrition=\"0\" />", "duplicate item xml");
        BadPayload(payload, "<roster>", "<roster>text", "text content");
        Reject(delegate { ScenarioBalanceAndPacingModel.Deserialize(document.Replace("quantity=\"120\"", "quantity=\"121\"")); }, "digest mismatch");
        Reject(delegate { ScenarioBalanceAndPacingModel.Deserialize("<!DOCTYPE balance [<!ENTITY x SYSTEM 'file:///x'>]>" + document); }, "DTD injection");
        Console.WriteLine("Passed: " + passed + "; Failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
