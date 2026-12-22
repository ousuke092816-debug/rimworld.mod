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
    public enum GravshipDiscoveryKind { RelayScan, AncientRuin, AlternativeTechnology }

    public sealed class GravshipDiscovery
    {
        public string Id { get; private set; }
        public GravshipDiscoveryKind Kind { get; private set; }
        public int Tick { get; private set; }

        public GravshipDiscovery(string id, GravshipDiscoveryKind kind, int tick)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id.Length > 128) throw new ArgumentException("Invalid identifier.", "id");
            foreach (char c in id)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_' || c == '.'))
                    throw new ArgumentException("Invalid identifier.", "id");
            if (!Enum.IsDefined(typeof(GravshipDiscoveryKind), kind)) throw new ArgumentOutOfRangeException("kind");
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            Id = id; Kind = kind; Tick = tick;
        }
    }

    // Offline contract only: discoveries do not grant game objects or invoke a scan.
    public sealed class OdysseyGravshipAndOrbitalRelayContractModel
    {
        public const int SchemaVersion = 9;
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<GravshipDiscovery> discoveries;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<GravshipDiscovery> Discoveries { get { return discoveries; } }
        public bool OrbitalRelayAvailable { get { return dlcs.Contains("Odyssey"); } }
        public string SurveyMethod { get { return OrbitalRelayAvailable ? "Orbital" : "Ground"; } }
        public bool AlternativeTechnologyAvailable { get { return true; } }

        public OdysseyGravshipAndOrbitalRelayContractModel(IEnumerable<string> enabledDlcs, IEnumerable<GravshipDiscovery> entries)
        {
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (entries == null) throw new ArgumentNullException("entries");
            SortedSet<string> packs = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string pack in enabledDlcs)
            {
                if (pack == null) throw new ArgumentNullException("enabledDlcs");
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey") throw new ArgumentException("Unsupported DLC.", "enabledDlcs");
                if (!packs.Add(pack)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
            }
            List<GravshipDiscovery> list = new List<GravshipDiscovery>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (GravshipDiscovery entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null discovery.", "entries");
                if (!ids.Add(entry.Id)) throw new ArgumentException("Duplicate discovery.", "entries");
                if (entry.Kind == GravshipDiscoveryKind.RelayScan && !packs.Contains("Odyssey")) throw new ArgumentException("Relay scans require Odyssey.", "entries");
                list.Add(entry);
            }
            list.Sort(delegate(GravshipDiscovery a, GravshipDiscovery b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            dlcs = new List<string>(packs).AsReadOnly(); discoveries = list.AsReadOnly();
        }

        public OdysseyGravshipAndOrbitalRelayContractModel RecordDiscovery(GravshipDiscovery entry)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            List<GravshipDiscovery> copy = new List<GravshipDiscovery>(discoveries); copy.Add(entry);
            return new OdysseyGravshipAndOrbitalRelayContractModel(dlcs, copy);
        }

        private string Serialize(string digest)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("gravshipContract"); w.WriteAttributeString("version", "9");
                if (digest != null) w.WriteAttributeString("digest", digest);
                foreach (string pack in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", pack); w.WriteEndElement(); }
                foreach (GravshipDiscovery entry in discoveries)
                {
                    w.WriteStartElement("discovery"); w.WriteAttributeString("id", entry.Id);
                    w.WriteAttributeString("kind", entry.Kind.ToString()); w.WriteAttributeString("tick", entry.Tick.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest
        {
            get
            {
                using (SHA256 hash = SHA256.Create())
                {
                    byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Serialize(null)));
                    StringBuilder result = new StringBuilder();
                    foreach (byte value in bytes) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }
        public string ToXml() { return Serialize(Digest); }

        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (XmlAttribute attribute in element.Attributes)
            {
                bool found = false;
                foreach (string name in names) if (attribute.Name == name && attribute.NamespaceURI.Length == 0) found = true;
                if (!found) throw new FormatException("Unknown attribute.");
            }
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        public static OdysseyGravshipAndOrbitalRelayContractModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "gravshipContract") throw new FormatException("Invalid root.");
            foreach (XmlNode node in document.ChildNodes) if (node != root && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace) throw new FormatException("Unexpected document content.");
            Attributes(root, "version", "digest");
            if (root.GetAttribute("version") != "9") throw new FormatException("Unsupported schema.");
            List<string> packs = new List<string>(); List<GravshipDiscovery> entries = new List<GravshipDiscovery>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement element = node as XmlElement;
                if (element == null || element.HasChildNodes) throw new FormatException("Unexpected content.");
                if (element.Name == "dlc") { Attributes(element, "name"); packs.Add(element.GetAttribute("name")); }
                else if (element.Name == "discovery")
                {
                    Attributes(element, "id", "kind", "tick");
                    GravshipDiscoveryKind kind; int tick;
                    string kindText = element.GetAttribute("kind"); string tickText = element.GetAttribute("tick");
                    if (!Enum.TryParse<GravshipDiscoveryKind>(kindText, false, out kind) || !Enum.IsDefined(typeof(GravshipDiscoveryKind), kind) || kind.ToString() != kindText || !Int32.TryParse(tickText, NumberStyles.None, CultureInfo.InvariantCulture, out tick) || tick.ToString(CultureInfo.InvariantCulture) != tickText) throw new FormatException("Invalid discovery.");
                    entries.Add(new GravshipDiscovery(element.GetAttribute("id"), kind, tick));
                }
                else throw new FormatException("Unknown element.");
            }
            OdysseyGravshipAndOrbitalRelayContractModel model = new OdysseyGravshipAndOrbitalRelayContractModel(packs, entries);
            if (!String.Equals(model.Digest, root.GetAttribute("digest"), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
