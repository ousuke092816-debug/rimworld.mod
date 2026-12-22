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
    public sealed class PaymentStack738
    {
        public string Id { get; private set; }
        public string MapId { get; private set; }
        public string Item { get; private set; }
        public int Count { get; private set; }
        public bool Spawned { get; private set; }
        public bool Owned { get; private set; }
        public bool Forbidden { get; private set; }
        public bool Reserved { get; private set; }
        public bool TransportReserved { get; private set; }

        public PaymentStack738(string id, string mapId, string item, int count, bool spawned, bool owned, bool forbidden, bool reserved, bool transportReserved)
        {
            AtomicSilverPaymentAndReservationModel.CheckId(id);
            AtomicSilverPaymentAndReservationModel.CheckId(mapId);
            if (item != "Silver" && item != "Steel") throw new ArgumentException("Unsupported item.");
            if (count <= 0) throw new ArgumentOutOfRangeException("count");
            Id = id; MapId = mapId; Item = item; Count = count; Spawned = spawned; Owned = owned;
            Forbidden = forbidden; Reserved = reserved; TransportReserved = transportReserved;
        }
    }

    public sealed class PaymentAllocation738
    {
        public string StackId { get; private set; }
        public int Count { get; private set; }
        internal PaymentAllocation738(string id, int count) { StackId = id; Count = count; }
    }

    public sealed class PaymentQuote738
    {
        public string HomeId { get; private set; }
        public string Item { get; private set; }
        public int Amount { get; private set; }
        public ReadOnlyCollection<PaymentAllocation738> Allocations { get; private set; }
        internal PaymentQuote738(string home, string item, int amount, List<PaymentAllocation738> allocations)
        { HomeId = home; Item = item; Amount = amount; Allocations = allocations.AsReadOnly(); }
    }

    public sealed class PaymentResult738
    {
        public bool Succeeded { get; private set; }
        public int Destroyed { get; private set; }
        public ReadOnlyCollection<PaymentStack738> Stacks { get; private set; }
        internal PaymentResult738(bool success, int destroyed, List<PaymentStack738> stacks)
        { Succeeded = success; Destroyed = destroyed; Stacks = stacks.AsReadOnly(); }
    }

    public sealed class RecoveryItem738
    {
        public string Id { get; private set; }
        public string Location { get; private set; }
        public RecoveryItem738(string id, string location)
        {
            AtomicSilverPaymentAndReservationModel.CheckId(id);
            if (location != "Owner" && location != "WorldHold") throw new ArgumentException("Invalid location.");
            Id = id; Location = location;
        }
    }

    public sealed class AtomicSilverPaymentAndReservationModel
    {
        public string HomeId { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get; private set; }
        public ReadOnlyCollection<PaymentStack738> Stacks { get; private set; }
        public ReadOnlyCollection<RecoveryItem738> RecoveryItems { get; private set; }
        public bool CanSaveOrDepart { get { foreach (RecoveryItem738 item in RecoveryItems) if (item.Location == "WorldHold") return false; return true; } }

        internal static void CheckId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id != id.Trim()) throw new ArgumentException("Invalid identifier.");
            XmlConvert.VerifyXmlChars(id);
        }

        public AtomicSilverPaymentAndReservationModel(string homeId, IEnumerable<string> dlcs, IEnumerable<PaymentStack738> stacks, IEnumerable<RecoveryItem738> recoveryItems)
        {
            CheckId(homeId);
            if (dlcs == null || stacks == null || recoveryItems == null) throw new ArgumentNullException("collections");
            List<string> ds = new List<string>(); HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs) { if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC."); if (!names.Add(d)) throw new ArgumentException("Duplicate DLC."); ds.Add(d); }
            ds.Sort(StringComparer.Ordinal);
            List<PaymentStack738> ss = new List<PaymentStack738>(); names.Clear();
            foreach (PaymentStack738 s in stacks) { if (s == null) throw new ArgumentException("Null stack."); if (!names.Add(s.Id)) throw new ArgumentException("Duplicate stack."); ss.Add(s); }
            ss.Sort(delegate(PaymentStack738 a, PaymentStack738 b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<RecoveryItem738> rs = new List<RecoveryItem738>(); names.Clear();
            foreach (RecoveryItem738 item in recoveryItems) { if (item == null) throw new ArgumentException("Null recovery item."); if (!names.Add(item.Id)) throw new ArgumentException("Duplicate recovery item."); rs.Add(item); }
            rs.Sort(delegate(RecoveryItem738 a, RecoveryItem738 b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            HomeId = homeId; Dlcs = ds.AsReadOnly(); Stacks = ss.AsReadOnly(); RecoveryItems = rs.AsReadOnly();
        }

        private static bool Eligible(PaymentStack738 s, string home, string item)
        { return s.MapId == home && s.Item == item && s.Spawned && s.Owned && !s.Forbidden && !s.Reserved && !s.TransportReserved; }

        public PaymentQuote738 Quote(string item, int amount)
        {
            if (item != "Silver" && item != "Steel") throw new ArgumentException("Unsupported item.");
            if (amount <= 0) throw new ArgumentOutOfRangeException("amount");
            int remaining = amount; List<PaymentAllocation738> parts = new List<PaymentAllocation738>();
            foreach (PaymentStack738 s in Stacks) if (Eligible(s, HomeId, item) && remaining > 0) { int n = Math.Min(remaining, s.Count); parts.Add(new PaymentAllocation738(s.Id, n)); remaining -= n; }
            if (remaining != 0) return null;
            return new PaymentQuote738(HomeId, item, amount, parts);
        }

        public PaymentResult738 Commit(PaymentQuote738 quote)
        {
            if (quote == null) throw new ArgumentNullException("quote");
            List<PaymentStack738> original = new List<PaymentStack738>(Stacks);
            if (quote.HomeId != HomeId) return new PaymentResult738(false, 0, original);
            Dictionary<string, PaymentStack738> byId = new Dictionary<string, PaymentStack738>(StringComparer.Ordinal);
            foreach (PaymentStack738 s in Stacks) byId.Add(s.Id, s);
            Dictionary<string, int> taken = new Dictionary<string, int>(StringComparer.Ordinal); int total = 0;
            foreach (PaymentAllocation738 p in quote.Allocations)
            {
                PaymentStack738 s;
                if (p.Count <= 0 || taken.ContainsKey(p.StackId) || !byId.TryGetValue(p.StackId, out s) || !Eligible(s, HomeId, quote.Item) || s.Count < p.Count || p.Count > quote.Amount - total) return new PaymentResult738(false, 0, original);
                taken.Add(p.StackId, p.Count); total += p.Count;
            }
            if (total != quote.Amount) return new PaymentResult738(false, 0, original);
            List<PaymentStack738> result = new List<PaymentStack738>();
            foreach (PaymentStack738 s in Stacks) { int n; if (!taken.TryGetValue(s.Id, out n)) result.Add(s); else if (s.Count > n) result.Add(new PaymentStack738(s.Id, s.MapId, s.Item, s.Count - n, s.Spawned, s.Owned, s.Forbidden, s.Reserved, s.TransportReserved)); }
            return new PaymentResult738(true, total, result);
        }

        public string ToXml()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("snapshot"); w.WriteAttributeString("home", HomeId);
                foreach (string d in Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (PaymentStack738 s in Stacks) { w.WriteStartElement("stack"); w.WriteAttributeString("id", s.Id); w.WriteAttributeString("map", s.MapId); w.WriteAttributeString("item", s.Item); w.WriteAttributeString("count", XmlConvert.ToString(s.Count)); w.WriteAttributeString("spawned", XmlConvert.ToString(s.Spawned)); w.WriteAttributeString("owned", XmlConvert.ToString(s.Owned)); w.WriteAttributeString("forbidden", XmlConvert.ToString(s.Forbidden)); w.WriteAttributeString("reserved", XmlConvert.ToString(s.Reserved)); w.WriteAttributeString("transport", XmlConvert.ToString(s.TransportReserved)); w.WriteEndElement(); }
                foreach (RecoveryItem738 r in RecoveryItems) { w.WriteStartElement("recovery"); w.WriteAttributeString("id", r.Id); w.WriteAttributeString("location", r.Location); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }

        public string Digest()
        {
            using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(ToXml())); StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }

        private static void Attributes(XmlReader r, params string[] names)
        {
            if (r.AttributeCount != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (r.GetAttribute(name) == null) throw new FormatException("Missing attribute.");
        }

        public static AtomicSilverPaymentAndReservationModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.IgnoreWhitespace = true;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), settings))
            {
                r.MoveToContent(); if (r.Name != "snapshot" || r.NamespaceURI.Length != 0) throw new FormatException("Invalid root."); Attributes(r, "home"); string home = r.GetAttribute("home");
                List<string> ds = new List<string>(); List<PaymentStack738> ss = new List<PaymentStack738>(); List<RecoveryItem738> rs = new List<RecoveryItem738>();
                bool empty = r.IsEmptyElement; r.ReadStartElement();
                if (!empty) { while (r.MoveToContent() == XmlNodeType.Element) {
                    if (r.NamespaceURI.Length != 0 || !r.IsEmptyElement) throw new FormatException("Invalid element.");
                    if (r.Name == "dlc") { Attributes(r, "name"); ds.Add(r.GetAttribute("name")); }
                    else if (r.Name == "stack") { Attributes(r, "id", "map", "item", "count", "spawned", "owned", "forbidden", "reserved", "transport"); ss.Add(new PaymentStack738(r.GetAttribute("id"), r.GetAttribute("map"), r.GetAttribute("item"), XmlConvert.ToInt32(r.GetAttribute("count")), XmlConvert.ToBoolean(r.GetAttribute("spawned")), XmlConvert.ToBoolean(r.GetAttribute("owned")), XmlConvert.ToBoolean(r.GetAttribute("forbidden")), XmlConvert.ToBoolean(r.GetAttribute("reserved")), XmlConvert.ToBoolean(r.GetAttribute("transport")))); }
                    else if (r.Name == "recovery") { Attributes(r, "id", "location"); rs.Add(new RecoveryItem738(r.GetAttribute("id"), r.GetAttribute("location"))); }
                    else throw new FormatException("Unknown element."); r.Read();
                } r.ReadEndElement(); }
                if (r.MoveToContent() != XmlNodeType.None) throw new FormatException("Trailing content.");
                return new AtomicSilverPaymentAndReservationModel(home, ds, ss, rs);
            }
        }
    }
}
