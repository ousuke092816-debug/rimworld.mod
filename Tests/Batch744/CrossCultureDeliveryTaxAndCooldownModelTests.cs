using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.World;

internal static class CrossCultureDeliveryTaxAndCooldownModelTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }
    private static DeliveryOrder Order(string id, string origin, string destination, int value, int season, int goodwill, int issued, int delivered)
    { return new DeliveryOrder(id, origin, destination, value, season, goodwill, issued, delivered); }
    private static CrossCultureDeliveryTaxAndCooldownModel Model(DeliveryOrder[] orders)
    { return new CrossCultureDeliveryTaxAndCooldownModel(new string[0], orders); }
    private static void Main()
    {
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        int[] payments235 = { 293, 289, 286, 305 };
        int[] payments420 = { 525, 516, 512, 546 };
        for (int i = 0; i < 4; i++)
        {
            DeliveryOrder a = Order("a", cultures[0], cultures[1], 235, i, 0, 0, -1);
            DeliveryOrder b = Order("b", cultures[1], cultures[2], 420, i, 100, 0, -1);
            Check(a.Payment == payments235[i], "235 payment " + i);
            Check(b.Payment == payments420[i], "420 payment " + i);
            Check(a.Tax == 24 && a.Shipping == 5 && a.Cost == 264 && a.Profit == payments235[i] - 264, "235 costs " + i);
            Check(b.Tax == 32 && b.Shipping == 9 && b.Cost == 461 && b.Profit == payments420[i] - 461, "420 costs " + i);
        }
        for (int i = 0; i < cultures.Length; i++)
            Check(Order("x", cultures[i], cultures[(i + 1) % cultures.Length], 235, 0, -100, 0, -1).Tax == 24, "culture " + i);
        Check(Order("x", "Forge", "Skymark", 235, 0, 4, 0, -1).Tax == 24, "goodwill rounding");
        Check(Order("x", "Forge", "Skymark", 235, 0, 100, 0, -1).Tax == 18, "maximum goodwill");
        Throws<ArgumentException>(delegate { Order("", "Forge", "Skymark", 235, 0, 0, 0, -1); }, "empty id");
        Throws<ArgumentException>(delegate { Order(" x", "Forge", "Skymark", 235, 0, 0, 0, -1); }, "trim id");
        Throws<ArgumentException>(delegate { Order(new string('x', 101), "Forge", "Skymark", 235, 0, 0, 0, -1); }, "long id");
        Throws<ArgumentNullException>(delegate { Order("x", null, "Skymark", 235, 0, 0, 0, -1); }, "null culture");
        Throws<ArgumentException>(delegate { Order("x", "forge", "Skymark", 235, 0, 0, 0, -1); }, "unknown culture");
        Throws<ArgumentException>(delegate { Order("x", "Forge", "Forge", 235, 0, 0, 0, -1); }, "same culture");
        Throws<ArgumentOutOfRangeException>(delegate { Order("x", "Forge", "Skymark", 236, 0, 0, 0, -1); }, "value");
        Throws<ArgumentOutOfRangeException>(delegate { Order("x", "Forge", "Skymark", 235, 4, 0, 0, -1); }, "season");
        Throws<ArgumentOutOfRangeException>(delegate { Order("x", "Forge", "Skymark", 235, 0, -101, 0, -1); }, "goodwill low");
        Throws<ArgumentOutOfRangeException>(delegate { Order("x", "Forge", "Skymark", 235, 0, 101, 0, -1); }, "goodwill high");
        Throws<ArgumentOutOfRangeException>(delegate { Order("x", "Forge", "Skymark", 235, 0, 0, -1, -1); }, "issued low");
        Throws<ArgumentOutOfRangeException>(delegate { Order("x", "Forge", "Skymark", 235, 0, 0, Int32.MaxValue - 5, -1); }, "issued high");
        Throws<ArgumentOutOfRangeException>(delegate { Order("x", "Forge", "Skymark", 235, 0, 0, 1, 1); }, "arrival same day");
        Throws<ArgumentOutOfRangeException>(delegate { Order("x", "Forge", "Skymark", 235, 0, 0, 0, Int32.MaxValue - 4); }, "arrival high");
        CrossCultureDeliveryTaxAndCooldownModel empty = Model(new DeliveryOrder[0]);
        Throws<ArgumentNullException>(delegate { new CrossCultureDeliveryTaxAndCooldownModel(null, new DeliveryOrder[0]); }, "null dlcs");
        Throws<ArgumentNullException>(delegate { new CrossCultureDeliveryTaxAndCooldownModel(new string[0], null); }, "null history");
        Throws<ArgumentException>(delegate { new CrossCultureDeliveryTaxAndCooldownModel(new string[] { "Anomaly" }, new DeliveryOrder[0]); }, "unsupported dlc");
        Throws<ArgumentException>(delegate { new CrossCultureDeliveryTaxAndCooldownModel(new string[] { "Royalty", "Royalty" }, new DeliveryOrder[0]); }, "duplicate dlc");
        Throws<ArgumentNullException>(delegate { Model(new DeliveryOrder[] { null }); }, "null order");
        DeliveryOrder old = Order("old", "Forge", "Skymark", 235, 0, 0, 0, 1);
        Throws<ArgumentException>(delegate { Model(new DeliveryOrder[] { old, old }); }, "duplicate id");
        Throws<ArgumentException>(delegate { Model(new DeliveryOrder[] { old, Order("next", "Forge", "Skymark", 235, 0, 0, 5, -1) }); }, "cooldown before boundary");
        Check(Model(new DeliveryOrder[] { Order("next", "Forge", "Skymark", 235, 0, 0, 6, -1), old }).Orders[0].Id == "old", "cooldown boundary and sort");
        CrossCultureDeliveryTaxAndCooldownModel issued = empty.Issue("a&b", "Forge", "Skymark", 235, 0, 0, 0, 293);
        Check(empty.Orders.Count == 0 && issued.Orders.Count == 1, "issue immutable");
        Throws<InvalidOperationException>(delegate { empty.Issue("x", "Forge", "Skymark", 235, 0, 0, 0, 292); }, "insufficient silver");
        Throws<ArgumentOutOfRangeException>(delegate { empty.Issue("x", "Forge", "Skymark", 235, 0, 0, 0, -1); }, "negative silver");
        Throws<ArgumentException>(delegate { issued.Issue("b", "Forge", "Skymark", 235, 0, 0, 10, 293); }, "pending blocks destination");
        Throws<InvalidOperationException>(delegate { issued.Deliver("a&b", "Forge", 1); }, "wrong arrival");
        Throws<ArgumentException>(delegate { issued.Deliver("missing", "Skymark", 1); }, "unknown delivery");
        CrossCultureDeliveryTaxAndCooldownModel delivered = issued.Deliver("a&b", "Skymark", 1);
        Check(issued.Orders[0].DeliveredDay == -1 && delivered.Orders[0].DeliveredDay == 1, "deliver immutable");
        Throws<InvalidOperationException>(delegate { delivered.Deliver("a&b", "Skymark", 2); }, "duplicate delivery");
        CrossCultureDeliveryTaxAndCooldownModel full = new CrossCultureDeliveryTaxAndCooldownModel(new string[] { "Royalty", "Odyssey", "Ideology", "Biotech" }, delivered.Orders);
        Check(full.Dlcs[0] == "Biotech" && full.Dlcs[3] == "Royalty", "dlc sort");
        string xml = full.ToXml();
        CrossCultureDeliveryTaxAndCooldownModel restored = CrossCultureDeliveryTaxAndCooldownModel.FromXml(xml);
        Check(restored.ToXml() == xml, "xml round trip");
        Check(restored.Orders[0].Id == "a&b" && restored.Orders[0].DeliveredDay == 1, "xml fields and escaping");
        Check(restored.Digest() == full.Digest() && full.Digest().Length == 64, "digest stable");
        Check(empty.Digest() != full.Digest(), "digest changes");
        Throws<XmlException>(delegate { CrossCultureDeliveryTaxAndCooldownModel.FromXml("<!DOCTYPE deliveryModel [<!ENTITY x 'x'>]><deliveryModel version='1' />"); }, "DTD prohibited");
        Throws<FormatException>(delegate { CrossCultureDeliveryTaxAndCooldownModel.FromXml("<deliveryModel version='2'/>"); }, "version");
        Throws<FormatException>(delegate { CrossCultureDeliveryTaxAndCooldownModel.FromXml("<deliveryModel version='1'><unknown/></deliveryModel>"); }, "unknown element");
        Throws<FormatException>(delegate { CrossCultureDeliveryTaxAndCooldownModel.FromXml("<deliveryModel version='1'><dlc name='Royalty' extra='x'/></deliveryModel>"); }, "extra attribute");
        Console.WriteLine("passed=" + passed + " failed=" + failed);
        if (failed != 0 || passed < 40) Environment.Exit(1);
    }
}
