using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class DistrictEconomyTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] EmptyDlcs = new string[0];
    private static readonly DistrictEconomyEvent[] EmptyEvents = new DistrictEconomyEvent[0];

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }

    private static void Reject(Action action, string label)
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + label); }
        catch (ArgumentException) { passed++; }
        catch (FormatException) { passed++; }
        catch (System.Xml.XmlException) { passed++; }
        catch (OverflowException) { passed++; }
    }

    private static DistrictEconomyEvent E(string id, DistrictAction action, int day, int city, DistrictMerchant merchant, int amount)
    {
        return new DistrictEconomyEvent(id, action, day, city, merchant, amount);
    }

    private static DistrictEconomyFlowModel Make(long silver, params DistrictEconomyEvent[] history)
    {
        return new DistrictEconomyFlowModel(silver, EmptyDlcs, history);
    }

    private static long SilverTotal(DistrictEconomyFlowModel model)
    {
        long total = model.PlayerSilver;
        foreach (DistrictCityEconomy city in model.Cities) total += city.CaravanSilver + city.BaseSilver;
        return total;
    }

    // Hash the actual altered XML with only its digest attribute removed.
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf(" sha256=\"", StringComparison.Ordinal);
        int end = xml.IndexOf('"', start + 9);
        string unsignedXml = xml.Remove(start, end - start + 1);
        string digest;
        using (SHA256 sha = SHA256.Create())
            digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(unsignedXml))).Replace("-", "").ToLowerInvariant();
        return unsignedXml.Insert(start, " sha256=\"" + digest + "\"");
    }

    private static void RejectMutation(string xml, string from, string to, string label)
    {
        Check(xml.Contains(from), "mutation fixture " + label);
        string changed = Rehash(xml.Replace(from, to));
        Reject(delegate { DistrictEconomyFlowXml.Deserialize(changed); }, "rehashed " + label);
    }

    private static void CatalogueAndTrade()
    {
        string[] names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] available = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selection = new List<string>();
            for (int bit = 0; bit < 4; bit++) if ((mask & (1 << bit)) != 0) selection.Add(available[bit]);
            DistrictEconomyFlowModel selected = new DistrictEconomyFlowModel(0, selection, EmptyEvents);
            string selectedXml = DistrictEconomyFlowXml.Serialize(selected);
            Check(selected.Dlcs.Count == selection.Count && DistrictEconomyFlowXml.Serialize(DistrictEconomyFlowXml.Deserialize(selectedXml)) == selectedXml, "dlc subset " + mask);
        }
        DistrictEconomyFlowModel empty = Make(100000);
        Check(empty.Cities.Count == 24 && empty.PlayerStock.Count == 24, "24 cities and goods");
        Check(empty.CurrentDay == 0 && empty.ActiveCity == -1 && empty.RemainingSlots == 0, "initial visit state");
        long initialTotal = SilverTotal(empty);
        for (int i = 0; i < 24; i++)
        {
            int tier = i % 4 + 1;
            DistrictCityEconomy c = empty.Cities[i];
            Check(c.CityId == "INH_City_" + names[i / 4] + "_Tier" + tier, "city id " + i);
            Check(c.Tier == tier && c.MerchantCount == (tier == 4 ? 2 : 1), "tier and merchants " + i);
            Check(c.CaravanStock == tier * 5 && c.CaravanSilver == tier * 1000, "caravan initial " + i);
            Check(c.BaseStock == (tier == 4 ? 20 : 0) && c.BaseSilver == (tier == 4 ? 4000 : 0), "base initial " + i);
            DistrictEconomyFlowModel visit = empty.Apply(E("visit", DistrictAction.Visit, 0, i, DistrictMerchant.Caravan, 0));
            Check(visit.ActiveCity == i && visit.RemainingSlots == tier && empty.Events.Count == 0, "visit " + i);
            DistrictEconomyFlowModel buy = visit.Apply(E("buy", DistrictAction.Buy, 0, i, DistrictMerchant.Caravan, 1));
            Check(buy.PlayerSilver == 100000 - (100 + tier * 25) && buy.PlayerStock[i] == 1 && buy.Cities[i].CaravanStock == tier * 5 - 1, "buy " + i);
            Check(SilverTotal(buy) == initialTotal, "conservation buy " + i);
            if (tier >= 2)
            {
                DistrictEconomyFlowModel sell = buy.Apply(E("sell", DistrictAction.Sell, 0, i, DistrictMerchant.Caravan, 1));
                Check(sell.PlayerSilver == 100000 - (100 + tier * 25) + (100 + tier * 25) / 2 && sell.PlayerStock[i] == 0, "sell loss " + i);
                Check(SilverTotal(sell) == initialTotal, "conservation sell " + i);
            }
            if (tier == 4)
            {
                DistrictEconomyFlowModel baseBuy = visit.Apply(E("base", DistrictAction.Buy, 0, i, DistrictMerchant.Base, 2));
                DistrictEconomyFlowModel baseSell = baseBuy.Apply(E("resell", DistrictAction.Sell, 0, i, DistrictMerchant.Base, 2));
                Check(baseBuy.Cities[i].BaseStock == 18 && baseBuy.Cities[i].CaravanStock == 20, "base stock separate " + i);
                Check(baseSell.PlayerSilver == 99800 && baseSell.Cities[i].BaseSilver == 4200 && SilverTotal(baseSell) == initialTotal, "base trade " + i);
            }
        }
        for (int amount = 5; amount <= 8; amount++)
        {
            DistrictEconomyFlowModel m = Make(10000, E("v", DistrictAction.Visit, 0, 3, DistrictMerchant.Caravan, 0), E("n", DistrictAction.Negotiate, 0, 3, DistrictMerchant.Caravan, amount));
            Check(m.PlayerSilver == 10000 - amount * 100 && m.Cities[0].Friendship == amount && m.Cities[3].Friendship == amount && m.Cities[4].Friendship == 0, "negotiation " + amount);
            Check(SilverTotal(m) == initialTotal - 90000, "negotiation conserves " + amount);
        }
        DistrictEconomyFlowModel restock = Make(10000, E("v0", DistrictAction.Visit, 0, 3, DistrictMerchant.Caravan, 0), E("b0", DistrictAction.Buy, 0, 3, DistrictMerchant.Caravan, 8), E("b1", DistrictAction.Buy, 0, 3, DistrictMerchant.Base, 8), E("v1", DistrictAction.Visit, 1, 3, DistrictMerchant.Caravan, 0), E("r1", DistrictAction.Restock, 1, 3, DistrictMerchant.Caravan, 0), E("v2", DistrictAction.Visit, 20, 3, DistrictMerchant.Caravan, 0), E("r2", DistrictAction.Restock, 20, 3, DistrictMerchant.Caravan, 0));
        Check(restock.Cities[3].CaravanStock == 20 && restock.Cities[3].BaseStock == 20 && restock.Cities[3].LastRestockDay == 20, "restock cap both merchants");
        Check(restock.RemainingSlots == 4 && SilverTotal(restock) == initialTotal - 90000, "restock consumes no slot or silver");
        DistrictEconomyFlowModel partial = Make(10000, E("v0", DistrictAction.Visit, 0, 3, DistrictMerchant.Caravan, 0), E("b", DistrictAction.Buy, 0, 3, DistrictMerchant.Base, 8), E("v1", DistrictAction.Visit, 1, 3, DistrictMerchant.Caravan, 0), E("r", DistrictAction.Restock, 1, 3, DistrictMerchant.Caravan, 0));
        Check(partial.Cities[3].BaseStock == 16 && partial.Cities[3].CaravanStock == 20, "partial elapsed-day restock");
    }

    private static void InvalidInputs()
    {
        Reject(delegate { Make(-1); }, "negative initial silver");
        Reject(delegate { Make(1000000001L); }, "large initial silver");
        Check(Make(0).PlayerSilver == 0 && Make(1000000000L).PlayerSilver == 1000000000L, "silver boundaries");
        Reject(delegate { new DistrictEconomyFlowModel(0, null, EmptyEvents); }, "null dlcs");
        Reject(delegate { new DistrictEconomyFlowModel(0, EmptyDlcs, null); }, "null history");
        Reject(delegate { new DistrictEconomyFlowModel(0, new string[] { null }, EmptyEvents); }, "null dlc");
        Reject(delegate { new DistrictEconomyFlowModel(0, new string[] { "" }, EmptyEvents); }, "empty dlc");
        Reject(delegate { new DistrictEconomyFlowModel(0, new string[] { "Royalty", "Royalty" }, EmptyEvents); }, "duplicate dlc");
        Reject(delegate { new DistrictEconomyFlowModel(0, new string[] { "anomaly" }, EmptyEvents); }, "unsupported dlc");
        Reject(delegate { new DistrictEconomyFlowModel(0, new string[] { "royalty" }, EmptyEvents); }, "incorrect dlc case");
        Reject(delegate { Make(0, new DistrictEconomyEvent[] { null }); }, "null event");
        Reject(delegate { E(null, DistrictAction.Visit, 0, 0, DistrictMerchant.Caravan, 0); }, "null id");
        Reject(delegate { E("", DistrictAction.Visit, 0, 0, DistrictMerchant.Caravan, 0); }, "empty id");
        Reject(delegate { E(new string('a', 81), DistrictAction.Visit, 0, 0, DistrictMerchant.Caravan, 0); }, "long id");
        Reject(delegate { E("bad id", DistrictAction.Visit, 0, 0, DistrictMerchant.Caravan, 0); }, "invalid id character");
        Reject(delegate { E("xANOMALYx", DistrictAction.Visit, 0, 0, DistrictMerchant.Caravan, 0); }, "unsupported id");
        Check(E(new string('a', 80), DistrictAction.Visit, 1000000, 23, DistrictMerchant.Base, 1000000).Day == 1000000, "event upper bounds");
        Reject(delegate { E("a", (DistrictAction)5, 0, 0, DistrictMerchant.Caravan, 0); }, "invalid action");
        Reject(delegate { E("a", DistrictAction.Visit, -1, 0, DistrictMerchant.Caravan, 0); }, "negative day");
        Reject(delegate { E("a", DistrictAction.Visit, 1000001, 0, DistrictMerchant.Caravan, 0); }, "large day");
        Reject(delegate { E("a", DistrictAction.Visit, 0, -1, DistrictMerchant.Caravan, 0); }, "negative city");
        Reject(delegate { E("a", DistrictAction.Visit, 0, 24, DistrictMerchant.Caravan, 0); }, "large city");
        Reject(delegate { E("a", DistrictAction.Visit, 0, 0, (DistrictMerchant)2, 0); }, "invalid merchant");
        Reject(delegate { E("a", DistrictAction.Visit, 0, 0, DistrictMerchant.Caravan, -1); }, "negative amount");
        Reject(delegate { E("a", DistrictAction.Visit, 0, 0, DistrictMerchant.Caravan, 1000001); }, "large amount");
        Reject(delegate { Make(0).Apply(null); }, "null apply");
        DistrictEconomyEvent v = E("v", DistrictAction.Visit, 0, 3, DistrictMerchant.Caravan, 0);
        Reject(delegate { Make(10000, v, v); }, "duplicate id");
        Reject(delegate { Make(10000, E("a", DistrictAction.Visit, 1, 0, DistrictMerchant.Caravan, 0), E("b", DistrictAction.Visit, 0, 0, DistrictMerchant.Caravan, 0)); }, "reverse time");
        Reject(delegate { Make(10000, E("a", DistrictAction.Visit, 0, 0, DistrictMerchant.Base, 0)); }, "base outside capital");
        Reject(delegate { Make(10000, E("a", DistrictAction.Visit, 0, 3, DistrictMerchant.Base, 0)); }, "base visit");
        Reject(delegate { Make(10000, E("a", DistrictAction.Visit, 0, 3, DistrictMerchant.Caravan, 1)); }, "visit amount");
        Reject(delegate { Make(10000, v, E("v2", DistrictAction.Visit, 0, 3, DistrictMerchant.Caravan, 0)); }, "second visit same day");
        Reject(delegate { Make(10000, E("b", DistrictAction.Buy, 0, 3, DistrictMerchant.Caravan, 1)); }, "buy without visit");
        Reject(delegate { Make(10000, v, E("b", DistrictAction.Buy, 0, 2, DistrictMerchant.Caravan, 1)); }, "wrong active city");
        Reject(delegate { Make(10000, E("v", DistrictAction.Visit, 0, 0, DistrictMerchant.Caravan, 0), E("b", DistrictAction.Buy, 0, 0, DistrictMerchant.Caravan, 1), E("b2", DistrictAction.Buy, 0, 0, DistrictMerchant.Caravan, 1)); }, "no slots");
        Reject(delegate { Make(10000, v, E("b", DistrictAction.Buy, 0, 3, DistrictMerchant.Caravan, 0)); }, "zero purchase");
        Reject(delegate { Make(10000, v, E("b", DistrictAction.Buy, 0, 3, DistrictMerchant.Caravan, 21)); }, "insufficient stock");
        Reject(delegate { Make(199, v, E("b", DistrictAction.Buy, 0, 3, DistrictMerchant.Caravan, 1)); }, "insufficient buyer funds");
        Reject(delegate { Make(10000, v, E("s", DistrictAction.Sell, 0, 3, DistrictMerchant.Caravan, 1)); }, "sell unowned goods");
        Reject(delegate { Make(10000, v, E("s", DistrictAction.Sell, 0, 3, DistrictMerchant.Caravan, 0)); }, "zero sale");
        Reject(delegate { Make(10000, v, E("r", DistrictAction.Restock, 0, 3, DistrictMerchant.Caravan, 0)); }, "restock day zero");
        Reject(delegate { Make(10000, E("v", DistrictAction.Visit, 1, 3, DistrictMerchant.Caravan, 0), E("r", DistrictAction.Restock, 1, 3, DistrictMerchant.Base, 0)); }, "base restock");
        Reject(delegate { Make(10000, E("v", DistrictAction.Visit, 1, 3, DistrictMerchant.Caravan, 0), E("r", DistrictAction.Restock, 1, 3, DistrictMerchant.Caravan, 1)); }, "restock amount");
        Reject(delegate { Make(10000, E("v", DistrictAction.Visit, 1, 3, DistrictMerchant.Caravan, 0), E("r", DistrictAction.Restock, 1, 3, DistrictMerchant.Caravan, 0), E("r2", DistrictAction.Restock, 1, 3, DistrictMerchant.Caravan, 0)); }, "duplicate restock");
        Reject(delegate { Make(10000, v, E("n", DistrictAction.Negotiate, 0, 3, DistrictMerchant.Caravan, 4)); }, "negotiation below range");
        Reject(delegate { Make(10000, v, E("n", DistrictAction.Negotiate, 0, 3, DistrictMerchant.Caravan, 9)); }, "negotiation above range");
        Reject(delegate { Make(499, v, E("n", DistrictAction.Negotiate, 0, 3, DistrictMerchant.Caravan, 5)); }, "negotiation funds");
        Reject(delegate { Make(10000, v, E("n", DistrictAction.Negotiate, 0, 3, DistrictMerchant.Base, 5)); }, "base negotiation");
        Reject(delegate { Make(10000, v, E("n", DistrictAction.Negotiate, 0, 3, DistrictMerchant.Caravan, 5), E("n2", DistrictAction.Negotiate, 0, 3, DistrictMerchant.Caravan, 5)); }, "repeated negotiation");
        List<DistrictEconomyEvent> relationship = new List<DistrictEconomyEvent>();
        for (int day = 0; day < 13; day++) { relationship.Add(E("v" + day, DistrictAction.Visit, day, 3, DistrictMerchant.Caravan, 0)); relationship.Add(E("n" + day, DistrictAction.Negotiate, day, 3, DistrictMerchant.Caravan, 8)); }
        Reject(delegate { new DistrictEconomyFlowModel(100000, EmptyDlcs, relationship); }, "friendship exceeds 100");
        relationship.RemoveAt(relationship.Count - 1);
        relationship.Add(E("n12", DistrictAction.Negotiate, 12, 3, DistrictMerchant.Caravan, 4 + 0));
        Reject(delegate { new DistrictEconomyFlowModel(100000, EmptyDlcs, relationship); }, "friendship increment minimum");
        relationship.RemoveRange(0, relationship.Count);
        for (int day = 0; day < 12; day++) { relationship.Add(E("v" + day, DistrictAction.Visit, day, 3, DistrictMerchant.Caravan, 0)); relationship.Add(E("n" + day, DistrictAction.Negotiate, day, 3, DistrictMerchant.Caravan, day < 10 ? 8 : 5)); }
        relationship.Add(E("v12", DistrictAction.Visit, 12, 3, DistrictMerchant.Caravan, 0));
        relationship.Add(E("n12", DistrictAction.Negotiate, 12, 3, DistrictMerchant.Caravan, 5));
        relationship.Add(E("v13", DistrictAction.Visit, 13, 3, DistrictMerchant.Caravan, 0));
        relationship.Add(E("n13", DistrictAction.Negotiate, 13, 3, DistrictMerchant.Caravan, 5));
        Check(new DistrictEconomyFlowModel(100000, EmptyDlcs, relationship).Cities[3].Friendship == 100, "friendship upper bound");
        List<DistrictEconomyEvent> trade = new List<DistrictEconomyEvent>();
        trade.Add(E("v0", DistrictAction.Visit, 0, 3, DistrictMerchant.Caravan, 0));
        trade.Add(E("b0", DistrictAction.Buy, 0, 3, DistrictMerchant.Base, 20));
        for (int day = 1; day <= 6; day++)
        {
            trade.Add(E("v" + day, DistrictAction.Visit, day, 3, DistrictMerchant.Caravan, 0));
            trade.Add(E("r" + day, DistrictAction.Restock, day, 3, DistrictMerchant.Caravan, 0));
            trade.Add(E("b" + day, DistrictAction.Buy, day, 3, DistrictMerchant.Base, 4));
        }
        DistrictEconomyFlowModel funded = new DistrictEconomyFlowModel(100000, EmptyDlcs, trade);
        Check(funded.PlayerStock[3] == 44 && funded.Cities[3].CaravanSilver == 4000, "merchant funds fixture");
        Reject(delegate { funded.Apply(E("s", DistrictAction.Sell, 6, 3, DistrictMerchant.Caravan, 41)); }, "insufficient merchant funds");
        DistrictEconomyFlowModel maxSale = funded.Apply(E("s", DistrictAction.Sell, 6, 3, DistrictMerchant.Caravan, 40));
        Check(maxSale.Cities[3].CaravanSilver == 0 && maxSale.PlayerStock[3] == 4 && SilverTotal(maxSale) == SilverTotal(funded), "exact merchant funds sale");
    }

    private static void XmlTests()
    {
        DistrictEconomyFlowModel source = new DistrictEconomyFlowModel(10000, new string[] { "Odyssey", "Biotech", "Royalty", "Ideology" }, new DistrictEconomyEvent[] { E("visit", DistrictAction.Visit, 1, 3, DistrictMerchant.Caravan, 0), E("buy", DistrictAction.Buy, 1, 3, DistrictMerchant.Base, 2), E("sell", DistrictAction.Sell, 1, 3, DistrictMerchant.Base, 1), E("negotiate", DistrictAction.Negotiate, 1, 3, DistrictMerchant.Caravan, 5), E("refill", DistrictAction.Restock, 1, 3, DistrictMerchant.Caravan, 0) });
        string xml = DistrictEconomyFlowXml.Serialize(source);
        DistrictEconomyFlowModel copy = DistrictEconomyFlowXml.Deserialize(xml);
        Check(DistrictEconomyFlowXml.Serialize(copy) == xml && copy.Digest == source.Digest, "exact XML round trip and digest");
        Check(copy.Dlcs.Count == 4 && copy.Dlcs[0] == "Royalty" && copy.Dlcs[3] == "Odyssey", "canonical dlc order");
        Check(copy.Events.Count == 5 && copy.PlayerSilver == source.PlayerSilver && copy.RemainingSlots == source.RemainingSlots && copy.ActiveCity == source.ActiveCity, "round trip replay state");
        for (int i = 0; i < 24; i++)
        {
            DistrictCityEconomy a = source.Cities[i]; DistrictCityEconomy b = copy.Cities[i];
            Check(a.CityId == b.CityId && a.Tier == b.Tier && a.CaravanStock == b.CaravanStock && a.BaseStock == b.BaseStock && a.CaravanSilver == b.CaravanSilver && a.BaseSilver == b.BaseSilver && a.Friendship == b.Friendship && a.LastRestockDay == b.LastRestockDay && source.PlayerStock[i] == copy.PlayerStock[i], "round trip every city field " + i);
        }
        for (int i = 0; i < source.Events.Count; i++)
        {
            DistrictEconomyEvent a = source.Events[i]; DistrictEconomyEvent b = copy.Events[i];
            Check(a.Id == b.Id && a.Action == b.Action && a.Day == b.Day && a.City == b.City && a.Merchant == b.Merchant && a.Amount == b.Amount, "round trip event fields " + i);
        }
        Reject(delegate { DistrictEconomyFlowXml.Deserialize(null); }, "null XML");
        Reject(delegate { DistrictEconomyFlowXml.Deserialize(""); }, "empty XML");
        Reject(delegate { DistrictEconomyFlowXml.Serialize(null); }, "null model XML");
        Reject(delegate { DistrictEconomyFlowXml.Deserialize(xml.Replace("initialSilver=\"10000\"", "initialSilver=\"10001\"")); }, "digest mismatch");
        RejectMutation(xml, "version=\"1\"", "version=\"2\"", "version");
        RejectMutation(xml, "initialSilver=\"10000\"", "initialSilver=\"1000000001\"", "silver out of range");
        RejectMutation(xml, "initialSilver=\"10000\"", "initialSilver=\"010000\"", "noncanonical number");
        RejectMutation(xml, "<districtEconomy ", "<districtEconomy extra=\"x\" ", "extra root attribute");
        RejectMutation(xml, "name=\"Royalty\"", "name=\"anomaly\"", "unsupported dlc");
        RejectMutation(xml, "name=\"Odyssey\"", "name=\"Royalty\"", "duplicate dlc");
        RejectMutation(xml, "<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\" extra=\"x\" />", "extra dlc attribute");
        RejectMutation(xml, "<dlc name=\"Royalty\" />", "<dlc />", "missing dlc name");
        RejectMutation(xml, "id=\"buy\"", "id=\"visit\"", "duplicate event id");
        RejectMutation(xml, "id=\"buy\"", "id=\"\"", "empty event id");
        RejectMutation(xml, "action=\"Buy\"", "action=\"Unknown\"", "unknown action");
        RejectMutation(xml, "action=\"Buy\"", "action=\"1\"", "numeric action spelling");
        RejectMutation(xml, "city=\"3\"", "city=\"24\"", "city bounds");
        RejectMutation(xml, "merchant=\"Base\"", "merchant=\"Unknown\"", "unknown merchant");
        RejectMutation(xml, "amount=\"2\"", "amount=\"21\"", "stock overflow");
        RejectMutation(xml, "id=\"buy\"", "id=\"buy\" extra=\"x\"", "extra event attribute");
        RejectMutation(xml, "id=\"buy\"", "id=\"buy\" id2=\"buy\"", "additional event field");
        RejectMutation(xml, "amount=\"2\"", "", "missing event amount");
        RejectMutation(xml, "<event id=\"buy\"", "<unknown id=\"buy\"", "unknown element");
        RejectMutation(xml, "<event id=\"buy\"", "<event><nested /></event><event id=\"buy\"", "injected element");
        RejectMutation(xml, "<dlc name=\"Royalty\" />", "<!-- injected --><dlc name=\"Royalty\" />", "comment");
        Reject(delegate { DistrictEconomyFlowXml.Deserialize("<!DOCTYPE districtEconomy [<!ENTITY x 'bad'>]>" + xml); }, "DTD injection");
        Reject(delegate { DistrictEconomyFlowXml.Deserialize("<!DOCTYPE districtEconomy SYSTEM 'file:///C:/nonexistent'>" + xml); }, "external DTD");
    }

    public static int Main()
    {
        try { CatalogueAndTrade(); InvalidInputs(); XmlTests(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Batch 148b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
