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
    // All work-tag and trait rules are supplied by the caller. They are not a
    // claim that the native game's definitions have been exhaustively read.
    internal static class BackstoryCompatibilityRules
    {
        internal static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        internal static readonly string[] Roles = { "Artisan", "Diplomat", "Guard" };
        internal static readonly string[] Skills = { "Shooting", "Melee", "Construction", "Mining", "Cooking", "Plants", "Animals", "Crafting", "Artistic", "Medical", "Social", "Intellectual" };

        internal static string Id(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.Length == 0 || value.Length > 128 || value != value.Trim()) throw new ArgumentException("Invalid identifier.", parameter);
            if (value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Excluded content.", parameter);
            for (int i = 0; i < value.Length; i++)
                if (!(Char.IsLetterOrDigit(value[i]) || value[i] == '_' || value[i] == '-' || value[i] == '.')) throw new ArgumentException("Invalid identifier.", parameter);
            return value;
        }
        internal static void Skill(string value) { Id(value, "skill"); if (Array.IndexOf(Skills, value) < 0) throw new ArgumentException("Unknown skill.", "skill"); }
        internal static ReadOnlyCollection<string> Ids(IEnumerable<string> values, string parameter)
        {
            if (values == null) throw new ArgumentNullException(parameter);
            List<string> copy = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string value in values) { Id(value, parameter); if (!seen.Add(value)) throw new ArgumentException("Duplicate identifier.", parameter); copy.Add(value); if (copy.Count > 128) throw new ArgumentException("Too many identifiers.", parameter); }
            copy.Sort(StringComparer.Ordinal); return copy.AsReadOnly();
        }
        internal static ReadOnlyCollection<BackstorySkillOffset> Offsets(IEnumerable<BackstorySkillOffset> values)
        {
            if (values == null) throw new ArgumentNullException("offsets");
            List<BackstorySkillOffset> copy = new List<BackstorySkillOffset>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (BackstorySkillOffset value in values) { if (value == null || !seen.Add(value.Skill)) throw new ArgumentException("Null or duplicate skill.", "offsets"); copy.Add(value); }
            copy.Sort(delegate(BackstorySkillOffset a, BackstorySkillOffset b) { return StringComparer.Ordinal.Compare(a.Skill, b.Skill); }); return copy.AsReadOnly();
        }
    }

    public sealed class BackstorySkillOffset
    {
        public string Skill { get; private set; }
        public int Offset { get; private set; }
        public BackstorySkillOffset(string skill, int offset)
        {
            BackstoryCompatibilityRules.Skill(skill); if (offset < -20 || offset > 20 || offset == 0) throw new ArgumentOutOfRangeException("offset");
            Skill = skill; Offset = offset;
        }
    }

    public sealed class BackstoryCompatibilityStory
    {
        public string Culture { get; private set; }
        public string Role { get; private set; }
        public string Stage { get; private set; }
        public string Id { get { return Culture + "_" + Role + "_" + Stage; } }
        public ReadOnlyCollection<string> DisabledTags { get; private set; }
        public ReadOnlyCollection<BackstorySkillOffset> Offsets { get; private set; }
        public BackstoryCompatibilityStory(string culture, string role, string stage, IEnumerable<string> disabledTags, IEnumerable<BackstorySkillOffset> offsets)
        {
            BackstoryCompatibilityRules.Id(culture, "culture"); BackstoryCompatibilityRules.Id(role, "role"); BackstoryCompatibilityRules.Id(stage, "stage");
            if (Array.IndexOf(BackstoryCompatibilityRules.Cultures, culture) < 0 || Array.IndexOf(BackstoryCompatibilityRules.Roles, role) < 0 || (stage != "Childhood" && stage != "Adulthood")) throw new ArgumentException("Unknown culture, role or stage.");
            Culture = culture; Role = role; Stage = stage; DisabledTags = BackstoryCompatibilityRules.Ids(disabledTags, "disabledTags"); Offsets = BackstoryCompatibilityRules.Offsets(offsets);
        }
    }

    public sealed class BackstoryCompatibilityTrait
    {
        public string Id { get; private set; }
        public ReadOnlyCollection<string> DisabledTags { get; private set; }
        public ReadOnlyCollection<string> IncompatibleTraits { get; private set; }
        public ReadOnlyCollection<BackstorySkillOffset> Offsets { get; private set; }
        public BackstoryCompatibilityTrait(string id, IEnumerable<string> disabledTags, IEnumerable<string> incompatibleTraits, IEnumerable<BackstorySkillOffset> offsets)
        {
            Id = BackstoryCompatibilityRules.Id(id, "id"); DisabledTags = BackstoryCompatibilityRules.Ids(disabledTags, "disabledTags"); IncompatibleTraits = BackstoryCompatibilityRules.Ids(incompatibleTraits, "incompatibleTraits"); Offsets = BackstoryCompatibilityRules.Offsets(offsets);
            foreach (string other in IncompatibleTraits) if (String.Equals(id, other, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("A trait cannot conflict with itself.");
        }
    }

    public sealed class BackstorySkillWorkTags
    {
        public string Skill { get; private set; }
        public ReadOnlyCollection<string> Tags { get; private set; }
        public BackstorySkillWorkTags(string skill, IEnumerable<string> tags)
        {
            BackstoryCompatibilityRules.Skill(skill); Skill = skill; Tags = BackstoryCompatibilityRules.Ids(tags, "tags");
            if (Tags.Count == 0) throw new ArgumentException("Each skill requires explicit work tags.", "tags");
        }
    }

    public sealed class BackstoryCompatibilitySnapshot
    {
        public ReadOnlyCollection<BackstoryCompatibilityStory> Stories { get; private set; }
        public ReadOnlyCollection<BackstoryCompatibilityTrait> Traits { get; private set; }
        public ReadOnlyCollection<BackstorySkillWorkTags> SkillTags { get; private set; }
        public BackstoryCompatibilitySnapshot(IEnumerable<BackstoryCompatibilityStory> stories, IEnumerable<BackstoryCompatibilityTrait> traits, IEnumerable<BackstorySkillWorkTags> skillTags)
        {
            if (stories == null) throw new ArgumentNullException("stories"); if (traits == null) throw new ArgumentNullException("traits"); if (skillTags == null) throw new ArgumentNullException("skillTags");
            List<BackstoryCompatibilityStory> ss = new List<BackstoryCompatibilityStory>(); HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (BackstoryCompatibilityStory s in stories) { if (s == null || !seen.Add(s.Id)) throw new ArgumentException("Null or duplicate story."); ss.Add(s); if (ss.Count > 36) throw new ArgumentException("Too many stories."); }
            if (ss.Count != 36) throw new ArgumentException("All 36 stories are required.");
            List<BackstoryCompatibilityTrait> ts = new List<BackstoryCompatibilityTrait>(); seen.Clear();
            foreach (BackstoryCompatibilityTrait t in traits) { if (t == null || !seen.Add(t.Id)) throw new ArgumentException("Null or duplicate trait."); ts.Add(t); if (ts.Count > 256) throw new ArgumentException("Too many traits."); }
            if (ts.Count == 0) throw new ArgumentException("At least one trait is required.");
            foreach (BackstoryCompatibilityTrait t in ts) foreach (string other in t.IncompatibleTraits) if (!seen.Contains(other)) throw new ArgumentException("Unknown incompatible trait.");
            List<BackstorySkillWorkTags> maps = new List<BackstorySkillWorkTags>(); seen.Clear();
            foreach (BackstorySkillWorkTags map in skillTags) { if (map == null || !seen.Add(map.Skill)) throw new ArgumentException("Null or duplicate skill mapping."); maps.Add(map); }
            if (maps.Count != BackstoryCompatibilityRules.Skills.Length) throw new ArgumentException("All skill mappings are required.");
            ss.Sort(delegate(BackstoryCompatibilityStory a, BackstoryCompatibilityStory b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            ts.Sort(delegate(BackstoryCompatibilityTrait a, BackstoryCompatibilityTrait b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            maps.Sort(delegate(BackstorySkillWorkTags a, BackstorySkillWorkTags b) { return StringComparer.Ordinal.Compare(a.Skill, b.Skill); });
            Stories = ss.AsReadOnly(); Traits = ts.AsReadOnly(); SkillTags = maps.AsReadOnly();
        }
    }

    public sealed class BackstoryCompatibilityResult
    {
        public string ChildhoodId { get; private set; }
        public string AdulthoodId { get; private set; }
        public ReadOnlyCollection<string> Traits { get; private set; }
        public ReadOnlyCollection<string> Conflicts { get; private set; }
        public ReadOnlyCollection<BackstorySkillOffset> CombinedOffsets { get; private set; }
        public bool Compatible { get { return Conflicts.Count == 0; } }
        internal BackstoryCompatibilityResult(string childhood, string adulthood, ReadOnlyCollection<string> traits, List<string> conflicts, List<BackstorySkillOffset> offsets)
        { ChildhoodId = childhood; AdulthoodId = adulthood; Traits = traits; Conflicts = conflicts.AsReadOnly(); CombinedOffsets = offsets.AsReadOnly(); }
    }

    public static class BackstoryTraitCompatibilityModel
    {
        // This is the 36-entry planning catalogue from CultureBackstoryAndNamingModel.
        public static ReadOnlyCollection<BackstoryCompatibilityStory> CreateDefaultStories()
        {
            string[] primary = { "Crafting", "Social", "Melee" }; List<BackstoryCompatibilityStory> stories = new List<BackstoryCompatibilityStory>();
            foreach (string culture in BackstoryCompatibilityRules.Cultures) for (int r = 0; r < 3; r++) for (int s = 0; s < 2; s++)
                stories.Add(new BackstoryCompatibilityStory(culture, BackstoryCompatibilityRules.Roles[r], s == 0 ? "Childhood" : "Adulthood", new string[0], new BackstorySkillOffset[] { new BackstorySkillOffset(primary[r], s == 0 ? 3 : 5) }));
            return stories.AsReadOnly();
        }
        public static BackstoryCompatibilityResult Evaluate(BackstoryCompatibilitySnapshot snapshot, string childhoodId, string adulthoodId, IEnumerable<string> traitIds)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot"); BackstoryCompatibilityRules.Id(childhoodId, "childhoodId"); BackstoryCompatibilityRules.Id(adulthoodId, "adulthoodId");
            ReadOnlyCollection<string> selected = BackstoryCompatibilityRules.Ids(traitIds, "traitIds");
            BackstoryCompatibilityStory child = null, adult = null;
            foreach (BackstoryCompatibilityStory s in snapshot.Stories) { if (s.Id == childhoodId) child = s; if (s.Id == adulthoodId) adult = s; }
            if (child == null || adult == null || child.Stage != "Childhood" || adult.Stage != "Adulthood" || child.Culture != adult.Culture) throw new ArgumentException("Expected same-culture childhood and adulthood.");
            List<BackstoryCompatibilityTrait> traits = new List<BackstoryCompatibilityTrait>();
            foreach (string id in selected) { BackstoryCompatibilityTrait found = null; foreach (BackstoryCompatibilityTrait t in snapshot.Traits) if (t.Id == id) found = t; if (found == null) throw new ArgumentException("Unknown trait."); traits.Add(found); }
            HashSet<string> disabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase); Dictionary<string, int> totals = new Dictionary<string, int>(StringComparer.Ordinal); List<string> conflicts = new List<string>();
            Add(disabled, totals, child.DisabledTags, child.Offsets); Add(disabled, totals, adult.DisabledTags, adult.Offsets);
            foreach (BackstoryCompatibilityTrait t in traits) Add(disabled, totals, t.DisabledTags, t.Offsets);
            for (int i = 0; i < traits.Count; i++) for (int j = i + 1; j < traits.Count; j++)
                if (Contains(traits[i].IncompatibleTraits, traits[j].Id) || Contains(traits[j].IncompatibleTraits, traits[i].Id)) conflicts.Add("traits:" + traits[i].Id + ":" + traits[j].Id);
            List<BackstorySkillOffset> combined = new List<BackstorySkillOffset>();
            foreach (BackstorySkillWorkTags m in snapshot.SkillTags)
            {
                int value; if (!totals.TryGetValue(m.Skill, out value)) continue;
                foreach (string tag in m.Tags) if (disabled.Contains(tag)) conflicts.Add("disabled:" + m.Skill + ":" + tag);
                if (value < -20 || value > 20) conflicts.Add("offset-range:" + m.Skill);
                else if (value != 0) combined.Add(new BackstorySkillOffset(m.Skill, value));
            }
            conflicts.Sort(StringComparer.Ordinal); return new BackstoryCompatibilityResult(child.Id, adult.Id, selected, conflicts, combined);
        }
        private static bool Contains(ReadOnlyCollection<string> values, string value) { foreach (string s in values) if (String.Equals(s, value, StringComparison.OrdinalIgnoreCase)) return true; return false; }
        private static void Add(HashSet<string> disabled, Dictionary<string, int> totals, ReadOnlyCollection<string> tags, ReadOnlyCollection<BackstorySkillOffset> offsets)
        {
            foreach (string tag in tags) disabled.Add(tag);
            foreach (BackstorySkillOffset offset in offsets) { int value; totals.TryGetValue(offset.Skill, out value); totals[offset.Skill] = value + offset.Offset; }
        }
        // Exhaustively audit each same-culture childhood/adulthood pair against
        // each supplied single-trait candidate, retaining failures as evidence.
        public static ReadOnlyCollection<BackstoryCompatibilityResult> AuditAll(BackstoryCompatibilitySnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            List<BackstoryCompatibilityResult> results = new List<BackstoryCompatibilityResult>();
            foreach (BackstoryCompatibilityStory c in snapshot.Stories) if (c.Stage == "Childhood")
                foreach (BackstoryCompatibilityStory a in snapshot.Stories) if (a.Stage == "Adulthood" && a.Culture == c.Culture)
                    foreach (BackstoryCompatibilityTrait t in snapshot.Traits) results.Add(Evaluate(snapshot, c.Id, a.Id, new string[] { t.Id }));
            return results.AsReadOnly();
        }
        // Highest sum of combined offsets; lexical IDs break ties. Null means no eligible combination.
        public static BackstoryCompatibilityResult Recommend(BackstoryCompatibilitySnapshot snapshot, string culture, IEnumerable<string> candidateTraits)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot"); BackstoryCompatibilityRules.Id(culture, "culture"); if (Array.IndexOf(BackstoryCompatibilityRules.Cultures, culture) < 0) throw new ArgumentException("Unknown culture.");
            ReadOnlyCollection<string> candidates = BackstoryCompatibilityRules.Ids(candidateTraits, "candidateTraits"); if (candidates.Count == 0) throw new ArgumentException("At least one candidate is required.");
            BackstoryCompatibilityResult best = null; int bestScore = Int32.MinValue;
            foreach (BackstoryCompatibilityStory c in snapshot.Stories) if (c.Culture == culture && c.Stage == "Childhood")
                foreach (BackstoryCompatibilityStory a in snapshot.Stories) if (a.Culture == culture && a.Stage == "Adulthood")
                    foreach (string trait in candidates) { BackstoryCompatibilityResult result = Evaluate(snapshot, c.Id, a.Id, new string[] { trait }); if (!result.Compatible) continue; int score = 0; foreach (BackstorySkillOffset o in result.CombinedOffsets) score += o.Offset; if (best == null || score > bestScore) { best = result; bestScore = score; } }
            return best;
        }
    }

    public static class BackstoryCompatibilityXml
    {
        private static XmlWriterSettings Settings()
        {
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None; return settings;
        }
        private static void Attribute(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static void WriteIds(XmlWriter w, string element, ReadOnlyCollection<string> ids)
        { foreach (string id in ids) { w.WriteStartElement(element); Attribute(w, "id", id); w.WriteEndElement(); } }
        private static void WriteOffsets(XmlWriter w, ReadOnlyCollection<BackstorySkillOffset> offsets)
        { foreach (BackstorySkillOffset o in offsets) { w.WriteStartElement("offset"); Attribute(w, "skill", o.Skill); Attribute(w, "value", o.Offset.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); } }
        private static string Payload(BackstoryCompatibilitySnapshot snapshot)
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, Settings()))
            {
                w.WriteStartElement("catalogue"); Attribute(w, "version", "1");
                foreach (BackstoryCompatibilityStory s in snapshot.Stories)
                { w.WriteStartElement("story"); Attribute(w, "culture", s.Culture); Attribute(w, "role", s.Role); Attribute(w, "stage", s.Stage); WriteIds(w, "disabled", s.DisabledTags); WriteOffsets(w, s.Offsets); w.WriteEndElement(); }
                foreach (BackstoryCompatibilityTrait t in snapshot.Traits)
                { w.WriteStartElement("trait"); Attribute(w, "id", t.Id); WriteIds(w, "disabled", t.DisabledTags); WriteIds(w, "incompatible", t.IncompatibleTraits); WriteOffsets(w, t.Offsets); w.WriteEndElement(); }
                foreach (BackstorySkillWorkTags m in snapshot.SkillTags)
                { w.WriteStartElement("skillTags"); Attribute(w, "skill", m.Skill); WriteIds(w, "tag", m.Tags); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(BackstoryCompatibilitySnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(snapshot))); StringBuilder b = new StringBuilder(); foreach (byte part in hash) b.Append(part.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public static string Serialize(BackstoryCompatibilitySnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            StringBuilder b = new StringBuilder(); using (XmlWriter w = XmlWriter.Create(b, Settings())) { w.WriteStartElement("compatibility"); Attribute(w, "sha256", Digest(snapshot)); w.WriteRaw(Payload(snapshot)); w.WriteEndElement(); } return b.ToString();
        }
        private static string Attr(XmlElement e, string name)
        { if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name); return e.GetAttribute(name); }
        private static List<string> ReadIds(XmlElement e, string name)
        { List<string> result = new List<string>(); foreach (XmlNode node in e.ChildNodes) { XmlElement child = node as XmlElement; if (child != null && child.Name == name) result.Add(Attr(child, "id")); } return result; }
        private static List<BackstorySkillOffset> ReadOffsets(XmlElement e)
        {
            List<BackstorySkillOffset> result = new List<BackstorySkillOffset>();
            foreach (XmlNode node in e.ChildNodes) { XmlElement child = node as XmlElement; if (child != null && child.Name == "offset") { int value; if (!Int32.TryParse(Attr(child, "value"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid offset."); result.Add(new BackstorySkillOffset(Attr(child, "skill"), value)); } }
            return result;
        }
        public static BackstoryCompatibilitySnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml"); if (xml.Length == 0 || xml.Length > 2000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 2000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement; if (root == null || root.Name != "compatibility") throw new FormatException("Invalid root.");
            string digest = Attr(root, "sha256"); XmlElement catalogue = root.FirstChild as XmlElement;
            if (catalogue == null || catalogue.Name != "catalogue" || Attr(catalogue, "version") != "1") throw new FormatException("Invalid catalogue.");
            List<BackstoryCompatibilityStory> stories = new List<BackstoryCompatibilityStory>(); List<BackstoryCompatibilityTrait> traits = new List<BackstoryCompatibilityTrait>(); List<BackstorySkillWorkTags> maps = new List<BackstorySkillWorkTags>();
            foreach (XmlNode node in catalogue.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Unexpected node.");
                if (e.Name == "story") stories.Add(new BackstoryCompatibilityStory(Attr(e, "culture"), Attr(e, "role"), Attr(e, "stage"), ReadIds(e, "disabled"), ReadOffsets(e)));
                else if (e.Name == "trait") traits.Add(new BackstoryCompatibilityTrait(Attr(e, "id"), ReadIds(e, "disabled"), ReadIds(e, "incompatible"), ReadOffsets(e)));
                else if (e.Name == "skillTags") maps.Add(new BackstorySkillWorkTags(Attr(e, "skill"), ReadIds(e, "tag")));
                else throw new FormatException("Unexpected element.");
            }
            BackstoryCompatibilitySnapshot snapshot = new BackstoryCompatibilitySnapshot(stories, traits, maps);
            if (!String.Equals(digest, Digest(snapshot), StringComparison.Ordinal) || !String.Equals(xml, Serialize(snapshot), StringComparison.Ordinal)) throw new FormatException("Digest or canonical XML mismatch.");
            return snapshot;
        }
    }
}
