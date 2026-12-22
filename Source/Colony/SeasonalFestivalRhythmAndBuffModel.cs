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
    public enum FestivalCulture { Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark }
    public enum FestivalSeason { Spring, Summer, Autumn, Winter }
    public enum FestivalResultTier { Cancelled, Modest, Successful, Outstanding }

    // Day is zero-based within a 15-day season. Scores and buff strengths are 0-100.
    public sealed class SeasonalFestivalEntry
    {
        public FestivalCulture Culture { get; private set; }
        public FestivalSeason Season { get; private set; }
        public int Day { get; private set; }
        public int Readiness { get; private set; }
        public FestivalResultTier Result { get { return Readiness < 25 ? FestivalResultTier.Cancelled : Readiness < 50 ? FestivalResultTier.Modest : Readiness < 80 ? FestivalResultTier.Successful : FestivalResultTier.Outstanding; } }
        public int RegionalBuff { get { return Result == FestivalResultTier.Cancelled ? 0 : Result == FestivalResultTier.Modest ? 10 : Result == FestivalResultTier.Successful ? 20 : 30; } }
        public SeasonalFestivalEntry(FestivalCulture culture, FestivalSeason season, int day, int readiness)
        {
            if (!Enum.IsDefined(typeof(FestivalCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            if (!Enum.IsDefined(typeof(FestivalSeason), season)) throw new ArgumentOutOfRangeException("season");
            if (day < 0 || day > 14) throw new ArgumentOutOfRangeException("day");
            if (readiness < 0 || readiness > 100) throw new ArgumentOutOfRangeException("readiness");
            Culture = culture; Season = season; Day = day; Readiness = readiness;
        }
    }

    public sealed class SeasonalFestivalRhythmAndBuffModel
    {
        private static readonly string[] AllowedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlc;
        private readonly ReadOnlyCollection<SeasonalFestivalEntry> entries;
        public string Region { get; private set; }
        public ReadOnlyCollection<string> Dlc { get { return dlc; } }
        public ReadOnlyCollection<SeasonalFestivalEntry> Entries { get { return entries; } }

        // A snapshot contains exactly one entry for each culture and season.
        public SeasonalFestivalRhythmAndBuffModel(string region, IEnumerable<string> activeDlc, IEnumerable<SeasonalFestivalEntry> festivals)
        {
            if (region == null) throw new ArgumentNullException("region");
            if (String.IsNullOrWhiteSpace(region) || region != region.Trim()) throw new ArgumentException("Invalid region.", "region");
            XmlConvert.VerifyXmlChars(region);
            if (activeDlc == null) throw new ArgumentNullException("activeDlc");
            if (festivals == null) throw new ArgumentNullException("festivals");
            Region = region;
            HashSet<string> selected = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in activeDlc)
            {
                if (name == null) throw new ArgumentException("Null DLC.", "activeDlc");
                if (Array.IndexOf(AllowedDlc, name) < 0 || !selected.Add(name)) throw new ArgumentException("Invalid or duplicate DLC.", "activeDlc");
            }
            List<string> orderedDlc = new List<string>();
            foreach (string name in AllowedDlc) if (selected.Contains(name)) orderedDlc.Add(name);
            dlc = orderedDlc.AsReadOnly();
            SeasonalFestivalEntry[,] grid = new SeasonalFestivalEntry[6, 4];
            foreach (SeasonalFestivalEntry item in festivals)
            {
                if (item == null) throw new ArgumentException("Null festival.", "festivals");
                int c = (int)item.Culture; int s = (int)item.Season;
                if (grid[c, s] != null) throw new ArgumentException("Duplicate festival.", "festivals");
                grid[c, s] = item;
            }
            List<SeasonalFestivalEntry> ordered = new List<SeasonalFestivalEntry>();
            for (int c = 0; c < 6; c++) for (int s = 0; s < 4; s++)
            {
                if (grid[c, s] == null) throw new ArgumentException("All 24 festivals are required.", "festivals");
                ordered.Add(grid[c, s]);
            }
            entries = ordered.AsReadOnly();
        }
        public SeasonalFestivalEntry GetFestival(FestivalCulture culture, FestivalSeason season)
        {
            if (!Enum.IsDefined(typeof(FestivalCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            if (!Enum.IsDefined(typeof(FestivalSeason), season)) throw new ArgumentOutOfRangeException("season");
            return entries[(int)culture * 4 + (int)season];
        }
        private string WriteXml(string digest)
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(buffer, settings))
            {
                w.WriteStartElement("festivals"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("region", Region);
                if (digest != null) w.WriteAttributeString("sha256", digest);
                w.WriteStartElement("dlc");
                foreach (string name in dlc) { w.WriteStartElement("item"); w.WriteAttributeString("name", name); w.WriteEndElement(); }
                w.WriteEndElement();
                foreach (SeasonalFestivalEntry item in entries)
                {
                    w.WriteStartElement("festival"); w.WriteAttributeString("culture", item.Culture.ToString()); w.WriteAttributeString("season", item.Season.ToString());
                    w.WriteAttributeString("day", item.Day.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("readiness", item.Readiness.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return buffer.ToString();
        }
        // SHA-256 covers the UTF-8 bytes of the canonical XML without its sha256 attribute.
        public string Digest
        {
            get
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(WriteXml(null)));
                    StringBuilder result = new StringBuilder(64);
                    foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }
        public string ToXml() { return WriteXml(Digest); }
        public static SeasonalFestivalRhythmAndBuffModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("Empty XML.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "festivals" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root or version.");
            List<string> names = new List<string>(); List<SeasonalFestivalEntry> items = new List<SeasonalFestivalEntry>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) throw new FormatException("Unexpected node.");
                if (element.Name == "dlc")
                {
                    foreach (XmlNode child in element.ChildNodes)
                    {
                        XmlElement d = child as XmlElement;
                        if (d == null || d.Name != "item") throw new FormatException("Invalid DLC element.");
                        names.Add(d.GetAttribute("name"));
                    }
                }
                else if (element.Name == "festival")
                {
                    FestivalCulture culture; FestivalSeason season; int day; int readiness;
                    if (!Enum.TryParse<FestivalCulture>(element.GetAttribute("culture"), false, out culture) || !Enum.TryParse<FestivalSeason>(element.GetAttribute("season"), false, out season) ||
                        !Int32.TryParse(element.GetAttribute("day"), NumberStyles.None, CultureInfo.InvariantCulture, out day) || !Int32.TryParse(element.GetAttribute("readiness"), NumberStyles.None, CultureInfo.InvariantCulture, out readiness)) throw new FormatException("Invalid festival.");
                    items.Add(new SeasonalFestivalEntry(culture, season, day, readiness));
                }
                else throw new FormatException("Unexpected element.");
            }
            SeasonalFestivalRhythmAndBuffModel result = new SeasonalFestivalRhythmAndBuffModel(root.GetAttribute("region"), names, items);
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return result;
        }
    }
}
