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
    public sealed class Atlas24City
    {
        public string Culture { get; private set; }
        public int Tier { get; private set; }
        public bool Capital { get; private set; }
        public bool Besieged { get; private set; }
        public bool Favorite { get; private set; }
        public string Note { get; private set; }
        public string Id { get { return "INH_City_" + Culture + "_Tier" + Tier.ToString(CultureInfo.InvariantCulture); } }

        public Atlas24City(string culture, int tier, bool capital, bool besieged, bool favorite, string note)
        {
            World24CityAtlasSafetyIndexModel.CheckCulture(culture);
            if (tier < 1 || tier > 4) throw new ArgumentOutOfRangeException("tier");
            if (note == null) throw new ArgumentNullException("note");
            if (note.Length > 256 || (note.Length > 0 && String.IsNullOrWhiteSpace(note))) throw new ArgumentException("Invalid note.", "note");
            XmlConvert.VerifyXmlChars(note);
            Culture = culture; Tier = tier; Capital = capital; Besieged = besieged; Favorite = favorite; Note = note;
        }
    }

    public sealed class World24CityAtlasSafetyIndexModel
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] AllowedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<Atlas24City> cities;
        private readonly ReadOnlyCollection<string> dlc;
        public ReadOnlyCollection<Atlas24City> Cities { get { return cities; } }
        public ReadOnlyCollection<string> Dlc { get { return dlc; } }

        internal static void CheckCulture(string culture)
        {
            if (culture == null) throw new ArgumentNullException("culture");
            if (Array.IndexOf(Cultures, culture) < 0) throw new ArgumentException("Unknown culture.", "culture");
        }

        public World24CityAtlasSafetyIndexModel(IEnumerable<Atlas24City> cities, IEnumerable<string> dlc)
        {
            if (cities == null) throw new ArgumentNullException("cities");
            if (dlc == null) throw new ArgumentNullException("dlc");
            Dictionary<string, Atlas24City> byId = new Dictionary<string, Atlas24City>(StringComparer.Ordinal);
            Dictionary<string, int> capitals = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (Atlas24City city in cities)
            {
                if (city == null) throw new ArgumentException("Null city.", "cities");
                if (byId.ContainsKey(city.Id)) throw new ArgumentException("Duplicate city.", "cities");
                byId.Add(city.Id, city);
                if (city.Capital)
                {
                    if (capitals.ContainsKey(city.Culture)) throw new ArgumentException("Duplicate capital.", "cities");
                    capitals.Add(city.Culture, 1);
                }
            }
            if (byId.Count != 24) throw new ArgumentException("Exactly 24 cities required.", "cities");
            List<Atlas24City> ordered = new List<Atlas24City>();
            foreach (string culture in Cultures)
                for (int tier = 1; tier <= 4; tier++)
                    ordered.Add(byId["INH_City_" + culture + "_Tier" + tier.ToString(CultureInfo.InvariantCulture)]);
            HashSet<string> packs = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlc)
            {
                if (pack == null || Array.IndexOf(AllowedDlc, pack) < 0 || !packs.Add(pack)) throw new ArgumentException("Invalid or duplicate DLC.", "dlc");
            }
            List<string> orderedPacks = new List<string>();
            foreach (string pack in AllowedDlc) if (packs.Contains(pack)) orderedPacks.Add(pack);
            this.cities = ordered.AsReadOnly(); this.dlc = orderedPacks.AsReadOnly();
        }

        // Null culture and tier zero mean no filter.
        public ReadOnlyCollection<Atlas24City> Filter(string culture, int tier, bool favoritesOnly)
        {
            if (culture != null) CheckCulture(culture);
            if (tier < 0 || tier > 4) throw new ArgumentOutOfRangeException("tier");
            List<Atlas24City> result = new List<Atlas24City>();
            foreach (Atlas24City city in cities)
                if ((culture == null || city.Culture == culture) && (tier == 0 || city.Tier == tier) && (!favoritesOnly || city.Favorite)) result.Add(city);
            return result.AsReadOnly();
        }

        public double SafetyScore(string culture, int goodwill, int treatyCount)
        {
            CheckCulture(culture);
            if (goodwill < -100 || goodwill > 100) throw new ArgumentOutOfRangeException("goodwill");
            if (treatyCount < 0) throw new ArgumentOutOfRangeException("treatyCount");
            int sieges = 0;
            foreach (Atlas24City city in cities) if (city.Culture == culture && city.Besieged) sieges++;
            return Math.Min(1.0, (4 - sieges) / 4.0 * 0.65 + (goodwill + 100) / 200.0 * 0.25 + Math.Min(treatyCount / 4.0, 1.0) * 0.15);
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("atlas"); w.WriteAttributeString("version", "1");
                foreach (string pack in dlc) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", pack); w.WriteEndElement(); }
                foreach (Atlas24City city in cities)
                {
                    w.WriteStartElement("city"); w.WriteAttributeString("culture", city.Culture); w.WriteAttributeString("tier", city.Tier.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("capital", XmlConvert.ToString(city.Capital)); w.WriteAttributeString("besieged", XmlConvert.ToString(city.Besieged));
                    w.WriteAttributeString("favorite", XmlConvert.ToString(city.Favorite)); w.WriteElementString("note", city.Note); w.WriteEndElement();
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
                StringBuilder b = new StringBuilder(); foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }

        public string ToXml()
        {
            return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }

        public static World24CityAtlasSafetyIndexModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement atlas = root.FirstChild as XmlElement;
            if (atlas == null || atlas.Name != "atlas" || atlas.Attributes.Count != 1 || atlas.GetAttribute("version") != "1") throw new FormatException("Invalid atlas.");
            List<Atlas24City> cities = new List<Atlas24City>(); List<string> packs = new List<string>();
            foreach (XmlNode node in atlas.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) throw new FormatException("Invalid element.");
                if (e.Name == "dlc" && e.Attributes.Count == 1 && e.HasAttribute("name") && !e.HasChildNodes) packs.Add(e.GetAttribute("name"));
                else if (e.Name == "city" && e.Attributes.Count == 5 && e.HasAttribute("culture") && e.HasAttribute("tier") && e.HasAttribute("capital") && e.HasAttribute("besieged") && e.HasAttribute("favorite") && e.ChildNodes.Count == 1)
                {
                    XmlElement note = e.FirstChild as XmlElement;
                    if (note == null || note.Name != "note" || note.HasAttributes || (note.HasChildNodes && (note.ChildNodes.Count != 1 || note.FirstChild.NodeType != XmlNodeType.Text))) throw new FormatException("Invalid note.");
                    cities.Add(new Atlas24City(e.GetAttribute("culture"), XmlConvert.ToInt32(e.GetAttribute("tier")), XmlConvert.ToBoolean(e.GetAttribute("capital")), XmlConvert.ToBoolean(e.GetAttribute("besieged")), XmlConvert.ToBoolean(e.GetAttribute("favorite")), note.InnerText));
                }
                else throw new FormatException("Invalid atlas entry.");
            }
            World24CityAtlasSafetyIndexModel model = new World24CityAtlasSafetyIndexModel(cities, packs);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
