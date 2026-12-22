using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class TenDiplomacyEventMatrixTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (Exception) { Check(true, name); }
    }

    private static string Sign(string payload)
    {
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return payload.Replace("<diplomacy version=\"1\"", "<diplomacy version=\"1\" sha256=\"" + hex + "\"");
    }

    private static void Catalog()
    {
        string[] cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        string[,] pairs = { {"starmound","tidering"}, {"forge","whitecrown"}, {"irontree","skymark"},
            {"", ""}, {"whitecrown","irontree"}, {"forge","starmound"}, {"tidering","irontree"},
            {"whitecrown","skymark"}, {"starmound","skymark"}, {"", ""} };
        int[,] gains = { {8,4}, {8,5}, {9,5}, {4,2}, {10,5}, {10,5}, {9,4}, {8,4}, {8,4}, {6,3} };
        string[,] rewards = { {"Silver","Pemmican"}, {"Steel","MedicineHerbal"}, {"ComponentIndustrial","MedicineIndustrial"},
            {"Plasteel","Silver"}, {"MedicineIndustrial","Pemmican"}, {"Steel","Silver"}, {"MealSurvivalPack","MedicineHerbal"},
            {"Chemfuel","Silver"}, {"Gold","ComponentIndustrial"}, {"Silver","ComponentIndustrial"} };
        int[,] counts = { {260,40}, {100,10}, {3,3}, {30,150}, {5,50}, {140,180}, {12,10}, {80,160}, {35,2}, {400,3} };
        Check(TenDiplomacyEventCatalog.CultureNames.Count == 6, "six cultures");
        for (int c = 0; c < 6; c++) Check(TenDiplomacyEventCatalog.CultureNames[c] == cultures[c], "culture order " + c);
        Reject(delegate { TenDiplomacyEventCatalog.CultureNames[0] = "changed"; }, "culture list immutable");
        for (int i = 0; i < 10; i++)
        {
            string id = "D" + (i + 1).ToString("00", CultureInfo.InvariantCulture);
            for (int choice = 0; choice < 3; choice++)
            {
                TenDiplomacyOutcome result = TenDiplomacyEventCatalog.GetOutcome(id, choice);
                Check(result.EventId == id && result.Choice == choice, id + " choice identity");
                TenDiplomacyEventMatrixModel applied = new TenDiplomacyEventMatrixModel().Issue(id).Resolve(1, choice);
                Check(applied.IssuedCount == 1 && applied.ResolvedCount == 1 && applied.Unread.Count == 0, id + " applied " + choice);
                for (int c = 0; c < cultures.Length; c++)
                {
                    bool target = choice != 2 && (i == 3 || i == 9 || cultures[c] == pairs[i, 0] || cultures[c] == pairs[i, 1]);
                    int expectedGain = target ? gains[i, choice] : 0;
                    Check(applied.GoodwillFor(cultures[c]) == expectedGain, id + " applied goodwill " + c + " choice " + choice);
                }
                if (choice != 2) Check(applied.RewardTotal(rewards[i, choice]) == counts[i, choice], id + " applied reward " + choice);
                if (choice == 2)
                {
                    Check(result.GoodwillGain == 0 && result.Reward == "" && result.RewardCount == 0 && result.Cultures.Count == 0, id + " decline");
                    continue;
                }
                Check(result.GoodwillGain == gains[i, choice] && result.Reward == rewards[i, choice] && result.RewardCount == counts[i, choice], id + " values " + choice);
                if (i == 3 || i == 9)
                {
                    Check(result.Cultures.Count == 6, id + " all count");
                    for (int c = 0; c < 6; c++) Check(result.Cultures[c] == cultures[c], id + " target " + c);
                }
                else Check(result.Cultures.Count == 2 && result.Cultures[0] == pairs[i, 0] && result.Cultures[1] == pairs[i, 1], id + " targets");
            }
        }
        Reject(delegate { TenDiplomacyEventCatalog.GetOutcome(null, 0); }, "null event");
        Reject(delegate { TenDiplomacyEventCatalog.GetOutcome("", 0); }, "empty event");
        Reject(delegate { TenDiplomacyEventCatalog.GetOutcome("D00", 0); }, "event lower bound");
        Reject(delegate { TenDiplomacyEventCatalog.GetOutcome("D11", 0); }, "event upper bound");
        Reject(delegate { TenDiplomacyEventCatalog.GetOutcome("d01", 0); }, "event case");
        Reject(delegate { TenDiplomacyEventCatalog.GetOutcome("D01", -1); }, "choice below range");
        Reject(delegate { TenDiplomacyEventCatalog.GetOutcome("D01", 3); }, "choice above range");
        Reject(delegate { TenDiplomacyEventCatalog.GetOutcome("D01", 0).Cultures[0] = "changed"; }, "outcome list immutable");
    }

    private static void State()
    {
        TenDiplomacyEventMatrixModel empty = new TenDiplomacyEventMatrixModel();
        Check(empty.IssuedCount == 0 && empty.ResolvedCount == 0 && empty.Unread.Count == 0 && empty.EventCursor == 0 && empty.LastAutoDay == -1, "initial state");
        foreach (string culture in TenDiplomacyEventCatalog.CultureNames) Check(empty.GoodwillFor(culture) == 0, "initial goodwill " + culture);
        Check(empty.RewardTotal("Silver") == 0, "initial reward");
        Reject(delegate { empty.Issue(null); }, "issue null");
        Reject(delegate { empty.Issue(""); }, "issue empty");
        Reject(delegate { empty.GoodwillFor(null); }, "culture null");
        Reject(delegate { empty.GoodwillFor(""); }, "culture empty");
        Reject(delegate { empty.RewardTotal(null); }, "reward null");
        Reject(delegate { empty.RewardTotal(""); }, "reward empty");
        Reject(delegate { empty.Resolve(0, 0); }, "letter lower bound");
        Reject(delegate { empty.Resolve(1, 0); }, "unknown letter");
        Reject(delegate { empty.IssueAutomatic(0); }, "day zero");
        Reject(delegate { empty.IssueAutomatic(-5); }, "negative day");
        Reject(delegate { empty.IssueAutomatic(4); }, "day not multiple");
        Reject(delegate { empty.IssueAutomatic(Int32.MaxValue); }, "maximum day not multiple");
        Check(empty.IssueAutomatic(2147483645).LastAutoDay == 2147483645, "maximum valid day");
        TenDiplomacyEventMatrixModel first = empty.Issue("D01");
        Check(empty.IssuedCount == 0 && first.IssuedCount == 1 && first.Unread[0].Id == 1 && first.Unread[0].EventId == "D01", "immutable issue");
        Reject(delegate { first.Unread.Clear(); }, "unread immutable");
        Reject(delegate { first.Resolve(1, -1); }, "resolve low choice");
        Reject(delegate { first.Resolve(1, 3); }, "resolve high choice");
        TenDiplomacyEventMatrixModel two = first.Issue("D01");
        Check(two.Unread.Count == 2 && two.Unread[1].Id == 2, "repeat event gets unique letter");
        Reject(delegate { two.IssueNext(); }, "unread capacity next");
        Reject(delegate { two.Issue("D02"); }, "unread capacity manual");
        Reject(delegate { two.IssueAutomatic(5); }, "unread capacity automatic");
        TenDiplomacyEventMatrixModel resolved = two.Resolve(2, 0);
        Check(resolved.Unread.Count == 1 && resolved.Unread[0].Id == 1 && resolved.ResolvedCount == 1, "resolve out of order");
        Check(resolved.GoodwillFor("starmound") == 8 && resolved.GoodwillFor("tidering") == 8 && resolved.GoodwillFor("forge") == 0 && resolved.RewardTotal("Silver") == 260, "resolution projection");
        Check(two.ResolvedCount == 0 && two.RewardTotal("Silver") == 0, "immutable resolve");
        Reject(delegate { resolved.Resolve(2, 0); }, "duplicate resolve");
        resolved = resolved.Resolve(1, 0);
        Check(resolved.RewardTotal("Silver") == 520 && resolved.GoodwillFor("starmound") == 16, "accumulated rewards");
        TenDiplomacyEventMatrixModel auto = empty.IssueAutomatic(5).Resolve(1, 2);
        Check(auto.LastAutoDay == 5 && auto.EventCursor == 1 && auto.RewardTotal("Silver") == 0, "automatic and decline");
        Reject(delegate { auto.IssueAutomatic(5); }, "duplicate automatic day");
        Reject(delegate { auto.IssueAutomatic(1); }, "earlier automatic day");
        auto = auto.IssueAutomatic(10);
        Check(auto.LastAutoDay == 10 && auto.Unread[0].EventId == "D02", "next automatic day");
        TenDiplomacyEventMatrixModel cycle = empty;
        for (int i = 0; i < 11; i++)
        {
            cycle = cycle.IssueNext();
            Check(cycle.Unread[0].EventId == "D" + ((i % 10) + 1).ToString("00", CultureInfo.InvariantCulture), "cursor " + i);
            cycle = cycle.Resolve(i + 1, 2);
        }
        Check(cycle.EventCursor == 1 && cycle.IssuedCount == 11 && cycle.ResolvedCount == 11, "cursor wrap");
    }

    private static void Xml()
    {
        TenDiplomacyEventMatrixModel model = new TenDiplomacyEventMatrixModel().IssueAutomatic(5).Resolve(1, 0).IssueNext().Issue("D10").Resolve(3, 1);
        string xml = model.Serialize();
        TenDiplomacyEventMatrixModel loaded = TenDiplomacyEventMatrixModel.Deserialize(xml);
        Check(loaded.Serialize() == xml, "exact XML round trip");
        Check(loaded.IssuedCount == model.IssuedCount && loaded.ResolvedCount == model.ResolvedCount && loaded.EventCursor == model.EventCursor && loaded.LastAutoDay == model.LastAutoDay, "round trip counters");
        Check(loaded.Unread.Count == 1 && loaded.Unread[0].Id == 2 && loaded.Unread[0].EventId == "D02", "round trip unread");
        foreach (string culture in TenDiplomacyEventCatalog.CultureNames) Check(loaded.GoodwillFor(culture) == model.GoodwillFor(culture), "round trip goodwill " + culture);
        string[] rewards = { "Silver", "Pemmican", "Steel", "MedicineHerbal", "ComponentIndustrial", "MedicineIndustrial", "Plasteel", "MealSurvivalPack", "Chemfuel", "Gold" };
        foreach (string reward in rewards) Check(loaded.RewardTotal(reward) == model.RewardTotal(reward), "round trip reward " + reward);
        Check(loaded.Resolve(2, 1).Serialize() == model.Resolve(2, 1).Serialize(), "round trip continuation");
        string blank = new TenDiplomacyEventMatrixModel().Serialize();
        Check(TenDiplomacyEventMatrixModel.Deserialize(blank).Serialize() == blank, "empty round trip");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize(null); }, "null XML");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize(""); }, "empty XML");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize(new string('x', 1000001)); }, "oversize XML");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize(xml.Replace("event=\"D01\"", "event=\"D02\"")); }, "tampered event");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "tampered version");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize(xml.Replace("sha256=\"", "sha256=\"0")); }, "tampered digest");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize(" " + xml); }, "noncanonical whitespace");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize("<!DOCTYPE diplomacy [<!ENTITY x 'x'>]>" + xml); }, "DTD injection");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize("<!DOCTYPE diplomacy SYSTEM 'file:///missing.dtd'>" + xml); }, "external DTD");
        string prefix = "<diplomacy version=\"1\">";
        string suffix = "</diplomacy>";
        string issue = "<command kind=\"issue\" id=\"1\" event=\"D01\" value=\"-1\" />";
        string independentlySigned = Sign(prefix + issue + suffix);
        Check(TenDiplomacyEventMatrixModel.Deserialize(independentlySigned).Serialize() == independentlySigned, "independent signature control");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize(Sign(prefix + issue + issue + suffix)); }, "signed duplicate letter id");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize(Sign(prefix + "<command kind=\"resolve\" id=\"1\" event=\"D01\" value=\"0\" />" + suffix)); }, "signed resolve without issue");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize(Sign(prefix + "<command kind=\"auto\" id=\"1\" event=\"D02\" value=\"5\" />" + suffix)); }, "signed invalid cursor");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize(Sign(prefix + "<command kind=\"auto\" id=\"1\" event=\"D01\" value=\"4\" />" + suffix)); }, "signed invalid day");
        Reject(delegate { TenDiplomacyEventMatrixModel.Deserialize(Sign(prefix + "<command kind=\"issue\" id=\"1\" event=\"D11\" value=\"-1\" />" + suffix)); }, "signed unknown event");
    }

    private static int Main()
    {
        try { Catalog(); State(); Xml(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
