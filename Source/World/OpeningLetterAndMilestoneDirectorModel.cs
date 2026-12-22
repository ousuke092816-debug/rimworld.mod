using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum OpeningChronicleSeason { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }

    // Each entry binds both languages to the same event ID and condition.
    public sealed class OpeningChronicleTemplate
    {
        public string Id { get; private set; }
        public string TitleJa { get; private set; }
        public string TitleEn { get; private set; }
        public string BodyJa { get; private set; }
        public string BodyEn { get; private set; }

        internal OpeningChronicleTemplate(string id, string titleJa, string titleEn, string bodyJa, string bodyEn)
        {
            OpeningChronicleValidation.Text(id, "id");
            OpeningChronicleValidation.Text(titleJa, "titleJa");
            OpeningChronicleValidation.Text(titleEn, "titleEn");
            OpeningChronicleValidation.Text(bodyJa, "bodyJa");
            OpeningChronicleValidation.Text(bodyEn, "bodyEn");
            Id = id; TitleJa = titleJa; TitleEn = titleEn; BodyJa = bodyJa; BodyEn = bodyEn;
        }
    }

    public sealed class OpeningChronicleFestivalKey
    {
        public int Year { get; private set; }
        public OpeningChronicleSeason Season { get; private set; }
        public OpeningChronicleFestivalKey(int year, OpeningChronicleSeason season)
        {
            if (year < 0) throw new ArgumentOutOfRangeException("year");
            if (!Enum.IsDefined(typeof(OpeningChronicleSeason), season)) throw new ArgumentOutOfRangeException("season");
            Year = year; Season = season;
        }
    }

    internal static class OpeningChronicleValidation
    {
        internal static void Text(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value.Length > 4096) throw new ArgumentException("Invalid text.", name);
            if (value.IndexOf(new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' }), StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Unsupported content.", name);
            XmlConvert.VerifyXmlChars(value);
        }
    }

    public static class OpeningChronicleCatalogue
    {
        private static readonly OpeningChronicleTemplate[] origins = {
            T("starmound", "星墓：記録守の旅立ち", "Starmound: Keepers Set Out", "記録を受け継ぎ、新たな碑庭を築きます。", "Bearers of the archives establish a new sanctuary."),
            T("irontree", "鉄樹：新しい根", "Irontree: New Roots", "苗木と薬草を携えて、新たな根を下ろします。", "Settlers carrying saplings and herbs plant new roots."),
            T("forge", "炉：初めての火", "Forge: First Hearth", "職人たちが新天地で最初の炉に火を灯します。", "Smiths kindle their first hearth on the frontier."),
            T("whitecrown", "白冠：新たな領地", "Whitecrown: A New March", "街道護衛たちが新たな拠点の礎を築きます。", "Highway wardens establish a new frontier settlement."),
            T("tidering", "潮環：水路の再興", "Tidering: Restoring Channels", "技術者たちが新たな土地で水路の再興に挑みます。", "Engineers begin restoring channels on a new frontier."),
            T("skymark", "空標：観測網の再接続", "Skymark: Relinking Beacons", "観測隊が途絶えた通信網を結び直します。", "Surveyors work to relink the interrupted relay network."),
            T("mixed_four", "四つの火、ひとつの家", "Four Fires, One Hearth", "四文化の仲間たちが共同の故郷を築きます。", "Settlers from four cultures build a shared homeland."),
            T("mixed_six", "六つの手で築く家", "A Home Built by Six Hands", "星墓・鉄樹・炉・白冠・潮環・空標の代表が集いました。", "Representatives of Starmound, Irontree, Forge, Whitecrown, Tidering and Skymark gather together.")
        };
        private static readonly OpeningChronicleTemplate[] milestones = {
            T("first_season", "最初の季節", "First Season", "拠点が最初の15日を越えました。", "The settlement has passed its first 15 days."),
            T("year_one", "最初の四季", "First Full Year", "拠点が60日を迎えました。", "The settlement has reached day 60."),
            T("year_three", "三年の歩み", "Three Years", "拠点が180日を迎えました。", "The settlement has reached day 180."),
            T("year_five", "五年の故郷", "Five-Year Homeland", "拠点が300日を迎えました。", "The settlement has reached day 300."),
            T("first_district_visit", "初めての都市地区訪問", "First City District Visit", "初めて都市地区を訪れました。", "A city district has been visited for the first time."),
            T("first_quest_completed", "初めての文化依頼達成", "First Cultural Quest Fulfilled", "初めて文化依頼を達成しました。", "A cultural quest has been fulfilled for the first time."),
            T("first_alliance", "初めての正式同盟", "First Formal Alliance", "初めて他国と同盟を結びました。", "A first alliance with another nation has been established."),
            T("first_delegated_base", "初めての委任拠点", "First Delegated Outpost", "初めて委任拠点を開設しました。", "The first delegated outpost has opened.")
        };
        private static readonly OpeningChronicleTemplate[] festivals = {
            T("Spring", "春の季節祭", "Spring Festival", "鉄樹の苗床と星墓の碑庭で春を祝います。", "Spring is celebrated in Irontree nurseries and Starmound courts."),
            T("Summer", "夏の季節祭", "Summer Festival", "炉の鍛冶場と潮環の運河で夏を祝います。", "Summer is celebrated at Forge smithies and Tidering canals."),
            T("Autumn", "秋の季節祭", "Autumn Festival", "空標の観測と白冠の冬支度を祝います。", "Autumn honors Skymark observations and Whitecrown winter preparations."),
            T("Winter", "冬の季節祭", "Winter Festival", "星墓と白冠で灯を囲み物語を語ります。", "Winter stories gather people around hearths in Starmound and Whitecrown.")
        };

        private static OpeningChronicleTemplate T(string id, string ja, string en, string bodyJa, string bodyEn)
        { return new OpeningChronicleTemplate(id, ja, en, bodyJa, bodyEn); }
        public static IList<OpeningChronicleTemplate> Origins { get { return Array.AsReadOnly(origins); } }
        public static IList<OpeningChronicleTemplate> Milestones { get { return Array.AsReadOnly(milestones); } }
        public static IList<OpeningChronicleTemplate> Festivals { get { return Array.AsReadOnly(festivals); } }
        private static OpeningChronicleTemplate Find(OpeningChronicleTemplate[] entries, string id)
        {
            OpeningChronicleValidation.Text(id, "id");
            foreach (OpeningChronicleTemplate entry in entries) if (String.Equals(entry.Id, id, StringComparison.Ordinal)) return entry;
            throw new ArgumentException("Unknown event ID.", "id");
        }
        public static OpeningChronicleTemplate Origin(string id) { return Find(origins, id); }
        public static OpeningChronicleTemplate Milestone(string id) { return Find(milestones, id); }
        public static OpeningChronicleTemplate Festival(OpeningChronicleSeason season)
        {
            if (!Enum.IsDefined(typeof(OpeningChronicleSeason), season)) throw new ArgumentOutOfRangeException("season");
            return festivals[(int)season];
        }
        public static void ValidateDlcs(IEnumerable<string> dlcs)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string dlc in dlcs)
            {
                OpeningChronicleValidation.Text(dlc, "dlcs");
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unknown DLC.", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
            }
        }
    }

    // Value-like snapshot: all caller-provided sequences are copied and normalized.
    public sealed class OpeningLetterAndMilestoneDirectorModel
    {
        private readonly List<string> unlocked;
        private readonly List<OpeningChronicleFestivalKey> sentFestivals;
        public string OriginId { get; private set; }
        public bool OpeningSent { get; private set; }
        public IList<string> UnlockedMilestones { get { return unlocked.AsReadOnly(); } }
        public IList<OpeningChronicleFestivalKey> SentFestivals { get { return sentFestivals.AsReadOnly(); } }

        public OpeningLetterAndMilestoneDirectorModel(string originId, bool openingSent, IEnumerable<string> milestoneIds, IEnumerable<OpeningChronicleFestivalKey> festivals)
        {
            OpeningChronicleCatalogue.Origin(originId);
            if (milestoneIds == null) throw new ArgumentNullException("milestoneIds");
            if (festivals == null) throw new ArgumentNullException("festivals");
            OriginId = originId; OpeningSent = openingSent;
            unlocked = new List<string>(); sentFestivals = new List<OpeningChronicleFestivalKey>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in milestoneIds)
            {
                OpeningChronicleCatalogue.Milestone(id);
                if (!seen.Add(id)) throw new ArgumentException("Duplicate milestone.", "milestoneIds");
                unlocked.Add(id);
            }
            unlocked.Sort(StringComparer.Ordinal);
            seen.Clear();
            foreach (OpeningChronicleFestivalKey key in festivals)
            {
                if (key == null) throw new ArgumentException("Null festival.", "festivals");
                string id = Key(key.Year, key.Season);
                if (!seen.Add(id)) throw new ArgumentException("Duplicate year and season.", "festivals");
                sentFestivals.Add(new OpeningChronicleFestivalKey(key.Year, key.Season));
            }
            sentFestivals.Sort(delegate(OpeningChronicleFestivalKey a, OpeningChronicleFestivalKey b) {
                int n = a.Year.CompareTo(b.Year); return n == 0 ? a.Season.CompareTo(b.Season) : n;
            });
        }
        public static OpeningLetterAndMilestoneDirectorModel Create(string originId)
        { return new OpeningLetterAndMilestoneDirectorModel(originId, false, new string[0], new OpeningChronicleFestivalKey[0]); }
        private static string Key(int year, OpeningChronicleSeason season)
        { return year.ToString(CultureInfo.InvariantCulture) + "/" + ((int)season).ToString(CultureInfo.InvariantCulture); }

        // Callers provide observed game facts; this model never sends a native letter.
        public OpeningLetterAndMilestoneDirectorModel TryOpening(int ticks, bool loading, bool suppressed, out OpeningChronicleTemplate letter)
        {
            if (ticks < 0) throw new ArgumentOutOfRangeException("ticks");
            letter = null;
            if (OpeningSent || loading || suppressed || ticks < 120) return this;
            letter = OpeningChronicleCatalogue.Origin(OriginId);
            return new OpeningLetterAndMilestoneDirectorModel(OriginId, true, unlocked, sentFestivals);
        }
        public OpeningLetterAndMilestoneDirectorModel TryMilestone(string id, int elapsedDays, bool eventObserved, out OpeningChronicleTemplate letter)
        {
            OpeningChronicleTemplate candidate = OpeningChronicleCatalogue.Milestone(id);
            if (elapsedDays < 0) throw new ArgumentOutOfRangeException("elapsedDays");
            letter = null;
            int minimum = id == "first_season" ? 15 : id == "year_one" ? 60 : id == "year_three" ? 180 : id == "year_five" ? 300 : -1;
            if (unlocked.Contains(id) || (minimum >= 0 ? elapsedDays < minimum : !eventObserved)) return this;
            List<string> next = new List<string>(unlocked); next.Add(id); letter = candidate;
            return new OpeningLetterAndMilestoneDirectorModel(OriginId, OpeningSent, next, sentFestivals);
        }
        public OpeningLetterAndMilestoneDirectorModel TryFestival(int year, OpeningChronicleSeason season, int ticks, bool homeAvailable, bool force, out OpeningChronicleTemplate letter)
        {
            OpeningChronicleFestivalKey key = new OpeningChronicleFestivalKey(year, season);
            if (ticks < 0) throw new ArgumentOutOfRangeException("ticks");
            letter = null;
            if (!homeAvailable || (!force && ticks < 60000)) return this;
            foreach (OpeningChronicleFestivalKey item in sentFestivals)
                if (item.Year == year && item.Season == season) return this;
            List<OpeningChronicleFestivalKey> next = new List<OpeningChronicleFestivalKey>(sentFestivals); next.Add(key);
            letter = OpeningChronicleCatalogue.Festival(season);
            return new OpeningLetterAndMilestoneDirectorModel(OriginId, OpeningSent, unlocked, next);
        }

        private string WriteXml(string digest)
        {
            StringBuilder result = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(result, settings))
            {
                writer.WriteStartElement("chronicle"); writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("origin", OriginId); writer.WriteAttributeString("opening", OpeningSent ? "true" : "false");
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                foreach (string id in unlocked) { writer.WriteStartElement("milestone"); writer.WriteAttributeString("id", id); writer.WriteEndElement(); }
                foreach (OpeningChronicleFestivalKey item in sentFestivals)
                {
                    writer.WriteStartElement("festival"); writer.WriteAttributeString("year", item.Year.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("season", item.Season.ToString()); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return result.ToString();
        }
        public string Digest()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(WriteXml(null));
            using (SHA256 hash = SHA256.Create())
            {
                byte[] value = hash.ComputeHash(bytes); StringBuilder text = new StringBuilder(64);
                foreach (byte b in value) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }
        public string ToXml() { return WriteXml(Digest()); }

        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new FormatException("Unexpected XML attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing XML attribute.");
        }
        public static OpeningLetterAndMilestoneDirectorModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml) || xml.Length > 1048576) throw new ArgumentException("Invalid XML length.", "xml");
            if (xml.IndexOf(new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' }), StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported content.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.IgnoreWhitespace = true; settings.MaxCharactersInDocument = 1048576;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            if (doc.ChildNodes.Count != 1 || doc.DocumentElement == null || doc.DocumentElement.Name != "chronicle") throw new FormatException("Invalid XML root.");
            XmlElement root = doc.DocumentElement; Attributes(root, "version", "origin", "opening", "sha256");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            string opening = root.GetAttribute("opening");
            if (opening != "true" && opening != "false") throw new FormatException("Invalid opening flag.");
            List<string> milestones = new List<string>(); List<OpeningChronicleFestivalKey> festivals = new List<OpeningChronicleFestivalKey>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.HasChildNodes) throw new FormatException("Invalid XML child.");
                if (item.Name == "milestone") { Attributes(item, "id"); milestones.Add(item.GetAttribute("id")); }
                else if (item.Name == "festival")
                {
                    Attributes(item, "year", "season"); int year;
                    string yearText = item.GetAttribute("year");
                    if (!Int32.TryParse(yearText, NumberStyles.None, CultureInfo.InvariantCulture, out year) || year.ToString(CultureInfo.InvariantCulture) != yearText) throw new FormatException("Invalid year.");
                    string seasonText = item.GetAttribute("season"); OpeningChronicleSeason season;
                    if (seasonText == "Spring") season = OpeningChronicleSeason.Spring;
                    else if (seasonText == "Summer") season = OpeningChronicleSeason.Summer;
                    else if (seasonText == "Autumn") season = OpeningChronicleSeason.Autumn;
                    else if (seasonText == "Winter") season = OpeningChronicleSeason.Winter;
                    else throw new FormatException("Invalid season.");
                    festivals.Add(new OpeningChronicleFestivalKey(year, season));
                }
                else throw new FormatException("Unknown XML element.");
            }
            OpeningLetterAndMilestoneDirectorModel result = new OpeningLetterAndMilestoneDirectorModel(root.GetAttribute("origin"), opening == "true", milestones, festivals);
            if (!String.Equals(root.GetAttribute("sha256"), result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
