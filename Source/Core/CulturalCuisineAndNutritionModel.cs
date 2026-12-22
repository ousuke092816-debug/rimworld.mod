using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Values are abstract model units; they do not represent RimWorld definitions.
    public sealed class CulturalCuisineEntry
    {
        public string Culture { get; private set; }
        public string Dish { get; private set; }
        public string PreservedFood { get; private set; }
        public double NutritionEfficiency { get; private set; }
        public double SpoilageResistance { get; private set; }
        public string RequiredDlc { get; private set; }

        public CulturalCuisineEntry(string culture, string dish, string preservedFood, double nutritionEfficiency, double spoilageResistance, string requiredDlc)
        {
            if (culture != "Starmound" && culture != "Irontree" && culture != "Forge" && culture != "Whitecrown" && culture != "Tidering" && culture != "Skymark")
                throw new ArgumentException("Unknown culture.", "culture");
            CheckText(dish, "dish");
            CheckText(preservedFood, "preservedFood");
            if (requiredDlc == null) throw new ArgumentNullException("requiredDlc");
            if (requiredDlc != "Royalty" && requiredDlc != "Ideology" && requiredDlc != "Biotech" && requiredDlc != "Odyssey")
                throw new ArgumentException("Unsupported DLC.", "requiredDlc");
            CheckRange(nutritionEfficiency, 0.01, 2.0, "nutritionEfficiency");
            CheckRange(spoilageResistance, 0.0, 0.95, "spoilageResistance");
            Culture = culture; Dish = dish; PreservedFood = preservedFood;
            NutritionEfficiency = nutritionEfficiency; SpoilageResistance = spoilageResistance; RequiredDlc = requiredDlc;
        }

        private static void CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim() != value || String.IsNullOrWhiteSpace(value)) throw new ArgumentException("Text must be nonempty and trimmed.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        private static void CheckRange(double value, double min, double max, string name)
        {
            if (Double.IsNaN(value) || Double.IsInfinity(value) || value < min || value > max) throw new ArgumentOutOfRangeException(name);
        }
        public double EffectiveNutrition(double ingredients)
        {
            CheckRange(ingredients, 0, 1000000, "ingredients");
            return ingredients * NutritionEfficiency;
        }
        // Resistance reduces the daily spoilage rate; remaining nutrition cannot be negative.
        public double NutritionAfterDays(double ingredients, double dailySpoilageRate, int days)
        {
            CheckRange(dailySpoilageRate, 0, 1, "dailySpoilageRate");
            if (days < 0 || days > 1000000) throw new ArgumentOutOfRangeException("days");
            return EffectiveNutrition(ingredients) * Math.Pow(1 - dailySpoilageRate * (1 - SpoilageResistance), days);
        }
    }

    public sealed class CulturalCuisineAndNutritionModel
    {
        private readonly ReadOnlyCollection<CulturalCuisineEntry> entries;
        public ReadOnlyCollection<CulturalCuisineEntry> Entries { get { return entries; } }
        public CulturalCuisineAndNutritionModel(IEnumerable<CulturalCuisineEntry> values)
        {
            if (values == null) throw new ArgumentNullException("values");
            List<CulturalCuisineEntry> list = new List<CulturalCuisineEntry>();
            HashSet<string> cultures = new HashSet<string>(StringComparer.Ordinal);
            foreach (CulturalCuisineEntry value in values)
            {
                if (value == null) throw new ArgumentException("Null entry.", "values");
                if (!cultures.Add(value.Culture)) throw new ArgumentException("Duplicate culture.", "values");
                list.Add(value);
            }
            if (list.Count != 6) throw new ArgumentException("Exactly six cultures are required.", "values");
            list.Sort(delegate(CulturalCuisineEntry a, CulturalCuisineEntry b) { return StringComparer.Ordinal.Compare(a.Culture, b.Culture); });
            entries = list.AsReadOnly();
        }
        public static CulturalCuisineAndNutritionModel CreateDefault()
        {
            return new CulturalCuisineAndNutritionModel(new CulturalCuisineEntry[] {
                new CulturalCuisineEntry("Starmound", "Root stew", "Dried roots", 1.05, 0.40, "Royalty"),
                new CulturalCuisineEntry("Irontree", "Forest grain bowl", "Smoked mushrooms", 1.10, 0.45, "Ideology"),
                new CulturalCuisineEntry("Forge", "Hearth roast", "Cured meat", 1.00, 0.55, "Biotech"),
                new CulturalCuisineEntry("Whitecrown", "Mountain soup", "Fermented vegetables", 1.08, 0.50, "Royalty"),
                new CulturalCuisineEntry("Tidering", "Coastal broth", "Salted fish", 0.98, 0.65, "Odyssey"),
                new CulturalCuisineEntry("Skymark", "Travel flatbread", "Dried grain", 1.02, 0.60, "Odyssey")
            });
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("Cuisine");
                w.WriteAttributeString("version", "1");
                foreach (CulturalCuisineEntry e in entries)
                {
                    w.WriteStartElement("Entry");
                    w.WriteAttributeString("culture", e.Culture); w.WriteAttributeString("dish", e.Dish);
                    w.WriteAttributeString("preservedFood", e.PreservedFood);
                    w.WriteAttributeString("nutritionEfficiency", XmlConvert.ToString(e.NutritionEfficiency));
                    w.WriteAttributeString("spoilageResistance", XmlConvert.ToString(e.SpoilageResistance));
                    w.WriteAttributeString("dlc", e.RequiredDlc); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder();
                foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml()
        {
            string payload = Payload();
            return "<CuisineSnapshot digest=\"" + Digest() + "\">" + payload + "</CuisineSnapshot>";
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }
        public static CulturalCuisineAndNutritionModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("Empty XML.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "CuisineSnapshot") throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid payload.");
            XmlElement payload = (XmlElement)root.FirstChild;
            if (payload.Name != "Cuisine") throw new FormatException("Invalid payload.");
            Attributes(payload, "version");
            if (payload.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<CulturalCuisineEntry> list = new List<CulturalCuisineEntry>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "Entry" || e.HasChildNodes) throw new FormatException("Invalid entry.");
                Attributes(e, "culture", "dish", "preservedFood", "nutritionEfficiency", "spoilageResistance", "dlc");
                list.Add(new CulturalCuisineEntry(e.GetAttribute("culture"), e.GetAttribute("dish"), e.GetAttribute("preservedFood"), XmlConvert.ToDouble(e.GetAttribute("nutritionEfficiency")), XmlConvert.ToDouble(e.GetAttribute("spoilageResistance")), e.GetAttribute("dlc")));
            }
            CulturalCuisineAndNutritionModel model = new CulturalCuisineAndNutritionModel(list);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
