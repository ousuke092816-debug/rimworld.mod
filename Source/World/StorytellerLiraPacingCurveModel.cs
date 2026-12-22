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
    // All rates are policy inputs, not assertions about the native storyteller.
    public sealed class LiraPacingPolicy
    {
        public int InitialIntervalDays { get; private set; }
        public int IntervalIncreaseDays { get; private set; }
        public int CurvePeriodDays { get; private set; }
        public int MaximumIntervalDays { get; private set; }
        public int OpportunityPercent { get; private set; }
        public int MaximumConsecutiveTrials { get; private set; }
        public int CooldownEvents { get; private set; }

        public LiraPacingPolicy(int initialIntervalDays, int intervalIncreaseDays, int curvePeriodDays,
            int maximumIntervalDays, int opportunityPercent, int maximumConsecutiveTrials, int cooldownEvents)
        {
            Check(initialIntervalDays, 1, 365, "initialIntervalDays");
            Check(intervalIncreaseDays, 0, 365, "intervalIncreaseDays");
            Check(curvePeriodDays, 1, 1000000, "curvePeriodDays");
            Check(maximumIntervalDays, initialIntervalDays, 3650, "maximumIntervalDays");
            Check(opportunityPercent, 0, 100, "opportunityPercent");
            Check(maximumConsecutiveTrials, 1, 100, "maximumConsecutiveTrials");
            Check(cooldownEvents, 1, 100, "cooldownEvents");
            InitialIntervalDays = initialIntervalDays;
            IntervalIncreaseDays = intervalIncreaseDays;
            CurvePeriodDays = curvePeriodDays;
            MaximumIntervalDays = maximumIntervalDays;
            OpportunityPercent = opportunityPercent;
            MaximumConsecutiveTrials = maximumConsecutiveTrials;
            CooldownEvents = cooldownEvents;
        }

        internal static void Check(int value, int min, int max, string name)
        {
            if (value < min || value > max) throw new ArgumentOutOfRangeException(name);
        }

        public int IntervalAtDay(int day)
        {
            Check(day, 0, Int32.MaxValue, "day");
            long value = (long)InitialIntervalDays + (long)(day / CurvePeriodDays) * IntervalIncreaseDays;
            return (int)Math.Min(value, MaximumIntervalDays);
        }
    }

    public sealed class LiraPacingEvent
    {
        public int Index { get; private set; }
        public int Day { get; private set; }
        public int IntervalDays { get; private set; }
        public bool IsOpportunity { get; private set; }
        public bool CooldownSuppressedTrial { get; private set; }
        internal LiraPacingEvent(int index, int day, int interval, bool opportunity, bool suppressed)
        {
            Index = index; Day = day; IntervalDays = interval;
            IsOpportunity = opportunity; CooldownSuppressedTrial = suppressed;
        }
    }

    public sealed class LiraPacingSnapshot
    {
        private readonly ReadOnlyCollection<string> expansions;
        private readonly ReadOnlyCollection<LiraPacingEvent> events;
        public int Seed { get; private set; }
        public LiraPacingPolicy Policy { get; private set; }
        public ReadOnlyCollection<string> Expansions { get { return expansions; } }
        public ReadOnlyCollection<LiraPacingEvent> Events { get { return events; } }

        public LiraPacingSnapshot(int seed, LiraPacingPolicy policy, IEnumerable<string> expansions, int eventCount)
        {
            if (policy == null) throw new ArgumentNullException("policy");
            if (expansions == null) throw new ArgumentNullException("expansions");
            LiraPacingPolicy.Check(eventCount, 0, 10000, "eventCount");
            List<string> packs = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string pack in expansions)
            {
                if (String.IsNullOrWhiteSpace(pack)) throw new ArgumentException("Expansion name is empty.", "expansions");
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey")
                    throw new ArgumentException("Unsupported expansion.", "expansions");
                if (!seen.Add(pack)) throw new ArgumentException("Duplicate expansion.", "expansions");
                packs.Add(pack);
            }
            packs.Sort(StringComparer.Ordinal);
            Seed = seed; Policy = policy; this.expansions = packs.AsReadOnly();
            List<LiraPacingEvent> result = new List<LiraPacingEvent>(eventCount);
            int day = 0, trials = 0, cooldown = 0;
            for (int i = 0; i < eventCount; i++)
            {
                int interval = policy.IntervalAtDay(day);
                day = checked(day + interval);
                bool candidateOpportunity = Roll(seed, i) < policy.OpportunityPercent;
                bool suppressed = cooldown > 0 && !candidateOpportunity;
                bool opportunity = candidateOpportunity || cooldown > 0;
                if (cooldown > 0) cooldown--;
                if (opportunity) trials = 0;
                else
                {
                    trials++;
                    if (trials == policy.MaximumConsecutiveTrials) cooldown = policy.CooldownEvents;
                }
                result.Add(new LiraPacingEvent(i, day, interval, opportunity, suppressed));
            }
            events = result.AsReadOnly();
        }

        // SHA-256 avoids runtime-dependent Random implementations; 32-bit rejection sampling avoids modulo bias.
        private static int Roll(int seed, int index)
        {
            using (SHA256 hash = SHA256.Create())
            {
                for (int counter = 0; ; counter++)
                {
                    string input = "LiraPacing-v1|" + Number(seed) + "|" + Number(index) + "|" + Number(counter);
                    byte[] b = hash.ComputeHash(Encoding.UTF8.GetBytes(input));
                    uint value = ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
                    if (value < 4294967200U) return (int)(value % 100U);
                }
            }
        }

        internal static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
    }

    public static class LiraPacingXml
    {
        private static void Attribute(XmlWriter writer, string name, int value)
        {
            writer.WriteAttributeString(name, LiraPacingSnapshot.Number(value));
        }

        private static string Payload(LiraPacingSnapshot snapshot)
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("LiraPacing");
                Attribute(writer, "version", 1); Attribute(writer, "seed", snapshot.Seed);
                LiraPacingPolicy p = snapshot.Policy;
                writer.WriteStartElement("Policy");
                Attribute(writer, "initialIntervalDays", p.InitialIntervalDays);
                Attribute(writer, "intervalIncreaseDays", p.IntervalIncreaseDays);
                Attribute(writer, "curvePeriodDays", p.CurvePeriodDays);
                Attribute(writer, "maximumIntervalDays", p.MaximumIntervalDays);
                Attribute(writer, "opportunityPercent", p.OpportunityPercent);
                Attribute(writer, "maximumConsecutiveTrials", p.MaximumConsecutiveTrials);
                Attribute(writer, "cooldownEvents", p.CooldownEvents);
                writer.WriteEndElement();
                writer.WriteStartElement("Expansions");
                foreach (string pack in snapshot.Expansions) { writer.WriteStartElement("Expansion"); writer.WriteAttributeString("name", pack); writer.WriteEndElement(); }
                writer.WriteEndElement();
                writer.WriteStartElement("Events");
                foreach (LiraPacingEvent e in snapshot.Events)
                {
                    writer.WriteStartElement("Event"); Attribute(writer, "index", e.Index); Attribute(writer, "day", e.Day);
                    Attribute(writer, "intervalDays", e.IntervalDays);
                    writer.WriteAttributeString("kind", e.IsOpportunity ? "Opportunity" : "Trial");
                    writer.WriteAttributeString("suppressed", e.CooldownSuppressedTrial ? "true" : "false");
                    writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return text.ToString();
        }

        public static string Digest(LiraPacingSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(snapshot)));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public static string Serialize(LiraPacingSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return "<LiraPacingEnvelope sha256=\"" + Digest(snapshot) + "\">" + Payload(snapshot) + "</LiraPacingEnvelope>";
        }

        private static XmlDocument Parse(string xml)
        {
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.IgnoreWhitespace = true; settings.MaxCharactersInDocument = 8000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }

        private static int Integer(XmlElement element, string name)
        {
            int value;
            if (!element.HasAttribute(name) || !Int32.TryParse(element.GetAttribute(name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
                throw new FormatException("Invalid integer: " + name);
            return value;
        }

        private static XmlElement Element(XmlNode parent, int index, string name)
        {
            if (parent.ChildNodes.Count <= index) throw new FormatException("Missing " + name);
            XmlElement element = parent.ChildNodes[index] as XmlElement;
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0) throw new FormatException("Invalid " + name);
            return element;
        }

        private static bool Same(XmlNode a, XmlNode b)
        {
            if (a.NodeType != b.NodeType || a.Name != b.Name || a.NamespaceURI != b.NamespaceURI || a.Value != b.Value) return false;
            if (a.Attributes != null)
            {
                if (b.Attributes == null || a.Attributes.Count != b.Attributes.Count) return false;
                foreach (XmlAttribute attr in a.Attributes)
                {
                    XmlAttribute other = b.Attributes[attr.Name];
                    if (other == null || attr.NamespaceURI != other.NamespaceURI || attr.Value != other.Value) return false;
                }
            }
            if (a.ChildNodes.Count != b.ChildNodes.Count) return false;
            for (int i = 0; i < a.ChildNodes.Count; i++) if (!Same(a.ChildNodes[i], b.ChildNodes[i])) return false;
            return true;
        }

        public static LiraPacingSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is empty.", "xml");
            XmlDocument doc = Parse(xml);
            if (doc.ChildNodes.Count != 1) throw new FormatException("Unexpected document nodes.");
            XmlElement envelope = doc.DocumentElement;
            if (envelope == null || envelope.Name != "LiraPacingEnvelope" || envelope.NamespaceURI.Length != 0 || envelope.Attributes.Count != 1 || !envelope.HasAttribute("sha256") || envelope.ChildNodes.Count != 1)
                throw new FormatException("Invalid envelope.");
            XmlElement root = Element(envelope, 0, "LiraPacing");
            if (root.ChildNodes.Count != 3) throw new FormatException("Invalid payload.");
            XmlElement p = Element(root, 0, "Policy");
            LiraPacingPolicy policy = new LiraPacingPolicy(Integer(p, "initialIntervalDays"), Integer(p, "intervalIncreaseDays"), Integer(p, "curvePeriodDays"),
                Integer(p, "maximumIntervalDays"), Integer(p, "opportunityPercent"), Integer(p, "maximumConsecutiveTrials"), Integer(p, "cooldownEvents"));
            XmlElement packs = Element(root, 1, "Expansions");
            List<string> names = new List<string>();
            for (int i = 0; i < packs.ChildNodes.Count; i++) names.Add(Element(packs, i, "Expansion").GetAttribute("name"));
            XmlElement events = Element(root, 2, "Events");
            LiraPacingSnapshot snapshot = new LiraPacingSnapshot(Integer(root, "seed"), policy, names, events.ChildNodes.Count);
            XmlDocument expected = Parse(Payload(snapshot));
            if (!Same(root, expected.DocumentElement) || !String.Equals(envelope.GetAttribute("sha256"), Digest(snapshot), StringComparison.Ordinal))
                throw new FormatException("Payload or digest mismatch.");
            return snapshot;
        }
    }
}
