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
    // Identifiers are stable application keys, not display labels.
    public sealed class UiDashboardTabState
    {
        public string Screen { get; private set; }
        public string Tab { get; private set; }
        public string Filter { get; private set; }
        public string Selection { get; private set; }
        public int Scroll { get; private set; }

        public UiDashboardTabState(string screen, string tab, string filter, string selection, int scroll)
        {
            Screen = UiDashboardTabStateSnapshotModel.Key(screen, "screen");
            Tab = UiDashboardTabStateSnapshotModel.Key(tab, "tab");
            Filter = UiDashboardTabStateSnapshotModel.Key(filter, "filter");
            Selection = UiDashboardTabStateSnapshotModel.Key(selection, "selection");
            if (scroll < 0 || scroll > 1000000) throw new ArgumentOutOfRangeException("scroll");
            Scroll = scroll;
        }
    }

    public sealed class UiDashboardTabStateSnapshotModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<UiDashboardTabState> states;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<UiDashboardTabState> States { get { return states; } }

        internal static string Key(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value != value.Trim()) throw new ArgumentException("Invalid identifier", name);
            foreach (char c in value)
                if (!(c >= 'A' && c <= 'Z') && !(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.')
                    throw new ArgumentException("Invalid identifier", name);
            return value;
        }

        public UiDashboardTabStateSnapshotModel(IEnumerable<string> dlcs, IEnumerable<UiDashboardTabState> states)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (states == null) throw new ArgumentNullException("states");
            List<string> packs = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlcs)
            {
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey") throw new ArgumentException("Unsupported DLC", "dlcs");
                if (!seen.Add(pack)) throw new ArgumentException("Duplicate DLC", "dlcs");
                packs.Add(pack);
            }
            packs.Sort(StringComparer.Ordinal);
            List<UiDashboardTabState> entries = new List<UiDashboardTabState>();
            seen.Clear();
            foreach (UiDashboardTabState state in states)
            {
                if (state == null) throw new ArgumentException("Null state", "states");
                if (!seen.Add(state.Screen)) throw new ArgumentException("Duplicate screen", "states");
                entries.Add(state);
                if (entries.Count > 1000) throw new ArgumentException("Too many screens", "states");
            }
            if (entries.Count == 0) throw new ArgumentException("At least one screen is required", "states");
            entries.Sort(delegate(UiDashboardTabState a, UiDashboardTabState b) { return StringComparer.Ordinal.Compare(a.Screen, b.Screen); });
            this.dlcs = packs.AsReadOnly();
            this.states = entries.AsReadOnly();
        }

        // Returns null if the screen or tab is no longer available. Optional fields use
        // explicit caller-supplied fallback keys, which must themselves be available.
        public UiDashboardTabState Restore(string screen, IEnumerable<string> tabs, IEnumerable<string> filters, IEnumerable<string> selections, string fallbackFilter, string fallbackSelection, int maxScroll)
        {
            Key(screen, "screen");
            if (tabs == null || filters == null || selections == null) throw new ArgumentNullException("catalog");
            if (maxScroll < 0 || maxScroll > 1000000) throw new ArgumentOutOfRangeException("maxScroll");
            HashSet<string> validTabs = Catalog(tabs);
            HashSet<string> validFilters = Catalog(filters);
            HashSet<string> validSelections = Catalog(selections);
            Key(fallbackFilter, "fallbackFilter");
            Key(fallbackSelection, "fallbackSelection");
            if (!validFilters.Contains(fallbackFilter) || !validSelections.Contains(fallbackSelection)) throw new ArgumentException("Fallback is unavailable");
            foreach (UiDashboardTabState state in states)
                if (state.Screen == screen)
                {
                    if (!validTabs.Contains(state.Tab)) return null;
                    return new UiDashboardTabState(screen, state.Tab, validFilters.Contains(state.Filter) ? state.Filter : fallbackFilter, validSelections.Contains(state.Selection) ? state.Selection : fallbackSelection, Math.Min(state.Scroll, maxScroll));
                }
            return null;
        }

        private static HashSet<string> Catalog(IEnumerable<string> values)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in values)
                if (!result.Add(Key(value, "catalog"))) throw new ArgumentException("Duplicate catalog entry");
            return result;
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("snapshot");
                w.WriteAttributeString("version", "1");
                foreach (string pack in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("id", pack); w.WriteEndElement(); }
                foreach (UiDashboardTabState s in states)
                {
                    w.WriteStartElement("screen");
                    w.WriteAttributeString("id", s.Screen); w.WriteAttributeString("tab", s.Tab);
                    w.WriteAttributeString("filter", s.Filter); w.WriteAttributeString("selection", s.Selection);
                    w.WriteAttributeString("scroll", s.Scroll.ToString(CultureInfo.InvariantCulture));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }

        public string Digest()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder(64);
                foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        public string Serialize()
        {
            return "<dashboard digest=\"" + Digest() + "\">" + Payload() + "</dashboard>";
        }

        public static UiDashboardTabStateSnapshotModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 1000000) throw new ArgumentException("Invalid XML length", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "dashboard" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid dashboard");
            XmlElement payload = root.FirstChild as XmlElement;
            if (payload == null || payload.Name != "snapshot" || payload.Attributes.Count != 1 || payload.GetAttribute("version") != "1") throw new FormatException("Invalid snapshot");
            List<string> packs = new List<string>();
            List<UiDashboardTabState> entries = new List<UiDashboardTabState>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.HasChildNodes) throw new FormatException("Invalid entry");
                if (element.Name == "dlc" && element.Attributes.Count == 1 && element.HasAttribute("id")) packs.Add(element.GetAttribute("id"));
                else if (element.Name == "screen" && element.Attributes.Count == 5 && element.HasAttribute("id") && element.HasAttribute("tab") && element.HasAttribute("filter") && element.HasAttribute("selection") && element.HasAttribute("scroll"))
                {
                    int scroll;
                    if (!Int32.TryParse(element.GetAttribute("scroll"), NumberStyles.None, CultureInfo.InvariantCulture, out scroll)) throw new FormatException("Invalid scroll");
                    entries.Add(new UiDashboardTabState(element.GetAttribute("id"), element.GetAttribute("tab"), element.GetAttribute("filter"), element.GetAttribute("selection"), scroll));
                }
                else throw new FormatException("Invalid entry");
            }
            UiDashboardTabStateSnapshotModel result = new UiDashboardTabStateSnapshotModel(packs, entries);
            if (!String.Equals(xml, result.Serialize(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch");
            return result;
        }
    }
}
