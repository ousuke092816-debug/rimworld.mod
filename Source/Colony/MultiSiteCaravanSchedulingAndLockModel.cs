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
    // Quantities are whole units. A reservation exclusively locks one source site/item.
    public sealed class MultiSiteStock
    {
        public string SiteId { get; private set; }
        public string ItemId { get; private set; }
        public int Quantity { get; private set; }
        public MultiSiteStock(string siteId, string itemId, int quantity)
        {
            MultiSiteCaravanSchedulingAndLockModel.CheckId(siteId);
            MultiSiteCaravanSchedulingAndLockModel.CheckId(itemId);
            if (quantity < 0) throw new ArgumentOutOfRangeException("quantity");
            SiteId = siteId; ItemId = itemId; Quantity = quantity;
        }
    }

    public sealed class MultiSiteSchedule
    {
        public string Id { get; private set; }
        public string SourceId { get; private set; }
        public string DestinationId { get; private set; }
        public string ItemId { get; private set; }
        public int Quantity { get; private set; }
        public long FirstTick { get; private set; }
        public long IntervalTicks { get; private set; }
        public MultiSiteSchedule(string id, string sourceId, string destinationId, string itemId, int quantity, long firstTick, long intervalTicks)
        {
            MultiSiteCaravanSchedulingAndLockModel.CheckId(id);
            MultiSiteCaravanSchedulingAndLockModel.CheckId(sourceId);
            MultiSiteCaravanSchedulingAndLockModel.CheckId(destinationId);
            MultiSiteCaravanSchedulingAndLockModel.CheckId(itemId);
            if (sourceId == destinationId || quantity <= 0 || firstTick < 0 || intervalTicks <= 0) throw new ArgumentException("Invalid schedule");
            Id = id; SourceId = sourceId; DestinationId = destinationId; ItemId = itemId;
            Quantity = quantity; FirstTick = firstTick; IntervalTicks = intervalTicks;
        }
        public bool IsDue(long tick) { return tick >= FirstTick && (tick - FirstTick) % IntervalTicks == 0; }
    }

    public enum MultiSiteTripStatus { Reserved, Cancelled, Completed }

    public sealed class MultiSiteTrip
    {
        public string Id { get; private set; }
        public string ScheduleId { get; private set; }
        public long DepartureTick { get; private set; }
        public MultiSiteTripStatus Status { get; private set; }
        internal MultiSiteTrip(string id, string scheduleId, long departureTick, MultiSiteTripStatus status)
        { Id = id; ScheduleId = scheduleId; DepartureTick = departureTick; Status = status; }
    }

    // Every operation returns a new snapshot; previously returned values never change.
    public sealed class MultiSiteCaravanSchedulingAndLockModel
    {
        private readonly List<string> dlcs;
        private readonly List<MultiSiteStock> stocks;
        private readonly List<MultiSiteSchedule> schedules;
        private readonly List<MultiSiteTrip> trips;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs.AsReadOnly(); } }
        public ReadOnlyCollection<MultiSiteStock> Stocks { get { return stocks.AsReadOnly(); } }
        public ReadOnlyCollection<MultiSiteSchedule> Schedules { get { return schedules.AsReadOnly(); } }
        public ReadOnlyCollection<MultiSiteTrip> Trips { get { return trips.AsReadOnly(); } }
        public int ActiveLockCount { get { int n = 0; foreach (MultiSiteTrip t in trips) if (t.Status == MultiSiteTripStatus.Reserved) n++; return n; } }
        public string Digest { get { return MultiSiteCaravanXml.Digest(this); } }

        internal static void CheckId(string value)
        {
            if (value == null) throw new ArgumentNullException("value");
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Invalid identifier");
            foreach (char c in value)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid identifier");
        }
        private static string Key(string a, string b) { return a.Length.ToString(CultureInfo.InvariantCulture) + ":" + a + b; }
        public MultiSiteCaravanSchedulingAndLockModel(IEnumerable<string> dlcs, IEnumerable<MultiSiteStock> stocks, IEnumerable<MultiSiteSchedule> schedules)
            : this(dlcs, stocks, schedules, new MultiSiteTrip[0]) { }
        internal MultiSiteCaravanSchedulingAndLockModel(IEnumerable<string> dlcInput, IEnumerable<MultiSiteStock> stockInput, IEnumerable<MultiSiteSchedule> scheduleInput, IEnumerable<MultiSiteTrip> tripInput)
        {
            if (dlcInput == null || stockInput == null || scheduleInput == null || tripInput == null) throw new ArgumentNullException("inputs");
            dlcs = new List<string>(dlcInput); stocks = new List<MultiSiteStock>(stockInput); schedules = new List<MultiSiteSchedule>(scheduleInput); trips = new List<MultiSiteTrip>(tripInput);
            if (dlcs.Count > 4 || stocks.Count > 10000 || schedules.Count > 10000 || trips.Count > 10000) throw new ArgumentException("Input limit exceeded");
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs)
            {
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC");
                if (!names.Add(d)) throw new ArgumentException("Duplicate DLC");
            }
            dlcs.Sort(StringComparer.Ordinal);
            Dictionary<string, MultiSiteStock> stockMap = new Dictionary<string, MultiSiteStock>(StringComparer.Ordinal);
            foreach (MultiSiteStock s in stocks)
            {
                if (s == null) throw new ArgumentException("Null stock");
                string key = Key(s.SiteId, s.ItemId);
                if (stockMap.ContainsKey(key)) throw new ArgumentException("Duplicate stock");
                stockMap.Add(key, s);
            }
            stocks.Sort(delegate(MultiSiteStock a, MultiSiteStock b) { int c = StringComparer.Ordinal.Compare(a.SiteId, b.SiteId); return c != 0 ? c : StringComparer.Ordinal.Compare(a.ItemId, b.ItemId); });
            Dictionary<string, MultiSiteSchedule> routeMap = new Dictionary<string, MultiSiteSchedule>(StringComparer.Ordinal);
            foreach (MultiSiteSchedule s in schedules)
            {
                if (s == null) throw new ArgumentException("Null schedule");
                if (routeMap.ContainsKey(s.Id)) throw new ArgumentException("Duplicate schedule");
                if (!stockMap.ContainsKey(Key(s.SourceId, s.ItemId)) || !stockMap.ContainsKey(Key(s.DestinationId, s.ItemId))) throw new ArgumentException("Schedule references missing stock");
                routeMap.Add(s.Id, s);
            }
            schedules.Sort(delegate(MultiSiteSchedule a, MultiSiteSchedule b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            names.Clear(); HashSet<string> occurrences = new HashSet<string>(StringComparer.Ordinal); HashSet<string> locks = new HashSet<string>(StringComparer.Ordinal);
            foreach (MultiSiteTrip t in trips)
            {
                if (t == null) throw new ArgumentException("Null trip");
                CheckId(t.Id); CheckId(t.ScheduleId);
                MultiSiteSchedule s;
                if (!names.Add(t.Id) || !routeMap.TryGetValue(t.ScheduleId, out s) || !s.IsDue(t.DepartureTick)) throw new ArgumentException("Invalid trip");
                if (!occurrences.Add(Key(t.ScheduleId, t.DepartureTick.ToString(CultureInfo.InvariantCulture)))) throw new ArgumentException("Duplicate occurrence");
                if (t.Status != MultiSiteTripStatus.Reserved && t.Status != MultiSiteTripStatus.Cancelled && t.Status != MultiSiteTripStatus.Completed) throw new ArgumentException("Invalid status");
                if (t.Status == MultiSiteTripStatus.Reserved && (!locks.Add(Key(s.SourceId, s.ItemId)) || stockMap[Key(s.SourceId, s.ItemId)].Quantity < s.Quantity)) throw new ArgumentException("Invalid inventory lock");
            }
            trips.Sort(delegate(MultiSiteTrip a, MultiSiteTrip b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
        }
        private MultiSiteSchedule FindSchedule(string id)
        {
            CheckId(id); foreach (MultiSiteSchedule s in schedules) if (s.Id == id) return s;
            throw new ArgumentException("Unknown schedule");
        }
        private MultiSiteTrip FindTrip(string id)
        {
            CheckId(id); foreach (MultiSiteTrip t in trips) if (t.Id == id) return t;
            throw new ArgumentException("Unknown trip");
        }
        public MultiSiteCaravanSchedulingAndLockModel Reserve(string tripId, string scheduleId, long departureTick)
        {
            CheckId(tripId); MultiSiteSchedule s = FindSchedule(scheduleId);
            if (!s.IsDue(departureTick)) throw new ArgumentException("Departure is not scheduled");
            List<MultiSiteTrip> next = new List<MultiSiteTrip>(trips);
            next.Add(new MultiSiteTrip(tripId, scheduleId, departureTick, MultiSiteTripStatus.Reserved));
            return new MultiSiteCaravanSchedulingAndLockModel(dlcs, stocks, schedules, next);
        }
        public MultiSiteCaravanSchedulingAndLockModel Cancel(string tripId) { return Finish(tripId, false); }
        public MultiSiteCaravanSchedulingAndLockModel Complete(string tripId) { return Finish(tripId, true); }
        private MultiSiteCaravanSchedulingAndLockModel Finish(string tripId, bool complete)
        {
            MultiSiteTrip trip = FindTrip(tripId);
            if (trip.Status != MultiSiteTripStatus.Reserved) throw new InvalidOperationException("Trip is not reserved");
            MultiSiteSchedule route = FindSchedule(trip.ScheduleId);
            List<MultiSiteStock> nextStocks = new List<MultiSiteStock>();
            foreach (MultiSiteStock stock in stocks)
            {
                int quantity = stock.Quantity;
                if (complete && stock.ItemId == route.ItemId)
                {
                    if (stock.SiteId == route.SourceId) quantity = checked(quantity - route.Quantity);
                    if (stock.SiteId == route.DestinationId) quantity = checked(quantity + route.Quantity);
                }
                nextStocks.Add(new MultiSiteStock(stock.SiteId, stock.ItemId, quantity));
            }
            List<MultiSiteTrip> nextTrips = new List<MultiSiteTrip>();
            foreach (MultiSiteTrip t in trips) nextTrips.Add(t.Id == trip.Id ? new MultiSiteTrip(t.Id, t.ScheduleId, t.DepartureTick, complete ? MultiSiteTripStatus.Completed : MultiSiteTripStatus.Cancelled) : t);
            return new MultiSiteCaravanSchedulingAndLockModel(dlcs, nextStocks, schedules, nextTrips);
        }
        public bool IsLocked(string siteId, string itemId)
        {
            CheckId(siteId); CheckId(itemId);
            foreach (MultiSiteTrip t in trips) if (t.Status == MultiSiteTripStatus.Reserved) { MultiSiteSchedule s = FindSchedule(t.ScheduleId); if (s.SourceId == siteId && s.ItemId == itemId) return true; }
            return false;
        }
    }

    public static class MultiSiteCaravanXml
    {
        private static string Number(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static void Attr(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static string Write(MultiSiteCaravanSchedulingAndLockModel model, string digest)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("multiSiteCaravans"); Attr(w, "version", "1"); if (digest != null) Attr(w, "sha256", digest);
                w.WriteStartElement("dlcs"); foreach (string d in model.Dlcs) { w.WriteStartElement("dlc"); Attr(w, "name", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("stocks"); foreach (MultiSiteStock s in model.Stocks) { w.WriteStartElement("stock"); Attr(w, "site", s.SiteId); Attr(w, "item", s.ItemId); Attr(w, "quantity", Number(s.Quantity)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("schedules"); foreach (MultiSiteSchedule s in model.Schedules) { w.WriteStartElement("schedule"); Attr(w, "id", s.Id); Attr(w, "source", s.SourceId); Attr(w, "destination", s.DestinationId); Attr(w, "item", s.ItemId); Attr(w, "quantity", Number(s.Quantity)); Attr(w, "first", Number(s.FirstTick)); Attr(w, "interval", Number(s.IntervalTicks)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("trips"); foreach (MultiSiteTrip t in model.Trips) { w.WriteStartElement("trip"); Attr(w, "id", t.Id); Attr(w, "schedule", t.ScheduleId); Attr(w, "departure", Number(t.DepartureTick)); Attr(w, "status", t.Status.ToString()); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(MultiSiteCaravanSchedulingAndLockModel model)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Write(model, null));
            using (SHA256 hash = SHA256.Create()) { byte[] result = hash.ComputeHash(bytes); StringBuilder b = new StringBuilder(64); foreach (byte v in result) b.Append(v.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public static string Serialize(MultiSiteCaravanSchedulingAndLockModel model) { return Write(model, Digest(model)); }
        private static void CheckElement(XmlElement e, string name, params string[] attributes)
        {
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attributes.Length) throw new FormatException("Unexpected XML element or attributes");
            foreach (string a in attributes) if (!e.HasAttribute(a)) throw new FormatException("Missing XML attribute");
        }
        private static List<XmlElement> Children(XmlElement parent)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode n in parent.ChildNodes) { XmlElement e = n as XmlElement; if (e == null) throw new FormatException("Unexpected XML content"); result.Add(e); }
            return result;
        }
        private static long ParseLong(string value)
        {
            long n; if (!Int64.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || Number(n) != value) throw new FormatException("Invalid number"); return n;
        }
        private static int ParseInt(string value) { long n = ParseLong(value); if (n > Int32.MaxValue) throw new FormatException("Number out of range"); return (int)n; }
        public static MultiSiteCaravanSchedulingAndLockModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid XML length");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.IgnoreWhitespace = true;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; CheckElement(root, "multiSiteCaravans", "version", "sha256");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version");
            List<XmlElement> groups = Children(root);
            if (groups.Count != 4) throw new FormatException("Invalid groups");
            CheckElement(groups[0], "dlcs"); CheckElement(groups[1], "stocks"); CheckElement(groups[2], "schedules"); CheckElement(groups[3], "trips");
            List<string> dlcs = new List<string>(); List<MultiSiteStock> stocks = new List<MultiSiteStock>(); List<MultiSiteSchedule> schedules = new List<MultiSiteSchedule>(); List<MultiSiteTrip> trips = new List<MultiSiteTrip>();
            foreach (XmlElement e in Children(groups[0])) { CheckElement(e, "dlc", "name"); if (Children(e).Count != 0) throw new FormatException("Unexpected content"); dlcs.Add(e.GetAttribute("name")); }
            foreach (XmlElement e in Children(groups[1])) { CheckElement(e, "stock", "site", "item", "quantity"); if (Children(e).Count != 0) throw new FormatException("Unexpected content"); stocks.Add(new MultiSiteStock(e.GetAttribute("site"), e.GetAttribute("item"), ParseInt(e.GetAttribute("quantity")))); }
            foreach (XmlElement e in Children(groups[2])) { CheckElement(e, "schedule", "id", "source", "destination", "item", "quantity", "first", "interval"); if (Children(e).Count != 0) throw new FormatException("Unexpected content"); schedules.Add(new MultiSiteSchedule(e.GetAttribute("id"), e.GetAttribute("source"), e.GetAttribute("destination"), e.GetAttribute("item"), ParseInt(e.GetAttribute("quantity")), ParseLong(e.GetAttribute("first")), ParseLong(e.GetAttribute("interval")))); }
            foreach (XmlElement e in Children(groups[3]))
            {
                CheckElement(e, "trip", "id", "schedule", "departure", "status"); if (Children(e).Count != 0) throw new FormatException("Unexpected content");
                string status = e.GetAttribute("status"); MultiSiteTripStatus parsed;
                if (status == "Reserved") parsed = MultiSiteTripStatus.Reserved; else if (status == "Cancelled") parsed = MultiSiteTripStatus.Cancelled; else if (status == "Completed") parsed = MultiSiteTripStatus.Completed; else throw new FormatException("Invalid status");
                trips.Add(new MultiSiteTrip(e.GetAttribute("id"), e.GetAttribute("schedule"), ParseLong(e.GetAttribute("departure")), parsed));
            }
            MultiSiteCaravanSchedulingAndLockModel model = new MultiSiteCaravanSchedulingAndLockModel(dlcs, stocks, schedules, trips);
            if (!String.Equals(root.GetAttribute("sha256"), Digest(model), StringComparison.Ordinal)) throw new FormatException("Digest mismatch");
            return model;
        }
    }
}
