using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum BlueprintCraftQuality { Awful, Poor, Normal, Good, Excellent, Masterwork, Legendary }

    // A supplied unlock is a caller assertion for this exact blueprint, not an external license lookup.
    public sealed class BlueprintCraftQualityModel
    {
        private static readonly int[] BaseWeights = { 1800, 2200, 3600, 1800, 500, 90, 10 };
        public string BlueprintId { get; private set; }
        public int ArtisanSkill { get; private set; }
        public int WorkshopTier { get; private set; }
        public bool BlueprintUnlocked { get; private set; }
        public int Seed { get; private set; }

        public BlueprintCraftQualityModel(string blueprintId, int artisanSkill, int workshopTier, bool blueprintUnlocked, int seed)
        {
            if (String.IsNullOrEmpty(blueprintId) || blueprintId.Length > 128) throw new ArgumentException("Blueprint ID must contain 1 to 128 ASCII token characters.", "blueprintId");
            foreach (char c in blueprintId)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid blueprint ID.", "blueprintId");
            if (artisanSkill < 0 || artisanSkill > 20) throw new ArgumentOutOfRangeException("artisanSkill");
            if (workshopTier < 1 || workshopTier > 3) throw new ArgumentOutOfRangeException("workshopTier");
            BlueprintId = blueprintId;
            ArtisanSkill = artisanSkill;
            WorkshopTier = workshopTier;
            BlueprintUnlocked = blueprintUnlocked;
            Seed = seed;
        }

        // Exact integer basis points. Improving skill or workshop can only move mass upward.
        public int[] GetWeights()
        {
            int score = ArtisanSkill + 2 * (WorkshopTier - 1);
            int shift = score / 8;
            int fraction = score % 8;
            int[] weights = new int[7];
            for (int i = 0; i < BaseWeights.Length; i++)
            {
                int moved = BaseWeights[i] * fraction / 8;
                int lower = Math.Min(6, i + shift);
                int upper = Math.Min(6, i + shift + 1);
                weights[lower] += BaseWeights[i] - moved;
                weights[upper] += moved;
            }
            return weights;
        }

        public float[] GetProbabilities()
        {
            int[] weights = GetWeights();
            float[] probabilities = new float[weights.Length];
            for (int i = 0; i < weights.Length; i++) probabilities[i] = weights[i] / 10000f;
            return probabilities;
        }

        public BlueprintCraftQuality Craft()
        {
            if (!BlueprintUnlocked) throw new InvalidOperationException("The cultural blueprint is locked.");
            uint value = unchecked((uint)Seed + 0x9e3779b9u);
            unchecked
            {
                value = (value ^ (value >> 16)) * 0x85ebca6bu;
                value = (value ^ (value >> 13)) * 0xc2b2ae35u;
                value ^= value >> 16;
            }
            int roll = (int)(value % 10000u);
            int[] weights = GetWeights();
            int cumulative = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                cumulative += weights[i];
                if (roll < cumulative) return (BlueprintCraftQuality)i;
            }
            throw new InvalidOperationException("Quality distribution is invalid.");
        }
    }

    public static class BlueprintCraftQualityXmlCodec
    {
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }

        private static string Encode(BlueprintCraftQualityModel state, string digest)
        {
            StringBuilder builder = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(builder, settings))
            {
                writer.WriteStartElement("BlueprintCraftQuality");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("blueprint", state.BlueprintId);
                writer.WriteAttributeString("skill", Number(state.ArtisanSkill));
                writer.WriteAttributeString("workshop", Number(state.WorkshopTier));
                writer.WriteAttributeString("unlocked", state.BlueprintUnlocked ? "true" : "false");
                writer.WriteAttributeString("seed", Number(state.Seed));
                if (digest != null) writer.WriteAttributeString("digest", digest);
                writer.WriteEndElement();
            }
            return builder.ToString();
        }

        public static string StateDigest(BlueprintCraftQualityModel state)
        {
            if (state == null) throw new ArgumentNullException("state");
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Encode(state, null)));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public static string Write(BlueprintCraftQualityModel state)
        {
            if (state == null) throw new ArgumentNullException("state");
            return Encode(state, StateDigest(state));
        }

        public static BlueprintCraftQualityModel Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 4096) throw new FormatException("XML is too large.");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 4096;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "BlueprintCraftQuality" || root.GetAttribute("version") != "1") throw new FormatException("Invalid quality state.");
            int skill, workshop, seed;
            if (!Int32.TryParse(root.GetAttribute("skill"), NumberStyles.Integer, CultureInfo.InvariantCulture, out skill) ||
                !Int32.TryParse(root.GetAttribute("workshop"), NumberStyles.Integer, CultureInfo.InvariantCulture, out workshop) ||
                !Int32.TryParse(root.GetAttribute("seed"), NumberStyles.Integer, CultureInfo.InvariantCulture, out seed)) throw new FormatException("Invalid numeric field.");
            string unlocked = root.GetAttribute("unlocked");
            if (unlocked != "true" && unlocked != "false") throw new FormatException("Invalid unlock field.");
            BlueprintCraftQualityModel state = new BlueprintCraftQualityModel(root.GetAttribute("blueprint"), skill, workshop, unlocked == "true", seed);
            if (!String.Equals(xml, Write(state), StringComparison.Ordinal)) throw new FormatException("State digest or canonical XML mismatch.");
            return state;
        }
    }
}
