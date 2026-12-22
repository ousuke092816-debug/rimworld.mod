using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // Values and sale multiplier are supplied by the caller; this is not a live trade guarantee.
    public sealed class TerminalPricingItem
    {
        public string DefName { get; private set; }
        public float BaseMarketValue { get; private set; }
        public bool HasQuality { get; private set; }
        public decimal NormalMarketValue { get; private set; }
        public decimal GoodMarketValue { get; private set; }

        public TerminalPricingItem(string defName, float baseMarketValue, bool hasQuality,
            decimal normalMarketValue, decimal goodMarketValue)
        {
            CulturalOrderTerminalPricingAntiArbitrageModel.ItemIndex(defName);
            if (Single.IsNaN(baseMarketValue) || Single.IsInfinity(baseMarketValue) || baseMarketValue < 0f || baseMarketValue > 10000000f)
                throw new ArgumentOutOfRangeException("baseMarketValue");
            if (normalMarketValue < 0m || normalMarketValue > 10000000m) throw new ArgumentOutOfRangeException("normalMarketValue");
            if (goodMarketValue < 0m || goodMarketValue > 10000000m) throw new ArgumentOutOfRangeException("goodMarketValue");
            if (!hasQuality && goodMarketValue != normalMarketValue) throw new ArgumentException("An item without quality must have the same market value in both cases.");
            DefName = defName;
            BaseMarketValue = baseMarketValue;
            HasQuality = hasQuality;
            NormalMarketValue = normalMarketValue;
            GoodMarketValue = goodMarketValue;
        }
    }

    public sealed class TerminalPricingQuote
    {
        public TerminalPricingItem Item { get; private set; }
        public string Culture { get; private set; }
        public int DiscountPercent { get; private set; }
        public int PurchaseSilver { get; private set; }
        public string Quality { get; private set; }
        public decimal SaleSilver { get; private set; }
        public decimal Profit { get { return SaleSilver - PurchaseSilver; } }
        public bool NoArbitrage { get { return Profit <= 0m; } }

        internal TerminalPricingQuote(TerminalPricingItem item, string culture, int goodwill, bool compact, decimal saleFactor)
        {
            Item = item;
            Culture = culture;
            int discount = goodwill >= 75 ? 15 : goodwill >= 40 ? 10 : goodwill >= 15 ? 5 : 0;
            if (compact) discount += 10;
            DiscountPercent = Math.Min(25, discount);
            float basis = item.BaseMarketValue > 1f ? item.BaseMarketValue : 200f;
            PurchaseSilver = Math.Max(60, checked((int)Math.Round(basis * 1.25 * (1.0 - DiscountPercent / 100.0))));
            Quality = !item.HasQuality ? "None" : compact ? "Good" : "Normal";
            SaleSilver = (item.HasQuality && compact ? item.GoodMarketValue : item.NormalMarketValue) * saleFactor;
        }
    }

    public sealed class CulturalOrderTerminalPricingAntiArbitrageModel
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
        private static readonly string[] SupportedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly TerminalPricingItem[] items;
        private readonly string[] dlcs;
        private readonly TerminalPricingQuote[] quotes;
        public int Goodwill { get; private set; }
        public bool TradeCompact { get; private set; }
        public decimal SaleFactor { get; private set; }
        public int Count { get { return items.Length; } }
        public int DlcCount { get { return dlcs.Length; } }
        public TerminalPricingQuote this[int index] { get { return quotes[index]; } }
        public string GetDlc(int index) { return dlcs[index]; }
        public bool AllNoArbitrage
        {
            get { foreach (TerminalPricingQuote quote in quotes) if (!quote.NoArbitrage) return false; return true; }
        }
        public static string[] CatalogueDefNames() { return (string[])Items.Clone(); }

        internal static int ItemIndex(string name)
        {
            if (String.IsNullOrWhiteSpace(name)) throw new ArgumentException("Item name is required.", "name");
            for (int i = 0; i < Items.Length; i++) if (String.Equals(name, Items[i], StringComparison.Ordinal)) return i;
            throw new ArgumentException("Unknown item name.", "name");
        }

        public CulturalOrderTerminalPricingAntiArbitrageModel(IEnumerable<TerminalPricingItem> catalogue,
            int goodwill, bool tradeCompact, decimal saleFactor, IEnumerable<string> activeDlc)
        {
            if (catalogue == null) throw new ArgumentNullException("catalogue");
            if (activeDlc == null) throw new ArgumentNullException("activeDlc");
            if (goodwill < -100 || goodwill > 100) throw new ArgumentOutOfRangeException("goodwill");
            if (saleFactor < 0m || saleFactor > 10m) throw new ArgumentOutOfRangeException("saleFactor");
            items = new TerminalPricingItem[Items.Length];
            int count = 0;
            foreach (TerminalPricingItem item in catalogue)
            {
                if (item == null) throw new ArgumentException("Null item.", "catalogue");
                int index = ItemIndex(item.DefName);
                if (items[index] != null) throw new ArgumentException("Duplicate item.", "catalogue");
                items[index] = item;
                count++;
            }
            if (count != Items.Length) throw new ArgumentException("Exactly 36 catalogue items are required.", "catalogue");
            bool[] enabled = new bool[SupportedDlc.Length];
            foreach (string dlc in activeDlc)
            {
                if (String.IsNullOrWhiteSpace(dlc)) throw new ArgumentException("DLC name is required.", "activeDlc");
                int index = Array.IndexOf(SupportedDlc, dlc);
                if (index < 0) throw new ArgumentException("Unsupported DLC.", "activeDlc");
                if (enabled[index]) throw new ArgumentException("Duplicate DLC.", "activeDlc");
                enabled[index] = true;
            }
            List<string> selected = new List<string>();
            for (int i = 0; i < enabled.Length; i++) if (enabled[i]) selected.Add(SupportedDlc[i]);
            dlcs = selected.ToArray();
            Goodwill = goodwill;
            TradeCompact = tradeCompact;
            SaleFactor = saleFactor;
            quotes = new TerminalPricingQuote[items.Length];
            for (int i = 0; i < items.Length; i++) quotes[i] = new TerminalPricingQuote(items[i], Cultures[i / 6], goodwill, tradeCompact, saleFactor);
        }

        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("TerminalPricing");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("goodwill", XmlConvert.ToString(Goodwill));
                writer.WriteAttributeString("compact", XmlConvert.ToString(TradeCompact));
                writer.WriteAttributeString("saleFactor", DecimalText(SaleFactor));
                foreach (string dlc in dlcs)
                {
                    writer.WriteStartElement("Dlc");
                    writer.WriteAttributeString("name", dlc);
                    writer.WriteEndElement();
                }
                foreach (TerminalPricingItem item in items)
                {
                    writer.WriteStartElement("Item");
                    writer.WriteAttributeString("def", item.DefName);
                    writer.WriteAttributeString("base", XmlConvert.ToString(item.BaseMarketValue));
                    writer.WriteAttributeString("quality", XmlConvert.ToString(item.HasQuality));
                    writer.WriteAttributeString("normal", DecimalText(item.NormalMarketValue));
                    writer.WriteAttributeString("good", DecimalText(item.GoodMarketValue));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }

        private static string DecimalText(decimal value)
        {
            return value.ToString("0.############################", CultureInfo.InvariantCulture);
        }

        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder text = new StringBuilder(64);
                foreach (byte b in bytes) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }
        public string Digest { get { return Hash(Payload()); } }
        public string ToXml()
        {
            string payload = Payload();
            return "<TerminalPricingEnvelope sha256=\"" + Hash(payload) + "\">" + payload + "</TerminalPricingEnvelope>";
        }

        private static bool HasAttributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length || element.NamespaceURI.Length != 0) return false;
            foreach (string name in names) if (!element.HasAttribute(name)) return false;
            return true;
        }
        public static CulturalOrderTerminalPricingAntiArbitrageModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            if (xml.Length > 100000) throw new ArgumentException("XML is too large.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            document.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "TerminalPricingEnvelope" || !HasAttributes(root, "sha256") || document.ChildNodes.Count != 1 || root.ChildNodes.Count != 1)
                throw new FormatException("Invalid envelope.");
            XmlElement body = root.FirstChild as XmlElement;
            if (body == null || body.Name != "TerminalPricing" || !HasAttributes(body, "version", "goodwill", "compact", "saleFactor") || body.GetAttribute("version") != "1")
                throw new FormatException("Invalid payload.");
            List<TerminalPricingItem> items = new List<TerminalPricingItem>();
            List<string> dlcs = new List<string>();
            foreach (XmlNode node in body.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.ChildNodes.Count != 0) throw new FormatException("Invalid payload child.");
                if (e.Name == "Dlc" && HasAttributes(e, "name"))
                {
                    dlcs.Add(e.GetAttribute("name"));
                    if (dlcs.Count > SupportedDlc.Length) throw new FormatException("Too many DLC entries.");
                }
                else if (e.Name == "Item" && HasAttributes(e, "def", "base", "quality", "normal", "good"))
                {
                    items.Add(new TerminalPricingItem(e.GetAttribute("def"), XmlConvert.ToSingle(e.GetAttribute("base")),
                        XmlConvert.ToBoolean(e.GetAttribute("quality")), XmlConvert.ToDecimal(e.GetAttribute("normal")), XmlConvert.ToDecimal(e.GetAttribute("good"))));
                    if (items.Count > Items.Length) throw new FormatException("Too many items.");
                }
                else throw new FormatException("Invalid payload child.");
            }
            CulturalOrderTerminalPricingAntiArbitrageModel result = new CulturalOrderTerminalPricingAntiArbitrageModel(items,
                XmlConvert.ToInt32(body.GetAttribute("goodwill")), XmlConvert.ToBoolean(body.GetAttribute("compact")),
                XmlConvert.ToDecimal(body.GetAttribute("saleFactor")), dlcs);
            if (!String.Equals(root.GetAttribute("sha256"), result.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
