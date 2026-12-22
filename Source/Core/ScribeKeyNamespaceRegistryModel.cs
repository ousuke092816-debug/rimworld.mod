using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Scope identifies the actual Scribe node, not merely a controller type.
    public sealed class ScribeKeyNamespaceEntry
    {
        public string Scope { get; private set; }
        public string Controller { get; private set; }
        public string Namespace { get; private set; }
        public string Key { get; private set; }
        public string Dlc { get; private set; }

        public ScribeKeyNamespaceEntry(string scope, string controller, string keyNamespace, string key, string dlc)
        {
            Scope = ValidateName(scope, "scope");
            Controller = ValidateName(controller, "controller");
            Namespace = ValidateName(keyNamespace, "keyNamespace");
            Key = ValidateName(key, "key");
            if (dlc != null && dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                throw new ArgumentException("Unsupported DLC.", "dlc");
            Dlc = dlc;
        }

        private static string ValidateName(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.Length == 0 || value.Length > 256) throw new ArgumentOutOfRangeException(parameter);
            try { XmlConvert.VerifyNCName(value); }
            catch (XmlException e) { throw new ArgumentException("Expected an XML name without a prefix.", parameter, e); }
            return value;
        }
    }

    public sealed class ScribeKeyNamespaceRegistryModel
    {
        private readonly ReadOnlyCollection<ScribeKeyNamespaceEntry> entries;
        public ReadOnlyCollection<ScribeKeyNamespaceEntry> Entries { get { return entries; } }

        public ScribeKeyNamespaceRegistryModel(IEnumerable<ScribeKeyNamespaceEntry> source)
        {
            if (source == null) throw new ArgumentNullException("source");
            List<ScribeKeyNamespaceEntry> list = new List<ScribeKeyNamespaceEntry>();
            Dictionary<string, string> owners = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, HashSet<string>> keys = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (ScribeKeyNamespaceEntry entry in source)
            {
                if (entry == null) throw new ArgumentException("Null entry.", "source");
                if (list.Count == 100000) throw new ArgumentOutOfRangeException("source");
                string owner;
                if (owners.TryGetValue(entry.Namespace, out owner) && owner != entry.Controller)
                    throw new ArgumentException("Namespace belongs to another controller.", "source");
                owners[entry.Namespace] = entry.Controller;
                HashSet<string> scopeKeys;
                if (!keys.TryGetValue(entry.Scope, out scopeKeys))
                {
                    scopeKeys = new HashSet<string>(StringComparer.Ordinal);
                    keys.Add(entry.Scope, scopeKeys);
                }
                if (!scopeKeys.Add(entry.Key)) throw new ArgumentException("Duplicate key in scope.", "source");
                list.Add(entry);
            }
            list.Sort(CompareEntries);
            entries = list.AsReadOnly();
        }

        private static int CompareEntries(ScribeKeyNamespaceEntry a, ScribeKeyNamespaceEntry b)
        {
            int result = StringComparer.Ordinal.Compare(a.Scope, b.Scope);
            if (result == 0) result = StringComparer.Ordinal.Compare(a.Key, b.Key);
            return result;
        }

        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("registry");
                writer.WriteAttributeString("version", "1");
                foreach (ScribeKeyNamespaceEntry entry in entries)
                {
                    writer.WriteStartElement("entry");
                    writer.WriteAttributeString("scope", entry.Scope);
                    writer.WriteAttributeString("controller", entry.Controller);
                    writer.WriteAttributeString("namespace", entry.Namespace);
                    writer.WriteAttributeString("key", entry.Key);
                    if (entry.Dlc != null) writer.WriteAttributeString("dlc", entry.Dlc);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }

        public string Digest
        {
            get
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                    StringBuilder text = new StringBuilder(64);
                    foreach (byte b in hash) text.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                    return text.ToString();
                }
            }
        }

        public string ToXml()
        {
            string payload = Payload();
            return "<snapshot digest=\"" + Digest + "\">" + payload + "</snapshot>";
        }

        public static ScribeKeyNamespaceRegistryModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 50000000;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest")) throw new FormatException("Invalid snapshot.");
            XmlElement registry = SingleElement(root);
            if (registry.Name != "registry" || registry.Attributes.Count != 1 || registry.GetAttribute("version") != "1") throw new FormatException("Invalid registry.");
            List<ScribeKeyNamespaceEntry> list = new List<ScribeKeyNamespaceEntry>();
            foreach (XmlNode node in registry.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != "entry" || item.HasChildNodes || (item.Attributes.Count != 4 && item.Attributes.Count != 5) || !item.HasAttribute("scope") || !item.HasAttribute("controller") || !item.HasAttribute("namespace") || !item.HasAttribute("key") || (item.Attributes.Count == 5 && !item.HasAttribute("dlc"))) throw new FormatException("Invalid entry.");
                list.Add(new ScribeKeyNamespaceEntry(item.GetAttribute("scope"), item.GetAttribute("controller"), item.GetAttribute("namespace"), item.GetAttribute("key"), item.HasAttribute("dlc") ? item.GetAttribute("dlc") : null));
                if (list.Count > 100000) throw new FormatException("Too many entries.");
            }
            ScribeKeyNamespaceRegistryModel model = new ScribeKeyNamespaceRegistryModel(list);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }

        private static XmlElement SingleElement(XmlElement parent)
        {
            if (parent.ChildNodes.Count != 1 || !(parent.FirstChild is XmlElement)) throw new FormatException("Expected one element.");
            return (XmlElement)parent.FirstChild;
        }
    }
}
