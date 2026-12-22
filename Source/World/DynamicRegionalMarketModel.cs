using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum RegionalMarketNation { Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark }
    public enum RegionalMarketCondition { BumperHarvest, Normal, WinterShortage, SiegeScarcity }

    public sealed class RegionalMarketCity
    {
        public string CityId { get; private set; }
        public RegionalMarketNation Nation { get; private set; }
        public RegionalMarketCondition Condition { get; private set; }
        public RegionalMarketCity(string cityId, RegionalMarketNation nation, RegionalMarketCondition condition)
        {
            if (String.IsNullOrEmpty(cityId) || cityId.Length > 64) throw new ArgumentException("Invalid city ID.");
            foreach (char c in cityId)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-')) throw new ArgumentException("Invalid city ID.");
            if (!Enum.IsDefined(typeof(RegionalMarketNation), nation)) throw new ArgumentException("Invalid nation.");
            if (!Enum.IsDefined(typeof(RegionalMarketCondition), condition)) throw new ArgumentException("Invalid condition.");
            CityId = cityId; Nation = nation; Condition = condition;
        }
    }

    public sealed class RegionalMarketPriceSnapshot
    {
        public int Day { get; internal set; }
        public string CityId { get; internal set; }
        public RegionalMarketNation Nation { get; internal set; }
        public RegionalMarketCondition Condition { get; internal set; }
        public int SupplyPercent { get; internal set; }
        public int DemandPercent { get; internal set; }
        public long PlayerBuyPrice { get; internal set; }
        public long PlayerSellPrice { get; internal set; }
    }

    // One immutable simultaneous market for one commodity and a common reference price.
    public sealed class DynamicRegionalMarketModel
    {
        private readonly List<RegionalMarketCity> cities;
        public int Day { get; private set; }
        public long ReferencePrice { get; private set; }
        public string CommodityId { get; private set; }
        public IList<RegionalMarketCity> Cities { get { return cities.AsReadOnly(); } }
        public string StateDigest { get { return DynamicRegionalMarketXmlCodec.Digest(this); } }

        public DynamicRegionalMarketModel(string commodityId, long referencePrice, int day, IEnumerable<RegionalMarketCity> cityStates)
        {
            // Identifiers have the same deliberately narrow grammar as city IDs.
            new RegionalMarketCity(commodityId, RegionalMarketNation.Starmound, RegionalMarketCondition.Normal);
            if (referencePrice < 1 || referencePrice > 1000000000L) throw new ArgumentOutOfRangeException("referencePrice");
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (cityStates == null) throw new ArgumentNullException("cityStates");
            cities = new List<RegionalMarketCity>(); int mask = 0;
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (RegionalMarketCity city in cityStates)
            {
                if (city == null || cities.Count >= 256 || !ids.Add(city.CityId)) throw new ArgumentException("Invalid or duplicate city.");
                cities.Add(city); mask |= 1 << (int)city.Nation;
            }
            if (mask != 63) throw new ArgumentException("All six nations must have a city.");
            cities.Sort(delegate(RegionalMarketCity a, RegionalMarketCity b) { return StringComparer.Ordinal.Compare(a.CityId, b.CityId); });
            CommodityId = commodityId; ReferencePrice = referencePrice; Day = day;
        }

        private RegionalMarketPriceSnapshot Price(RegionalMarketCity city, int day, RegionalMarketCondition condition)
        {
            int[] supply = { 140, 100, 70, 45 }; int[] demand = { 85, 100, 125, 160 };
            int i = (int)condition;
            if (i < 0 || i >= supply.Length) throw new ArgumentException("Invalid condition.");
            // Integer silver, rounded in the market's favour. Both sides are fenced
            // around one shared commodity reference regardless of city or condition.
            long numerator = ReferencePrice * (long)demand[i];
            long buy = (numerator * 115 + supply[i] * 100L - 1) / (supply[i] * 100L);
            long sell = numerator * 85 / (supply[i] * 100L);
            buy = Math.Max(ReferencePrice + 1, buy);
            sell = Math.Min(ReferencePrice - 1, sell);
            return new RegionalMarketPriceSnapshot { Day = day, CityId = city.CityId, Nation = city.Nation, Condition = condition, SupplyPercent = supply[i], DemandPercent = demand[i], PlayerBuyPrice = buy, PlayerSellPrice = sell };
        }
        public RegionalMarketPriceSnapshot Quote(string cityId)
        {
            foreach (RegionalMarketCity city in cities) if (city.CityId == cityId) return Price(city, Day, city.Condition);
            throw new ArgumentException("Unknown city.");
        }
        public IList<RegionalMarketPriceSnapshot> Snapshot()
        {
            List<RegionalMarketPriceSnapshot> result = new List<RegionalMarketPriceSnapshot>();
            foreach (RegionalMarketCity city in cities) result.Add(Price(city, Day, city.Condition));
            return result.AsReadOnly();
        }
        // Hypothetical ordered condition curve at this snapshot's day; no state mutation.
        public IList<RegionalMarketPriceSnapshot> PriceCurve(string cityId, IEnumerable<RegionalMarketCondition> conditions)
        {
            if (conditions == null) throw new ArgumentNullException("conditions");
            RegionalMarketCity target = null;
            foreach (RegionalMarketCity city in cities) if (city.CityId == cityId) target = city;
            if (target == null) throw new ArgumentException("Unknown city.");
            List<RegionalMarketPriceSnapshot> result = new List<RegionalMarketPriceSnapshot>();
            foreach (RegionalMarketCondition condition in conditions)
            {
                if (result.Count >= 1024) throw new ArgumentException("Curve too long.");
                result.Add(Price(target, Day, condition));
            }
            return result.AsReadOnly();
        }
        public DynamicRegionalMarketModel Advance(int day, IEnumerable<RegionalMarketCity> cityStates)
        {
            if (day <= Day) throw new ArgumentOutOfRangeException("day");
            return new DynamicRegionalMarketModel(CommodityId, ReferencePrice, day, cityStates);
        }
    }

    public static class DynamicRegionalMarketXmlCodec
    {
        private static string Payload(DynamicRegionalMarketModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true }))
            {
                w.WriteStartElement("market"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("commodity", model.CommodityId); w.WriteAttributeString("reference", model.ReferencePrice.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("day", model.Day.ToString(CultureInfo.InvariantCulture));
                foreach (RegionalMarketCity city in model.Cities)
                {
                    w.WriteStartElement("city"); w.WriteAttributeString("id", city.CityId);
                    w.WriteAttributeString("nation", ((int)city.Nation).ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("condition", ((int)city.Condition).ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(DynamicRegionalMarketModel model)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(model)))).Replace("-", "").ToLowerInvariant();
        }
        public static string Serialize(DynamicRegionalMarketModel model) { return "<dynamicRegionalMarket digest=\"" + Digest(model) + "\">" + Payload(model) + "</dynamicRegionalMarket>"; }
        public static DynamicRegionalMarketModel Deserialize(string xml)
        {
            if (xml == null || xml.Length > 100000) throw new ArgumentException("Invalid XML length.");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 100000 })) doc.Load(r);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "dynamicRegionalMarket" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid market envelope.");
            XmlElement market = (XmlElement)root.FirstChild;
            if (market.Name != "market" || market.GetAttribute("version") != "1") throw new FormatException("Invalid market version.");
            long reference = Int64.Parse(market.GetAttribute("reference"), NumberStyles.None, CultureInfo.InvariantCulture);
            int day = Int32.Parse(market.GetAttribute("day"), NumberStyles.None, CultureInfo.InvariantCulture);
            List<RegionalMarketCity> cities = new List<RegionalMarketCity>();
            foreach (XmlNode node in market.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "city" || e.HasChildNodes || cities.Count >= 256) throw new FormatException("Invalid city element.");
                int nation = Int32.Parse(e.GetAttribute("nation"), NumberStyles.None, CultureInfo.InvariantCulture);
                int condition = Int32.Parse(e.GetAttribute("condition"), NumberStyles.None, CultureInfo.InvariantCulture);
                cities.Add(new RegionalMarketCity(e.GetAttribute("id"), (RegionalMarketNation)nation, (RegionalMarketCondition)condition));
            }
            DynamicRegionalMarketModel result = new DynamicRegionalMarketModel(market.GetAttribute("commodity"), reference, day, cities);
            if (!String.Equals(xml, Serialize(result), StringComparison.Ordinal)) throw new FormatException("Noncanonical or tampered market XML.");
            return result;
        }
    }
}
