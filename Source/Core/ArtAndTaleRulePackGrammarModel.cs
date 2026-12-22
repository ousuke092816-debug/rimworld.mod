using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    /// <summary>Independent, deterministic catalogue and snapshot for cultural art text.</summary>
    public sealed class ArtAndTaleRulePackGrammarModel
    {
        public const int SchemaVersion = 9;
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Names = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] Motifs = { "石に刻まれた記憶", "根を伸ばす生命", "火と槌の技", "雪を越える誓い", "巡る潮の絆", "空を目指す道" };
        private static readonly string[] Kinds = { "Sculpture", "MasterworkInscription", "Monument" };
        private static readonly string[] DlcNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlcs;

        public string Culture { get; private set; }
        public string Kind { get; private set; }
        public string Language { get; private set; }
        public string Subject { get; private set; }
        public int Variant { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }

        public ArtAndTaleRulePackGrammarModel(string culture, string kind, string language, string subject, int variant, IEnumerable<string> dlcs)
        {
            RequireMember(culture, Cultures, "culture");
            RequireMember(kind, Kinds, "kind");
            RequireMember(language, new string[] { "en", "ja" }, "language");
            if (String.IsNullOrWhiteSpace(subject) || subject != subject.Trim()) throw new ArgumentException("Invalid subject.", "subject");
            if (subject.IndexOfAny(new char[] { '[', ']', '{', '}', '<', '>' }) >= 0) throw new ArgumentException("Subject contains placeholder delimiters.", "subject");
            XmlConvert.VerifyXmlChars(subject);
            if (variant < 0 || variant > 1) throw new ArgumentOutOfRangeException("variant");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                RequireMember(dlc, DlcNames, "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
            }
            List<string> ordered = new List<string>();
            foreach (string dlc in DlcNames) if (seen.Contains(dlc)) ordered.Add(dlc);
            this.dlcs = ordered.AsReadOnly();
            Culture = culture; Kind = kind; Language = language; Subject = subject; Variant = variant;
        }

        private static void RequireMember(string value, string[] allowed, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            foreach (string item in allowed) if (String.Equals(item, value, StringComparison.Ordinal)) return;
            throw new ArgumentException("Unknown or empty value.", parameter);
        }

        public string Generate()
        {
            int index = Array.IndexOf(Cultures, Culture);
            string result;
            if (Language == "ja")
            {
                string form = Kind == "Sculpture" ? "彫刻" : Kind == "MasterworkInscription" ? "傑作の銘文" : "記念碑";
                result = Variant == 0 ? Names[index] + "の" + form + "は、" + Subject + "と" + Motifs[index] + "を伝える。" : Subject + "を偲び、" + Names[index] + "の" + form + "に" + Motifs[index] + "を刻む。";
            }
            else
            {
                string form = Kind == "Sculpture" ? "sculpture" : Kind == "MasterworkInscription" ? "masterwork inscription" : "monument";
                result = Variant == 0 ? "The " + Culture + " " + form + " remembers " + Subject + "." : "In " + Culture + ", this " + form + " honors " + Subject + ".";
            }
            if (CountUnexpandedPlaceholders(result) != 0) throw new InvalidOperationException("Unexpanded placeholder.");
            return result;
        }

        public static int CountUnexpandedPlaceholders(string text)
        {
            if (text == null) throw new ArgumentNullException("text");
            int count = 0;
            foreach (char c in text) if (c == '[' || c == ']' || c == '{' || c == '}' || c == '<' || c == '>') count++;
            return count;
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("ArtAndTale");
                w.WriteAttributeString("schema", "9"); w.WriteAttributeString("culture", Culture); w.WriteAttributeString("kind", Kind);
                w.WriteAttributeString("language", Language); w.WriteAttributeString("variant", Variant.ToString(System.Globalization.CultureInfo.InvariantCulture));
                w.WriteElementString("Subject", Subject);
                foreach (string dlc in dlcs) w.WriteElementString("Dlc", dlc);
                w.WriteEndElement();
            }
            return b.ToString();
        }

        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder();
                foreach (byte value in bytes) b.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        public string ToXml()
        {
            string payload = Payload();
            return "<Snapshot digest=\"" + Digest() + "\">" + payload + "</Snapshot>";
        }

        public static ArtAndTaleRulePackGrammarModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            CheckElement(root, "Snapshot", new string[] { "digest" });
            XmlElement data = null;
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node is XmlWhitespace) continue;
                if (data != null || !(node is XmlElement)) throw new FormatException("Invalid snapshot content.");
                data = (XmlElement)node;
            }
            CheckElement(data, "ArtAndTale", new string[] { "schema", "culture", "kind", "language", "variant" });
            if (data.GetAttribute("schema") != "9") throw new FormatException("Unsupported schema.");
            int variant;
            string number = data.GetAttribute("variant");
            if (!Int32.TryParse(number, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out variant) || number != variant.ToString(System.Globalization.CultureInfo.InvariantCulture)) throw new FormatException("Invalid variant.");
            string subject = null; List<string> dlcs = new List<string>();
            foreach (XmlNode node in data.ChildNodes)
            {
                if (node is XmlWhitespace) continue;
                XmlElement child = node as XmlElement;
                if (child == null || (child.Name != "Subject" && child.Name != "Dlc")) throw new FormatException("Unknown field.");
                CheckElement(child, child.Name, new string[0]);
                foreach (XmlNode part in child.ChildNodes) if (!(part is XmlText)) throw new FormatException("Invalid field content.");
                if (child.Name == "Subject") { if (subject != null) throw new FormatException("Duplicate subject."); subject = child.InnerText; }
                else dlcs.Add(child.InnerText);
            }
            ArtAndTaleRulePackGrammarModel model = new ArtAndTaleRulePackGrammarModel(data.GetAttribute("culture"), data.GetAttribute("kind"), data.GetAttribute("language"), subject, variant, dlcs);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }

        private static void CheckElement(XmlElement element, string name, string[] attributes)
        {
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0 || element.Attributes.Count != attributes.Length) throw new FormatException("Invalid element or attributes.");
            foreach (string attribute in attributes) if (!element.HasAttribute(attribute)) throw new FormatException("Missing attribute.");
            foreach (XmlAttribute attribute in element.Attributes) if (attribute.NamespaceURI.Length != 0 || Array.IndexOf(attributes, attribute.Name) < 0) throw new FormatException("Unknown attribute.");
        }
    }
}
