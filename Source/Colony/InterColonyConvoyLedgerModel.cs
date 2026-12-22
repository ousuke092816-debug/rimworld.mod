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
    // Quantities, unit weights and escort strength are integral caller-defined units.
    public sealed class InterColonyRoute
    {
        public string Id { get; private set; }
        public string SiteId { get; private set; }
        public long FirstTick { get; private set; }
        public long Period { get; private set; }
        public InterColonyRoute(string id, string siteId, long firstTick, long period)
        {
            InterColonyConvoyLedgerModel.CheckText(id); InterColonyConvoyLedgerModel.CheckText(siteId);
            if (firstTick < 0 || period <= 0) throw new ArgumentOutOfRangeException("period");
            Id = id; SiteId = siteId; FirstTick = firstTick; Period = period;
        }
        public long DueTick(long sequence)
        {
            if (sequence < 0) throw new ArgumentOutOfRangeException("sequence");
            return checked(FirstTick + checked(Period * sequence));
        }
    }

    public sealed class InterColonyCargo
    {
        public string ItemId { get; private set; }
        public long Quantity { get; private set; }
        public long UnitWeight { get; private set; }
        public InterColonyCargo(string itemId, long quantity, long unitWeight)
        {
            InterColonyConvoyLedgerModel.CheckText(itemId);
            if (quantity <= 0 || unitWeight <= 0) throw new ArgumentOutOfRangeException("quantity");
            checked { long ignored = quantity * unitWeight; if (ignored < 0) throw new OverflowException(); }
            ItemId = itemId; Quantity = quantity; UnitWeight = unitWeight;
        }
    }

    public sealed class InterColonyLoss
    {
        public string ItemId { get; private set; }
        public long Quantity { get; private set; }
        public InterColonyLoss(string itemId, long quantity)
        {
            InterColonyConvoyLedgerModel.CheckText(itemId);
            if (quantity <= 0) throw new ArgumentOutOfRangeException("quantity");
            ItemId = itemId; Quantity = quantity;
        }
    }

    public sealed class InterColonyCargoBalance
    {
        public string ItemId { get; private set; }
        public long Loaded { get; private set; }
        public long Lost { get; private set; }
        public long Remaining { get { return Loaded - Lost; } }
        public long UnitWeight { get; private set; }
        internal InterColonyCargoBalance(string id, long loaded, long lost, long weight)
        { ItemId = id; Loaded = loaded; Lost = lost; UnitWeight = weight; }
    }

    public sealed class InterColonyVoyageBalance
    {
        public string VoyageId { get; internal set; }
        public string RouteId { get; internal set; }
        public long Sequence { get; internal set; }
        public bool Outbound { get; internal set; }
        public long DepartureTick { get; internal set; }
        public long LastTick { get; internal set; }
        public long Capacity { get; internal set; }
        public long LoadedWeight { get; internal set; }
        public long LostWeight { get; internal set; }
        public long RemainingWeight { get { return LoadedWeight - LostWeight; } }
        public long InitialEscort { get; internal set; }
        public long EscortLost { get; internal set; }
        public long RemainingEscort { get { return InitialEscort - EscortLost; } }
        public bool Arrived { get; internal set; }
        public ReadOnlyCollection<InterColonyCargoBalance> Cargo { get; internal set; }
    }

    public sealed class InterColonyConvoyLedgerModel
    {
        private sealed class Record
        {
            internal string Kind, Id, Voyage, Route;
            internal long Sequence, Tick, Capacity, Escort;
            internal bool Outbound;
            internal List<InterColonyCargo> Cargo = new List<InterColonyCargo>();
            internal List<InterColonyLoss> Losses = new List<InterColonyLoss>();
        }
        private readonly string home;
        private readonly List<InterColonyRoute> routes;
        private readonly List<Record> records;
        public string HomeId { get { return home; } }
        public ReadOnlyCollection<InterColonyRoute> Routes { get { return routes.AsReadOnly(); } }
        public int EventCount { get { return records.Count; } }

        internal static void CheckText(string value)
        {
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim() || value.Length > 256 ||
                value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid identifier");
            try { XmlConvert.VerifyXmlChars(value); } catch (XmlException e) { throw new ArgumentException("Invalid identifier", e); }
        }
        public InterColonyConvoyLedgerModel(string homeId, IEnumerable<InterColonyRoute> sourceRoutes)
        {
            CheckText(homeId);
            if (sourceRoutes == null) throw new ArgumentNullException("sourceRoutes");
            home = homeId; routes = new List<InterColonyRoute>(); records = new List<Record>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> sites = new HashSet<string>(StringComparer.Ordinal);
            foreach (InterColonyRoute route in sourceRoutes)
            {
                if (route == null || route.SiteId == home || !ids.Add(route.Id) || !sites.Add(route.SiteId))
                    throw new ArgumentException("Invalid or duplicate route");
                routes.Add(route);
            }
            if (routes.Count == 0) throw new ArgumentException("At least one route is required");
            routes.Sort(delegate(InterColonyRoute a, InterColonyRoute b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
        }
        private InterColonyConvoyLedgerModel(InterColonyConvoyLedgerModel source)
        { home = source.home; routes = new List<InterColonyRoute>(source.routes); records = new List<Record>(source.records); }

        public InterColonyConvoyLedgerModel Depart(string eventId, string routeId, long sequence, bool outbound, long tick, long capacity, long escort, IEnumerable<InterColonyCargo> cargo)
        {
            CheckText(eventId); CheckText(routeId);
            if (sequence < 0 || tick < 0 || capacity <= 0 || escort < 0) throw new ArgumentOutOfRangeException("departure");
            if (cargo == null) throw new ArgumentNullException("cargo");
            Record r = new Record { Kind = "depart", Id = eventId, Voyage = eventId, Route = routeId, Sequence = sequence, Outbound = outbound, Tick = tick, Capacity = capacity, Escort = escort };
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            long weight = 0;
            foreach (InterColonyCargo item in cargo)
            {
                if (item == null || !ids.Add(item.ItemId)) throw new ArgumentException("Invalid or duplicate cargo");
                weight = checked(weight + checked(item.Quantity * item.UnitWeight)); r.Cargo.Add(item);
            }
            if (r.Cargo.Count == 0 || weight > capacity) throw new ArgumentException("Invalid cargo weight");
            r.Cargo.Sort(delegate(InterColonyCargo a, InterColonyCargo b) { return StringComparer.Ordinal.Compare(a.ItemId, b.ItemId); });
            return Append(r);
        }
        public InterColonyConvoyLedgerModel Attack(string eventId, string voyageId, long tick, long escortLoss, IEnumerable<InterColonyLoss> losses)
        {
            CheckText(eventId); CheckText(voyageId);
            if (tick < 0 || escortLoss < 0) throw new ArgumentOutOfRangeException("attack");
            if (losses == null) throw new ArgumentNullException("losses");
            Record r = new Record { Kind = "attack", Id = eventId, Voyage = voyageId, Tick = tick, Escort = escortLoss };
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (InterColonyLoss item in losses)
            { if (item == null || !ids.Add(item.ItemId)) throw new ArgumentException("Invalid or duplicate loss"); r.Losses.Add(item); }
            r.Losses.Sort(delegate(InterColonyLoss a, InterColonyLoss b) { return StringComparer.Ordinal.Compare(a.ItemId, b.ItemId); });
            return Append(r);
        }
        public InterColonyConvoyLedgerModel Arrive(string eventId, string voyageId, long tick)
        {
            CheckText(eventId); CheckText(voyageId);
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            return Append(new Record { Kind = "arrive", Id = eventId, Voyage = voyageId, Tick = tick });
        }
        private InterColonyConvoyLedgerModel Append(Record record)
        {
            foreach (Record old in records)
                if (old.Id == record.Id)
                {
                    if (RecordXml(old) == RecordXml(record)) return this;
                    throw new ArgumentException("Event identifier already used with different data");
                }
            if (record.Kind == "depart")
            {
                InterColonyRoute route = routes.Find(delegate(InterColonyRoute r) { return r.Id == record.Route; });
                if (route == null || route.DueTick(record.Sequence) != record.Tick) throw new ArgumentException("Departure is not scheduled");
                foreach (Record old in records)
                    if (old.Kind == "depart" && old.Route == record.Route && old.Sequence == record.Sequence && old.Outbound == record.Outbound)
                        throw new ArgumentException("Duplicate scheduled departure");
            }
            else
            {
                InterColonyVoyageBalance balance = GetVoyage(record.Voyage);
                if (balance.Arrived || record.Tick < balance.LastTick) throw new ArgumentException("Invalid event order");
                if (record.Kind == "attack")
                {
                    if (record.Escort > balance.RemainingEscort) throw new ArgumentException("Escort loss exceeds remaining strength");
                    foreach (InterColonyLoss loss in record.Losses)
                    {
                        InterColonyCargoBalance found = null;
                        foreach (InterColonyCargoBalance item in balance.Cargo) if (item.ItemId == loss.ItemId) found = item;
                        if (found == null || loss.Quantity > found.Remaining) throw new ArgumentException("Cargo loss exceeds remaining quantity");
                    }
                }
            }
            InterColonyConvoyLedgerModel next = new InterColonyConvoyLedgerModel(this); next.records.Add(record); return next;
        }
        public InterColonyVoyageBalance GetVoyage(string voyageId)
        {
            CheckText(voyageId);
            Record start = records.Find(delegate(Record r) { return r.Kind == "depart" && r.Id == voyageId; });
            if (start == null) throw new ArgumentException("Unknown voyage");
            Dictionary<string, long> losses = new Dictionary<string, long>(StringComparer.Ordinal);
            long escortLost = 0, lostWeight = 0, loadedWeight = 0, last = start.Tick; bool arrived = false;
            foreach (InterColonyCargo item in start.Cargo) { losses.Add(item.ItemId, 0); loadedWeight = checked(loadedWeight + checked(item.Quantity * item.UnitWeight)); }
            foreach (Record r in records)
            {
                if (r.Kind == "depart" || r.Voyage != voyageId) continue;
                last = r.Tick;
                if (r.Kind == "arrive") arrived = true;
                else { escortLost = checked(escortLost + r.Escort); foreach (InterColonyLoss item in r.Losses) losses[item.ItemId] = checked(losses[item.ItemId] + item.Quantity); }
            }
            List<InterColonyCargoBalance> cargo = new List<InterColonyCargoBalance>();
            foreach (InterColonyCargo item in start.Cargo)
            { long n = losses[item.ItemId]; lostWeight = checked(lostWeight + checked(n * item.UnitWeight)); cargo.Add(new InterColonyCargoBalance(item.ItemId, item.Quantity, n, item.UnitWeight)); }
            return new InterColonyVoyageBalance { VoyageId = voyageId, RouteId = start.Route, Sequence = start.Sequence, Outbound = start.Outbound, DepartureTick = start.Tick, LastTick = last, Capacity = start.Capacity, LoadedWeight = loadedWeight, LostWeight = lostWeight, InitialEscort = start.Escort, EscortLost = escortLost, Arrived = arrived, Cargo = cargo.AsReadOnly() };
        }

        private static string Number(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static void Attr(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static void WriteRecord(XmlWriter w, Record r)
        {
            w.WriteStartElement(r.Kind); Attr(w, "id", r.Id);
            if (r.Kind == "depart")
            {
                Attr(w, "route", r.Route); Attr(w, "sequence", Number(r.Sequence)); Attr(w, "outbound", r.Outbound ? "true" : "false"); Attr(w, "tick", Number(r.Tick)); Attr(w, "capacity", Number(r.Capacity)); Attr(w, "escort", Number(r.Escort));
                foreach (InterColonyCargo c in r.Cargo) { w.WriteStartElement("cargo"); Attr(w, "id", c.ItemId); Attr(w, "quantity", Number(c.Quantity)); Attr(w, "weight", Number(c.UnitWeight)); w.WriteEndElement(); }
            }
            else
            {
                Attr(w, "voyage", r.Voyage); Attr(w, "tick", Number(r.Tick));
                if (r.Kind == "attack") { Attr(w, "escortLoss", Number(r.Escort)); foreach (InterColonyLoss l in r.Losses) { w.WriteStartElement("loss"); Attr(w, "id", l.ItemId); Attr(w, "quantity", Number(l.Quantity)); w.WriteEndElement(); } }
            }
            w.WriteEndElement();
        }
        private static XmlWriter Writer(StringBuilder text)
        { return XmlWriter.Create(text, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize }); }
        private static string RecordXml(Record r)
        { StringBuilder b = new StringBuilder(); using (XmlWriter w = Writer(b)) { WriteRecord(w, r); } return b.ToString(); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder(); using (XmlWriter w = Writer(b))
            {
                w.WriteStartElement("ledger"); Attr(w, "version", "1"); Attr(w, "home", home);
                foreach (InterColonyRoute r in routes) { w.WriteStartElement("route"); Attr(w, "id", r.Id); Attr(w, "site", r.SiteId); Attr(w, "first", Number(r.FirstTick)); Attr(w, "period", Number(r.Period)); w.WriteEndElement(); }
                foreach (Record r in records) WriteRecord(w, r);
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Payload()); byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(bytes);
            StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
        }
        public string ToXml()
        {
            StringBuilder b = new StringBuilder(); using (XmlWriter w = Writer(b)) { w.WriteStartElement("snapshot"); Attr(w, "sha256", Digest()); w.WriteRaw(Payload()); w.WriteEndElement(); } return b.ToString();
        }
        private static string Required(XmlElement e, string key)
        { if (!e.HasAttribute(key)) throw new FormatException("Missing attribute: " + key); return e.GetAttribute(key); }
        private static long ParseNumber(XmlElement e, string key)
        { return Int64.Parse(Required(e, key), NumberStyles.None, CultureInfo.InvariantCulture); }
        public static InterColonyConvoyLedgerModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot");
            string expected = Required(root, "sha256"); XmlElement ledger = root.FirstChild as XmlElement;
            if (ledger == null || ledger.Name != "ledger" || Required(ledger, "version") != "1") throw new FormatException("Invalid ledger");
            List<InterColonyRoute> parsedRoutes = new List<InterColonyRoute>(); List<XmlElement> events = new List<XmlElement>(); bool sawEvent = false;
            foreach (XmlNode node in ledger.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Invalid ledger child");
                if (e.Name == "route" && !sawEvent) parsedRoutes.Add(new InterColonyRoute(Required(e, "id"), Required(e, "site"), ParseNumber(e, "first"), ParseNumber(e, "period")));
                else { sawEvent = true; events.Add(e); }
            }
            InterColonyConvoyLedgerModel result = new InterColonyConvoyLedgerModel(Required(ledger, "home"), parsedRoutes);
            foreach (XmlElement e in events)
            {
                string id = Required(e, "id");
                if (e.Name == "depart")
                {
                    List<InterColonyCargo> cargo = new List<InterColonyCargo>();
                    foreach (XmlNode n in e.ChildNodes) { XmlElement c = n as XmlElement; if (c == null || c.Name != "cargo") throw new FormatException("Invalid cargo"); cargo.Add(new InterColonyCargo(Required(c, "id"), ParseNumber(c, "quantity"), ParseNumber(c, "weight"))); }
                    string direction = Required(e, "outbound"); if (direction != "true" && direction != "false") throw new FormatException("Invalid direction");
                    result = result.Depart(id, Required(e, "route"), ParseNumber(e, "sequence"), direction == "true", ParseNumber(e, "tick"), ParseNumber(e, "capacity"), ParseNumber(e, "escort"), cargo);
                }
                else if (e.Name == "attack")
                {
                    List<InterColonyLoss> loss = new List<InterColonyLoss>();
                    foreach (XmlNode n in e.ChildNodes) { XmlElement c = n as XmlElement; if (c == null || c.Name != "loss") throw new FormatException("Invalid loss"); loss.Add(new InterColonyLoss(Required(c, "id"), ParseNumber(c, "quantity"))); }
                    result = result.Attack(id, Required(e, "voyage"), ParseNumber(e, "tick"), ParseNumber(e, "escortLoss"), loss);
                }
                else if (e.Name == "arrive") result = result.Arrive(id, Required(e, "voyage"), ParseNumber(e, "tick"));
                else throw new FormatException("Invalid event");
            }
            if (expected != result.Digest() || xml != result.ToXml()) throw new FormatException("Digest mismatch or noncanonical XML");
            return result;
        }
    }
}
