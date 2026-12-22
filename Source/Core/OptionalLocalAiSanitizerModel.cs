using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // The caller must classify the response conservatively; this model is not a language detector.
    public enum LocalAiLanguage { Unknown, Japanese, English, SimplifiedChinese }
    public enum LocalAiRejection { None, Disabled, Timeout, Missing, TooLong, UnsupportedLanguage, ForbiddenContent }

    public sealed class LocalAiFallback
    {
        public string Key { get; private set; }
        public string Japanese { get; private set; }
        public string English { get; private set; }

        public LocalAiFallback(string key, string japanese, string english)
        {
            Key = LocalAiSanitizer.ValidateText(key, "key", 128);
            Japanese = LocalAiSanitizer.ValidateText(japanese, "japanese", 4096);
            English = LocalAiSanitizer.ValidateText(english, "english", 4096);
            if (!LocalAiSanitizer.IsEnglish(English)) throw new ArgumentException("English fallback must be ASCII.", "english");
        }
    }

    public sealed class LocalAiResult
    {
        public string Text { get; private set; }
        public LocalAiRejection Rejection { get; private set; }
        public bool UsedFallback { get { return Rejection != LocalAiRejection.None; } }
        internal LocalAiResult(string text, LocalAiRejection rejection) { Text = text; Rejection = rejection; }
    }

    public sealed class LocalAiSanitizer
    {
        private readonly List<LocalAiFallback> entries;
        public bool Enabled { get; private set; }
        public int MaxCharacters { get; private set; }
        public int TimeoutMilliseconds { get; private set; }
        public IList<LocalAiFallback> Fallbacks { get { return entries.AsReadOnly(); } }

        public LocalAiSanitizer(IEnumerable<LocalAiFallback> fallbacks)
            : this(false, 500, 3000, fallbacks) { }

        public LocalAiSanitizer(bool enabled, int maxCharacters, int timeoutMilliseconds, IEnumerable<LocalAiFallback> fallbacks)
        {
            if (maxCharacters < 1 || maxCharacters > 4096) throw new ArgumentOutOfRangeException("maxCharacters");
            if (timeoutMilliseconds < 1 || timeoutMilliseconds > 60000) throw new ArgumentOutOfRangeException("timeoutMilliseconds");
            if (fallbacks == null) throw new ArgumentNullException("fallbacks");
            entries = new List<LocalAiFallback>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (LocalAiFallback entry in fallbacks)
            {
                if (entry == null) throw new ArgumentException("Null fallback.", "fallbacks");
                if (!keys.Add(entry.Key)) throw new ArgumentException("Duplicate fallback key.", "fallbacks");
                entries.Add(entry);
                if (entries.Count > 1000) throw new ArgumentException("Too many fallbacks.", "fallbacks");
            }
            if (entries.Count == 0) throw new ArgumentException("At least one fallback is required.", "fallbacks");
            entries.Sort(delegate(LocalAiFallback a, LocalAiFallback b) { return StringComparer.Ordinal.Compare(a.Key, b.Key); });
            Enabled = enabled; MaxCharacters = maxCharacters; TimeoutMilliseconds = timeoutMilliseconds;
        }

        // No clock or network is owned here: the caller must enforce the deadline and supply elapsed time.
        public LocalAiResult Evaluate(string key, LocalAiLanguage requested, string response, LocalAiLanguage classified, long elapsedMilliseconds)
        {
            key = ValidateText(key, "key", 128);
            if (requested != LocalAiLanguage.Japanese && requested != LocalAiLanguage.English) throw new ArgumentOutOfRangeException("requested");
            if (!Enum.IsDefined(typeof(LocalAiLanguage), classified)) throw new ArgumentOutOfRangeException("classified");
            if (elapsedMilliseconds < 0) throw new ArgumentOutOfRangeException("elapsedMilliseconds");
            LocalAiFallback fallback = entries.Find(delegate(LocalAiFallback e) { return e.Key == key; });
            if (fallback == null) throw new ArgumentException("Unknown fallback key.", "key");
            string standard = requested == LocalAiLanguage.Japanese ? fallback.Japanese : fallback.English;
            LocalAiRejection reason = LocalAiRejection.None;
            if (!Enabled) reason = LocalAiRejection.Disabled;
            else if (elapsedMilliseconds >= TimeoutMilliseconds) reason = LocalAiRejection.Timeout;
            else if (String.IsNullOrWhiteSpace(response)) reason = LocalAiRejection.Missing;
            else if (response.Length > MaxCharacters) reason = LocalAiRejection.TooLong;
            else if (classified != requested) reason = LocalAiRejection.UnsupportedLanguage;
            else
            {
                try
                {
                    response = ValidateText(response, "response", MaxCharacters);
                    if (requested == LocalAiLanguage.English && !IsEnglish(response)) reason = LocalAiRejection.UnsupportedLanguage;
                }
                catch (ArgumentException) { reason = LocalAiRejection.ForbiddenContent; }
            }
            if (reason != LocalAiRejection.None) return new LocalAiResult(standard, reason);
            return new LocalAiResult(response, LocalAiRejection.None);
        }

        internal static bool IsEnglish(string text)
        {
            foreach (char c in text) if (c > 127) return false;
            return true;
        }

        internal static string ValidateText(string text, string name, int maxLength)
        {
            if (text == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(text)) throw new ArgumentException("Empty text.", name);
            try
            {
                text = text.Replace("\r\n", "\n").Replace('\r', '\n').Normalize(NormalizationForm.FormKC);
                XmlConvert.VerifyXmlChars(text);
            }
            catch (Exception ex)
            {
                if (ex is ArgumentException || ex is XmlException) throw new ArgumentException("Invalid text.", name, ex);
                throw;
            }
            if (text.Length > maxLength) throw new ArgumentException("Text is too long.", name);
            if (text.IndexOf("ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOfAny("汉语龙门发这为与个们时说对从过还进远见开关书车东亿专业线网设备联络简仅欢问题请谢谢".ToCharArray()) >= 0)
                throw new ArgumentException("Forbidden content.", name);
            return text;
        }

        public string ToXml()
        {
            string payload = WritePayload();
            StringBuilder output = new StringBuilder();
            using (XmlWriter writer = XmlWriter.Create(output, WriterSettings()))
            {
                writer.WriteStartElement("localAiSnapshot");
                writer.WriteAttributeString("sha256", Digest(payload));
                writer.WriteRaw(payload);
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        public string IntegrityDigest { get { return Digest(WritePayload()); } }

        private string WritePayload()
        {
            StringBuilder output = new StringBuilder();
            using (XmlWriter writer = XmlWriter.Create(output, WriterSettings()))
            {
                writer.WriteStartElement("policy");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("enabled", Enabled ? "true" : "false");
                writer.WriteAttributeString("maxCharacters", MaxCharacters.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("timeoutMilliseconds", TimeoutMilliseconds.ToString(CultureInfo.InvariantCulture));
                foreach (LocalAiFallback entry in entries)
                {
                    writer.WriteStartElement("fallback");
                    writer.WriteAttributeString("key", entry.Key);
                    writer.WriteElementString("ja", entry.Japanese);
                    writer.WriteElementString("en", entry.English);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        private static XmlWriterSettings WriterSettings()
        {
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.Entitize;
            return settings;
        }

        private static string Digest(string text)
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(text));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public static LocalAiSanitizer FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 10000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "localAiSnapshot" || root.ChildNodes.Count != 1 || root.Attributes.Count != 1 || !root.HasAttribute("sha256")) throw new FormatException("Invalid snapshot.");
            XmlElement policy = root.FirstChild as XmlElement;
            if (policy == null || policy.Name != "policy" || policy.Attributes.Count != 4 || policy.GetAttribute("version") != "1") throw new FormatException("Invalid policy.");
            bool enabled;
            int max, timeout;
            if (!Boolean.TryParse(policy.GetAttribute("enabled"), out enabled) || !Int32.TryParse(policy.GetAttribute("maxCharacters"), NumberStyles.None, CultureInfo.InvariantCulture, out max) || !Int32.TryParse(policy.GetAttribute("timeoutMilliseconds"), NumberStyles.None, CultureInfo.InvariantCulture, out timeout)) throw new FormatException("Invalid policy values.");
            List<LocalAiFallback> list = new List<LocalAiFallback>();
            foreach (XmlNode node in policy.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != "fallback" || item.Attributes.Count != 1 || !item.HasAttribute("key") || item.ChildNodes.Count != 2 || item.ChildNodes[0].Name != "ja" || item.ChildNodes[1].Name != "en") throw new FormatException("Invalid fallback.");
                list.Add(new LocalAiFallback(item.GetAttribute("key"), item.ChildNodes[0].InnerText, item.ChildNodes[1].InnerText));
            }
            LocalAiSanitizer result = new LocalAiSanitizer(enabled, max, timeout, list);
            // Exact canonical comparison also rejects extra attributes, nodes and noncanonical forms.
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Snapshot is noncanonical or its digest is invalid.");
            return result;
        }
    }
}
