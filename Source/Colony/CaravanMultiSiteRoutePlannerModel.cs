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
    public sealed class CaravanRoute282
    {
        public string Id { get; private set; }
        public string Source { get; private set; }
        public string Destination { get; private set; }
        public string Item { get; private set; }
        public int Requested { get; private set; }
        public int Capacity { get; private set; }
        public long FirstTick { get; private set; }
        public long Interval { get; private set; }
        public long LastOccurrence { get; private set; }
        public CaravanRoute282(string id, string source, string destination, string item, int requested, int capacity, long firstTick, long interval, long lastOccurrence)
        {
            CaravanMultiSiteRoutePlannerModel.Id(id); CaravanMultiSiteRoutePlannerModel.Id(source); CaravanMultiSiteRoutePlannerModel.Id(destination); CaravanMultiSiteRoutePlannerModel.Id(item);
            if (source == destination || requested <= 0 || capacity <= 0 || firstTick < 0 || interval <= 0 || lastOccurrence < -1 || (lastOccurrence >= 0 && (lastOccurrence < firstTick || (lastOccurrence - firstTick) % interval != 0))) throw new ArgumentException("Invalid route");
            Id=id; Source=source; Destination=destination; Item=item; Requested=requested; Capacity=capacity; FirstTick=firstTick; Interval=interval; LastOccurrence=lastOccurrence;
        }
        internal CaravanRoute282 Dispatched(long tick) { return new CaravanRoute282(Id,Source,Destination,Item,Requested,Capacity,FirstTick,Interval,tick); }
    }
    public sealed class CaravanStock282
    {
        public string Site { get; private set; }
        public string Item { get; private set; }
        public int Quantity { get; private set; }
        public CaravanStock282(string site, string item, int quantity) { CaravanMultiSiteRoutePlannerModel.Id(site); CaravanMultiSiteRoutePlannerModel.Id(item); if (quantity < 0) throw new ArgumentOutOfRangeException("quantity"); Site=site; Item=item; Quantity=quantity; }
    }
    public sealed class CaravanDispatch282
    {
        public string RouteId { get; private set; }
        public long Occurrence { get; private set; }
        public int Loaded { get; private set; }
        internal CaravanDispatch282(string routeId, long occurrence, int loaded) { RouteId=routeId; Occurrence=occurrence; Loaded=loaded; }
    }
    // A dispatch consumes stock atomically in the returned snapshot. Callers must persist
    // the returned snapshot atomically with the external shipment to preserve the guard.
    public sealed class CaravanMultiSiteRoutePlannerModel
    {
        private readonly List<string> dlcs;
        private readonly List<CaravanRoute282> routes;
        private readonly List<CaravanStock282> stocks;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs.AsReadOnly(); } }
        public ReadOnlyCollection<CaravanRoute282> Routes { get { return routes.AsReadOnly(); } }
        public ReadOnlyCollection<CaravanStock282> Stocks { get { return stocks.AsReadOnly(); } }
        internal static void Id(string s) { if (s == null) throw new ArgumentNullException("id"); if (s.Length == 0 || s.Length > 128) throw new ArgumentException("Invalid id"); foreach (char c in s) if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.') throw new ArgumentException("Invalid id"); }
        public CaravanMultiSiteRoutePlannerModel(IEnumerable<string> dlcInput, IEnumerable<CaravanRoute282> routeInput, IEnumerable<CaravanStock282> stockInput)
        {
            if (dlcInput == null || routeInput == null || stockInput == null) throw new ArgumentNullException("input");
            dlcs=new List<string>(dlcInput); routes=new List<CaravanRoute282>(routeInput); stocks=new List<CaravanStock282>(stockInput);
            if (dlcs.Count > 4 || routes.Count > 8 || stocks.Count > 10000) throw new ArgumentException("Limit exceeded");
            HashSet<string> keys=new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs) { if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC"); if (!keys.Add(d)) throw new ArgumentException("Duplicate DLC"); }
            keys.Clear(); foreach (CaravanRoute282 r in routes) { if (r == null || !keys.Add(r.Id)) throw new ArgumentException("Invalid or duplicate route"); }
            keys.Clear(); foreach (CaravanStock282 s in stocks) { if (s == null || !keys.Add(Key(s.Site,s.Item))) throw new ArgumentException("Invalid or duplicate stock"); }
            foreach (CaravanRoute282 r in routes) if (!keys.Contains(Key(r.Source,r.Item))) throw new ArgumentException("Missing source stock");
            dlcs.Sort(StringComparer.Ordinal); routes.Sort(delegate(CaravanRoute282 a, CaravanRoute282 b) { return StringComparer.Ordinal.Compare(a.Id,b.Id); }); stocks.Sort(delegate(CaravanStock282 a, CaravanStock282 b) { int c=StringComparer.Ordinal.Compare(a.Site,b.Site); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Item,b.Item); });
        }
        private static string Key(string a,string b) { return a.Length.ToString(CultureInfo.InvariantCulture) + ":" + a + b; }
        // Only the latest due occurrence is eligible; missed periods are not backfilled.
        // Zero stock leaves the occurrence retryable. Successful partial loads close it.
        public CaravanMultiSiteRoutePlannerModel Dispatch(string routeId, long tick, out CaravanDispatch282 shipment)
        {
            Id(routeId); if (tick < 0) throw new ArgumentOutOfRangeException("tick"); shipment=null;
            int ri=routes.FindIndex(delegate(CaravanRoute282 r) { return r.Id == routeId; }); if (ri < 0) throw new ArgumentException("Unknown route"); CaravanRoute282 route=routes[ri];
            if (tick < route.FirstTick) return this; long occurrence=tick - (tick-route.FirstTick)%route.Interval;
            if (occurrence <= route.LastOccurrence) return this;
            int si=stocks.FindIndex(delegate(CaravanStock282 s) { return s.Site == route.Source && s.Item == route.Item; });
            int loaded=Math.Min(stocks[si].Quantity,Math.Min(route.Requested,route.Capacity)); if (loaded == 0) return this;
            List<CaravanRoute282> nextRoutes=new List<CaravanRoute282>(routes); List<CaravanStock282> nextStocks=new List<CaravanStock282>(stocks);
            nextRoutes[ri]=route.Dispatched(occurrence); CaravanStock282 stock=stocks[si]; nextStocks[si]=new CaravanStock282(stock.Site,stock.Item,stock.Quantity-loaded);
            CaravanMultiSiteRoutePlannerModel next=new CaravanMultiSiteRoutePlannerModel(dlcs,nextRoutes,nextStocks); shipment=new CaravanDispatch282(route.Id,occurrence,loaded); return next;
        }
        private static string N(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b=new StringBuilder(); XmlWriterSettings settings=new XmlWriterSettings(); settings.OmitXmlDeclaration=true; settings.Indent=false;
            using (XmlWriter w=XmlWriter.Create(b,settings)) { w.WriteStartElement("planner");
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name",d); w.WriteEndElement(); }
                foreach (CaravanRoute282 r in routes) { w.WriteStartElement("route"); w.WriteAttributeString("id",r.Id); w.WriteAttributeString("source",r.Source); w.WriteAttributeString("destination",r.Destination); w.WriteAttributeString("item",r.Item); w.WriteAttributeString("requested",N(r.Requested)); w.WriteAttributeString("capacity",N(r.Capacity)); w.WriteAttributeString("first",N(r.FirstTick)); w.WriteAttributeString("interval",N(r.Interval)); w.WriteAttributeString("last",N(r.LastOccurrence)); w.WriteEndElement(); }
                foreach (CaravanStock282 s in stocks) { w.WriteStartElement("stock"); w.WriteAttributeString("site",s.Site); w.WriteAttributeString("item",s.Item); w.WriteAttributeString("quantity",N(s.Quantity)); w.WriteEndElement(); } w.WriteEndElement(); }
            return b.ToString();
        }
        public string Digest { get { using (SHA256 h=SHA256.Create()) { byte[] hash=h.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b=new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2",CultureInfo.InvariantCulture)); return b.ToString(); } } }
        public string ToXml() { return "<snapshot digest=\"" + Digest + "\">" + Payload() + "</snapshot>"; }
        private static int I(XmlElement e,string n) { return Int32.Parse(e.GetAttribute(n),NumberStyles.None,CultureInfo.InvariantCulture); }
        private static long L(XmlElement e,string n) { return Int64.Parse(e.GetAttribute(n),NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture); }
        public static CaravanMultiSiteRoutePlannerModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml"); if (xml.Length > 4000000) throw new ArgumentException("XML too large");
            XmlReaderSettings settings=new XmlReaderSettings(); settings.DtdProcessing=DtdProcessing.Prohibit; settings.XmlResolver=null; XmlDocument doc=new XmlDocument(); doc.XmlResolver=null;
            using (StringReader sr=new StringReader(xml)) using (XmlReader reader=XmlReader.Create(sr,settings)) doc.Load(reader);
            XmlElement root=doc.DocumentElement; if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement) || root.FirstChild.Name != "planner") throw new ArgumentException("Invalid snapshot");
            List<string> ds=new List<string>(); List<CaravanRoute282> rs=new List<CaravanRoute282>(); List<CaravanStock282> ss=new List<CaravanStock282>();
            foreach (XmlNode node in root.FirstChild.ChildNodes) { XmlElement e=node as XmlElement; if (e == null) throw new ArgumentException("Invalid element");
                if (e.Name == "dlc") ds.Add(e.GetAttribute("name"));
                else if (e.Name == "route") rs.Add(new CaravanRoute282(e.GetAttribute("id"),e.GetAttribute("source"),e.GetAttribute("destination"),e.GetAttribute("item"),I(e,"requested"),I(e,"capacity"),L(e,"first"),L(e,"interval"),L(e,"last")));
                else if (e.Name == "stock") ss.Add(new CaravanStock282(e.GetAttribute("site"),e.GetAttribute("item"),I(e,"quantity")));
                else throw new ArgumentException("Unknown element"); }
            CaravanMultiSiteRoutePlannerModel result=new CaravanMultiSiteRoutePlannerModel(ds,rs,ss);
            if (result.ToXml() != xml) throw new ArgumentException("Noncanonical XML or digest mismatch"); return result;
        }
    }
}
