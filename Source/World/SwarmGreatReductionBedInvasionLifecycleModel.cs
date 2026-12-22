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
    public enum GreatReductionBedStage
    {
        Emerged, MembraneExpansion, ValvesSuppressed, Sealed, Purified
    }

    // An independent, caller-driven lifecycle. Percentages are abstract coverage,
    // not game ticks, distances, costs, or a native save format.
    public sealed class SwarmGreatReductionBedInvasionLifecycleModel
    {
        private const int MaxValves = 256;
        private const int MaxXmlLength = 65536;
        private static readonly string[] DlcCatalog = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> valves;
        private readonly ReadOnlyCollection<string> suppressedValves;
        private readonly ReadOnlyCollection<string> enabledDlcs;

        public string BedId { get; private set; }
        public GreatReductionBedStage Stage { get; private set; }
        public int MembranePercent { get; private set; }
        public ReadOnlyCollection<string> Valves { get { return valves; } }
        public ReadOnlyCollection<string> SuppressedValves { get { return suppressedValves; } }
        public ReadOnlyCollection<string> EnabledDlcs { get { return enabledDlcs; } }

        private SwarmGreatReductionBedInvasionLifecycleModel(string bedId, GreatReductionBedStage stage,
            int membrane, IEnumerable<string> allValves, IEnumerable<string> suppressed, IEnumerable<string> dlcs)
        {
            ValidateId(bedId, "bedId");
            if (!Enum.IsDefined(typeof(GreatReductionBedStage), stage)) throw new ArgumentOutOfRangeException("stage");
            if (membrane < 0 || membrane > 100) throw new ArgumentOutOfRangeException("membrane");
            valves = ValidateIds(allValves, "allValves", true);
            suppressedValves = ValidateIds(suppressed, "suppressed", false);
            enabledDlcs = ValidateDlcs(dlcs);
            HashSet<string> known = new HashSet<string>(valves, StringComparer.Ordinal);
            foreach (string valve in suppressedValves)
                if (!known.Contains(valve)) throw new ArgumentException("Suppressed valve is not in the bed.", "suppressed");
            int count = suppressedValves.Count;
            if ((stage == GreatReductionBedStage.Emerged && (membrane != 0 || count != 0)) ||
                (stage == GreatReductionBedStage.MembraneExpansion && (membrane == 0 || count == valves.Count)) ||
                ((stage == GreatReductionBedStage.ValvesSuppressed || stage == GreatReductionBedStage.Sealed) &&
                    (membrane == 0 || count != valves.Count)) ||
                (stage == GreatReductionBedStage.Purified && (membrane != 0 || count != valves.Count)))
                throw new ArgumentException("Inconsistent lifecycle state.");
            BedId = bedId;
            Stage = stage;
            MembranePercent = membrane;
        }

        // At least one surrounding valve is required; the returned collections are defensive copies.
        public static SwarmGreatReductionBedInvasionLifecycleModel Emerge(string bedId,
            IEnumerable<string> valves, IEnumerable<string> enabledDlcs)
        {
            return new SwarmGreatReductionBedInvasionLifecycleModel(bedId, GreatReductionBedStage.Emerged,
                0, valves, new string[0], enabledDlcs);
        }

        public SwarmGreatReductionBedInvasionLifecycleModel ExpandMembrane(int newPercent)
        {
            if (Stage != GreatReductionBedStage.Emerged && Stage != GreatReductionBedStage.MembraneExpansion)
                throw new InvalidOperationException("Membrane expansion is no longer allowed.");
            if (newPercent <= MembranePercent || newPercent > 100) throw new ArgumentOutOfRangeException("newPercent");
            return new SwarmGreatReductionBedInvasionLifecycleModel(BedId, GreatReductionBedStage.MembraneExpansion,
                newPercent, valves, suppressedValves, enabledDlcs);
        }

        public SwarmGreatReductionBedInvasionLifecycleModel SuppressValve(string valveId)
        {
            ValidateId(valveId, "valveId");
            if (Stage != GreatReductionBedStage.MembraneExpansion) throw new InvalidOperationException("Valves cannot be suppressed in this stage.");
            if (!valves.Contains(valveId)) throw new ArgumentException("Unknown valve.", "valveId");
            if (suppressedValves.Contains(valveId)) throw new ArgumentException("Valve already suppressed.", "valveId");
            List<string> next = new List<string>(suppressedValves);
            next.Add(valveId);
            GreatReductionBedStage nextStage = GreatReductionBedStage.MembraneExpansion;
            if (next.Count == valves.Count) nextStage = GreatReductionBedStage.ValvesSuppressed;
            return new SwarmGreatReductionBedInvasionLifecycleModel(BedId, nextStage, MembranePercent, valves, next, enabledDlcs);
        }

        public SwarmGreatReductionBedInvasionLifecycleModel Seal()
        {
            if (Stage != GreatReductionBedStage.ValvesSuppressed) throw new InvalidOperationException("All valves must be suppressed first.");
            return new SwarmGreatReductionBedInvasionLifecycleModel(BedId, GreatReductionBedStage.Sealed,
                MembranePercent, valves, suppressedValves, enabledDlcs);
        }

        public SwarmGreatReductionBedInvasionLifecycleModel CompletePurification()
        {
            if (Stage != GreatReductionBedStage.Sealed) throw new InvalidOperationException("The bed must be sealed first.");
            return new SwarmGreatReductionBedInvasionLifecycleModel(BedId, GreatReductionBedStage.Purified,
                0, valves, suppressedValves, enabledDlcs);
        }

        private static void ValidateId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Invalid identifier length.", name);
            foreach (char c in value)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                    (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid identifier character.", name);
        }

        private static ReadOnlyCollection<string> ValidateIds(IEnumerable<string> values, string name, bool required)
        {
            if (values == null) throw new ArgumentNullException(name);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in values)
            {
                ValidateId(value, name);
                if (!seen.Add(value)) throw new ArgumentException("Duplicate identifier.", name);
                if (seen.Count > MaxValves) throw new ArgumentException("Too many valves.", name);
            }
            if (required && seen.Count == 0) throw new ArgumentException("At least one valve is required.", name);
            List<string> sorted = new List<string>(seen);
            sorted.Sort(StringComparer.Ordinal);
            return sorted.AsReadOnly();
        }

        private static ReadOnlyCollection<string> ValidateDlcs(IEnumerable<string> values)
        {
            if (values == null) throw new ArgumentNullException("enabledDlcs");
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in values)
            {
                if (value == null) throw new ArgumentNullException("enabledDlcs");
                if (Array.IndexOf(DlcCatalog, value) < 0) throw new ArgumentException("Unsupported DLC.", "enabledDlcs");
                if (!seen.Add(value)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
            }
            List<string> sorted = new List<string>();
            foreach (string value in DlcCatalog) if (seen.Contains(value)) sorted.Add(value);
            return sorted.AsReadOnly();
        }

        public string IntegrityDigest { get { return Hash(CanonicalXml(null)); } }
        public string ToXml() { return CanonicalXml(IntegrityDigest); }

        private string CanonicalXml(string digest)
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None };
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("GreatReductionBedLifecycle");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("bed", BedId);
                writer.WriteAttributeString("stage", Stage.ToString());
                writer.WriteAttributeString("membrane", MembranePercent.ToString(CultureInfo.InvariantCulture));
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                foreach (string valve in valves)
                {
                    writer.WriteStartElement("Valve");
                    writer.WriteAttributeString("id", valve);
                    writer.WriteAttributeString("suppressed", suppressedValves.Contains(valve) ? "true" : "false");
                    writer.WriteEndElement();
                }
                foreach (string dlc in enabledDlcs)
                {
                    writer.WriteStartElement("Dlc");
                    writer.WriteAttributeString("name", dlc);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }

        private static string Hash(string value)
        {
            byte[] bytes;
            using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
            StringBuilder result = new StringBuilder(64);
            foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return result.ToString();
        }

        public static SwarmGreatReductionBedInvasionLifecycleModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > MaxXmlLength) throw new InvalidDataException("Invalid XML length.");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxXmlLength };
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "GreatReductionBedLifecycle" || root.NamespaceURI.Length != 0 ||
                root.Attributes.Count != 5 || !root.HasAttribute("version") || root.GetAttribute("version") != "1" ||
                !root.HasAttribute("bed") || !root.HasAttribute("stage") || !root.HasAttribute("membrane") || !root.HasAttribute("sha256"))
                throw new InvalidDataException("Invalid root.");
            foreach (XmlNode node in document.ChildNodes)
                if (node != root && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace)
                    throw new InvalidDataException("Unexpected document content.");
            int membrane;
            string number = root.GetAttribute("membrane");
            if (!Int32.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out membrane) ||
                membrane < 0 || membrane > 100 || membrane.ToString(CultureInfo.InvariantCulture) != number)
                throw new InvalidDataException("Invalid membrane percentage.");
            GreatReductionBedStage stage;
            string stageText = root.GetAttribute("stage");
            if (!Enum.TryParse<GreatReductionBedStage>(stageText, false, out stage) ||
                !Enum.IsDefined(typeof(GreatReductionBedStage), stage) || stage.ToString() != stageText)
                throw new InvalidDataException("Invalid stage.");
            List<string> valves = new List<string>();
            List<string> suppressed = new List<string>();
            List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null || child.NamespaceURI.Length != 0 || child.HasChildNodes) throw new InvalidDataException("Invalid entry.");
                if (child.Name == "Valve" && child.Attributes.Count == 2 && child.HasAttribute("id") && child.HasAttribute("suppressed"))
                {
                    string id = child.GetAttribute("id");
                    string value = child.GetAttribute("suppressed");
                    if (value != "true" && value != "false") throw new InvalidDataException("Invalid suppression state.");
                    valves.Add(id);
                    if (value == "true") suppressed.Add(id);
                }
                else if (child.Name == "Dlc" && child.Attributes.Count == 1 && child.HasAttribute("name")) dlcs.Add(child.GetAttribute("name"));
                else throw new InvalidDataException("Unknown entry.");
            }
            SwarmGreatReductionBedInvasionLifecycleModel model = new SwarmGreatReductionBedInvasionLifecycleModel(
                root.GetAttribute("bed"), stage, membrane, valves, suppressed, dlcs);
            string expected = model.IntegrityDigest;
            string actual = root.GetAttribute("sha256");
            if (actual.Length != expected.Length) throw new InvalidDataException("Invalid digest.");
            int difference = 0;
            for (int i = 0; i < expected.Length; i++) difference |= expected[i] ^ actual[i];
            if (difference != 0) throw new InvalidDataException("Digest mismatch.");
            return model;
        }
    }
}
