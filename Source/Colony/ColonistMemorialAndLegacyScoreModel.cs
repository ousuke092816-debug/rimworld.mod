using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    // Scores are intentionally deterministic: each achievement contributes its points;
    // inherited prestige is the integer percentage of the total, rounded down.
    public sealed class MemorialAchievement
    {
        public string Id { get; private set; }
        public string Description { get; private set; }
        public int Points { get; private set; }

        public MemorialAchievement(string id, string description, int points)
        {
            Id = ColonistMemorialAndLegacyScoreModel.ValidateText(id, "id");
            Description = ColonistMemorialAndLegacyScoreModel.ValidateText(description, "description");
            if (points < 0 || points > 100000) throw new ArgumentOutOfRangeException("points");
            Points = points;
        }
    }

    public sealed class ColonistMemorialAndLegacyScoreModel
    {
        private readonly ReadOnlyCollection<MemorialAchievement> achievements;
        private readonly ReadOnlyCollection<string> dlcs;
        public string ColonistName { get; private set; }
        public int YearsOfService { get; private set; }
        public int InheritancePercent { get; private set; }
        public ReadOnlyCollection<MemorialAchievement> Achievements { get { return achievements; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public long LifetimeScore { get; private set; }
        public long InheritedPrestige { get; private set; }
        public string Epitaph { get; private set; }

        public ColonistMemorialAndLegacyScoreModel(string colonistName, int yearsOfService,
            int inheritancePercent, IEnumerable<MemorialAchievement> achievements, IEnumerable<string> dlcs)
        {
            ColonistName = ValidateText(colonistName, "colonistName");
            if (yearsOfService < 0 || yearsOfService > 10000) throw new ArgumentOutOfRangeException("yearsOfService");
            if (inheritancePercent < 0 || inheritancePercent > 100) throw new ArgumentOutOfRangeException("inheritancePercent");
            if (achievements == null) throw new ArgumentNullException("achievements");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            YearsOfService = yearsOfService;
            InheritancePercent = inheritancePercent;
            List<MemorialAchievement> entries = new List<MemorialAchievement>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            long score = 0;
            foreach (MemorialAchievement item in achievements)
            {
                if (item == null) throw new ArgumentException("Null achievement.", "achievements");
                if (!ids.Add(item.Id)) throw new ArgumentException("Duplicate achievement ID.", "achievements");
                if (entries.Count >= 10000) throw new ArgumentException("Too many achievements.", "achievements");
                entries.Add(item);
                score += item.Points;
            }
            entries.Sort(delegate(MemorialAchievement a, MemorialAchievement b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> expansions = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                string value = ValidateText(dlc, "dlcs");
                if (value != "Royalty" && value != "Ideology" && value != "Biotech" && value != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(value)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                expansions.Add(value);
            }
            expansions.Sort(StringComparer.Ordinal);
            this.achievements = entries.AsReadOnly();
            this.dlcs = expansions.AsReadOnly();
            LifetimeScore = score;
            InheritedPrestige = score * inheritancePercent / 100;
            Epitaph = ColonistName + " — " + yearsOfService.ToString(CultureInfo.InvariantCulture) +
                " years of service; " + score.ToString(CultureInfo.InvariantCulture) + " legacy points.";
        }

        internal static string ValidateText(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.Length == 0 || value.Length > 1024 || value.Trim() != value || String.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Text must be nonempty, trimmed, and at most 1024 characters.", parameter);
            try { XmlConvert.VerifyXmlChars(value); }
            catch (XmlException ex) { throw new ArgumentException("Invalid XML characters.", parameter, ex); }
            return value;
        }

        private string Payload()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("memorial");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("name", ColonistName);
                writer.WriteAttributeString("years", YearsOfService.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("inheritancePercent", InheritancePercent.ToString(CultureInfo.InvariantCulture));
                writer.WriteStartElement("dlcs");
                foreach (string dlc in dlcs) writer.WriteElementString("dlc", dlc);
                writer.WriteEndElement();
                writer.WriteStartElement("achievements");
                foreach (MemorialAchievement item in achievements)
                {
                    writer.WriteStartElement("achievement");
                    writer.WriteAttributeString("id", item.Id);
                    writer.WriteAttributeString("points", item.Points.ToString(CultureInfo.InvariantCulture));
                    writer.WriteString(item.Description);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        public string Digest
        {
            get
            {
                using (SHA256 hash = SHA256.Create())
                {
                    byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                    StringBuilder result = new StringBuilder(64);
                    foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }

        public string ToXml()
        {
            return "<memorialRecord digest=\"" + Digest + "\">" + Payload() + "</memorialRecord>";
        }

        public static ColonistMemorialAndLegacyScoreModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 12000000;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "memorialRecord" || root.Attributes.Count != 1 || !root.HasAttribute("digest"))
                throw new FormatException("Invalid record.");
            XmlNodeList payloads = root.ChildNodes;
            if (payloads.Count != 1 || payloads[0].NodeType != XmlNodeType.Element) throw new FormatException("Invalid payload.");
            XmlElement payload = (XmlElement)payloads[0];
            if (payload.Name != "memorial" || payload.Attributes.Count != 4 || payload.GetAttribute("version") != "1" ||
                !payload.HasAttribute("name") || !payload.HasAttribute("years") || !payload.HasAttribute("inheritancePercent") || payload.ChildNodes.Count != 2)
                throw new FormatException("Invalid memorial.");
            XmlElement d = payload.ChildNodes[0] as XmlElement;
            XmlElement a = payload.ChildNodes[1] as XmlElement;
            if (d == null || d.Name != "dlcs" || d.HasAttributes || a == null || a.Name != "achievements" || a.HasAttributes)
                throw new FormatException("Invalid lists.");
            List<string> expansions = new List<string>();
            foreach (XmlNode node in d.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "dlc" || e.HasAttributes || e.ChildNodes.Count != 1 || e.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid DLC.");
                expansions.Add(e.InnerText);
            }
            List<MemorialAchievement> entries = new List<MemorialAchievement>();
            foreach (XmlNode node in a.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "achievement" || e.Attributes.Count != 2 || !e.HasAttribute("id") || !e.HasAttribute("points") || e.ChildNodes.Count != 1 || e.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid achievement.");
                entries.Add(new MemorialAchievement(e.GetAttribute("id"), e.InnerText, ParseInt(e.GetAttribute("points"))));
            }
            ColonistMemorialAndLegacyScoreModel model = new ColonistMemorialAndLegacyScoreModel(payload.GetAttribute("name"), ParseInt(payload.GetAttribute("years")), ParseInt(payload.GetAttribute("inheritancePercent")), entries, expansions);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }

        private static int ParseInt(string value)
        {
            int result;
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result) || result.ToString(CultureInfo.InvariantCulture) != value)
                throw new FormatException("Invalid integer.");
            return result;
        }
    }
}
