using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Colony;

internal static class Batch137bSpecialtyLogisticsTests
{
    private static int passed, failed;
    private static void Check(string name, bool result)
    {
        if (result) passed++;
        else { failed++; Console.Error.WriteLine("FAIL: " + name); }
    }
    private static void Reject<T>(string name, Action action) where T : Exception
    {
        try { action(); failed++; Console.Error.WriteLine("FAIL: " + name + " accepted"); }
        catch (T) { passed++; }
        catch (Exception e) { failed++; Console.Error.WriteLine("FAIL: " + name + " threw " + e.GetType().Name); }
    }
    private static SpecialtyLogisticsModel Empty()
    {
        return new SpecialtyLogisticsModel(new SpecialtyItem[0], new SpecialtySite[0]);
    }
    private static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.Error.WriteLine("Unexpected: " + e); }
        Console.WriteLine("Batch 137b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
    private static void Run()
    {
        string excluded = new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' });
        Reject<ArgumentNullException>("null item id", delegate { new SpecialtyItem(null, 1); });
        Reject<ArgumentException>("empty item id", delegate { new SpecialtyItem("", 1); });
        Reject<ArgumentException>("whitespace id", delegate { new SpecialtyItem(" x", 1); });
        Reject<ArgumentException>("long id", delegate { new SpecialtyItem(new string('x', 129), 1); });
        Check("maximum id", new SpecialtyItem(new string('x', 128), 0).Quantity == 0);
        Reject<XmlException>("invalid XML character", delegate { new SpecialtyItem("a\u0001", 1); });
        Reject<ArgumentException>("excluded identifier", delegate { new SpecialtySite("pre" + excluded.ToLowerInvariant(), SpecialtyKind.Farming); });
        Reject<ArgumentOutOfRangeException>("negative quantity", delegate { new SpecialtyItem("RawRice", -1); });
        Reject<ArgumentOutOfRangeException>("invalid specialty", delegate { new SpecialtySite("a", (SpecialtyKind)5); });
        Reject<ArgumentOutOfRangeException>("invalid output table", delegate { SpecialtyLogisticsModel.OutputTable((SpecialtyKind)(-1)); });
        Reject<ArgumentNullException>("null inventory", delegate { new SpecialtyLogisticsModel(null, new SpecialtySite[0]); });
        Reject<ArgumentNullException>("null sites", delegate { new SpecialtyLogisticsModel(new SpecialtyItem[0], null); });
        Reject<ArgumentException>("null inventory entry", delegate { new SpecialtyLogisticsModel(new SpecialtyItem[] { null }, new SpecialtySite[0]); });
        Reject<ArgumentException>("null site entry", delegate { new SpecialtyLogisticsModel(new SpecialtyItem[0], new SpecialtySite[] { null }); });
        Reject<ArgumentException>("unsupported inventory", delegate { new SpecialtyLogisticsModel(new SpecialtyItem[] { new SpecialtyItem("Steel", 1) }, new SpecialtySite[0]); });
        Reject<ArgumentException>("duplicate inventory", delegate { new SpecialtyLogisticsModel(new SpecialtyItem[] { new SpecialtyItem("RawRice", 1), new SpecialtyItem("RawRice", 2) }, new SpecialtySite[0]); });
        Reject<ArgumentException>("duplicate sites", delegate { new SpecialtyLogisticsModel(new SpecialtyItem[0], new SpecialtySite[] { new SpecialtySite("s", SpecialtyKind.Mining), new SpecialtySite("s", SpecialtyKind.Farming) }); });
        string[] foods = { "Pemmican", "MealSurvivalPack", "MealSimple", "MealFine", "RawRice", "RawCorn", "RawPotatoes", "RawBerries" };
        List<SpecialtyItem> inventory = new List<SpecialtyItem>();
        foreach (string food in foods) inventory.Add(new SpecialtyItem(food, 100));
        SpecialtySite[] sites = { new SpecialtySite("farm", SpecialtyKind.Farming), new SpecialtySite("mine", SpecialtyKind.Mining), new SpecialtySite("forge", SpecialtyKind.Forging), new SpecialtySite("trade", SpecialtyKind.Trading), new SpecialtySite("med", SpecialtyKind.Medical) };
        SpecialtyLogisticsModel original = new SpecialtyLogisticsModel(inventory, sites);
        SpecialtyLogisticsModel state = original;
        for (int i = 0; i < foods.Length; i++)
        {
            state = state.Dispatch("food" + i, "farm", foods[i], 1, i);
            Check("supported food " + foods[i], state.HomeFood(foods[i]) == 99);
        }
        Check("source unchanged", original.EventCount == 0 && original.HomeFood("Pemmican") == 100 && original.SiteFood("farm") == 0);
        Check("dispatch total", state.SiteFood("farm") == 8 && state.EventCount == 8);
        Check("repeated key idempotent", Object.ReferenceEquals(state, state.Dispatch("food7", "farm", "RawBerries", 1, 7)));
        Reject<InvalidOperationException>("conflicting duplicate", delegate { state.Dispatch("food7", "farm", "RawBerries", 2, 7); });
        Reject<InvalidOperationException>("duplicate kind", delegate { state.Consume("food7", "farm", 1, 7); });
        Reject<ArgumentNullException>("null key", delegate { state.Produce(null, "farm", 8); });
        Reject<ArgumentException>("empty key", delegate { state.Produce("", "farm", 8); });
        Reject<ArgumentException>("unknown site", delegate { state.Produce("p", "missing", 8); });
        Reject<ArgumentException>("unsupported dispatch", delegate { state.Dispatch("p", "farm", "Steel", 1, 8); });
        Reject<ArgumentOutOfRangeException>("zero dispatch", delegate { state.Dispatch("p", "farm", "RawRice", 0, 8); });
        Reject<ArgumentOutOfRangeException>("dispatch above limit", delegate { state.Dispatch("p", "farm", "RawRice", 51, 8); });
        Reject<ArgumentOutOfRangeException>("negative tick", delegate { state.Produce("p", "farm", -1); });
        Reject<InvalidOperationException>("past tick", delegate { state.Produce("p", "farm", 6); });
        Reject<InvalidOperationException>("insufficient food", delegate { state.Dispatch("p", "farm", "RawRice", 50, 8).Dispatch("q", "farm", "RawRice", 50, 8); });
        Reject<ArgumentOutOfRangeException>("zero consume", delegate { state.Consume("p", "farm", 0, 8); });
        Reject<InvalidOperationException>("over consume", delegate { state.Consume("p", "farm", 9, 8); });
        state = state.Dispatch("max", "mine", "RawRice", 50, 8);
        Check("maximum dispatch", state.HomeFood("RawRice") == 49 && state.SiteFood("mine") == 50);
        state = state.Consume("eat", "mine", 50, 8);
        Check("consume exact stock", state.SiteFood("mine") == 0);
        string[][] outputIds = { new string[] { "RawRice", "Pemmican" }, new string[] { "Steel", "ComponentIndustrial" }, new string[] { "Steel", "Plasteel" }, new string[] { "Silver", "Gold" }, new string[] { "MedicineHerbal", "MedicineIndustrial" } };
        long[][] quantities = { new long[] { 75, 35 }, new long[] { 90, 2 }, new long[] { 60, 20 }, new long[] { 320, 10 }, new long[] { 12, 3 } };
        for (int i = 0; i < sites.Length; i++)
        {
            IList<SpecialtyItem> table = SpecialtyLogisticsModel.OutputTable(sites[i].Specialty);
            Check("table size " + i, table.Count == 2);
            for (int j = 0; j < 2; j++) Check("table entry " + i + "/" + j, table[j].Id == outputIds[i][j] && table[j].Quantity == quantities[i][j]);
            state = state.Produce("production" + i, sites[i].Id, 10);
        }
        Check("farming output", state.Produced("RawRice") == 75 && state.Produced("Pemmican") == 35);
        Check("combined steel", state.Produced("Steel") == 150 && state.Produced("ComponentIndustrial") == 2 && state.Produced("Plasteel") == 20);
        Check("trade output", state.Produced("Silver") == 320 && state.Produced("Gold") == 10);
        Check("medical output", state.Produced("MedicineHerbal") == 12 && state.Produced("MedicineIndustrial") == 3);
        Reject<InvalidOperationException>("cooldown just before boundary", delegate { state.Produce("again", "farm", 180009); });
        state = state.Produce("again", "farm", 180010);
        Check("cooldown exact boundary", state.Produced("RawRice") == 150 && state.Produced("Pemmican") == 70);
        Reject<ArgumentNullException>("null prices", delegate { state.EvaluateBalance(null); });
        Reject<ArgumentException>("null price", delegate { state.EvaluateBalance(new SpecialtyItem[] { null }); });
        Reject<ArgumentException>("duplicate price", delegate { state.EvaluateBalance(new SpecialtyItem[] { new SpecialtyItem("Steel", 1), new SpecialtyItem("Steel", 1) }); });
        Reject<ArgumentException>("missing prices", delegate { state.EvaluateBalance(new SpecialtyItem[0]); });
        List<SpecialtyItem> prices = new List<SpecialtyItem>();
        string[] priced = { "RawRice", "Pemmican", "Steel", "ComponentIndustrial", "Plasteel", "Silver", "Gold", "MedicineHerbal", "MedicineIndustrial", "MealSurvivalPack", "MealSimple", "MealFine", "RawCorn", "RawPotatoes", "RawBerries" };
        foreach (string id in priced) prices.Add(new SpecialtyItem(id, 1));
        SpecialtyBalance balance = state.EvaluateBalance(prices);
        Check("balance revenue", balance.Revenue == 737);
        Check("balance food cost", balance.FoodCost == 58);
        Check("balance net", balance.Net == 679);
        Reject<OverflowException>("price multiplication overflow", delegate { List<SpecialtyItem> expensive = new List<SpecialtyItem>(prices); expensive[0] = new SpecialtyItem("RawRice", Int64.MaxValue); state.EvaluateBalance(expensive); });
        string xml = state.Serialize();
        SpecialtyLogisticsModel restored = SpecialtyLogisticsModel.Deserialize(xml);
        Check("exact XML round trip", String.Equals(xml, restored.Serialize(), StringComparison.Ordinal));
        Check("restored events", restored.EventCount == state.EventCount);
        foreach (string food in foods) Check("restored home " + food, restored.HomeFood(food) == state.HomeFood(food));
        foreach (SpecialtySite site in sites) Check("restored site " + site.Id, restored.SiteFood(site.Id) == state.SiteFood(site.Id));
        foreach (string id in priced) Check("restored production " + id, restored.Produced(id) == state.Produced(id));
        Check("restored balance", restored.EvaluateBalance(prices).Net == balance.Net);
        Check("empty XML round trip", Empty().Serialize() == SpecialtyLogisticsModel.Deserialize(Empty().Serialize()).Serialize());
        Reject<ArgumentNullException>("null XML", delegate { SpecialtyLogisticsModel.Deserialize(null); });
        Reject<XmlException>("empty XML", delegate { SpecialtyLogisticsModel.Deserialize(""); });
        Reject<FormatException>("tampered quantity", delegate { SpecialtyLogisticsModel.Deserialize(xml.Replace("quantity=\"100\"", "quantity=\"101\"")); });
        Reject<FormatException>("tampered hash", delegate { SpecialtyLogisticsModel.Deserialize(xml.Replace("sha256=\"", "sha256=\"0")); });
        Reject<FormatException>("extra attribute", delegate { SpecialtyLogisticsModel.Deserialize(xml.Replace("<events>", "<events extra=\"1\">")); });
        Reject<FormatException>("extra element", delegate { SpecialtyLogisticsModel.Deserialize(xml.Replace("</events>", "<extra /></events>")); });
        Reject<FormatException>("duplicate event", delegate { int start = xml.IndexOf("<event ", StringComparison.Ordinal); int end = xml.IndexOf("/>", start, StringComparison.Ordinal) + 2; SpecialtyLogisticsModel.Deserialize(xml.Insert(end, xml.Substring(start, end - start))); });
        Reject<FormatException>("unknown version", delegate { SpecialtyLogisticsModel.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); });
        Reject<FormatException>("noncanonical whitespace", delegate { SpecialtyLogisticsModel.Deserialize(" " + xml); });
        Reject<XmlException>("DTD injection", delegate { SpecialtyLogisticsModel.Deserialize("<!DOCTYPE snapshot [<!ENTITY x 'bad'>]>" + xml); });
        Reject<XmlException>("external DTD", delegate { SpecialtyLogisticsModel.Deserialize("<!DOCTYPE snapshot SYSTEM 'file:///C:/nonexistent'>" + xml); });
    }
}
