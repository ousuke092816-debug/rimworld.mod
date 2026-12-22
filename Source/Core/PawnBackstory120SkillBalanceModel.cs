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
    public sealed class PawnBackstory120Entry
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Skills = { "Shooting", "Melee", "Construction", "Mining", "Cooking", "Plants", "Animals", "Crafting", "Artistic", "Medical", "Social", "Intellectual" };
        public string Culture { get; private set; }
        public string Id { get; private set; }
        public ReadOnlyDictionary<string, int> Offsets { get; private set; }
        public PawnBackstory120Entry(string culture, string id, IDictionary<string, int> offsets)
        {
            if (culture == null) throw new ArgumentNullException("culture");
            if (Array.IndexOf(Cultures, culture) < 0) throw new ArgumentException("Unknown culture.", "culture");
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id.Length > 128 || id.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid identifier.", "id");
            foreach (char c in id) if (!(c >= 'A' && c <= 'Z') && !(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.') throw new ArgumentException("Invalid identifier.", "id");
            if (offsets == null) throw new ArgumentNullException("offsets");
            if (offsets.Count == 0 || offsets.Count > Skills.Length) throw new ArgumentException("Invalid skill count.", "offsets");
            SortedDictionary<string, int> copy = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> pair in offsets)
            {
                if (pair.Key == null || Array.IndexOf(Skills, pair.Key) < 0) throw new ArgumentException("Unknown skill.", "offsets");
                if (pair.Value < -20 || pair.Value > 20 || pair.Value == 0) throw new ArgumentOutOfRangeException("offsets");
                copy.Add(pair.Key, pair.Value);
            }
            Culture = culture; Id = id; Offsets = new ReadOnlyDictionary<string, int>(copy);
        }
    }

    public sealed class PawnBackstory120SkillStatistics
    {
        public string Skill { get; private set; }
        public decimal Mean { get; private set; }
        public decimal Variance { get; private set; }
        public int ExtremeCount { get; private set; }
        internal PawnBackstory120SkillStatistics(string skill, decimal mean, decimal variance, int extremes)
        { Skill = skill; Mean = mean; Variance = variance; ExtremeCount = extremes; }
    }

    public sealed class PawnBackstory120SkillBalanceModel
    {
        private static readonly string[] Skills = { "Shooting", "Melee", "Construction", "Mining", "Cooking", "Plants", "Animals", "Crafting", "Artistic", "Medical", "Social", "Intellectual" };
        public ReadOnlyCollection<PawnBackstory120Entry> Stories { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get; private set; }
        public int ExtremeThreshold { get; private set; }
        public PawnBackstory120SkillBalanceModel(IEnumerable<PawnBackstory120Entry> stories, IEnumerable<string> dlcs, int extremeThreshold)
        {
            if (stories == null) throw new ArgumentNullException("stories");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (extremeThreshold < 1 || extremeThreshold > 20) throw new ArgumentOutOfRangeException("extremeThreshold");
            List<PawnBackstory120Entry> list = new List<PawnBackstory120Entry>();
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (PawnBackstory120Entry entry in stories)
            {
                if (entry == null || !ids.Add(entry.Id)) throw new ArgumentException("Null or duplicate story.", "stories");
                int count; counts.TryGetValue(entry.Culture, out count); counts[entry.Culture] = count + 1;
                list.Add(entry); if (list.Count > 120) throw new ArgumentException("Too many stories.", "stories");
            }
            if (list.Count != 120 || counts.Count != 6) throw new ArgumentException("Expected six cultures with twenty stories each.", "stories");
            foreach (int count in counts.Values) if (count != 20) throw new ArgumentException("Expected twenty stories per culture.", "stories");
            list.Sort(delegate(PawnBackstory120Entry a, PawnBackstory120Entry b) { int c = StringComparer.Ordinal.Compare(a.Culture, b.Culture); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Id, b.Id); });
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); List<string> packs = new List<string>();
            foreach (string dlc in dlcs)
            {
                if (dlc == null || (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") || !seen.Add(dlc)) throw new ArgumentException("Unknown or duplicate DLC.", "dlcs");
                packs.Add(dlc);
            }
            packs.Sort(StringComparer.Ordinal); Stories = list.AsReadOnly(); Dlcs = packs.AsReadOnly(); ExtremeThreshold = extremeThreshold;
        }
        // Missing offsets count as zero. Bounds and threshold are model policy, not native rules.
        public ReadOnlyCollection<PawnBackstory120SkillStatistics> Analyze()
        {
            List<PawnBackstory120SkillStatistics> result = new List<PawnBackstory120SkillStatistics>();
            foreach (string skill in Skills)
            {
                int sum = 0, squares = 0, extremes = 0;
                foreach (PawnBackstory120Entry entry in Stories) { int value; entry.Offsets.TryGetValue(skill, out value); sum += value; squares += value * value; if (Math.Abs(value) >= ExtremeThreshold) extremes++; }
                decimal mean = (decimal)sum / Stories.Count;
                result.Add(new PawnBackstory120SkillStatistics(skill, mean, (decimal)squares / Stories.Count - mean * mean, extremes));
            }
            return result.AsReadOnly();
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("balance"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("threshold", ExtremeThreshold.ToString(CultureInfo.InvariantCulture));
                foreach (string pack in Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", pack); w.WriteEndElement(); }
                foreach (PawnBackstory120Entry story in Stories)
                {
                    w.WriteStartElement("story"); w.WriteAttributeString("culture", story.Culture); w.WriteAttributeString("id", story.Id);
                    foreach (KeyValuePair<string, int> pair in story.Offsets) { w.WriteStartElement("skill"); w.WriteAttributeString("name", pair.Key); w.WriteAttributeString("offset", pair.Value.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        public static PawnBackstory120SkillBalanceModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 1000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement payload = (XmlElement)root.FirstChild;
            if (payload.Name != "balance" || payload.GetAttribute("version") != "1") throw new FormatException("Invalid balance.");
            int threshold = Int32.Parse(payload.GetAttribute("threshold"), NumberStyles.Integer, CultureInfo.InvariantCulture);
            List<string> packs = new List<string>(); List<PawnBackstory120Entry> stories = new List<PawnBackstory120Entry>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement element = node as XmlElement; if (element == null) throw new FormatException("Unexpected node.");
                if (element.Name == "dlc") packs.Add(element.GetAttribute("name"));
                else if (element.Name == "story")
                {
                    Dictionary<string, int> offsets = new Dictionary<string, int>(StringComparer.Ordinal);
                    foreach (XmlNode child in element.ChildNodes)
                    {
                        XmlElement skill = child as XmlElement; if (skill == null || skill.Name != "skill") throw new FormatException("Invalid skill.");
                        offsets.Add(skill.GetAttribute("name"), Int32.Parse(skill.GetAttribute("offset"), NumberStyles.Integer, CultureInfo.InvariantCulture));
                    }
                    stories.Add(new PawnBackstory120Entry(element.GetAttribute("culture"), element.GetAttribute("id"), offsets));
                }
                else throw new FormatException("Unexpected element.");
            }
            PawnBackstory120SkillBalanceModel model = new PawnBackstory120SkillBalanceModel(stories, packs, threshold);
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or altered snapshot.");
            return model;
        }
    }
}
