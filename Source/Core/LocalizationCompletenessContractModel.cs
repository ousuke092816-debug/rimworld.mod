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
    // One source field, including indexed stages/tools leaves, is one coverage denominator.
    public sealed class LocalizationContractField
    {
        public string Key { get; private set; }
        public string Field { get; private set; }
        public int RequiredDlcMask { get; private set; }
        public string English { get; private set; }
        public string Japanese { get; private set; }

        public LocalizationContractField(string key, string field, int requiredDlcMask, string english, string japanese)
        {
            Key = LocalizationCompletenessContractModel.Required(key, "key");
            Field = LocalizationCompletenessContractModel.Required(field, "field");
            string top = Field.Split('.')[0];
            if (top != "label" && top != "description" && top != "stages" && top != "tools" && top != "letterLabel" && top != "letterText")
                throw new ArgumentException("Unsupported field path.", "field");
            if (Field.StartsWith(".", StringComparison.Ordinal) || Field.EndsWith(".", StringComparison.Ordinal) || Field.IndexOf("..", StringComparison.Ordinal) >= 0)
                throw new ArgumentException("Invalid field path.", "field");
            if (requiredDlcMask < 0 || requiredDlcMask > 15) throw new ArgumentOutOfRangeException("requiredDlcMask");
            RequiredDlcMask = requiredDlcMask;
            English = LocalizationCompletenessContractModel.Optional(english, "english");
            Japanese = LocalizationCompletenessContractModel.Optional(japanese, "japanese");
        }
    }

    // Explicit patterns keep the gate auditable and avoid treating shared Han characters as proof.
    public sealed class LocalizationContractRule
    {
        public string Kind { get; private set; }
        public string Pattern { get; private set; }
        public string Replacement { get; private set; }
        public LocalizationContractRule(string kind, string pattern, string replacement)
        {
            Kind = LocalizationCompletenessContractModel.Required(kind, "kind");
            if (Kind != "Simplified" && Kind != "Terminology") throw new ArgumentException("Unsupported rule kind.", "kind");
            Pattern = LocalizationCompletenessContractModel.Required(pattern, "pattern");
            Replacement = LocalizationCompletenessContractModel.Required(replacement, "replacement");
            if (Pattern == Replacement) throw new ArgumentException("Pattern and replacement must differ.");
        }
    }

    public sealed class LocalizationContractIssue
    {
        public string Key { get; internal set; }
        public string Field { get; internal set; }
        public string Language { get; internal set; }
        public string Code { get; internal set; }
        public string Pattern { get; internal set; }
    }

    public sealed class LocalizationContractCoverage
    {
        public string Configuration { get; internal set; }
        public int Total { get; internal set; }
        public int EnglishPresent { get; internal set; }
        public int JapanesePresent { get; internal set; }
        // Empty inventories have no measurable coverage and never pass.
        public decimal EnglishPercent { get { return Total == 0 ? 0 : 100m * EnglishPresent / Total; } }
        public decimal JapanesePercent { get { return Total == 0 ? 0 : 100m * JapanesePresent / Total; } }
        public IList<LocalizationContractIssue> Issues { get; internal set; }
        public bool Passed { get { return Total > 0 && EnglishPresent == Total && JapanesePresent == Total && Issues.Count == 0; } }
    }

    public sealed class LocalizationCompletenessContractModel
    {
        private readonly ReadOnlyCollection<LocalizationContractField> fields;
        private readonly ReadOnlyCollection<LocalizationContractRule> rules;
        public IList<LocalizationContractField> Fields { get { return fields; } }
        public IList<LocalizationContractRule> Rules { get { return rules; } }
        // A small seed list, not a language detector; callers must extend it for their corpus.
        public static IList<LocalizationContractRule> StandardRules()
        {
            return new List<LocalizationContractRule> {
                new LocalizationContractRule("Simplified", "继承圈", "継承圏"),
                new LocalizationContractRule("Simplified", "还原群", "還元群"),
                new LocalizationContractRule("Simplified", "铁树", "鉄樹"),
                new LocalizationContractRule("Terminology", "星塚", "星墓"),
                new LocalizationContractRule("Terminology", "還元スウォーム", "還元群")
            }.AsReadOnly();
        }
        public LocalizationCompletenessContractModel(IEnumerable<LocalizationContractField> fields, IEnumerable<LocalizationContractRule> rules)
        {
            if (fields == null) throw new ArgumentNullException("fields");
            if (rules == null) throw new ArgumentNullException("rules");
            List<LocalizationContractField> f = new List<LocalizationContractField>();
            HashSet<string> fieldKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (LocalizationContractField item in fields)
            {
                if (item == null) throw new ArgumentException("Null field.", "fields");
                if (!fieldKeys.Add(item.Key + "\0" + item.Field)) throw new ArgumentException("Duplicate field identity.", "fields");
                f.Add(item);
            }
            if (f.Count == 0) throw new ArgumentException("Empty inventory.", "fields");
            f.Sort(delegate(LocalizationContractField a, LocalizationContractField b) { int c = StringComparer.Ordinal.Compare(a.Key, b.Key); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Field, b.Field); });
            List<LocalizationContractRule> r = new List<LocalizationContractRule>();
            HashSet<string> patterns = new HashSet<string>(StringComparer.Ordinal);
            bool simplified = false; bool terminology = false;
            foreach (LocalizationContractRule item in rules)
            {
                if (item == null) throw new ArgumentException("Null rule.", "rules");
                if (!patterns.Add(item.Kind + "\0" + item.Pattern)) throw new ArgumentException("Duplicate rule.", "rules");
                if (item.Kind == "Simplified") simplified = true; else terminology = true;
                r.Add(item);
            }
            if (!simplified || !terminology) throw new ArgumentException("Both rule kinds are required.", "rules");
            r.Sort(delegate(LocalizationContractRule a, LocalizationContractRule b) { int c = StringComparer.Ordinal.Compare(a.Kind, b.Kind); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Pattern, b.Pattern); });
            this.fields = f.AsReadOnly(); this.rules = r.AsReadOnly();
        }

        public static int DlcMask(IEnumerable<string> names)
        {
            if (names == null) throw new ArgumentNullException("names");
            int mask = 0;
            foreach (string value in names)
            {
                string name = Required(value, "names");
                int bit;
                if (name == "Royalty") bit = 1; else if (name == "Ideology") bit = 2; else if (name == "Biotech") bit = 4; else if (name == "Odyssey") bit = 8; else throw new ArgumentException("Unsupported DLC.", "names");
                if ((mask & bit) != 0) throw new ArgumentException("Duplicate DLC.", "names");
                mask |= bit;
            }
            return mask;
        }

        public IList<LocalizationContractCoverage> Evaluate()
        {
            string[] names = { "Base", "Royalty", "Ideology", "Biotech", "Odyssey", "All-4-DLC" };
            int[] masks = { 0, 1, 2, 4, 8, 15 };
            List<LocalizationContractCoverage> result = new List<LocalizationContractCoverage>();
            for (int i = 0; i < names.Length; i++)
            {
                LocalizationContractCoverage report = new LocalizationContractCoverage();
                report.Configuration = names[i];
                List<LocalizationContractIssue> issues = new List<LocalizationContractIssue>();
                foreach (LocalizationContractField field in fields)
                {
                    if ((field.RequiredDlcMask & masks[i]) != field.RequiredDlcMask) continue;
                    report.Total++;
                    if (field.English == null) AddIssue(issues, field, "English", "Missing", "");
                    else
                    {
                        report.EnglishPresent++;
                        foreach (LocalizationContractRule rule in rules)
                            if (rule.Kind == "Terminology" && field.English.IndexOf(rule.Pattern, StringComparison.Ordinal) >= 0) AddIssue(issues, field, "English", rule.Kind, rule.Pattern);
                    }
                    if (field.Japanese == null) AddIssue(issues, field, "Japanese", "Missing", "");
                    else
                    {
                        report.JapanesePresent++;
                        foreach (LocalizationContractRule rule in rules)
                            if (field.Japanese.IndexOf(rule.Pattern, StringComparison.Ordinal) >= 0) AddIssue(issues, field, "Japanese", rule.Kind, rule.Pattern);
                    }
                }
                report.Issues = issues.AsReadOnly(); result.Add(report);
            }
            return result.AsReadOnly();
        }
        private static void AddIssue(List<LocalizationContractIssue> list, LocalizationContractField field, string language, string code, string pattern)
        { list.Add(new LocalizationContractIssue { Key = field.Key, Field = field.Field, Language = language, Code = code, Pattern = pattern }); }

        internal static string Required(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim().Length == 0 || value != value.Trim() || value.IndexOf('\0') >= 0) throw new ArgumentException("Invalid or empty value.", name);
            // Construct the disallowed token without making it a supported identifier.
            if (value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported content.", name);
            XmlConvert.VerifyXmlChars(value);
            return value.Replace("\r\n", "\n").Replace("\r", "\n");
        }
        internal static string Optional(string value, string name) { return value == null ? null : Required(value, name); }

        private string Payload()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(buffer, settings))
            {
                w.WriteStartElement("contract"); w.WriteAttributeString("version", "1");
                foreach (LocalizationContractField f in fields)
                {
                    w.WriteStartElement("field"); w.WriteAttributeString("key", f.Key); w.WriteAttributeString("path", f.Field); w.WriteAttributeString("mask", f.RequiredDlcMask.ToString(CultureInfo.InvariantCulture));
                    if (f.English != null) w.WriteElementString("english", f.English);
                    if (f.Japanese != null) w.WriteElementString("japanese", f.Japanese);
                    w.WriteEndElement();
                }
                foreach (LocalizationContractRule r in rules)
                { w.WriteStartElement("rule"); w.WriteAttributeString("kind", r.Kind); w.WriteAttributeString("pattern", r.Pattern); w.WriteAttributeString("replacement", r.Replacement); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return buffer.ToString();
        }
        private static string Hash(string value)
        {
            byte[] bytes; using (SHA256 hash = SHA256.Create()) bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(value));
            StringBuilder s = new StringBuilder(); foreach (byte b in bytes) s.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return s.ToString();
        }
        public string Sha256 { get { return Hash(Payload()); } }
        public string ToXml() { string payload = Payload(); return "<snapshot sha256=\"" + Hash(payload) + "\">" + payload + "</snapshot>"; }
        public static LocalizationCompletenessContractModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement contract = (XmlElement)root.FirstChild;
            if (contract.Name != "contract" || contract.GetAttribute("version") != "1") throw new FormatException("Unsupported contract.");
            List<LocalizationContractField> f = new List<LocalizationContractField>(); List<LocalizationContractRule> r = new List<LocalizationContractRule>();
            foreach (XmlNode node in contract.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Invalid content.");
                if (e.Name == "field")
                {
                    int mask; if (!int.TryParse(e.GetAttribute("mask"), NumberStyles.None, CultureInfo.InvariantCulture, out mask)) throw new FormatException("Invalid mask.");
                    string en = null; string ja = null;
                    foreach (XmlNode child in e.ChildNodes)
                    {
                        XmlElement text = child as XmlElement; if (text == null) throw new FormatException("Invalid translation.");
                        if (text.Name == "english" && en == null) en = text.InnerText; else if (text.Name == "japanese" && ja == null) ja = text.InnerText; else throw new FormatException("Unexpected translation.");
                    }
                    f.Add(new LocalizationContractField(e.GetAttribute("key"), e.GetAttribute("path"), mask, en, ja));
                }
                else if (e.Name == "rule") r.Add(new LocalizationContractRule(e.GetAttribute("kind"), e.GetAttribute("pattern"), e.GetAttribute("replacement")));
                else throw new FormatException("Unexpected content.");
            }
            LocalizationCompletenessContractModel model = new LocalizationCompletenessContractModel(f, r);
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupted snapshot.");
            return model;
        }
    }
}
