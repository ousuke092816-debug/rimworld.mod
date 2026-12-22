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
    // Scores and the duplicate window are editorial policy, not native game rules.
    public sealed class WorldGazetteArticle
    {
        public string Id { get; private set; }
        public string EventKey { get; private set; }
        public string Culture { get; private set; }
        public int Day { get; private set; }
        public int Impact { get; private set; }
        public int Urgency { get; private set; }
        public int Reach { get; private set; }
        public int Score { get { return Impact * 5 + Urgency * 3 + Reach * 2; } }

        public WorldGazetteArticle(string id, string eventKey, string culture, int day, int impact, int urgency, int reach)
        {
            Id = WorldGazetteHeadlinePriorityModel.Token(id, "id");
            EventKey = WorldGazetteHeadlinePriorityModel.Token(eventKey, "eventKey");
            Culture = WorldGazetteHeadlinePriorityModel.CultureName(culture);
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (impact < 0 || impact > 10) throw new ArgumentOutOfRangeException("impact");
            if (urgency < 0 || urgency > 10) throw new ArgumentOutOfRangeException("urgency");
            if (reach < 0 || reach > 10) throw new ArgumentOutOfRangeException("reach");
            Day = day; Impact = impact; Urgency = urgency; Reach = reach;
        }
        public string Template { get { return WorldGazetteHeadlinePriorityModel.TemplateFor(Culture); } }
    }

    public sealed class WorldGazetteHeadlinePriorityModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<WorldGazetteArticle> articles;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<WorldGazetteArticle> Articles { get { return articles; } }
        public int DuplicateWindowDays { get; private set; }

        public WorldGazetteHeadlinePriorityModel(IEnumerable<string> enabledDlcs, IEnumerable<WorldGazetteArticle> items, int duplicateWindowDays)
        {
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (items == null) throw new ArgumentNullException("items");
            if (duplicateWindowDays < 0 || duplicateWindowDays > 3650) throw new ArgumentOutOfRangeException("duplicateWindowDays");
            DuplicateWindowDays = duplicateWindowDays;
            List<string> d = new List<string>();
            foreach (string value in enabledDlcs)
            {
                if (value != "Royalty" && value != "Ideology" && value != "Biotech" && value != "Odyssey") throw new ArgumentException("Unsupported DLC.", "enabledDlcs");
                if (d.Contains(value)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
                d.Add(value);
            }
            d.Sort(StringComparer.Ordinal); dlcs = d.AsReadOnly();
            List<WorldGazetteArticle> a = new List<WorldGazetteArticle>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (WorldGazetteArticle item in items)
            {
                if (item == null) throw new ArgumentException("Null article.", "items");
                if (!ids.Add(item.Id)) throw new ArgumentException("Duplicate article ID.", "items");
                a.Add(item);
            }
            a.Sort(CompareArticles); articles = a.AsReadOnly();
        }
        private static int CompareArticles(WorldGazetteArticle x, WorldGazetteArticle y)
        {
            int c = y.Score.CompareTo(x.Score);
            if (c != 0) return c;
            c = y.Day.CompareTo(x.Day);
            if (c != 0) return c;
            return StringComparer.Ordinal.Compare(x.Id, y.Id);
        }
        // Higher priority wins; same event and culture within the window is suppressed.
        public ReadOnlyCollection<WorldGazetteArticle> SelectHeadlines()
        {
            List<WorldGazetteArticle> selected = new List<WorldGazetteArticle>();
            foreach (WorldGazetteArticle candidate in articles)
            {
                bool duplicate = false;
                foreach (WorldGazetteArticle previous in selected)
                    if (candidate.EventKey == previous.EventKey && candidate.Culture == previous.Culture && Math.Abs((long)candidate.Day - previous.Day) <= DuplicateWindowDays) { duplicate = true; break; }
                if (!duplicate) selected.Add(candidate);
            }
            return selected.AsReadOnly();
        }
        internal static string Token(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value.Trim() != value) throw new ArgumentException("Invalid token.", name);
            foreach (char c in value) if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '-' && c != '_' && c != '.') throw new ArgumentException("Invalid token.", name);
            return value;
        }
        internal static string CultureName(string value)
        {
            if (value == null) throw new ArgumentNullException("culture");
            switch (value) { case "Starmound": case "Irontree": case "Forge": case "Whitecrown": case "Tidering": case "Skymark": return value; default: throw new ArgumentException("Unsupported culture.", "culture"); }
        }
        public static string TemplateFor(string culture)
        {
            switch (CultureName(culture))
            {
                case "Starmound": return "Starmound: Remember the event: {0}";
                case "Irontree": return "Irontree: The community faces {0}";
                case "Forge": return "Forge: Respond to {0}";
                case "Whitecrown": return "Whitecrown: A formal account of {0}";
                case "Tidering": return "Tidering: Connections shaped by {0}";
                default: return "Skymark: New horizons after {0}";
            }
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("gazette"); w.WriteAttributeString("window", DuplicateWindowDays.ToString(CultureInfo.InvariantCulture));
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (WorldGazetteArticle a in articles)
                {
                    w.WriteStartElement("article"); w.WriteAttributeString("id", a.Id); w.WriteAttributeString("event", a.EventKey); w.WriteAttributeString("culture", a.Culture);
                    w.WriteAttributeString("day", a.Day.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("impact", a.Impact.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("urgency", a.Urgency.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("reach", a.Reach.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 h = SHA256.Create()) { byte[] bytes = h.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte v in bytes) b.Append(v.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        public static WorldGazetteHeadlinePriorityModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), settings)) doc.Load(r);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement data = root.FirstChild as XmlElement;
            if (data == null || data.Name != "gazette" || data.Attributes.Count != 1 || !data.HasAttribute("window")) throw new FormatException("Invalid gazette.");
            int window = ParseNumber(data.GetAttribute("window"));
            List<string> dlcs = new List<string>(); List<WorldGazetteArticle> items = new List<WorldGazetteArticle>();
            foreach (XmlNode node in data.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid entry.");
                if (e.Name == "dlc" && e.Attributes.Count == 1 && e.HasAttribute("name")) dlcs.Add(e.GetAttribute("name"));
                else if (e.Name == "article" && e.Attributes.Count == 7 && e.HasAttribute("id") && e.HasAttribute("event") && e.HasAttribute("culture") && e.HasAttribute("day") && e.HasAttribute("impact") && e.HasAttribute("urgency") && e.HasAttribute("reach"))
                    items.Add(new WorldGazetteArticle(e.GetAttribute("id"), e.GetAttribute("event"), e.GetAttribute("culture"), ParseNumber(e.GetAttribute("day")), ParseNumber(e.GetAttribute("impact")), ParseNumber(e.GetAttribute("urgency")), ParseNumber(e.GetAttribute("reach"))));
                else throw new FormatException("Invalid entry.");
            }
            WorldGazetteHeadlinePriorityModel result = new WorldGazetteHeadlinePriorityModel(dlcs, items, window);
            if (root.GetAttribute("digest") != result.Digest()) throw new FormatException("Digest mismatch.");
            return result;
        }
        private static int ParseNumber(string value) { int n; if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n.ToString(CultureInfo.InvariantCulture) != value) throw new FormatException("Invalid number."); return n; }
    }
}
