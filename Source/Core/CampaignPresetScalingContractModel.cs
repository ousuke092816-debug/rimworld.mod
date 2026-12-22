using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum CampaignScalingPreset { PeacefulSettlement, StandardSphere, FrontierHard }

    public sealed class CampaignDlcState
    {
        public string Name { get; private set; }
        public bool Detected { get; private set; }
        public bool Enabled { get; private set; }
        public bool Active { get { return Detected && Enabled; } }

        public CampaignDlcState(string name, bool detected, bool enabled)
        {
            CampaignPresetScalingContractModel.ValidateDlc(name);
            Name = name;
            Detected = detected;
            Enabled = enabled;
        }
    }

    // Detached contract: detection, timeouts, output validation and invocation belong to the caller.
    public sealed class CampaignPresetScalingContractModel
    {
        private static readonly string[] DlcNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly List<CampaignDlcState> dlcs;
        public CampaignScalingPreset Preset { get; private set; }
        public decimal SwarmPacing { get; private set; }
        public decimal DiplomacyGain { get; private set; }
        public decimal DelegatedCrisis { get; private set; }
        public bool LocalAiEnabled { get; private set; }
        public IList<CampaignDlcState> Dlcs { get { return dlcs.AsReadOnly(); } }
        public bool LocalAiFallbackToTemplate { get { return true; } }

        public CampaignPresetScalingContractModel(CampaignScalingPreset preset, decimal swarmPacing,
            decimal diplomacyGain, decimal delegatedCrisis, IEnumerable<CampaignDlcState> dlcs)
            : this(preset, swarmPacing, diplomacyGain, delegatedCrisis, dlcs, false) { }

        public CampaignPresetScalingContractModel(CampaignScalingPreset preset, decimal swarmPacing,
            decimal diplomacyGain, decimal delegatedCrisis, IEnumerable<CampaignDlcState> dlcs, bool localAiEnabled)
        {
            if (!Enum.IsDefined(typeof(CampaignScalingPreset), preset)) throw new ArgumentOutOfRangeException("preset");
            RequireRange(swarmPacing, 0.50m, 1.80m, "swarmPacing");
            RequireRange(diplomacyGain, 0.70m, 1.50m, "diplomacyGain");
            RequireRange(delegatedCrisis, 0.50m, 1.50m, "delegatedCrisis");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            Dictionary<string, CampaignDlcState> states = new Dictionary<string, CampaignDlcState>(StringComparer.Ordinal);
            foreach (CampaignDlcState state in dlcs)
            {
                if (state == null) throw new ArgumentException("Null DLC state.", "dlcs");
                ValidateDlc(state.Name);
                if (states.ContainsKey(state.Name)) throw new ArgumentException("Duplicate DLC state.", "dlcs");
                states.Add(state.Name, state);
            }
            if (states.Count != DlcNames.Length) throw new ArgumentException("All four DLC states are required.", "dlcs");
            this.dlcs = new List<CampaignDlcState>();
            foreach (string name in DlcNames) this.dlcs.Add(states[name]);
            Preset = preset; SwarmPacing = swarmPacing; DiplomacyGain = diplomacyGain;
            DelegatedCrisis = delegatedCrisis; LocalAiEnabled = localAiEnabled;
        }

        public static CampaignPresetScalingContractModel FromPreset(CampaignScalingPreset preset,
            IEnumerable<CampaignDlcState> dlcs, bool localAiEnabled)
        {
            switch (preset)
            {
                case CampaignScalingPreset.PeacefulSettlement:
                    return new CampaignPresetScalingContractModel(preset, 0.65m, 1.20m, 0.70m, dlcs, localAiEnabled);
                case CampaignScalingPreset.StandardSphere:
                    return new CampaignPresetScalingContractModel(preset, 1.00m, 1.00m, 1.00m, dlcs, localAiEnabled);
                case CampaignScalingPreset.FrontierHard:
                    return new CampaignPresetScalingContractModel(preset, 1.35m, 0.80m, 1.25m, dlcs, localAiEnabled);
                default: throw new ArgumentOutOfRangeException("preset");
            }
        }

        public static CampaignPresetScalingContractModel FromPreset(CampaignScalingPreset preset, IEnumerable<CampaignDlcState> dlcs)
        {
            return FromPreset(preset, dlcs, false);
        }

        public static CampaignPresetScalingContractModel CreateClamped(CampaignScalingPreset preset, decimal swarmPacing,
            decimal diplomacyGain, decimal delegatedCrisis, IEnumerable<CampaignDlcState> dlcs, bool localAiEnabled)
        {
            return new CampaignPresetScalingContractModel(preset, Clamp(swarmPacing, 0.50m, 1.80m),
                Clamp(diplomacyGain, 0.70m, 1.50m), Clamp(delegatedCrisis, 0.50m, 1.50m), dlcs, localAiEnabled);
        }

        // The caller must enforce local-only transport, deadlines and response validation itself.
        public bool MayUseLocalAiResult(bool localTransportConfirmed, bool completedWithinDeadline, bool responseValidated)
        {
            return LocalAiEnabled && localTransportConfirmed && completedWithinDeadline && responseValidated;
        }

        public CampaignDlcState GetDlc(string name)
        {
            ValidateDlc(name);
            foreach (CampaignDlcState state in dlcs) if (state.Name == name) return state;
            throw new InvalidOperationException("DLC state missing.");
        }

        internal static void ValidateDlc(string name)
        {
            if (name == null) throw new ArgumentNullException("name");
            foreach (string known in DlcNames) if (String.Equals(name, known, StringComparison.Ordinal)) return;
            throw new ArgumentException("Unsupported or empty DLC name.", "name");
        }

        private static decimal Clamp(decimal value, decimal min, decimal max)
        {
            return Math.Max(min, Math.Min(max, value));
        }
        private static void RequireRange(decimal value, decimal min, decimal max, string name)
        {
            if (value < min || value > max) throw new ArgumentOutOfRangeException(name);
        }

        // Digest covers the UTF-8 bytes of the canonical XML without the digest attribute.
        public string ComputeDigest()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(WriteXml(false));
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder hex = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return hex.ToString();
            }
        }
        public string ToXml() { return WriteXml(true); }
        private string WriteXml(bool includeDigest)
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("campaignPresetScaling");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("preset", Preset.ToString());
                writer.WriteAttributeString("swarm", SwarmPacing.ToString("0.############################", CultureInfo.InvariantCulture));
                writer.WriteAttributeString("diplomacy", DiplomacyGain.ToString("0.############################", CultureInfo.InvariantCulture));
                writer.WriteAttributeString("crisis", DelegatedCrisis.ToString("0.############################", CultureInfo.InvariantCulture));
                writer.WriteAttributeString("localAi", XmlConvert.ToString(LocalAiEnabled));
                if (includeDigest) writer.WriteAttributeString("sha256", ComputeDigest());
                foreach (CampaignDlcState state in dlcs)
                {
                    writer.WriteStartElement("dlc");
                    writer.WriteAttributeString("name", state.Name);
                    writer.WriteAttributeString("detected", XmlConvert.ToString(state.Detected));
                    writer.WriteAttributeString("enabled", XmlConvert.ToString(state.Enabled));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        public static CampaignPresetScalingContractModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("Empty XML.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 16384;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            foreach (XmlNode node in doc.ChildNodes)
                if (node.NodeType != XmlNodeType.Element && node.NodeType != XmlNodeType.XmlDeclaration)
                    throw new FormatException("Unexpected document content.");
            if (root == null || root.Name != "campaignPresetScaling" || root.NamespaceURI.Length != 0)
                throw new FormatException("Unexpected root.");
            RequireAttributes(root, "version", "preset", "swarm", "diplomacy", "crisis", "localAi", "sha256");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            CampaignScalingPreset preset;
            string presetText = root.GetAttribute("preset");
            if (!Enum.TryParse<CampaignScalingPreset>(presetText, false, out preset) ||
                !Enum.IsDefined(typeof(CampaignScalingPreset), preset) || preset.ToString() != presetText)
                throw new FormatException("Invalid preset.");
            List<CampaignDlcState> states = new List<CampaignDlcState>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType != XmlNodeType.Element) throw new FormatException("Unexpected XML content.");
                XmlElement element = (XmlElement)node;
                if (element.Name != "dlc" || element.NamespaceURI.Length != 0 || element.HasChildNodes)
                    throw new FormatException("Unexpected DLC content.");
                RequireAttributes(element, "name", "detected", "enabled");
                states.Add(new CampaignDlcState(element.GetAttribute("name"), ParseBool(element.GetAttribute("detected")), ParseBool(element.GetAttribute("enabled"))));
            }
            CampaignPresetScalingContractModel result = new CampaignPresetScalingContractModel(preset,
                ParseDecimal(root.GetAttribute("swarm")), ParseDecimal(root.GetAttribute("diplomacy")),
                ParseDecimal(root.GetAttribute("crisis")), states, ParseBool(root.GetAttribute("localAi")));
            string digest = root.GetAttribute("sha256");
            if (!String.Equals(digest, result.ComputeDigest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
        private static decimal ParseDecimal(string value)
        {
            decimal result;
            if (!Decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out result)) throw new FormatException("Invalid multiplier.");
            return result;
        }
        private static bool ParseBool(string value)
        {
            if (value == "true") return true;
            if (value == "false") return false;
            throw new FormatException("Invalid boolean.");
        }
        private static void RequireAttributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names)
            {
                XmlAttribute attribute = element.GetAttributeNode(name);
                if (attribute == null || attribute.NamespaceURI.Length != 0 || attribute.Value.Length == 0)
                    throw new FormatException("Missing or invalid attribute.");
            }
        }
    }
}
