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
    public sealed class LandmarkArchitectureBonus
    {
        public string Culture { get; private set; }
        public int Tier { get; private set; }
        public decimal Comfort { get; private set; }
        public decimal Beauty { get; private set; }
        public decimal Insulation { get; private set; }

        // Tier zero denotes the architecture bonus; tiers 1 through 4 denote city landmarks.
        public LandmarkArchitectureBonus(string culture, int tier, decimal comfort, decimal beauty, decimal insulation)
        {
            CityLandmarkAndArchitectureSynergyModel.CheckCulture(culture);
            if (tier < 0 || tier > 4) throw new ArgumentOutOfRangeException("tier");
            CheckBonus(comfort, "comfort"); CheckBonus(beauty, "beauty"); CheckBonus(insulation, "insulation");
            Culture = culture; Tier = tier; Comfort = comfort; Beauty = beauty; Insulation = insulation;
        }
        private static void CheckBonus(decimal value, string name)
        {
            if (value < 0m || value > 500m) throw new ArgumentOutOfRangeException(name);
        }
    }

    public sealed class CityLandmarkAndArchitectureSynergyModel
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] AllowedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<LandmarkArchitectureBonus> entries;
        private readonly ReadOnlyCollection<string> dlc;
        public ReadOnlyCollection<LandmarkArchitectureBonus> Entries { get { return entries; } }
        public ReadOnlyCollection<string> Dlc { get { return dlc; } }
        internal static void CheckCulture(string culture)
        {
            if (culture == null) throw new ArgumentNullException("culture");
            if (Array.IndexOf(Cultures, culture) < 0) throw new ArgumentException("Unknown culture.", "culture");
        }
        private static string Key(string culture, int tier) { return culture + ":" + tier.ToString(CultureInfo.InvariantCulture); }
        public CityLandmarkAndArchitectureSynergyModel(IEnumerable<LandmarkArchitectureBonus> entries, IEnumerable<string> dlc)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            if (dlc == null) throw new ArgumentNullException("dlc");
            Dictionary<string, LandmarkArchitectureBonus> map = new Dictionary<string, LandmarkArchitectureBonus>(StringComparer.Ordinal);
            foreach (LandmarkArchitectureBonus entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null entry.", "entries");
                string key = Key(entry.Culture, entry.Tier);
                if (map.ContainsKey(key)) throw new ArgumentException("Duplicate entry.", "entries");
                map.Add(key, entry);
            }
            if (map.Count != 30) throw new ArgumentException("Six architecture and 24 landmark entries required.", "entries");
            List<LandmarkArchitectureBonus> sorted = new List<LandmarkArchitectureBonus>();
            foreach (string culture in Cultures) for (int tier = 0; tier <= 4; tier++) sorted.Add(map[Key(culture, tier)]);
            HashSet<string> packs = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlc)
                if (pack == null || Array.IndexOf(AllowedDlc, pack) < 0 || !packs.Add(pack)) throw new ArgumentException("Invalid or duplicate DLC.", "dlc");
            List<string> orderedPacks = new List<string>();
            foreach (string pack in AllowedDlc) if (packs.Contains(pack)) orderedPacks.Add(pack);
            this.entries = sorted.AsReadOnly(); this.dlc = orderedPacks.AsReadOnly();
        }
        // Returns additive bonuses, capped at 500 for each measure.
        public LandmarkArchitectureBonus Combined(string culture, int tier)
        {
            CheckCulture(culture);
            if (tier < 1 || tier > 4) throw new ArgumentOutOfRangeException("tier");
            int index = Array.IndexOf(Cultures, culture) * 5;
            LandmarkArchitectureBonus a = entries[index], b = entries[index + tier];
            return new LandmarkArchitectureBonus(culture, tier, Math.Min(500m, a.Comfort + b.Comfort), Math.Min(500m, a.Beauty + b.Beauty), Math.Min(500m, a.Insulation + b.Insulation));
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("synergy"); w.WriteAttributeString("version", "1");
                foreach (string pack in dlc) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", pack); w.WriteEndElement(); }
                foreach (LandmarkArchitectureBonus e in entries)
                {
                    w.WriteStartElement("bonus"); w.WriteAttributeString("culture", e.Culture); w.WriteAttributeString("tier", XmlConvert.ToString(e.Tier));
                    w.WriteAttributeString("comfort", e.Comfort.ToString("0.############################", CultureInfo.InvariantCulture));
                    w.WriteAttributeString("beauty", e.Beauty.ToString("0.############################", CultureInfo.InvariantCulture));
                    w.WriteAttributeString("insulation", e.Insulation.ToString("0.############################", CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder();
                foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        public static CityLandmarkAndArchitectureSynergyModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement payload = root.FirstChild as XmlElement;
            if (payload == null || payload.Name != "synergy" || payload.Attributes.Count != 1 || payload.GetAttribute("version") != "1") throw new FormatException("Invalid payload.");
            List<LandmarkArchitectureBonus> values = new List<LandmarkArchitectureBonus>(); List<string> packs = new List<string>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid entry.");
                if (e.Name == "dlc" && e.Attributes.Count == 1 && e.HasAttribute("name")) packs.Add(e.GetAttribute("name"));
                else if (e.Name == "bonus" && e.Attributes.Count == 5 && e.HasAttribute("culture") && e.HasAttribute("tier") && e.HasAttribute("comfort") && e.HasAttribute("beauty") && e.HasAttribute("insulation"))
                    values.Add(new LandmarkArchitectureBonus(e.GetAttribute("culture"), XmlConvert.ToInt32(e.GetAttribute("tier")), XmlConvert.ToDecimal(e.GetAttribute("comfort")), XmlConvert.ToDecimal(e.GetAttribute("beauty")), XmlConvert.ToDecimal(e.GetAttribute("insulation"))));
                else throw new FormatException("Invalid entry.");
            }
            CityLandmarkAndArchitectureSynergyModel result = new CityLandmarkAndArchitectureSynergyModel(values, packs);
            if (!String.Equals(root.GetAttribute("digest"), result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}

