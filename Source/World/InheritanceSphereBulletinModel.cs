using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // Source categories describe provenance, not a statistically calibrated probability.
    public enum BulletinSource { Public = 1, Envoy = 2, Reconnaissance = 3 }

    public sealed class BulletinStrengthEstimate
    {
        public string Nation { get; private set; }
        public int Lower { get; private set; }
        public int Upper { get; private set; }
        public BulletinSource Source { get; private set; }
        public int ObservedDay { get; private set; }

        public BulletinStrengthEstimate(string nation, int lower, int upper, BulletinSource source, int observedDay)
        {
            InheritanceSphereBulletinModel.NationIndex(nation);
            if (lower < 0 || lower > 1000000000) throw new ArgumentOutOfRangeException("lower");
            if (upper < lower || upper > 1000000000) throw new ArgumentOutOfRangeException("upper");
            if (source != BulletinSource.Public && source != BulletinSource.Envoy && source != BulletinSource.Reconnaissance)
                throw new ArgumentOutOfRangeException("source");
            if (observedDay < 0) throw new ArgumentOutOfRangeException("observedDay");
            Nation = nation; Lower = lower; Upper = upper; Source = source; ObservedDay = observedDay;
        }
    }

    public sealed class BulletinIssue
    {
        private readonly ReadOnlyCollection<BulletinStrengthEstimate> estimates;
        public int Day { get; private set; }
        public int Number { get { return Day / 5; } }
        public string Observer { get; private set; }
        public string Title { get { return "\u7d99\u627f\u570f\u5831\u77e5"; } }
        public IList<BulletinStrengthEstimate> Estimates { get { return estimates; } }

        // Day 5 is issue 1. Bands are supplied observations, not inferred strengths.
        public BulletinIssue(int day, string observer, IEnumerable<BulletinStrengthEstimate> values)
        {
            if (day < 5 || day % 5 != 0) throw new ArgumentOutOfRangeException("day");
            int observerIndex = InheritanceSphereBulletinModel.NationIndex(observer);
            if (values == null) throw new ArgumentNullException("values");
            BulletinStrengthEstimate[] ordered = new BulletinStrengthEstimate[6];
            foreach (BulletinStrengthEstimate value in values)
            {
                if (value == null) throw new ArgumentException("Null estimate.", "values");
                int index = InheritanceSphereBulletinModel.NationIndex(value.Nation);
                if (index == observerIndex || ordered[index] != null) throw new ArgumentException("Own nation or duplicate estimate.", "values");
                if (value.ObservedDay > day) throw new ArgumentException("Observation is in the future.", "values");
                ordered[index] = value;
            }
            List<BulletinStrengthEstimate> list = new List<BulletinStrengthEstimate>();
            foreach (BulletinStrengthEstimate value in ordered) if (value != null) list.Add(value);
            if (list.Count == 0) throw new ArgumentException("At least one estimate is required.", "values");
            Day = day; Observer = observer; estimates = list.AsReadOnly();
        }
    }

    public sealed class InheritanceSphereBulletinModel
    {
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<BulletinIssue> issues;
        private readonly ReadOnlyCollection<string> dlcs;
        public IList<BulletinIssue> Issues { get { return issues; } }
        public IList<string> InstalledDlc { get { return dlcs; } }

        internal static int NationIndex(string value)
        {
            if (value == null) throw new ArgumentNullException("nation");
            int index = Array.IndexOf(Nations, value);
            if (index < 0) throw new ArgumentException("Unknown or empty nation.", "nation");
            return index;
        }

        public InheritanceSphereBulletinModel(IEnumerable<string> installedDlc, IEnumerable<BulletinIssue> history)
        {
            if (installedDlc == null) throw new ArgumentNullException("installedDlc");
            if (history == null) throw new ArgumentNullException("history");
            bool[] selected = new bool[Dlcs.Length];
            foreach (string value in installedDlc)
            {
                if (value == null) throw new ArgumentException("Null DLC.", "installedDlc");
                int index = Array.IndexOf(Dlcs, value);
                if (index < 0 || selected[index]) throw new ArgumentException("Unsupported or duplicate DLC.", "installedDlc");
                selected[index] = true;
            }
            List<string> orderedDlc = new List<string>();
            for (int i = 0; i < Dlcs.Length; i++) if (selected[i]) orderedDlc.Add(Dlcs[i]);
            List<BulletinIssue> orderedIssues = new List<BulletinIssue>();
            int lastDay = 0; string observer = null;
            foreach (BulletinIssue issue in history)
            {
                if (issue == null) throw new ArgumentException("Null issue.", "history");
                if (issue.Day <= lastDay || (observer != null && issue.Observer != observer))
                    throw new ArgumentException("Issues must increase and have one observer.", "history");
                if (orderedIssues.Count == 24) throw new ArgumentException("Archive exceeds 24 issues.", "history");
                orderedIssues.Add(issue); lastDay = issue.Day; observer = issue.Observer;
            }
            dlcs = orderedDlc.AsReadOnly(); issues = orderedIssues.AsReadOnly();
        }

        // Explicit issue creation; skipped dates do not fabricate missing observations.
        public InheritanceSphereBulletinModel Publish(int day, string observer, IEnumerable<BulletinStrengthEstimate> estimates)
        {
            BulletinIssue issue = new BulletinIssue(day, observer, estimates);
            List<BulletinIssue> next = new List<BulletinIssue>(issues);
            if (next.Count != 0 && (issue.Day <= next[next.Count - 1].Day || issue.Observer != next[0].Observer))
                throw new ArgumentException("Issue must be newer and use the same observer.", "day");
            if (next.Count == 24) next.RemoveAt(0);
            next.Add(issue);
            return new InheritanceSphereBulletinModel(dlcs, next);
        }

        public string Digest { get { return Hash(WriteXml(null)); } }
        public string ToXml() { return WriteXml(Digest); }

        private string WriteXml(string digest)
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("BulletinArchive"); writer.WriteAttributeString("version", "1");
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                writer.WriteStartElement("Dlc");
                foreach (string name in dlcs) { writer.WriteStartElement("Pack"); writer.WriteAttributeString("name", name); writer.WriteEndElement(); }
                writer.WriteEndElement();
                foreach (BulletinIssue issue in issues)
                {
                    writer.WriteStartElement("Issue"); writer.WriteAttributeString("day", Num(issue.Day)); writer.WriteAttributeString("observer", issue.Observer);
                    foreach (BulletinStrengthEstimate value in issue.Estimates)
                    {
                        writer.WriteStartElement("Estimate"); writer.WriteAttributeString("nation", value.Nation);
                        writer.WriteAttributeString("lower", Num(value.Lower)); writer.WriteAttributeString("upper", Num(value.Upper));
                        writer.WriteAttributeString("source", value.Source.ToString()); writer.WriteAttributeString("observedDay", Num(value.ObservedDay));
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }

        private static string Num(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder text = new StringBuilder(64);
                foreach (byte b in bytes) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }

        private static void Attributes(XmlElement node, params string[] names)
        {
            if (node.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!node.HasAttribute(name)) throw new FormatException("Missing attribute.");
            foreach (XmlAttribute attribute in node.Attributes)
                if (attribute.NamespaceURI.Length != 0 || Array.IndexOf(names, attribute.Name) < 0) throw new FormatException("Unexpected attribute.");
        }

        private static List<XmlElement> Children(XmlElement node)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode child in node.ChildNodes)
            {
                XmlElement element = child as XmlElement;
                if (element == null || element.NamespaceURI.Length != 0) throw new FormatException("Unexpected XML content.");
                result.Add(element);
            }
            return result;
        }

        private static int Integer(XmlElement node, string name)
        {
            int result;
            string text = node.GetAttribute(name);
            if (!Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out result) || Num(result) != text)
                throw new FormatException("Invalid integer.");
            return result;
        }

        public static InheritanceSphereBulletinModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 1000000) throw new ArgumentException("Invalid XML length.", "xml");
            if (xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported input.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            foreach (XmlNode node in document.ChildNodes)
                if (node.NodeType != XmlNodeType.Element && node.NodeType != XmlNodeType.XmlDeclaration)
                    throw new FormatException("Unexpected document content.");
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "BulletinArchive" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, "version", "sha256");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            string digest = root.GetAttribute("sha256");
            List<XmlElement> rootChildren = Children(root);
            if (rootChildren.Count == 0 || rootChildren[0].Name != "Dlc") throw new FormatException("Missing DLC list.");
            Attributes(rootChildren[0]);
            List<string> packs = new List<string>();
            foreach (XmlElement pack in Children(rootChildren[0]))
            {
                if (pack.Name != "Pack") throw new FormatException("Invalid DLC entry.");
                Attributes(pack, "name"); if (Children(pack).Count != 0) throw new FormatException("Unexpected DLC content.");
                packs.Add(pack.GetAttribute("name"));
            }
            List<BulletinIssue> history = new List<BulletinIssue>();
            for (int i = 1; i < rootChildren.Count; i++)
            {
                XmlElement issue = rootChildren[i];
                if (issue.Name != "Issue") throw new FormatException("Invalid issue.");
                Attributes(issue, "day", "observer");
                List<BulletinStrengthEstimate> estimates = new List<BulletinStrengthEstimate>();
                foreach (XmlElement estimate in Children(issue))
                {
                    if (estimate.Name != "Estimate") throw new FormatException("Invalid estimate.");
                    Attributes(estimate, "nation", "lower", "upper", "source", "observedDay");
                    if (Children(estimate).Count != 0) throw new FormatException("Unexpected estimate content.");
                    string sourceText = estimate.GetAttribute("source");
                    BulletinSource source;
                    if (sourceText == "Public") source = BulletinSource.Public;
                    else if (sourceText == "Envoy") source = BulletinSource.Envoy;
                    else if (sourceText == "Reconnaissance") source = BulletinSource.Reconnaissance;
                    else throw new FormatException("Invalid source.");
                    estimates.Add(new BulletinStrengthEstimate(estimate.GetAttribute("nation"), Integer(estimate, "lower"),
                        Integer(estimate, "upper"), source, Integer(estimate, "observedDay")));
                }
                history.Add(new BulletinIssue(Integer(issue, "day"), issue.GetAttribute("observer"), estimates));
            }
            InheritanceSphereBulletinModel model = new InheritanceSphereBulletinModel(packs, history);
            if (!String.Equals(model.Digest, digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
