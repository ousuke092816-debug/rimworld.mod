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
    public enum LanguagePluralRule { Other, English, French, Slavic }

    public sealed class LanguageFallbackEntry
    {
        public string Language { get; private set; }
        public LanguagePluralRule Rule { get; private set; }
        public LanguageFallbackEntry(string language, LanguagePluralRule rule)
        {
            LanguageFallbackAndPluralizationModel.ValidateLanguage(language);
            if (!Enum.IsDefined(typeof(LanguagePluralRule), rule)) throw new ArgumentOutOfRangeException("rule");
            Language = language;
            Rule = rule;
        }
    }

    public sealed class LanguageFallbackAndPluralizationModel
    {
        private readonly ReadOnlyCollection<LanguageFallbackEntry> entries;
        public ReadOnlyCollection<LanguageFallbackEntry> Entries { get { return entries; } }
        public string Dlc { get; private set; }

        public LanguageFallbackAndPluralizationModel(string dlc, IEnumerable<LanguageFallbackEntry> chain)
        {
            if (dlc == null) throw new ArgumentNullException("dlc");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
            if (chain == null) throw new ArgumentNullException("chain");
            List<LanguageFallbackEntry> copy = new List<LanguageFallbackEntry>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (LanguageFallbackEntry entry in chain)
            {
                if (entry == null) throw new ArgumentException("Null entry.", "chain");
                if (!seen.Add(entry.Language)) throw new ArgumentException("Duplicate language.", "chain");
                copy.Add(new LanguageFallbackEntry(entry.Language, entry.Rule));
                if (copy.Count > 128) throw new ArgumentOutOfRangeException("chain");
            }
            if (copy.Count == 0) throw new ArgumentException("Empty chain.", "chain");
            Dlc = dlc;
            entries = copy.AsReadOnly();
        }

        internal static void ValidateLanguage(string language)
        {
            if (language == null) throw new ArgumentNullException("language");
            if (language.Length < 2 || language.Length > 35) throw new ArgumentException("Invalid language tag.", "language");
            string[] parts = language.Split('-');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0 || parts[i].Length > 8 || (i == 0 && parts[i].Length < 2)) throw new ArgumentException("Invalid language tag.", "language");
                foreach (char c in parts[i])
                    if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (i > 0 && c >= '0' && c <= '9'))) throw new ArgumentException("Invalid language tag.", "language");
            }
        }

        public string Resolve(IDictionary<string, string> translations)
        {
            if (translations == null) throw new ArgumentNullException("translations");
            Dictionary<string, string> checkedValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, string> pair in translations)
            {
                ValidateLanguage(pair.Key);
                if (String.IsNullOrWhiteSpace(pair.Value)) throw new ArgumentException("Empty translation.", "translations");
                if (checkedValues.ContainsKey(pair.Key)) throw new ArgumentException("Duplicate language.", "translations");
                checkedValues.Add(pair.Key, pair.Value);
            }
            foreach (LanguageFallbackEntry entry in entries)
            {
                string value;
                if (checkedValues.TryGetValue(entry.Language, out value)) return value;
            }
            return null;
        }

        public string PluralCategory(string language, long count)
        {
            ValidateLanguage(language);
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            foreach (LanguageFallbackEntry entry in entries)
            {
                if (!String.Equals(entry.Language, language, StringComparison.OrdinalIgnoreCase)) continue;
                switch (entry.Rule)
                {
                    case LanguagePluralRule.English: return count == 1 ? "one" : "other";
                    case LanguagePluralRule.French: return count == 0 || count == 1 ? "one" : "other";
                    case LanguagePluralRule.Slavic:
                        long last = count % 10, lastTwo = count % 100;
                        if (last == 1 && lastTwo != 11) return "one";
                        if (last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14)) return "few";
                        return "many";
                    default: return "other";
                }
            }
            throw new ArgumentException("Language is not in the chain.", "language");
        }

        // Values are inserted literally and are never interpreted as templates.
        // Templates use {name}, with doubled braces for literal braces.
        public static string Format(string template, IDictionary<string, string> values)
        {
            if (template == null) throw new ArgumentNullException("template");
            if (values == null) throw new ArgumentNullException("values");
            Dictionary<string, string> safe = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in values)
            {
                ValidateName(pair.Key);
                if (pair.Value == null) throw new ArgumentException("Null placeholder value.", "values");
                if (safe.ContainsKey(pair.Key)) throw new ArgumentException("Duplicate placeholder.", "values");
                safe.Add(pair.Key, pair.Value);
            }
            StringBuilder result = new StringBuilder();
            for (int i = 0; i < template.Length; i++)
            {
                char c = template[i];
                if (c == '{' && i + 1 < template.Length && template[i + 1] == '{') { result.Append('{'); i++; }
                else if (c == '}' && i + 1 < template.Length && template[i + 1] == '}') { result.Append('}'); i++; }
                else if (c == '{')
                {
                    int end = template.IndexOf('}', i + 1);
                    if (end < 0) throw new FormatException("Unclosed placeholder.");
                    string name = template.Substring(i + 1, end - i - 1);
                    try { ValidateName(name); } catch (ArgumentException ex) { throw new FormatException("Invalid placeholder.", ex); }
                    string value;
                    if (!safe.TryGetValue(name, out value)) throw new FormatException("Missing placeholder value.");
                    result.Append(value); i = end;
                }
                else if (c == '}') throw new FormatException("Unmatched closing brace.");
                else result.Append(c);
            }
            return result.ToString();
        }

        private static void ValidateName(string name)
        {
            if (String.IsNullOrEmpty(name) || name.Length > 64) throw new ArgumentException("Invalid placeholder name.");
            foreach (char c in name) if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_')) throw new ArgumentException("Invalid placeholder name.");
        }

        public string ToXml()
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("languageFallback");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("dlc", Dlc);
                foreach (LanguageFallbackEntry entry in entries)
                {
                    writer.WriteStartElement("language");
                    writer.WriteAttributeString("tag", entry.Language);
                    writer.WriteAttributeString("rule", entry.Rule.ToString());
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        public string Sha256()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(ToXml()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public static LanguageFallbackAndPluralizationModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 100000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "languageFallback" || root.Attributes.Count != 2 || root.GetAttribute("version") != "1" || !root.HasAttribute("dlc")) throw new FormatException("Invalid root.");
            List<LanguageFallbackEntry> chain = new List<LanguageFallbackEntry>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "language" || element.Attributes.Count != 2 || !element.HasAttribute("tag") || !element.HasAttribute("rule") || element.HasChildNodes) throw new FormatException("Invalid language element.");
                LanguagePluralRule rule;
                if (!Enum.TryParse<LanguagePluralRule>(element.GetAttribute("rule"), false, out rule) || !Enum.IsDefined(typeof(LanguagePluralRule), rule) || rule.ToString() != element.GetAttribute("rule")) throw new FormatException("Invalid plural rule.");
                chain.Add(new LanguageFallbackEntry(element.GetAttribute("tag"), rule));
            }
            return new LanguageFallbackAndPluralizationModel(root.GetAttribute("dlc"), chain);
        }
    }
}
