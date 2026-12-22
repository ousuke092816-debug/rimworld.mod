using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Quantities are indivisible units; recipes run only in whole batches.
    public sealed class CultureSupplyInput
    {
        public string Item { get; private set; }
        public long Quantity { get; private set; }
        public CultureSupplyInput(string item, long quantity) { Item = item; Quantity = quantity; }
    }

    public sealed class CultureSupplyRecipe
    {
        public string Output { get; private set; }
        public string Culture { get; private set; }
        public long Yield { get; private set; }
        public ReadOnlyCollection<CultureSupplyInput> Inputs { get; private set; }
        public CultureSupplyRecipe(string output, string culture, long yield, IEnumerable<CultureSupplyInput> inputs)
        {
            Output = output; Culture = culture; Yield = yield;
            if (inputs == null) throw new ArgumentNullException("inputs");
            Inputs = new List<CultureSupplyInput>(inputs).AsReadOnly();
        }
    }

    public sealed class CultureSupplyChain
    {
        private readonly ReadOnlyCollection<string> raw;
        private readonly ReadOnlyCollection<CultureSupplyRecipe> recipes;
        private readonly HashSet<string> items;
        public ReadOnlyCollection<string> RawItems { get { return raw; } }
        // Topological order, with ordinal tie-breaking.
        public ReadOnlyCollection<CultureSupplyRecipe> Recipes { get { return recipes; } }
        internal bool HasItem(string item) { return item != null && items.Contains(item); }
        internal static bool Token(string s)
        {
            if (String.IsNullOrEmpty(s) || s.Length > 128) return false;
            foreach (char c in s) if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')) return false;
            return true;
        }
        internal static bool CultureKey(string s)
        { return s == "starmound" || s == "irontree" || s == "forge" || s == "whitecrown" || s == "tidering" || s == "skymark"; }
        public CultureSupplyChain(IEnumerable<string> rawItems, IEnumerable<CultureSupplyRecipe> sourceRecipes)
        {
            if (rawItems == null || sourceRecipes == null) throw new ArgumentNullException("chain inputs");
            List<string> roots = new List<string>(); items = new HashSet<string>(StringComparer.Ordinal);
            foreach (string r in rawItems) { if (!Token(r) || !items.Add(r)) throw new ArgumentException("Invalid or duplicate raw item."); roots.Add(r); }
            roots.Sort(StringComparer.Ordinal);
            Dictionary<string, CultureSupplyRecipe> byOutput = new Dictionary<string, CultureSupplyRecipe>(StringComparer.Ordinal);
            foreach (CultureSupplyRecipe recipe in sourceRecipes)
            {
                if (recipe == null || !Token(recipe.Output) || !CultureKey(recipe.Culture) || recipe.Yield <= 0 || recipe.Inputs.Count == 0 || !items.Add(recipe.Output)) throw new ArgumentException("Invalid or duplicate recipe output.");
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (CultureSupplyInput input in recipe.Inputs)
                    if (input == null || !Token(input.Item) || input.Quantity <= 0 || !seen.Add(input.Item)) throw new ArgumentException("Invalid or duplicate recipe input.");
                byOutput.Add(recipe.Output, recipe);
            }
            if (roots.Count == 0 || byOutput.Count == 0) throw new ArgumentException("Chain must have roots and recipes.");
            foreach (CultureSupplyRecipe recipe in byOutput.Values)
                foreach (CultureSupplyInput input in recipe.Inputs)
                    if (!items.Contains(input.Item)) throw new ArgumentException("Missing upstream input: " + input.Item);
            List<CultureSupplyRecipe> ordered = new List<CultureSupplyRecipe>();
            HashSet<string> available = new HashSet<string>(roots, StringComparer.Ordinal);
            List<string> pending = new List<string>(byOutput.Keys); pending.Sort(StringComparer.Ordinal);
            while (pending.Count > 0)
            {
                bool progress = false;
                for (int i = 0; i < pending.Count; )
                {
                    CultureSupplyRecipe r = byOutput[pending[i]]; bool ready = true;
                    foreach (CultureSupplyInput input in r.Inputs) if (!available.Contains(input.Item)) { ready = false; break; }
                    if (!ready) { i++; continue; }
                    ordered.Add(r); available.Add(r.Output); pending.RemoveAt(i); progress = true; break;
                }
                if (!progress) throw new ArgumentException("Recipe cycle detected.");
            }
            raw = roots.AsReadOnly(); recipes = ordered.AsReadOnly();
        }
        // One model-only processing unit per culture and catalogue material, at 1:1.
        // Finished recipe costs exactly match the catalogue through that intermediate.
        public static CultureSupplyChain CreateStandard()
        {
            List<string> raw = new List<string>(); HashSet<string> roots = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> intermediates = new HashSet<string>(StringComparer.Ordinal);
            List<CultureSupplyRecipe> recipes = new List<CultureSupplyRecipe>();
            foreach (CultureContentItem item in SixCultureContentCatalogue.CreateStandard60())
            {
                List<CultureSupplyInput> costs = new List<CultureSupplyInput>();
                foreach (MaterialCostEntry cost in item.Costs)
                {
                    if (roots.Add(cost.MaterialDefName)) raw.Add(cost.MaterialDefName);
                    string middle = "INH_Process_" + item.CultureKey + "_" + cost.MaterialDefName;
                    if (intermediates.Add(middle)) recipes.Add(new CultureSupplyRecipe(middle, item.CultureKey, 1, new CultureSupplyInput[] { new CultureSupplyInput(cost.MaterialDefName, 1) }));
                    costs.Add(new CultureSupplyInput(middle, cost.Count));
                }
                recipes.Add(new CultureSupplyRecipe(item.DefName, item.CultureKey, 1, costs));
            }
            return new CultureSupplyChain(raw, recipes);
        }
    }

    public sealed class CultureSupplyState
    {
        public CultureSupplyChain Chain { get; private set; }
        public int Day { get; private set; }
        public ReadOnlyDictionary<string, long> Stock { get; private set; }
        public CultureSupplyState(CultureSupplyChain chain, int day, IDictionary<string, long> stock)
        {
            if (chain == null || stock == null) throw new ArgumentNullException("state");
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            Dictionary<string, long> copy = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, long> p in stock)
            { if (!chain.HasItem(p.Key) || p.Value < 0) throw new ArgumentException("Invalid stock."); if (p.Value != 0) copy.Add(p.Key, p.Value); }
            Chain = chain; Day = day; Stock = new ReadOnlyDictionary<string, long>(copy);
        }
    }

    public sealed class CultureSupplyBottleneck
    {
        public string Output { get; private set; }
        public string Input { get; private set; }
        public long Required { get; private set; }
        public long Available { get; private set; }
        internal CultureSupplyBottleneck(string output, string input, long required, long available)
        { Output = output; Input = input; Required = required; Available = available; }
    }
    public sealed class CultureSupplyDayResult
    {
        public CultureSupplyState State { get; internal set; }
        public ReadOnlyDictionary<string, long> Produced { get; internal set; }
        public ReadOnlyDictionary<string, long> Consumed { get; internal set; }
        public ReadOnlyDictionary<string, long> Exports { get; internal set; }
        public ReadOnlyDictionary<string, long> NetChange { get; internal set; }
        public ReadOnlyCollection<CultureSupplyBottleneck> Bottlenecks { get; internal set; }
    }
    public static class CultureSupplyChainAnalyzer
    {
        private static long Get(IDictionary<string, long> d, string k) { long n; return d.TryGetValue(k, out n) ? n : 0; }
        private static void Add(Dictionary<string, long> d, string k, long n) { d[k] = checked(Get(d, k) + n); }
        private static void Validate(CultureSupplyChain chain, IDictionary<string, long> values, bool rawOnly, bool recipesOnly)
        {
            if (values == null) throw new ArgumentNullException("daily values");
            HashSet<string> allowed = new HashSet<string>(StringComparer.Ordinal);
            if (rawOnly) foreach (string s in chain.RawItems) allowed.Add(s);
            if (recipesOnly) foreach (CultureSupplyRecipe r in chain.Recipes) allowed.Add(r.Output);
            foreach (KeyValuePair<string, long> p in values)
                if (!chain.HasItem(p.Key) || p.Value < 0 || ((rawOnly || recipesOnly) && !allowed.Contains(p.Key))) throw new ArgumentException("Invalid daily quantity or item.");
        }
        // Inflows arrive first; planned recipes run in deterministic topological order;
        // export requests then remove at most the quantity actually on hand.
        public static CultureSupplyDayResult Advance(CultureSupplyState state, IDictionary<string, long> inflows, IDictionary<string, long> batches, IDictionary<string, long> exportRequests)
        {
            if (state == null) throw new ArgumentNullException("state");
            Validate(state.Chain, inflows, true, false); Validate(state.Chain, batches, false, true); Validate(state.Chain, exportRequests, false, false);
            Dictionary<string, long> stock = new Dictionary<string, long>(state.Stock, StringComparer.Ordinal);
            Dictionary<string, long> made = new Dictionary<string, long>(StringComparer.Ordinal), used = new Dictionary<string, long>(StringComparer.Ordinal), exported = new Dictionary<string, long>(StringComparer.Ordinal);
            List<CultureSupplyBottleneck> shortages = new List<CultureSupplyBottleneck>();
            foreach (KeyValuePair<string, long> p in inflows) Add(stock, p.Key, p.Value);
            foreach (CultureSupplyRecipe r in state.Chain.Recipes)
            {
                long wanted = Get(batches, r.Output), actual = wanted;
                foreach (CultureSupplyInput input in r.Inputs)
                {
                    long available = Get(stock, input.Item), required = checked(wanted * input.Quantity);
                    if (required > available) shortages.Add(new CultureSupplyBottleneck(r.Output, input.Item, required, available));
                    actual = Math.Min(actual, available / input.Quantity);
                }
                if (actual == 0) continue;
                foreach (CultureSupplyInput input in r.Inputs) { long amount = checked(actual * input.Quantity); Add(stock, input.Item, -amount); Add(used, input.Item, amount); }
                long output = checked(actual * r.Yield); Add(stock, r.Output, output); Add(made, r.Output, output);
            }
            foreach (KeyValuePair<string, long> p in exportRequests)
            { long amount = Math.Min(p.Value, Get(stock, p.Key)); if (amount != 0) { Add(stock, p.Key, -amount); Add(exported, p.Key, amount); } }
            Dictionary<string, long> net = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, long> p in inflows) Add(net, p.Key, p.Value);
            foreach (KeyValuePair<string, long> p in made) Add(net, p.Key, p.Value);
            foreach (KeyValuePair<string, long> p in used) Add(net, p.Key, -p.Value);
            foreach (KeyValuePair<string, long> p in exported) Add(net, p.Key, -p.Value);
            return new CultureSupplyDayResult { State = new CultureSupplyState(state.Chain, checked(state.Day + 1), stock), Produced = new ReadOnlyDictionary<string, long>(made), Consumed = new ReadOnlyDictionary<string, long>(used), Exports = new ReadOnlyDictionary<string, long>(exported), NetChange = new ReadOnlyDictionary<string, long>(net), Bottlenecks = shortages.AsReadOnly() };
        }
    }

    public static class CultureSupplyChainXmlCodec
    {
        private static string Number(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(CultureSupplyState state)
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None }))
            {
                w.WriteStartElement("SupplyState"); w.WriteAttributeString("day", Number(state.Day));
                w.WriteStartElement("Raw"); foreach (string r in state.Chain.RawItems) { w.WriteStartElement("Item"); w.WriteAttributeString("id", r); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("Recipes"); foreach (CultureSupplyRecipe r in state.Chain.Recipes)
                {
                    w.WriteStartElement("Recipe"); w.WriteAttributeString("output", r.Output); w.WriteAttributeString("culture", r.Culture); w.WriteAttributeString("yield", Number(r.Yield));
                    foreach (CultureSupplyInput i in r.Inputs) { w.WriteStartElement("Input"); w.WriteAttributeString("item", i.Item); w.WriteAttributeString("quantity", Number(i.Quantity)); w.WriteEndElement(); } w.WriteEndElement();
                } w.WriteEndElement();
                w.WriteStartElement("Stock"); List<string> keys = new List<string>(state.Stock.Keys); keys.Sort(StringComparer.Ordinal);
                foreach (string k in keys) { w.WriteStartElement("Item"); w.WriteAttributeString("id", k); w.WriteAttributeString("quantity", Number(state.Stock[k])); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string StateDigest(CultureSupplyState state)
        {
            if (state == null) throw new ArgumentNullException("state");
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(state))); StringBuilder b = new StringBuilder(64); foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public static string Write(CultureSupplyState state)
        { if (state == null) throw new ArgumentNullException("state"); return "<CultureSupplyChain digest=\"" + StateDigest(state) + "\">" + Payload(state) + "</CultureSupplyChain>"; }
        private static XmlElement Element(XmlNode n, string name, params string[] attributes)
        {
            XmlElement e = n as XmlElement;
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attributes.Length) throw new FormatException("Unexpected XML element.");
            foreach (string a in attributes) if (!e.HasAttribute(a)) throw new FormatException("Missing XML attribute.");
            return e;
        }
        private static long ParseNumber(string value)
        { long n; if (!Int64.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n < 0 || Number(n) != value) throw new FormatException("Invalid quantity."); return n; }
        public static CultureSupplyState Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 })) doc.Load(reader);
            XmlElement root = Element(doc.DocumentElement, "CultureSupplyChain", "digest");
            if (root.ChildNodes.Count != 1) throw new FormatException("Invalid root contents.");
            XmlElement s = Element(root.FirstChild, "SupplyState", "day"); long day = ParseNumber(s.GetAttribute("day")); if (day > Int32.MaxValue || s.ChildNodes.Count != 3) throw new FormatException("Invalid state.");
            XmlElement raw = Element(s.ChildNodes[0], "Raw"), recipes = Element(s.ChildNodes[1], "Recipes"), stock = Element(s.ChildNodes[2], "Stock");
            List<string> roots = new List<string>(); List<CultureSupplyRecipe> rs = new List<CultureSupplyRecipe>(); Dictionary<string, long> quantities = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (XmlNode n in raw.ChildNodes) { XmlElement e = Element(n, "Item", "id"); if (e.HasChildNodes) throw new FormatException("Invalid raw item."); roots.Add(e.GetAttribute("id")); }
            foreach (XmlNode n in recipes.ChildNodes)
            {
                XmlElement e = Element(n, "Recipe", "output", "culture", "yield"); List<CultureSupplyInput> inputs = new List<CultureSupplyInput>();
                foreach (XmlNode child in e.ChildNodes) { XmlElement i = Element(child, "Input", "item", "quantity"); if (i.HasChildNodes) throw new FormatException("Invalid input."); inputs.Add(new CultureSupplyInput(i.GetAttribute("item"), ParseNumber(i.GetAttribute("quantity")))); }
                rs.Add(new CultureSupplyRecipe(e.GetAttribute("output"), e.GetAttribute("culture"), ParseNumber(e.GetAttribute("yield")), inputs));
            }
            foreach (XmlNode n in stock.ChildNodes) { XmlElement e = Element(n, "Item", "id", "quantity"); if (e.HasChildNodes || quantities.ContainsKey(e.GetAttribute("id"))) throw new FormatException("Invalid stock item."); quantities.Add(e.GetAttribute("id"), ParseNumber(e.GetAttribute("quantity"))); }
            CultureSupplyState result = new CultureSupplyState(new CultureSupplyChain(roots, rs), (int)day, quantities);
            if (!String.Equals(Write(result), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return result;
        }
    }
}
