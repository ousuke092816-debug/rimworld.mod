using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum TradeDriftCulture { Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark }

    // Monetary values are fixed-point units chosen by the caller; rates are basis points.
    public sealed class TradeDriftMarket
    {
        public TradeDriftCulture Culture { get; private set; }
        public string Specialty { get; private set; }
        public int Supply { get; private set; }
        public int Demand { get; private set; }
        public long Price { get; private set; }
        public int TariffBasisPoints { get; private set; }
        public bool BreakerTriggered { get; private set; }

        public TradeDriftMarket(TradeDriftCulture culture, string specialty, int supply, int demand, long price, int tariffBasisPoints, bool breakerTriggered)
        {
            if (!Enum.IsDefined(typeof(TradeDriftCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            TradeCaravanPriceDriftAndTariffModel.ValidateId(specialty);
            if (supply < 0 || supply > 1000000) throw new ArgumentOutOfRangeException("supply");
            if (demand < 0 || demand > 1000000) throw new ArgumentOutOfRangeException("demand");
            if (price < 1 || price > 1000000000L) throw new ArgumentOutOfRangeException("price");
            if (tariffBasisPoints < 0 || tariffBasisPoints > 10000) throw new ArgumentOutOfRangeException("tariffBasisPoints");
            Culture = culture; Specialty = specialty; Supply = supply; Demand = demand;
            Price = price; TariffBasisPoints = tariffBasisPoints; BreakerTriggered = breakerTriggered;
        }
        public long PriceWithTariff { get { return checked((Price * (10000L + TariffBasisPoints) + 9999L) / 10000L); } }
    }

    // Each update uses the prior price and clamps a fall to the configured circuit breaker.
    public sealed class TradeCaravanPriceDriftAndTariffModel
    {
        private readonly List<TradeDriftMarket> markets;
        private readonly List<string> dlcs;
        public int Day { get; private set; }
        public int MaxFallBasisPoints { get; private set; }
        public IList<TradeDriftMarket> Markets { get { return markets.AsReadOnly(); } }
        public IList<string> Dlcs { get { return dlcs.AsReadOnly(); } }
        public string Digest { get { return Hash(Payload()); } }

        internal static void ValidateId(string value)
        {
            if (value == null) throw new ArgumentNullException("value");
            if (value.Length == 0 || value.Length > 64) throw new ArgumentException("Invalid specialty ID.");
            foreach (char c in value)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-')) throw new ArgumentException("Invalid specialty ID.");
        }
        public TradeCaravanPriceDriftAndTariffModel(int day, int maxFallBasisPoints, IEnumerable<string> enabledDlcs, IEnumerable<TradeDriftMarket> entries)
        {
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (maxFallBasisPoints < 0 || maxFallBasisPoints > 10000) throw new ArgumentOutOfRangeException("maxFallBasisPoints");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (entries == null) throw new ArgumentNullException("entries");
            dlcs = new List<string>();
            foreach (string dlc in enabledDlcs)
            {
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.");
                if (dlcs.Contains(dlc)) throw new ArgumentException("Duplicate DLC.");
                dlcs.Add(dlc);
            }
            dlcs.Sort(StringComparer.Ordinal);
            markets = new List<TradeDriftMarket>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal); int mask = 0;
            foreach (TradeDriftMarket entry in entries)
            {
                if (entry == null || markets.Count >= 4096) throw new ArgumentException("Invalid market.");
                if (!keys.Add(((int)entry.Culture).ToString(CultureInfo.InvariantCulture) + ":" + entry.Specialty)) throw new ArgumentException("Duplicate market.");
                markets.Add(entry); mask |= 1 << (int)entry.Culture;
            }
            if (mask != 63) throw new ArgumentException("All six cultures are required.");
            markets.Sort(delegate(TradeDriftMarket a, TradeDriftMarket b) { int c = a.Culture.CompareTo(b.Culture); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Specialty, b.Specialty); });
            Day = day; MaxFallBasisPoints = maxFallBasisPoints;
        }
        // Pressure is (demand - supply) / max(1, supply + demand), capped by the supplied drift rate.
        public TradeCaravanPriceDriftAndTariffModel Advance(int nextDay, int maxDriftBasisPoints)
        {
            if (nextDay <= Day) throw new ArgumentOutOfRangeException("nextDay");
            if (maxDriftBasisPoints < 0 || maxDriftBasisPoints > 10000) throw new ArgumentOutOfRangeException("maxDriftBasisPoints");
            List<TradeDriftMarket> result = new List<TradeDriftMarket>();
            foreach (TradeDriftMarket m in markets)
            {
                long total = (long)m.Supply + m.Demand;
                long change = total == 0 ? 0 : (long)maxDriftBasisPoints * (m.Demand - (long)m.Supply) / total;
                bool triggered = change < -MaxFallBasisPoints;
                if (triggered) change = -MaxFallBasisPoints;
                long price = Math.Max(1L, Math.Min(1000000000L, m.Price * (10000L + change) / 10000L));
                // Round the minimum permitted price upward so integer rounding cannot exceed the fall limit.
                long floor = (m.Price * (10000L - MaxFallBasisPoints) + 9999L) / 10000L;
                price = Math.Max(price, floor);
                result.Add(new TradeDriftMarket(m.Culture, m.Specialty, m.Supply, m.Demand, price, m.TariffBasisPoints, triggered));
            }
            return new TradeCaravanPriceDriftAndTariffModel(nextDay, MaxFallBasisPoints, dlcs, result);
        }
        private static string N(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("market"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("day", N(Day)); w.WriteAttributeString("maxFall", N(MaxFallBasisPoints));
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (TradeDriftMarket m in markets)
                {
                    w.WriteStartElement("entry"); w.WriteAttributeString("culture", m.Culture.ToString()); w.WriteAttributeString("specialty", m.Specialty);
                    w.WriteAttributeString("supply", N(m.Supply)); w.WriteAttributeString("demand", N(m.Demand)); w.WriteAttributeString("price", N(m.Price));
                    w.WriteAttributeString("tariff", N(m.TariffBasisPoints)); w.WriteAttributeString("breaker", m.BreakerTriggered ? "true" : "false"); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value)); StringBuilder b = new StringBuilder(64);
                foreach (byte item in bytes) b.Append(item.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest + "\">" + Payload() + "</snapshot>"; }
        private static int IntAttr(XmlElement e, string name) { return Int32.Parse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture); }
        public static TradeCaravanPriceDriftAndTariffModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid XML length.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement market = (XmlElement)root.FirstChild;
            if (market.Name != "market" || market.GetAttribute("version") != "1") throw new FormatException("Invalid market.");
            List<string> ds = new List<string>(); List<TradeDriftMarket> ms = new List<TradeDriftMarket>();
            foreach (XmlNode node in market.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid market child.");
                if (e.Name == "dlc") ds.Add(e.GetAttribute("name"));
                else if (e.Name == "entry")
                {
                    TradeDriftCulture culture;
                    if (!Enum.TryParse<TradeDriftCulture>(e.GetAttribute("culture"), false, out culture) || !Enum.IsDefined(typeof(TradeDriftCulture), culture)) throw new FormatException("Invalid culture.");
                    string flag = e.GetAttribute("breaker"); if (flag != "true" && flag != "false") throw new FormatException("Invalid breaker.");
                    ms.Add(new TradeDriftMarket(culture, e.GetAttribute("specialty"), IntAttr(e, "supply"), IntAttr(e, "demand"), Int64.Parse(e.GetAttribute("price"), NumberStyles.None, CultureInfo.InvariantCulture), IntAttr(e, "tariff"), flag == "true"));
                }
                else throw new FormatException("Unknown market child.");
            }
            TradeCaravanPriceDriftAndTariffModel result = new TradeCaravanPriceDriftAndTariffModel(IntAttr(market, "day"), IntAttr(market, "maxFall"), ds, ms);
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return result;
        }
    }
}
