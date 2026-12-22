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
    // Standalone planning policy, not a representation of native ritual rules.
    public sealed class IdeologyCompatibilitySnapshot
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Traditions = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Coalition", "Preservation" };
        private static readonly string[] Expansions = { "Royalty", "Ideology", "Biotech", "Odyssey" };

        public string Culture { get; private set; }
        public string Festival { get; private set; }
        public int BaseQuality { get; private set; }
        public ReadOnlyCollection<string> Memes { get; private set; }
        public ReadOnlyCollection<string> ActiveDlcs { get; private set; }
        public bool IdeologyEnabled { get { return ActiveDlcs.Contains("Ideology"); } }

        public IdeologyCompatibilitySnapshot(string culture, string festival, int baseQuality,
            IEnumerable<string> memes, IEnumerable<string> activeDlcs)
        {
            ValidateChoice(culture, Cultures, "culture");
            ValidateChoice(festival, Traditions, "festival");
            if (baseQuality < 0 || baseQuality > 100) throw new ArgumentOutOfRangeException("baseQuality");
            Culture = culture;
            Festival = festival;
            BaseQuality = baseQuality;
            Memes = CopyChoices(memes, Traditions, "memes", false);
            ActiveDlcs = CopyChoices(activeDlcs, Expansions, "activeDlcs", true);
        }

        private static void ValidateChoice(string value, string[] allowed, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.Length == 0 || Array.IndexOf(allowed, value) < 0)
                throw new ArgumentException("Unsupported or empty value.", parameter);
        }

        private static ReadOnlyCollection<string> CopyChoices(IEnumerable<string> values, string[] allowed, string parameter, bool allowEmpty)
        {
            if (values == null) throw new ArgumentNullException(parameter);
            List<string> copy = new List<string>();
            foreach (string value in values)
            {
                ValidateChoice(value, allowed, parameter);
                if (copy.Contains(value)) throw new ArgumentException("Duplicate value.", parameter);
                copy.Add(value);
            }
            if (!allowEmpty && copy.Count == 0) throw new ArgumentException("At least one value is required.", parameter);
            copy.Sort(StringComparer.Ordinal);
            return copy.AsReadOnly();
        }

        // Each selected meme scores +20 for a culture match and +20 for a
        // festival match; shared traditions score +10 against any culture.
        // The integer average is bounded at 40. These weights are assumptions.
        public int Compatibility
        {
            get
            {
                if (!IdeologyEnabled) return 0;
                int total = 0;
                foreach (string meme in Memes)
                {
                    if (meme == Culture) total += 20;
                    if (meme == "Coalition" || meme == "Preservation") total += 10;
                    if (meme == Festival) total += 20;
                }
                return total / Memes.Count;
            }
        }

        // Integer percentages avoid floating-point and locale variation.
        // A disabled expansion applies a neutral coefficient and no mood effect.
        public int QualityFactorPercent { get { return IdeologyEnabled ? 100 + Compatibility : 100; } }
        public int FestivalQuality { get { return IdeologyEnabled ? Math.Min(100, BaseQuality * QualityFactorPercent / 100) : BaseQuality; } }
        public int MoodOffset { get { return IdeologyEnabled ? (FestivalQuality - 50) / 10 : 0; } }

        private static string SerializeCore(IdeologyCompatibilitySnapshot snapshot, string digest)
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("ideologyCompatibility");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("culture", snapshot.Culture);
                writer.WriteAttributeString("festival", snapshot.Festival);
                writer.WriteAttributeString("baseQuality", snapshot.BaseQuality.ToString(CultureInfo.InvariantCulture));
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                writer.WriteStartElement("dlcs");
                foreach (string dlc in snapshot.ActiveDlcs) writer.WriteElementString("dlc", dlc);
                writer.WriteEndElement();
                writer.WriteStartElement("memes");
                foreach (string meme in snapshot.Memes) writer.WriteElementString("meme", meme);
                writer.WriteEndElement();
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        public string Digest
        {
            get
            {
                byte[] bytes = Encoding.UTF8.GetBytes(SerializeCore(this, null));
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(bytes);
                    StringBuilder result = new StringBuilder(64);
                    foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }

        public string ToXml() { return SerializeCore(this, Digest); }

        public static IdeologyCompatibilitySnapshot FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 32768) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "ideologyCompatibility" || root.GetAttribute("version") != "1")
                throw new FormatException("Unsupported document.");
            int quality;
            if (!Int32.TryParse(root.GetAttribute("baseQuality"), NumberStyles.None, CultureInfo.InvariantCulture, out quality))
                throw new FormatException("Invalid quality.");
            XmlNodeList dlcNodes = root.SelectNodes("dlcs/dlc");
            XmlNodeList memeNodes = root.SelectNodes("memes/meme");
            List<string> dlcs = new List<string>();
            List<string> memes = new List<string>();
            foreach (XmlNode node in dlcNodes) dlcs.Add(node.InnerText);
            foreach (XmlNode node in memeNodes) memes.Add(node.InnerText);
            IdeologyCompatibilitySnapshot snapshot = new IdeologyCompatibilitySnapshot(root.GetAttribute("culture"),
                root.GetAttribute("festival"), quality, memes, dlcs);
            // Exact regeneration rejects extra nodes, attributes, duplicate containers,
            // noncanonical order and any modified or missing digest.
            if (!String.Equals(xml, snapshot.ToXml(), StringComparison.Ordinal))
                throw new FormatException("Noncanonical document or digest mismatch.");
            return snapshot;
        }
    }
}
