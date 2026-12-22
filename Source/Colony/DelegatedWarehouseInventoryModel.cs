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
    public enum WarehouseSeason { Spring, Summer, Autumn, Winter }

    // Rates are per day in basis points, supplied by the caller for each season.
    public sealed class WarehouseSeasonRate
    {
        public WarehouseSeason Season { get; private set; }
        public int SpoilagePerDay { get; private set; }
        public int DegradationPerDay { get; private set; }

        public WarehouseSeasonRate(WarehouseSeason season, int spoilagePerDay, int degradationPerDay)
        {
            if (!Enum.IsDefined(typeof(WarehouseSeason), season)) throw new ArgumentOutOfRangeException("season");
            if (spoilagePerDay < 0 || spoilagePerDay > 10000) throw new ArgumentOutOfRangeException("spoilagePerDay");
            if (degradationPerDay < 0 || degradationPerDay > 10000) throw new ArgumentOutOfRangeException("degradationPerDay");
            Season = season;
            SpoilagePerDay = spoilagePerDay;
            DegradationPerDay = degradationPerDay;
        }
    }

    public sealed class WarehouseItemSnapshot
    {
        private readonly ReadOnlyCollection<WarehouseSeasonRate> rates;
        public string ItemId { get; private set; }
        public long Capacity { get; private set; }
        public long Quantity { get; private set; }
        public long SafetyStock { get; private set; }
        public long PendingSupply { get; private set; }
        public int Quality { get; private set; }
        public ReadOnlyCollection<WarehouseSeasonRate> Rates { get { return rates; } }

        public WarehouseItemSnapshot(string itemId, long capacity, long quantity, long safetyStock,
            long pendingSupply, int quality, IEnumerable<WarehouseSeasonRate> seasonalRates)
        {
            DelegatedWarehouseInventoryModel.CheckId(itemId, "itemId");
            if (capacity <= 0) throw new ArgumentOutOfRangeException("capacity");
            if (quantity < 0 || quantity > capacity) throw new ArgumentOutOfRangeException("quantity");
            if (safetyStock < 0 || safetyStock > capacity) throw new ArgumentOutOfRangeException("safetyStock");
            if (pendingSupply < 0 || pendingSupply > capacity - quantity) throw new ArgumentOutOfRangeException("pendingSupply");
            if (quality < 0 || quality > 10000) throw new ArgumentOutOfRangeException("quality");
            if (seasonalRates == null) throw new ArgumentNullException("seasonalRates");
            WarehouseSeasonRate[] entries = new WarehouseSeasonRate[4];
            foreach (WarehouseSeasonRate rate in seasonalRates)
            {
                if (rate == null) throw new ArgumentException("Null rate.", "seasonalRates");
                int index = (int)rate.Season;
                if (entries[index] != null) throw new ArgumentException("Duplicate season.", "seasonalRates");
                entries[index] = rate;
            }
            for (int i = 0; i < entries.Length; i++)
                if (entries[i] == null) throw new ArgumentException("All four seasons are required.", "seasonalRates");
            ItemId = itemId; Capacity = capacity; Quantity = quantity; SafetyStock = safetyStock;
            PendingSupply = pendingSupply; Quality = quality;
            rates = Array.AsReadOnly(entries);
        }

        // The order targets capacity when available plus already ordered stock reaches the threshold.
        public long SuggestedOrder
        {
            get { long position = Quantity + PendingSupply; return position <= SafetyStock ? Capacity - position : 0; }
        }

        // One interval uses linear loss, capped at 100%; fractional item loss is rounded down.
        // Callers choose the interval boundaries; results need not match subdivided intervals.
        public WarehouseItemSnapshot Advance(WarehouseSeason season, int days)
        {
            if (!Enum.IsDefined(typeof(WarehouseSeason), season)) throw new ArgumentOutOfRangeException("season");
            if (days < 0 || days > 3650) throw new ArgumentOutOfRangeException("days");
            WarehouseSeasonRate rate = rates[(int)season];
            int spoil = (int)Math.Min(10000L, (long)rate.SpoilagePerDay * days);
            int wear = (int)Math.Min(10000L, (long)rate.DegradationPerDay * days);
            long lost = (long)Decimal.Floor((decimal)Quantity * spoil / 10000m);
            int nextQuality = Math.Max(0, Quality - wear);
            return new WarehouseItemSnapshot(ItemId, Capacity, Quantity - lost, SafetyStock, PendingSupply, nextQuality, rates);
        }

        // Register a planned order, or receive a previously registered order.
        public WarehouseItemSnapshot PlaceSuggestedOrder()
        {
            return new WarehouseItemSnapshot(ItemId, Capacity, Quantity, SafetyStock,
                PendingSupply + SuggestedOrder, Quality, rates);
        }

        public WarehouseItemSnapshot Receive(long amount)
        {
            if (amount <= 0 || amount > PendingSupply) throw new ArgumentOutOfRangeException("amount");
            return new WarehouseItemSnapshot(ItemId, Capacity, Quantity + amount, SafetyStock,
                PendingSupply - amount, Quality, rates);
        }
    }

    // Snapshots are independent planning data; no inventory movement is performed externally.
    public sealed class DelegatedWarehouseInventoryModel
    {
        private readonly ReadOnlyCollection<WarehouseItemSnapshot> items;
        public string SiteId { get; private set; }
        public ReadOnlyCollection<WarehouseItemSnapshot> Items { get { return items; } }

        public DelegatedWarehouseInventoryModel(string siteId, IEnumerable<WarehouseItemSnapshot> inventory)
        {
            CheckId(siteId, "siteId");
            if (inventory == null) throw new ArgumentNullException("inventory");
            SortedDictionary<string, WarehouseItemSnapshot> sorted = new SortedDictionary<string, WarehouseItemSnapshot>(StringComparer.Ordinal);
            foreach (WarehouseItemSnapshot item in inventory)
            {
                if (item == null) throw new ArgumentException("Null item.", "inventory");
                if (sorted.ContainsKey(item.ItemId)) throw new ArgumentException("Duplicate item.", "inventory");
                sorted.Add(item.ItemId, item);
            }
            if (sorted.Count == 0) throw new ArgumentException("Inventory is empty.", "inventory");
            SiteId = siteId;
            items = new List<WarehouseItemSnapshot>(sorted.Values).AsReadOnly();
        }

        internal static void CheckId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Invalid identifier length.", name);
            if (value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported identifier.", name);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                    (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid identifier character.", name);
            }
        }

        public DelegatedWarehouseInventoryModel Advance(WarehouseSeason season, int days)
        {
            List<WarehouseItemSnapshot> result = new List<WarehouseItemSnapshot>();
            foreach (WarehouseItemSnapshot item in items) result.Add(item.Advance(season, days));
            return new DelegatedWarehouseInventoryModel(SiteId, result);
        }

        public string ToXml()
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("warehouse"); writer.WriteAttributeString("site", SiteId);
                foreach (WarehouseItemSnapshot item in items)
                {
                    writer.WriteStartElement("item");
                    writer.WriteAttributeString("id", item.ItemId);
                    WriteNumber(writer, "capacity", item.Capacity); WriteNumber(writer, "quantity", item.Quantity);
                    WriteNumber(writer, "safety", item.SafetyStock); WriteNumber(writer, "pending", item.PendingSupply);
                    WriteNumber(writer, "quality", item.Quality);
                    foreach (WarehouseSeasonRate rate in item.Rates)
                    {
                        writer.WriteStartElement("rate"); writer.WriteAttributeString("season", rate.Season.ToString());
                        WriteNumber(writer, "spoilage", rate.SpoilagePerDay);
                        WriteNumber(writer, "degradation", rate.DegradationPerDay); writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        private static void WriteNumber(XmlWriter writer, string name, long value)
        { writer.WriteAttributeString(name, value.ToString(CultureInfo.InvariantCulture)); }

        public string ComputeDigest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ToXml()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public bool VerifyDigest(string digest)
        {
            if (digest == null) throw new ArgumentNullException("digest");
            if (digest.Length != 64) throw new ArgumentException("Invalid digest.", "digest");
            int difference = 0;
            string expected = ComputeDigest();
            for (int i = 0; i < digest.Length; i++)
            {
                char c = digest[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) throw new ArgumentException("Invalid digest.", "digest");
                difference |= c ^ expected[i];
            }
            return difference == 0;
        }

        public static DelegatedWarehouseInventoryModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "warehouse") throw new FormatException("Invalid root.");
            CheckAttributes(root, "site");
            List<WarehouseItemSnapshot> entries = new List<WarehouseItemSnapshot>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "item") throw new FormatException("Invalid warehouse child.");
                CheckAttributes(element, "id", "capacity", "quantity", "safety", "pending", "quality");
                List<WarehouseSeasonRate> rates = new List<WarehouseSeasonRate>();
                foreach (XmlNode child in element.ChildNodes)
                {
                    if (child.NodeType == XmlNodeType.Whitespace) continue;
                    XmlElement rate = child as XmlElement;
                    if (rate == null || rate.Name != "rate" || rate.HasChildNodes) throw new FormatException("Invalid rate.");
                    CheckAttributes(rate, "season", "spoilage", "degradation");
                    WarehouseSeason season;
                    if (!Enum.TryParse<WarehouseSeason>(rate.GetAttribute("season"), false, out season) ||
                        !Enum.IsDefined(typeof(WarehouseSeason), season) || season.ToString() != rate.GetAttribute("season"))
                        throw new FormatException("Invalid season.");
                    rates.Add(new WarehouseSeasonRate(season, NumberInt(rate, "spoilage"), NumberInt(rate, "degradation")));
                }
                entries.Add(new WarehouseItemSnapshot(element.GetAttribute("id"), Number(element, "capacity"),
                    Number(element, "quantity"), Number(element, "safety"), Number(element, "pending"), NumberInt(element, "quality"), rates));
            }
            foreach (XmlNode node in doc.ChildNodes)
                if (node != root && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace)
                    throw new FormatException("Invalid document child.");
            return new DelegatedWarehouseInventoryModel(root.GetAttribute("site"), entries);
        }

        private static void CheckAttributes(XmlElement element, params string[] names)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new FormatException("Invalid attributes.");
            foreach (string name in names)
                if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }

        private static long Number(XmlElement element, string name)
        {
            string text = element.GetAttribute(name); long value;
            if (!Int64.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) ||
                value.ToString(CultureInfo.InvariantCulture) != text) throw new FormatException("Invalid number.");
            return value;
        }

        private static int NumberInt(XmlElement element, string name)
        {
            long value = Number(element, name);
            if (value > Int32.MaxValue) throw new FormatException("Number out of range.");
            return (int)value;
        }
    }
}
