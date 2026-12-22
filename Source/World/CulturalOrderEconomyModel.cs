using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // Offline quote audit. Resale is an explicit input, not a claim about game trade.
    public sealed class CulturalOrderQuoteInput
    {
        public string DefName { get; private set; }
        public float BaseMarketValue { get; private set; }
        public decimal ResaleMarketValue { get; private set; }
        public int Goodwill { get; private set; }
        public bool TradeCompact { get; private set; }
        public bool HasQuality { get; private set; }

        public CulturalOrderQuoteInput(string defName, float baseMarketValue, decimal resaleMarketValue,
            int goodwill, bool tradeCompact, bool hasQuality)
        {
            CulturalOrderEconomyModel.ValidateDef(defName);
            if (Single.IsNaN(baseMarketValue) || Single.IsInfinity(baseMarketValue) || baseMarketValue < 0f || baseMarketValue > 10000000f)
                throw new ArgumentOutOfRangeException("baseMarketValue");
            if (resaleMarketValue < 0m || resaleMarketValue > 10000000m)
                throw new ArgumentOutOfRangeException("resaleMarketValue");
            if (goodwill < -100 || goodwill > 100) throw new ArgumentOutOfRangeException("goodwill");
            DefName = defName;
            BaseMarketValue = baseMarketValue;
            ResaleMarketValue = resaleMarketValue;
            Goodwill = goodwill;
            TradeCompact = tradeCompact;
            HasQuality = hasQuality;
        }
    }

    public sealed class CulturalOrderQuote
    {
        public CulturalOrderQuoteInput Input { get; private set; }
        public string Culture { get; private set; }
        public int DiscountPercent { get; private set; }
        public int PurchaseSilver { get; private set; }
        public decimal AssumedResaleSilver { get; private set; }
        public decimal Margin { get { return PurchaseSilver - AssumedResaleSilver; } }
        public bool NoProfitUnderAssumptions { get { return Margin >= 0m; } }
        public string Quality { get; private set; }

        internal CulturalOrderQuote(CulturalOrderQuoteInput input, string culture)
        {
            Input = input;
            Culture = culture;
            int discount = input.Goodwill >= 75 ? 15 : input.Goodwill >= 40 ? 10 : input.Goodwill >= 15 ? 5 : 0;
            if (input.TradeCompact) discount += 10;
            DiscountPercent = Math.Min(25, discount);
            // Match the controller's float source, double calculation, and midpoint-to-even rounding.
            float basis = input.BaseMarketValue > 1f ? input.BaseMarketValue : 200f;
            double net = basis * 1.25 * (1.0 - DiscountPercent / 100.0);
            PurchaseSilver = Math.Max(60, checked((int)Math.Round(net)));
            AssumedResaleSilver = input.ResaleMarketValue * 0.6m;
            Quality = !input.HasQuality ? "None" : input.TradeCompact ? "Good" : "Normal";
        }
    }

    public sealed class CulturalOrderEconomyModel
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Items = {
            "INH_Wep_StarmoundHammer", "INH_Wep_StarmoundEchoGun", "INH_App_StarmoundArmor", "INH_App_StarmoundMantle", "INH_Good_StarmoundTablet", "INH_Good_StarmoundSalt",
            "INH_Wep_IrontreeSpear", "INH_Wep_IrontreeBlowgun", "INH_App_IrontreeCoat", "INH_App_IrontreeHood", "INH_Good_IrontreeSap", "INH_Good_IrontreeFungus",
            "INH_Wep_ForgeMaul", "INH_Wep_ForgeShotgun", "INH_App_ForgeArmor", "INH_App_ForgeMask", "INH_Good_ForgeIron", "INH_Good_ForgeCeramic",
            "INH_Wep_WhitecrownSpear", "INH_Wep_WhitecrownBow", "INH_App_WhitecrownHelm", "INH_App_WhitecrownCoat", "INH_Good_WhitecrownTextile", "INH_Good_WhitecrownMeat",
            "INH_Wep_TideringHarpoon", "INH_Wep_TideringWaterJet", "INH_App_TideringCoat", "INH_App_TideringBoots", "INH_Good_TideringSalt", "INH_Good_TideringMembrane",
            "INH_Wep_SkymarkSword", "INH_Wep_SkymarkRifle", "INH_App_SkymarkGoggles", "INH_App_SkymarkCoat", "INH_Good_SkymarkLens", "INH_Good_SkymarkFrameGood"
        };
        private readonly CulturalOrderQuote[] quotes;
        public int Count { get { return quotes.Length; } }
        public CulturalOrderQuote this[int index] { get { return quotes[index]; } }
        public bool AllNoProfitUnderAssumptions
        {
            get { foreach (CulturalOrderQuote q in quotes) if (!q.NoProfitUnderAssumptions) return false; return true; }
        }

        public CulturalOrderEconomyModel(IEnumerable<CulturalOrderQuoteInput> inputs)
        {
            if (inputs == null) throw new ArgumentNullException("inputs");
            Dictionary<string, CulturalOrderQuoteInput> byName = new Dictionary<string, CulturalOrderQuoteInput>(StringComparer.Ordinal);
            foreach (CulturalOrderQuoteInput input in inputs)
            {
                if (input == null) throw new ArgumentException("Null catalogue entry.", "inputs");
                if (byName.ContainsKey(input.DefName)) throw new ArgumentException("Duplicate catalogue entry.", "inputs");
                byName.Add(input.DefName, input);
                if (byName.Count > Items.Length) throw new ArgumentException("Too many entries.", "inputs");
            }
            if (byName.Count != Items.Length) throw new ArgumentException("The complete 36-item catalogue is required.", "inputs");
            quotes = new CulturalOrderQuote[Items.Length];
            for (int i = 0; i < Items.Length; i++) quotes[i] = new CulturalOrderQuote(byName[Items[i]], Cultures[i / 6]);
        }

        public static string[] CatalogueDefNames() { return (string[])Items.Clone(); }

        internal static void ValidateDef(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("Item name is required.", "value");
            if (value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Excluded input.", "value");
            for (int i = 0; i < Items.Length; i++) if (String.Equals(Items[i], value, StringComparison.Ordinal)) return;
            throw new ArgumentException("Unknown item name.", "value");
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings();
            s.OmitXmlDeclaration = true;
            s.Indent = false;
            s.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("CulturalOrderEconomy");
                w.WriteAttributeString("version", "1");
                foreach (CulturalOrderQuote q in quotes)
                {
                    CulturalOrderQuoteInput x = q.Input;
                    w.WriteStartElement("Item");
                    w.WriteAttributeString("def", x.DefName);
                    w.WriteAttributeString("base", XmlConvert.ToString(x.BaseMarketValue));
                    w.WriteAttributeString("resale", XmlConvert.ToString(x.ResaleMarketValue));
                    w.WriteAttributeString("goodwill", XmlConvert.ToString(x.Goodwill));
                    w.WriteAttributeString("compact", XmlConvert.ToString(x.TradeCompact));
                    w.WriteAttributeString("quality", XmlConvert.ToString(x.HasQuality));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }

        private static string Hash(string value)
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder b = new StringBuilder(64);
                foreach (byte x in bytes) b.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        public string Digest { get { return Hash(Payload()); } }
        public string ToXml()
        {
            string payload = Payload();
            return "<CulturalOrderEnvelope sha256=\"" + Hash(payload) + "\">" + payload + "</CulturalOrderEnvelope>";
        }

        public static CulturalOrderEconomyModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            if (xml.Length > 100000 || xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Rejected XML input.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader text = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(text, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "CulturalOrderEnvelope" || root.Attributes.Count != 1 || !root.HasAttribute("sha256"))
                throw new FormatException("Invalid envelope.");
            if (doc.ChildNodes.Count != 1 || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid document structure.");
            XmlElement payload = (XmlElement)root.FirstChild;
            if (payload.Name != "CulturalOrderEconomy" || payload.Attributes.Count != 1 || payload.GetAttribute("version") != "1") throw new FormatException("Invalid payload.");
            List<CulturalOrderQuoteInput> inputs = new List<CulturalOrderQuoteInput>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "Item" || e.Attributes.Count != 6 || e.ChildNodes.Count != 0 ||
                    !e.HasAttribute("def") || !e.HasAttribute("base") || !e.HasAttribute("resale") || !e.HasAttribute("goodwill") || !e.HasAttribute("compact") || !e.HasAttribute("quality"))
                    throw new FormatException("Invalid item.");
                inputs.Add(new CulturalOrderQuoteInput(e.GetAttribute("def"), XmlConvert.ToSingle(e.GetAttribute("base")),
                    XmlConvert.ToDecimal(e.GetAttribute("resale")), XmlConvert.ToInt32(e.GetAttribute("goodwill")),
                    XmlConvert.ToBoolean(e.GetAttribute("compact")), XmlConvert.ToBoolean(e.GetAttribute("quality"))));
                if (inputs.Count > Items.Length) throw new FormatException("Too many items.");
            }
            CulturalOrderEconomyModel result = new CulturalOrderEconomyModel(inputs);
            if (!String.Equals(root.GetAttribute("sha256"), result.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
