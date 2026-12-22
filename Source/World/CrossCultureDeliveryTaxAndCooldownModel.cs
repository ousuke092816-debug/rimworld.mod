using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public sealed class DeliveryOrder
    {
        public string Id { get; private set; }
        public string Origin { get; private set; }
        public string Destination { get; private set; }
        public int Value { get; private set; }
        public int Season { get; private set; }
        public int Goodwill { get; private set; }
        public int IssuedDay { get; private set; }
        public int DeliveredDay { get; private set; }
        public int Tax { get { return (Value * (100 - Math.Max(0, Goodwill / 4)) + 999) / 1000; } }
        public int Shipping { get { return (Value * 2 + 99) / 100; } }
        public int Cost { get { return Value + Tax + Shipping; } }
        public int Payment { get { return Value * new int[] { 125, 123, 122, 130 }[Season] / 100; } }
        public int Profit { get { return Payment - Cost; } }

        public DeliveryOrder(string id, string origin, string destination, int value, int season, int goodwill, int issuedDay, int deliveredDay)
        {
            if (String.IsNullOrEmpty(id) || id.Length > 100 || id.Trim() != id) throw new ArgumentException("Invalid id");
            CrossCultureDeliveryTaxAndCooldownModel.CheckCulture(origin);
            CrossCultureDeliveryTaxAndCooldownModel.CheckCulture(destination);
            if (origin == destination) throw new ArgumentException("Different cultures required");
            if (value != 235 && value != 420) throw new ArgumentOutOfRangeException("value");
            if (season < 0 || season > 3) throw new ArgumentOutOfRangeException("season");
            if (goodwill < -100 || goodwill > 100) throw new ArgumentOutOfRangeException("goodwill");
            if (issuedDay < 0 || issuedDay > Int32.MaxValue - 6) throw new ArgumentOutOfRangeException("issuedDay");
            if (deliveredDay != -1 && (deliveredDay <= issuedDay || deliveredDay > Int32.MaxValue - 5)) throw new ArgumentOutOfRangeException("deliveredDay");
            Id = id; Origin = origin; Destination = destination; Value = value; Season = season;
            Goodwill = goodwill; IssuedDay = issuedDay; DeliveredDay = deliveredDay;
        }
    }

    public sealed class CrossCultureDeliveryTaxAndCooldownModel
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private readonly ReadOnlyCollection<DeliveryOrder> orders;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<DeliveryOrder> Orders { get { return orders; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }

        internal static void CheckCulture(string culture)
        {
            if (culture == null) throw new ArgumentNullException("culture");
            if (Array.IndexOf(Cultures, culture) < 0) throw new ArgumentException("Unknown culture");
        }

        public CrossCultureDeliveryTaxAndCooldownModel(IEnumerable<string> enabledDlcs, IEnumerable<DeliveryOrder> history)
        {
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (history == null) throw new ArgumentNullException("history");
            List<string> d = new List<string>();
            foreach (string item in enabledDlcs)
            {
                if (item == null) throw new ArgumentNullException("enabledDlcs");
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey") throw new ArgumentException("Unsupported DLC");
                if (d.Contains(item)) throw new ArgumentException("Duplicate DLC");
                d.Add(item);
            }
            d.Sort(StringComparer.Ordinal);
            List<DeliveryOrder> list = new List<DeliveryOrder>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (DeliveryOrder order in history)
            {
                if (order == null) throw new ArgumentNullException("history");
                if (!ids.Add(order.Id)) throw new ArgumentException("Duplicate id");
                list.Add(order);
            }
            list.Sort(delegate(DeliveryOrder a, DeliveryOrder b) { int c = a.IssuedDay.CompareTo(b.IssuedDay); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Id, b.Id); });
            Dictionary<string, DeliveryOrder> last = new Dictionary<string, DeliveryOrder>(StringComparer.Ordinal);
            foreach (DeliveryOrder order in list)
            {
                DeliveryOrder previous;
                if (last.TryGetValue(order.Destination, out previous) && (previous.DeliveredDay < 0 || order.IssuedDay < previous.DeliveredDay + 5)) throw new ArgumentException("Destination unavailable");
                last[order.Destination] = order;
            }
            orders = list.AsReadOnly(); dlcs = d.AsReadOnly();
        }

        public CrossCultureDeliveryTaxAndCooldownModel Issue(string id, string origin, string destination, int value, int season, int goodwill, int day, int availableSilver)
        {
            if (availableSilver < 0) throw new ArgumentOutOfRangeException("availableSilver");
            DeliveryOrder order = new DeliveryOrder(id, origin, destination, value, season, goodwill, day, -1);
            if (availableSilver < order.Payment) throw new InvalidOperationException("Insufficient reserved silver");
            List<DeliveryOrder> next = new List<DeliveryOrder>(orders); next.Add(order);
            return new CrossCultureDeliveryTaxAndCooldownModel(dlcs, next);
        }

        public CrossCultureDeliveryTaxAndCooldownModel Deliver(string id, string arrivalCulture, int day)
        {
            if (id == null) throw new ArgumentNullException("id");
            CheckCulture(arrivalCulture);
            List<DeliveryOrder> next = new List<DeliveryOrder>(orders);
            for (int i = 0; i < next.Count; i++)
            {
                DeliveryOrder order = next[i];
                if (order.Id != id) continue;
                if (order.DeliveredDay != -1) throw new InvalidOperationException("Already delivered");
                if (order.Destination != arrivalCulture) throw new InvalidOperationException("Wrong destination");
                next[i] = new DeliveryOrder(order.Id, order.Origin, order.Destination, order.Value, order.Season, order.Goodwill, order.IssuedDay, day);
                return new CrossCultureDeliveryTaxAndCooldownModel(dlcs, next);
            }
            throw new ArgumentException("Unknown id");
        }

        public string ToXml()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("deliveryModel"); w.WriteAttributeString("version", "1");
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (DeliveryOrder o in orders)
                {
                    w.WriteStartElement("order");
                    w.WriteAttributeString("id", o.Id); w.WriteAttributeString("origin", o.Origin); w.WriteAttributeString("destination", o.Destination);
                    w.WriteAttributeString("value", XmlConvert.ToString(o.Value)); w.WriteAttributeString("season", XmlConvert.ToString(o.Season));
                    w.WriteAttributeString("goodwill", XmlConvert.ToString(o.Goodwill)); w.WriteAttributeString("issued", XmlConvert.ToString(o.IssuedDay)); w.WriteAttributeString("delivered", XmlConvert.ToString(o.DeliveredDay));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return text.ToString();
        }

        public string Digest()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(ToXml()));
                StringBuilder result = new StringBuilder();
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public static CrossCultureDeliveryTaxAndCooldownModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "deliveryModel" || root.Attributes.Count != 1 || root.GetAttribute("version") != "1") throw new FormatException("Invalid root");
            List<string> d = new List<string>(); List<DeliveryOrder> list = new List<DeliveryOrder>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid element");
                if (e.Name == "dlc" && e.Attributes.Count == 1 && e.HasAttribute("name")) d.Add(e.GetAttribute("name"));
                else if (e.Name == "order" && e.Attributes.Count == 8 && e.HasAttribute("id") && e.HasAttribute("origin") && e.HasAttribute("destination") && e.HasAttribute("value") && e.HasAttribute("season") && e.HasAttribute("goodwill") && e.HasAttribute("issued") && e.HasAttribute("delivered"))
                    list.Add(new DeliveryOrder(e.GetAttribute("id"), e.GetAttribute("origin"), e.GetAttribute("destination"), XmlConvert.ToInt32(e.GetAttribute("value")), XmlConvert.ToInt32(e.GetAttribute("season")), XmlConvert.ToInt32(e.GetAttribute("goodwill")), XmlConvert.ToInt32(e.GetAttribute("issued")), XmlConvert.ToInt32(e.GetAttribute("delivered"))));
                else throw new FormatException("Invalid element");
            }
            return new CrossCultureDeliveryTaxAndCooldownModel(d, list);
        }
    }
}
