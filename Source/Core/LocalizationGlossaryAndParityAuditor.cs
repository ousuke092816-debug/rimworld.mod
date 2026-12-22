using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class LocalizationAuditIssue
    {
        public string Code { get; private set; }
        public string Language { get; private set; }
        public string Key { get; private set; }
        public string Detail { get; private set; }
        public bool IsWarning { get; private set; }

        internal LocalizationAuditIssue(string code, string language, string key, string detail, bool warning)
        { Code = code; Language = language; Key = key; Detail = detail; IsWarning = warning; }
    }

    public sealed class LocalizationAuditReport
    {
        private readonly ReadOnlyCollection<LocalizationAuditIssue> issues;
        public IList<LocalizationAuditIssue> Issues { get { return issues; } }
        public bool Passed { get { foreach (LocalizationAuditIssue issue in issues) if (!issue.IsWarning) return false; return true; } }
        internal LocalizationAuditReport(List<LocalizationAuditIssue> items)
        {
            items.Sort(delegate(LocalizationAuditIssue a, LocalizationAuditIssue b) {
                int c = StringComparer.Ordinal.Compare(a.Language, b.Language);
                if (c == 0) c = StringComparer.Ordinal.Compare(a.Key, b.Key);
                if (c == 0) c = StringComparer.Ordinal.Compare(a.Code, b.Code);
                if (c == 0) c = StringComparer.Ordinal.Compare(a.Detail, b.Detail);
                if (c == 0) c = a.IsWarning.CompareTo(b.IsWarning);
                return c;
            });
            issues = new ReadOnlyCollection<LocalizationAuditIssue>(items);
        }
    }

    public static class LocalizationGlossaryAndParityAuditor
    {
        private static readonly string[] English = { "Inheritance Sphere", "Reduction Swarm", "Delegated" };
        private static readonly string[] Japanese = { "継承圏", "還元群", "委任" };

        public static LocalizationAuditReport Audit(string englishXml, string japaneseXml)
        { return Audit(englishXml, japaneseXml, 40); }

        // Narrow controls are keys ending in Button or Header, case-insensitively.
        // The limit counts Unicode scalar values on each rendered line, excluding markup.
        public static LocalizationAuditReport Audit(string englishXml, string japaneseXml, int narrowLineLimit)
        {
            if (englishXml == null) throw new ArgumentNullException("englishXml");
            if (japaneseXml == null) throw new ArgumentNullException("japaneseXml");
            if (narrowLineLimit < 1) throw new ArgumentOutOfRangeException("narrowLineLimit");
            List<LocalizationAuditIssue> issues = new List<LocalizationAuditIssue>();
            Dictionary<string, string> en = ReadLanguage(englishXml, "EN", issues);
            Dictionary<string, string> ja = ReadLanguage(japaneseXml, "JA", issues);
            if (en != null) foreach (KeyValuePair<string, string> item in en) Inspect(item.Key, item.Value, "EN", narrowLineLimit, issues);
            if (ja != null) foreach (KeyValuePair<string, string> item in ja) Inspect(item.Key, item.Value, "JA", narrowLineLimit, issues);
            if (en != null && ja != null)
            {
                foreach (KeyValuePair<string, string> item in en)
                {
                    string translated;
                    if (!ja.TryGetValue(item.Key, out translated)) { Add(issues, "MissingKey", "JA", item.Key, "Key exists only in EN.", false); continue; }
                    Dictionary<string, int> a = Placeholders(item.Value, null, null, null);
                    Dictionary<string, int> b = Placeholders(translated, null, null, null);
                    if (!SameCounts(a, b)) Add(issues, "PlaceholderMismatch", "PAIR", item.Key, "Placeholder indices or occurrence counts differ.", false);
                    for (int i = 0; i < English.Length; i++)
                    {
                        bool hasEn = ContainsEnglish(item.Value, English[i]);
                        bool hasJa = translated.IndexOf(Japanese[i], StringComparison.Ordinal) >= 0;
                        if (hasEn != hasJa) Add(issues, "GlossaryMismatch", "PAIR", item.Key, English[i] + " / " + Japanese[i], false);
                    }
                }
                foreach (string key in ja.Keys) if (!en.ContainsKey(key)) Add(issues, "ExtraKey", "JA", key, "Key exists only in JA.", false);
            }
            return new LocalizationAuditReport(issues);
        }

        private static void Add(List<LocalizationAuditIssue> issues, string code, string lang, string key, string detail, bool warning)
        { issues.Add(new LocalizationAuditIssue(code, lang, key, detail, warning)); }

        private static Dictionary<string, string> ReadLanguage(string xml, string lang, List<LocalizationAuditIssue> issues)
        {
            try
            {
                XmlReaderSettings settings = new XmlReaderSettings();
                settings.DtdProcessing = DtdProcessing.Prohibit;
                settings.XmlResolver = null;
                XmlDocument document = new XmlDocument();
                document.XmlResolver = null;
                using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
                XmlElement root = document.DocumentElement;
                if (root == null || root.Name != "LanguageData" || root.Attributes.Count != 0)
                    throw new XmlException("Expected an unqualified LanguageData root without attributes.");
                Dictionary<string, string> entries = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (XmlNode node in root.ChildNodes)
                {
                    if (node.NodeType == XmlNodeType.Comment || node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                    XmlElement element = node as XmlElement;
                    if (element == null || element.NamespaceURI.Length != 0 || element.Attributes.Count != 0)
                        throw new XmlException("Expected unqualified keyed elements without attributes.");
                    string key = element.Name;
                    StringBuilder value = new StringBuilder();
                    AppendValue(element, value);
                    if (entries.ContainsKey(key)) Add(issues, "DuplicateKey", lang, key, "Key occurs more than once.", false);
                    else entries.Add(key, value.ToString());
                    if (String.IsNullOrWhiteSpace(value.ToString())) Add(issues, "EmptyValue", lang, key, "Translation is empty.", false);
                }
                return entries;
            }
            catch (XmlException ex)
            {
                Add(issues, "InvalidXml", lang, "", "Invalid LanguageData XML at line " + ex.LineNumber.ToString(CultureInfo.InvariantCulture) + ", position " + ex.LinePosition.ToString(CultureInfo.InvariantCulture) + ".", false);
                return null;
            }
        }

        private static void AppendValue(XmlNode parent, StringBuilder value)
        {
            foreach (XmlNode child in parent.ChildNodes)
            {
                if (child.NodeType == XmlNodeType.Text || child.NodeType == XmlNodeType.CDATA || child.NodeType == XmlNodeType.Whitespace || child.NodeType == XmlNodeType.SignificantWhitespace) value.Append(child.Value);
                else
                {
                    XmlElement element = child as XmlElement;
                    if (element == null || element.Name != "b" || element.NamespaceURI.Length != 0 || element.Attributes.Count != 0)
                        throw new XmlException("Only unqualified b elements are permitted inside keyed values; encode other markup as text.");
                    value.Append("<b>"); AppendValue(element, value); value.Append("</b>");
                }
            }
        }

        private static bool ContainsEnglish(string text, string term)
        {
            int start = 0;
            while (start <= text.Length - term.Length)
            {
                int found = text.IndexOf(term, start, StringComparison.OrdinalIgnoreCase);
                if (found < 0) return false;
                int end = found + term.Length;
                if ((found == 0 || !IsAsciiLetter(text[found - 1])) && (end == text.Length || !IsAsciiLetter(text[end]))) return true;
                start = found + 1;
            }
            return false;
        }

        private static bool IsAsciiLetter(char c) { return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'); }

        private static void Inspect(string key, string value, string lang, int limit, List<LocalizationAuditIssue> issues)
        {
            Placeholders(value, issues, lang, key);
            if (ContainsEnglish(value, "Anomaly") || value.IndexOf("アノマリー", StringComparison.Ordinal) >= 0)
                Add(issues, "ForbiddenTerm", lang, key, "Excluded DLC name found in active copy.", false);
            Stack<string> tags = new Stack<string>();
            StringBuilder plain = new StringBuilder();
            for (int p = 0; p < value.Length; p++)
            {
                if (value[p] != '<') { plain.Append(value[p]); continue; }
                int end = value.IndexOf('>', p + 1);
                int nested = value.IndexOf('<', p + 1);
                if (end < 0 || (nested >= 0 && nested < end))
                {
                    string remaining = value.Substring(p);
                    if (remaining.StartsWith("<color", StringComparison.Ordinal) || remaining.StartsWith("</color", StringComparison.Ordinal) || remaining == "<b" || remaining == "</b" || remaining.StartsWith("<b ", StringComparison.Ordinal) || remaining.StartsWith("</b ", StringComparison.Ordinal))
                        Add(issues, "UnbalancedTag", lang, key, "Incomplete rich-text tag.", false);
                    plain.Append(value[p]); continue;
                }
                string t = value.Substring(p, end - p + 1);
                p = end;
                if (t == "<b>") tags.Push("b");
                else if (t.StartsWith("<color=", StringComparison.Ordinal) && t.Length > 8) tags.Push("color");
                else if (t == "</b>" || t == "</color>")
                {
                    string name = t == "</b>" ? "b" : "color";
                    if (tags.Count == 0 || tags.Pop() != name) { Add(issues, "UnbalancedTag", lang, key, "Mismatched rich-text tag.", false); tags.Clear(); }
                }
                else if (t.StartsWith("<color", StringComparison.Ordinal) || t.StartsWith("</color", StringComparison.Ordinal) || t.StartsWith("<b ", StringComparison.Ordinal) || t.StartsWith("</b ", StringComparison.Ordinal) || t.StartsWith("<b/", StringComparison.Ordinal) || t.StartsWith("</b/", StringComparison.Ordinal))
                    Add(issues, "UnbalancedTag", lang, key, "Malformed rich-text tag.", false);
                else plain.Append(t);
            }
            if (tags.Count != 0) Add(issues, "UnbalancedTag", lang, key, "Unclosed rich-text tag.", false);
            string noTags = plain.ToString();
            if (key.EndsWith("Button", StringComparison.OrdinalIgnoreCase) || key.EndsWith("Header", StringComparison.OrdinalIgnoreCase))
            {
                string[] lines = noTags.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                foreach (string line in lines)
                {
                    int length = 0;
                    for (int i = 0; i < line.Length; i++) { if (Char.IsHighSurrogate(line[i]) && i + 1 < line.Length && Char.IsLowSurrogate(line[i + 1])) i++; length++; }
                    if (length > limit) { Add(issues, "LineTooLong", lang, key, "Line exceeds " + limit.ToString(CultureInfo.InvariantCulture) + " characters.", true); break; }
                }
            }
        }

        private static Dictionary<string, int> Placeholders(string value, List<LocalizationAuditIssue> issues, string lang, string key)
        {
            Dictionary<string, int> result = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c != '{' && c != '}') continue;
                if (i + 1 < value.Length && value[i + 1] == c) { i++; continue; }
                int end; string index;
                if (c != '{' || !TryFormatItem(value, i, out end, out index))
                {
                    if (issues != null) Add(issues, "InvalidPlaceholder", lang, key, "Invalid composite format brace at offset " + i.ToString(CultureInfo.InvariantCulture) + ".", false);
                    continue;
                }
                index = index.TrimStart('0');
                if (index.Length == 0) index = "0";
                int count; result.TryGetValue(index, out count); result[index] = count + 1;
                i = end;
            }
            return result;
        }

        private static bool TryFormatItem(string text, int start, out int end, out string index)
        {
            end = start; index = "";
            int p = start + 1, begin = p;
            while (p < text.Length && text[p] >= '0' && text[p] <= '9') p++;
            if (p == begin) return false;
            index = text.Substring(begin, p - begin);
            while (p < text.Length && Char.IsWhiteSpace(text[p])) p++;
            if (p < text.Length && text[p] == ',')
            {
                p++;
                while (p < text.Length && Char.IsWhiteSpace(text[p])) p++;
                if (p < text.Length && (text[p] == '+' || text[p] == '-')) p++;
                begin = p;
                while (p < text.Length && text[p] >= '0' && text[p] <= '9') p++;
                if (p == begin) return false;
            }
            if (p < text.Length && text[p] == ':')
            {
                p++;
                while (p < text.Length && text[p] != '{' && text[p] != '}') p++;
            }
            if (p >= text.Length || text[p] != '}') return false;
            end = p; return true;
        }

        private static bool SameCounts(Dictionary<string, int> a, Dictionary<string, int> b)
        {
            if (a.Count != b.Count) return false;
            foreach (KeyValuePair<string, int> pair in a) { int n; if (!b.TryGetValue(pair.Key, out n) || n != pair.Value) return false; }
            return true;
        }
    }

    public static class LocalizationAuditReportXmlCodec
    {
        public static string Write(LocalizationAuditReport report)
        {
            if (report == null) throw new ArgumentNullException("report");
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("LocalizationAuditReport"); writer.WriteAttributeString("version", "1");
                foreach (LocalizationAuditIssue issue in report.Issues)
                {
                    writer.WriteStartElement("Issue"); writer.WriteAttributeString("code", issue.Code); writer.WriteAttributeString("language", issue.Language);
                    writer.WriteAttributeString("key", issue.Key); writer.WriteAttributeString("severity", issue.IsWarning ? "warning" : "error");
                    writer.WriteString(issue.Detail); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }

        public static LocalizationAuditReport Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "LocalizationAuditReport" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 1 || root.GetAttribute("version") != "1") throw new XmlException("Invalid audit report root.");
            List<LocalizationAuditIssue> issues = new List<LocalizationAuditIssue>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Issue" || element.NamespaceURI.Length != 0 || element.Attributes.Count != 4 || !element.HasAttribute("code") || !element.HasAttribute("language") || !element.HasAttribute("key") || !element.HasAttribute("severity")) throw new XmlException("Invalid audit issue.");
                string severity = element.GetAttribute("severity");
                if ((severity != "error" && severity != "warning") || element.GetAttribute("code").Length == 0 || element.GetAttribute("language").Length == 0) throw new XmlException("Invalid audit issue attributes.");
                foreach (XmlNode child in element.ChildNodes) if (child.NodeType != XmlNodeType.Text && child.NodeType != XmlNodeType.CDATA) throw new XmlException("Invalid audit issue content.");
                issues.Add(new LocalizationAuditIssue(element.GetAttribute("code"), element.GetAttribute("language"), element.GetAttribute("key"), element.InnerText, severity == "warning"));
            }
            return new LocalizationAuditReport(issues);
        }
    }
}
