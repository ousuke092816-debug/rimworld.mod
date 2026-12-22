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
    public sealed class HistoricalChronicleEvent
    {
        public string Id { get; private set; }
        public long Tick { get; private set; }
        public int Generation { get; private set; }
        public string Category { get; private set; }
        public string Title { get; private set; }
        public string Dlc { get; private set; }

        public HistoricalChronicleEvent(string id, long tick, int generation, string category, string title, string dlc)
        {
            Id = HistoricalChronicleTimelineIndexModel.Required(id, "id");
            Category = HistoricalChronicleTimelineIndexModel.Required(category, "category");
            Title = HistoricalChronicleTimelineIndexModel.Required(title, "title");
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            if (generation < 0) throw new ArgumentOutOfRangeException("generation");
            HistoricalChronicleTimelineIndexModel.ValidateDlc(dlc);
            Tick = tick; Generation = generation; Dlc = dlc;
        }
    }

    public sealed class HistoricalChronicleFilter
    {
        public long? MinTick { get; private set; }
        public long? MaxTick { get; private set; }
        public int? Generation { get; private set; }
        public string Category { get; private set; }
        public string Dlc { get; private set; }
        public string Text { get; private set; }
        public HistoricalChronicleFilter(long? minTick, long? maxTick, int? generation, string category, string dlc, string text)
        {
            if (minTick.HasValue && minTick.Value < 0) throw new ArgumentOutOfRangeException("minTick");
            if (maxTick.HasValue && maxTick.Value < 0) throw new ArgumentOutOfRangeException("maxTick");
            if (minTick.HasValue && maxTick.HasValue && minTick.Value > maxTick.Value) throw new ArgumentException("Invalid tick range.");
            if (generation.HasValue && generation.Value < 0) throw new ArgumentOutOfRangeException("generation");
            if (category != null) HistoricalChronicleTimelineIndexModel.Required(category, "category");
            if (text != null) HistoricalChronicleTimelineIndexModel.Required(text, "text");
            if (dlc != null) HistoricalChronicleTimelineIndexModel.ValidateDlc(dlc);
            MinTick = minTick; MaxTick = maxTick; Generation = generation; Category = category; Dlc = dlc; Text = text;
        }
    }

    public sealed class HistoricalChronicleGenerationSummary
    {
        public int Generation { get; private set; }
        public int Count { get; private set; }
        public long FirstTick { get; private set; }
        public long LastTick { get; private set; }
        internal HistoricalChronicleGenerationSummary(int generation, int count, long first, long last)
        { Generation = generation; Count = count; FirstTick = first; LastTick = last; }
    }

    public sealed class HistoricalChronicleTimelineIndexModel
    {
        private readonly ReadOnlyCollection<HistoricalChronicleEvent> events;
        public ReadOnlyCollection<HistoricalChronicleEvent> Events { get { return events; } }
        internal static string Required(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Value must be nonempty and trimmed.", name);
            XmlConvert.VerifyXmlChars(value);
            return value;
        }
        internal static void ValidateDlc(string dlc)
        {
            Required(dlc, "dlc");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
        }
        public HistoricalChronicleTimelineIndexModel(IEnumerable<HistoricalChronicleEvent> source)
        {
            if (source == null) throw new ArgumentNullException("source");
            List<HistoricalChronicleEvent> copy = new List<HistoricalChronicleEvent>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (HistoricalChronicleEvent item in source)
            {
                if (item == null) throw new ArgumentException("Null event.", "source");
                if (!ids.Add(item.Id)) throw new ArgumentException("Duplicate event ID.", "source");
                copy.Add(item);
            }
            copy.Sort(delegate(HistoricalChronicleEvent a, HistoricalChronicleEvent b) {
                int comparison = a.Tick.CompareTo(b.Tick);
                return comparison != 0 ? comparison : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });
            events = copy.AsReadOnly();
        }
        public ReadOnlyCollection<HistoricalChronicleEvent> Search(HistoricalChronicleFilter filter)
        {
            if (filter == null) throw new ArgumentNullException("filter");
            List<HistoricalChronicleEvent> result = new List<HistoricalChronicleEvent>();
            foreach (HistoricalChronicleEvent e in events)
            {
                if (filter.MinTick.HasValue && e.Tick < filter.MinTick.Value) continue;
                if (filter.MaxTick.HasValue && e.Tick > filter.MaxTick.Value) continue;
                if (filter.Generation.HasValue && e.Generation != filter.Generation.Value) continue;
                if (filter.Category != null && e.Category != filter.Category) continue;
                if (filter.Dlc != null && e.Dlc != filter.Dlc) continue;
                if (filter.Text != null && e.Title.IndexOf(filter.Text, StringComparison.OrdinalIgnoreCase) < 0) continue;
                result.Add(e);
            }
            return result.AsReadOnly();
        }
        public ReadOnlyCollection<HistoricalChronicleGenerationSummary> Summarize()
        {
            SortedDictionary<int, List<HistoricalChronicleEvent>> groups = new SortedDictionary<int, List<HistoricalChronicleEvent>>();
            foreach (HistoricalChronicleEvent e in events)
            {
                List<HistoricalChronicleEvent> group;
                if (!groups.TryGetValue(e.Generation, out group)) { group = new List<HistoricalChronicleEvent>(); groups.Add(e.Generation, group); }
                group.Add(e);
            }
            List<HistoricalChronicleGenerationSummary> result = new List<HistoricalChronicleGenerationSummary>();
            foreach (KeyValuePair<int, List<HistoricalChronicleEvent>> pair in groups)
                result.Add(new HistoricalChronicleGenerationSummary(pair.Key, pair.Value.Count, pair.Value[0].Tick, pair.Value[pair.Value.Count - 1].Tick));
            return result.AsReadOnly();
        }
        private string WriteXml(string digest)
        {
            StringBuilder builder = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(builder, settings))
            {
                writer.WriteStartElement("chronicle"); writer.WriteAttributeString("version", "1");
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                foreach (HistoricalChronicleEvent e in events)
                {
                    writer.WriteStartElement("event");
                    writer.WriteAttributeString("id", e.Id);
                    writer.WriteAttributeString("tick", XmlConvert.ToString(e.Tick));
                    writer.WriteAttributeString("generation", XmlConvert.ToString(e.Generation));
                    writer.WriteAttributeString("category", e.Category);
                    writer.WriteAttributeString("title", e.Title);
                    writer.WriteAttributeString("dlc", e.Dlc);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return builder.ToString();
        }
        public string ComputeDigest()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(WriteXml(null));
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes); StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string Serialize() { return WriteXml(ComputeDigest()); }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }
        public static HistoricalChronicleTimelineIndexModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "chronicle" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, "version", "sha256");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<HistoricalChronicleEvent> items = new List<HistoricalChronicleEvent>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "event" || e.NamespaceURI.Length != 0 || e.HasChildNodes) throw new FormatException("Invalid event element.");
                Attributes(e, "id", "tick", "generation", "category", "title", "dlc");
                items.Add(new HistoricalChronicleEvent(e.GetAttribute("id"), XmlConvert.ToInt64(e.GetAttribute("tick")), XmlConvert.ToInt32(e.GetAttribute("generation")), e.GetAttribute("category"), e.GetAttribute("title"), e.GetAttribute("dlc")));
            }
            HistoricalChronicleTimelineIndexModel model = new HistoricalChronicleTimelineIndexModel(items);
            if (!String.Equals(root.GetAttribute("sha256"), model.ComputeDigest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
