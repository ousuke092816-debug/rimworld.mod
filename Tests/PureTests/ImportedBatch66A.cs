using System;
using System.Collections.Generic;
using System.Diagnostics;
using Inheritance.Core;

namespace Inheritance.PureTests.Imported
{
public static class CultureSupplyChainTests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch66A", delegate { Inheritance.PureTests.PureAssert.AreEqual(0, RunIsolated()); }); }

    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action, string message) { bool failed = false; try { action(); } catch (Exception) { failed = true; } Check(failed, message); }
    private static Dictionary<string, long> Map(params object[] values)
    { Dictionary<string, long> d = new Dictionary<string, long>(StringComparer.Ordinal); for (int i = 0; i < values.Length; i += 2) d.Add((string)values[i], Convert.ToInt64(values[i + 1])); return d; }
    private static long Get(IDictionary<string, long> d, string key) { long v; return d.TryGetValue(key, out v) ? v : 0; }
    private static CultureSupplyRecipe Recipe(string output, long yield, params CultureSupplyInput[] inputs) { return new CultureSupplyRecipe(output, "forge", yield, inputs); }
    private static CultureSupplyInput I(string name, long amount) { return new CultureSupplyInput(name, amount); }
    public static int RunIsolated()
    {
        Stopwatch timer = Stopwatch.StartNew();
        CultureSupplyChain standard = CultureSupplyChain.CreateStandard();
        IList<CultureContentItem> products = SixCultureContentCatalogue.CreateStandard60();
        Dictionary<string, CultureSupplyRecipe> lookup = new Dictionary<string, CultureSupplyRecipe>(StringComparer.Ordinal);
        foreach (CultureSupplyRecipe r in standard.Recipes) lookup.Add(r.Output, r);
        Dictionary<string, long> raw = Map(), plan = Map();
        foreach (CultureContentItem product in products)
        {
            Check(lookup.ContainsKey(product.DefName), "Catalogue product missing");
            CultureSupplyRecipe final = lookup[product.DefName]; Check(final.Culture == product.CultureKey && final.Yield == 1 && final.Inputs.Count == product.Costs.Count, "Product recipe");
            plan.Add(product.DefName, 1);
            for (int i = 0; i < product.Costs.Count; i++)
            {
                CultureSupplyInput input = final.Inputs[i]; MaterialCostEntry cost = product.Costs[i]; CultureSupplyRecipe middle = lookup[input.Item];
                Check(input.Quantity == cost.Count && middle.Culture == product.CultureKey && middle.Yield == 1 && middle.Inputs.Count == 1 && middle.Inputs[0].Item == cost.MaterialDefName && middle.Inputs[0].Quantity == 1, "Material path");
                plan[input.Item] = Get(plan, input.Item) + cost.Count; raw[cost.MaterialDefName] = Get(raw, cost.MaterialDefName) + cost.Count;
            }
        }
        CultureSupplyState initial = new CultureSupplyState(standard, 0, Map());
        CultureSupplyDayResult all = CultureSupplyChainAnalyzer.Advance(initial, raw, plan, Map());
        Check(all.Bottlenecks.Count == 0 && all.State.Day == 1, "All products feasible");
        foreach (CultureContentItem p in products) Check(Get(all.State.Stock, p.DefName) == 1 && Get(all.Produced, p.DefName) == 1, "Product made once");
        foreach (string r in standard.RawItems) Check(Get(all.State.Stock, r) == 0, "Exact material consumption");
        foreach (KeyValuePair<string, long> p in all.NetChange) Check(Get(all.State.Stock, p.Key) == Get(initial.Stock, p.Key) + p.Value, "Net accounting");
        CultureSupplyChain chain = new CultureSupplyChain(new string[] { "Ore", "Wood" }, new CultureSupplyRecipe[] { Recipe("Mid", 2, I("Ore", 3)), Recipe("Final", 1, I("Mid", 3), I("Wood", 2)), Recipe("Other", 1, I("Mid", 1)) });
        CultureSupplyState start = new CultureSupplyState(chain, 0, Map("Ore", 3, "Wood", 3));
        CultureSupplyDayResult d1 = CultureSupplyChainAnalyzer.Advance(start, Map("Ore", 3), Map("Mid", 2, "Final", 2, "Other", 2), Map("Final", 9));
        Check(d1.Bottlenecks.Count == 3, "Shortages include each limiting input and shared stock");
        Check(Get(d1.Produced, "Mid") == 4 && Get(d1.Produced, "Final") == 1 && Get(d1.Produced, "Other") == 1, "Whole batches and shared stock");
        Check(Get(d1.Exports, "Final") == 1 && Get(d1.State.Stock, "Final") == 0 && Get(d1.State.Stock, "Wood") == 1, "Capped export and remaining stock");
        Check(Get(start.Stock, "Ore") == 3 && start.Day == 0, "Input state immutable");
        CultureSupplyDayResult d2 = CultureSupplyChainAnalyzer.Advance(d1.State, Map("Ore", 3, "Wood", 1), Map("Mid", 1, "Final", 1), Map());
        Check(d2.State.Day == 2 && Get(d2.State.Stock, "Mid") == 2 && Get(d2.State.Stock, "Final") == 0 && d2.Bottlenecks.Count == 1, "Multi-day shortage");
        string xml = CultureSupplyChainXmlCodec.Write(d1.State); CultureSupplyState reloaded = CultureSupplyChainXmlCodec.Read(xml);
        Check(CultureSupplyChainXmlCodec.Write(reloaded) == xml && CultureSupplyChainXmlCodec.StateDigest(reloaded).Length == 64, "XML and digest round trip");
        CultureSupplyDayResult continued = CultureSupplyChainAnalyzer.Advance(reloaded, Map("Ore", 3, "Wood", 1), Map("Mid", 1, "Final", 1), Map());
        Check(CultureSupplyChainXmlCodec.Write(continued.State) == CultureSupplyChainXmlCodec.Write(d2.State), "Deterministic continuation");
        Reject(delegate { CultureSupplyChainXmlCodec.Read(xml.Replace("day=\"1\"", "day=\"2\"")); }, "Tampered state");
        Reject(delegate { CultureSupplyChainXmlCodec.Read(xml.Replace("digest=\"", "digest=\"0")); }, "Tampered digest");
        Reject(delegate { CultureSupplyChainXmlCodec.Read(xml.Replace("<Stock>", "<Stock extra=\"x\">")); }, "Unknown attribute");
        Reject(delegate { CultureSupplyChainXmlCodec.Read(xml + " "); }, "Noncanonical XML");
        Reject(delegate { CultureSupplyChainXmlCodec.Read("<!DOCTYPE x [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml); }, "DTD prohibited");
        Reject(delegate { new CultureSupplyChain(new string[] { "Raw" }, new CultureSupplyRecipe[] { Recipe("A", 1, I("Missing", 1)) }); }, "Missing upstream");
        Reject(delegate { new CultureSupplyChain(new string[] { "Raw" }, new CultureSupplyRecipe[] { Recipe("A", 1, I("B", 1)), Recipe("B", 1, I("A", 1)) }); }, "Cycle");
        Reject(delegate { new CultureSupplyChain(new string[] { "Raw" }, new CultureSupplyRecipe[] { Recipe("A", 0, I("Raw", 1)) }); }, "Zero yield");
        Reject(delegate { new CultureSupplyChain(new string[] { "Raw" }, new CultureSupplyRecipe[] { Recipe("A", -1, I("Raw", 1)) }); }, "Negative yield");
        Reject(delegate { new CultureSupplyChain(new string[] { "Raw" }, new CultureSupplyRecipe[] { Recipe("A", 1, I("Raw", 0)) }); }, "Zero input");
        Reject(delegate { new CultureSupplyChain(new string[] { "Raw" }, new CultureSupplyRecipe[] { Recipe("A", 1, I("Raw", 1), I("Raw", 1)) }); }, "Duplicate input");
        Reject(delegate { CultureSupplyChainAnalyzer.Advance(start, Map("Final", 1), Map(), Map()); }, "Nonraw inflow");
        Reject(delegate { CultureSupplyChainAnalyzer.Advance(start, Map(), Map("Ore", 1), Map()); }, "Invalid batch target");
        Reject(delegate { CultureSupplyChainAnalyzer.Advance(start, Map(), Map("Mid", -1), Map()); }, "Negative batch");
        Reject(delegate { CultureSupplyChainAnalyzer.Advance(start, Map("Ore", Int64.MaxValue), Map(), Map()); }, "Overflow");
        Check(Get(start.Stock, "Ore") == 3, "Failure atomic");
        timer.Stop(); Console.WriteLine("Batch 66A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms");
        if (timer.ElapsedMilliseconds >= 500) throw new Exception("Test time exceeded 500 ms");
        return 0;
    }
}

}
