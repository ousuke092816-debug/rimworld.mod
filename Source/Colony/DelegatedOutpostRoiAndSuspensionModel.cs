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
    public sealed class OutpostRoiItem
    {
        public string Id { get; private set; }
        public int BaseQuantity { get; private set; }
        public OutpostRoiItem(string id, int baseQuantity)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id.Length > 128 || id != id.Trim()) throw new ArgumentException("Invalid ID.", "id");
            XmlConvert.VerifyXmlChars(id);
            if (baseQuantity < 0) throw new ArgumentOutOfRangeException("baseQuantity");
            Id = id; BaseQuantity = baseQuantity;
        }
    }

    public sealed class DelegatedOutpostRoiAndSuspensionModel
    {
        private static readonly string[] AllowedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<OutpostRoiItem> items;
        private readonly ReadOnlyCollection<string> dlc;
        public int Tier { get; private set; }
        public bool Suspended { get; private set; }
        public long? LastShipmentTick { get; private set; }
        public ReadOnlyCollection<OutpostRoiItem> Items { get { return items; } }
        public ReadOnlyCollection<string> Dlc { get { return dlc; } }
        public const long ShipmentInterval = 180000L;

        public DelegatedOutpostRoiAndSuspensionModel(int tier, bool suspended, long? lastShipmentTick, IEnumerable<OutpostRoiItem> items, IEnumerable<string> dlc)
        {
            if (tier < 1 || tier > 3) throw new ArgumentOutOfRangeException("tier");
            if (lastShipmentTick.HasValue && lastShipmentTick.Value < 0) throw new ArgumentOutOfRangeException("lastShipmentTick");
            if (items == null) throw new ArgumentNullException("items");
            if (dlc == null) throw new ArgumentNullException("dlc");
            List<OutpostRoiItem> copy = new List<OutpostRoiItem>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (OutpostRoiItem item in items)
            {
                if (item == null || !ids.Add(item.Id)) throw new ArgumentException("Null or duplicate item.", "items");
                copy.Add(item);
            }
            copy.Sort(delegate(OutpostRoiItem a, OutpostRoiItem b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            bool[] flags = new bool[AllowedDlc.Length];
            foreach (string name in dlc)
            {
                int index = Array.IndexOf(AllowedDlc, name);
                if (index < 0 || flags[index]) throw new ArgumentException("Unsupported, null or duplicate DLC.", "dlc");
                flags[index] = true;
            }
            List<string> names = new List<string>();
            for (int i = 0; i < flags.Length; i++) if (flags[i]) names.Add(AllowedDlc[i]);
            Tier = tier; Suspended = suspended; LastShipmentTick = lastShipmentTick;
            this.items = copy.AsReadOnly(); this.dlc = names.AsReadOnly();
        }
        public long Quantity(OutpostRoiItem item)
        {
            if (item == null) throw new ArgumentNullException("item");
            if (!items.Contains(item)) throw new ArgumentException("Item is not in snapshot.", "item");
            return (long)item.BaseQuantity * (Tier == 1 ? 100 : Tier == 2 ? 135 : 175) / 100;
        }
        public bool CanShip(long tick)
        {
            if (tick < 0 || (LastShipmentTick.HasValue && tick < LastShipmentTick.Value)) throw new ArgumentOutOfRangeException("tick");
            return !Suspended && (!LastShipmentTick.HasValue || tick - LastShipmentTick.Value >= ShipmentInterval);
        }
        public DelegatedOutpostRoiAndSuspensionModel Ship(long tick)
        {
            if (!CanShip(tick)) return this;
            return new DelegatedOutpostRoiAndSuspensionModel(Tier, Suspended, tick, items, dlc);
        }
        // Specialty order: farming, mining, forging, trading, medical.
        public static int UpgradeSilverCost(int specialty, int targetTier)
        {
            if (specialty < 0 || specialty > 4) throw new ArgumentOutOfRangeException("specialty");
            if (targetTier < 2 || targetTier > 3) throw new ArgumentOutOfRangeException("targetTier");
            int[,] costs = { { 295, 510 }, { 415, 1180 }, { 810, 1420 }, { 1165, 2125 }, { 410, 725 } };
            return costs[specialty, targetTier - 2];
        }
        public static int UpgradeSteelCost(int targetTier)
        {
            if (targetTier < 2 || targetTier > 3) throw new ArgumentOutOfRangeException("targetTier");
            return targetTier == 2 ? 60 : 120;
        }
        public static long MaintenanceFood(int population)
        {
            if (population < 0) throw new ArgumentOutOfRangeException("population");
            return (32L * population + 99L) / 100L;
        }
        // Each entry is cumulative operating profit difference on the corresponding day, beginning at day 1.
        public static int? PaybackDay(decimal investmentDifference, IEnumerable<decimal> cumulativeDifferences)
        {
            if (investmentDifference < 0) throw new ArgumentOutOfRangeException("investmentDifference");
            if (cumulativeDifferences == null) throw new ArgumentNullException("cumulativeDifferences");
            if (investmentDifference == 0) return 0;
            int day = 0;
            foreach (decimal value in cumulativeDifferences) { day = checked(day + 1); if (value >= investmentDifference) return day; }
            return null;
        }
        public string ToXml()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("outpost"); w.WriteAttributeString("tier", XmlConvert.ToString(Tier));
                w.WriteAttributeString("suspended", XmlConvert.ToString(Suspended));
                if (LastShipmentTick.HasValue) w.WriteAttributeString("lastTick", XmlConvert.ToString(LastShipmentTick.Value));
                foreach (string name in dlc) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", name); w.WriteEndElement(); }
                foreach (OutpostRoiItem item in items) { w.WriteStartElement("item"); w.WriteAttributeString("id", item.Id); w.WriteAttributeString("quantity", XmlConvert.ToString(item.BaseQuantity)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(ToXml()));
                StringBuilder b = new StringBuilder(64);
                foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        private static void Attributes(XmlElement e, params string[] allowed)
        {
            foreach (XmlAttribute a in e.Attributes)
                if (a.NamespaceURI.Length != 0 || Array.IndexOf(allowed, a.Name) < 0) throw new FormatException("Unexpected attribute.");
        }
        private static string Required(XmlElement e, string name)
        {
            if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
            return e.GetAttribute(name);
        }
        public static DelegatedOutpostRoiAndSuspensionModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "outpost" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, "tier", "suspended", "lastTick");
            int tier = XmlConvert.ToInt32(Required(root, "tier"));
            bool suspended = XmlConvert.ToBoolean(Required(root, "suspended"));
            long? last = root.HasAttribute("lastTick") ? (long?)XmlConvert.ToInt64(root.GetAttribute("lastTick")) : null;
            List<OutpostRoiItem> items = new List<OutpostRoiItem>(); List<string> names = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) { if (node.NodeType == XmlNodeType.Whitespace) continue; throw new FormatException("Unexpected content."); }
                if (e.NamespaceURI.Length != 0 || e.HasChildNodes) throw new FormatException("Unexpected content.");
                if (e.Name == "dlc") { Attributes(e, "name"); names.Add(Required(e, "name")); }
                else if (e.Name == "item") { Attributes(e, "id", "quantity"); items.Add(new OutpostRoiItem(Required(e, "id"), XmlConvert.ToInt32(Required(e, "quantity")))); }
                else throw new FormatException("Unexpected element.");
            }
            return new DelegatedOutpostRoiAndSuspensionModel(tier, suspended, last, items, names);
        }
    }
}
