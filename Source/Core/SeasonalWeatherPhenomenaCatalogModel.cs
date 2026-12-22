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
    public sealed class SeasonalWeatherPhenomenon
    {
        public string Culture { get; private set; }
        public string Season { get; private set; }
        public string Phenomenon { get; private set; }
        public int Mood { get; private set; }
        public int MovementPercent { get; private set; }
        public int CropPercent { get; private set; }

        public SeasonalWeatherPhenomenon(string culture, string season, string phenomenon, int mood, int movementPercent, int cropPercent)
        {
            SeasonalWeatherPhenomenaCatalogModel.ValidateName(culture, SeasonalWeatherPhenomenaCatalogModel.Cultures, "culture");
            SeasonalWeatherPhenomenaCatalogModel.ValidateName(season, SeasonalWeatherPhenomenaCatalogModel.Seasons, "season");
            SeasonalWeatherPhenomenaCatalogModel.ValidateName(phenomenon, SeasonalWeatherPhenomenaCatalogModel.Phenomena, "phenomenon");
            if (mood < -20 || mood > 20) throw new ArgumentOutOfRangeException("mood");
            if (movementPercent < 25 || movementPercent > 150) throw new ArgumentOutOfRangeException("movementPercent");
            if (cropPercent < 0 || cropPercent > 150) throw new ArgumentOutOfRangeException("cropPercent");
            Culture = culture; Season = season; Phenomenon = phenomenon;
            Mood = mood; MovementPercent = movementPercent; CropPercent = cropPercent;
        }
    }

    public sealed class SeasonalWeatherPhenomenaCatalogModel
    {
        internal static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        internal static readonly string[] Seasons = { "Spring", "Summer", "Autumn", "Winter" };
        internal static readonly string[] Phenomena = { "Rain", "Snow", "Fog", "Heatwave", "Storm" };
        private static readonly string[] AllowedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<SeasonalWeatherPhenomenon> entries;
        private readonly ReadOnlyCollection<string> dlc;
        public ReadOnlyCollection<SeasonalWeatherPhenomenon> Entries { get { return entries; } }
        public ReadOnlyCollection<string> Dlc { get { return dlc; } }

        internal static void ValidateName(string value, string[] allowed, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (Array.IndexOf(allowed, value) < 0) throw new ArgumentException("Unsupported or empty value.", parameter);
        }

        public SeasonalWeatherPhenomenaCatalogModel(IEnumerable<SeasonalWeatherPhenomenon> entries, IEnumerable<string> dlc)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            if (dlc == null) throw new ArgumentNullException("dlc");
            List<string> packs = new List<string>();
            foreach (string pack in dlc)
            {
                ValidateName(pack, AllowedDlc, "dlc");
                if (packs.Contains(pack)) throw new ArgumentException("Duplicate DLC.", "dlc");
                packs.Add(pack);
            }
            packs.Sort(StringComparer.Ordinal);
            Dictionary<string, SeasonalWeatherPhenomenon> map = new Dictionary<string, SeasonalWeatherPhenomenon>(StringComparer.Ordinal);
            foreach (SeasonalWeatherPhenomenon entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null entry.", "entries");
                string key = Key(entry.Culture, entry.Season, entry.Phenomenon);
                if (map.ContainsKey(key)) throw new ArgumentException("Duplicate entry.", "entries");
                map.Add(key, entry);
            }
            if (map.Count != 120) throw new ArgumentException("All 120 combinations are required.", "entries");
            List<SeasonalWeatherPhenomenon> sorted = new List<SeasonalWeatherPhenomenon>();
            foreach (string culture in Cultures) foreach (string season in Seasons) foreach (string phenomenon in Phenomena)
                sorted.Add(map[Key(culture, season, phenomenon)]);
            this.entries = sorted.AsReadOnly(); this.dlc = packs.AsReadOnly();
        }
        private static string Key(string culture, string season, string phenomenon) { return culture + "|" + season + "|" + phenomenon; }
        public SeasonalWeatherPhenomenon Get(string culture, string season, string phenomenon)
        {
            ValidateName(culture, Cultures, "culture"); ValidateName(season, Seasons, "season"); ValidateName(phenomenon, Phenomena, "phenomenon");
            return entries[(Array.IndexOf(Cultures, culture) * 4 + Array.IndexOf(Seasons, season)) * 5 + Array.IndexOf(Phenomena, phenomenon)];
        }
        public static SeasonalWeatherPhenomenaCatalogModel CreateDefault(IEnumerable<string> dlc)
        {
            List<SeasonalWeatherPhenomenon> result = new List<SeasonalWeatherPhenomenon>();
            int[] mood = { 1, -3, -1, -4, -5 };
            int[] movement = { 95, 80, 90, 85, 75 };
            int[] crops = { 110, 70, 95, 75, 80 };
            for (int c = 0; c < 6; c++) for (int s = 0; s < 4; s++) for (int p = 0; p < 5; p++)
            {
                int affinity = (c + p) % 3 - 1;
                int seasonal = (s + p) % 3 - 1;
                result.Add(new SeasonalWeatherPhenomenon(Cultures[c], Seasons[s], Phenomena[p], mood[p] + affinity + seasonal, movement[p] + 2 * affinity, crops[p] + 3 * seasonal));
            }
            return new SeasonalWeatherPhenomenaCatalogModel(result, dlc);
        }
        private string Payload()
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("catalog"); writer.WriteAttributeString("version", "1");
                foreach (string pack in dlc) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", pack); writer.WriteEndElement(); }
                foreach (SeasonalWeatherPhenomenon entry in entries)
                {
                    writer.WriteStartElement("entry");
                    writer.WriteAttributeString("culture", entry.Culture); writer.WriteAttributeString("season", entry.Season); writer.WriteAttributeString("phenomenon", entry.Phenomenon);
                    writer.WriteAttributeString("mood", XmlConvert.ToString(entry.Mood)); writer.WriteAttributeString("movement", XmlConvert.ToString(entry.MovementPercent)); writer.WriteAttributeString("crops", XmlConvert.ToString(entry.CropPercent));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }
        public string Digest
        {
            get
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                    StringBuilder result = new StringBuilder(); foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }
        public string ToXml()
        {
            return "<snapshot digest=\"" + Digest + "\">" + Payload() + "</snapshot>";
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Invalid attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }
        public static SeasonalWeatherPhenomenaCatalogModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0) throw new ArgumentException("Empty XML.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement catalog = (XmlElement)root.FirstChild;
            if (catalog.Name != "catalog") throw new FormatException("Invalid catalog.");
            Attributes(catalog, "version"); if (catalog.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<string> packs = new List<string>(); List<SeasonalWeatherPhenomenon> items = new List<SeasonalWeatherPhenomenon>();
            foreach (XmlNode node in catalog.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.HasChildNodes) throw new FormatException("Invalid content.");
                if (element.Name == "dlc") { Attributes(element, "name"); packs.Add(element.GetAttribute("name")); }
                else if (element.Name == "entry")
                {
                    Attributes(element, "culture", "season", "phenomenon", "mood", "movement", "crops");
                    items.Add(new SeasonalWeatherPhenomenon(element.GetAttribute("culture"), element.GetAttribute("season"), element.GetAttribute("phenomenon"), XmlConvert.ToInt32(element.GetAttribute("mood")), XmlConvert.ToInt32(element.GetAttribute("movement")), XmlConvert.ToInt32(element.GetAttribute("crops"))));
                }
                else throw new FormatException("Unknown element.");
            }
            SeasonalWeatherPhenomenaCatalogModel result = new SeasonalWeatherPhenomenaCatalogModel(items, packs);
            if (!String.Equals(root.GetAttribute("digest"), result.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
