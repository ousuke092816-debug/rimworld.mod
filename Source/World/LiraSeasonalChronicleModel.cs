using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum LiraSeason { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }
    public enum LiraCulture { Starmound = 0, Irontree = 1, Forge = 2, Whitecrown = 3, Tidering = 4, Skymark = 5 }

    // Immutable messages are persisted, so later catalogue edits cannot rewrite history.
    public sealed class LiraFestival
    {
        public int Year { get; private set; }
        public LiraSeason Season { get; private set; }
        public LiraCulture Culture { get; private set; }
        public string TitleJapanese { get; private set; }
        public string TitleEnglish { get; private set; }
        public string BodyJapanese { get; private set; }
        public string BodyEnglish { get; private set; }

        public LiraFestival(int year, LiraSeason season, LiraCulture culture, string titleJapanese,
            string titleEnglish, string bodyJapanese, string bodyEnglish)
        {
            if (year < 0) throw new ArgumentOutOfRangeException("year");
            if (!Enum.IsDefined(typeof(LiraSeason), season)) throw new ArgumentOutOfRangeException("season");
            if (!Enum.IsDefined(typeof(LiraCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            LiraValidation.Text(titleJapanese, "titleJapanese"); LiraValidation.Text(titleEnglish, "titleEnglish");
            LiraValidation.Text(bodyJapanese, "bodyJapanese"); LiraValidation.Text(bodyEnglish, "bodyEnglish");
            Year = year; Season = season; Culture = culture; TitleJapanese = titleJapanese;
            TitleEnglish = titleEnglish; BodyJapanese = bodyJapanese; BodyEnglish = bodyEnglish;
        }
    }

    public sealed class LiraAnnualMilestone
    {
        public int Year { get; private set; }
        public int ElapsedDays { get; private set; }
        public string TitleJapanese { get; private set; }
        public string TitleEnglish { get; private set; }
        public string BodyJapanese { get; private set; }
        public string BodyEnglish { get; private set; }

        public LiraAnnualMilestone(int year, int elapsedDays, string titleJapanese, string titleEnglish,
            string bodyJapanese, string bodyEnglish)
        {
            if (year != 1 && year != 3 && year != 5) throw new ArgumentOutOfRangeException("year");
            if (elapsedDays < year * 60) throw new ArgumentOutOfRangeException("elapsedDays");
            LiraValidation.Text(titleJapanese, "titleJapanese"); LiraValidation.Text(titleEnglish, "titleEnglish");
            LiraValidation.Text(bodyJapanese, "bodyJapanese"); LiraValidation.Text(bodyEnglish, "bodyEnglish");
            Year = year; ElapsedDays = elapsedDays; TitleJapanese = titleJapanese; TitleEnglish = titleEnglish;
            BodyJapanese = bodyJapanese; BodyEnglish = bodyEnglish;
        }
    }

    public static class LiraSeasonalCatalogue
    {
        private static readonly string[] CultureJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] CultureEn = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] SeasonJa = { "春", "夏", "秋", "冬" };
        private static readonly string[] SeasonEn = { "Spring", "Summer", "Autumn", "Winter" };
        private static readonly string[] ActivityJa = { "新しい芽吹きと記憶を迎えます", "人々の働きと交流を祝います", "収穫と備えに感謝します", "灯を囲み、受け継ぐ物語を語ります" };
        private static readonly string[] ActivityEn = { "welcomes new growth and shared memories", "celebrates work and fellowship", "gives thanks for the harvest and preparations", "gathers around the hearth to share inherited stories" };

        public static LiraFestival CreateFestival(int year, LiraSeason season, LiraCulture culture)
        {
            if (year < 0) throw new ArgumentOutOfRangeException("year");
            if (!Enum.IsDefined(typeof(LiraSeason), season)) throw new ArgumentOutOfRangeException("season");
            if (!Enum.IsDefined(typeof(LiraCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            int s = (int)season; int c = (int)culture;
            return new LiraFestival(year, season, culture,
                "リラの季節便：" + CultureJa[c] + "の" + SeasonJa[s] + "祭",
                "Lira's Seasonal Letter: " + CultureEn[c] + " " + SeasonEn[s] + " Festival",
                "リラ・継ぎ手より：" + CultureJa[c] + "は" + SeasonJa[s] + "に" + ActivityJa[s] + "。",
                "From Lira: " + CultureEn[c] + " " + ActivityEn[s] + " this " + SeasonEn[s].ToLowerInvariant() + ".");
        }

        public static LiraAnnualMilestone CreateMilestone(int year, int elapsedDays)
        {
            string number = year.ToString(CultureInfo.InvariantCulture);
            return new LiraAnnualMilestone(year, elapsedDays, "年代記：" + number + "年の歩み",
                "Chronicle: " + number + " Years", "リラ・継ぎ手より：" + number + "年の歩みを次の世代へ継ぎます。",
                "From Lira: We carry the memories of " + number + " years into the next generation.");
        }
    }

    // Festival keys are global to the year and season, independent of culture.
    public sealed class LiraSeasonalChronicleModel
    {
        private readonly List<LiraFestival> festivals;
        private readonly List<LiraAnnualMilestone> milestones;
        public IList<LiraFestival> Festivals { get { return festivals.AsReadOnly(); } }
        public IList<LiraAnnualMilestone> Milestones { get { return milestones.AsReadOnly(); } }

        public LiraSeasonalChronicleModel(IEnumerable<LiraFestival> festivals, IEnumerable<LiraAnnualMilestone> milestones)
        {
            if (festivals == null) throw new ArgumentNullException("festivals");
            if (milestones == null) throw new ArgumentNullException("milestones");
            this.festivals = new List<LiraFestival>(); this.milestones = new List<LiraAnnualMilestone>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (LiraFestival item in festivals)
            {
                if (item == null) throw new ArgumentException("Null festival.", "festivals");
                string key = item.Year.ToString(CultureInfo.InvariantCulture) + "/" + ((int)item.Season).ToString(CultureInfo.InvariantCulture);
                if (!keys.Add(key)) throw new ArgumentException("Duplicate year and season.", "festivals");
                this.festivals.Add(item);
            }
            HashSet<int> years = new HashSet<int>();
            foreach (LiraAnnualMilestone item in milestones)
            {
                if (item == null) throw new ArgumentException("Null milestone.", "milestones");
                if (!years.Add(item.Year)) throw new ArgumentException("Duplicate milestone year.", "milestones");
                this.milestones.Add(item);
            }
            this.festivals.Sort(delegate(LiraFestival a, LiraFestival b) { int n = a.Year.CompareTo(b.Year); return n != 0 ? n : a.Season.CompareTo(b.Season); });
            this.milestones.Sort(delegate(LiraAnnualMilestone a, LiraAnnualMilestone b) { return a.Year.CompareTo(b.Year); });
        }

        public static LiraSeasonalChronicleModel Empty()
        {
            return new LiraSeasonalChronicleModel(new LiraFestival[0], new LiraAnnualMilestone[0]);
        }

        public LiraSeasonalChronicleModel WithFestival(LiraFestival festival)
        {
            if (festival == null) throw new ArgumentNullException("festival");
            List<LiraFestival> next = new List<LiraFestival>(festivals); next.Add(festival);
            return new LiraSeasonalChronicleModel(next, milestones);
        }

        public LiraSeasonalChronicleModel WithMilestone(LiraAnnualMilestone milestone)
        {
            if (milestone == null) throw new ArgumentNullException("milestone");
            List<LiraAnnualMilestone> next = new List<LiraAnnualMilestone>(milestones); next.Add(milestone);
            return new LiraSeasonalChronicleModel(festivals, next);
        }
    }

    internal static class LiraValidation
    {
        internal static void Text(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value.Length > 4096) throw new ArgumentException("Invalid text length.", name);
            if (value.IndexOf(new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' }), StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Unsupported content.", name);
            try { XmlConvert.VerifyXmlChars(value); }
            catch (XmlException ex) { throw new ArgumentException("Invalid XML characters.", name, ex); }
            if (value.IndexOf('\r') >= 0) throw new ArgumentException("Use LF line endings.", name);
        }
    }

    public static class LiraSeasonalChronicleXml
    {
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static void Attr(XmlWriter writer, string name, string value) { writer.WriteAttributeString(name, value); }
        private static void Message(XmlWriter w, string ja, string en, string bodyJa, string bodyEn)
        {
            w.WriteElementString("titleJa", ja); w.WriteElementString("titleEn", en);
            w.WriteElementString("bodyJa", bodyJa); w.WriteElementString("bodyEn", bodyEn);
        }
        private static string Render(LiraSeasonalChronicleModel model, string hash)
        {
            StringBuilder sb = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(sb, settings))
            {
                w.WriteStartElement("liraChronicle"); Attr(w, "version", "1");
                if (hash != null) Attr(w, "sha256", hash);
                w.WriteStartElement("festivals");
                foreach (LiraFestival f in model.Festivals)
                {
                    w.WriteStartElement("festival"); Attr(w, "year", Number(f.Year));
                    Attr(w, "season", f.Season.ToString()); Attr(w, "culture", f.Culture.ToString());
                    Message(w, f.TitleJapanese, f.TitleEnglish, f.BodyJapanese, f.BodyEnglish); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteStartElement("milestones");
                foreach (LiraAnnualMilestone m in model.Milestones)
                {
                    w.WriteStartElement("milestone"); Attr(w, "year", Number(m.Year)); Attr(w, "elapsedDays", Number(m.ElapsedDays));
                    Message(w, m.TitleJapanese, m.TitleEnglish, m.BodyJapanese, m.BodyEnglish); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return sb.ToString();
        }
        public static string Digest(LiraSeasonalChronicleModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            byte[] data = Encoding.UTF8.GetBytes(Render(model, null));
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }
        public static string Serialize(LiraSeasonalChronicleModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            return Render(model, Digest(model));
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }
        private static List<XmlElement> Children(XmlElement element)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in element.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null) throw new FormatException("Unexpected XML node.");
                result.Add(child);
            }
            return result;
        }
        private static string[] ReadMessage(XmlElement e)
        {
            string[] names = { "titleJa", "titleEn", "bodyJa", "bodyEn" }; string[] values = new string[4];
            List<XmlElement> children = Children(e);
            if (children.Count != 4) throw new FormatException("Invalid message.");
            for (int i = 0; i < 4; i++)
            {
                XmlElement child = children[i];
                if (child.Name != names[i]) throw new FormatException("Invalid message field.");
                Attributes(child);
                foreach (XmlNode node in child.ChildNodes) if (node.NodeType != XmlNodeType.Text) throw new FormatException("Invalid text node.");
                values[i] = child.InnerText;
            }
            return values;
        }
        private static int ParseInt(string value)
        {
            int result;
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result) || Number(result) != value)
                throw new FormatException("Invalid integer.");
            return result;
        }
        public static LiraSeasonalChronicleModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null; settings.IgnoreWhitespace = true; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader r = XmlReader.Create(sr, settings)) doc.Load(r);
            if (doc.ChildNodes.Count != 1 || doc.DocumentElement == null || doc.DocumentElement.Name != "liraChronicle") throw new FormatException("Invalid root.");
            XmlElement root = doc.DocumentElement; Attributes(root, "version", "sha256");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<XmlElement> sections = Children(root);
            if (sections.Count != 2 || sections[0].Name != "festivals" || sections[1].Name != "milestones") throw new FormatException("Invalid sections.");
            Attributes(sections[0]); Attributes(sections[1]);
            List<LiraFestival> festivals = new List<LiraFestival>();
            foreach (XmlElement e in Children(sections[0]))
            {
                if (e.Name != "festival") throw new FormatException("Invalid festival.");
                Attributes(e, "year", "season", "culture");
                LiraSeason season; LiraCulture culture;
                if (!Enum.TryParse<LiraSeason>(e.GetAttribute("season"), false, out season) || !Enum.IsDefined(typeof(LiraSeason), season) || season.ToString() != e.GetAttribute("season")) throw new FormatException("Invalid season.");
                if (!Enum.TryParse<LiraCulture>(e.GetAttribute("culture"), false, out culture) || !Enum.IsDefined(typeof(LiraCulture), culture) || culture.ToString() != e.GetAttribute("culture")) throw new FormatException("Invalid culture.");
                string[] t = ReadMessage(e);
                festivals.Add(new LiraFestival(ParseInt(e.GetAttribute("year")), season, culture, t[0], t[1], t[2], t[3]));
            }
            List<LiraAnnualMilestone> milestones = new List<LiraAnnualMilestone>();
            foreach (XmlElement e in Children(sections[1]))
            {
                if (e.Name != "milestone") throw new FormatException("Invalid milestone.");
                Attributes(e, "year", "elapsedDays"); string[] t = ReadMessage(e);
                milestones.Add(new LiraAnnualMilestone(ParseInt(e.GetAttribute("year")), ParseInt(e.GetAttribute("elapsedDays")), t[0], t[1], t[2], t[3]));
            }
            LiraSeasonalChronicleModel result = new LiraSeasonalChronicleModel(festivals, milestones);
            if (!String.Equals(root.GetAttribute("sha256"), Digest(result), StringComparison.Ordinal)) throw new FormatException("SHA-256 mismatch.");
            return result;
        }
    }
}
