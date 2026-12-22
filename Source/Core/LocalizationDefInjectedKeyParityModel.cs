using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class LocalizationParityEntry
    {
        public string Dlc { get; private set; }
        public string Key { get; private set; }
        public string Text { get; private set; }
        public LocalizationParityEntry(string dlc, string key, string text)
        {
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
            ValidateString(key, "key");
            ValidateString(text, "text");
            Dlc = dlc; Key = key; Text = text;
        }
        internal static void ValidateString(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 65536 || String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Invalid text length or whitespace.", name);
            XmlConvert.VerifyXmlChars(value);
        }
    }

    public sealed class LocalizationDefInjectedKeyParityModel
    {
        private readonly ReadOnlyCollection<LocalizationParityEntry> english;
        private readonly ReadOnlyCollection<LocalizationParityEntry> japanese;
        public IList<LocalizationParityEntry> English { get { return english; } }
        public IList<LocalizationParityEntry> Japanese { get { return japanese; } }
        public string ForbiddenCharacters { get; private set; }
        public IList<string> MissingKeys { get; private set; }
        public IList<string> OrphanKeys { get; private set; }
        public IList<string> SimplifiedKeys { get; private set; }
        public bool IsValid { get { return MissingKeys.Count == 0 && OrphanKeys.Count == 0 && SimplifiedKeys.Count == 0; } }

        public LocalizationDefInjectedKeyParityModel(IEnumerable<LocalizationParityEntry> source, IEnumerable<LocalizationParityEntry> translation, string forbiddenCharacters)
        {
            LocalizationParityEntry.ValidateString(forbiddenCharacters, "forbiddenCharacters");
            HashSet<char> characters = new HashSet<char>();
            foreach (char c in forbiddenCharacters) if (Char.IsSurrogate(c) || !characters.Add(c)) throw new ArgumentException("Invalid or duplicate forbidden character.", "forbiddenCharacters");
            ForbiddenCharacters = forbiddenCharacters;
            english = Copy(source, "source"); japanese = Copy(translation, "translation");
            Dictionary<string, LocalizationParityEntry> originals = Index(english);
            Dictionary<string, LocalizationParityEntry> translated = Index(japanese);
            List<string> missing = new List<string>(); List<string> orphan = new List<string>(); List<string> simplified = new List<string>();
            foreach (KeyValuePair<string, LocalizationParityEntry> entry in originals) if (!translated.ContainsKey(entry.Key)) missing.Add(entry.Key);
            foreach (KeyValuePair<string, LocalizationParityEntry> entry in translated)
            {
                if (!originals.ContainsKey(entry.Key)) orphan.Add(entry.Key);
                if (entry.Value.Text.IndexOfAny(forbiddenCharacters.ToCharArray()) >= 0) simplified.Add(entry.Key);
            }
            missing.Sort(StringComparer.Ordinal); orphan.Sort(StringComparer.Ordinal); simplified.Sort(StringComparer.Ordinal);
            MissingKeys = missing.AsReadOnly(); OrphanKeys = orphan.AsReadOnly(); SimplifiedKeys = simplified.AsReadOnly();
        }
        private static string Identity(LocalizationParityEntry entry) { return entry.Dlc + ":" + entry.Key; }
        private static ReadOnlyCollection<LocalizationParityEntry> Copy(IEnumerable<LocalizationParityEntry> values, string name)
        {
            if (values == null) throw new ArgumentNullException(name);
            List<LocalizationParityEntry> list = new List<LocalizationParityEntry>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (LocalizationParityEntry entry in values)
            {
                if (entry == null || !keys.Add(Identity(entry))) throw new ArgumentException("Null or duplicate entry.", name);
                if (list.Count >= 100000) throw new ArgumentOutOfRangeException(name);
                list.Add(entry);
            }
            if (list.Count == 0) throw new ArgumentException("Empty collection.", name);
            list.Sort(delegate(LocalizationParityEntry a, LocalizationParityEntry b) { return StringComparer.Ordinal.Compare(Identity(a), Identity(b)); });
            return list.AsReadOnly();
        }
        private static Dictionary<string, LocalizationParityEntry> Index(IEnumerable<LocalizationParityEntry> entries)
        {
            Dictionary<string, LocalizationParityEntry> result = new Dictionary<string, LocalizationParityEntry>(StringComparer.Ordinal);
            foreach (LocalizationParityEntry entry in entries) result.Add(Identity(entry), entry);
            return result;
        }
        private string Payload()
        {
            StringBuilder builder = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(builder, settings))
            {
                writer.WriteStartElement("parity"); writer.WriteAttributeString("forbidden", ForbiddenCharacters);
                WriteEntries(writer, "english", english); WriteEntries(writer, "japanese", japanese);
                writer.WriteEndElement();
            }
            return builder.ToString();
        }
        private static void WriteEntries(XmlWriter writer, string name, IEnumerable<LocalizationParityEntry> entries)
        {
            writer.WriteStartElement(name);
            foreach (LocalizationParityEntry entry in entries)
            {
                writer.WriteStartElement("entry"); writer.WriteAttributeString("dlc", entry.Dlc); writer.WriteAttributeString("key", entry.Key); writer.WriteString(entry.Text); writer.WriteEndElement();
            }
            writer.WriteEndElement();
        }
        public string Digest
        {
            get
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                    StringBuilder result = new StringBuilder(); foreach (byte b in hash) result.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest + "\">" + Payload() + "</snapshot>"; }
        public static LocalizationDefInjectedKeyParityModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 20000000) throw new ArgumentOutOfRangeException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 20000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement payload = root.FirstChild as XmlElement;
            if (payload == null || payload.Name != "parity" || payload.Attributes.Count != 1 || !payload.HasAttribute("forbidden") || payload.ChildNodes.Count != 2) throw new FormatException("Invalid payload.");
            LocalizationDefInjectedKeyParityModel model = new LocalizationDefInjectedKeyParityModel(ReadEntries(payload.ChildNodes[0], "english"), ReadEntries(payload.ChildNodes[1], "japanese"), payload.GetAttribute("forbidden"));
            if (!String.Equals(model.ToXml(), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
        private static IList<LocalizationParityEntry> ReadEntries(XmlNode node, string name)
        {
            XmlElement container = node as XmlElement;
            if (container == null || container.Name != name || container.Attributes.Count != 0) throw new FormatException("Invalid collection.");
            List<LocalizationParityEntry> entries = new List<LocalizationParityEntry>();
            foreach (XmlNode child in container.ChildNodes)
            {
                XmlElement element = child as XmlElement;
                if (element == null || element.Name != "entry" || element.Attributes.Count != 2 || !element.HasAttribute("dlc") || !element.HasAttribute("key") || element.ChildNodes.Count != 1 || element.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid entry.");
                entries.Add(new LocalizationParityEntry(element.GetAttribute("dlc"), element.GetAttribute("key"), element.InnerText));
            }
            return entries;
        }
    }
}
