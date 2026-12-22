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
    // Detached planning assumptions, not native game rules or existing def names.
    // Percentages use integer arithmetic, truncating towards zero.
    public sealed class IdeologyRitualQualityAndMemeSynergyModel
    {
        private static readonly string[] MemeIds = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Mixed", "GeneEthics" };
        private static readonly string[] DlcIds = { "Royalty", "Ideology", "Biotech", "Odyssey" };

        public string RitualMeme { get; private set; }
        public int BaseQuality { get; private set; }
        public ReadOnlyCollection<string> Memes { get; private set; }
        public ReadOnlyCollection<string> TargetMemes { get; private set; }
        public ReadOnlyCollection<string> ActiveDlcs { get; private set; }
        public bool IdeologyEnabled { get { return ActiveDlcs.Contains("Ideology"); } }

        public IdeologyRitualQualityAndMemeSynergyModel(string ritualMeme, int baseQuality,
            IEnumerable<string> memes, IEnumerable<string> targetMemes, IEnumerable<string> activeDlcs)
        {
            CheckChoice(ritualMeme, MemeIds, "ritualMeme");
            if (baseQuality < 0 || baseQuality > 100) throw new ArgumentOutOfRangeException("baseQuality");
            RitualMeme = ritualMeme;
            BaseQuality = baseQuality;
            Memes = CopyChoices(memes, MemeIds, "memes", false);
            TargetMemes = CopyChoices(targetMemes, MemeIds, "targetMemes", false);
            ActiveDlcs = CopyChoices(activeDlcs, DlcIds, "activeDlcs", true);
        }

        private static void CheckChoice(string value, string[] choices, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (Array.IndexOf(choices, value) < 0) throw new ArgumentException("Empty or unsupported value.", parameter);
        }

        private static ReadOnlyCollection<string> CopyChoices(IEnumerable<string> values, string[] choices, string parameter, bool allowEmpty)
        {
            if (values == null) throw new ArgumentNullException(parameter);
            List<string> copy = new List<string>();
            foreach (string value in values)
            {
                CheckChoice(value, choices, parameter);
                if (copy.Contains(value)) throw new ArgumentException("Duplicate value.", parameter);
                copy.Add(value);
            }
            if (!allowEmpty && copy.Count == 0) throw new ArgumentException("At least one value is required.", parameter);
            copy.Sort(StringComparer.Ordinal);
            return copy.AsReadOnly();
        }

        // Symmetric affinity: identical 100, Mixed with another meme 70,
        // GeneEthics with a culture 60, different cultures 40.
        public static int PairSynergy(string first, string second)
        {
            CheckChoice(first, MemeIds, "first");
            CheckChoice(second, MemeIds, "second");
            if (first == second) return 100;
            if (first == "Mixed" || second == "Mixed") return 70;
            if (first == "GeneEthics" || second == "GeneEthics") return 60;
            return 40;
        }

        // Mean of distinct unordered pairs; a single meme is fully coherent.
        public int MemeSynergy
        {
            get
            {
                if (!IdeologyEnabled) return 0;
                if (Memes.Count == 1) return 100;
                int sum = 0;
                int count = 0;
                for (int i = 0; i < Memes.Count; i++)
                    for (int j = i + 1; j < Memes.Count; j++)
                    { sum += PairSynergy(Memes[i], Memes[j]); count++; }
                return sum / count;
            }
        }

        // Mean affinity to the ritual determines a 0..20 bonus to base quality.
        public int RitualQuality
        {
            get
            {
                if (!IdeologyEnabled) return BaseQuality;
                int sum = 0;
                foreach (string meme in Memes) sum += PairSynergy(RitualMeme, meme);
                return Math.Min(100, BaseQuality + sum / Memes.Count / 5);
            }
        }

        // Jaccard distance of source and target sets, in percent. This is
        // symmetric and deliberately does not model a conversion probability.
        public int ConversionFriction
        {
            get
            {
                if (!IdeologyEnabled) return 0;
                int shared = 0;
                foreach (string meme in Memes) if (TargetMemes.Contains(meme)) shared++;
                int union = Memes.Count + TargetMemes.Count - shared;
                return 100 * (union - shared) / union;
            }
        }

        private static string Serialize(IdeologyRitualQualityAndMemeSynergyModel model, string digest)
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("ideologyRitualQualityAndMemeSynergy");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("ritualMeme", model.RitualMeme);
                writer.WriteAttributeString("baseQuality", model.BaseQuality.ToString(CultureInfo.InvariantCulture));
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                WriteValues(writer, "dlcs", "dlc", model.ActiveDlcs);
                WriteValues(writer, "memes", "meme", model.Memes);
                WriteValues(writer, "targetMemes", "meme", model.TargetMemes);
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        private static void WriteValues(XmlWriter writer, string container, string element, IEnumerable<string> values)
        {
            writer.WriteStartElement(container);
            foreach (string value in values) writer.WriteElementString(element, value);
            writer.WriteEndElement();
        }

        public string Digest
        {
            get
            {
                byte[] bytes = Encoding.UTF8.GetBytes(Serialize(this, null));
                using (SHA256 sha = SHA256.Create())
                {
                    StringBuilder result = new StringBuilder(64);
                    foreach (byte value in sha.ComputeHash(bytes)) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }

        public string ToXml() { return Serialize(this, Digest); }

        public static IdeologyRitualQualityAndMemeSynergyModel FromXml(string xml)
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
            if (root == null || root.Name != "ideologyRitualQualityAndMemeSynergy" || root.GetAttribute("version") != "1")
                throw new FormatException("Unsupported document.");
            int quality;
            if (!Int32.TryParse(root.GetAttribute("baseQuality"), NumberStyles.None, CultureInfo.InvariantCulture, out quality))
                throw new FormatException("Invalid quality.");
            IdeologyRitualQualityAndMemeSynergyModel model = new IdeologyRitualQualityAndMemeSynergyModel(
                root.GetAttribute("ritualMeme"), quality, ReadValues(root, "memes/meme"),
                ReadValues(root, "targetMemes/meme"), ReadValues(root, "dlcs/dlc"));
            // Enforces structure, ordering and digest as well as the value contract.
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal))
                throw new FormatException("Noncanonical document or digest mismatch.");
            return model;
        }

        private static List<string> ReadValues(XmlElement root, string path)
        {
            List<string> values = new List<string>();
            foreach (XmlNode node in root.SelectNodes(path)) values.Add(node.InnerText);
            return values;
        }
    }
}
