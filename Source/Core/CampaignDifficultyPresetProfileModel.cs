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
    // Values are planning inputs; they do not alter game settings by themselves.
    public sealed class CampaignDifficultyPresetProfileModel
    {
        public string Id { get; private set; }
        public decimal RaidMultiplier { get; private set; }
        public decimal DiplomacySensitivity { get; private set; }
        public decimal DelegationAutomation { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get; private set; }

        // Multipliers and sensitivity: 0..10; automation: 0..1.
        public CampaignDifficultyPresetProfileModel(string id, decimal raidMultiplier,
            decimal diplomacySensitivity, decimal delegationAutomation, IEnumerable<string> dlcs)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id.Length > 80 || id.Trim() != id)
                throw new ArgumentException("Invalid preset ID.", "id");
            foreach (char c in id)
                if (!(c >= 'A' && c <= 'Z') && !(c >= 'a' && c <= 'z') &&
                    !(c >= '0' && c <= '9') && c != '_' && c != '-')
                    throw new ArgumentException("Invalid preset ID.", "id");
            CheckRange(raidMultiplier, 10m, "raidMultiplier");
            CheckRange(diplomacySensitivity, 10m, "diplomacySensitivity");
            CheckRange(delegationAutomation, 1m, "delegationAutomation");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> copy = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                copy.Add(dlc);
            }
            copy.Sort(StringComparer.Ordinal);
            Id = id;
            RaidMultiplier = raidMultiplier;
            DiplomacySensitivity = diplomacySensitivity;
            DelegationAutomation = delegationAutomation;
            Dlcs = copy.AsReadOnly();
        }

        private static void CheckRange(decimal value, decimal maximum, string name)
        {
            if (value < 0m || value > maximum) throw new ArgumentOutOfRangeException(name);
        }

        private static string Number(decimal value)
        {
            return value.ToString("G29", CultureInfo.InvariantCulture);
        }

        private string WriteXml(bool includeDigest)
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("CampaignDifficultyPreset");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("id", Id);
                writer.WriteAttributeString("raidMultiplier", Number(RaidMultiplier));
                writer.WriteAttributeString("diplomacySensitivity", Number(DiplomacySensitivity));
                writer.WriteAttributeString("delegationAutomation", Number(DelegationAutomation));
                if (includeDigest) writer.WriteAttributeString("sha256", ComputeDigest());
                foreach (string dlc in Dlcs) writer.WriteElementString("Dlc", dlc);
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        public string ComputeDigest()
        {
            byte[] data = Encoding.UTF8.GetBytes(WriteXml(false));
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string SerializeXml() { return WriteXml(true); }

        // Only the canonical form emitted by SerializeXml is accepted.
        public static CampaignDifficultyPresetProfileModel DeserializeXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 16384) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "CampaignDifficultyPreset" || root.NamespaceURI.Length != 0 ||
                root.Attributes.Count != 6 || root.GetAttribute("version") != "1")
                throw new FormatException("Invalid profile element.");
            List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Dlc" || element.NamespaceURI.Length != 0 ||
                    element.Attributes.Count != 0 || element.ChildNodes.Count != 1 ||
                    element.FirstChild.NodeType != XmlNodeType.Text)
                    throw new FormatException("Invalid DLC element.");
                dlcs.Add(element.InnerText);
            }
            decimal raid = decimal.Parse(root.GetAttribute("raidMultiplier"), NumberStyles.Float, CultureInfo.InvariantCulture);
            decimal diplomacy = decimal.Parse(root.GetAttribute("diplomacySensitivity"), NumberStyles.Float, CultureInfo.InvariantCulture);
            decimal automation = decimal.Parse(root.GetAttribute("delegationAutomation"), NumberStyles.Float, CultureInfo.InvariantCulture);
            CampaignDifficultyPresetProfileModel profile = new CampaignDifficultyPresetProfileModel(root.GetAttribute("id"), raid, diplomacy, automation, dlcs);
            if (!String.Equals(xml, profile.SerializeXml(), StringComparison.Ordinal))
                throw new FormatException("Noncanonical XML or digest mismatch.");
            return profile;
        }
    }
}

