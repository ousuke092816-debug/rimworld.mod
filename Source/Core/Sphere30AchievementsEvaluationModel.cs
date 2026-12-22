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
    // Thresholds are provisional model policy, not native game rules.
    public sealed class Sphere30AchievementsEvaluationModel
    {
        private static readonly string[] Categories = { "Settlement", "Building", "Culture", "Diplomacy", "Survival", "Inheritance" };
        private static readonly int[,] Thresholds = { { 1, 3, 5, 10, 20 }, { 1, 10, 25, 50, 100 }, { 1, 5, 10, 25, 50 }, { 1, 5, 10, 20, 40 }, { 1, 30, 60, 180, 365 }, { 1, 3, 5, 10, 20 } };
        private static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<SphereAchievementSnapshot> achievements;
        public int Day { get; private set; }
        public IList<string> Dlcs { get { return dlcs; } }
        public IList<SphereAchievementSnapshot> Achievements { get { return achievements; } }

        private Sphere30AchievementsEvaluationModel(int day, IList<string> packs, IList<SphereAchievementSnapshot> records)
        {
            Day = day;
            dlcs = new ReadOnlyCollection<string>(new List<string>(packs));
            achievements = new ReadOnlyCollection<SphereAchievementSnapshot>(new List<SphereAchievementSnapshot>(records));
        }

        public static Sphere30AchievementsEvaluationModel Create(IEnumerable<string> enabledDlcs)
        {
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            HashSet<string> found = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in enabledDlcs)
            {
                if (String.IsNullOrEmpty(pack) || Array.IndexOf(Packs, pack) < 0 || !found.Add(pack)) throw new ArgumentException("Invalid or duplicate DLC.", "enabledDlcs");
            }
            List<string> ordered = new List<string>();
            foreach (string pack in Packs) if (found.Contains(pack)) ordered.Add(pack);
            List<SphereAchievementSnapshot> records = new List<SphereAchievementSnapshot>();
            for (int c = 0; c < 6; c++) for (int n = 0; n < 5; n++) records.Add(new SphereAchievementSnapshot(Categories[c], n + 1, Thresholds[c, n], -1, false));
            return new Sphere30AchievementsEvaluationModel(0, ordered, records);
        }

        // The input is an observation, not an event ledger. Achievement dates record first observed completion.
        // Diplomacy uses completed research and inheritance uses colonist count until domain-specific rules are approved.
        public Sphere30AchievementsEvaluationModel Evaluate(int day, int colonists, int buildings, int research, int ownedItems)
        {
            if (day < Day || colonists < 0 || buildings < 0 || research < 0 || ownedItems < 0) throw new ArgumentOutOfRangeException("day", "Day must not regress and all observations must be nonnegative.");
            int[] values = { colonists, buildings, ownedItems, research, day, colonists };
            List<SphereAchievementSnapshot> next = new List<SphereAchievementSnapshot>();
            for (int i = 0; i < achievements.Count; i++)
            {
                SphereAchievementSnapshot old = achievements[i];
                int achieved = old.AchievedDay;
                if (achieved < 0 && values[i / 5] >= old.Threshold) achieved = day;
                next.Add(new SphereAchievementSnapshot(old.Category, old.Level, old.Threshold, achieved, old.Pinned));
            }
            return new Sphere30AchievementsEvaluationModel(day, dlcs, next);
        }

        public Sphere30AchievementsEvaluationModel SetPinned(string category, int level, bool pinned)
        {
            int c = Array.IndexOf(Categories, category);
            if (c < 0 || level < 1 || level > 5) throw new ArgumentException("Unknown achievement.");
            List<SphereAchievementSnapshot> next = new List<SphereAchievementSnapshot>(achievements);
            int index = c * 5 + level - 1;
            SphereAchievementSnapshot old = next[index];
            next[index] = new SphereAchievementSnapshot(old.Category, old.Level, old.Threshold, old.AchievedDay, pinned);
            return new Sphere30AchievementsEvaluationModel(Day, dlcs, next);
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings();
            s.OmitXmlDeclaration = true;
            s.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("sphere30");
                w.WriteAttributeString("version", "1");
                w.WriteAttributeString("day", Day.ToString(CultureInfo.InvariantCulture));
                foreach (string pack in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", pack); w.WriteEndElement(); }
                foreach (SphereAchievementSnapshot a in achievements)
                {
                    w.WriteStartElement("achievement");
                    w.WriteAttributeString("category", a.Category);
                    w.WriteAttributeString("level", a.Level.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("day", a.AchievedDay.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("pinned", a.Pinned ? "true" : "false");
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }

        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder();
                foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        public string ToXml()
        {
            return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }

        public static Sphere30AchievementsEvaluationModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 100000;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement payload = root.FirstChild as XmlElement;
            if (payload == null || payload.Name != "sphere30" || payload.Attributes.Count != 2 || payload.GetAttribute("version") != "1" || !payload.HasAttribute("day")) throw new FormatException("Invalid payload.");
            int day = ParseInt(payload.GetAttribute("day"));
            if (day < 0) throw new FormatException("Invalid day.");
            List<string> packs = new List<string>();
            List<XmlElement> nodes = new List<XmlElement>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid entry.");
                if (e.Name == "dlc" && nodes.Count == 0 && e.Attributes.Count == 1 && e.HasAttribute("name")) packs.Add(e.GetAttribute("name"));
                else if (e.Name == "achievement" && e.Attributes.Count == 4 && e.HasAttribute("category") && e.HasAttribute("level") && e.HasAttribute("day") && e.HasAttribute("pinned")) nodes.Add(e);
                else throw new FormatException("Invalid entry.");
            }
            Sphere30AchievementsEvaluationModel initial = Create(packs);
            if (nodes.Count != 30) throw new FormatException("Expected 30 achievements.");
            List<SphereAchievementSnapshot> records = new List<SphereAchievementSnapshot>();
            for (int i = 0; i < 30; i++)
            {
                XmlElement e = nodes[i];
                SphereAchievementSnapshot expected = initial.achievements[i];
                int achieved = ParseInt(e.GetAttribute("day"));
                string pin = e.GetAttribute("pinned");
                if (e.GetAttribute("category") != expected.Category || ParseInt(e.GetAttribute("level")) != expected.Level || achieved < -1 || achieved > day || (pin != "true" && pin != "false")) throw new FormatException("Invalid achievement.");
                records.Add(new SphereAchievementSnapshot(expected.Category, expected.Level, expected.Threshold, achieved, pin == "true"));
            }
            Sphere30AchievementsEvaluationModel result = new Sphere30AchievementsEvaluationModel(day, initial.dlcs, records);
            if (!String.Equals(result.ToXml(), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return result;
        }

        private static int ParseInt(string text)
        {
            int value;
            if (!Int32.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid integer.");
            return value;
        }
    }

    public sealed class SphereAchievementSnapshot
    {
        public string Category { get; private set; }
        public int Level { get; private set; }
        public int Threshold { get; private set; }
        public int AchievedDay { get; private set; }
        public bool Achieved { get { return AchievedDay >= 0; } }
        public bool Pinned { get; private set; }
        internal SphereAchievementSnapshot(string category, int level, int threshold, int day, bool pinned)
        {
            Category = category; Level = level; Threshold = threshold; AchievedDay = day; Pinned = pinned;
        }
    }
}
