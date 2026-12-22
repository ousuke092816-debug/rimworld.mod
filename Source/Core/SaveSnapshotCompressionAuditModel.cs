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
    // This is an offline estimate and codec, not the game's save format.
    public sealed class SaveAuditEvent
    {
        public string Id { get; private set; }
        public long Tick { get; private set; }
        public string Kind { get; private set; }
        public string Payload { get; private set; }

        public SaveAuditEvent(string id, long tick, string kind, string payload)
        {
            Id = SaveSnapshotCompressionAuditModel.Text(id, "id");
            Kind = SaveSnapshotCompressionAuditModel.Text(kind, "kind");
            Payload = SaveSnapshotCompressionAuditModel.Text(payload, "payload");
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            Tick = tick;
        }
    }

    public sealed class SaveSnapshotCompressionAuditModel
    {
        public const int MaxEvents = 10000;
        public const int MaxXmlCharacters = 4000000;
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<SaveAuditEvent> events;
        public int ObservedYears { get; private set; }
        public long BaseBytes { get; private set; }
        public long ByteLimit { get; private set; }
        public IList<string> Dlcs { get { return dlcs; } }
        public IList<SaveAuditEvent> Events { get { return events; } }

        public SaveSnapshotCompressionAuditModel(int observedYears, long baseBytes, long byteLimit,
            IEnumerable<string> enabledDlcs, IEnumerable<SaveAuditEvent> history)
        {
            if (observedYears < 1 || observedYears > 30) throw new ArgumentOutOfRangeException("observedYears");
            if (baseBytes < 0) throw new ArgumentOutOfRangeException("baseBytes");
            if (byteLimit < 1) throw new ArgumentOutOfRangeException("byteLimit");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (history == null) throw new ArgumentNullException("history");
            List<string> ds = new List<string>();
            HashSet<string> seenDlcs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string item in enabledDlcs)
            {
                string d = Text(item, "enabledDlcs");
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "enabledDlcs");
                if (!seenDlcs.Add(d)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
                ds.Add(d);
            }
            ds.Sort(StringComparer.Ordinal);
            List<SaveAuditEvent> es = new List<SaveAuditEvent>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            long lastTick = -1;
            foreach (SaveAuditEvent e in history)
            {
                if (e == null) throw new ArgumentException("Null event.", "history");
                if (es.Count == MaxEvents) throw new ArgumentException("Too many events.", "history");
                if (!ids.Add(e.Id)) throw new ArgumentException("Duplicate event ID.", "history");
                if (e.Tick < lastTick) throw new ArgumentException("Events must be in tick order.", "history");
                lastTick = e.Tick;
                es.Add(e);
            }
            ObservedYears = observedYears;
            BaseBytes = baseBytes;
            ByteLimit = byteLimit;
            dlcs = ds.AsReadOnly();
            events = es.AsReadOnly();
        }

        internal static string Text(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.Length == 0 || value.Length > 256 || value.Trim() != value)
                throw new ArgumentException("Text must be nonempty, trimmed and at most 256 characters.", parameter);
            if (value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Unsupported content.", parameter);
            try { XmlConvert.VerifyXmlChars(value); }
            catch (XmlException ex) { throw new ArgumentException("Invalid XML characters.", parameter, ex); }
            // Attribute whitespace normalization must not change the stored value.
            if (value.IndexOfAny(new char[] { '\r', '\n', '\t' }) >= 0)
                throw new ArgumentException("Attribute whitespace is not supported.", parameter);
            return value;
        }

        private sealed class Pair
        {
            public string Kind;
            public string Payload;
        }

        private string WritePayload(bool compressed)
        {
            StringBuilder result = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(result, settings))
            {
                w.WriteStartElement("snapshot");
                w.WriteAttributeString("schema", "1");
                w.WriteAttributeString("years", XmlConvert.ToString(ObservedYears));
                w.WriteAttributeString("baseBytes", XmlConvert.ToString(BaseBytes));
                w.WriteAttributeString("byteLimit", XmlConvert.ToString(ByteLimit));
                w.WriteStartElement("dlcs");
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                w.WriteEndElement();
                List<Pair> pairs = new List<Pair>();
                Dictionary<string, int> indexes = new Dictionary<string, int>(StringComparer.Ordinal);
                if (compressed)
                {
                    foreach (SaveAuditEvent e in events)
                    {
                        string key = e.Kind.Length.ToString(CultureInfo.InvariantCulture) + ":" + e.Kind + e.Payload;
                        if (!indexes.ContainsKey(key))
                        {
                            indexes.Add(key, pairs.Count);
                            pairs.Add(new Pair { Kind = e.Kind, Payload = e.Payload });
                        }
                    }
                    w.WriteStartElement("dictionary");
                    foreach (Pair p in pairs)
                    {
                        w.WriteStartElement("entry"); w.WriteAttributeString("kind", p.Kind);
                        w.WriteAttributeString("payload", p.Payload); w.WriteEndElement();
                    }
                    w.WriteEndElement();
                }
                w.WriteStartElement("history");
                foreach (SaveAuditEvent e in events)
                {
                    w.WriteStartElement("event"); w.WriteAttributeString("id", e.Id);
                    w.WriteAttributeString("tick", XmlConvert.ToString(e.Tick));
                    if (compressed)
                    {
                        string key = e.Kind.Length.ToString(CultureInfo.InvariantCulture) + ":" + e.Kind + e.Payload;
                        w.WriteAttributeString("ref", XmlConvert.ToString(indexes[key]));
                    }
                    else { w.WriteAttributeString("kind", e.Kind); w.WriteAttributeString("payload", e.Payload); }
                    w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return result.ToString();
        }

        public long UncompressedHistoryDocumentBytes { get { return Encoding.UTF8.GetByteCount(WritePayload(false)); } }
        public long CompressedHistoryDocumentBytes { get { return Encoding.UTF8.GetByteCount(WritePayload(true)); } }

        // Linear projection is an estimate based on observed document bytes, not measured Scribe output.
        public long ProjectBytes(int targetYears, bool compressed)
        {
            if (targetYears < 20 || targetYears > 30 || targetYears < ObservedYears)
                throw new ArgumentOutOfRangeException("targetYears");
            long bytes = compressed ? CompressedHistoryDocumentBytes : UncompressedHistoryDocumentBytes;
            checked { return BaseBytes + (bytes * targetYears + ObservedYears - 1) / ObservedYears; }
        }

        public bool ExceedsLimit(int targetYears, bool compressed)
        {
            return ProjectBytes(targetYears, compressed) > ByteLimit;
        }

        private static string Hash(string text)
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(text));
                StringBuilder s = new StringBuilder(64);
                foreach (byte b in bytes) s.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return s.ToString();
            }
        }

        public string Digest { get { return Hash(WritePayload(true)); } }

        public string Serialize()
        {
            string payload = WritePayload(true);
            string xml = "<audit digest=\"" + Hash(payload) + "\">" + payload + "</audit>";
            if (xml.Length > MaxXmlCharacters) throw new InvalidOperationException("XML size limit exceeded.");
            return xml;
        }

        private static void Shape(XmlElement e, string name, params string[] attrs)
        {
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attrs.Length)
                throw new FormatException("Unexpected XML element or attributes.");
            foreach (string a in attrs) if (!e.HasAttribute(a)) throw new FormatException("Missing XML attribute.");
        }

        private static List<XmlElement> Children(XmlElement e)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode n in e.ChildNodes)
            {
                XmlElement child = n as XmlElement;
                if (child == null) throw new FormatException("Unexpected XML content.");
                result.Add(child);
            }
            return result;
        }

        private static long Number(string s)
        {
            long n;
            if (!long.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n < 0 ||
                n.ToString(CultureInfo.InvariantCulture) != s) throw new FormatException("Invalid number.");
            return n;
        }

        public static SaveSnapshotCompressionAuditModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > MaxXmlCharacters) throw new ArgumentException("Invalid XML size.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = MaxXmlCharacters;
            settings.IgnoreWhitespace = true;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            if (doc.ChildNodes.Count != 1) throw new FormatException("Unexpected document content.");
            XmlElement root = doc.DocumentElement;
            Shape(root, "audit", "digest");
            string digest = root.GetAttribute("digest");
            List<XmlElement> top = Children(root);
            if (top.Count != 1) throw new FormatException("Expected one snapshot.");
            XmlElement snap = top[0];
            Shape(snap, "snapshot", "schema", "years", "baseBytes", "byteLimit");
            if (snap.GetAttribute("schema") != "1") throw new FormatException("Unsupported schema; preserve the original document.");
            long years = Number(snap.GetAttribute("years"));
            if (years > 30) throw new FormatException("Invalid years.");
            long baseBytes = Number(snap.GetAttribute("baseBytes"));
            long limit = Number(snap.GetAttribute("byteLimit"));
            List<XmlElement> sections = Children(snap);
            if (sections.Count != 3) throw new FormatException("Unexpected snapshot sections.");
            Shape(sections[0], "dlcs"); Shape(sections[1], "dictionary"); Shape(sections[2], "history");
            List<string> ds = new List<string>();
            foreach (XmlElement d in Children(sections[0]))
            {
                Shape(d, "dlc", "name"); if (Children(d).Count != 0) throw new FormatException("Invalid DLC.");
                ds.Add(d.GetAttribute("name"));
                if (ds.Count > 4) throw new FormatException("Too many DLCs.");
            }
            List<Pair> pairs = new List<Pair>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlElement p in Children(sections[1]))
            {
                Shape(p, "entry", "kind", "payload"); if (Children(p).Count != 0) throw new FormatException("Invalid entry.");
                string kind = Text(p.GetAttribute("kind"), "kind");
                string payload = Text(p.GetAttribute("payload"), "payload");
                string key = kind.Length.ToString(CultureInfo.InvariantCulture) + ":" + kind + payload;
                if (!keys.Add(key) || pairs.Count == MaxEvents) throw new FormatException("Invalid dictionary.");
                pairs.Add(new Pair { Kind = kind, Payload = payload });
            }
            List<SaveAuditEvent> es = new List<SaveAuditEvent>();
            bool[] used = new bool[pairs.Count];
            int next = 0;
            foreach (XmlElement e in Children(sections[2]))
            {
                Shape(e, "event", "id", "tick", "ref"); if (Children(e).Count != 0) throw new FormatException("Invalid event.");
                if (es.Count == MaxEvents) throw new FormatException("Too many events.");
                long index = Number(e.GetAttribute("ref"));
                if (index >= pairs.Count) throw new FormatException("Invalid dictionary reference.");
                int i = (int)index;
                if (!used[i]) { if (i != next) throw new FormatException("Dictionary order is not canonical."); used[i] = true; next++; }
                es.Add(new SaveAuditEvent(e.GetAttribute("id"), Number(e.GetAttribute("tick")), pairs[i].Kind, pairs[i].Payload));
            }
            if (next != pairs.Count) throw new FormatException("Unused dictionary entry.");
            SaveSnapshotCompressionAuditModel model = new SaveSnapshotCompressionAuditModel((int)years, baseBytes, limit, ds, es);
            if (!String.Equals(digest, model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
