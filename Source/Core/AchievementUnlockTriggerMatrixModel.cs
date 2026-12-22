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
    public sealed class AchievementTriggerSnapshot
    {
        public string Category { get; private set; }
        public int Level { get; private set; }
        public int Threshold { get; private set; }
        public int Prerequisite { get; private set; }
        public int UnlockedDay { get; private set; }
        public bool Unlocked { get { return UnlockedDay >= 0; } }
        internal AchievementTriggerSnapshot(string category, int level, int threshold, int prerequisite, int day)
        { Category = category; Level = level; Threshold = threshold; Prerequisite = prerequisite; UnlockedDay = day; }
    }

    // This provisional matrix follows Sphere30AchievementsEvaluationModel; edges join consecutive levels.
    // Each evaluation is an observation, not an additive event; replays cannot add progress twice.
    public sealed class AchievementUnlockTriggerMatrixModel
    {
        private static readonly string[] Categories = { "Settlement", "Building", "Culture", "Diplomacy", "Survival", "Inheritance" };
        private static readonly int[,] Thresholds = { { 1, 3, 5, 10, 20 }, { 1, 10, 25, 50, 100 }, { 1, 5, 10, 25, 50 }, { 1, 5, 10, 20, 40 }, { 1, 30, 60, 180, 365 }, { 1, 3, 5, 10, 20 } };
        private static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<AchievementTriggerSnapshot> achievements;
        public int Day { get; private set; }
        public IList<string> Dlcs { get { return dlcs; } }
        public IList<AchievementTriggerSnapshot> Achievements { get { return achievements; } }

        private AchievementUnlockTriggerMatrixModel(int day, IList<string> packs, int[] dates)
        {
            Day = day;
            dlcs = new List<string>(packs).AsReadOnly();
            List<AchievementTriggerSnapshot> list = new List<AchievementTriggerSnapshot>();
            for (int i = 0; i < 30; i++)
                list.Add(new AchievementTriggerSnapshot(Categories[i / 5], i % 5 + 1, Thresholds[i / 5, i % 5], i % 5 == 0 ? -1 : i - 1, dates[i]));
            achievements = list.AsReadOnly();
        }

        public static AchievementUnlockTriggerMatrixModel Create(IEnumerable<string> enabledDlcs)
        {
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in enabledDlcs)
                if (String.IsNullOrEmpty(pack) || Array.IndexOf(Packs, pack) < 0 || !seen.Add(pack)) throw new ArgumentException("Invalid or duplicate DLC.", "enabledDlcs");
            List<string> sorted = new List<string>();
            foreach (string pack in Packs) if (seen.Contains(pack)) sorted.Add(pack);
            int[] dates = new int[30];
            for (int i = 0; i < dates.Length; i++) dates[i] = -1;
            return new AchievementUnlockTriggerMatrixModel(0, sorted, dates);
        }

        // Culture uses owned items, Diplomacy research, and Inheritance colonists, as in the existing provisional model.
        public AchievementUnlockTriggerMatrixModel Evaluate(int day, int colonists, int buildings, int research, int ownedItems)
        {
            if (day < Day) throw new ArgumentOutOfRangeException("day");
            if (colonists < 0) throw new ArgumentOutOfRangeException("colonists");
            if (buildings < 0) throw new ArgumentOutOfRangeException("buildings");
            if (research < 0) throw new ArgumentOutOfRangeException("research");
            if (ownedItems < 0) throw new ArgumentOutOfRangeException("ownedItems");
            int[] values = { colonists, buildings, ownedItems, research, day, colonists };
            int[] dates = new int[30];
            for (int i = 0; i < dates.Length; i++)
            {
                AchievementTriggerSnapshot a = achievements[i];
                dates[i] = a.UnlockedDay;
                if (dates[i] < 0 && values[i / 5] >= a.Threshold && (a.Prerequisite < 0 || dates[a.Prerequisite] >= 0)) dates[i] = day;
            }
            return new AchievementUnlockTriggerMatrixModel(day, dlcs, dates);
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("matrix");
                w.WriteAttributeString("version", "1");
                w.WriteAttributeString("day", Day.ToString(CultureInfo.InvariantCulture));
                foreach (string pack in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", pack); w.WriteEndElement(); }
                foreach (AchievementTriggerSnapshot a in achievements)
                {
                    w.WriteStartElement("achievement");
                    w.WriteAttributeString("category", a.Category);
                    w.WriteAttributeString("level", a.Level.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("day", a.UnlockedDay.ToString(CultureInfo.InvariantCulture));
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

        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }

        public static AchievementUnlockTriggerMatrixModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0) throw new ArgumentException("XML is required.", "xml");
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
            if (payload == null || payload.Name != "matrix" || payload.Attributes.Count != 2 || payload.GetAttribute("version") != "1" || !payload.HasAttribute("day")) throw new FormatException("Invalid matrix.");
            int day = ParseInt(payload.GetAttribute("day"));
            if (day < 0) throw new FormatException("Invalid day.");
            List<string> packs = new List<string>();
            List<XmlElement> entries = new List<XmlElement>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid entry.");
                if (e.Name == "dlc" && entries.Count == 0 && e.Attributes.Count == 1 && e.HasAttribute("name")) packs.Add(e.GetAttribute("name"));
                else if (e.Name == "achievement" && e.Attributes.Count == 3 && e.HasAttribute("category") && e.HasAttribute("level") && e.HasAttribute("day")) entries.Add(e);
                else throw new FormatException("Invalid entry.");
            }
            AchievementUnlockTriggerMatrixModel initial = Create(packs);
            if (entries.Count != 30) throw new FormatException("Expected 30 achievements.");
            int[] dates = new int[30];
            for (int i = 0; i < 30; i++)
            {
                XmlElement e = entries[i];
                dates[i] = ParseInt(e.GetAttribute("day"));
                if (e.GetAttribute("category") != Categories[i / 5] || ParseInt(e.GetAttribute("level")) != i % 5 + 1 || dates[i] < -1 || dates[i] > day) throw new FormatException("Invalid achievement.");
                if (dates[i] >= 0 && i % 5 != 0 && (dates[i - 1] < 0 || dates[i - 1] > dates[i])) throw new FormatException("Invalid prerequisite.");
                if (i / 5 == 4 && dates[i] >= 0 && dates[i] < Thresholds[4, i % 5]) throw new FormatException("Invalid survival day.");
            }
            AchievementUnlockTriggerMatrixModel result = new AchievementUnlockTriggerMatrixModel(day, initial.dlcs, dates);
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
}
