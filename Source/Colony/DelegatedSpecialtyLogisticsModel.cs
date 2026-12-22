using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public enum SpecialtyKind { Farming, Mining, Forging, Trading, Medical }

    public sealed class SpecialtyItem
    {
        public string Id { get; private set; }
        public long Quantity { get; private set; }
        public SpecialtyItem(string id, long quantity)
        {
            SpecialtyLogisticsModel.CheckId(id, "id");
            if (quantity < 0) throw new ArgumentOutOfRangeException("quantity");
            Id = id; Quantity = quantity;
        }
    }

    public sealed class SpecialtySite
    {
        public string Id { get; private set; }
        public SpecialtyKind Specialty { get; private set; }
        public SpecialtySite(string id, SpecialtyKind specialty)
        {
            SpecialtyLogisticsModel.CheckId(id, "id");
            if (!Enum.IsDefined(typeof(SpecialtyKind), specialty)) throw new ArgumentOutOfRangeException("specialty");
            Id = id; Specialty = specialty;
        }
    }

    public sealed class SpecialtyBalance
    {
        public long Revenue { get; private set; }
        public long FoodCost { get; private set; }
        public long Net { get { return checked(Revenue - FoodCost); } }
        internal SpecialtyBalance(long revenue, long cost) { Revenue = revenue; FoodCost = cost; }
    }

    internal sealed class SpecialtyEvent
    {
        internal string Kind, Key, Site, Item;
        internal long Amount, Tick;
    }

    // Independent accounting model: inventories and event receipts are modeled quantities,
    // not evidence that an external map has actually removed or delivered objects.
    public sealed class SpecialtyLogisticsModel
    {
        public const long CooldownTicks = 180000;
        private readonly SortedDictionary<string, long> initial;
        private readonly SortedDictionary<string, SpecialtySite> sites;
        private readonly List<SpecialtyEvent> events;
        private readonly SortedDictionary<string, long> home;
        private readonly Dictionary<string, long> siteFood;
        private readonly Dictionary<string, long> lastProduction;
        private readonly Dictionary<string, SpecialtyEvent> keys;
        private readonly SortedDictionary<string, long> produced;
        private readonly SortedDictionary<string, long> shipped;
        private long lastTick;

        public SpecialtyLogisticsModel(IEnumerable<SpecialtyItem> initialFood, IEnumerable<SpecialtySite> siteDefinitions)
        {
            if (initialFood == null) throw new ArgumentNullException("initialFood");
            if (siteDefinitions == null) throw new ArgumentNullException("siteDefinitions");
            initial = new SortedDictionary<string, long>(StringComparer.Ordinal);
            sites = new SortedDictionary<string, SpecialtySite>(StringComparer.Ordinal);
            events = new List<SpecialtyEvent>();
            home = new SortedDictionary<string, long>(StringComparer.Ordinal);
            siteFood = new Dictionary<string, long>(StringComparer.Ordinal);
            lastProduction = new Dictionary<string, long>(StringComparer.Ordinal);
            keys = new Dictionary<string, SpecialtyEvent>(StringComparer.Ordinal);
            produced = new SortedDictionary<string, long>(StringComparer.Ordinal);
            shipped = new SortedDictionary<string, long>(StringComparer.Ordinal);
            lastTick = -1;
            foreach (SpecialtyItem item in initialFood)
            {
                if (item == null) throw new ArgumentException("Null inventory item.", "initialFood");
                if (!IsFood(item.Id)) throw new ArgumentException("Unsupported food.", "initialFood");
                if (initial.ContainsKey(item.Id)) throw new ArgumentException("Duplicate food.", "initialFood");
                initial.Add(item.Id, item.Quantity); home.Add(item.Id, item.Quantity);
            }
            foreach (SpecialtySite site in siteDefinitions)
            {
                if (site == null) throw new ArgumentException("Null site.", "siteDefinitions");
                if (sites.ContainsKey(site.Id)) throw new ArgumentException("Duplicate site.", "siteDefinitions");
                sites.Add(site.Id, site); siteFood.Add(site.Id, 0);
            }
        }

        internal static void CheckId(string value, string param)
        {
            if (value == null) throw new ArgumentNullException(param);
            if (value.Length == 0 || value.Length > 128 || value.Trim() != value) throw new ArgumentException("Invalid identifier.", param);
            XmlConvert.VerifyXmlChars(value);
            string excluded = new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' });
            if (value.IndexOf(excluded, StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported identifier.", param);
        }
        private static bool IsFood(string id)
        {
            return id == "Pemmican" || id == "MealSurvivalPack" || id == "MealSimple" || id == "MealFine" || id == "RawRice" || id == "RawCorn" || id == "RawPotatoes" || id == "RawBerries";
        }
        private static long Get(IDictionary<string, long> map, string key) { long n; return map.TryGetValue(key, out n) ? n : 0; }
        public long HomeFood(string id) { CheckId(id, "id"); if (!IsFood(id)) throw new ArgumentException("Unsupported food.", "id"); return Get(home, id); }
        public long SiteFood(string site) { CheckSite(site); return siteFood[site]; }
        public long Produced(string item) { CheckId(item, "item"); return Get(produced, item); }
        public int EventCount { get { return events.Count; } }
        private void CheckSite(string id) { CheckId(id, "site"); if (!sites.ContainsKey(id)) throw new ArgumentException("Unknown site.", "site"); }

        public static ReadOnlyCollection<SpecialtyItem> OutputTable(SpecialtyKind specialty)
        {
            List<SpecialtyItem> result = new List<SpecialtyItem>();
            switch (specialty)
            {
                case SpecialtyKind.Farming: result.Add(new SpecialtyItem("RawRice", 75)); result.Add(new SpecialtyItem("Pemmican", 35)); break;
                case SpecialtyKind.Mining: result.Add(new SpecialtyItem("Steel", 90)); result.Add(new SpecialtyItem("ComponentIndustrial", 2)); break;
                case SpecialtyKind.Forging: result.Add(new SpecialtyItem("Steel", 60)); result.Add(new SpecialtyItem("Plasteel", 20)); break;
                case SpecialtyKind.Trading: result.Add(new SpecialtyItem("Silver", 320)); result.Add(new SpecialtyItem("Gold", 10)); break;
                case SpecialtyKind.Medical: result.Add(new SpecialtyItem("MedicineHerbal", 12)); result.Add(new SpecialtyItem("MedicineIndustrial", 3)); break;
                default: throw new ArgumentOutOfRangeException("specialty");
            }
            return result.AsReadOnly();
        }

        // Returned snapshots do not mutate the source. A repeated key with identical
        // arguments returns the same snapshot; conflicting reuse always fails.
        public SpecialtyLogisticsModel Dispatch(string key, string site, string food, long quantity, long tick)
        { return Apply(new SpecialtyEvent { Kind = "dispatch", Key = key, Site = site, Item = food, Amount = quantity, Tick = tick }); }
        public SpecialtyLogisticsModel Consume(string key, string site, long quantity, long tick)
        { return Apply(new SpecialtyEvent { Kind = "consume", Key = key, Site = site, Item = "", Amount = quantity, Tick = tick }); }
        public SpecialtyLogisticsModel Produce(string key, string site, long tick)
        { return Apply(new SpecialtyEvent { Kind = "produce", Key = key, Site = site, Item = "", Amount = 0, Tick = tick }); }
        private SpecialtyLogisticsModel Apply(SpecialtyEvent e)
        {
            CheckId(e.Key, "key"); CheckSite(e.Site);
            if (e.Tick < 0) throw new ArgumentOutOfRangeException("tick");
            if (e.Kind == "dispatch") { CheckId(e.Item, "food"); if (!IsFood(e.Item)) throw new ArgumentException("Unsupported food."); if (e.Amount <= 0 || e.Amount > 50) throw new ArgumentOutOfRangeException("quantity"); }
            else if (e.Kind == "consume") { if (e.Amount <= 0 || e.Item != "") throw new ArgumentOutOfRangeException("quantity"); }
            else if (e.Kind == "produce") { if (e.Amount != 0 || e.Item != "") throw new ArgumentException("Invalid production event."); }
            else throw new ArgumentException("Unknown event.");
            SpecialtyEvent old;
            if (keys.TryGetValue(e.Key, out old))
            {
                if (old.Kind != e.Kind || old.Site != e.Site || old.Item != e.Item || old.Amount != e.Amount || old.Tick != e.Tick) throw new InvalidOperationException("Conflicting event key.");
                return this;
            }
            if (e.Tick < lastTick) throw new InvalidOperationException("Events must be chronological.");
            SpecialtyLogisticsModel next = Copy();
            next.ApplyNew(e);
            return next;
        }
        private SpecialtyLogisticsModel Copy()
        {
            List<SpecialtyItem> items = new List<SpecialtyItem>();
            foreach (KeyValuePair<string, long> p in initial) items.Add(new SpecialtyItem(p.Key, p.Value));
            SpecialtyLogisticsModel copy = new SpecialtyLogisticsModel(items, sites.Values);
            foreach (KeyValuePair<string, long> p in home) copy.home[p.Key] = p.Value;
            foreach (KeyValuePair<string, long> p in siteFood) copy.siteFood[p.Key] = p.Value;
            foreach (KeyValuePair<string, long> p in lastProduction) copy.lastProduction.Add(p.Key, p.Value);
            foreach (KeyValuePair<string, long> p in produced) copy.produced.Add(p.Key, p.Value);
            foreach (KeyValuePair<string, long> p in shipped) copy.shipped.Add(p.Key, p.Value);
            foreach (SpecialtyEvent e in events) { copy.events.Add(e); copy.keys.Add(e.Key, e); }
            copy.lastTick = lastTick;
            return copy;
        }
        private void ApplyNew(SpecialtyEvent e)
        {
            if (e.Kind == "dispatch")
            {
                if (Get(home, e.Item) < e.Amount) throw new InvalidOperationException("Insufficient home food.");
                long balance = checked(siteFood[e.Site] + e.Amount);
                long total = checked(Get(shipped, e.Item) + e.Amount);
                home[e.Item] -= e.Amount; siteFood[e.Site] = balance; shipped[e.Item] = total;
            }
            else if (e.Kind == "consume")
            {
                if (siteFood[e.Site] < e.Amount) throw new InvalidOperationException("Insufficient site food.");
                siteFood[e.Site] -= e.Amount;
            }
            else
            {
                long last;
                if (lastProduction.TryGetValue(e.Site, out last) && e.Tick - last < CooldownTicks) throw new InvalidOperationException("Production cooldown is active.");
                ReadOnlyCollection<SpecialtyItem> table = OutputTable(sites[e.Site].Specialty);
                foreach (SpecialtyItem item in table) checked { long ignored = Get(produced, item.Id) + item.Quantity; if (ignored < 0) throw new OverflowException(); }
                foreach (SpecialtyItem item in table) produced[item.Id] = checked(Get(produced, item.Id) + item.Quantity);
                lastProduction[e.Site] = e.Tick;
            }
            keys.Add(e.Key, e); events.Add(e); lastTick = e.Tick;
        }

        // Prices are caller-supplied integer units. Net is gross production value less
        // all dispatched food value; it excludes labor, transport and other costs.
        public SpecialtyBalance EvaluateBalance(IEnumerable<SpecialtyItem> prices)
        {
            if (prices == null) throw new ArgumentNullException("prices");
            Dictionary<string, long> map = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (SpecialtyItem p in prices) { if (p == null) throw new ArgumentException("Null price."); if (map.ContainsKey(p.Id)) throw new ArgumentException("Duplicate price."); map.Add(p.Id, p.Quantity); }
            long revenue = 0, cost = 0;
            foreach (KeyValuePair<string, long> p in produced) { if (!map.ContainsKey(p.Key)) throw new ArgumentException("Missing price: " + p.Key); revenue = checked(revenue + checked(p.Value * map[p.Key])); }
            foreach (KeyValuePair<string, long> p in shipped) { if (!map.ContainsKey(p.Key)) throw new ArgumentException("Missing price: " + p.Key); cost = checked(cost + checked(p.Value * map[p.Key])); }
            return new SpecialtyBalance(revenue, cost);
        }

        private static string Number(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("logistics"); w.WriteAttributeString("version", "1");
                w.WriteStartElement("inventory");
                foreach (KeyValuePair<string, long> p in initial) { w.WriteStartElement("food"); w.WriteAttributeString("id", p.Key); w.WriteAttributeString("quantity", Number(p.Value)); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("sites");
                foreach (SpecialtySite s in sites.Values) { w.WriteStartElement("site"); w.WriteAttributeString("id", s.Id); w.WriteAttributeString("specialty", s.Specialty.ToString()); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("events");
                foreach (SpecialtyEvent e in events) { w.WriteStartElement("event"); w.WriteAttributeString("kind", e.Kind); w.WriteAttributeString("key", e.Key); w.WriteAttributeString("site", e.Site); w.WriteAttributeString("item", e.Item); w.WriteAttributeString("amount", Number(e.Amount)); w.WriteAttributeString("tick", Number(e.Tick)); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string s)
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(s)); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string Serialize()
        {
            string payload = Payload();
            return "<snapshot sha256=\"" + Hash(payload) + "\">" + payload + "</snapshot>";
        }
        private static long ParseNumber(string s) { long n; if (!Int64.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n < 0) throw new FormatException("Invalid number."); return n; }
        private static string Attr(XmlElement e, string name) { if (!e.HasAttribute(name)) throw new FormatException("Missing attribute."); return e.GetAttribute(name); }
        public static SpecialtyLogisticsModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            XmlElement payload = root.SelectSingleNode("logistics") as XmlElement;
            if (payload == null || Attr(payload, "version") != "1") throw new FormatException("Invalid payload.");
            List<SpecialtyItem> items = new List<SpecialtyItem>(); List<SpecialtySite> sites = new List<SpecialtySite>();
            XmlNode inventory = payload.SelectSingleNode("inventory"), definitions = payload.SelectSingleNode("sites"), history = payload.SelectSingleNode("events");
            if (inventory == null || definitions == null || history == null) throw new FormatException("Missing section.");
            foreach (XmlNode node in inventory.ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "food") throw new FormatException("Invalid food."); items.Add(new SpecialtyItem(Attr(e, "id"), ParseNumber(Attr(e, "quantity")))); }
            foreach (XmlNode node in definitions.ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "site") throw new FormatException("Invalid site."); SpecialtyKind kind; if (!Enum.TryParse<SpecialtyKind>(Attr(e, "specialty"), false, out kind) || !Enum.IsDefined(typeof(SpecialtyKind), kind)) throw new FormatException("Invalid specialty."); sites.Add(new SpecialtySite(Attr(e, "id"), kind)); }
            SpecialtyLogisticsModel model = new SpecialtyLogisticsModel(items, sites);
            foreach (XmlNode node in history.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "event") throw new FormatException("Invalid event.");
                SpecialtyEvent entry = new SpecialtyEvent { Kind = Attr(e, "kind"), Key = Attr(e, "key"), Site = Attr(e, "site"), Item = Attr(e, "item"), Amount = ParseNumber(Attr(e, "amount")), Tick = ParseNumber(Attr(e, "tick")) };
                if (model.keys.ContainsKey(entry.Key)) throw new FormatException("Duplicate event key.");
                model = model.Apply(entry);
            }
            // Exact canonical comparison also rejects extra nodes, attributes and alternate encodings.
            if (!String.Equals(model.Serialize(), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt snapshot.");
            return model;
        }
    }
}
