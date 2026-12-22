using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class ZeroDlcCapability
    {
        private readonly ReadOnlyCollection<string> required;
        public string Id { get; private set; }
        public string EnabledMessage { get; private set; }
        public string FallbackMessage { get; private set; }
        public IList<string> RequiredDlc { get { return required; } }

        public ZeroDlcCapability(string id, IEnumerable<string> requiredDlc, string enabledMessage, string fallbackMessage)
        {
            Id = ZeroDlcFallbackCapabilityModel.CheckText(id, "id");
            EnabledMessage = ZeroDlcFallbackCapabilityModel.CheckText(enabledMessage, "enabledMessage");
            FallbackMessage = ZeroDlcFallbackCapabilityModel.CheckText(fallbackMessage, "fallbackMessage");
            required = new ReadOnlyCollection<string>(ZeroDlcFallbackCapabilityModel.CopyDlc(requiredDlc));
        }
    }

    public sealed class ZeroDlcCapabilityResult
    {
        public string Id { get; private set; }
        public bool Enabled { get; private set; }
        public string Message { get; private set; }
        public IList<string> MissingDlc { get; private set; }
        internal ZeroDlcCapabilityResult(ZeroDlcCapability capability, List<string> missing)
        {
            Id = capability.Id;
            Enabled = missing.Count == 0;
            Message = Enabled ? capability.EnabledMessage : capability.FallbackMessage;
            MissingDlc = new ReadOnlyCollection<string>(missing);
        }
    }

    public sealed class ZeroDlcFallbackCapabilityModel
    {
        private readonly ReadOnlyCollection<string> installed;
        private readonly ReadOnlyCollection<ZeroDlcCapability> capabilities;
        public IList<string> InstalledDlc { get { return installed; } }
        public IList<ZeroDlcCapability> Capabilities { get { return capabilities; } }

        public ZeroDlcFallbackCapabilityModel(IEnumerable<string> installedDlc, IEnumerable<ZeroDlcCapability> entries)
        {
            installed = new ReadOnlyCollection<string>(CopyDlc(installedDlc));
            if (entries == null) throw new ArgumentNullException("entries");
            List<ZeroDlcCapability> copy = new List<ZeroDlcCapability>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ZeroDlcCapability entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null capability.", "entries");
                if (!ids.Add(entry.Id)) throw new ArgumentException("Duplicate capability.", "entries");
                if (copy.Count >= 10000) throw new ArgumentOutOfRangeException("entries");
                copy.Add(entry);
            }
            copy.Sort(delegate(ZeroDlcCapability a, ZeroDlcCapability b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            capabilities = new ReadOnlyCollection<ZeroDlcCapability>(copy);
        }

        internal static string CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 4096 || String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Invalid text.", name);
            XmlConvert.VerifyXmlChars(value);
            return value;
        }
        internal static List<string> CopyDlc(IEnumerable<string> values)
        {
            if (values == null) throw new ArgumentNullException("values");
            List<string> result = new List<string>();
            foreach (string value in values)
            {
                CheckText(value, "dlc");
                if (value != "Royalty" && value != "Ideology" && value != "Biotech" && value != "Odyssey") throw new ArgumentException("Unsupported DLC.", "values");
                if (result.Contains(value)) throw new ArgumentException("Duplicate DLC.", "values");
                result.Add(value);
            }
            result.Sort(StringComparer.Ordinal);
            return result;
        }
        public ZeroDlcCapabilityResult Resolve(string id)
        {
            CheckText(id, "id");
            foreach (ZeroDlcCapability entry in capabilities)
            {
                if (entry.Id != id) continue;
                List<string> missing = new List<string>();
                foreach (string dlc in entry.RequiredDlc) if (!installed.Contains(dlc)) missing.Add(dlc);
                return new ZeroDlcCapabilityResult(entry, missing);
            }
            throw new ArgumentException("Unknown capability.", "id");
        }
        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("fallback");
                writer.WriteAttributeString("version", "1");
                writer.WriteStartElement("installed");
                foreach (string dlc in installed) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                writer.WriteEndElement();
                writer.WriteStartElement("capabilities");
                foreach (ZeroDlcCapability entry in capabilities)
                {
                    writer.WriteStartElement("capability");
                    writer.WriteAttributeString("id", entry.Id);
                    writer.WriteAttributeString("enabled", entry.EnabledMessage);
                    writer.WriteAttributeString("fallback", entry.FallbackMessage);
                    foreach (string dlc in entry.RequiredDlc) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
                writer.WriteEndElement();
            }
            return text.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string ToXml()
        {
            return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }
        private static void Element(XmlElement element, string name, params string[] attributes)
        {
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0 || element.Attributes.Count != attributes.Length) throw new FormatException("Invalid element: " + name);
            foreach (string attribute in attributes) if (!element.HasAttribute(attribute)) throw new FormatException("Missing attribute: " + attribute);
        }
        private static List<XmlElement> Children(XmlElement parent)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) throw new FormatException("Unexpected XML content.");
                result.Add(element);
            }
            return result;
        }
        private static List<string> ReadDlc(XmlElement parent)
        {
            List<string> result = new List<string>();
            foreach (XmlElement item in Children(parent))
            {
                Element(item, "dlc", "name");
                if (Children(item).Count != 0) throw new FormatException("Unexpected DLC content.");
                result.Add(item.GetAttribute("name"));
            }
            return result;
        }
        public static ZeroDlcFallbackCapabilityModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 10000000) throw new ArgumentOutOfRangeException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.IgnoreWhitespace = true;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            Element(root, "snapshot", "digest");
            List<XmlElement> outer = Children(root);
            if (outer.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement payload = outer[0];
            Element(payload, "fallback", "version");
            if (payload.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<XmlElement> sections = Children(payload);
            if (sections.Count != 2) throw new FormatException("Invalid sections.");
            Element(sections[0], "installed");
            Element(sections[1], "capabilities");
            List<ZeroDlcCapability> entries = new List<ZeroDlcCapability>();
            foreach (XmlElement item in Children(sections[1]))
            {
                Element(item, "capability", "id", "enabled", "fallback");
                entries.Add(new ZeroDlcCapability(item.GetAttribute("id"), ReadDlc(item), item.GetAttribute("enabled"), item.GetAttribute("fallback")));
            }
            ZeroDlcFallbackCapabilityModel model = new ZeroDlcFallbackCapabilityModel(ReadDlc(sections[0]), entries);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
