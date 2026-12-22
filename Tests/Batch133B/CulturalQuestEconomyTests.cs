using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.World;

internal static class CulturalQuestEconomyTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject<T>(Action action, string label) where T : Exception
    {
        try { action(); Check(false, label + " accepted"); }
        catch (T) { Check(true, label); }
        catch (Exception e) { Check(false, label + " threw " + e.GetType().Name); }
    }
    private static CulturalQuestEconomyModel New(long steel, long wood, long silver)
    {
        return new CulturalQuestEconomyModel(new CulturalEconomyItem[] {
            new CulturalEconomyItem("Steel", steel), new CulturalEconomyItem("WoodLog", wood), new CulturalEconomyItem("Silver", silver)
        });
    }
    private static void Same(CulturalEconomySnapshot a, CulturalEconomySnapshot b, string label)
    {
        Check(a.Day == b.Day, label + " day");
        Check(a.Inventory.Count == b.Inventory.Count, label + " inventory size");
        for (int i = 0; i < Math.Min(a.Inventory.Count, b.Inventory.Count); i++)
            Check(a.Inventory[i].Item == b.Inventory[i].Item && a.Inventory[i].Count == b.Inventory[i].Count, label + " inventory " + i);
        Check(a.Active.Count == b.Active.Count, label + " active size");
        for (int i = 0; i < Math.Min(a.Active.Count, b.Active.Count); i++)
            Check(a.Active[i].Id == b.Active[i].Id && a.Active[i].AcceptedDay == b.Active[i].AcceptedDay && a.Active[i].DeadlineDay == b.Active[i].DeadlineDay, label + " active " + i);
        Check(a.Completed.Count == b.Completed.Count, label + " completed size");
        for (int i = 0; i < Math.Min(a.Completed.Count, b.Completed.Count); i++) Check(a.Completed[i] == b.Completed[i], label + " completed " + i);
        Check(a.Goodwill.Count == b.Goodwill.Count, label + " goodwill size");
        foreach (string culture in Cultures) Check(a.Goodwill[culture] == b.Goodwill[culture], label + " goodwill " + culture);
    }
    private static void RoundTrip(CulturalQuestEconomyModel model, string label)
    {
        string xml = CulturalQuestEconomyXml.Encode(model);
        CulturalQuestEconomyModel decoded = CulturalQuestEconomyXml.Decode(xml);
        Check(xml == CulturalQuestEconomyXml.Encode(decoded), label + " canonical XML");
        Check(CulturalQuestEconomyXml.Digest(model) == CulturalQuestEconomyXml.Digest(decoded), label + " digest");
        Same(model.Snapshot(), decoded.Snapshot(), label);
    }
    private static void CatalogAndCompletion()
    {
        string[] names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "CoalitionCouncil", "CoalitionRelief", "CoalitionDefense", "SwarmSurvey", "SwarmPurification", "SwarmRecovery" };
        string[] req = { "Steel", "WoodLog", "Steel", "Silver", "WoodLog", "Steel", "Silver", "WoodLog", "Steel", "Silver", "Steel", "WoodLog" };
        int[] count = { 35, 60, 45, 120, 50, 40, 180, 80, 75, 150, 90, 90 };
        int[] silver = { 260, 240, 300, 280, 260, 290, 420, 380, 450, 480, 550, 520 };
        string[] bonus = { "INH_Apparel_StarmoundRobe", "MedicineIndustrial", "ComponentIndustrial", "INH_Apparel_WhitecrownCoat", "Chemfuel", "Plasteel", "Gold", "MealSurvivalPack", "ComponentIndustrial", "Plasteel", "MedicineIndustrial", "INH_Exch_CoastalScoutGear" };
        int[] bonusCount = { 1, 5, 4, 1, 60, 25, 25, 15, 6, 35, 8, 1 };
        Check(CulturalQuestEconomyModel.Catalog.Count == 12, "catalog size");
        CulturalQuestEconomyModel model = New(10000, 10000, 10000);
        RoundTrip(model, "initial");
        for (int i = 0; i < names.Length; i++)
        {
            CulturalEconomyQuest q = CulturalQuestEconomyModel.Catalog[i];
            string id = "INH_Quest_" + names[i];
            string culture = i < 6 ? Cultures[i] : "";
            int goodwill = i < 6 ? 12 : (i < 9 ? 6 : 8);
            int duration = i < 6 ? 15 : (i < 9 ? 20 : 25);
            Check(q.Id == id && q.Culture == culture && q.RequiredItem == req[i] && q.RequiredCount == count[i], "catalog input " + id);
            Check(q.RewardSilver == silver[i] && q.BonusItem == bonus[i] && q.BonusCount == bonusCount[i] && q.Goodwill == goodwill && q.DurationDays == duration, "catalog reward " + id);
            Check(Object.ReferenceEquals(q, CulturalQuestEconomyModel.Find(id)), "find " + id);
            long beforeRequired = model.Count(req[i]);
            long beforeSilver = model.Count("Silver");
            long beforeBonus = model.Count(bonus[i]);
            CulturalEconomySnapshot before = model.Snapshot();
            model.Accept(id, i);
            CulturalEconomySnapshot accepted = model.Snapshot();
            Check(accepted.Active.Count == 1 && accepted.Active[0].AcceptedDay == i && accepted.Active[0].DeadlineDay == i + duration, "accept " + id);
            RoundTrip(model, "active " + id);
            model.Complete(id, "cause" + i, i);
            Check(model.Count("Silver") == beforeSilver + silver[i] - (req[i] == "Silver" ? count[i] : 0), "silver " + id);
            if (req[i] != "Silver") Check(model.Count(req[i]) == beforeRequired - count[i], "consumption " + id);
            Check(model.Count(bonus[i]) == beforeBonus + bonusCount[i], "bonus " + id);
            CulturalEconomySnapshot after = model.Snapshot();
            Check(after.Active.Count == 0 && after.Completed.Count == i + 1 && after.Day == i, "completion " + id);
            foreach (string c in Cultures) Check(after.Goodwill[c] == before.Goodwill[c] + (culture == "" || culture == c ? goodwill : 0), "goodwill " + id + " " + c);
            Reject<InvalidOperationException>(delegate { model.Accept(id, after.Day); }, "repeat " + id);
            RoundTrip(model, "completed " + id);
        }
        foreach (string c in Cultures) Check(model.Snapshot().Goodwill[c] == 54, "total goodwill " + c);
    }
    private static void InputsAndBounds()
    {
        string blocked = new string(new char[] { 'a', 'n', 'o', 'm', 'a', 'l', 'y' });
        Reject<ArgumentNullException>(delegate { new CulturalQuestEconomyModel(null); }, "null inventory");
        Reject<ArgumentException>(delegate { new CulturalQuestEconomyModel(new CulturalEconomyItem[] { null }); }, "null inventory entry");
        Reject<ArgumentNullException>(delegate { new CulturalEconomyItem(null, 0); }, "null item");
        Reject<ArgumentException>(delegate { new CulturalEconomyItem("", 0); }, "empty item");
        Reject<ArgumentException>(delegate { new CulturalEconomyItem("bad item", 0); }, "invalid token");
        Reject<ArgumentException>(delegate { new CulturalEconomyItem(new string('a', 129), 0); }, "long token");
        Check(new CulturalEconomyItem(new string('a', 128), 0).Count == 0, "token length 128 and zero count");
        Reject<ArgumentException>(delegate { new CulturalEconomyItem("x" + blocked.ToUpperInvariant(), 0); }, "blocked item");
        Reject<ArgumentOutOfRangeException>(delegate { new CulturalEconomyItem("Steel", -1); }, "negative count");
        Reject<ArgumentException>(delegate { new CulturalQuestEconomyModel(new CulturalEconomyItem[] { new CulturalEconomyItem("Steel", 1), new CulturalEconomyItem("Steel", 2) }); }, "duplicate inventory");
        List<CulturalEconomyItem> many = new List<CulturalEconomyItem>();
        for (int i = 0; i < 256; i++) many.Add(new CulturalEconomyItem("item" + i, i));
        Check(new CulturalQuestEconomyModel(many).Snapshot().Inventory.Count == 256, "256 items");
        many.Add(new CulturalEconomyItem("extra", 1));
        Reject<ArgumentException>(delegate { new CulturalQuestEconomyModel(many); }, "257 items");
        Reject<ArgumentNullException>(delegate { CulturalQuestEconomyModel.Find(null); }, "null quest");
        Reject<ArgumentException>(delegate { CulturalQuestEconomyModel.Find(""); }, "empty quest");
        Reject<ArgumentException>(delegate { CulturalQuestEconomyModel.Find(blocked); }, "blocked quest");
        Reject<ArgumentException>(delegate { CulturalQuestEconomyModel.Find("unknown"); }, "unknown quest");
        CulturalQuestEconomyModel m = New(1000, 1000, 1000);
        string a = CulturalQuestEconomyModel.Catalog[0].Id, b = CulturalQuestEconomyModel.Catalog[1].Id, c = CulturalQuestEconomyModel.Catalog[2].Id, d = CulturalQuestEconomyModel.Catalog[3].Id;
        Reject<ArgumentOutOfRangeException>(delegate { m.Accept(a, -1); }, "negative day");
        Reject<OverflowException>(delegate { m.Accept(a, Int32.MaxValue); }, "deadline overflow");
        Check(m.Snapshot().Active.Count == 0 && m.Snapshot().Day == 0, "failed accept atomic");
        CulturalEconomySnapshot old = m.Snapshot();
        m.Accept(a, 0); m.Accept(b, 0); m.Accept(c, 0);
        Check(old.Active.Count == 0, "snapshot immutable");
        Reject<InvalidOperationException>(delegate { m.Accept(a, 0); }, "duplicate active");
        Reject<InvalidOperationException>(delegate { m.Accept(d, 0); }, "active limit");
        Reject<ArgumentNullException>(delegate { m.Complete(a, null, 0); }, "null cause");
        Reject<ArgumentException>(delegate { m.Complete(a, "", 0); }, "empty cause");
        Reject<ArgumentException>(delegate { m.Complete(a, blocked, 0); }, "blocked cause");
        m.Complete(a, "same", 14);
        Reject<InvalidOperationException>(delegate { m.Complete(b, "same", 14); }, "duplicate cause");
        Reject<ArgumentOutOfRangeException>(delegate { m.Abandon(b, 13); }, "time reversal");
        Reject<InvalidOperationException>(delegate { m.Complete(b, "other", 15); }, "exclusive deadline");
        m.Accept(d, 15);
        Reject<InvalidOperationException>(delegate { m.Accept(CulturalQuestEconomyModel.Catalog[4].Id, 15); }, "expired occupies slots");
    }
    private static void MoreBoundsAndXml()
    {
        string a = CulturalQuestEconomyModel.Catalog[0].Id, b = CulturalQuestEconomyModel.Catalog[1].Id;
        CulturalQuestEconomyModel poor = New(34, 0, 0);
        poor.Accept(a, 0);
        string before = CulturalQuestEconomyXml.Encode(poor);
        Reject<InvalidOperationException>(delegate { poor.Complete(a, "cause", 1); }, "insufficient");
        Check(before == CulturalQuestEconomyXml.Encode(poor), "insufficient atomic");
        poor.Abandon(a, 15); poor.Accept(a, 15);
        Check(poor.Snapshot().Active[0].DeadlineDay == 30, "abandon and reaccept");
        Reject<InvalidOperationException>(delegate { poor.Abandon(b, 15); }, "abandon inactive");
        CulturalQuestEconomyModel exact = New(35, 0, 0);
        exact.Accept(a, 0); exact.Complete(a, "exact", 14);
        Check(exact.Count("Steel") == 0 && exact.Count("Silver") == 260, "exact inventory and final valid day");
        CulturalQuestEconomyModel overflow = New(35, 0, Int64.MaxValue);
        overflow.Accept(a, 0); before = CulturalQuestEconomyXml.Encode(overflow);
        Reject<OverflowException>(delegate { overflow.Complete(a, "overflow", 0); }, "silver overflow");
        Check(before == CulturalQuestEconomyXml.Encode(overflow), "overflow atomic");
        CulturalQuestEconomyModel bonusOverflow = new CulturalQuestEconomyModel(new CulturalEconomyItem[] { new CulturalEconomyItem("Steel", 35), new CulturalEconomyItem("INH_Apparel_StarmoundRobe", Int64.MaxValue) });
        bonusOverflow.Accept(a, 0); before = CulturalQuestEconomyXml.Encode(bonusOverflow);
        Reject<OverflowException>(delegate { bonusOverflow.Complete(a, "overflow", 0); }, "bonus overflow");
        Check(before == CulturalQuestEconomyXml.Encode(bonusOverflow), "bonus overflow atomic");
        CulturalQuestEconomyModel lastDay = New(35, 0, 0);
        lastDay.Accept(a, Int32.MaxValue - 15);
        Check(lastDay.Snapshot().Active[0].DeadlineDay == Int32.MaxValue, "maximum deadline");
        lastDay.Complete(a, "last", Int32.MaxValue - 1);
        Check(lastDay.Snapshot().Day == Int32.MaxValue - 1, "maximum completion day");
        CulturalQuestEconomyModel fullLog = New(0, 0, 0);
        for (int i = 0; i < CulturalQuestEconomyModel.MaxEvents / 2; i++) { fullLog.Accept(a, 0); fullLog.Abandon(a, 0); }
        RoundTrip(fullLog, "event limit");
        Reject<InvalidOperationException>(delegate { fullLog.Accept(a, 0); }, "event limit exceeded");
        CulturalQuestEconomyModel m = New(100, 100, 100);
        m.Accept(a, 0); m.Complete(a, "once", 1); m.Accept(b, 1);
        string xml = CulturalQuestEconomyXml.Encode(m);
        RoundTrip(m, "mixed state");
        CulturalQuestEconomyModel restored = CulturalQuestEconomyXml.Decode(xml);
        Reject<InvalidOperationException>(delegate { restored.Accept(a, 1); }, "replay blocks repeat");
        Reject<InvalidOperationException>(delegate { restored.Complete(b, "once", 1); }, "replay blocks duplicate cause");
        Reject<ArgumentNullException>(delegate { CulturalQuestEconomyXml.Encode(null); }, "null encode");
        Reject<ArgumentNullException>(delegate { CulturalQuestEconomyXml.Digest(null); }, "null digest");
        Reject<ArgumentNullException>(delegate { CulturalQuestEconomyXml.Decode(null); }, "null decode");
        Reject<XmlException>(delegate { CulturalQuestEconomyXml.Decode(""); }, "empty XML");
        Reject<FormatException>(delegate { CulturalQuestEconomyXml.Decode(xml.Replace("count=\"100\"", "count=\"101\"")); }, "inventory tamper");
        Reject<FormatException>(delegate { CulturalQuestEconomyXml.Decode(xml.Replace("cause=\"once\"", "cause=\"else\"")); }, "event tamper");
        Reject<FormatException>(delegate { CulturalQuestEconomyXml.Decode(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version tamper");
        Reject<FormatException>(delegate { CulturalQuestEconomyXml.Decode(xml.Replace("digest=\"", "digest=\"0")); }, "digest tamper");
        Reject<FormatException>(delegate { CulturalQuestEconomyXml.Decode(xml.Replace("count=\"100\"", "count=\"0100\"")); }, "noncanonical number");
        Reject<FormatException>(delegate { CulturalQuestEconomyXml.Decode(xml + " "); }, "noncanonical whitespace");
        Reject<XmlException>(delegate { CulturalQuestEconomyXml.Decode("<!DOCTYPE CulturalQuestEconomy [<!ENTITY x 'injected'>]>" + xml); }, "DTD injection");
        Reject<XmlException>(delegate { CulturalQuestEconomyXml.Decode("<!DOCTYPE CulturalQuestEconomy SYSTEM 'file:///C:/no-such-file'>" + xml); }, "external DTD");
        Reject<FormatException>(delegate { CulturalQuestEconomyXml.Decode(new string('x', 4000001)); }, "oversize XML");
    }
    public static int Main()
    {
        try { CatalogAndCompletion(); InputsAndBounds(); MoreBoundsAndXml(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 && passed >= 25 ? 0 : 1;
    }
}
