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
    public enum ConvoySiteKind { DirectCity = 0, DelegatedSite = 1 }

    public sealed class ConvoySiteStock
    {
        public string SiteId { get; private set; }
        public ConvoySiteKind Kind { get; private set; }
        public string ItemId { get; private set; }
        public int Available { get; private set; }
        public int Reserve { get; private set; }
        public int Target { get; private set; }
        public int UnitWeight { get; private set; }
        public int UnitSlots { get; private set; }
        public ConvoySiteStock(string siteId, ConvoySiteKind kind, string itemId, int available, int reserve, int target, int unitWeight, int unitSlots)
        {
            ConvoyScheduleOptimizerModel.CheckId(siteId); ConvoyScheduleOptimizerModel.CheckId(itemId);
            if (kind != ConvoySiteKind.DirectCity && kind != ConvoySiteKind.DelegatedSite) throw new ArgumentException("Invalid site kind");
            if (available < 0 || reserve < 0 || target < reserve || unitWeight <= 0 || unitSlots <= 0) throw new ArgumentOutOfRangeException("stock");
            SiteId = siteId; Kind = kind; ItemId = itemId; Available = available; Reserve = reserve; Target = target; UnitWeight = unitWeight; UnitSlots = unitSlots;
        }
    }

    public sealed class ConvoyCaravan
    {
        public string Id { get; private set; }
        public string HomeSiteId { get; private set; }
        public int WeightCapacity { get; private set; }
        public int SlotCapacity { get; private set; }
        public long AvailableTick { get; private set; }
        public ConvoyCaravan(string id, string homeSiteId, int weightCapacity, int slotCapacity, long availableTick)
        {
            ConvoyScheduleOptimizerModel.CheckId(id); ConvoyScheduleOptimizerModel.CheckId(homeSiteId);
            if (weightCapacity <= 0 || slotCapacity <= 0 || availableTick < 0) throw new ArgumentOutOfRangeException("capacity");
            Id = id; HomeSiteId = homeSiteId; WeightCapacity = weightCapacity; SlotCapacity = slotCapacity; AvailableTick = availableTick;
        }
    }

    public sealed class ConvoyPeriodicRoute
    {
        public string Id { get; private set; }
        public string SourceSiteId { get; private set; }
        public string DestinationSiteId { get; private set; }
        public string ItemId { get; private set; }
        public long FirstTick { get; private set; }
        public long IntervalTicks { get; private set; }
        public long TravelTicks { get; private set; }
        public bool Winter { get; private set; }
        public int WinterMultiplierBasisPoints { get; private set; }
        public ConvoyPeriodicRoute(string id, string sourceSiteId, string destinationSiteId, string itemId, long firstTick, long intervalTicks, long travelTicks, bool winter, int winterMultiplierBasisPoints)
        {
            ConvoyScheduleOptimizerModel.CheckId(id); ConvoyScheduleOptimizerModel.CheckId(sourceSiteId); ConvoyScheduleOptimizerModel.CheckId(destinationSiteId); ConvoyScheduleOptimizerModel.CheckId(itemId);
            if (sourceSiteId == destinationSiteId || firstTick < 0 || intervalTicks <= 0 || travelTicks <= 0 || winterMultiplierBasisPoints < 10000 || winterMultiplierBasisPoints > 100000) throw new ArgumentException("Invalid route");
            Id = id; SourceSiteId = sourceSiteId; DestinationSiteId = destinationSiteId; ItemId = itemId; FirstTick = firstTick; IntervalTicks = intervalTicks; TravelTicks = travelTicks; Winter = winter; WinterMultiplierBasisPoints = winterMultiplierBasisPoints;
        }
        public long OneWayTicks { get { return Winter ? checked((checked(TravelTicks * WinterMultiplierBasisPoints) + 9999) / 10000) : TravelTicks; } }
    }

    public sealed class ConvoyDispatch
    {
        public string RouteId { get; private set; }
        public string CaravanId { get; private set; }
        public int Quantity { get; private set; }
        public long DepartureTick { get; private set; }
        public long ArrivalTick { get; private set; }
        public long ReturnTick { get; private set; }
        internal ConvoyDispatch(string route, string caravan, int quantity, long departure, long arrival, long returning) { RouteId = route; CaravanId = caravan; Quantity = quantity; DepartureTick = departure; ArrivalTick = arrival; ReturnTick = returning; }
    }

    public sealed class ConvoyBottleneck
    {
        public string SiteId { get; private set; }
        public string ItemId { get; private set; }
        public int UnallocatedDeficit { get; private set; }
        internal ConvoyBottleneck(string site, string item, int deficit) { SiteId = site; ItemId = item; UnallocatedDeficit = deficit; }
    }

    public sealed class ConvoyScheduleOptimizerModel
    {
        private readonly List<ConvoySiteStock> stocks;
        private readonly List<ConvoyCaravan> caravans;
        private readonly List<ConvoyPeriodicRoute> routes;
        private readonly List<ConvoyDispatch> dispatches = new List<ConvoyDispatch>();
        private readonly List<ConvoyBottleneck> alerts = new List<ConvoyBottleneck>();
        public long HorizonTick { get; private set; }
        public ReadOnlyCollection<ConvoySiteStock> Stocks { get { return stocks.AsReadOnly(); } }
        public ReadOnlyCollection<ConvoyCaravan> Caravans { get { return caravans.AsReadOnly(); } }
        public ReadOnlyCollection<ConvoyPeriodicRoute> Routes { get { return routes.AsReadOnly(); } }
        public ReadOnlyCollection<ConvoyDispatch> Dispatches { get { return dispatches.AsReadOnly(); } }
        public ReadOnlyCollection<ConvoyBottleneck> Bottlenecks { get { return alerts.AsReadOnly(); } }
        public string StateDigest { get { return ConvoyScheduleXmlCodec.Digest(this); } }
        internal static void CheckId(string id) { if (String.IsNullOrWhiteSpace(id) || id.Length > 128) throw new ArgumentException("Invalid identifier"); XmlConvert.VerifyXmlChars(id); }
        private static string Key(string site, string item) { return site.Length.ToString(CultureInfo.InvariantCulture) + ":" + site + item; }
        public ConvoyScheduleOptimizerModel(long horizonTick, IEnumerable<ConvoySiteStock> stock, IEnumerable<ConvoyCaravan> fleet, IEnumerable<ConvoyPeriodicRoute> periodicRoutes)
        {
            if (horizonTick < 0) throw new ArgumentOutOfRangeException("horizonTick");
            if (stock == null || fleet == null || periodicRoutes == null) throw new ArgumentNullException("inputs");
            HorizonTick = horizonTick; stocks = new List<ConvoySiteStock>(stock); caravans = new List<ConvoyCaravan>(fleet); routes = new List<ConvoyPeriodicRoute>(periodicRoutes);
            if (stocks.Count > 1000 || caravans.Count > 1000 || routes.Count > 1000) throw new ArgumentException("Input limit exceeded");
            foreach (ConvoySiteStock x in stocks) if (x == null) throw new ArgumentException("Null stock");
            foreach (ConvoyCaravan x in caravans) if (x == null) throw new ArgumentException("Null caravan");
            foreach (ConvoyPeriodicRoute x in routes) if (x == null) throw new ArgumentException("Null route");
            stocks.Sort(delegate(ConvoySiteStock a, ConvoySiteStock b) { int c = StringComparer.Ordinal.Compare(a.SiteId, b.SiteId); return c != 0 ? c : StringComparer.Ordinal.Compare(a.ItemId, b.ItemId); });
            caravans.Sort(delegate(ConvoyCaravan a, ConvoyCaravan b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            routes.Sort(delegate(ConvoyPeriodicRoute a, ConvoyPeriodicRoute b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            Plan();
        }
        private void Plan()
        {
            Dictionary<string, ConvoySiteStock> byKey = new Dictionary<string, ConvoySiteStock>(StringComparer.Ordinal);
            Dictionary<string, ConvoySiteKind> siteKinds = new Dictionary<string, ConvoySiteKind>(StringComparer.Ordinal);
            Dictionary<string, ConvoySiteStock> itemSpecs = new Dictionary<string, ConvoySiteStock>(StringComparer.Ordinal);
            Dictionary<string, int> surplus = new Dictionary<string, int>(StringComparer.Ordinal), deficit = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (ConvoySiteStock s in stocks) {
                string k = Key(s.SiteId, s.ItemId); if (byKey.ContainsKey(k)) throw new ArgumentException("Duplicate stock"); byKey.Add(k, s);
                ConvoySiteKind kind; if (siteKinds.TryGetValue(s.SiteId, out kind) && kind != s.Kind) throw new ArgumentException("Conflicting site kind"); siteKinds[s.SiteId] = s.Kind;
                ConvoySiteStock spec; if (itemSpecs.TryGetValue(s.ItemId, out spec) && (spec.UnitWeight != s.UnitWeight || spec.UnitSlots != s.UnitSlots)) throw new ArgumentException("Conflicting item specification"); itemSpecs[s.ItemId] = s;
                surplus[k] = Math.Max(0, s.Available - Math.Max(s.Reserve, s.Target)); deficit[k] = Math.Max(0, s.Target - s.Available);
            }
            Dictionary<string, long> ready = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (ConvoyCaravan c in caravans) { if (!siteKinds.ContainsKey(c.HomeSiteId) || ready.ContainsKey(c.Id)) throw new ArgumentException("Invalid caravan identity or home"); ready.Add(c.Id, c.AvailableTick); }
            HashSet<string> routeIds = new HashSet<string>(StringComparer.Ordinal); long opportunities = 0;
            foreach (ConvoyPeriodicRoute r in routes) {
                if (!routeIds.Add(r.Id) || !byKey.ContainsKey(Key(r.SourceSiteId, r.ItemId)) || !byKey.ContainsKey(Key(r.DestinationSiteId, r.ItemId))) throw new ArgumentException("Invalid route identity or stock");
                if (r.FirstTick <= HorizonTick) { long n = (HorizonTick - r.FirstTick) / r.IntervalTicks; if (n >= 100000 || opportunities > 99999 - n) throw new ArgumentException("Schedule limit exceeded"); opportunities += n + 1; }
                long duration = r.OneWayTicks; checked { long lastReturn = HorizonTick + duration * 2; if (lastReturn < 0) throw new OverflowException(); }
            }
            long[] next = new long[routes.Count]; bool[] active = new bool[routes.Count];
            for (int i = 0; i < routes.Count; i++) { next[i] = routes[i].FirstTick; active[i] = next[i] <= HorizonTick; }
            while (true) {
                int index = -1; for (int i = 0; i < routes.Count; i++) if (active[i] && (index < 0 || next[i] < next[index])) index = i;
                if (index < 0) break;
                ConvoyPeriodicRoute r = routes[index]; long tick = next[index]; string sk = Key(r.SourceSiteId, r.ItemId), dk = Key(r.DestinationSiteId, r.ItemId); ConvoySiteStock s = byKey[sk];
                foreach (ConvoyCaravan c in caravans) {
                    if (c.HomeSiteId != r.SourceSiteId || ready[c.Id] > tick || surplus[sk] == 0 || deficit[dk] == 0) continue;
                    int quantity = Math.Min(Math.Min(surplus[sk], deficit[dk]), Math.Min(c.WeightCapacity / s.UnitWeight, c.SlotCapacity / s.UnitSlots)); if (quantity <= 0) continue;
                    long arrival = checked(tick + r.OneWayTicks), returning = checked(arrival + r.OneWayTicks);
                    if (dispatches.Count == 100000) throw new ArgumentException("Dispatch limit exceeded");
                    dispatches.Add(new ConvoyDispatch(r.Id, c.Id, quantity, tick, arrival, returning)); ready[c.Id] = returning; surplus[sk] -= quantity; deficit[dk] -= quantity;
                }
                if (r.IntervalTicks > HorizonTick - tick) active[index] = false; else next[index] = tick + r.IntervalTicks;
            }
            foreach (ConvoySiteStock s in stocks) { int remaining = deficit[Key(s.SiteId, s.ItemId)]; if (remaining > 0) alerts.Add(new ConvoyBottleneck(s.SiteId, s.ItemId, remaining)); }
        }
    }

    public static class ConvoyScheduleXmlCodec
    {
        private static readonly CultureInfo C = CultureInfo.InvariantCulture;
        private static string N(long value) { return value.ToString(C); }
        private static void A(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static string Canonical(ConvoyScheduleOptimizerModel m, string digest)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings)) {
                w.WriteStartElement("ConvoySchedule"); A(w, "version", "1"); A(w, "horizon", N(m.HorizonTick)); if (digest != null) A(w, "StateDigest", digest);
                foreach (ConvoySiteStock s in m.Stocks) { w.WriteStartElement("Stock"); A(w,"site",s.SiteId); A(w,"kind",N((int)s.Kind)); A(w,"item",s.ItemId); A(w,"available",N(s.Available)); A(w,"reserve",N(s.Reserve)); A(w,"target",N(s.Target)); A(w,"weight",N(s.UnitWeight)); A(w,"slots",N(s.UnitSlots)); w.WriteEndElement(); }
                foreach (ConvoyCaravan c in m.Caravans) { w.WriteStartElement("Caravan"); A(w,"id",c.Id); A(w,"home",c.HomeSiteId); A(w,"weight",N(c.WeightCapacity)); A(w,"slots",N(c.SlotCapacity)); A(w,"ready",N(c.AvailableTick)); w.WriteEndElement(); }
                foreach (ConvoyPeriodicRoute r in m.Routes) { w.WriteStartElement("Route"); A(w,"id",r.Id); A(w,"source",r.SourceSiteId); A(w,"destination",r.DestinationSiteId); A(w,"item",r.ItemId); A(w,"first",N(r.FirstTick)); A(w,"interval",N(r.IntervalTicks)); A(w,"travel",N(r.TravelTicks)); A(w,"winter",r.Winter ? "true" : "false"); A(w,"multiplier",N(r.WinterMultiplierBasisPoints)); w.WriteEndElement(); }
                foreach (ConvoyDispatch d in m.Dispatches) { w.WriteStartElement("Dispatch"); A(w,"route",d.RouteId); A(w,"caravan",d.CaravanId); A(w,"quantity",N(d.Quantity)); A(w,"departure",N(d.DepartureTick)); A(w,"arrival",N(d.ArrivalTick)); A(w,"return",N(d.ReturnTick)); w.WriteEndElement(); }
                foreach (ConvoyBottleneck x in m.Bottlenecks) { w.WriteStartElement("Bottleneck"); A(w,"site",x.SiteId); A(w,"item",x.ItemId); A(w,"deficit",N(x.UnallocatedDeficit)); w.WriteEndElement(); }
                w.WriteEndElement();
            } return b.ToString();
        }
        internal static string Digest(ConvoyScheduleOptimizerModel m) { using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Canonical(m, null))); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", C)); return b.ToString(); } }
        public static string Serialize(ConvoyScheduleOptimizerModel model) { if (model == null) throw new ArgumentNullException("model"); string xml = Canonical(model, Digest(model)); if (xml.Length > 64000000) throw new InvalidOperationException("XML limit exceeded"); return xml; }
        private static string V(XmlElement e, string name) { if (!e.HasAttribute(name)) throw new FormatException("Missing attribute " + name); return e.GetAttribute(name); }
        private static int I(XmlElement e, string name) { return Int32.Parse(V(e, name), NumberStyles.None, C); }
        private static long L(XmlElement e, string name) { return Int64.Parse(V(e, name), NumberStyles.None, C); }
        public static ConvoyScheduleOptimizerModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml"); if (xml.Length > 64000000) throw new FormatException("XML limit exceeded");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 64000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "ConvoySchedule" || V(root,"version") != "1") throw new FormatException("Invalid root");
            List<ConvoySiteStock> stocks = new List<ConvoySiteStock>(); List<ConvoyCaravan> fleet = new List<ConvoyCaravan>(); List<ConvoyPeriodicRoute> routes = new List<ConvoyPeriodicRoute>();
            foreach (XmlNode n in root.ChildNodes) {
                XmlElement e = n as XmlElement; if (e == null) throw new FormatException("Invalid node");
                if (e.Name == "Stock") stocks.Add(new ConvoySiteStock(V(e,"site"), (ConvoySiteKind)I(e,"kind"), V(e,"item"), I(e,"available"), I(e,"reserve"), I(e,"target"), I(e,"weight"), I(e,"slots")));
                else if (e.Name == "Caravan") fleet.Add(new ConvoyCaravan(V(e,"id"), V(e,"home"), I(e,"weight"), I(e,"slots"), L(e,"ready")));
                else if (e.Name == "Route") { string winter = V(e,"winter"); if (winter != "true" && winter != "false") throw new FormatException("Invalid winter"); routes.Add(new ConvoyPeriodicRoute(V(e,"id"),V(e,"source"),V(e,"destination"),V(e,"item"),L(e,"first"),L(e,"interval"),L(e,"travel"),winter == "true",I(e,"multiplier"))); }
                else if (e.Name != "Dispatch" && e.Name != "Bottleneck") throw new FormatException("Invalid element");
            }
            ConvoyScheduleOptimizerModel model = new ConvoyScheduleOptimizerModel(L(root,"horizon"), stocks, fleet, routes);
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical or inconsistent schedule"); return model;
        }
    }
}
