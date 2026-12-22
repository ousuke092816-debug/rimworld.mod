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
    // Monetary amounts and indices use decimal arithmetic; rates are fractions in [0, 1].
    public sealed class SphereEconomicCity
    {
        public string Id { get; private set; }
        public decimal BasketWeight { get; private set; }
        public decimal PriceIndex { get; private set; }
        public decimal TaxBase { get; private set; }
        public decimal TaxRate { get; private set; }
        public decimal TaxRevenue { get { return TaxBase * TaxRate; } }
        public SphereEconomicCity(string id, decimal basketWeight, decimal priceIndex, decimal taxBase, decimal taxRate)
        {
            SphereEconomicInflationAndTaxModel.CheckId(id);
            SphereEconomicInflationAndTaxModel.CheckRange(basketWeight, 0.000001m, 1000000m, "basketWeight");
            SphereEconomicInflationAndTaxModel.CheckRange(priceIndex, 0.000001m, 1000000m, "priceIndex");
            SphereEconomicInflationAndTaxModel.CheckRange(taxBase, 0m, 1000000000m, "taxBase");
            SphereEconomicInflationAndTaxModel.CheckRange(taxRate, 0m, 1m, "taxRate");
            Id = id; BasketWeight = basketWeight; PriceIndex = priceIndex; TaxBase = taxBase; TaxRate = taxRate;
        }
    }

    public sealed class SphereEconomicInflationAndTaxModel
    {
        private readonly ReadOnlyCollection<SphereEconomicCity> cities;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<SphereEconomicCity> Cities { get { return cities; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public decimal BondPrincipal { get; private set; }
        public decimal BondRate { get; private set; }
        public decimal CurrencySupply { get; private set; }
        public decimal StabilizationReserve { get; private set; }
        public decimal TargetIndex { get; private set; }
        public decimal InflationIndex { get; private set; }
        public decimal TotalTaxRevenue { get; private set; }
        public decimal BondRepayment { get { return BondPrincipal * (1m + BondRate); } }
        // Reserve is spent one-for-one to withdraw currency, up to the excess above target.
        public decimal StabilizationSpending { get; private set; }
        public decimal StabilizedCurrencySupply { get { return CurrencySupply - StabilizationSpending; } }

        internal static void CheckRange(decimal value, decimal min, decimal max, string name)
        { if (value < min || value > max) throw new ArgumentOutOfRangeException(name); }
        internal static void CheckId(string id)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentException("City id is required.", "id");
            if (id.Length > 100 || id.Trim() != id) throw new ArgumentException("Invalid city id.", "id");
            XmlConvert.VerifyXmlChars(id);
        }
        public SphereEconomicInflationAndTaxModel(IEnumerable<SphereEconomicCity> cityValues, IEnumerable<string> dlcValues,
            decimal bondPrincipal, decimal bondRate, decimal currencySupply, decimal stabilizationReserve, decimal targetIndex)
        {
            if (cityValues == null) throw new ArgumentNullException("cityValues");
            if (dlcValues == null) throw new ArgumentNullException("dlcValues");
            CheckRange(bondPrincipal, 0m, 1000000000m, "bondPrincipal");
            CheckRange(bondRate, 0m, 1m, "bondRate");
            CheckRange(currencySupply, 0m, 1000000000m, "currencySupply");
            CheckRange(stabilizationReserve, 0m, 1000000000m, "stabilizationReserve");
            CheckRange(targetIndex, 0.000001m, 1000000m, "targetIndex");
            List<SphereEconomicCity> cs = new List<SphereEconomicCity>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            decimal weight = 0m, weighted = 0m, tax = 0m;
            foreach (SphereEconomicCity c in cityValues)
            {
                if (c == null || !ids.Add(c.Id)) throw new ArgumentException("Null or duplicate city.", "cityValues");
                if (cs.Count >= 10000) throw new ArgumentException("Too many cities.", "cityValues");
                cs.Add(c); weight += c.BasketWeight; weighted += c.BasketWeight * c.PriceIndex; tax += c.TaxRevenue;
            }
            if (cs.Count == 0) throw new ArgumentException("At least one city is required.", "cityValues");
            cs.Sort(delegate(SphereEconomicCity a, SphereEconomicCity b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> ds = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcValues)
            {
                if ((d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") || !seen.Add(d))
                    throw new ArgumentException("Unsupported or duplicate DLC.", "dlcValues");
                ds.Add(d);
            }
            ds.Sort(StringComparer.Ordinal); cities = cs.AsReadOnly(); dlcs = ds.AsReadOnly();
            BondPrincipal = bondPrincipal; BondRate = bondRate; CurrencySupply = currencySupply;
            StabilizationReserve = stabilizationReserve; TargetIndex = targetIndex;
            InflationIndex = weighted / weight; TotalTaxRevenue = tax;
            decimal excess = InflationIndex > targetIndex ? currencySupply * (1m - targetIndex / InflationIndex) : 0m;
            StabilizationSpending = Math.Min(stabilizationReserve, excess);
        }
        private static string N(decimal value) { return value.ToString("G29", CultureInfo.InvariantCulture); }
        private static decimal Number(string value) { return Decimal.Parse(value, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }
        private static void Attr(XmlWriter w, string name, decimal value) { w.WriteAttributeString(name, N(value)); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("economy"); w.WriteAttributeString("version", "1");
                Attr(w, "bondPrincipal", BondPrincipal); Attr(w, "bondRate", BondRate); Attr(w, "currencySupply", CurrencySupply); Attr(w, "reserve", StabilizationReserve); Attr(w, "targetIndex", TargetIndex);
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (SphereEconomicCity c in cities)
                {
                    w.WriteStartElement("city"); w.WriteAttributeString("id", c.Id); Attr(w, "weight", c.BasketWeight); Attr(w, "index", c.PriceIndex); Attr(w, "taxBase", c.TaxBase); Attr(w, "taxRate", c.TaxRate); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }
        public string ToXml()
        {
            return "<snapshot sha256=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string n in names) if (!e.HasAttribute(n)) throw new FormatException("Missing attribute: " + n);
        }
        public static SphereEconomicInflationAndTaxModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid root.");
            Attributes(root, "sha256");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement e = (XmlElement)root.FirstChild;
            if (e.Name != "economy") throw new FormatException("Invalid economy.");
            Attributes(e, "version", "bondPrincipal", "bondRate", "currencySupply", "reserve", "targetIndex");
            if (e.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<SphereEconomicCity> cs = new List<SphereEconomicCity>(); List<string> ds = new List<string>();
            foreach (XmlNode node in e.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null || child.HasChildNodes) throw new FormatException("Invalid item.");
                if (child.Name == "dlc") { Attributes(child, "name"); ds.Add(child.GetAttribute("name")); }
                else if (child.Name == "city") { Attributes(child, "id", "weight", "index", "taxBase", "taxRate"); cs.Add(new SphereEconomicCity(child.GetAttribute("id"), Number(child.GetAttribute("weight")), Number(child.GetAttribute("index")), Number(child.GetAttribute("taxBase")), Number(child.GetAttribute("taxRate")))); }
                else throw new FormatException("Unknown item.");
            }
            SphereEconomicInflationAndTaxModel result = new SphereEconomicInflationAndTaxModel(cs, ds, Number(e.GetAttribute("bondPrincipal")), Number(e.GetAttribute("bondRate")), Number(e.GetAttribute("currencySupply")), Number(e.GetAttribute("reserve")), Number(e.GetAttribute("targetIndex")));
            if (!String.Equals(root.GetAttribute("sha256"), result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
