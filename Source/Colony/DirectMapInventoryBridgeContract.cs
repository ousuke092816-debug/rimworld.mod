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
    // Observations are immutable. Reservation and transit quantities may overlap;
    // conservatively exclude their sum, capped at the physical stack size.
    public sealed class DirectMapStock
    {
        public string Id { get; private set; }
        public string DefName { get; private set; }
        public int Count { get; private set; }
        public int Reserved { get; private set; }
        public int InTransit { get; private set; }
        public bool Forbidden { get; private set; }
        public bool Local { get; private set; }
        public bool InStockpile { get; private set; }
        public int Available { get { return Forbidden || !Local || !InStockpile ? 0 : (int)Math.Max(0L, (long)Count - Reserved - InTransit); } }
        public DirectMapStock(string id, string defName, int count, int reserved, int inTransit, bool forbidden, bool local, bool inStockpile)
        {
            DirectMapBridgeUtil.Key(id); DirectMapBridgeUtil.Key(defName);
            if (count <= 0 || reserved < 0 || reserved > count || inTransit < 0 || inTransit > count) throw new ArgumentOutOfRangeException("count");
            Id = id; DefName = defName; Count = count; Reserved = reserved; InTransit = inTransit;
            Forbidden = forbidden; Local = local; InStockpile = inStockpile;
        }
    }

    public sealed class DirectMapResearch
    {
        public string DefName { get; private set; }
        public float Progress { get; private set; }
        public bool Finished { get; private set; }
        public DirectMapResearch(string defName, float progress, bool finished)
        {
            DirectMapBridgeUtil.Key(defName);
            if (Single.IsNaN(progress) || Single.IsInfinity(progress) || progress < 0) throw new ArgumentOutOfRangeException("progress");
            DefName = defName; Progress = progress; Finished = finished;
        }
    }

    public sealed class DirectMapInventoryBridgeContract
    {
        private readonly ReadOnlyCollection<DirectMapStock> stocks;
        private readonly ReadOnlyCollection<DirectMapResearch> research;
        public string MapId { get; private set; }
        public ReadOnlyCollection<DirectMapStock> Stocks { get { return stocks; } }
        public ReadOnlyCollection<DirectMapResearch> Research { get { return research; } }
        public DirectMapInventoryBridgeContract(string mapId, IEnumerable<DirectMapStock> stock, IEnumerable<DirectMapResearch> globalResearch)
        {
            DirectMapBridgeUtil.Key(mapId); if (stock == null || globalResearch == null) throw new ArgumentNullException();
            MapId = mapId;
            SortedDictionary<string, DirectMapStock> s = new SortedDictionary<string, DirectMapStock>(StringComparer.Ordinal);
            foreach (DirectMapStock x in stock) { if (x == null) throw new ArgumentException("Null stock"); s.Add(x.Id, x); }
            SortedDictionary<string, DirectMapResearch> r = new SortedDictionary<string, DirectMapResearch>(StringComparer.Ordinal);
            foreach (DirectMapResearch x in globalResearch) { if (x == null) throw new ArgumentException("Null research"); r.Add(x.DefName, x); }
            stocks = new List<DirectMapStock>(s.Values).AsReadOnly(); research = new List<DirectMapResearch>(r.Values).AsReadOnly();
        }
        public long LocalCraftingMaterial(string defName)
        {
            DirectMapBridgeUtil.Key(defName); long n = 0;
            foreach (DirectMapStock x in stocks) if (x.DefName == defName) n = checked(n + x.Available);
            return n;
        }
        public ReadOnlyCollection<DirectMapStock> CaravanReadyStock()
        {
            List<DirectMapStock> result = new List<DirectMapStock>();
            foreach (DirectMapStock x in stocks) if (x.Available > 0) result.Add(new DirectMapStock(x.Id, x.DefName, x.Available, 0, 0, false, true, true));
            return result.AsReadOnly();
        }
        public string StateDigest { get { return DirectMapBridgeXmlCodec.Digest(this); } }
    }

    internal static class DirectMapBridgeUtil
    {
        internal static void Key(string s) { if (String.IsNullOrWhiteSpace(s) || s != s.Trim()) throw new ArgumentException("Invalid identifier"); XmlConvert.VerifyXmlChars(s); }
        internal static string Num(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        internal static string Bool(bool b) { return b ? "true" : "false"; }
    }

    public static class DirectMapBridgeXmlCodec
    {
        private static string Payload(DirectMapInventoryBridgeContract state)
        {
            if (state == null) throw new ArgumentNullException("state");
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings)) {
                w.WriteStartElement("directMapBridge"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("map", state.MapId);
                w.WriteStartElement("stocks");
                foreach (DirectMapStock s in state.Stocks) {
                    w.WriteStartElement("stock"); w.WriteAttributeString("id", s.Id); w.WriteAttributeString("def", s.DefName);
                    w.WriteAttributeString("count", DirectMapBridgeUtil.Num(s.Count)); w.WriteAttributeString("reserved", DirectMapBridgeUtil.Num(s.Reserved)); w.WriteAttributeString("transit", DirectMapBridgeUtil.Num(s.InTransit));
                    w.WriteAttributeString("forbidden", DirectMapBridgeUtil.Bool(s.Forbidden)); w.WriteAttributeString("local", DirectMapBridgeUtil.Bool(s.Local)); w.WriteAttributeString("stockpile", DirectMapBridgeUtil.Bool(s.InStockpile)); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteStartElement("research");
                foreach (DirectMapResearch r in state.Research) { w.WriteStartElement("project"); w.WriteAttributeString("def", r.DefName); w.WriteAttributeString("progress", r.Progress.ToString("R", CultureInfo.InvariantCulture)); w.WriteAttributeString("finished", DirectMapBridgeUtil.Bool(r.Finished)); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        internal static string Digest(DirectMapInventoryBridgeContract state)
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(state))); StringBuilder b = new StringBuilder(64); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public static string Write(DirectMapInventoryBridgeContract state)
        {
            string payload = Payload(state); return "<bridge digest=\"" + Digest(state) + "\">" + payload + "</bridge>";
        }
        private static string Attr(XmlElement e, string name) { if (!e.HasAttribute(name)) throw new FormatException("Missing " + name); return e.GetAttribute(name); }
        private static int Int(XmlElement e, string n) { return Int32.Parse(Attr(e,n), NumberStyles.None, CultureInfo.InvariantCulture); }
        private static bool Bool(XmlElement e, string n) { string s = Attr(e,n); if (s == "true") return true; if (s == "false") return false; throw new FormatException("Invalid boolean"); }
        public static DirectMapInventoryBridgeContract Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 16000000;
            XmlDocument d = new XmlDocument(); d.XmlResolver = null; d.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) d.Load(reader);
            XmlElement root = d.DocumentElement;
            if (root == null || root.Name != "bridge" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid bridge");
            XmlElement p = (XmlElement)root.FirstChild;
            if (p.Name != "directMapBridge" || Attr(p,"version") != "1" || p.ChildNodes.Count != 2 || !(p.ChildNodes[0] is XmlElement) || !(p.ChildNodes[1] is XmlElement)) throw new FormatException("Invalid payload");
            XmlElement ss = (XmlElement)p.ChildNodes[0], rr = (XmlElement)p.ChildNodes[1]; if (ss.Name != "stocks" || rr.Name != "research") throw new FormatException("Invalid sections");
            List<DirectMapStock> stocks = new List<DirectMapStock>(); List<DirectMapResearch> research = new List<DirectMapResearch>();
            foreach (XmlNode node in ss.ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "stock" || e.HasChildNodes) throw new FormatException("Invalid stock"); stocks.Add(new DirectMapStock(Attr(e,"id"),Attr(e,"def"),Int(e,"count"),Int(e,"reserved"),Int(e,"transit"),Bool(e,"forbidden"),Bool(e,"local"),Bool(e,"stockpile"))); }
            foreach (XmlNode node in rr.ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "project" || e.HasChildNodes) throw new FormatException("Invalid project"); research.Add(new DirectMapResearch(Attr(e,"def"),Single.Parse(Attr(e,"progress"), NumberStyles.Float, CultureInfo.InvariantCulture),Bool(e,"finished"))); }
            DirectMapInventoryBridgeContract result = new DirectMapInventoryBridgeContract(Attr(p,"map"), stocks, research);
            // Canonical comparison rejects unknown attributes, namespaces, comments, reordered entries and alternate numeric spellings.
            if (!String.Equals(xml, Write(result), StringComparison.Ordinal)) throw new FormatException("Noncanonical or altered bridge XML");
            return result;
        }
    }
}
