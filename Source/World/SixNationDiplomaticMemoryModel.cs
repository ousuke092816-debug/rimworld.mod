using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum DiplomaticMemoryKind { Aid, TreatyHonored, TreatyBroken, SiegeRelief, Trade }

    // A memory is directional: Observer evaluates Actor. Magnitude is 1 through 100.
    public sealed class DiplomaticMemory
    {
        public string Id { get; private set; }
        public string Observer { get; private set; }
        public string Actor { get; private set; }
        public DiplomaticMemoryKind Kind { get; private set; }
        public int Day { get; private set; }
        public int Magnitude { get; private set; }

        public DiplomaticMemory(string id, string observer, string actor, DiplomaticMemoryKind kind, int day, int magnitude)
        {
            SixNationDiplomaticMemoryModel.ValidateId(id);
            SixNationDiplomaticMemoryModel.ValidateNation(observer);
            SixNationDiplomaticMemoryModel.ValidateNation(actor);
            if (observer == actor) throw new ArgumentException("A nation cannot evaluate itself.");
            if (!Enum.IsDefined(typeof(DiplomaticMemoryKind), kind)) throw new ArgumentOutOfRangeException("kind");
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (magnitude < 1 || magnitude > 100) throw new ArgumentOutOfRangeException("magnitude");
            Id = id; Observer = observer; Actor = actor; Kind = kind; Day = day; Magnitude = magnitude;
        }
    }

    // Independent policy assumptions: neutral baseline 0, 60-day half-life,
    // 25% permanent component, weighted sum clamped to [-100, 100].
    public sealed class SixNationDiplomaticMemoryModel
    {
        private const int MaxMemories = 10000;
        private readonly List<DiplomaticMemory> memories;
        public int CurrentDay { get; private set; }
        public IList<DiplomaticMemory> Memories { get { return memories.AsReadOnly(); } }

        public SixNationDiplomaticMemoryModel(int currentDay, IEnumerable<DiplomaticMemory> entries)
        {
            if (currentDay < 0) throw new ArgumentOutOfRangeException("currentDay");
            if (entries == null) throw new ArgumentNullException("entries");
            List<DiplomaticMemory> copy = new List<DiplomaticMemory>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (DiplomaticMemory entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null memory.", "entries");
                if (entry.Day > currentDay) throw new ArgumentException("Future memory.", "entries");
                if (!ids.Add(entry.Id)) throw new ArgumentException("Duplicate memory ID.", "entries");
                copy.Add(entry);
                if (copy.Count > MaxMemories) throw new ArgumentException("Too many memories.", "entries");
            }
            copy.Sort(delegate(DiplomaticMemory a, DiplomaticMemory b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            memories = copy; CurrentDay = currentDay;
        }

        public double Trust(string observer, string actor, int day)
        {
            ValidateNation(observer); ValidateNation(actor);
            if (observer == actor) throw new ArgumentException("A nation cannot evaluate itself.");
            if (day < CurrentDay) throw new ArgumentOutOfRangeException("day");
            double total = 0;
            foreach (DiplomaticMemory memory in memories)
            {
                if (memory.Observer != observer || memory.Actor != actor) continue;
                double weight;
                switch (memory.Kind)
                {
                    case DiplomaticMemoryKind.Aid: weight = 0.20; break;
                    case DiplomaticMemoryKind.TreatyHonored: weight = 0.25; break;
                    case DiplomaticMemoryKind.TreatyBroken: weight = -0.50; break;
                    case DiplomaticMemoryKind.SiegeRelief: weight = 0.40; break;
                    case DiplomaticMemoryKind.Trade: weight = 0.10; break;
                    default: throw new InvalidOperationException("Invalid memory kind.");
                }
                double decay = 0.25 + 0.75 * Math.Pow(0.5, (day - memory.Day) / 60.0);
                total += memory.Magnitude * weight * decay;
            }
            return Math.Max(-100.0, Math.Min(100.0, total));
        }

        internal static void ValidateNation(string nation)
        {
            if (nation == null) throw new ArgumentNullException("nation");
            if (nation != "Starmound" && nation != "Irontree" && nation != "Forge" && nation != "Whitecrown" && nation != "Tidering" && nation != "Skymark")
                throw new ArgumentException("Unknown nation.", "nation");
        }

        internal static void ValidateId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length < 1 || id.Length > 80 || ContainsExcluded(id)) throw new ArgumentException("Invalid memory ID.", "id");
            foreach (char c in id)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_' || c == '.'))
                    throw new ArgumentException("Invalid memory ID.", "id");
        }

        internal static bool ContainsExcluded(string value)
        {
            string excluded = new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' });
            return value.IndexOf(excluded, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private string Payload()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("diplomaticMemories");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("day", CurrentDay.ToString(CultureInfo.InvariantCulture));
                foreach (DiplomaticMemory memory in memories)
                {
                    writer.WriteStartElement("memory");
                    writer.WriteAttributeString("id", memory.Id);
                    writer.WriteAttributeString("observer", memory.Observer);
                    writer.WriteAttributeString("actor", memory.Actor);
                    writer.WriteAttributeString("kind", memory.Kind.ToString());
                    writer.WriteAttributeString("day", memory.Day.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("magnitude", memory.Magnitude.ToString(CultureInfo.InvariantCulture));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        // Digest covers the UTF-8 bytes of the canonical payload, without the envelope.
        public string Digest()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Payload());
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string ToXml()
        {
            return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }

        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            foreach (XmlAttribute attribute in element.Attributes) if (attribute.NamespaceURI.Length != 0) throw new FormatException("Namespaces are not supported.");
        }

        private static int Number(string value)
        {
            int result;
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result) || result.ToString(CultureInfo.InvariantCulture) != value)
                throw new FormatException("Invalid integer.");
            return result;
        }

        private static List<XmlElement> Children(XmlElement parent)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element != null) result.Add(element);
                else if (node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Unexpected XML content.");
            }
            return result;
        }

        public static SixNationDiplomaticMemoryModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 2000000 || ContainsExcluded(xml)) throw new FormatException("Invalid XML input.");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 2000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            foreach (XmlNode node in document.ChildNodes)
                if (node.NodeType != XmlNodeType.Element && node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.XmlDeclaration) throw new FormatException("Unexpected document content.");
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            string digest = root.GetAttribute("digest");
            if (digest.Length != 64) throw new FormatException("Invalid digest.");
            List<XmlElement> outer = Children(root);
            if (outer.Count != 1 || outer[0].Name != "diplomaticMemories" || outer[0].NamespaceURI.Length != 0) throw new FormatException("Invalid payload.");
            XmlElement payload = outer[0]; Attributes(payload, "version", "day");
            if (payload.GetAttribute("version") != "1") throw new FormatException("Unknown version.");
            int day = Number(payload.GetAttribute("day"));
            List<DiplomaticMemory> entries = new List<DiplomaticMemory>();
            foreach (XmlElement item in Children(payload))
            {
                if (item.Name != "memory" || item.NamespaceURI.Length != 0 || Children(item).Count != 0) throw new FormatException("Invalid memory element.");
                Attributes(item, "id", "observer", "actor", "kind", "day", "magnitude");
                DiplomaticMemoryKind kind;
                string kindText = item.GetAttribute("kind");
                if (!Enum.TryParse<DiplomaticMemoryKind>(kindText, false, out kind) || !Enum.IsDefined(typeof(DiplomaticMemoryKind), kind) || kind.ToString() != kindText) throw new FormatException("Invalid memory kind.");
                entries.Add(new DiplomaticMemory(item.GetAttribute("id"), item.GetAttribute("observer"), item.GetAttribute("actor"), kind, Number(item.GetAttribute("day")), Number(item.GetAttribute("magnitude"))));
                if (entries.Count > MaxMemories) throw new FormatException("Too many memories.");
            }
            SixNationDiplomaticMemoryModel model = new SixNationDiplomaticMemoryModel(day, entries);
            if (!String.Equals(digest, model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
