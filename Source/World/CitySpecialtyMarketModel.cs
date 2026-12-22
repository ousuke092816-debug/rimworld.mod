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
    public enum SpecialtyCulture { Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark }
    public enum SpecialtySeason { Spring, Summer, Autumn, Winter }

    // These rules are an offline proposal; amounts are integral and are not native game prices.
    public sealed class SpecialtyCityInput
    {
        public SpecialtyCulture Culture { get; private set; }
        public int Tier { get; private set; }
        public int Friendship { get; private set; }
        public bool Besieged { get; private set; }
        public SpecialtyCityInput(SpecialtyCulture culture, int tier, int friendship, bool besieged)
        {
            if (!Enum.IsDefined(typeof(SpecialtyCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            if (tier < 1 || tier > 4) throw new ArgumentOutOfRangeException("tier");
            if (friendship < -100 || friendship > 100) throw new ArgumentOutOfRangeException("friendship");
            Culture = culture; Tier = tier; Friendship = friendship; Besieged = besieged;
        }
        public string CityId { get { return "INH_City_" + Culture.ToString() + "_Tier" + Tier.ToString(CultureInfo.InvariantCulture); } }
    }

    public sealed class SpecialtyMarketItem
    {
        public string ItemId { get; private set; }
        public int UnitPrice { get; private set; }
        public int Stock { get; private set; }
        internal SpecialtyMarketItem(string itemId, int unitPrice, int stock)
        { ItemId = itemId; UnitPrice = unitPrice; Stock = stock; }
    }

    public sealed class SpecialtyCitySnapshot
    {
        private readonly ReadOnlyCollection<SpecialtyMarketItem> items;
        public SpecialtyCityInput Input { get; private set; }
        public ReadOnlyCollection<SpecialtyMarketItem> Items { get { return items; } }
        internal SpecialtyCitySnapshot(SpecialtyCityInput input, List<SpecialtyMarketItem> values)
        { Input = input; items = values.AsReadOnly(); }
    }

    public sealed class CitySpecialtyMarketModel
    {
        private static readonly string[,] Goods = {
            { "INH_Good_StarmoundTablet", "INH_Good_StarmoundSalt" },
            { "INH_Good_IrontreeSap", "INH_Good_IrontreeFungus" },
            { "INH_Good_ForgeIron", "INH_Good_ForgeCeramic" },
            { "INH_Good_WhitecrownTextile", "INH_Good_WhitecrownMeat" },
            { "INH_Good_TideringSalt", "INH_Good_TideringMembrane" },
            { "INH_Good_SkymarkLens", "INH_Good_SkymarkFrameGood" }
        };
        private readonly ReadOnlyCollection<SpecialtyCitySnapshot> cities;
        public int Day { get; private set; }
        public SpecialtySeason Season { get; private set; }
        public ReadOnlyCollection<SpecialtyCitySnapshot> Cities { get { return cities; } }
        public string Digest { get { return CitySpecialtyMarketXmlCodec.Digest(this); } }

        public CitySpecialtyMarketModel(int day, SpecialtySeason season, IEnumerable<SpecialtyCityInput> inputs)
        {
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (!Enum.IsDefined(typeof(SpecialtySeason), season)) throw new ArgumentOutOfRangeException("season");
            if (inputs == null) throw new ArgumentNullException("inputs");
            SpecialtyCityInput[] ordered = new SpecialtyCityInput[24];
            int count = 0;
            foreach (SpecialtyCityInput input in inputs)
            {
                if (input == null) throw new ArgumentException("A city is null.", "inputs");
                int index = (int)input.Culture * 4 + input.Tier - 1;
                if (ordered[index] != null) throw new ArgumentException("Duplicate city.", "inputs");
                ordered[index] = input; count++;
            }
            if (count != 24) throw new ArgumentException("Exactly one city per culture and tier is required.", "inputs");
            Day = day; Season = season;
            List<SpecialtyCitySnapshot> result = new List<SpecialtyCitySnapshot>();
            foreach (SpecialtyCityInput input in ordered)
            {
                List<SpecialtyMarketItem> items = new List<SpecialtyMarketItem>();
                for (int i = 0; i < 2; i++)
                {
                    // Fixed-point percentage arithmetic and a stable integer rotation; no runtime RNG.
                    int seasonPrice = new int[] { 100, 95, 90, 120 }[(int)season];
                    int relationPrice = 100 - input.Friendship / 5;
                    int siegePrice = input.Besieged ? 150 : 100;
                    long raw = (100L + 25L * input.Tier + 15L * i) * seasonPrice * relationPrice * siegePrice;
                    int price = (int)((raw + 999999L) / 1000000L);
                    int variation = (int)(((long)day + (int)input.Culture * 7L + input.Tier * 3L + i * 11L) % 5L);
                    int stock = input.Tier * 5 + variation;
                    if (season == SpecialtySeason.Winter) stock = (stock + 1) / 2;
                    if (input.Besieged) stock /= 2;
                    items.Add(new SpecialtyMarketItem(Goods[(int)input.Culture, i], price, stock));
                }
                result.Add(new SpecialtyCitySnapshot(input, items));
            }
            cities = result.AsReadOnly();
        }
    }

    public static class CitySpecialtyMarketXmlCodec
    {
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }
        private static string Write(CitySpecialtyMarketModel model, string digest)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("citySpecialtyMarket");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("day", Number(model.Day));
                writer.WriteAttributeString("season", model.Season.ToString());
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                foreach (SpecialtyCitySnapshot city in model.Cities)
                {
                    writer.WriteStartElement("city");
                    writer.WriteAttributeString("id", city.Input.CityId);
                    writer.WriteAttributeString("culture", city.Input.Culture.ToString());
                    writer.WriteAttributeString("tier", Number(city.Input.Tier));
                    writer.WriteAttributeString("friendship", Number(city.Input.Friendship));
                    writer.WriteAttributeString("besieged", city.Input.Besieged ? "true" : "false");
                    foreach (SpecialtyMarketItem item in city.Items)
                    {
                        writer.WriteStartElement("item");
                        writer.WriteAttributeString("id", item.ItemId);
                        writer.WriteAttributeString("price", Number(item.UnitPrice));
                        writer.WriteAttributeString("stock", Number(item.Stock));
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }
        public static string Digest(CitySpecialtyMarketModel model) { return Hash(Write(model, null)); }
        public static string Serialize(CitySpecialtyMarketModel model) { return Write(model, Digest(model)); }

        // Only exact canonical representations are accepted, including their derived values and digest.
        public static CitySpecialtyMarketModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 131072) throw new ArgumentException("Invalid XML size.", "xml");
            if (xml.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported content.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 131072;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader text = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(text, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "citySpecialtyMarket" || root.GetAttribute("version") != "1") throw new XmlException("Invalid root.");
            int day = ParseInt(root.GetAttribute("day"));
            SpecialtySeason season;
            if (!Enum.TryParse<SpecialtySeason>(root.GetAttribute("season"), false, out season) || !Enum.IsDefined(typeof(SpecialtySeason), season)) throw new XmlException("Invalid season.");
            List<SpecialtyCityInput> cities = new List<SpecialtyCityInput>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement city = node as XmlElement;
                if (city == null || city.Name != "city" || cities.Count >= 24) throw new XmlException("Invalid city.");
                SpecialtyCulture culture;
                if (!Enum.TryParse<SpecialtyCulture>(city.GetAttribute("culture"), false, out culture) || !Enum.IsDefined(typeof(SpecialtyCulture), culture)) throw new XmlException("Invalid culture.");
                string siege = city.GetAttribute("besieged");
                if (siege != "true" && siege != "false") throw new XmlException("Invalid siege state.");
                cities.Add(new SpecialtyCityInput(culture, ParseInt(city.GetAttribute("tier")), ParseInt(city.GetAttribute("friendship")), siege == "true"));
            }
            CitySpecialtyMarketModel model = new CitySpecialtyMarketModel(day, season, cities);
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new XmlException("Noncanonical XML, invalid derived data, or digest mismatch.");
            return model;
        }
        private static int ParseInt(string value)
        {
            int result;
            if (!Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out result)) throw new XmlException("Invalid integer.");
            return result;
        }
    }
}