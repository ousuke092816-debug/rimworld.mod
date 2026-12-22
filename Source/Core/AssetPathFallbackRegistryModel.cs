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
    // This model audits texture paths only. The inventory is a caller-supplied snapshot
    // of assets available in the active load order, not a filesystem or game probe.
    public sealed class AssetPathFallbackEntry
    {
        public string Tag { get; private set; }
        public string Path { get; private set; }
        public int Count { get; private set; }
        public bool Available { get; private set; }
        internal AssetPathFallbackEntry(string tag, string path, int count, bool available)
        { Tag = tag; Path = path; Count = count; Available = available; }
    }

    public sealed class AssetPathFallbackRegistryModel
    {
        // Present in the Core texture archive and referenced by Core's faction defs.
        public const string CoreFallback = "World/WorldObjects/Expanding/Town";
        private readonly ReadOnlyCollection<AssetPathFallbackEntry> entries;
        public IList<AssetPathFallbackEntry> Entries { get { return entries; } }
        public string StateDigest { get { return AssetFallbackRegistryXmlCodec.Digest(this); } }

        internal AssetPathFallbackRegistryModel(IList<AssetPathFallbackEntry> values)
        { entries = new ReadOnlyCollection<AssetPathFallbackEntry>(new List<AssetPathFallbackEntry>(values)); }

        public static bool IsSafePath(string path)
        {
            if (String.IsNullOrEmpty(path) || path.IndexOf("..", StringComparison.Ordinal) >= 0) return false;
            string[] segments = path.Split('/');
            foreach (string segment in segments)
            {
                if (segment.Length == 0) return false;
                foreach (char c in segment)
                    if (!(Char.IsLetterOrDigit(c) || c == '_' || c == '-')) return false;
            }
            return true;
        }

        internal static bool IsTag(string tag)
        { return tag == "iconPath" || tag == "texPath" || tag == "factionIconPath" || tag == "expandingIconTexture" || tag == "texture"; }

        internal static XmlDocument ParseXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 16000000;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }

        private static void Collect(XmlNode node, List<XmlElement> result)
        {
            XmlElement e = node as XmlElement;
            if (e != null && IsTag(e.LocalName))
            {
                if (e.NamespaceURI.Length != 0 || e.HasAttributes) throw new FormatException("Asset path element must be unqualified and have no attributes.");
                foreach (XmlNode child in e.ChildNodes)
                    if (child.NodeType != XmlNodeType.Text) throw new FormatException("Asset path must contain plain text only.");
                if (!IsSafePath(e.InnerText)) throw new FormatException("Unsafe asset path: " + e.InnerText);
                result.Add(e);
            }
            foreach (XmlNode child in node.ChildNodes) Collect(child, result);
        }

        private static List<XmlElement> Find(XmlDocument doc)
        { List<XmlElement> list = new List<XmlElement>(); Collect(doc, list); return list; }

        // Inventory paths must already be verified by the caller and include only assets
        // actually mounted in the selected DLC/mod load order. CoreFallback is mandatory.
        public static AssetPathFallbackRegistryModel Scan(IEnumerable<string> xmlDocuments, IEnumerable<string> availablePaths)
        {
            if (xmlDocuments == null) throw new ArgumentNullException("xmlDocuments");
            if (availablePaths == null) throw new ArgumentNullException("availablePaths");
            HashSet<string> available = new HashSet<string>(StringComparer.Ordinal);
            foreach (string path in availablePaths)
            {
                if (!IsSafePath(path) || !available.Add(path)) throw new ArgumentException("Invalid or duplicate inventory path.", "availablePaths");
            }
            if (!available.Contains(CoreFallback)) throw new ArgumentException("The mounted Core fallback must be verified in the inventory.", "availablePaths");
            SortedDictionary<string, int> counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (string xml in xmlDocuments)
                foreach (XmlElement e in Find(ParseXml(xml)))
                {
                    string key = e.Name + "\n" + e.InnerText;
                    int count;
                    counts.TryGetValue(key, out count);
                    counts[key] = checked(count + 1);
                }
            List<AssetPathFallbackEntry> entries = new List<AssetPathFallbackEntry>();
            foreach (KeyValuePair<string, int> pair in counts)
            {
                int split = pair.Key.IndexOf('\n');
                string tag = pair.Key.Substring(0, split), path = pair.Key.Substring(split + 1);
                entries.Add(new AssetPathFallbackEntry(tag, path, pair.Value, available.Contains(path)));
            }
            return new AssetPathFallbackRegistryModel(entries);
        }

        // Rewrites only after the entire document has passed validation. Unregistered
        // paths are rejected; a normal-mode missing asset is never silently passed on.
        public string Rewrite(string xml, bool placeholderMode)
        {
            XmlDocument doc = ParseXml(xml);
            List<XmlElement> found = Find(doc);
            Dictionary<string, AssetPathFallbackEntry> index = new Dictionary<string, AssetPathFallbackEntry>(StringComparer.Ordinal);
            foreach (AssetPathFallbackEntry e in entries) index.Add(e.Tag + "\n" + e.Path, e);
            foreach (XmlElement e in found)
            {
                AssetPathFallbackEntry item;
                if (!index.TryGetValue(e.Name + "\n" + e.InnerText, out item)) throw new InvalidOperationException("Unregistered asset path.");
                if (!item.Available && !placeholderMode) throw new InvalidOperationException("Asset is missing from the verified inventory.");
            }
            foreach (XmlElement e in found)
            {
                AssetPathFallbackEntry item = index[e.Name + "\n" + e.InnerText];
                if (!item.Available) e.InnerText = CoreFallback;
            }
            return doc.OuterXml;
        }
    }

    public static class AssetFallbackRegistryXmlCodec
    {
        private static string Body(AssetPathFallbackRegistryModel registry)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("entries");
                foreach (AssetPathFallbackEntry e in registry.Entries)
                {
                    w.WriteStartElement("entry");
                    w.WriteAttributeString("tag", e.Tag);
                    w.WriteAttributeString("path", e.Path);
                    w.WriteAttributeString("count", e.Count.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("available", e.Available ? "true" : "false");
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }

        internal static string Digest(AssetPathFallbackRegistryModel registry)
        {
            if (registry == null) throw new ArgumentNullException("registry");
            byte[] bytes = Encoding.UTF8.GetBytes("AssetFallbackRegistry:1\n" + AssetPathFallbackRegistryModel.CoreFallback + "\n" + Body(registry));
            using (SHA256 hash = SHA256.Create())
            {
                byte[] result = hash.ComputeHash(bytes);
                StringBuilder b = new StringBuilder(64);
                foreach (byte value in result) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        public static string Serialize(AssetPathFallbackRegistryModel registry)
        { return "<assetFallbackRegistry version=\"1\" stateDigest=\"" + Digest(registry) + "\">" + Body(registry) + "</assetFallbackRegistry>"; }

        public static AssetPathFallbackRegistryModel Deserialize(string xml)
        {
            XmlDocument doc = AssetPathFallbackRegistryModel.ParseXml(xml);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "assetFallbackRegistry" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 2 || root.GetAttribute("version") != "1") throw new FormatException("Invalid registry root.");
            string digest = root.GetAttribute("stateDigest");
            if (root.ChildNodes.Count != 1 || root.FirstChild.Name != "entries" || root.FirstChild.Attributes == null || root.FirstChild.Attributes.Count != 0) throw new FormatException("Invalid entries container.");
            List<AssetPathFallbackEntry> entries = new List<AssetPathFallbackEntry>();
            Dictionary<string, bool> availabilityByPath = new Dictionary<string, bool>(StringComparer.Ordinal);
            string previous = null;
            foreach (XmlNode n in root.FirstChild.ChildNodes)
            {
                XmlElement e = n as XmlElement;
                if (e == null || e.Name != "entry" || e.NamespaceURI.Length != 0 || e.Attributes.Count != 4 || e.HasChildNodes) throw new FormatException("Invalid entry.");
                string tag = e.GetAttribute("tag"), path = e.GetAttribute("path"), countText = e.GetAttribute("count"), availableText = e.GetAttribute("available");
                int count;
                if (!AssetPathFallbackRegistryModel.IsTag(tag) || !AssetPathFallbackRegistryModel.IsSafePath(path) || !Int32.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out count) || count <= 0 || count.ToString(CultureInfo.InvariantCulture) != countText || (availableText != "true" && availableText != "false")) throw new FormatException("Invalid entry fields.");
                string key = tag + "\n" + path;
                if (previous != null && StringComparer.Ordinal.Compare(previous, key) >= 0) throw new FormatException("Entries must be unique and ordered.");
                if (path == AssetPathFallbackRegistryModel.CoreFallback && availableText != "true") throw new FormatException("Core fallback unavailable.");
                bool available = availableText == "true", prior;
                if (availabilityByPath.TryGetValue(path, out prior) && prior != available) throw new FormatException("Conflicting availability for path.");
                availabilityByPath[path] = available;
                previous = key;
                entries.Add(new AssetPathFallbackEntry(tag, path, count, available));
            }
            AssetPathFallbackRegistryModel registry = new AssetPathFallbackRegistryModel(entries);
            if (digest != Digest(registry) || xml != Serialize(registry)) throw new FormatException("Registry digest or canonical representation mismatch.");
            return registry;
        }
    }
}
