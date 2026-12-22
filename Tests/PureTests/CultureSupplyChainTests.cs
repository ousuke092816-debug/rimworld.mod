using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class CultureSupplyChainTests
    {
        private static readonly CultureSupplyChain Standard = CultureSupplyChain.CreateStandard();
        private static readonly IList<CultureContentItem> Products = SixCultureContentCatalogue.CreateStandard60();

        private static Dictionary<string, long> Map(params object[] entries)
        {
            Dictionary<string, long> result = new Dictionary<string, long>(StringComparer.Ordinal);
            for (int i = 0; i < entries.Length; i += 2) result.Add((string)entries[i], Convert.ToInt64(entries[i + 1], CultureInfo.InvariantCulture));
            return result;
        }
        private static long Get(IDictionary<string, long> values, string key)
        { long value; return values.TryGetValue(key, out value) ? value : 0; }
        private static CultureSupplyInput Input(string item, long count) { return new CultureSupplyInput(item, count); }
        private static CultureSupplyRecipe Recipe(string item, long yield, params CultureSupplyInput[] inputs)
        { return new CultureSupplyRecipe(item, "forge", yield, inputs); }
        private static CultureSupplyChain SmallChain()
        {
            return new CultureSupplyChain(new string[] { "Ore", "Wood" }, new CultureSupplyRecipe[] {
                Recipe("Other", 1, Input("Mid", 1)), Recipe("Final", 1, Input("Mid", 3), Input("Wood", 2)), Recipe("Mid", 2, Input("Ore", 3)) });
        }
        private static void Account(CultureSupplyState before, IDictionary<string, long> inflows, CultureSupplyDayResult result)
        {
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (string key in before.Stock.Keys) keys.Add(key);
            foreach (string key in inflows.Keys) keys.Add(key);
            foreach (string key in result.State.Stock.Keys) keys.Add(key);
            foreach (string key in result.Produced.Keys) keys.Add(key);
            foreach (string key in result.Consumed.Keys) keys.Add(key);
            foreach (string key in result.Exports.Keys) keys.Add(key);
            foreach (string key in result.NetChange.Keys) keys.Add(key);
            foreach (string key in keys)
            {
                long delta = Get(inflows, key) + Get(result.Produced, key) - Get(result.Consumed, key) - Get(result.Exports, key);
                PureAssert.AreEqual(delta, Get(result.NetChange, key));
                PureAssert.AreEqual(Get(before.Stock, key) + delta, Get(result.State.Stock, key));
                PureAssert.IsTrue(Get(result.State.Stock, key) >= 0);
            }
        }
        private static CultureSupplyRecipe Find(string output)
        {
            foreach (CultureSupplyRecipe recipe in Standard.Recipes) if (recipe.Output == output) return recipe;
            throw new Exception("Missing recipe " + output);
        }
        private static void ProductPath(CultureContentItem product, bool shortage)
        {
            CultureSupplyRecipe finished = Find(product.DefName);
            PureAssert.AreEqual(product.CultureKey, finished.Culture);
            PureAssert.AreEqual(1L, finished.Yield);
            PureAssert.AreEqual(product.Costs.Count, finished.Inputs.Count);
            Dictionary<string, long> raw = Map(), batches = Map();
            batches.Add(product.DefName, 1);
            for (int i = 0; i < product.Costs.Count; i++)
            {
                MaterialCostEntry cost = product.Costs[i];
                CultureSupplyInput input = finished.Inputs[i];
                CultureSupplyRecipe middle = Find(input.Item);
                PureAssert.AreEqual(cost.Count, (int)input.Quantity);
                PureAssert.AreEqual(product.CultureKey, middle.Culture);
                PureAssert.AreEqual(1L, middle.Yield);
                PureAssert.AreEqual(1, middle.Inputs.Count);
                PureAssert.AreEqual(cost.MaterialDefName, middle.Inputs[0].Item);
                PureAssert.AreEqual(1L, middle.Inputs[0].Quantity);
                long amount = cost.Count - (shortage && i == 0 ? 1 : 0);
                raw[cost.MaterialDefName] = Get(raw, cost.MaterialDefName) + amount;
                batches[input.Item] = Get(batches, input.Item) + cost.Count;
            }
            CultureSupplyState initial = new CultureSupplyState(Standard, 4, Map());
            CultureSupplyDayResult result = CultureSupplyChainAnalyzer.Advance(initial, raw, batches, Map());
            Account(initial, raw, result);
            PureAssert.AreEqual(5, result.State.Day);
            PureAssert.AreEqual(shortage ? 0L : 1L, Get(result.Produced, product.DefName));
            PureAssert.AreEqual(shortage ? 0L : 1L, Get(result.State.Stock, product.DefName));
            if (!shortage)
            {
                PureAssert.AreEqual(0, result.Bottlenecks.Count);
                foreach (KeyValuePair<string, long> p in raw) { PureAssert.AreEqual(p.Value, Get(result.Consumed, p.Key)); PureAssert.AreEqual(0L, Get(result.State.Stock, p.Key)); }
                foreach (CultureSupplyInput input in finished.Inputs) { PureAssert.AreEqual(input.Quantity, Get(result.Consumed, input.Item)); PureAssert.AreEqual(0L, Get(result.State.Stock, input.Item)); }
            }
            else
            {
                CultureSupplyInput first = finished.Inputs[0];
                bool found = false;
                foreach (CultureSupplyBottleneck b in result.Bottlenecks)
                    if (b.Output == product.DefName && b.Input == first.Item) { PureAssert.AreEqual(first.Quantity, b.Required); PureAssert.AreEqual(first.Quantity - 1, b.Available); found = true; }
                PureAssert.IsTrue(found);
            }
        }
        private static string Fixture(int day)
        { return CultureSupplyChainXmlCodec.Write(new CultureSupplyState(SmallChain(), day, Map("Ore", 9, "Wood", 4, "Final", 2))); }
        private static string Change(string xml, string path, string attribute, string value)
        {
            XmlDocument document = new XmlDocument(); document.LoadXml(xml);
            XmlElement element = (XmlElement)document.SelectSingleNode(path);
            PureAssert.IsNotNull(element); element.SetAttribute(attribute, value); return document.OuterXml;
        }
        private static void RejectXml(string xml)
        {
            try { CultureSupplyChainXmlCodec.Read(xml); }
            catch (FormatException) { return; }
            catch (ArgumentException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Tampered XML accepted");
        }
        public static void Register(TestSuiteRunner runner)
        {
            PureAssert.AreEqual(60, Products.Count);
            foreach (CultureContentItem item in Products)
            {
                CultureContentItem product = item;
                runner.Add("66B product exact " + product.DefName, delegate { ProductPath(product, false); });
                runner.Add("66B product shortage " + product.DefName, delegate { ProductPath(product, true); });
            }
            runner.Add("66B topological order and ordinal ties", delegate {
                CultureSupplyChain chain = new CultureSupplyChain(new string[] { "Z", "R" }, new CultureSupplyRecipe[] { Recipe("A", 1, Input("B", 1)), Recipe("C", 1, Input("R", 1)), Recipe("B", 1, Input("R", 1)) });
                PureAssert.AreEqual("R", chain.RawItems[0]); PureAssert.AreEqual("B", chain.Recipes[0].Output); PureAssert.AreEqual("A", chain.Recipes[1].Output); PureAssert.AreEqual("C", chain.Recipes[2].Output);
            });
            runner.Add("66B self cycle rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { new CultureSupplyChain(new string[] { "R" }, new CultureSupplyRecipe[] { Recipe("A", 1, Input("A", 1)) }); }); });
            runner.Add("66B three node cycle rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { new CultureSupplyChain(new string[] { "R" }, new CultureSupplyRecipe[] { Recipe("A", 1, Input("B", 1)), Recipe("B", 1, Input("C", 1)), Recipe("C", 1, Input("A", 1), Input("R", 1)) }); }); });
            runner.Add("66B disconnected cycle rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { new CultureSupplyChain(new string[] { "R" }, new CultureSupplyRecipe[] { Recipe("Good", 1, Input("R", 1)), Recipe("A", 1, Input("B", 1)), Recipe("B", 1, Input("A", 1)) }); }); });
            runner.Add("66B missing upstream rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { new CultureSupplyChain(new string[] { "R" }, new CultureSupplyRecipe[] { Recipe("A", 1, Input("Unknown", 1)) }); }); });
            runner.Add("66B duplicate inputs rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { new CultureSupplyChain(new string[] { "R" }, new CultureSupplyRecipe[] { Recipe("A", 1, Input("R", 1), Input("R", 1)) }); }); });
            runner.Add("66B duplicate outputs rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { new CultureSupplyChain(new string[] { "R" }, new CultureSupplyRecipe[] { Recipe("A", 1, Input("R", 1)), Recipe("A", 1, Input("R", 1)) }); }); });
            runner.Add("66B shared stock and multiple bottlenecks", delegate {
                CultureSupplyState start = new CultureSupplyState(SmallChain(), 0, Map("Ore", 3, "Wood", 3)); Dictionary<string, long> incoming = Map("Ore", 3);
                CultureSupplyDayResult result = CultureSupplyChainAnalyzer.Advance(start, incoming, Map("Mid", 2, "Final", 2, "Other", 2), Map("Final", 9));
                PureAssert.AreEqual(3, result.Bottlenecks.Count);
                PureAssert.AreEqual("Final", result.Bottlenecks[0].Output); PureAssert.AreEqual("Mid", result.Bottlenecks[0].Input); PureAssert.AreEqual(6L, result.Bottlenecks[0].Required); PureAssert.AreEqual(4L, result.Bottlenecks[0].Available);
                PureAssert.AreEqual("Wood", result.Bottlenecks[1].Input); PureAssert.AreEqual(4L, result.Bottlenecks[1].Required); PureAssert.AreEqual(3L, result.Bottlenecks[1].Available);
                PureAssert.AreEqual("Other", result.Bottlenecks[2].Output); PureAssert.AreEqual(1L, result.Bottlenecks[2].Available);
                PureAssert.AreEqual(4L, Get(result.Produced, "Mid")); PureAssert.AreEqual(1L, Get(result.Produced, "Final")); PureAssert.AreEqual(1L, Get(result.Produced, "Other")); PureAssert.AreEqual(1L, Get(result.Exports, "Final"));
                PureAssert.AreEqual(3L, Get(start.Stock, "Ore")); PureAssert.AreEqual(0, start.Day); Account(start, incoming, result);
            });
            foreach (long request in new long[] { 0, 1, 4, 5, 100, Int64.MaxValue })
            {
                long amount = request;
                runner.Add("66B export cap " + amount, delegate {
                    CultureSupplyState initial = new CultureSupplyState(SmallChain(), 2, Map("Ore", 4));
                    CultureSupplyDayResult result = CultureSupplyChainAnalyzer.Advance(initial, Map(), Map(), Map("Ore", amount));
                    long exported = Math.Min(4L, amount); PureAssert.AreEqual(exported, Get(result.Exports, "Ore")); PureAssert.AreEqual(4L - exported, Get(result.State.Stock, "Ore")); Account(initial, Map(), result);
                });
            }
            runner.Add("66B production precedes export", delegate {
                CultureSupplyState start = new CultureSupplyState(SmallChain(), 0, Map("Ore", 3));
                CultureSupplyDayResult result = CultureSupplyChainAnalyzer.Advance(start, Map(), Map("Mid", 1), Map("Ore", 99, "Mid", 99));
                PureAssert.AreEqual(0L, Get(result.Exports, "Ore")); PureAssert.AreEqual(2L, Get(result.Exports, "Mid")); Account(start, Map(), result);
            });
            runner.Add("66B overflow leaves original unchanged", delegate {
                CultureSupplyState start = new CultureSupplyState(SmallChain(), 0, Map("Ore", 1));
                PureAssert.Throws<OverflowException>(delegate { CultureSupplyChainAnalyzer.Advance(start, Map("Ore", Int64.MaxValue), Map(), Map()); });
                PureAssert.AreEqual(1L, Get(start.Stock, "Ore")); PureAssert.AreEqual(0, start.Day);
            });
            runner.Add("66B required quantity overflow", delegate { PureAssert.Throws<OverflowException>(delegate { CultureSupplyChainAnalyzer.Advance(new CultureSupplyState(SmallChain(), 0, Map()), Map(), Map("Mid", Int64.MaxValue), Map()); }); });
            runner.Add("66B day overflow", delegate { PureAssert.Throws<OverflowException>(delegate { CultureSupplyChainAnalyzer.Advance(new CultureSupplyState(SmallChain(), Int32.MaxValue, Map()), Map(), Map(), Map()); }); });
            runner.Add("66B rejects nonraw inflow", delegate { PureAssert.Throws<ArgumentException>(delegate { CultureSupplyChainAnalyzer.Advance(new CultureSupplyState(SmallChain(), 0, Map()), Map("Mid", 1), Map(), Map()); }); });
            runner.Add("66B rejects raw batch", delegate { PureAssert.Throws<ArgumentException>(delegate { CultureSupplyChainAnalyzer.Advance(new CultureSupplyState(SmallChain(), 0, Map()), Map(), Map("Ore", 1), Map()); }); });
            runner.Add("66B rejects negative export", delegate { PureAssert.Throws<ArgumentException>(delegate { CultureSupplyChainAnalyzer.Advance(new CultureSupplyState(SmallChain(), 0, Map()), Map(), Map(), Map("Ore", -1)); }); });
            for (int n = 0; n < 12; n++)
            {
                int day = n;
                runner.Add("66B XML round trip day " + day, delegate {
                    string xml = Fixture(day); CultureSupplyState state = CultureSupplyChainXmlCodec.Read(xml);
                    PureAssert.AreEqual(day, state.Day); PureAssert.AreEqual(9L, Get(state.Stock, "Ore")); PureAssert.AreEqual(xml, CultureSupplyChainXmlCodec.Write(state)); PureAssert.AreEqual(64, CultureSupplyChainXmlCodec.StateDigest(state).Length);
                    CultureSupplyDayResult a = CultureSupplyChainAnalyzer.Advance(state, Map("Ore", 3), Map("Mid", 1), Map("Mid", 1));
                    CultureSupplyDayResult b = CultureSupplyChainAnalyzer.Advance(CultureSupplyChainXmlCodec.Read(xml), Map("Ore", 3), Map("Mid", 1), Map("Mid", 1));
                    PureAssert.AreEqual(CultureSupplyChainXmlCodec.Write(a.State), CultureSupplyChainXmlCodec.Write(b.State));
                });
            }
            string original = Fixture(7);
            string[] tampered = new string[] {
                Change(original, "/CultureSupplyChain", "digest", new string('0', 64)),
                Change(original, "/CultureSupplyChain/SupplyState", "day", "8"),
                Change(original, "/CultureSupplyChain/SupplyState", "day", "-1"),
                Change(original, "/CultureSupplyChain/SupplyState", "day", "07"),
                Change(original, "/CultureSupplyChain/SupplyState", "day", "2147483648"),
                Change(original, "/CultureSupplyChain/SupplyState", "unknown", "1"),
                Change(original, "/CultureSupplyChain/SupplyState/Raw/Item[1]", "id", "Unknown"),
                Change(original, "/CultureSupplyChain/SupplyState/Recipes/Recipe[1]", "output", "Changed"),
                Change(original, "/CultureSupplyChain/SupplyState/Recipes/Recipe[1]", "culture", "invalid"),
                Change(original, "/CultureSupplyChain/SupplyState/Recipes/Recipe[1]", "yield", "0"),
                Change(original, "/CultureSupplyChain/SupplyState/Recipes/Recipe[1]", "yield", "01"),
                Change(original, "/CultureSupplyChain/SupplyState/Recipes/Recipe[1]/Input", "quantity", "0"),
                Change(original, "/CultureSupplyChain/SupplyState/Recipes/Recipe[1]/Input", "quantity", "-1"),
                Change(original, "/CultureSupplyChain/SupplyState/Recipes/Recipe[1]/Input", "item", "Missing"),
                Change(original, "/CultureSupplyChain/SupplyState/Stock/Item[1]", "quantity", "0"),
                Change(original, "/CultureSupplyChain/SupplyState/Stock/Item[1]", "quantity", "9223372036854775808"),
                Change(original, "/CultureSupplyChain/SupplyState/Stock/Item[1]", "id", "Missing"),
                original.Replace("<Raw>", "<Raw extra=\"x\">"),
                original.Replace("<Recipes>", "<Recipes><Unexpected />"),
                original.Replace("<Stock>", "<Stock><Item id=\"Ore\" quantity=\"1\" />"),
                original.Replace("<Stock>", "<Stock><Item id=\"Ore\" quantity=\"1\" /><Item id=\"Ore\" quantity=\"2\" />"),
                original.Replace("</SupplyState>", "<Extra /></SupplyState>"),
                original.Replace("<SupplyState", "<SupplyState xmlns=\"urn:test\""),
                original.Replace("<Raw>", "<Raw><!-- comment -->"),
                original.Replace("<Raw>", "<Raw>text"),
                original + " ",
                "<?xml version=\"1.0\"?>" + original,
                "<!DOCTYPE CultureSupplyChain [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + original,
                original.Replace("</CultureSupplyChain>", ""),
                original.Replace("<CultureSupplyChain ", "<Other ").Replace("</CultureSupplyChain>", "</Other>")
            };
            for (int i = 0; i < tampered.Length; i++)
            {
                string changed = tampered[i]; int index = i;
                runner.Add("66B XML tamper " + index, delegate { PureAssert.AreNotEqual(original, changed); RejectXml(changed); });
            }
        }
    }
}
