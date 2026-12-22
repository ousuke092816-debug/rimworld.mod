using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum LineageRole { Founder, Joiner, StarChild }

    // All records and collections exposed by a snapshot are immutable to callers.
    public sealed class LineagePerson
    {
        public string Id { get; private set; }
        public string Name { get; private set; }
        public string Culture { get; private set; }
        public LineageRole Role { get; private set; }
        public int Generation { get; private set; }
        public string ParentId { get; private set; }
        public long RegisteredTick { get; private set; }
        public bool IsAlive { get; private set; }
        public long? DeathTick { get; private set; }
        internal LineagePerson(string id, string name, string culture, LineageRole role, int generation, string parent, long tick, long? death)
        { Id = id; Name = name; Culture = culture; Role = role; Generation = generation; ParentId = parent; RegisteredTick = tick; DeathTick = death; IsAlive = !death.HasValue; }
        internal LineagePerson Die(long tick)
        { return new LineagePerson(Id, Name, Culture, Role, Generation, ParentId, RegisteredTick, tick); }
    }

    public sealed class LineageHistoryEntry
    {
        public int Sequence { get; private set; }
        public long Tick { get; private set; }
        public string Kind { get; private set; }
        public string Id { get; private set; }
        public string SubjectId { get; private set; }
        public string Value1 { get; private set; }
        public string Value2 { get; private set; }
        public string Value3 { get; private set; }
        internal LineageHistoryEntry(int sequence, long tick, string kind, string id, string subject, string value1, string value2, string value3)
        { Sequence = sequence; Tick = tick; Kind = kind; Id = id; SubjectId = subject; Value1 = value1; Value2 = value2; Value3 = value3; }
    }

    // Changes produce a new snapshot. Time is a nonnegative caller-supplied tick;
    // same-tick events are ordered by sequence, and succession advances exactly one generation.
    public sealed class GenerationalLineageContinuityModel
    {
        private readonly List<string> dlcs;
        private readonly List<LineageHistoryEntry> history;
        private readonly List<LineagePerson> people;
        private readonly HashSet<string> eventIds;
        private readonly HashSet<string> memorialized;
        public int CurrentGeneration { get; private set; }
        public IList<string> Dlcs { get { return dlcs.AsReadOnly(); } }
        public IList<LineageHistoryEntry> History { get { return history.AsReadOnly(); } }
        public IList<LineagePerson> People { get { return people.AsReadOnly(); } }
        public string Digest { get { return LineageXml.Digest(this); } }

        public GenerationalLineageContinuityModel(IEnumerable<string> enabledDlcs)
        {
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            dlcs = new List<string>();
            foreach (string dlc in enabledDlcs)
            {
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "enabledDlcs");
                if (dlcs.Contains(dlc)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
                dlcs.Add(dlc);
            }
            dlcs.Sort(StringComparer.Ordinal);
            history = new List<LineageHistoryEntry>(); people = new List<LineagePerson>();
            eventIds = new HashSet<string>(StringComparer.Ordinal); memorialized = new HashSet<string>(StringComparer.Ordinal);
            CurrentGeneration = 1;
        }
        private GenerationalLineageContinuityModel(GenerationalLineageContinuityModel source)
        {
            dlcs = new List<string>(source.dlcs); history = new List<LineageHistoryEntry>(source.history);
            people = new List<LineagePerson>(source.people); eventIds = new HashSet<string>(source.eventIds, StringComparer.Ordinal);
            memorialized = new HashSet<string>(source.memorialized, StringComparer.Ordinal); CurrentGeneration = source.CurrentGeneration;
        }
        private static void Text(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value.Length > 4096) throw new ArgumentException("Invalid text.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        private static void Culture(string culture)
        {
            Text(culture, "culture");
            if (culture != "starmound" && culture != "irontree" && culture != "forge" && culture != "whitecrown" && culture != "tidering" && culture != "skymark")
                throw new ArgumentException("Unknown culture.", "culture");
        }
        private LineagePerson Find(string id)
        {
            foreach (LineagePerson person in people) if (person.Id == id) return person;
            throw new ArgumentException("Unknown person.", "id");
        }
        private GenerationalLineageContinuityModel Add(long tick, string kind, string id, string subject, string v1, string v2, string v3)
        {
            Text(id, "eventId");
            if (tick < 0 || (history.Count > 0 && tick < history[history.Count - 1].Tick)) throw new ArgumentOutOfRangeException("tick");
            if (eventIds.Contains(id)) throw new ArgumentException("Duplicate event ID.", "eventId");
            if (history.Count == Int32.MaxValue) throw new InvalidOperationException("History is full.");
            GenerationalLineageContinuityModel next = new GenerationalLineageContinuityModel(this);
            next.eventIds.Add(id);
            next.history.Add(new LineageHistoryEntry(history.Count + 1, tick, kind, id, subject, v1, v2, v3));
            return next;
        }
        public GenerationalLineageContinuityModel Register(long tick, string eventId, string personId, string name, string culture, LineageRole role, string parentId)
        {
            Text(personId, "personId"); Text(name, "name"); Culture(culture);
            if (!Enum.IsDefined(typeof(LineageRole), role)) throw new ArgumentOutOfRangeException("role");
            foreach (LineagePerson existing in people) if (existing.Id == personId) throw new ArgumentException("Duplicate person ID.", "personId");
            if (role == LineageRole.Founder && (CurrentGeneration != 1 || HasNonFounder())) throw new InvalidOperationException("Founders must precede later arrivals.");
            if (role != LineageRole.StarChild && parentId != null) throw new ArgumentException("Only a star child can specify a parent.", "parentId");
            if (parentId != null)
            {
                Text(parentId, "parentId"); LineagePerson parent = Find(parentId);
                if (!parent.IsAlive || parent.Generation > CurrentGeneration) throw new InvalidOperationException("Invalid parent at registration.");
            }
            if (role == LineageRole.StarChild && CurrentGeneration == Int32.MaxValue) throw new InvalidOperationException("Generation limit reached.");
            int generation = role == LineageRole.StarChild ? CurrentGeneration + 1 : CurrentGeneration;
            string parentValue = parentId == null ? "" : parentId;
            GenerationalLineageContinuityModel next = Add(tick, "Register" + role.ToString(), eventId, personId, name, culture, parentValue);
            next.people.Add(new LineagePerson(personId, name, culture, role, generation, parentId, tick, null));
            return next;
        }
        private bool HasNonFounder()
        { foreach (LineagePerson person in people) if (person.Role != LineageRole.Founder) return true; return false; }
        public GenerationalLineageContinuityModel RecordDeath(long tick, string eventId, string personId)
        {
            Text(personId, "personId"); LineagePerson person = Find(personId);
            if (!person.IsAlive) throw new InvalidOperationException("Person is already dead.");
            GenerationalLineageContinuityModel next = Add(tick, "Death", eventId, personId, "", "", "");
            int index = next.people.IndexOf(person); next.people[index] = person.Die(tick); return next;
        }
        public GenerationalLineageContinuityModel DedicateMemorial(long tick, string eventId, string personId, string dedication)
        {
            Text(personId, "personId"); Text(dedication, "dedication"); LineagePerson person = Find(personId);
            if (person.IsAlive) throw new InvalidOperationException("Memorial requires a recorded death.");
            if (memorialized.Contains(personId)) throw new InvalidOperationException("Memorial already dedicated.");
            GenerationalLineageContinuityModel next = Add(tick, "Memorial", eventId, personId, dedication, "", "");
            next.memorialized.Add(personId); return next;
        }
        public GenerationalLineageContinuityModel AddTimeline(long tick, string eventId, string category, string title, string detail)
        {
            Text(category, "category"); Text(title, "title"); Text(detail, "detail");
            return Add(tick, "Timeline", eventId, "", category, title, detail);
        }
        public GenerationalLineageContinuityModel Succeed(long tick, string eventId, string successorId)
        {
            Text(successorId, "successorId"); LineagePerson successor = Find(successorId);
            if (CurrentGeneration == Int32.MaxValue || !successor.IsAlive || successor.Generation != CurrentGeneration + 1)
                throw new InvalidOperationException("Successor must be living and in the next generation.");
            GenerationalLineageContinuityModel next = Add(tick, "Succession", eventId, successorId, "", "", "");
            next.CurrentGeneration++; return next;
        }
        public string ToXml() { return LineageXml.Write(this); }
        public static GenerationalLineageContinuityModel FromXml(string xml) { return LineageXml.Read(xml); }
    }

    internal static class LineageXml
    {
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(GenerationalLineageContinuityModel model, string digest)
        {
            StringBuilder output = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("lineage"); writer.WriteAttributeString("version", "1");
                if (digest != null) writer.WriteAttributeString("digest", digest);
                writer.WriteStartElement("dlcs");
                foreach (string dlc in model.Dlcs) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                writer.WriteEndElement(); writer.WriteStartElement("history");
                foreach (LineageHistoryEntry entry in model.History)
                {
                    writer.WriteStartElement("event"); writer.WriteAttributeString("sequence", Number(entry.Sequence));
                    writer.WriteAttributeString("tick", Number(entry.Tick)); writer.WriteAttributeString("kind", entry.Kind);
                    writer.WriteAttributeString("id", entry.Id); writer.WriteAttributeString("subject", entry.SubjectId);
                    writer.WriteAttributeString("v1", entry.Value1); writer.WriteAttributeString("v2", entry.Value2); writer.WriteAttributeString("v3", entry.Value3);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return output.ToString();
        }
        internal static string Digest(GenerationalLineageContinuityModel model)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(new UTF8Encoding(false, true).GetBytes(Payload(model, null)));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        internal static string Write(GenerationalLineageContinuityModel model) { return Payload(model, Digest(model)); }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new FormatException("Unexpected XML attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing XML attribute.");
        }
        private static List<XmlElement> Children(XmlElement parent, string name)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement child = node as XmlElement;
                if (child == null || child.Name != name || child.NamespaceURI.Length != 0) throw new FormatException("Unexpected XML content.");
                result.Add(child);
            }
            return result;
        }
        private static long ParseNumber(string value)
        {
            long number;
            if (!Int64.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number) || Number(number) != value)
                throw new FormatException("Invalid number.");
            return number;
        }
        internal static GenerationalLineageContinuityModel Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null; settings.MaxCharactersInDocument = 16777216;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "lineage") throw new FormatException("Invalid root.");
            Attributes(root, "version", "digest"); if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<XmlElement> sections = new List<XmlElement>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement section = node as XmlElement;
                if (section == null || section.NamespaceURI.Length != 0) throw new FormatException("Unexpected section.");
                sections.Add(section);
            }
            if (sections.Count != 2 || sections[0].Name != "dlcs" || sections[1].Name != "history") throw new FormatException("Invalid sections.");
            Attributes(sections[0]); Attributes(sections[1]); List<string> dlcs = new List<string>();
            foreach (XmlElement element in Children(sections[0], "dlc"))
            { Attributes(element, "name"); if (element.HasChildNodes) throw new FormatException("Invalid DLC content."); dlcs.Add(element.GetAttribute("name")); }
            GenerationalLineageContinuityModel model = new GenerationalLineageContinuityModel(dlcs);
            foreach (XmlElement element in Children(sections[1], "event"))
            {
                Attributes(element, "sequence", "tick", "kind", "id", "subject", "v1", "v2", "v3");
                if (element.HasChildNodes || ParseNumber(element.GetAttribute("sequence")) != (long)model.History.Count + 1) throw new FormatException("Invalid event sequence.");
                long tick = ParseNumber(element.GetAttribute("tick")); string kind = element.GetAttribute("kind");
                string id = element.GetAttribute("id"), subject = element.GetAttribute("subject");
                string v1 = element.GetAttribute("v1"), v2 = element.GetAttribute("v2"), v3 = element.GetAttribute("v3");
                if (kind == "RegisterFounder" || kind == "RegisterJoiner" || kind == "RegisterStarChild")
                {
                    LineageRole role = kind == "RegisterFounder" ? LineageRole.Founder : (kind == "RegisterJoiner" ? LineageRole.Joiner : LineageRole.StarChild);
                    model = model.Register(tick, id, subject, v1, v2, role, v3.Length == 0 ? null : v3);
                }
                else if (kind == "Death") model = model.RecordDeath(tick, id, subject);
                else if (kind == "Memorial") model = model.DedicateMemorial(tick, id, subject, v1);
                else if (kind == "Timeline") model = model.AddTimeline(tick, id, v1, v2, v3);
                else if (kind == "Succession") model = model.Succeed(tick, id, subject);
                else throw new FormatException("Unknown event kind.");
                LineageHistoryEntry actual = model.History[model.History.Count - 1];
                if (actual.SubjectId != subject || actual.Value1 != v1 || actual.Value2 != v2 || actual.Value3 != v3) throw new FormatException("Unexpected event fields.");
            }
            if (!String.Equals(root.GetAttribute("digest"), Digest(model), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
