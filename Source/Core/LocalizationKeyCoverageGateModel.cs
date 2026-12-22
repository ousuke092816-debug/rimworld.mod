using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class LocalizationGateIssue
    {
        public string Code { get; private set; }
        public string Language { get; private set; }
        public string Key { get; private set; }
        public string Detail { get; private set; }
        internal LocalizationGateIssue(string code, string language, string key, string detail)
        { Code = code; Language = language; Key = key; Detail = detail; }
    }

    public sealed class LocalizationGateReport
    {
        private readonly ReadOnlyCollection<LocalizationGateIssue> issues;
        public IList<LocalizationGateIssue> Issues { get { return issues; } }
        public bool Passed { get { return issues.Count == 0; } }
        public int EnglishKeyCount { get; private set; }
        public int JapaneseKeyCount { get; private set; }
        public string Sha256 { get; private set; }
        internal LocalizationGateReport(List<LocalizationGateIssue> items, int en, int ja, string digest)
        { issues = new ReadOnlyCollection<LocalizationGateIssue>(items); EnglishKeyCount = en; JapaneseKeyCount = ja; Sha256 = digest; }
    }

    // Audits immediate mod directories under a Mods root, without loading game assemblies.
    public static class LocalizationKeyCoverageGateModel
    {
        private sealed class Entry
        {
            internal string Value;
            internal string Source;
            internal Entry(string value, string source) { Value = value; Source = source; }
        }

        public static LocalizationGateReport Audit(string modsRoot)
        {
            if (modsRoot == null) throw new ArgumentNullException("modsRoot");
            if (!Directory.Exists(modsRoot)) throw new DirectoryNotFoundException("Mods root does not exist.");
            Dictionary<string, Entry> en = new Dictionary<string, Entry>(StringComparer.Ordinal);
            Dictionary<string, Entry> ja = new Dictionary<string, Entry>(StringComparer.Ordinal);
            List<LocalizationGateIssue> issues = new List<LocalizationGateIssue>();
            List<string> inputs = new List<string>();
            string[] mods = Directory.GetDirectories(modsRoot);
            Array.Sort(mods, StringComparer.Ordinal);
            int found = 0;
            foreach (string mod in mods)
            {
                string languages = Path.Combine(mod, "Languages");
                if (!Directory.Exists(languages)) { Add(issues, "MissingLanguages", "", Path.GetFileName(mod), "Languages directory is absent."); continue; }
                found++;
                string name = Path.GetFileName(mod);
                ScanLanguage(languages, name, "English", "EN", en, issues, inputs);
                ScanLanguage(languages, name, "Japanese", "JA", ja, issues, inputs);
            }
            if (found == 0) Add(issues, "NoLocalization", "", "", "No mod Languages directories found.");
            foreach (KeyValuePair<string, Entry> item in en)
            {
                Entry translated;
                if (!ja.TryGetValue(item.Key, out translated)) Add(issues, "MissingKey", "JA", item.Key, "Present in EN only.");
                else
                {
                    string a = Placeholders(item.Value.Value);
                    string b = Placeholders(translated.Value);
                    if (a != b) Add(issues, "PlaceholderMismatch", "PAIR", item.Key, "EN: " + a + "; JA: " + b);
                    if (IsForgeTitle(item.Key, item.Value.Value) && (translated.Value.IndexOf("鍛造", StringComparison.Ordinal) >= 0 || translated.Value.IndexOf("鍛冶", StringComparison.Ordinal) >= 0))
                        Add(issues, "LegacyForgeTitle", "JA", item.Key, "Use 炉 for the forge culture title.");
                }
            }
            foreach (KeyValuePair<string, Entry> item in ja)
                if (!en.ContainsKey(item.Key)) Add(issues, "ExtraKey", "JA", item.Key, "Present in JA only.");
            issues.Sort(CompareIssues);
            inputs.Sort(StringComparer.Ordinal);
            StringBuilder canonical = new StringBuilder();
            Field(canonical, "LocalizationKeyCoverageGate/1");
            foreach (string input in inputs) Field(canonical, input);
            foreach (LocalizationGateIssue issue in issues)
            { Field(canonical, issue.Code); Field(canonical, issue.Language); Field(canonical, issue.Key); Field(canonical, issue.Detail); }
            byte[] digest;
            using (SHA256 hash = SHA256.Create()) digest = hash.ComputeHash(Encoding.UTF8.GetBytes(canonical.ToString()));
            StringBuilder hex = new StringBuilder();
            foreach (byte b in digest) hex.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
            return new LocalizationGateReport(issues, en.Count, ja.Count, hex.ToString());
        }

        private static void ScanLanguage(string languages, string mod, string directory, string language, Dictionary<string, Entry> entries, List<LocalizationGateIssue> issues, List<string> inputs)
        {
            string root = Path.Combine(languages, directory);
            if (!Directory.Exists(root)) { Add(issues, "MissingLanguage", language, mod, "Language directory is absent."); return; }
            int count = 0;
            int initialKeys = entries.Count;
            string[] kinds = { "Keyed", "DefInjected" };
            foreach (string kind in kinds)
            {
                string folder = Path.Combine(root, kind);
                if (!Directory.Exists(folder)) continue;
                string[] files = Directory.GetFiles(folder, "*.xml", SearchOption.AllDirectories);
                Array.Sort(files, StringComparer.Ordinal);
                foreach (string file in files)
                {
                    count++;
                    string relative = file.Substring(folder.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace('\\', '/');
                    string source = mod + "/" + kind + "/" + relative;
                    string type = "";
                    if (kind == "DefInjected")
                    {
                        int slash = relative.IndexOf('/');
                        if (slash <= 0) { Add(issues, "InvalidDefInjectedPath", language, source, "Expected a Def type directory."); continue; }
                        type = relative.Substring(0, slash) + "/";
                    }
                    ReadFile(file, source, mod + "/" + kind + "/" + type, language, entries, issues, inputs);
                }
            }
            if (count == 0) Add(issues, "NoLocalizationFiles", language, mod, "No Keyed or DefInjected XML files found.");
            else if (entries.Count == initialKeys) Add(issues, "NoLocalizationKeys", language, mod, "No valid localization keys found.");
        }

        private static void ReadFile(string file, string source, string prefix, string language, Dictionary<string, Entry> entries, List<LocalizationGateIssue> issues, List<string> inputs)
        {
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            try
            {
                using (XmlReader reader = XmlReader.Create(file, settings)) document.Load(reader);
                XmlElement root = document.DocumentElement;
                if (root == null || root.Name != "LanguageData" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 0) throw new XmlException();
                foreach (XmlNode node in root.ChildNodes)
                {
                    if (node.NodeType == XmlNodeType.Comment || node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                    XmlElement element = node as XmlElement;
                    if (element == null || element.NamespaceURI.Length != 0 || element.Attributes.Count != 0) throw new XmlException();
                    foreach (XmlNode child in element.ChildNodes)
                        if (child.NodeType != XmlNodeType.Text && child.NodeType != XmlNodeType.CDATA && child.NodeType != XmlNodeType.Whitespace && child.NodeType != XmlNodeType.SignificantWhitespace && child.NodeType != XmlNodeType.Comment) throw new XmlException();
                }
                foreach (XmlNode node in root.ChildNodes)
                {
                    XmlElement element = node as XmlElement;
                    if (element == null) continue;
                    string key = prefix + element.Name;
                    string value = element.InnerText;
                    StringBuilder record = new StringBuilder();
                    Field(record, language); Field(record, source); Field(record, key); Field(record, value);
                    inputs.Add(record.ToString());
                    Entry previous;
                    if (entries.TryGetValue(key, out previous)) { Add(issues, "DuplicateKey", language, key, previous.Source + " | " + source); continue; }
                    entries.Add(key, new Entry(value, source));
                    if (String.IsNullOrWhiteSpace(value)) Add(issues, "EmptyValue", language, key, source);
                    if (HasStub(value)) Add(issues, "StubValue", language, key, source);
                    if (value.IndexOf('\ufffd') >= 0) Add(issues, "ReplacementCharacter", language, key, source);
                    if (HasMojibake(value)) Add(issues, "Mojibake", language, key, source);
                    if (language == "JA" && value.IndexOf("星塚", StringComparison.Ordinal) >= 0) Add(issues, "LegacyStarmound", language, key, source);
                }
            }
            catch (XmlException) { Add(issues, "InvalidXml", language, source, "Invalid or prohibited XML structure."); }
            catch (IOException) { Add(issues, "ReadError", language, source, "Could not read XML file."); }
            catch (UnauthorizedAccessException) { Add(issues, "ReadError", language, source, "Could not read XML file."); }
        }

        private static bool HasStub(string value)
        {
            string[] words = { "TODO", "FIXME", "TBD" };
            foreach (string word in words)
            {
                int start = 0;
                while (start < value.Length)
                {
                    int i = value.IndexOf(word, start, StringComparison.OrdinalIgnoreCase);
                    if (i < 0) break;
                    int end = i + word.Length;
                    if ((i == 0 || !Char.IsLetterOrDigit(value[i - 1])) && (end == value.Length || !Char.IsLetterOrDigit(value[end]))) return true;
                    start = i + 1;
                }
            }
            return false;
        }

        // Common Japanese UTF-8 decoded as Western text or Shift-JIS. This is
        // deliberately conservative; arbitrary encoding corruption is not decidable.
        private static bool HasMojibake(string value)
        {
            string[] markers = { "ã\u0081", "ã\u0082", "ãƒ", "ã‚", "縺・", "繧・", "譁・" };
            foreach (string marker in markers) if (value.IndexOf(marker, StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        private static string Placeholders(string value)
        {
            SortedSet<string> tokens = new SortedSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] == '}' && i + 1 < value.Length && value[i + 1] == '}') { i++; continue; }
                if (value[i] != '{') continue;
                if (i + 1 < value.Length && value[i + 1] == '{') { i++; continue; }
                int end = value.IndexOf('}', i + 1);
                if (end < 0) continue;
                string token = value.Substring(i + 1, end - i - 1);
                bool valid = token.Length > 0;
                foreach (char c in token) if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_')) valid = false;
                if (valid) { tokens.Add("{" + token + "}"); i = end; }
            }
            return String.Join(", ", new List<string>(tokens).ToArray());
        }

        private static bool IsForgeTitle(string key, string english)
        {
            bool title = key.IndexOf("label", StringComparison.OrdinalIgnoreCase) >= 0 || key.IndexOf("title", StringComparison.OrdinalIgnoreCase) >= 0 || key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0 || key.IndexOf("culture", StringComparison.OrdinalIgnoreCase) >= 0;
            bool forge = key.IndexOf("forge", StringComparison.OrdinalIgnoreCase) >= 0 || english.IndexOf("forge", StringComparison.OrdinalIgnoreCase) >= 0;
            bool culture = key.IndexOf("culture", StringComparison.OrdinalIgnoreCase) >= 0 || key.IndexOf("faction", StringComparison.OrdinalIgnoreCase) >= 0 || key.IndexOf("nation", StringComparison.OrdinalIgnoreCase) >= 0 || key.IndexOf("species", StringComparison.OrdinalIgnoreCase) >= 0 || key.IndexOf("race", StringComparison.OrdinalIgnoreCase) >= 0 || key.IndexOf("title", StringComparison.OrdinalIgnoreCase) >= 0 || english.IndexOf("forge culture", StringComparison.OrdinalIgnoreCase) >= 0 || english.IndexOf("forge nation", StringComparison.OrdinalIgnoreCase) >= 0 || english.IndexOf("forge people", StringComparison.OrdinalIgnoreCase) >= 0;
            return title && forge && culture;
        }
        private static void Field(StringBuilder text, string value) { text.Append(value.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)); text.Append(':'); text.Append(value); }
        private static void Add(List<LocalizationGateIssue> issues, string code, string language, string key, string detail) { issues.Add(new LocalizationGateIssue(code, language, key, detail)); }
        private static int CompareIssues(LocalizationGateIssue a, LocalizationGateIssue b)
        {
            int c = StringComparer.Ordinal.Compare(a.Code, b.Code);
            if (c == 0) c = StringComparer.Ordinal.Compare(a.Language, b.Language);
            if (c == 0) c = StringComparer.Ordinal.Compare(a.Key, b.Key);
            if (c == 0) c = StringComparer.Ordinal.Compare(a.Detail, b.Detail);
            return c;
        }
    }
}
