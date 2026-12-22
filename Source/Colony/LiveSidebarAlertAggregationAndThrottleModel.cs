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
    public enum SidebarAlertKind { Siege, Quest, Dividend, Crisis, Food }
    public enum SidebarAlertPriority { Medium, High }

    // IDs are stable caller-supplied identifiers; each record represents one occurrence.
    public sealed class SidebarAlertItem
    {
        public string Id { get; private set; }
        public string Text { get; private set; }
        public SidebarAlertItem(string id, string text)
        {
            SidebarAlertValidation.Text(id, "id");
            SidebarAlertValidation.Text(text, "text");
            Id = id; Text = text;
        }
    }

    public sealed class SidebarAlertGroup
    {
        private readonly ReadOnlyCollection<SidebarAlertItem> items;
        public SidebarAlertKind Kind { get; private set; }
        public SidebarAlertPriority Priority { get { return Kind == SidebarAlertKind.Siege || Kind == SidebarAlertKind.Crisis || Kind == SidebarAlertKind.Food ? SidebarAlertPriority.High : SidebarAlertPriority.Medium; } }
        public int CheckedTick { get; private set; }
        public bool Failed { get; private set; }
        public bool Active { get { return items.Count != 0; } }
        public int Count { get { return items.Count; } }
        public ReadOnlyCollection<SidebarAlertItem> Items { get { return items; } }

        public SidebarAlertGroup(SidebarAlertKind kind, int checkedTick, bool failed, IEnumerable<SidebarAlertItem> items)
        {
            if (!Enum.IsDefined(typeof(SidebarAlertKind), kind)) throw new ArgumentOutOfRangeException("kind");
            if (checkedTick < 0) throw new ArgumentOutOfRangeException("checkedTick");
            if (items == null) throw new ArgumentNullException("items");
            List<SidebarAlertItem> copy = new List<SidebarAlertItem>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (SidebarAlertItem item in items)
            {
                if (item == null) throw new ArgumentException("Null alert item.", "items");
                if (!ids.Add(item.Id)) throw new ArgumentException("Duplicate alert ID.", "items");
                copy.Add(item);
            }
            if (failed && copy.Count != 0) throw new ArgumentException("A failed refresh cannot contain alerts.", "items");
            copy.Sort(delegate(SidebarAlertItem a, SidebarAlertItem b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            Kind = kind; CheckedTick = checkedTick; Failed = failed; this.items = copy.AsReadOnly();
        }
    }

    public sealed class SidebarAlertSnapshot
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<SidebarAlertGroup> groups;
        public int Tick { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        // High priority first, then enum order. Inactive and failed groups are retained.
        public ReadOnlyCollection<SidebarAlertGroup> Groups { get { return groups; } }

        public SidebarAlertSnapshot(int tick, IEnumerable<string> dlcs, IEnumerable<SidebarAlertGroup> groups)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (groups == null) throw new ArgumentNullException("groups");
            List<string> d = new List<string>();
            HashSet<string> seenDlc = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                SidebarAlertValidation.Dlc(dlc);
                if (!seenDlc.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                d.Add(dlc);
            }
            d.Sort(StringComparer.Ordinal);
            List<SidebarAlertGroup> g = new List<SidebarAlertGroup>();
            HashSet<SidebarAlertKind> seen = new HashSet<SidebarAlertKind>();
            foreach (SidebarAlertGroup group in groups)
            {
                if (group == null) throw new ArgumentException("Null alert group.", "groups");
                if (!seen.Add(group.Kind)) throw new ArgumentException("Duplicate alert kind.", "groups");
                if (group.CheckedTick > tick) throw new ArgumentException("Check tick is in the future.", "groups");
                g.Add(group);
            }
            if (g.Count != 5) throw new ArgumentException("All five alert groups are required.", "groups");
            g.Sort(delegate(SidebarAlertGroup a, SidebarAlertGroup b) {
                int priority = b.Priority.CompareTo(a.Priority);
                return priority != 0 ? priority : a.Kind.CompareTo(b.Kind);
            });
            Tick = tick; this.dlcs = d.AsReadOnly(); this.groups = g.AsReadOnly();
        }
    }

    internal static class SidebarAlertValidation
    {
        internal static void Text(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Text must be nonempty and trimmed.", name);
            try { XmlConvert.VerifyXmlChars(value); }
            catch (XmlException ex) { throw new ArgumentException("Invalid XML characters.", name, ex); }
        }
        internal static void Dlc(string value)
        {
            Text(value, "dlc");
            if (value != "Royalty" && value != "Ideology" && value != "Biotech" && value != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
        }
    }

    // One cache per kind. Failed providers become inactive until the next 60-tick refresh.
    // A backwards tick refreshes all affected caches. Validation errors do not commit state.
    public sealed class LiveSidebarAlertAggregationAndThrottleModel
    {
        public const int CacheTicks = 60;
        private readonly ReadOnlyCollection<string> dlcs;
        private SidebarAlertSnapshot current;
        public SidebarAlertSnapshot Current { get { return current; } }

        public LiveSidebarAlertAggregationAndThrottleModel(IEnumerable<string> dlcs)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> copy = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                SidebarAlertValidation.Dlc(dlc);
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                copy.Add(dlc);
            }
            copy.Sort(StringComparer.Ordinal); this.dlcs = copy.AsReadOnly();
        }

        public SidebarAlertSnapshot Refresh(int tick, Func<SidebarAlertKind, IEnumerable<SidebarAlertItem>> provider)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            if (provider == null) throw new ArgumentNullException("provider");
            Dictionary<SidebarAlertKind, SidebarAlertGroup> old = new Dictionary<SidebarAlertKind, SidebarAlertGroup>();
            if (current != null) foreach (SidebarAlertGroup group in current.Groups) old.Add(group.Kind, group);
            List<SidebarAlertGroup> next = new List<SidebarAlertGroup>();
            foreach (SidebarAlertKind kind in Enum.GetValues(typeof(SidebarAlertKind)))
            {
                SidebarAlertGroup previous;
                if (old.TryGetValue(kind, out previous) && tick >= previous.CheckedTick && (long)tick - previous.CheckedTick < CacheTicks && (current == null || tick >= current.Tick))
                {
                    next.Add(previous); continue;
                }
                IEnumerable<SidebarAlertItem> supplied;
                try { supplied = provider(kind); }
                catch (Exception) { next.Add(new SidebarAlertGroup(kind, tick, true, new SidebarAlertItem[0])); continue; }
                if (supplied == null) throw new ArgumentException("Provider returned null.", "provider");
                // Enumeration is external code too. Materialize before validating and committing.
                List<SidebarAlertItem> collected = new List<SidebarAlertItem>();
                try { foreach (SidebarAlertItem item in supplied) collected.Add(item); }
                catch (Exception) { next.Add(new SidebarAlertGroup(kind, tick, true, new SidebarAlertItem[0])); continue; }
                next.Add(new SidebarAlertGroup(kind, tick, false, collected));
            }
            SidebarAlertSnapshot result = new SidebarAlertSnapshot(tick, dlcs, next);
            current = result;
            return result;
        }
    }

    public static class SidebarAlertSnapshotXml
    {
        private static string Write(SidebarAlertSnapshot snapshot, string digest)
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("sidebarAlerts"); writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("tick", XmlConvert.ToString(snapshot.Tick));
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                writer.WriteStartElement("dlcs");
                foreach (string dlc in snapshot.Dlcs) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                writer.WriteEndElement(); writer.WriteStartElement("groups");
                foreach (SidebarAlertGroup group in snapshot.Groups)
                {
                    writer.WriteStartElement("group"); writer.WriteAttributeString("kind", group.Kind.ToString());
                    writer.WriteAttributeString("checkedTick", XmlConvert.ToString(group.CheckedTick));
                    writer.WriteAttributeString("failed", XmlConvert.ToString(group.Failed));
                    foreach (SidebarAlertItem item in group.Items)
                    {
                        writer.WriteStartElement("item"); writer.WriteAttributeString("id", item.Id);
                        writer.WriteAttributeString("text", item.Text); writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return output.ToString();
        }
        public static string Digest(SidebarAlertSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            byte[] bytes = Encoding.UTF8.GetBytes(Write(snapshot, null));
            using (SHA256 hash = SHA256.Create())
            {
                byte[] result = hash.ComputeHash(bytes); StringBuilder hex = new StringBuilder(64);
                foreach (byte b in result) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return hex.ToString();
            }
        }
        public static string Serialize(SidebarAlertSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return Write(snapshot, Digest(snapshot));
        }
        public static SidebarAlertSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is empty.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) { document.Load(reader); }
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "sidebarAlerts" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root or version.");
            int tick = XmlConvert.ToInt32(root.GetAttribute("tick"));
            List<string> dlcs = new List<string>(); List<SidebarAlertGroup> groups = new List<SidebarAlertGroup>();
            XmlNode dlcNode = root.SelectSingleNode("dlcs"); XmlNode groupNode = root.SelectSingleNode("groups");
            if (dlcNode == null || groupNode == null) throw new FormatException("Missing collection.");
            foreach (XmlNode node in dlcNode.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "dlc") throw new FormatException("Invalid DLC element.");
                dlcs.Add(element.GetAttribute("name"));
            }
            foreach (XmlNode node in groupNode.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "group") throw new FormatException("Invalid group element.");
                SidebarAlertKind kind;
                if (!Enum.TryParse<SidebarAlertKind>(element.GetAttribute("kind"), false, out kind) || !Enum.IsDefined(typeof(SidebarAlertKind), kind)) throw new FormatException("Invalid kind.");
                int checkedTick = XmlConvert.ToInt32(element.GetAttribute("checkedTick"));
                bool failed = XmlConvert.ToBoolean(element.GetAttribute("failed"));
                List<SidebarAlertItem> items = new List<SidebarAlertItem>();
                foreach (XmlNode child in element.ChildNodes)
                {
                    XmlElement item = child as XmlElement;
                    if (item == null || item.Name != "item") throw new FormatException("Invalid item element.");
                    items.Add(new SidebarAlertItem(item.GetAttribute("id"), item.GetAttribute("text")));
                }
                groups.Add(new SidebarAlertGroup(kind, checkedTick, failed, items));
            }
            SidebarAlertSnapshot snapshot = new SidebarAlertSnapshot(tick, dlcs, groups);
            // Equality also rejects unknown nodes, attributes, noncanonical values and digest mismatch.
            if (!String.Equals(xml, Serialize(snapshot), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or invalid digest.");
            return snapshot;
        }
    }
}
