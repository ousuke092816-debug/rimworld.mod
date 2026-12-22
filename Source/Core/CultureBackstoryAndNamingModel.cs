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
    public enum CultureStoryRole { Artisan, Diplomat, Guard }
    public enum CultureStoryStage { Childhood, Adulthood }
    public enum CultureNameKind { Male, Female, Family }

    internal static class CultureStoryRules
    {
        internal static readonly string[] En = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        internal static readonly string[] Ja = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        internal static readonly string[] Skills = { "Shooting", "Melee", "Construction", "Mining", "Cooking", "Plants", "Animals", "Crafting", "Artistic", "Medical", "Social", "Intellectual" };
        internal static readonly string[] Primary = { "Crafting", "Social", "Melee" };
        internal static void Text(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim() || value.Length > 1024) throw new ArgumentException("Invalid text.", parameter);
            if (value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Excluded content.", parameter);
            for (int i = 0; i < value.Length; i++) if (Char.IsControl(value[i])) throw new ArgumentException("Invalid control character.", parameter);
            try { XmlConvert.VerifyXmlChars(value); } catch (XmlException) { throw new ArgumentException("Invalid XML character.", parameter); }
        }
        internal static int Culture(string culture)
        {
            Text(culture, "culture");
            int index = Array.IndexOf(En, culture);
            if (index < 0) throw new ArgumentException("Unknown culture.", "culture");
            return index;
        }
        internal static void EnumRange(int value, int max, string parameter)
        {
            if (value < 0 || value > max) throw new ArgumentOutOfRangeException(parameter);
        }
    }

    public sealed class CultureStorySkill
    {
        public string Skill { get; private set; }
        public int Offset { get; private set; }
        public CultureStorySkill(string skill, int offset)
        {
            CultureStoryRules.Text(skill, "skill");
            if (Array.IndexOf(CultureStoryRules.Skills, skill) < 0) throw new ArgumentException("Unknown skill.", "skill");
            if (offset < -10 || offset > 10 || offset == 0) throw new ArgumentOutOfRangeException("offset");
            Skill = skill; Offset = offset;
        }
    }

    public sealed class CultureStoryEntry
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public CultureStoryRole Role { get; private set; }
        public CultureStoryStage Stage { get; private set; }
        public string TitleEn { get; private set; }
        public string TitleJa { get; private set; }
        public string DescriptionEn { get; private set; }
        public string DescriptionJa { get; private set; }
        public ReadOnlyCollection<CultureStorySkill> Skills { get; private set; }
        public CultureStoryEntry(string id, string culture, CultureStoryRole role, CultureStoryStage stage, string titleEn, string titleJa, string descriptionEn, string descriptionJa, IEnumerable<CultureStorySkill> skills)
        {
            CultureStoryRules.Text(id, "id");
            int cultureIndex = CultureStoryRules.Culture(culture);
            CultureStoryRules.EnumRange((int)role, 2, "role"); CultureStoryRules.EnumRange((int)stage, 1, "stage");
            if (id != culture + "_" + role.ToString() + "_" + stage.ToString()) throw new ArgumentException("ID must match culture, role and stage.", "id");
            CultureStoryRules.Text(titleEn, "titleEn"); CultureStoryRules.Text(titleJa, "titleJa");
            CultureStoryRules.Text(descriptionEn, "descriptionEn"); CultureStoryRules.Text(descriptionJa, "descriptionJa");
            if (titleEn.IndexOf(culture, StringComparison.Ordinal) < 0 || titleJa.IndexOf(CultureStoryRules.Ja[cultureIndex], StringComparison.Ordinal) < 0 ||
                descriptionEn.IndexOf(culture, StringComparison.Ordinal) < 0 || descriptionJa.IndexOf(CultureStoryRules.Ja[cultureIndex], StringComparison.Ordinal) < 0)
                throw new ArgumentException("Both languages must identify the same culture.");
            if (skills == null) throw new ArgumentNullException("skills");
            List<CultureStorySkill> copy = new List<CultureStorySkill>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            bool primary = false;
            foreach (CultureStorySkill skill in skills)
            {
                if (skill == null) throw new ArgumentException("Null skill.", "skills");
                if (!seen.Add(skill.Skill)) throw new ArgumentException("Duplicate skill.", "skills");
                if (skill.Skill == CultureStoryRules.Primary[(int)role] && skill.Offset > 0) primary = true;
                copy.Add(skill);
            }
            if (!primary || copy.Count > CultureStoryRules.Skills.Length) throw new ArgumentException("A positive role skill is required.", "skills");
            copy.Sort(delegate(CultureStorySkill a, CultureStorySkill b) { return StringComparer.Ordinal.Compare(a.Skill, b.Skill); });
            Id = id; Culture = culture; Role = role; Stage = stage; TitleEn = titleEn; TitleJa = titleJa;
            DescriptionEn = descriptionEn; DescriptionJa = descriptionJa; Skills = copy.AsReadOnly();
        }
    }

    public sealed class CulturePersonName
    {
        public string Culture { get; private set; }
        public CultureNameKind Kind { get; private set; }
        public string English { get; private set; }
        public string Japanese { get; private set; }
        public CulturePersonName(string culture, CultureNameKind kind, string english, string japanese)
        {
            CultureStoryRules.Culture(culture); CultureStoryRules.EnumRange((int)kind, 2, "kind");
            CultureStoryRules.Text(english, "english"); CultureStoryRules.Text(japanese, "japanese");
            Culture = culture; Kind = kind; English = english; Japanese = japanese;
        }
    }

    public sealed class CultureBackstoryAndNamingSnapshot
    {
        public ReadOnlyCollection<CultureStoryEntry> Stories { get; private set; }
        public ReadOnlyCollection<CulturePersonName> Names { get; private set; }
        public CultureBackstoryAndNamingSnapshot(IEnumerable<CultureStoryEntry> stories, IEnumerable<CulturePersonName> names)
        {
            if (stories == null) throw new ArgumentNullException("stories");
            if (names == null) throw new ArgumentNullException("names");
            List<CultureStoryEntry> storyList = new List<CultureStoryEntry>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (CultureStoryEntry story in stories)
            {
                if (story == null || !ids.Add(story.Id)) throw new ArgumentException("Null or duplicate story.", "stories");
                storyList.Add(story);
            }
            if (storyList.Count != 36) throw new ArgumentException("All 36 culture, role and stage combinations are required.", "stories");
            List<CulturePersonName> nameList = new List<CulturePersonName>();
            HashSet<string> nameEn = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> nameJa = new HashSet<string>(StringComparer.Ordinal);
            bool[,] buckets = new bool[6, 3];
            foreach (CulturePersonName name in names)
            {
                if (name == null) throw new ArgumentException("Null name.", "names");
                string key = name.Culture + "|" + name.Kind.ToString() + "|";
                if (!nameEn.Add(key + name.English) || !nameJa.Add(key + name.Japanese)) throw new ArgumentException("Duplicate name or translation.", "names");
                buckets[CultureStoryRules.Culture(name.Culture), (int)name.Kind] = true;
                nameList.Add(name);
                if (nameList.Count > 1800) throw new ArgumentException("Too many names.", "names");
            }
            for (int c = 0; c < 6; c++) for (int k = 0; k < 3; k++) if (!buckets[c, k]) throw new ArgumentException("Every culture and name category needs a translation pair.", "names");
            storyList.Sort(delegate(CultureStoryEntry a, CultureStoryEntry b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            nameList.Sort(delegate(CulturePersonName a, CulturePersonName b) {
                int n = StringComparer.Ordinal.Compare(a.Culture, b.Culture); if (n != 0) return n;
                n = ((int)a.Kind).CompareTo((int)b.Kind); if (n != 0) return n;
                return StringComparer.Ordinal.Compare(a.English, b.English);
            });
            Stories = storyList.AsReadOnly(); Names = nameList.AsReadOnly();
        }
    }

    public static class CultureBackstoryAndNamingModel
    {
        public static CultureBackstoryAndNamingSnapshot CreateDefault()
        {
            string[] rolesEn = { "artisan", "diplomat", "guard" };
            string[] rolesJa = { "職人", "外交官", "衛兵" };
            string[] verbsEn = { "learned to make and repair tools", "learned to negotiate between communities", "learned to protect the community" };
            string[] verbsJa = { "道具の製作と修理を学んだ", "共同体同士の交渉を学んだ", "共同体を守る術を学んだ" };
            string[] men = { "Aren", "Bram", "Darin", "Evan", "Kai", "Ren" };
            string[] menJa = { "アレン", "ブラム", "ダリン", "エヴァン", "カイ", "レン" };
            string[] women = { "Mira", "Nera", "Tessa", "Elin", "Nami", "Sora" };
            string[] womenJa = { "ミラ", "ネラ", "テッサ", "エリン", "ナミ", "ソラ" };
            string[] family = { "Stone", "Root", "Ember", "Crown", "Tide", "Sky" };
            string[] familyJa = { "ストーン", "ルート", "エンバー", "クラウン", "タイド", "スカイ" };
            List<CultureStoryEntry> stories = new List<CultureStoryEntry>(); List<CulturePersonName> names = new List<CulturePersonName>();
            for (int c = 0; c < 6; c++)
            {
                string culture = CultureStoryRules.En[c]; string ja = CultureStoryRules.Ja[c];
                names.Add(new CulturePersonName(culture, CultureNameKind.Male, men[c], menJa[c]));
                names.Add(new CulturePersonName(culture, CultureNameKind.Female, women[c], womenJa[c]));
                names.Add(new CulturePersonName(culture, CultureNameKind.Family, family[c], familyJa[c]));
                for (int r = 0; r < 3; r++) for (int s = 0; s < 2; s++)
                {
                    CultureStoryRole role = (CultureStoryRole)r; CultureStoryStage stage = (CultureStoryStage)s;
                    string titleEn = culture + " " + (s == 0 ? "apprentice " : "experienced ") + rolesEn[r];
                    string titleJa = ja + "の" + (s == 0 ? "見習い" : "熟練") + rolesJa[r];
                    string descEn = "In " + culture + ", this " + rolesEn[r] + " " + verbsEn[r] + (s == 0 ? " as a youth." : " and later taught others.");
                    string descJa = ja + "で、この" + rolesJa[r] + "は" + verbsJa[r] + (s == 0 ? "。" : "後、他の人にも教えた。");
                    stories.Add(new CultureStoryEntry(culture + "_" + role.ToString() + "_" + stage.ToString(), culture, role, stage, titleEn, titleJa, descEn, descJa,
                        new CultureStorySkill[] { new CultureStorySkill(CultureStoryRules.Primary[r], s == 0 ? 3 : 5) }));
                }
            }
            return new CultureBackstoryAndNamingSnapshot(stories, names);
        }

        private static string Payload(CultureBackstoryAndNamingSnapshot snapshot)
        {
            StringBuilder text = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("catalog"); w.WriteAttributeString("version", "1");
                foreach (CultureStoryEntry story in snapshot.Stories)
                {
                    w.WriteStartElement("story"); w.WriteAttributeString("id", story.Id); w.WriteAttributeString("culture", story.Culture);
                    w.WriteAttributeString("role", story.Role.ToString()); w.WriteAttributeString("stage", story.Stage.ToString());
                    w.WriteElementString("titleEn", story.TitleEn); w.WriteElementString("titleJa", story.TitleJa);
                    w.WriteElementString("descriptionEn", story.DescriptionEn); w.WriteElementString("descriptionJa", story.DescriptionJa);
                    foreach (CultureStorySkill skill in story.Skills) { w.WriteStartElement("skill"); w.WriteAttributeString("name", skill.Skill); w.WriteAttributeString("offset", skill.Offset.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                    w.WriteEndElement();
                }
                foreach (CulturePersonName name in snapshot.Names)
                {
                    w.WriteStartElement("name"); w.WriteAttributeString("culture", name.Culture); w.WriteAttributeString("kind", name.Kind.ToString());
                    w.WriteAttributeString("en", name.English); w.WriteAttributeString("ja", name.Japanese); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return text.ToString();
        }
        public static string Sha256(CultureBackstoryAndNamingSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(new UTF8Encoding(false).GetBytes(Payload(snapshot))); StringBuilder hex = new StringBuilder(64);
                foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return hex.ToString();
            }
        }
        public static string Serialize(CultureBackstoryAndNamingSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return "<snapshot sha256=\"" + Sha256(snapshot) + "\">" + Payload(snapshot) + "</snapshot>";
        }
        private static T ParseEnum<T>(string value) where T : struct
        {
            T parsed;
            if (!Enum.TryParse<T>(value, false, out parsed) || !Enum.IsDefined(typeof(T), parsed) || parsed.ToString() != value) throw new FormatException("Invalid enumeration.");
            return parsed;
        }
        public static CultureBackstoryAndNamingSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 2000000) throw new FormatException("XML too large.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 2000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            XmlElement catalog = root.SelectSingleNode("catalog") as XmlElement;
            if (catalog == null || catalog.GetAttribute("version") != "1") throw new FormatException("Invalid catalog version.");
            List<CultureStoryEntry> stories = new List<CultureStoryEntry>(); List<CulturePersonName> names = new List<CulturePersonName>();
            foreach (XmlNode node in catalog.ChildNodes)
            {
                XmlElement item = node as XmlElement; if (item == null) throw new FormatException("Invalid catalog item.");
                if (item.Name == "story")
                {
                    List<CultureStorySkill> skills = new List<CultureStorySkill>();
                    foreach (XmlNode skillNode in item.SelectNodes("skill"))
                    {
                        XmlElement skill = (XmlElement)skillNode; int offset;
                        if (!Int32.TryParse(skill.GetAttribute("offset"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out offset)) throw new FormatException("Invalid skill offset.");
                        skills.Add(new CultureStorySkill(skill.GetAttribute("name"), offset));
                    }
                    XmlNode enTitle = item.SelectSingleNode("titleEn"); XmlNode jaTitle = item.SelectSingleNode("titleJa");
                    XmlNode enDesc = item.SelectSingleNode("descriptionEn"); XmlNode jaDesc = item.SelectSingleNode("descriptionJa");
                    if (enTitle == null || jaTitle == null || enDesc == null || jaDesc == null) throw new FormatException("Missing translation.");
                    stories.Add(new CultureStoryEntry(item.GetAttribute("id"), item.GetAttribute("culture"), ParseEnum<CultureStoryRole>(item.GetAttribute("role")), ParseEnum<CultureStoryStage>(item.GetAttribute("stage")), enTitle.InnerText, jaTitle.InnerText, enDesc.InnerText, jaDesc.InnerText, skills));
                }
                else if (item.Name == "name") names.Add(new CulturePersonName(item.GetAttribute("culture"), ParseEnum<CultureNameKind>(item.GetAttribute("kind")), item.GetAttribute("en"), item.GetAttribute("ja")));
                else throw new FormatException("Unknown catalog item.");
            }
            CultureBackstoryAndNamingSnapshot result = new CultureBackstoryAndNamingSnapshot(stories, names);
            if (!String.Equals(xml, Serialize(result), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupted snapshot.");
            return result;
        }
    }
}
