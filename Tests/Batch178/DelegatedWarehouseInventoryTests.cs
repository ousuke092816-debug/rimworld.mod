using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

public static class DelegatedWarehouseInventoryTests
{
    private static int passed;
    private static int failed;

    private static void Check(string name, bool condition)
    {
        if (condition) { passed++; return; }
        failed++;
        Console.WriteLine("FAIL: " + name);
    }

    private static void Reject<T>(string name, Action action) where T : Exception
    {
        try { action(); Check(name + " accepted", false); }
        catch (T) { Check(name, true); }
        catch (Exception e) { Check(name + " wrong exception " + e.GetType().Name, false); }
    }

    private static WarehouseSeasonRate[] Rates()
    {
        return new WarehouseSeasonRate[] {
            new WarehouseSeasonRate(WarehouseSeason.Spring, 100, 200),
            new WarehouseSeasonRate(WarehouseSeason.Summer, 2500, 3000),
            new WarehouseSeasonRate(WarehouseSeason.Autumn, 0, 0),
            new WarehouseSeasonRate(WarehouseSeason.Winter, 10000, 10000)
        };
    }

    private static WarehouseItemSnapshot Item(string id, long capacity, long quantity, long safety, long pending, int quality)
    { return new WarehouseItemSnapshot(id, capacity, quantity, safety, pending, quality, Rates()); }

    private static string Hash(string value)
    {
        using (SHA256 hash = SHA256.Create())
        {
            byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(value));
            StringBuilder result = new StringBuilder();
            foreach (byte b in bytes) result.Append(b.ToString("x2"));
            return result.ToString();
        }
    }

    private static void RejectMutation(string name, string original, string from, string to)
    {
        string mutated = original.Replace(from, to);
        Check(name + " mutation applied", mutated != original);
        string recalculated = Hash(mutated);
        Check(name + " digest recalculated", recalculated.Length == 64 && recalculated != Hash(original));
        Reject<Exception>(name + " parsed with recalculated digest", delegate {
            DelegatedWarehouseInventoryModel.FromXml(mutated);
        });
    }

    public static int Main()
    {
        WarehouseSeasonRate[] rates = Rates();
        WarehouseItemSnapshot food = Item("Food", 100, 40, 25, 0, 9000);
        WarehouseItemSnapshot medicine = Item("Medicine", 20, 3, 3, 2, 5000);
        WarehouseItemSnapshot[] source = { medicine, food };
        DelegatedWarehouseInventoryModel model = new DelegatedWarehouseInventoryModel("Site_1", source);

        Check("site", model.SiteId == "Site_1");
        Check("ordinal item order", model.Items.Count == 2 && model.Items[0].ItemId == "Food" && model.Items[1].ItemId == "Medicine");
        source[1] = medicine;
        Check("inventory copied", model.Items[0] == food);
        WarehouseSeasonRate[] reverse = { rates[3], rates[1], rates[0], rates[2] };
        WarehouseItemSnapshot sorted = new WarehouseItemSnapshot("Sorted", 10, 5, 0, 0, 0, reverse);
        reverse[2] = rates[3];
        for (int i = 0; i < 4; i++) Check("season order " + i, (int)sorted.Rates[i].Season == i);
        Reject<NotSupportedException>("readonly rates", delegate { ((IList<WarehouseSeasonRate>)sorted.Rates)[0] = rates[0]; });
        Reject<NotSupportedException>("readonly items", delegate { ((IList<WarehouseItemSnapshot>)model.Items)[0] = food; });

        Check("above threshold", food.SuggestedOrder == 0);
        Check("below threshold", Item("a", 100, 24, 25, 0, 0).SuggestedOrder == 76);
        Check("equal threshold", Item("a", 100, 20, 25, 5, 0).SuggestedOrder == 75);
        Check("pending crosses threshold", Item("a", 100, 20, 25, 6, 0).SuggestedOrder == 0);
        Check("full and threshold equal", Item("a", 100, 100, 100, 0, 0).SuggestedOrder == 0);
        WarehouseItemSnapshot low = Item("Low", 100, 20, 25, 5, 6000);
        WarehouseItemSnapshot ordered = low.PlaceSuggestedOrder();
        Check("order amount", ordered.PendingSupply == 80 && ordered.SuggestedOrder == 0 && low.PendingSupply == 5);
        WarehouseItemSnapshot received = ordered.Receive(30);
        Check("partial receipt", received.Quantity == 50 && received.PendingSupply == 50 && ordered.Quantity == 20);
        received = received.Receive(50);
        Check("full receipt", received.Quantity == 100 && received.PendingSupply == 0);
        Check("no order", food.PlaceSuggestedOrder().PendingSupply == 0);
        Reject<ArgumentOutOfRangeException>("receive zero", delegate { ordered.Receive(0); });
        Reject<ArgumentOutOfRangeException>("receive negative", delegate { ordered.Receive(-1); });
        Reject<ArgumentOutOfRangeException>("receive over pending", delegate { ordered.Receive(81); });

        WarehouseItemSnapshot spring = food.Advance(WarehouseSeason.Spring, 2);
        Check("spring loss", spring.Quantity == 40 && spring.Quality == 8600);
        WarehouseItemSnapshot summer = food.Advance(WarehouseSeason.Summer, 2);
        Check("summer loss", summer.Quantity == 20 && summer.Quality == 3000);
        Check("autumn zero rates", food.Advance(WarehouseSeason.Autumn, 3650).Quantity == 40 && food.Advance(WarehouseSeason.Autumn, 3650).Quality == 9000);
        Check("winter capped", food.Advance(WarehouseSeason.Winter, 3650).Quantity == 0 && food.Advance(WarehouseSeason.Winter, 3650).Quality == 0);
        Check("zero days", food.Advance(WarehouseSeason.Winter, 0).Quantity == 40 && food.Advance(WarehouseSeason.Winter, 0).Quality == 9000);
        Check("model advance", model.Advance(WarehouseSeason.Summer, 2).Items[0].Quantity == 20 && model.Items[0].Quantity == 40);
        Check("max arithmetic", Item("Max", Int64.MaxValue, Int64.MaxValue, Int64.MaxValue, 0, 10000).Advance(WarehouseSeason.Winter, 1).Quantity == 0);
        Check("pending capacity max", Item("Max", Int64.MaxValue, 1, Int64.MaxValue, Int64.MaxValue - 1, 0).SuggestedOrder == 0);
        Check("min quality", Item("Min", 1, 0, 0, 1, 0).Advance(WarehouseSeason.Winter, 1).Quality == 0);
        Reject<ArgumentOutOfRangeException>("advance invalid season", delegate { food.Advance((WarehouseSeason)4, 1); });
        Reject<ArgumentOutOfRangeException>("advance negative", delegate { food.Advance(WarehouseSeason.Spring, -1); });
        Reject<ArgumentOutOfRangeException>("advance too long", delegate { food.Advance(WarehouseSeason.Spring, 3651); });

        Reject<ArgumentOutOfRangeException>("invalid rate season", delegate { new WarehouseSeasonRate((WarehouseSeason)(-1), 0, 0); });
        Reject<ArgumentOutOfRangeException>("negative spoilage", delegate { new WarehouseSeasonRate(WarehouseSeason.Spring, -1, 0); });
        Reject<ArgumentOutOfRangeException>("high spoilage", delegate { new WarehouseSeasonRate(WarehouseSeason.Spring, 10001, 0); });
        Reject<ArgumentOutOfRangeException>("negative degradation", delegate { new WarehouseSeasonRate(WarehouseSeason.Spring, 0, -1); });
        Reject<ArgumentOutOfRangeException>("high degradation", delegate { new WarehouseSeasonRate(WarehouseSeason.Spring, 0, 10001); });
        Reject<ArgumentNullException>("null id", delegate { Item(null, 1, 0, 0, 0, 0); });
        Reject<ArgumentException>("empty id", delegate { Item("", 1, 0, 0, 0, 0); });
        Reject<ArgumentException>("long id", delegate { Item(new string('a', 129), 1, 0, 0, 0, 0); });
        Check("maximum id", Item(new string('a', 128), 1, 0, 0, 0, 0).ItemId.Length == 128);
        Reject<ArgumentException>("invalid id character", delegate { Item("a b", 1, 0, 0, 0, 0); });
        Reject<ArgumentException>("excluded item", delegate { Item("x_AnOmAlY_y", 1, 0, 0, 0, 0); });
        Reject<ArgumentException>("excluded site", delegate { new DelegatedWarehouseInventoryModel("AnOmAlY", new WarehouseItemSnapshot[] { food }); });
        string[] supportedIds = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string id in supportedIds)
            Check("supported identifier " + id, Item(id, 1, 0, 0, 0, 0).ItemId == id);
        Reject<ArgumentOutOfRangeException>("capacity zero", delegate { Item("a", 0, 0, 0, 0, 0); });
        Reject<ArgumentOutOfRangeException>("negative quantity", delegate { Item("a", 1, -1, 0, 0, 0); });
        Reject<ArgumentOutOfRangeException>("quantity over capacity", delegate { Item("a", 1, 2, 0, 0, 0); });
        Reject<ArgumentOutOfRangeException>("negative safety", delegate { Item("a", 1, 0, -1, 0, 0); });
        Reject<ArgumentOutOfRangeException>("safety over capacity", delegate { Item("a", 1, 0, 2, 0, 0); });
        Reject<ArgumentOutOfRangeException>("negative pending", delegate { Item("a", 1, 0, 0, -1, 0); });
        Reject<ArgumentOutOfRangeException>("pending over capacity", delegate { Item("a", 1, 1, 0, 1, 0); });
        Reject<ArgumentOutOfRangeException>("negative quality", delegate { Item("a", 1, 0, 0, 0, -1); });
        Reject<ArgumentOutOfRangeException>("high quality", delegate { Item("a", 1, 0, 0, 0, 10001); });
        Reject<ArgumentNullException>("null rates", delegate { new WarehouseItemSnapshot("a", 1, 0, 0, 0, 0, null); });
        Reject<ArgumentException>("null rate", delegate { new WarehouseItemSnapshot("a", 1, 0, 0, 0, 0, new WarehouseSeasonRate[] { null }); });
        Reject<ArgumentException>("missing rates", delegate { new WarehouseItemSnapshot("a", 1, 0, 0, 0, 0, new WarehouseSeasonRate[] { rates[0] }); });
        Reject<ArgumentException>("duplicate rates", delegate { new WarehouseItemSnapshot("a", 1, 0, 0, 0, 0, new WarehouseSeasonRate[] { rates[0], rates[0], rates[2], rates[3] }); });
        Reject<ArgumentNullException>("null inventory", delegate { new DelegatedWarehouseInventoryModel("site", null); });
        Reject<ArgumentException>("empty inventory", delegate { new DelegatedWarehouseInventoryModel("site", new WarehouseItemSnapshot[0]); });
        Reject<ArgumentException>("null inventory item", delegate { new DelegatedWarehouseInventoryModel("site", new WarehouseItemSnapshot[] { null }); });
        Reject<ArgumentException>("duplicate inventory item", delegate { new DelegatedWarehouseInventoryModel("site", new WarehouseItemSnapshot[] { food, food }); });

        string xml = model.ToXml();
        DelegatedWarehouseInventoryModel restored = DelegatedWarehouseInventoryModel.FromXml(xml);
        Check("round trip exact XML", restored.ToXml() == xml);
        Check("round trip all fields via exact XML", restored.SiteId == model.SiteId && restored.Items.Count == 2 && restored.Items[0].Quantity == 40 && restored.Items[1].PendingSupply == 2);
        Check("independent digest", model.ComputeDigest() == Hash(xml));
        Check("round trip digest", restored.ComputeDigest() == model.ComputeDigest() && restored.VerifyDigest(model.ComputeDigest()));
        Check("different digest", !model.VerifyDigest(new string('0', 64)));
        Reject<ArgumentNullException>("null digest", delegate { model.VerifyDigest(null); });
        Reject<ArgumentException>("short digest", delegate { model.VerifyDigest("bad"); });
        Reject<ArgumentException>("uppercase digest", delegate { model.VerifyDigest(new string('A', 64)); });
        Reject<ArgumentException>("nonhex digest", delegate { model.VerifyDigest(new string('z', 64)); });
        Reject<ArgumentNullException>("null xml", delegate { DelegatedWarehouseInventoryModel.FromXml(null); });
        Reject<ArgumentException>("empty xml", delegate { DelegatedWarehouseInventoryModel.FromXml(""); });
        Reject<ArgumentException>("oversize xml", delegate { DelegatedWarehouseInventoryModel.FromXml(new string(' ', 4000001)); });
        Reject<XmlException>("DTD injection", delegate { DelegatedWarehouseInventoryModel.FromXml("<!DOCTYPE warehouse [<!ENTITY x 'site'>]>" + xml.Replace("Site_1", "&x;")); });
        RejectMutation("unknown root attribute", xml, "<warehouse ", "<warehouse extra=\"x\" ");
        RejectMutation("unknown item attribute", xml, "id=\"Food\"", "id=\"Food\" extra=\"x\"");
        RejectMutation("missing item attribute", xml, " quality=\"9000\"", "");
        RejectMutation("unknown rate attribute", xml, "season=\"Spring\"", "season=\"Spring\" extra=\"x\"");
        RejectMutation("noncanonical number", xml, "quantity=\"40\"", "quantity=\"040\"");
        RejectMutation("out of range quantity", xml, "quantity=\"40\"", "quantity=\"101\"");
        RejectMutation("out of range rate", xml, "spoilage=\"100\"", "spoilage=\"10001\"");
        RejectMutation("duplicate season", xml, "season=\"Spring\"", "season=\"Summer\"");
        RejectMutation("numeric season", xml, "season=\"Spring\"", "season=\"0\"");
        RejectMutation("unknown element", xml, "<rate ", "<bad ");
        RejectMutation("extra element", xml, "</warehouse>", "<extra /></warehouse>");
        RejectMutation("rate child", xml, "season=\"Spring\" spoilage=\"100\" degradation=\"200\" />", "season=\"Spring\" spoilage=\"100\" degradation=\"200\"><x /></rate>");
        RejectMutation("excluded xml id", xml, "id=\"Food\"", "id=\"Anomaly\"");
        RejectMutation("duplicate item element", xml, "id=\"Medicine\"", "id=\"Food\"");
        string validChange = xml.Replace("quantity=\"40\"", "quantity=\"41\"");
        DelegatedWarehouseInventoryModel changed = DelegatedWarehouseInventoryModel.FromXml(validChange);
        Check("valid alteration rejected by old digest", !changed.VerifyDigest(model.ComputeDigest()));
        Check("unkeyed digest accepts valid alteration", changed.VerifyDigest(Hash(validChange)));

        Console.WriteLine("Batch 178b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
