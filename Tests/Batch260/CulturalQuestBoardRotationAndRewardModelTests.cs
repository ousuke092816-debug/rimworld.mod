using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

internal static class CulturalQuestBoardRotationAndRewardModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "CoalitionCouncil", "CoalitionRelief", "CoalitionDefense", "SwarmSurvey", "SwarmPurification", "SwarmRecovery" };
    private static readonly string[] Items = { "Steel", "WoodLog", "Steel", "Silver", "WoodLog", "Steel", "Silver", "WoodLog", "Steel", "Silver", "Steel", "WoodLog" };
    private static readonly int[] Costs = { 35, 60, 45, 120, 50, 40, 180, 80, 75, 150, 90, 90 };
    private static readonly int[] Silver = { 260, 240, 300, 280, 260, 290, 420, 380, 450, 480, 550, 520 };
    private static readonly string[] Bonuses = { "INH_App_StarmoundMantle", "MedicineIndustrial", "ComponentIndustrial", "INH_App_WhitecrownCoat", "Chemfuel", "Plasteel", "Gold", "MealSurvivalPack", "ComponentIndustrial", "Plasteel", "MedicineIndustrial", "INH_Exch_CoastalScoutGear" };
    private static readonly int[] BonusCounts = { 1, 5, 4, 1, 60, 25, 25, 15, 6, 35, 8, 1 };
    private static readonly int[] Durations = { 15, 15, 15, 15, 15, 15, 20, 20, 20, 25, 25, 25 };

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject(Action action, string label)
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + label); }
        catch (Exception) { passed++; }
    }
    private static string Id(int i) { return "INH_Quest_" + Names[i]; }
    private static CulturalQuestBoardRotationAndRewardModel Create()
    {
        return new CulturalQuestBoardRotationAndRewardModel(new CulturalBoardItem[] {
            new CulturalBoardItem("Steel", 1000), new CulturalBoardItem("WoodLog", 1000),
            new CulturalBoardItem("Silver", 1000), new CulturalBoardItem("MedicineIndustrial", 7)
        }, new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" });
    }
    private static CulturalQuestBoardRotationAndRewardModel At(int day)
    {
        CulturalQuestBoardRotationAndRewardModel m = Create();
        return day == 0 ? m : m.AdvanceTo(day);
    }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
        using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
        return doc;
    }
    private static string Rehash(XmlDocument doc)
    {
        string body = doc.DocumentElement.FirstChild.OuterXml;
        using (SHA256 hash = SHA256.Create())
            doc.DocumentElement.SetAttribute("digest", BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes("CulturalQuestBoardRotationAndReward-v1:" + body))).Replace("-", "").ToLowerInvariant());
        return doc.OuterXml;
    }
    private static void Mutation(string xml, string label, Action<XmlDocument> change)
    {
        XmlDocument doc = Parse(xml); change(doc); string mutated = Rehash(doc);
        Reject(delegate { CulturalQuestBoardRotationAndRewardXml.Decode(mutated); }, label);
    }
    private static XmlElement Element(XmlDocument d, string path) { return (XmlElement)d.SelectSingleNode(path); }
    private static void CatalogAndRewards()
    {
        Check(CulturalQuestBoardRotationAndRewardModel.Catalog.Count == 12, "catalog size");
        for (int i = 0; i < Names.Length; i++)
        {
            CulturalBoardQuest q = CulturalQuestBoardRotationAndRewardModel.Find(Id(i));
            bool unique = i == 0 || i == 3 || i == 11;
            Check(q.Id == Id(i) && q.RequiredItem == Items[i] && q.RequiredCount == Costs[i] && q.Silver == Silver[i] && q.BonusItem == Bonuses[i] && q.BonusCount == BonusCounts[i] && q.DurationDays == Durations[i] && q.UniqueEquipment == unique, "catalog " + i);
            CulturalQuestBoardRotationAndRewardModel before = At((i / 3) * 15);
            Check(before.Offered.Count == 3 && before.Offered[i % 3].Id == Id(i), "offer " + i);
            CulturalQuestBoardRotationAndRewardModel accepted = before.Accept(Id(i));
            Check(before.Active.Count == 0 && accepted.Active.Count == 1 && accepted.Active[0].AcceptedDay == before.Day && accepted.Active[0].DeadlineDay == before.Day + Durations[i], "accept immutable " + i);
            CulturalQuestBoardRotationAndRewardModel done = accepted.Complete(Id(i));
            long expectedItem = 1000 - Costs[i];
            long expectedSilver = 1000 + Silver[i] - (Items[i] == "Silver" ? Costs[i] : 0);
            long expectedBonus = BonusCounts[i] + (Bonuses[i] == "MedicineIndustrial" ? 7 : 0);
            Check(done.Count(Items[i]) == (Items[i] == "Silver" ? expectedSilver : expectedItem) && done.Count("Silver") == expectedSilver && done.Count(Bonuses[i]) == expectedBonus, "reward " + i);
            Check(done.Completed.Count == 1 && done.Completed[0] == Id(i) && done.Active.Count == 0 && done.Offered.Count == 2 && accepted.Active.Count == 1, "completion " + i);
            string xml = CulturalQuestBoardRotationAndRewardXml.Encode(done);
            CulturalQuestBoardRotationAndRewardModel loaded = CulturalQuestBoardRotationAndRewardXml.Decode(xml);
            Check(CulturalQuestBoardRotationAndRewardXml.Encode(loaded) == xml && loaded.Day == done.Day && loaded.Count(Items[i]) == done.Count(Items[i]) && loaded.Count("Silver") == done.Count("Silver") && loaded.Count(Bonuses[i]) == done.Count(Bonuses[i]) && loaded.Completed[0] == Id(i), "round trip " + i);
        }
        foreach (int i in new int[] { 0, 3, 11 })
        {
            CulturalQuestBoardRotationAndRewardModel m = new CulturalQuestBoardRotationAndRewardModel(new CulturalBoardItem[] { new CulturalBoardItem(Items[i], 1000), new CulturalBoardItem(Bonuses[i], 2) }, new string[0]);
            if (i != 0) m = m.AdvanceTo((i / 3) * 15);
            m = m.Accept(Id(i)).Complete(Id(i));
            Check(m.Count(Bonuses[i]) == 2, "unique equipment suppressed " + i);
        }
    }
    private static void BoundariesAndRejections()
    {
        CulturalQuestBoardRotationAndRewardModel m = Create();
        Check(m.Day == 0 && m.Season == 0 && m.EnabledDlcs.Count == 4 && m.Count("Missing") == 0, "initial state");
        Check(m.AdvanceTo(14).Offered[0].Id == Id(0) && m.AdvanceTo(15).Offered[0].Id == Id(3) && m.AdvanceTo(59).Offered[0].Id == Id(9) && m.AdvanceTo(60).Offered[0].Id == Id(0), "rotation boundaries");
        Check(m.AdvanceTo(1000000).Day == 1000000, "maximum day");
        CulturalQuestBoardRotationAndRewardModel a = m.Accept(Id(0));
        Check(a.AdvanceTo(14).Active.Count == 1 && a.AdvanceTo(15).Active.Count == 0, "deadline exclusive");
        Check(m.AdvanceTo(30).Accept(Id(6)).AdvanceTo(49).Active.Count == 1 && m.AdvanceTo(30).Accept(Id(6)).AdvanceTo(50).Active.Count == 0, "20 day deadline");
        Check(m.AdvanceTo(45).Accept(Id(9)).AdvanceTo(69).Active.Count == 1 && m.AdvanceTo(45).Accept(Id(9)).AdvanceTo(70).Active.Count == 0, "25 day deadline");
        Check(a.Abandon(Id(0)).Accept(Id(0)).Active.Count == 1, "abandon and reaccept");
        CulturalQuestBoardRotationAndRewardModel all = m.Accept(Id(0)).Accept(Id(1)).Accept(Id(2));
        Check(all.Active.Count == 3 && all.AdvanceTo(15).Active.Count == 0, "three active and expiry");
        CulturalQuestBoardRotationAndRewardModel carried = m.AdvanceTo(30).Accept(Id(6)).Accept(Id(7)).Accept(Id(8)).AdvanceTo(45);
        Check(carried.Active.Count == 3 && carried.Offered[0].Id == Id(9), "three active survive rotation");
        Reject(delegate { carried.Accept(Id(9)); }, "active limit with newly offered quest");
        Check(m.AdvanceTo(30).Accept(Id(6)).AdvanceTo(45).Active.Count == 1, "active survives rotation");
        Reject(delegate { m.AdvanceTo(0); }, "same day");
        Reject(delegate { m.AdvanceTo(-1); }, "negative day");
        Reject(delegate { m.AdvanceTo(1000001); }, "day over maximum");
        Reject(delegate { m.AdvanceTo(2).AdvanceTo(1); }, "backward day");
        Reject(delegate { m.Accept(Id(3)); }, "not offered");
        Reject(delegate { a.Accept(Id(0)); }, "duplicate active");
        Reject(delegate { all.AdvanceTo(1).Accept(Id(0)); }, "active limit");
        Reject(delegate { m.Abandon(Id(0)); }, "abandon inactive");
        Reject(delegate { m.Complete(Id(0)); }, "complete inactive");
        Reject(delegate { a.AdvanceTo(15).Complete(Id(0)); }, "complete expired");
        Reject(delegate { a.Complete(Id(0)).Accept(Id(0)); }, "accept completed");
        Reject(delegate { CulturalQuestBoardRotationAndRewardModel.Find("unknown"); }, "unknown quest");
        Reject(delegate { CulturalQuestBoardRotationAndRewardModel.Find(null); }, "null quest");
        Reject(delegate { m.Count(""); }, "empty token");
        Reject(delegate { m.Count("bad token"); }, "invalid token");
        Reject(delegate { new CulturalBoardItem(new string('a', 129), 0); }, "long token");
        Check(new CulturalBoardItem(new string('a', 128), 0).Count == 0, "max token and zero count");
        Reject(delegate { new CulturalBoardItem("Steel", -1); }, "negative inventory");
        Reject(delegate { new CulturalQuestBoardRotationAndRewardModel(null, new string[0]); }, "null inventory");
        Reject(delegate { new CulturalQuestBoardRotationAndRewardModel(new CulturalBoardItem[0], null); }, "null DLC list");
        Reject(delegate { new CulturalQuestBoardRotationAndRewardModel(new CulturalBoardItem[] { null }, new string[0]); }, "null inventory entry");
        Reject(delegate { new CulturalQuestBoardRotationAndRewardModel(new CulturalBoardItem[] { new CulturalBoardItem("Steel", 1), new CulturalBoardItem("Steel", 2) }, new string[0]); }, "duplicate item");
        Reject(delegate { new CulturalQuestBoardRotationAndRewardModel(new CulturalBoardItem[0], new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { new CulturalQuestBoardRotationAndRewardModel(new CulturalBoardItem[0], new string[] { "Anomaly" }); }, "Anomaly DLC");
        Reject(delegate { new CulturalQuestBoardRotationAndRewardModel(new CulturalBoardItem[0], new string[] { null }); }, "null DLC");
        Reject(delegate { new CulturalQuestBoardRotationAndRewardModel(new CulturalBoardItem[0], new string[] { "royalty" }); }, "unknown DLC");
        CulturalQuestBoardRotationAndRewardModel poor = new CulturalQuestBoardRotationAndRewardModel(new CulturalBoardItem[] { new CulturalBoardItem("Steel", 34) }, new string[0]).Accept(Id(0));
        Reject(delegate { poor.Complete(Id(0)); }, "insufficient inventory");
        Check(poor.Count("Steel") == 34 && poor.Active.Count == 1, "failed completion preserves state");
        CulturalQuestBoardRotationAndRewardModel exact = new CulturalQuestBoardRotationAndRewardModel(new CulturalBoardItem[] { new CulturalBoardItem("Steel", 35) }, new string[0]).Accept(Id(0)).Complete(Id(0));
        Check(exact.Count("Steel") == 0 && exact.Count("Silver") == 260, "exact required inventory");
        CulturalQuestBoardRotationAndRewardModel overflow = new CulturalQuestBoardRotationAndRewardModel(new CulturalBoardItem[] { new CulturalBoardItem("Steel", 35), new CulturalBoardItem("Silver", Int64.MaxValue) }, new string[0]).Accept(Id(0));
        Reject(delegate { overflow.Complete(Id(0)); }, "silver overflow");
        Check(overflow.Count("Steel") == 35 && overflow.Active.Count == 1, "overflow preserves state");
        List<CulturalBoardItem> many = new List<CulturalBoardItem>();
        for (int i = 0; i < 256; i++) many.Add(new CulturalBoardItem("I" + i, 0));
        Check(new CulturalQuestBoardRotationAndRewardModel(many, new string[0]).Inventory.Count == 256, "inventory limit accepted");
        many.Add(new CulturalBoardItem("extra", 0));
        Reject(delegate { new CulturalQuestBoardRotationAndRewardModel(many, new string[0]); }, "inventory limit exceeded");
    }
    private static void XmlTests()
    {
        CulturalQuestBoardRotationAndRewardModel m = Create().Accept(Id(0)).Abandon(Id(0)).Accept(Id(1)).Complete(Id(1)).AdvanceTo(15).Accept(Id(3));
        string xml = CulturalQuestBoardRotationAndRewardXml.Encode(m);
        CulturalQuestBoardRotationAndRewardModel copy = CulturalQuestBoardRotationAndRewardXml.Decode(xml);
        Check(CulturalQuestBoardRotationAndRewardXml.Encode(copy) == xml && copy.Active.Count == 1 && copy.Active[0].Id == Id(3) && copy.Active[0].AcceptedDay == 15 && copy.Active[0].DeadlineDay == 30 && copy.Completed.Count == 1 && copy.Completed[0] == Id(1) && copy.EnabledDlcs.Count == 4 && copy.Inventory.Count == m.Inventory.Count, "full history XML round trip");
        foreach (CulturalBoardItem item in m.Inventory) Check(copy.Count(item.Id) == item.Count, "round trip inventory " + item.Id);
        Check(CulturalQuestBoardRotationAndRewardXml.Digest(copy) == CulturalQuestBoardRotationAndRewardXml.Digest(m), "digest round trip");
        Reject(delegate { CulturalQuestBoardRotationAndRewardXml.Decode(null); }, "null XML");
        Reject(delegate { CulturalQuestBoardRotationAndRewardXml.Decode(""); }, "empty XML");
        Reject(delegate { CulturalQuestBoardRotationAndRewardXml.Encode(null); }, "null encode");
        Reject(delegate { CulturalQuestBoardRotationAndRewardXml.Digest(null); }, "null digest");
        Reject(delegate { CulturalQuestBoardRotationAndRewardXml.Decode(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { CulturalQuestBoardRotationAndRewardXml.Decode(xml.Replace("count=\"1000\"", "count=\"1001\"")); }, "stale digest");
        Reject(delegate { CulturalQuestBoardRotationAndRewardXml.Decode("<!DOCTYPE CulturalQuestBoard [<!ENTITY x 'bad'>]>" + xml); }, "DTD injection");
        Mutation(xml, "extra root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); });
        Mutation(xml, "wrong version", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); });
        Mutation(xml, "extra state element", delegate(XmlDocument d) { Element(d, "/CulturalQuestBoard/State").AppendChild(d.CreateElement("Extra")); });
        Mutation(xml, "extra DLC attribute", delegate(XmlDocument d) { Element(d, "//Dlc").SetAttribute("extra", "x"); });
        Mutation(xml, "Anomaly DLC", delegate(XmlDocument d) { Element(d, "//Dlc").SetAttribute("id", "Anomaly"); });
        Mutation(xml, "duplicate DLC", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//Dlc"); n.ParentNode.AppendChild(n.CloneNode(true)); });
        Mutation(xml, "DLC child", delegate(XmlDocument d) { Element(d, "//Dlc").AppendChild(d.CreateElement("Extra")); });
        Mutation(xml, "negative item count", delegate(XmlDocument d) { Element(d, "//Item").SetAttribute("count", "-1"); });
        Mutation(xml, "noncanonical item count", delegate(XmlDocument d) { Element(d, "//Item").SetAttribute("count", "01"); });
        Mutation(xml, "invalid item token", delegate(XmlDocument d) { Element(d, "//Item").SetAttribute("id", "bad token"); });
        Mutation(xml, "duplicate inventory item", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//Item"); n.ParentNode.AppendChild(n.CloneNode(true)); });
        Mutation(xml, "missing item attribute", delegate(XmlDocument d) { Element(d, "//Item").RemoveAttribute("count"); });
        Mutation(xml, "item child", delegate(XmlDocument d) { Element(d, "//Item").AppendChild(d.CreateElement("Extra")); });
        Mutation(xml, "unknown event kind", delegate(XmlDocument d) { Element(d, "//Event").SetAttribute("kind", "invented"); });
        Mutation(xml, "unknown event quest", delegate(XmlDocument d) { Element(d, "//Event").SetAttribute("quest", "Unknown"); });
        Mutation(xml, "event wrong day", delegate(XmlDocument d) { Element(d, "//Event").SetAttribute("day", "1"); });
        Mutation(xml, "event negative day", delegate(XmlDocument d) { Element(d, "//Event").SetAttribute("day", "-1"); });
        Mutation(xml, "event excessive day", delegate(XmlDocument d) { Element(d, "//Event").SetAttribute("day", "1000001"); });
        Mutation(xml, "event extra attribute", delegate(XmlDocument d) { Element(d, "//Event").SetAttribute("extra", "x"); });
        Mutation(xml, "event child", delegate(XmlDocument d) { Element(d, "//Event").AppendChild(d.CreateElement("Extra")); });
        Mutation(xml, "illegal completion replay", delegate(XmlDocument d) { Element(d, "//Event").SetAttribute("kind", "complete"); });
        Mutation(xml, "advance with quest", delegate(XmlDocument d) { Element(d, "//Event[@kind='advance']").SetAttribute("quest", Id(0)); });
        Mutation(xml, "missing event list", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//Events"); n.ParentNode.RemoveChild(n); });
        Mutation(xml, "wrong list order", delegate(XmlDocument d) { XmlNode s = d.SelectSingleNode("//State"); s.InsertBefore(s.LastChild, s.FirstChild); });
    }
    public static int Main()
    {
        try { CatalogAndRewards(); BoundariesAndRejections(); XmlTests(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Batch 260b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
