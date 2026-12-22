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
    public sealed class PilgrimageSeasonFlow
    {
        public string Culture { get; private set; }
        public int LandmarkTier { get; private set; }
        public int Season { get; private set; }
        public int Caravans { get; private set; }
        public int Pilgrims { get; private set; }
        public int Offerings { get; private set; }
        public int ExchangePoints { get; private set; }

        public PilgrimageSeasonFlow(string culture, int landmarkTier, int season, int caravans, int pilgrims, int offerings, int exchangePoints)
        {
            SeasonalMigrationAndPilgrimageFlowModel.ValidateCulture(culture);
            if (landmarkTier < 1 || landmarkTier > 4) throw new ArgumentOutOfRangeException("landmarkTier");
            if (season < 0 || season > 3) throw new ArgumentOutOfRangeException("season");
            Check(caravans, "caravans"); Check(pilgrims, "pilgrims");
            Check(offerings, "offerings"); Check(exchangePoints, "exchangePoints");
            Culture = culture; LandmarkTier = landmarkTier; Season = season;
            Caravans = caravans; Pilgrims = pilgrims; Offerings = offerings; ExchangePoints = exchangePoints;
        }
        private static void Check(int value, string name)
        {
            if (value < 0 || value > 1000000) throw new ArgumentOutOfRangeException(name);
        }
    }

    public sealed class SeasonalMigrationAndPilgrimageFlowModel
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] AllowedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<PilgrimageSeasonFlow> entries;
        private readonly ReadOnlyCollection<string> dlc;
        public ReadOnlyCollection<PilgrimageSeasonFlow> Entries { get { return entries; } }
        public ReadOnlyCollection<string> Dlc { get { return dlc; } }

        internal static void ValidateCulture(string culture)
        {
            if (culture == null) throw new ArgumentNullException("culture");
            if (Array.IndexOf(Cultures, culture) < 0) throw new ArgumentException("Unknown culture.", "culture");
        }
        private static string Key(string culture, int tier, int season)
        {
            return culture + ":" + tier.ToString(CultureInfo.InvariantCulture) + ":" + season.ToString(CultureInfo.InvariantCulture);
        }
        public SeasonalMigrationAndPilgrimageFlowModel(IEnumerable<PilgrimageSeasonFlow> entries, IEnumerable<string> dlc)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            if (dlc == null) throw new ArgumentNullException("dlc");
            Dictionary<string, PilgrimageSeasonFlow> map = new Dictionary<string, PilgrimageSeasonFlow>(StringComparer.Ordinal);
            foreach (PilgrimageSeasonFlow entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null flow.", "entries");
                string key = Key(entry.Culture, entry.LandmarkTier, entry.Season);
                if (map.ContainsKey(key)) throw new ArgumentException("Duplicate flow.", "entries");
                map.Add(key, entry);
            }
            if (map.Count != 96) throw new ArgumentException("All 24 landmarks and four seasons are required.", "entries");
            List<PilgrimageSeasonFlow> ordered = new List<PilgrimageSeasonFlow>();
            foreach (string culture in Cultures)
                for (int tier = 1; tier <= 4; tier++)
                    for (int season = 0; season < 4; season++) ordered.Add(map[Key(culture, tier, season)]);
            HashSet<string> packs = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlc)
                if (pack == null || Array.IndexOf(AllowedDlc, pack) < 0 || !packs.Add(pack)) throw new ArgumentException("Invalid or duplicate DLC.", "dlc");
            List<string> sortedPacks = new List<string>();
            foreach (string pack in AllowedDlc) if (packs.Contains(pack)) sortedPacks.Add(pack);
            this.entries = ordered.AsReadOnly(); this.dlc = sortedPacks.AsReadOnly();
        }
        public PilgrimageSeasonFlow GetFlow(string culture, int landmarkTier, int season)
        {
            ValidateCulture(culture);
            if (landmarkTier < 1 || landmarkTier > 4) throw new ArgumentOutOfRangeException("landmarkTier");
            if (season < 0 || season > 3) throw new ArgumentOutOfRangeException("season");
            return entries[Array.IndexOf(Cultures, culture) * 16 + (landmarkTier - 1) * 4 + season];
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("pilgrimage"); w.WriteAttributeString("version", "1");
                foreach (string pack in dlc) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", pack); w.WriteEndElement(); }
                foreach (PilgrimageSeasonFlow e in entries)
                {
                    w.WriteStartElement("flow"); w.WriteAttributeString("culture", e.Culture);
                    w.WriteAttributeString("tier", XmlConvert.ToString(e.LandmarkTier)); w.WriteAttributeString("season", XmlConvert.ToString(e.Season));
                    w.WriteAttributeString("caravans", XmlConvert.ToString(e.Caravans)); w.WriteAttributeString("pilgrims", XmlConvert.ToString(e.Pilgrims));
                    w.WriteAttributeString("offerings", XmlConvert.ToString(e.Offerings)); w.WriteAttributeString("exchange", XmlConvert.ToString(e.ExchangePoints)); w.WriteEndElement();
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
                StringBuilder b = new StringBuilder();
                foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        private static void Shape(XmlElement e, string name, params string[] attributes)
        {
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attributes.Length) throw new FormatException("Invalid element.");
            foreach (string attribute in attributes) if (!e.HasAttribute(attribute)) throw new FormatException("Missing attribute.");
        }
        public static SeasonalMigrationAndPilgrimageFlowModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; Shape(root, "snapshot", "digest");
            if (doc.ChildNodes.Count != 1 || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement payload = root.FirstChild as XmlElement; Shape(payload, "pilgrimage", "version");
            if (payload.GetAttribute("version") != "1") throw new FormatException("Unknown version.");
            List<PilgrimageSeasonFlow> flows = new List<PilgrimageSeasonFlow>(); List<string> packs = new List<string>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid entry.");
                if (e.Name == "dlc") { Shape(e, "dlc", "name"); packs.Add(e.GetAttribute("name")); }
                else
                {
                    Shape(e, "flow", "culture", "tier", "season", "caravans", "pilgrims", "offerings", "exchange");
                    flows.Add(new PilgrimageSeasonFlow(e.GetAttribute("culture"), XmlConvert.ToInt32(e.GetAttribute("tier")), XmlConvert.ToInt32(e.GetAttribute("season")), XmlConvert.ToInt32(e.GetAttribute("caravans")), XmlConvert.ToInt32(e.GetAttribute("pilgrims")), XmlConvert.ToInt32(e.GetAttribute("offerings")), XmlConvert.ToInt32(e.GetAttribute("exchange"))));
                }
            }
            SeasonalMigrationAndPilgrimageFlowModel model = new SeasonalMigrationAndPilgrimageFlowModel(flows, packs);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
