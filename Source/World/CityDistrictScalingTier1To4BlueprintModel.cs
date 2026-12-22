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
    // Counts describe planned placements; actual game placement can fail.
    public sealed class CityDistrictScalingTier1To4BlueprintModel
    {
        public const int SchemaVersion = 9;
        private static readonly string[] Allowed = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlcs;
        public int Tier { get; private set; }
        public int MapSize { get { return 55 + 10 * Tier; } }
        public int MapWidth { get { return MapSize; } }
        public int MapHeight { get { return MapSize; } }
        public int BuildingCount { get { return Tier == 1 ? 4 : Tier == 2 ? 6 : Tier == 3 ? 10 : 13; } }
        public int MerchantCount { get { return Tier == 4 ? 2 : 1; } }
        public int GuardCount { get { return Tier; } }
        public int NpcCount { get { return MerchantCount + GuardCount + (Tier >= 2 ? 1 : 0); } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public string Digest { get { return Hash(Canonical(false)); } }

        public CityDistrictScalingTier1To4BlueprintModel(int tier, IEnumerable<string> selectedDlcs)
        {
            if (tier < 1 || tier > 4) throw new ArgumentOutOfRangeException("tier");
            if (selectedDlcs == null) throw new ArgumentNullException("selectedDlcs");
            bool[] flags = new bool[Allowed.Length];
            foreach (string name in selectedDlcs)
            {
                if (String.IsNullOrEmpty(name)) throw new ArgumentException("Empty DLC name.", "selectedDlcs");
                int index = Array.IndexOf(Allowed, name);
                if (index < 0 || flags[index]) throw new ArgumentException("Unsupported or duplicate DLC.", "selectedDlcs");
                flags[index] = true;
            }
            List<string> copy = new List<string>();
            for (int i = 0; i < Allowed.Length; i++) if (flags[i]) copy.Add(Allowed[i]);
            Tier = tier;
            dlcs = copy.AsReadOnly();
        }

        private string Canonical(bool includeDigest)
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("CityDistrictBlueprint");
                writer.WriteAttributeString("schemaVersion", SchemaVersion.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("tier", Tier.ToString(CultureInfo.InvariantCulture));
                if (includeDigest) writer.WriteAttributeString("digest", Digest);
                foreach (string name in dlcs)
                {
                    writer.WriteStartElement("Dlc");
                    writer.WriteAttributeString("name", name);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }
        public string ToXml() { return Canonical(true); }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static CityDistrictScalingTier1To4BlueprintModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 16384;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "CityDistrictBlueprint" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 3 || !root.HasAttribute("schemaVersion") || !root.HasAttribute("tier") || !root.HasAttribute("digest"))
                throw new FormatException("Invalid root or attributes.");
            if (root.GetAttribute("schemaVersion") != "9") throw new FormatException("Unsupported schema.");
            string tierText = root.GetAttribute("tier");
            int tier;
            if (!Int32.TryParse(tierText, NumberStyles.None, CultureInfo.InvariantCulture, out tier) || tier.ToString(CultureInfo.InvariantCulture) != tierText) throw new FormatException("Invalid tier.");
            List<string> names = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Dlc" || element.NamespaceURI.Length != 0 || element.Attributes.Count != 1 || !element.HasAttribute("name") || element.HasChildNodes) throw new FormatException("Invalid DLC element.");
                names.Add(element.GetAttribute("name"));
            }
            foreach (XmlNode node in doc.ChildNodes)
                if (node != root && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace) throw new FormatException("Unexpected document content.");
            CityDistrictScalingTier1To4BlueprintModel model = new CityDistrictScalingTier1To4BlueprintModel(tier, names);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
