using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum SidebarAlertKind { CitySiege = 0, CulturalDelivery = 1, TreatyDividend = 2 }
    public enum SidebarAlertPriority { High, Medium }
    public enum SidebarAlertDestination { CityDefense, CulturalQuestBoard, SixNationTreaties }

    // IDs identify separate occurrences; a single sidebar row aggregates each kind.
    public sealed class SidebarAlertInput
    {
        private readonly string[][] ids = new string[3][];

        public SidebarAlertInput(IEnumerable<string> sieges, IEnumerable<string> deliveries, IEnumerable<string> dividends)
        {
            ids[0] = CopyIds(sieges, "sieges");
            ids[1] = CopyIds(deliveries, "deliveries");
            ids[2] = CopyIds(dividends, "dividends");
            if (ids[2].Length > 1) throw new ArgumentException("The dividend alert has a single readiness state.", "dividends");
        }

        private static string[] CopyIds(IEnumerable<string> source, string parameter)
        {
            if (source == null) throw new ArgumentNullException(parameter);
            List<string> values = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in source)
            {
                if (String.IsNullOrWhiteSpace(id) || id != id.Trim() || id.Length > 256)
                    throw new ArgumentException("Invalid alert identifier.", parameter);
                if (id.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0)
                    throw new ArgumentException("Unsupported identifier.", parameter);
                try { XmlConvert.VerifyXmlChars(id); }
                catch (XmlException ex) { throw new ArgumentException("Invalid XML characters in identifier.", parameter, ex); }
                if (!seen.Add(id)) throw new ArgumentException("Duplicate alert identifier.", parameter);
                values.Add(id);
                if (values.Count > 10000) throw new ArgumentException("Too many alert identifiers.", parameter);
            }
            values.Sort(StringComparer.Ordinal);
            return values.ToArray();
        }

        public IList<string> Ids(SidebarAlertKind kind)
        {
            int index = (int)kind;
            if (index < 0 || index >= ids.Length) throw new ArgumentOutOfRangeException("kind");
            return Array.AsReadOnly(ids[index]);
        }
    }

    public sealed class SidebarAlertRow
    {
        private readonly SidebarAlertKind kind;
        private readonly int count;
        internal SidebarAlertRow(SidebarAlertKind kind, int count) { this.kind = kind; this.count = count; }
        public SidebarAlertKind Kind { get { return kind; } }
        public int Count { get { return count; } }
        public SidebarAlertPriority Priority { get { return kind == SidebarAlertKind.CitySiege ? SidebarAlertPriority.High : SidebarAlertPriority.Medium; } }
        public SidebarAlertDestination Destination
        {
            get
            {
                if (kind == SidebarAlertKind.CitySiege) return SidebarAlertDestination.CityDefense;
                if (kind == SidebarAlertKind.CulturalDelivery) return SidebarAlertDestination.CulturalQuestBoard;
                return SidebarAlertDestination.SixNationTreaties;
            }
        }
    }

    public sealed class SidebarAlertResult
    {
        private readonly IList<SidebarAlertRow> rows;
        private readonly IList<SidebarAlertKind> notifications;
        internal SidebarAlertResult(List<SidebarAlertRow> rows, List<SidebarAlertKind> notifications, bool refreshed)
        { this.rows = rows.AsReadOnly(); this.notifications = notifications.AsReadOnly(); Refreshed = refreshed; }
        public IList<SidebarAlertRow> Rows { get { return rows; } }
        public IList<SidebarAlertKind> Notifications { get { return notifications; } }
        public bool Refreshed { get; private set; }
    }

    // Caller supplies a complete snapshot. A refresh on rewind invalidates the cache,
    // while retaining the activation baseline to avoid duplicate notifications.
    public sealed class LiveSidebarAlertModel
    {
        public const int CacheTicks = 60;
        private int lastTick = -1;
        private SidebarAlertInput cached = new SidebarAlertInput(new string[0], new string[0], new string[0]);

        public int LastRefreshTick { get { return lastTick; } }
        public SidebarAlertInput CachedInput { get { return cached; } }

        public SidebarAlertResult Evaluate(int tick, SidebarAlertInput input)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            if (input == null) throw new ArgumentNullException("input");
            bool refresh = lastTick < 0 || tick < lastTick || (long)tick - lastTick >= CacheTicks;
            List<SidebarAlertKind> notifications = new List<SidebarAlertKind>();
            if (refresh)
            {
                for (int i = 0; i < 3; i++)
                {
                    SidebarAlertKind kind = (SidebarAlertKind)i;
                    if (cached.Ids(kind).Count == 0 && input.Ids(kind).Count > 0) notifications.Add(kind);
                }
                cached = input;
                lastTick = tick;
            }
            List<SidebarAlertRow> rows = new List<SidebarAlertRow>();
            for (int i = 0; i < 3; i++)
            {
                SidebarAlertKind kind = (SidebarAlertKind)i;
                int count = cached.Ids(kind).Count;
                if (count > 0) rows.Add(new SidebarAlertRow(kind, count));
            }
            return new SidebarAlertResult(rows, notifications, refresh);
        }

        private string Payload()
        {
            StringBuilder result = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(result, settings))
            {
                writer.WriteStartElement("state");
                writer.WriteAttributeString("tick", lastTick.ToString(CultureInfo.InvariantCulture));
                for (int i = 0; i < 3; i++)
                {
                    writer.WriteStartElement("alert");
                    writer.WriteAttributeString("kind", ((SidebarAlertKind)i).ToString());
                    foreach (string id in cached.Ids((SidebarAlertKind)i)) writer.WriteElementString("id", id);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return result.ToString();
        }

        private static string Hash(string value)
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string Digest { get { return Hash(Payload()); } }
        public string ToXml() { return "<sidebarAlerts version=\"1\" sha256=\"" + Digest + "\">" + Payload() + "</sidebarAlerts>"; }

        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected XML attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing XML attribute.");
        }

        public static LiveSidebarAlertModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            if (xml.Length > 10000000) throw new ArgumentException("XML is too large.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.IgnoreWhitespace = true;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "sidebarAlerts" || document.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            Attributes(root, "version", "sha256");
            if (root.GetAttribute("version") != "1" || root.ChildNodes.Count != 1) throw new FormatException("Invalid version or state.");
            XmlElement state = root.FirstChild as XmlElement;
            if (state == null || state.Name != "state") throw new FormatException("Missing state.");
            Attributes(state, "tick");
            int tick;
            if (!Int32.TryParse(state.GetAttribute("tick"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out tick) || tick < -1)
                throw new FormatException("Invalid tick.");
            if (state.ChildNodes.Count != 3) throw new FormatException("Expected three alert kinds.");
            List<string>[] ids = new List<string>[] { new List<string>(), new List<string>(), new List<string>() };
            for (int i = 0; i < 3; i++)
            {
                XmlElement alert = state.ChildNodes[i] as XmlElement;
                if (alert == null || alert.Name != "alert") throw new FormatException("Invalid alert.");
                Attributes(alert, "kind");
                if (alert.GetAttribute("kind") != ((SidebarAlertKind)i).ToString()) throw new FormatException("Invalid alert order or kind.");
                foreach (XmlNode node in alert.ChildNodes)
                {
                    XmlElement id = node as XmlElement;
                    if (id == null || id.Name != "id" || id.Attributes.Count != 0 || id.ChildNodes.Count != 1 || id.FirstChild.NodeType != XmlNodeType.Text)
                        throw new FormatException("Invalid identifier element.");
                    ids[i].Add(id.InnerText);
                }
            }
            LiveSidebarAlertModel model = new LiveSidebarAlertModel();
            model.cached = new SidebarAlertInput(ids[0], ids[1], ids[2]);
            model.lastTick = tick;
            if (tick == -1 && (ids[0].Count != 0 || ids[1].Count != 0 || ids[2].Count != 0)) throw new FormatException("Uninitialized state is not empty.");
            if (!String.Equals(root.GetAttribute("sha256"), model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
