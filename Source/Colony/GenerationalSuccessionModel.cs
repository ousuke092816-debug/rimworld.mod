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
    // A detached snapshot. Skills and parent identifiers cannot be changed through it.
    public sealed class SuccessionPawn
    {
        private readonly ReadOnlyDictionary<string, int> skills;
        public string Id { get; private set; }
        public string SiteId { get; private set; }
        public int BiologicalAgeDays { get; private set; }
        public string Parent1Id { get; private set; }
        public string Parent2Id { get; private set; }
        public bool Retired { get; private set; }
        public bool Dead { get; private set; }
        public string CorpseId { get; private set; }
        public string MentorId { get; private set; }
        public IDictionary<string, int> Skills { get { return skills; } }
        internal SuccessionPawn(GenerationalSuccessionModel.Pawn p)
        {
            Id = p.Id; SiteId = p.Site; BiologicalAgeDays = p.Age;
            Parent1Id = p.Parent1; Parent2Id = p.Parent2; Retired = p.Retired;
            Dead = p.Dead; CorpseId = p.Corpse; MentorId = p.Mentor;
            skills = new ReadOnlyDictionary<string, int>(new SortedDictionary<string, int>(p.Skills, StringComparer.Ordinal));
        }
    }

    // Policy values are model assumptions, not assertions about RimWorld's age rules.
    public sealed class GenerationalSuccessionModel
    {
        public const int DaysPerYear = 60;
        public const int AdultAgeDays = 18 * DaysPerYear;
        public const int ElderAgeDays = 60 * DaysPerYear;
        public const int MaximumAgeDays = 1000000;
        public const int MaximumEvents = 10000;
        internal sealed class Pawn
        {
            internal string Id, Site, Parent1, Parent2, Corpse = "", Mentor = "";
            internal int Age;
            internal bool Dead, Retired;
            internal SortedDictionary<string, int> Skills = new SortedDictionary<string, int>(StringComparer.Ordinal);
        }
        internal sealed class Entry
        {
            internal string Kind, A, B, C, D, E;
            internal int N;
            internal Entry(string kind, string a, string b, string c, string d, string e, int n)
            { Kind = kind; A = a; B = b; C = c; D = d; E = e; N = n; }
        }
        private readonly SortedDictionary<string, Pawn> pawns = new SortedDictionary<string, Pawn>(StringComparer.Ordinal);
        private readonly HashSet<string> corpses = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<Entry> events = new List<Entry>();
        internal IList<Entry> Events { get { return events.AsReadOnly(); } }
        public int EventCount { get { return events.Count; } }
        public ReadOnlyCollection<SuccessionPawn> Pawns
        {
            get { List<SuccessionPawn> result = new List<SuccessionPawn>(); foreach (Pawn p in pawns.Values) result.Add(new SuccessionPawn(p)); return result.AsReadOnly(); }
        }
        public SuccessionPawn GetPawn(string id) { return new SuccessionPawn(Find(id)); }
        internal static void CheckId(string id)
        {
            if (String.IsNullOrEmpty(id) || id.Length > 64) throw new ArgumentException("Invalid identifier.");
            foreach (char c in id)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Identifiers must use ASCII letters, digits, underscore, hyphen or period.");
        }
        private static string OptionalId(string id) { if (id == null) return ""; if (id.Length != 0) CheckId(id); return id; }
        private Pawn Find(string id) { CheckId(id); Pawn p; if (!pawns.TryGetValue(id, out p)) throw new ArgumentException("Unknown pawn."); return p; }
        private void Room() { if (events.Count >= MaximumEvents) throw new InvalidOperationException("Event limit reached."); }
        private void Record(string kind, string a, string b, string c, string d, string e, int n) { events.Add(new Entry(kind, a, b, c, d, e, n)); }
        private static string EncodeSkills(IDictionary<string, int> skills)
        {
            if (skills == null || skills.Count > 64) throw new ArgumentException("Invalid skills.");
            SortedDictionary<string, int> ordered = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> pair in skills)
            { CheckId(pair.Key); if (pair.Value < 0 || pair.Value > 20) throw new ArgumentOutOfRangeException("skills"); ordered.Add(pair.Key, pair.Value); }
            StringBuilder b = new StringBuilder();
            foreach (KeyValuePair<string, int> pair in ordered)
            { if (b.Length > 0) b.Append(';'); b.Append(pair.Key).Append('=').Append(pair.Value.ToString(CultureInfo.InvariantCulture)); }
            return b.ToString();
        }
        internal static IDictionary<string, int> DecodeSkills(string encoded)
        {
            SortedDictionary<string, int> result = new SortedDictionary<string, int>(StringComparer.Ordinal);
            if (encoded.Length != 0) foreach (string entry in encoded.Split(';'))
            {
                string[] parts = entry.Split('='); int value;
                if (parts.Length != 2 || !Int32.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid skills.");
                CheckId(parts[0]); if (value < 0 || value > 20) throw new FormatException("Invalid skill level."); result.Add(parts[0], value);
            }
            if (EncodeSkills(result) != encoded) throw new FormatException("Noncanonical skills.");
            return result;
        }
        public void AddPawn(string id, string siteId, int ageDays, string parent1Id, string parent2Id, IDictionary<string, int> skills)
        {
            Room(); CheckId(id); CheckId(siteId); parent1Id = OptionalId(parent1Id); parent2Id = OptionalId(parent2Id);
            if (ageDays < 0 || ageDays > MaximumAgeDays) throw new ArgumentOutOfRangeException("ageDays");
            if (pawns.ContainsKey(id) || corpses.Contains(id)) throw new InvalidOperationException("Identifier already used.");
            if (parent1Id.Length > 0 && parent1Id == parent2Id) throw new ArgumentException("Parents must differ.");
            foreach (string parentId in new string[] { parent1Id, parent2Id }) if (parentId.Length > 0)
            { Pawn parent = Find(parentId); if ((long)parent.Age - ageDays < AdultAgeDays) throw new ArgumentException("Parent is too young."); }
            string encoded = EncodeSkills(skills);
            Pawn p = new Pawn(); p.Id = id; p.Site = siteId; p.Age = ageDays; p.Parent1 = parent1Id; p.Parent2 = parent2Id;
            foreach (KeyValuePair<string, int> skill in skills) p.Skills.Add(skill.Key, skill.Value);
            pawns.Add(id, p); Record("add", id, siteId, parent1Id, parent2Id, encoded, ageDays);
        }
        public void AdvanceDays(int days)
        {
            Room(); if (days <= 0) throw new ArgumentOutOfRangeException("days");
            foreach (Pawn p in pawns.Values) if (!p.Dead && (long)p.Age + days > MaximumAgeDays) throw new InvalidOperationException("Age limit exceeded.");
            foreach (Pawn p in pawns.Values) if (!p.Dead) p.Age += days;
            Record("age", "", "", "", "", "", days);
        }
        public void PairMentor(string mentorId, string apprenticeId)
        {
            Room(); Pawn m = Find(mentorId); Pawn a = Find(apprenticeId);
            if (m == a || m.Dead || a.Dead || m.Retired || a.Retired || m.Site != a.Site || m.Age < AdultAgeDays || m.Age <= a.Age || a.Mentor.Length != 0)
                throw new InvalidOperationException("Invalid mentorship.");
            a.Mentor = m.Id; Record("pair", mentorId, apprenticeId, "", "", "", 0);
        }
        public void EndMentorship(string apprenticeId)
        {
            Room(); Pawn a = Find(apprenticeId); if (a.Mentor.Length == 0) throw new InvalidOperationException("No mentorship.");
            a.Mentor = ""; Record("end", apprenticeId, "", "", "", "", 0);
        }
        public void Teach(string apprenticeId, string skillId, int levels)
        {
            Room(); CheckId(skillId); Pawn a = Find(apprenticeId);
            if (a.Dead || a.Retired || a.Mentor.Length == 0 || levels < 1 || levels > 2) throw new InvalidOperationException("Invalid training.");
            Pawn m = Find(a.Mentor); int mentorLevel, apprenticeLevel;
            if (m.Dead || m.Retired || !m.Skills.TryGetValue(skillId, out mentorLevel)) throw new InvalidOperationException("Mentor cannot teach this skill.");
            if (!a.Skills.TryGetValue(skillId, out apprenticeLevel)) apprenticeLevel = 0;
            if (apprenticeLevel + levels > mentorLevel || apprenticeLevel + levels > 20) throw new InvalidOperationException("Training exceeds mentor level.");
            a.Skills[skillId] = apprenticeLevel + levels; Record("teach", apprenticeId, skillId, "", "", "", levels);
        }
        private void ClearMentorships(Pawn p)
        { p.Mentor = ""; foreach (Pawn a in pawns.Values) if (a.Mentor == p.Id) a.Mentor = ""; }
        public void Retire(string id)
        {
            Room(); Pawn p = Find(id); if (p.Dead || p.Retired || p.Age < ElderAgeDays) throw new InvalidOperationException("Cannot retire.");
            p.Retired = true; ClearMentorships(p); Record("retire", id, "", "", "", "", 0);
        }
        // Caller supplies a witnessed natural-death event and a pre-existing unique corpse identity.
        // This model neither creates a corpse nor verifies the external witness.
        public void RecordNaturalDeath(string id, string corpseId, string witnessId)
        {
            Room(); Pawn p = Find(id); CheckId(corpseId); CheckId(witnessId);
            if (p.Dead || p.Age < ElderAgeDays || pawns.ContainsKey(corpseId) || corpses.Contains(corpseId)) throw new InvalidOperationException("Invalid natural death or corpse identity.");
            p.Dead = true; p.Corpse = corpseId; corpses.Add(corpseId); ClearMentorships(p);
            Record("death", id, corpseId, witnessId, "", "", 0);
        }
        internal void Replay(Entry e)
        {
            if (e.Kind == "add") AddPawn(e.A, e.B, e.N, e.C, e.D, DecodeSkills(e.E));
            else if (e.Kind == "age") AdvanceDays(e.N);
            else if (e.Kind == "pair") PairMentor(e.A, e.B);
            else if (e.Kind == "end") EndMentorship(e.A);
            else if (e.Kind == "teach") Teach(e.A, e.B, e.N);
            else if (e.Kind == "retire") Retire(e.A);
            else if (e.Kind == "death") RecordNaturalDeath(e.A, e.B, e.C);
            else throw new FormatException("Unknown event.");
        }
    }

    public static class GenerationalSuccessionXmlCodec
    {
        public const int MaximumXmlCharacters = 4000000;
        private static string EventXml(GenerationalSuccessionModel model)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("events");
                foreach (GenerationalSuccessionModel.Entry e in model.Events)
                {
                    w.WriteStartElement("event"); w.WriteAttributeString("kind", e.Kind);
                    w.WriteAttributeString("a", e.A); w.WriteAttributeString("b", e.B); w.WriteAttributeString("c", e.C);
                    w.WriteAttributeString("d", e.D); w.WriteAttributeString("e", e.E);
                    w.WriteAttributeString("n", e.N.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string StateDigest(GenerationalSuccessionModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            byte[] bytes = Encoding.UTF8.GetBytes(EventXml(model));
            using (SHA256 sha = SHA256.Create())
            { byte[] hash = sha.ComputeHash(bytes); StringBuilder b = new StringBuilder(64); foreach (byte v in hash) b.Append(v.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public static string Serialize(GenerationalSuccessionModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            string xml = "<succession version=\"1\" digest=\"" + StateDigest(model) + "\">" + EventXml(model) + "</succession>";
            if (xml.Length > MaximumXmlCharacters) throw new InvalidOperationException("XML size limit exceeded.");
            return xml;
        }
        public static GenerationalSuccessionModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > MaximumXmlCharacters) throw new FormatException("XML size limit exceeded.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = MaximumXmlCharacters;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "succession" || root.GetAttribute("version") != "1" || root.ChildNodes.Count != 1 || root.FirstChild.Name != "events") throw new FormatException("Invalid root.");
            GenerationalSuccessionModel result = new GenerationalSuccessionModel();
            foreach (XmlNode node in root.FirstChild.ChildNodes)
            {
                XmlElement e = node as XmlElement; int n;
                if (e == null || e.Name != "event" || e.HasChildNodes || e.Attributes.Count != 7 || !Int32.TryParse(e.GetAttribute("n"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid event.");
                result.Replay(new GenerationalSuccessionModel.Entry(e.GetAttribute("kind"), e.GetAttribute("a"), e.GetAttribute("b"), e.GetAttribute("c"), e.GetAttribute("d"), e.GetAttribute("e"), n));
            }
            if (!String.Equals(Serialize(result), xml, StringComparison.Ordinal)) throw new FormatException("Digest, event fields, or canonical XML mismatch.");
            return result;
        }
    }
}
