using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Colony;

internal static class Tests
{
    private static int passed, failed;
    private static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }
    private static DelegatedOutpostRoiAndSuspensionModel Make(int tier, bool suspended, long? last)
    {
        return new DelegatedOutpostRoiAndSuspensionModel(tier, suspended, last,
            new OutpostRoiItem[] { new OutpostRoiItem("z", 101), new OutpostRoiItem("a&", 0) },
            new string[] { "Odyssey", "Royalty", "Biotech", "Ideology" });
    }
    private static void Main()
    {
        Throws<ArgumentNullException>(delegate { new OutpostRoiItem(null, 1); }, "null id");
        foreach (string id in new string[] { "", " x", "x ", new string('a', 129) })
            Throws<ArgumentException>(delegate { new OutpostRoiItem(id, 1); }, "invalid id");
        Throws<XmlException>(delegate { new OutpostRoiItem("x\u0001", 1); }, "xml id");
        Throws<ArgumentOutOfRangeException>(delegate { new OutpostRoiItem("x", -1); }, "negative quantity");
        Check(new OutpostRoiItem(new string('a', 128), 0).Id.Length == 128, "max id");
        Throws<ArgumentOutOfRangeException>(delegate { Make(0, false, null); }, "tier low");
        Throws<ArgumentOutOfRangeException>(delegate { Make(4, false, null); }, "tier high");
        Throws<ArgumentOutOfRangeException>(delegate { Make(1, false, -1); }, "last negative");
        Throws<ArgumentNullException>(delegate { new DelegatedOutpostRoiAndSuspensionModel(1, false, null, null, new string[0]); }, "null items");
        Throws<ArgumentNullException>(delegate { new DelegatedOutpostRoiAndSuspensionModel(1, false, null, new OutpostRoiItem[0], null); }, "null dlc");
        Throws<ArgumentException>(delegate { new DelegatedOutpostRoiAndSuspensionModel(1, false, null, new OutpostRoiItem[] { null }, new string[0]); }, "null item");
        Throws<ArgumentException>(delegate { new DelegatedOutpostRoiAndSuspensionModel(1, false, null, new OutpostRoiItem[] { new OutpostRoiItem("x", 1), new OutpostRoiItem("x", 2) }, new string[0]); }, "duplicate item");
        foreach (string[] dlc in new string[][] { new string[] { null }, new string[] { "Anomaly" }, new string[] { "royalty" }, new string[] { "Royalty", "Royalty" } })
            Throws<ArgumentException>(delegate { new DelegatedOutpostRoiAndSuspensionModel(1, false, null, new OutpostRoiItem[0], dlc); }, "invalid dlc");
        int[] expected = { 101, 136, 176 };
        for (int tier = 1; tier <= 3; tier++)
        {
            DelegatedOutpostRoiAndSuspensionModel m = Make(tier, false, null);
            Check(m.Tier == tier && !m.Suspended && !m.LastShipmentTick.HasValue, "properties");
            Check(m.Items[0].Id == "a&" && m.Items[1].Id == "z", "item sorting");
            Check(m.Quantity(m.Items[1]) == expected[tier - 1], "tier quantity");
            Check(m.Quantity(m.Items[0]) == 0, "zero quantity");
            Check(String.Join(",", new List<string>(m.Dlc).ToArray()) == "Royalty,Ideology,Biotech,Odyssey", "dlc order");
            Check(m.CanShip(0), "first shipment");
            DelegatedOutpostRoiAndSuspensionModel shipped = m.Ship(7);
            Check(shipped != m && shipped.LastShipmentTick == 7 && !m.LastShipmentTick.HasValue, "immutable shipment");
            Check(!shipped.CanShip(180006) && shipped.CanShip(180007), "interval boundary");
            Check(Object.ReferenceEquals(shipped, shipped.Ship(180006)), "blocked ship identity");
            Check(shipped.Ship(180007).LastShipmentTick == 180007, "next shipment");
            string xml = shipped.ToXml();
            DelegatedOutpostRoiAndSuspensionModel restored = DelegatedOutpostRoiAndSuspensionModel.FromXml(xml);
            Check(restored.ToXml() == xml && restored.Digest() == shipped.Digest(), "round trip");
            Check(shipped.Digest().Length == 64, "digest length");
            Check(xml.Contains("a&amp;"), "xml escaping");
        }
        DelegatedOutpostRoiAndSuspensionModel s = Make(1, true, 10);
        Check(!s.CanShip(190000) && Object.ReferenceEquals(s, s.Ship(190000)), "suspended");
        Throws<ArgumentOutOfRangeException>(delegate { s.CanShip(9); }, "earlier tick");
        Throws<ArgumentOutOfRangeException>(delegate { s.CanShip(-1); }, "negative tick");
        Throws<ArgumentNullException>(delegate { s.Quantity(null); }, "null quantity item");
        Throws<ArgumentException>(delegate { s.Quantity(new OutpostRoiItem("z", 101)); }, "foreign item");
        Throws<NotSupportedException>(delegate { ((IList<OutpostRoiItem>)s.Items).Add(new OutpostRoiItem("x", 1)); }, "read only items");
        Throws<NotSupportedException>(delegate { ((IList<string>)s.Dlc).Add("Royalty"); }, "read only dlc");
        int[,] costs = { { 295, 510 }, { 415, 1180 }, { 810, 1420 }, { 1165, 2125 }, { 410, 725 } };
        for (int i = 0; i < 5; i++) for (int t = 2; t <= 3; t++) Check(DelegatedOutpostRoiAndSuspensionModel.UpgradeSilverCost(i, t) == costs[i, t - 2], "silver cost");
        Throws<ArgumentOutOfRangeException>(delegate { DelegatedOutpostRoiAndSuspensionModel.UpgradeSilverCost(-1, 2); }, "specialty low");
        Throws<ArgumentOutOfRangeException>(delegate { DelegatedOutpostRoiAndSuspensionModel.UpgradeSilverCost(5, 2); }, "specialty high");
        Throws<ArgumentOutOfRangeException>(delegate { DelegatedOutpostRoiAndSuspensionModel.UpgradeSilverCost(0, 1); }, "silver tier");
        Check(DelegatedOutpostRoiAndSuspensionModel.UpgradeSteelCost(2) == 60, "steel 2");
        Check(DelegatedOutpostRoiAndSuspensionModel.UpgradeSteelCost(3) == 120, "steel 3");
        Throws<ArgumentOutOfRangeException>(delegate { DelegatedOutpostRoiAndSuspensionModel.UpgradeSteelCost(4); }, "steel tier");
        int[] food = { 0, 1, 1, 1, 2, 2, 2, 3 };
        for (int i = 0; i < food.Length; i++) Check(DelegatedOutpostRoiAndSuspensionModel.MaintenanceFood(i) == food[i], "food rounding");
        Check(DelegatedOutpostRoiAndSuspensionModel.MaintenanceFood(int.MaxValue) == 687194768L, "food overflow");
        Throws<ArgumentOutOfRangeException>(delegate { DelegatedOutpostRoiAndSuspensionModel.MaintenanceFood(-1); }, "food negative");
        Check(DelegatedOutpostRoiAndSuspensionModel.PaybackDay(0, new decimal[0]) == 0, "zero investment");
        Check(DelegatedOutpostRoiAndSuspensionModel.PaybackDay(10, new decimal[] { -1, 9, 10, 12 }) == 3, "payback first crossing");
        Check(!DelegatedOutpostRoiAndSuspensionModel.PaybackDay(10, new decimal[] { 9, 8 }).HasValue, "no payback");
        Throws<ArgumentOutOfRangeException>(delegate { DelegatedOutpostRoiAndSuspensionModel.PaybackDay(-1, new decimal[0]); }, "negative investment");
        Throws<ArgumentNullException>(delegate { DelegatedOutpostRoiAndSuspensionModel.PaybackDay(0, null); }, "null profits");
        Throws<ArgumentNullException>(delegate { DelegatedOutpostRoiAndSuspensionModel.FromXml(null); }, "null xml");
        string[] bad = { "<wrong/>", "<outpost suspended='false'/>", "<outpost tier='1'/>", "<outpost tier='1' suspended='false' extra='x'/>", "<outpost tier='1' suspended='false'><bad/></outpost>", "<outpost tier='1' suspended='false'><item id='x'/></outpost>", "<outpost tier='1' suspended='false'><dlc/></outpost>", "<outpost tier='1' suspended='false'><item id='x' quantity='1'>text</item></outpost>", "<outpost xmlns='urn:x' tier='1' suspended='false'/>", "<outpost tier='1' suspended='false'><!--x--></outpost>" };
        foreach (string xml in bad) Throws<FormatException>(delegate { DelegatedOutpostRoiAndSuspensionModel.FromXml(xml); }, "invalid xml shape");
        Throws<XmlException>(delegate { DelegatedOutpostRoiAndSuspensionModel.FromXml("<!DOCTYPE outpost [<!ENTITY x '1'>]><outpost tier='&x;' suspended='false'/>"); }, "DTD prohibited");
        Console.WriteLine("Passed: {0}; Failed: {1}", passed, failed);
        if (failed != 0) Environment.Exit(1);
    }
}


