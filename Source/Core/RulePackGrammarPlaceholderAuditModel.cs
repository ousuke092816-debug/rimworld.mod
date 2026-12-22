using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // This independent grammar uses [identifier] references and one expansion per identifier.
    public sealed class RulePackGrammarRule
    {
        public string Token { get; private set; }
        public string Text { get; private set; }
        public RulePackGrammarRule(string token, string text)
        {
            RulePackGrammarPlaceholderAuditModel.CheckToken(token);
            if (String.IsNullOrWhiteSpace(text)) throw new ArgumentException("Empty expansion.", "text");
            if (text.Length > 65536) throw new ArgumentOutOfRangeException("text");
            XmlConvert.VerifyXmlChars(text);
            Token = token;
            Text = text;
        }
    }

    public sealed class RulePackGrammarPlaceholderAuditModel
    {
        private readonly ReadOnlyCollection<RulePackGrammarRule> rules;
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly Dictionary<string, RulePackGrammarRule> index;
        public ReadOnlyCollection<RulePackGrammarRule> Rules { get { return rules; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }

        public RulePackGrammarPlaceholderAuditModel(IEnumerable<RulePackGrammarRule> rules, IEnumerable<string> dlcs)
        {
            if (rules == null) throw new ArgumentNullException("rules");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            index = new Dictionary<string, RulePackGrammarRule>(StringComparer.Ordinal);
            List<RulePackGrammarRule> rs = new List<RulePackGrammarRule>();
            foreach (RulePackGrammarRule rule in rules)
            {
                if (rule == null) throw new ArgumentException("Null rule.", "rules");
                if (rs.Count >= 1024) throw new ArgumentOutOfRangeException("rules");
                if (index.ContainsKey(rule.Token)) throw new ArgumentException("Duplicate token.", "rules");
                index.Add(rule.Token, rule); rs.Add(rule);
                References(rule.Text);
            }
            if (rs.Count == 0) throw new ArgumentException("No rules.", "rules");
            rs.Sort(delegate(RulePackGrammarRule a, RulePackGrammarRule b) { return StringComparer.Ordinal.Compare(a.Token, b.Token); });
            List<string> ds = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                ds.Add(dlc);
            }
            ds.Sort(StringComparer.Ordinal);
            this.rules = rs.AsReadOnly(); this.dlcs = ds.AsReadOnly();
        }

        internal static void CheckToken(string token)
        {
            if (String.IsNullOrEmpty(token)) throw new ArgumentException("Empty token.", "token");
            if (token.Length > 128) throw new ArgumentOutOfRangeException("token");
            for (int i = 0; i < token.Length; i++)
            {
                char c = token[i];
                if (!(c >= 'A' && c <= 'Z') && !(c >= 'a' && c <= 'z') && c != '_' && !(i > 0 && c >= '0' && c <= '9')) throw new ArgumentException("Invalid token.", "token");
            }
        }
        private static List<string> References(string text)
        {
            List<string> result = new List<string>();
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == ']') throw new ArgumentException("Unmatched bracket.");
                if (text[i] == '[')
                {
                    int end = text.IndexOf(']', i + 1);
                    if (end < 0) throw new ArgumentException("Unmatched bracket.");
                    string token = text.Substring(i + 1, end - i - 1); CheckToken(token); result.Add(token); i = end;
                }
            }
            return result;
        }
        // Reports undefined tokens and cycle back edges across all rules.
        public ReadOnlyCollection<string> Audit()
        {
            SortedSet<string> issues = new SortedSet<string>(StringComparer.Ordinal);
            Dictionary<string, int> states = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (RulePackGrammarRule rule in rules) Visit(rule.Token, states, issues);
            return new List<string>(issues).AsReadOnly();
        }
        private void Visit(string token, Dictionary<string, int> states, SortedSet<string> issues)
        {
            int state;
            if (states.TryGetValue(token, out state)) { if (state == 1) issues.Add("cycle:" + token); return; }
            states[token] = 1;
            foreach (string child in References(index[token].Text))
            {
                if (!index.ContainsKey(child)) issues.Add("undefined:" + child);
                else Visit(child, states, issues);
            }
            states[token] = 2;
        }
        public string Resolve(string token, int maxLength)
        {
            CheckToken(token);
            if (maxLength < 1 || maxLength > 1000000) throw new ArgumentOutOfRangeException("maxLength");
            if (!index.ContainsKey(token)) throw new ArgumentException("Unknown token.", "token");
            if (Audit().Count != 0) throw new InvalidOperationException("Grammar has undefined or cyclic references.");
            StringBuilder output = new StringBuilder();
            Expand(token, output, maxLength);
            return output.ToString();
        }
        private void Expand(string token, StringBuilder output, int limit)
        {
            string value = index[token].Text;
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] == '[')
                {
                    int end = value.IndexOf(']', i + 1); Expand(value.Substring(i + 1, end - i - 1), output, limit); i = end;
                }
                else { if (output.Length >= limit) throw new InvalidOperationException("Expansion limit exceeded."); output.Append(value[i]); }
            }
        }
        public string ToXml()
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("grammar"); writer.WriteAttributeString("version", "1");
                foreach (string dlc in dlcs) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                foreach (RulePackGrammarRule rule in rules) { writer.WriteStartElement("rule"); writer.WriteAttributeString("token", rule.Token); writer.WriteString(rule.Text); writer.WriteEndElement(); }
                writer.WriteEndElement();
            }
            return output.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ToXml()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static RulePackGrammarPlaceholderAuditModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("Empty XML.", "xml");
            if (xml.Length > 2000000) throw new ArgumentOutOfRangeException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 2000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "grammar" || root.Attributes.Count != 1 || root.GetAttribute("version") != "1") throw new FormatException("Invalid grammar root.");
            List<string> ds = new List<string>(); List<RulePackGrammarRule> rs = new List<RulePackGrammarRule>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) { if (node.NodeType == XmlNodeType.Whitespace) continue; throw new FormatException("Invalid grammar node."); }
                if (element.Name == "dlc" && element.Attributes.Count == 1 && element.HasAttribute("name") && !element.HasChildNodes) ds.Add(element.GetAttribute("name"));
                else if (element.Name == "rule" && element.Attributes.Count == 1 && element.HasAttribute("token"))
                {
                    foreach (XmlNode child in element.ChildNodes) if (child.NodeType != XmlNodeType.Text && child.NodeType != XmlNodeType.Whitespace && child.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Invalid rule text.");
                    rs.Add(new RulePackGrammarRule(element.GetAttribute("token"), element.InnerText));
                }
                else throw new FormatException("Invalid grammar element.");
            }
            return new RulePackGrammarPlaceholderAuditModel(rs, ds);
        }
    }
}

