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
    public enum CuisineCulture { Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark }
    public enum BanquetMoodTier { None, Modest, Good, Excellent }

    // Quantities are portions; freshness and resistance are percentages.
    public sealed class CulturalCuisineEntry
    {
        public CuisineCulture Culture { get; private set; }
        public string Dish { get; private set; }
        public string PrimaryIngredient { get; private set; }
        public string SubstituteIngredient { get; private set; }
        public int RequiredPortions { get; private set; }
        public int PrimaryPortions { get; private set; }
        public int SubstitutePortions { get; private set; }
        public int Freshness { get; private set; }
        public int SpoilageResistance { get; private set; }

        internal static void CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Invalid text.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        public CulturalCuisineEntry(CuisineCulture culture, string dish, string primaryIngredient, string substituteIngredient, int requiredPortions, int primaryPortions, int substitutePortions, int freshness, int spoilageResistance)
        {
            if (!Enum.IsDefined(typeof(CuisineCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            CheckText(dish, "dish"); CheckText(primaryIngredient, "primaryIngredient"); CheckText(substituteIngredient, "substituteIngredient");
            if (String.Equals(primaryIngredient, substituteIngredient, StringComparison.Ordinal)) throw new ArgumentException("Ingredients must differ.");
            if (requiredPortions < 1 || requiredPortions > 1000000) throw new ArgumentOutOfRangeException("requiredPortions");
            if (primaryPortions < 0 || primaryPortions > 1000000) throw new ArgumentOutOfRangeException("primaryPortions");
            if (substitutePortions < 0 || substitutePortions > 1000000) throw new ArgumentOutOfRangeException("substitutePortions");
            if (freshness < 0 || freshness > 100) throw new ArgumentOutOfRangeException("freshness");
            if (spoilageResistance < 0 || spoilageResistance > 100) throw new ArgumentOutOfRangeException("spoilageResistance");
            Culture = culture; Dish = dish; PrimaryIngredient = primaryIngredient; SubstituteIngredient = substituteIngredient;
            RequiredPortions = requiredPortions; PrimaryPortions = primaryPortions; SubstitutePortions = substitutePortions;
            Freshness = freshness; SpoilageResistance = spoilageResistance;
        }
        public int PrimaryUsed { get { return Math.Min(RequiredPortions, PrimaryPortions); } }
        public int SubstituteUsed { get { return Math.Min(RequiredPortions - PrimaryUsed, SubstitutePortions); } }
        // Resistance recovers a fraction of lost freshness, never exceeding 100.
        public int EffectiveFreshness { get { return Freshness + (100 - Freshness) * SpoilageResistance / 100; } }
        // Substitutes contribute 80% of the primary ingredient's value.
        public int MoodScore { get { return (int)(((long)PrimaryUsed * 100 + (long)SubstituteUsed * 80) * EffectiveFreshness / RequiredPortions / 100); } }
        public BanquetMoodTier MoodTier { get { int score = MoodScore; return score < 25 ? BanquetMoodTier.None : score < 50 ? BanquetMoodTier.Modest : score < 80 ? BanquetMoodTier.Good : BanquetMoodTier.Excellent; } }
    }

    public sealed class CulturalCuisineAndBanquetBuffModel
    {
        private static readonly string[] AllowedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlc;
        private readonly ReadOnlyCollection<CulturalCuisineEntry> entries;
        public string Region { get; private set; }
        public ReadOnlyCollection<string> Dlc { get { return dlc; } }
        public ReadOnlyCollection<CulturalCuisineEntry> Entries { get { return entries; } }
        public CulturalCuisineAndBanquetBuffModel(string region, IEnumerable<string> activeDlc, IEnumerable<CulturalCuisineEntry> cuisines)
        {
            CulturalCuisineEntry.CheckText(region, "region");
            if (activeDlc == null) throw new ArgumentNullException("activeDlc");
            if (cuisines == null) throw new ArgumentNullException("cuisines");
            Region = region;
            HashSet<string> selected = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in activeDlc)
                if (name == null || Array.IndexOf(AllowedDlc, name) < 0 || !selected.Add(name)) throw new ArgumentException("Invalid or duplicate DLC.", "activeDlc");
            List<string> orderedDlc = new List<string>();
            foreach (string name in AllowedDlc) if (selected.Contains(name)) orderedDlc.Add(name);
            dlc = orderedDlc.AsReadOnly();
            CulturalCuisineEntry[] ordered = new CulturalCuisineEntry[6];
            HashSet<string> dishes = new HashSet<string>(StringComparer.Ordinal);
            foreach (CulturalCuisineEntry item in cuisines)
            {
                if (item == null || ordered[(int)item.Culture] != null || !dishes.Add(item.Dish)) throw new ArgumentException("Null or duplicate cuisine.", "cuisines");
                ordered[(int)item.Culture] = item;
            }
            foreach (CulturalCuisineEntry item in ordered) if (item == null) throw new ArgumentException("Six cultures are required.", "cuisines");
            entries = new List<CulturalCuisineEntry>(ordered).AsReadOnly();
        }
        public CulturalCuisineEntry GetCuisine(CuisineCulture culture)
        {
            if (!Enum.IsDefined(typeof(CuisineCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            return entries[(int)culture];
        }
        public int BanquetScore { get { int sum = 0; foreach (CulturalCuisineEntry entry in entries) sum += entry.MoodScore; return sum / entries.Count; } }
        public BanquetMoodTier BanquetTier { get { int score = BanquetScore; return score < 25 ? BanquetMoodTier.None : score < 50 ? BanquetMoodTier.Modest : score < 80 ? BanquetMoodTier.Good : BanquetMoodTier.Excellent; } }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string WriteXml(string digest)
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("cuisines"); writer.WriteAttributeString("version", "1"); writer.WriteAttributeString("region", Region);
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                writer.WriteStartElement("dlc");
                foreach (string name in dlc) { writer.WriteStartElement("item"); writer.WriteAttributeString("name", name); writer.WriteEndElement(); }
                writer.WriteEndElement();
                foreach (CulturalCuisineEntry e in entries)
                {
                    writer.WriteStartElement("cuisine"); writer.WriteAttributeString("culture", e.Culture.ToString()); writer.WriteAttributeString("dish", e.Dish);
                    writer.WriteAttributeString("primary", e.PrimaryIngredient); writer.WriteAttributeString("substitute", e.SubstituteIngredient);
                    writer.WriteAttributeString("required", Number(e.RequiredPortions)); writer.WriteAttributeString("primaryPortions", Number(e.PrimaryPortions));
                    writer.WriteAttributeString("substitutePortions", Number(e.SubstitutePortions)); writer.WriteAttributeString("freshness", Number(e.Freshness));
                    writer.WriteAttributeString("resistance", Number(e.SpoilageResistance)); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }
        public string ComputeDigest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(WriteXml(null)));
                StringBuilder result = new StringBuilder(64); foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return result.ToString();
            }
        }
        public string ToXml() { return WriteXml(ComputeDigest()); }
        private static int ReadInt(XmlElement element, string name)
        {
            int result; string text = element.GetAttribute(name);
            if (!Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out result) || Number(result) != text) throw new FormatException("Invalid integer: " + name);
            return result;
        }
        public static CulturalCuisineAndBanquetBuffModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1048576;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "cuisines" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            List<string> dlcs = new List<string>(); List<CulturalCuisineEntry> cuisines = new List<CulturalCuisineEntry>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) throw new FormatException("Unexpected node.");
                if (element.Name == "dlc")
                {
                    foreach (XmlNode child in element.ChildNodes) { XmlElement item = child as XmlElement; if (item == null || item.Name != "item") throw new FormatException("Invalid DLC node."); dlcs.Add(item.GetAttribute("name")); }
                }
                else if (element.Name == "cuisine")
                {
                    CuisineCulture culture; string name = element.GetAttribute("culture");
                    if (!Enum.TryParse<CuisineCulture>(name, false, out culture) || !Enum.IsDefined(typeof(CuisineCulture), culture) || culture.ToString() != name) throw new FormatException("Invalid culture.");
                    cuisines.Add(new CulturalCuisineEntry(culture, element.GetAttribute("dish"), element.GetAttribute("primary"), element.GetAttribute("substitute"), ReadInt(element, "required"), ReadInt(element, "primaryPortions"), ReadInt(element, "substitutePortions"), ReadInt(element, "freshness"), ReadInt(element, "resistance")));
                }
                else throw new FormatException("Unexpected element.");
            }
            CulturalCuisineAndBanquetBuffModel model = new CulturalCuisineAndBanquetBuffModel(root.GetAttribute("region"), dlcs, cuisines);
            // Exact canonical form rejects unknown attributes, nodes, duplicate containers and digest changes.
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or invalid digest.");
            return model;
        }
    }
}
