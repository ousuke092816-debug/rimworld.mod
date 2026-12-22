using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // This model checks declared locales, not the language of arbitrary prose.
    public sealed class CanonicalLocalizationTermLockModel
    {
        private static readonly string[] Japanese = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標", "還元群", "継承圏", "リラ・継ぎ手", "この星の家" };
        private static readonly string[] English = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Reduction Swarm", "Inheritance Sphere", "Lira, the Inheritor", "Home on This World" };
        private readonly ReadOnlyCollection<LocalizationLockEntry> entries;

        public ReadOnlyCollection<LocalizationLockEntry> Entries { get { return entries; } }

        public static void ValidateLocale(string locale)
        {
            if (locale == null) throw new ArgumentNullException("locale");
            if (locale != "Japanese" && locale != "English") throw new ArgumentException("Unsupported locale.", "locale");
        }

        public CanonicalLocalizationTermLockModel(IEnumerable<LocalizationLockEntry> values)
        {
            if (values == null) throw new ArgumentNullException("values");
            List<LocalizationLockEntry> copy = new List<LocalizationLockEntry>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (LocalizationLockEntry entry in values)
            {
                if (entry == null) throw new ArgumentException("Null entry.", "values");
                if (!ids.Add(entry.Id)) throw new ArgumentException("Duplicate entry ID.", "values");
                copy.Add(entry);
                if (copy.Count > 10000) throw new ArgumentOutOfRangeException("values");
            }
            if (copy.Count == 0) throw new ArgumentException("Empty entries.", "values");
            copy.Sort(delegate(LocalizationLockEntry a, LocalizationLockEntry b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            entries = copy.AsReadOnly();
        }

        public static void ValidateCanonicalTerm(int index, string japanese, string english)
        {
            if (index < 0 || index >= Japanese.Length) throw new ArgumentOutOfRangeException("index");
            if (!String.Equals(japanese, Japanese[index], StringComparison.Ordinal) || !String.Equals(english, English[index], StringComparison.Ordinal))
                throw new ArgumentException("Canonical term mismatch.");
        }

        public string ToXml()
        {
            string payload = WritePayload();
            return "<LocalizationLock digest=\"" + Digest(payload) + "\">" + payload + "</LocalizationLock>";
        }

        private string WritePayload()
        {
            StringBuilder result = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.ConformanceLevel = ConformanceLevel.Fragment;
            settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(result, settings))
            {
                foreach (LocalizationLockEntry entry in entries)
                {
                    writer.WriteStartElement("Entry");
                    writer.WriteAttributeString("id", entry.Id);
                    writer.WriteAttributeString("dlc", entry.Dlc);
                    writer.WriteAttributeString("term", entry.TermIndex.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    writer.WriteElementString("Japanese", entry.Japanese);
                    writer.WriteElementString("English", entry.English);
                    writer.WriteEndElement();
                }
            }
            return result.ToString();
        }

        private static string Digest(string payload)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
                StringBuilder result = new StringBuilder(64);
                foreach (byte value in bytes) result.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public static CanonicalLocalizationTermLockModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            if (xml.Length > 10000000) throw new ArgumentOutOfRangeException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "LocalizationLock" || root.Attributes.Count != 1 || !root.HasAttribute("digest")) throw new FormatException("Invalid root.");
            List<LocalizationLockEntry> values = new List<LocalizationLockEntry>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != "Entry" || item.Attributes.Count != 3 || !item.HasAttribute("id") || !item.HasAttribute("dlc") || !item.HasAttribute("term") || item.ChildNodes.Count != 2) throw new FormatException("Invalid entry.");
                XmlElement ja = item.ChildNodes[0] as XmlElement;
                XmlElement en = item.ChildNodes[1] as XmlElement;
                if (ja == null || en == null || ja.Name != "Japanese" || en.Name != "English" || ja.Attributes.Count != 0 || en.Attributes.Count != 0 || ja.ChildNodes.Count != 1 || en.ChildNodes.Count != 1 || ja.FirstChild.NodeType != XmlNodeType.Text || en.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid text.");
                int index;
                if (!Int32.TryParse(item.GetAttribute("term"), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out index)) throw new FormatException("Invalid term index.");
                values.Add(new LocalizationLockEntry(item.GetAttribute("id"), item.GetAttribute("dlc"), index, ja.InnerText, en.InnerText));
            }
            CanonicalLocalizationTermLockModel model = new CanonicalLocalizationTermLockModel(values);
            if (!String.Equals(model.ToXml(), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
    }

    public sealed class LocalizationLockEntry
    {
        public string Id { get; private set; }
        public string Dlc { get; private set; }
        public int TermIndex { get; private set; }
        public string Japanese { get; private set; }
        public string English { get; private set; }

        public LocalizationLockEntry(string id, string dlc, int termIndex, string japanese, string english)
        {
            if (id == null || dlc == null || japanese == null || english == null) throw new ArgumentNullException("entry");
            if (id.Length == 0 || id.Length > 128) throw new ArgumentException("Invalid ID.", "id");
            foreach (char c in id) if (!IsLetter(c) && !IsDigit(c) && c != '_' && c != '.' && c != '-') throw new ArgumentException("Invalid ID.", "id");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
            if (japanese.Length == 0 || english.Length == 0 || japanese.Length > 4096 || english.Length > 4096 || String.IsNullOrWhiteSpace(japanese) || String.IsNullOrWhiteSpace(english)) throw new ArgumentException("Invalid text.");
            XmlConvert.VerifyXmlChars(japanese);
            XmlConvert.VerifyXmlChars(english);
            if (termIndex < 0 || termIndex > 9) throw new ArgumentOutOfRangeException("termIndex");
            // The term itself is locked; optional format tokens follow it, separated by a space.
            string jaTerm = StripTokens(japanese);
            string enTerm = StripTokens(english);
            CanonicalLocalizationTermLockModel.ValidateCanonicalTerm(termIndex, jaTerm, enTerm);
            List<string> jaTokens = Tokens(japanese);
            List<string> enTokens = Tokens(english);
            if (jaTokens.Count != enTokens.Count) throw new ArgumentException("Format token mismatch.");
            for (int i = 0; i < jaTokens.Count; i++) if (jaTokens[i] != enTokens[i]) throw new ArgumentException("Format token mismatch.");
            Id = id; Dlc = dlc; TermIndex = termIndex; Japanese = japanese; English = english;
        }

        private static string StripTokens(string value)
        {
            StringBuilder result = new StringBuilder();
            Parse(value, result);
            return result.ToString().Trim();
        }

        private static List<string> Tokens(string value)
        {
            List<string> tokens = Parse(value, null);
            tokens.Sort(StringComparer.Ordinal);
            return tokens;
        }

        private static bool IsLetter(char c) { return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'); }
        private static bool IsDigit(char c) { return c >= '0' && c <= '9'; }
        private static List<string> Parse(string value, StringBuilder text)
        {
            List<string> tokens = new List<string>();
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '}') throw new ArgumentException("Invalid token.");
                if (c != '{') { if (text != null) text.Append(c); continue; }
                int end = value.IndexOf('}', i + 1);
                if (end <= i + 1) throw new ArgumentException("Invalid token.");
                string name = value.Substring(i + 1, end - i - 1);
                bool numeric = IsDigit(name[0]);
                if (!numeric && !IsLetter(name[0]) && name[0] != '_') throw new ArgumentException("Invalid token.");
                foreach (char part in name) if (numeric ? !IsDigit(part) : !IsLetter(part) && !IsDigit(part) && part != '_') throw new ArgumentException("Invalid token.");
                tokens.Add(value.Substring(i, end - i + 1));
                i = end;
            }
            return tokens;
        }
    }
}
