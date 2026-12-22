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
    // Detached snapshot; no game resources, diplomacy state, or save data are changed.
    public sealed class SwarmFourStageMembraneModel
    {
        private static readonly string[] NationCatalog = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] DlcCatalog = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> pactNations;
        private readonly ReadOnlyCollection<string> enabledDlcs;

        public int ThreatPoints { get; private set; }
        public int MembranePercent { get; private set; }
        public int ResearchPercent { get; private set; }
        public int Stage { get { return ThreatPoints >= 750 ? 4 : ThreatPoints >= 500 ? 3 : ThreatPoints >= 250 ? 2 : 1; } }
        public int UnlockedEncyclopediaTiers { get { return ResearchPercent / 25; } }
        public int PactBonusPoints { get { return pactNations.Count * 20; } }
        public int PlannedJointDefenseSuppression { get { return 140 + PactBonusPoints; } }
        public ReadOnlyCollection<string> PactNations { get { return pactNations; } }
        public ReadOnlyCollection<string> EnabledDlcs { get { return enabledDlcs; } }

        // Catalog order fixes serialization regardless of caller collection order.
        public SwarmFourStageMembraneModel(int threatPoints, int membranePercent, int researchPercent,
            IEnumerable<string> pactNations, IEnumerable<string> enabledDlcs)
        {
            RequireRange(threatPoints, 1000, "threatPoints");
            RequireRange(membranePercent, 100, "membranePercent");
            RequireRange(researchPercent, 100, "researchPercent");
            this.pactNations = ValidateSet(pactNations, NationCatalog, "pactNations");
            this.enabledDlcs = ValidateSet(enabledDlcs, DlcCatalog, "enabledDlcs");
            ThreatPoints = threatPoints;
            MembranePercent = membranePercent;
            ResearchPercent = researchPercent;
        }

        private static void RequireRange(int value, int maximum, string name)
        {
            if (value < 0 || value > maximum) throw new ArgumentOutOfRangeException(name);
        }

        private static ReadOnlyCollection<string> ValidateSet(IEnumerable<string> values, string[] catalog, string name)
        {
            if (values == null) throw new ArgumentNullException(name);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in values)
            {
                if (String.IsNullOrWhiteSpace(value) || Array.IndexOf(catalog, value) < 0)
                    throw new ArgumentException("Unknown or empty value.", name);
                if (!seen.Add(value)) throw new ArgumentException("Duplicate value.", name);
            }
            List<string> result = new List<string>();
            foreach (string value in catalog) if (seen.Contains(value)) result.Add(value);
            return result.AsReadOnly();
        }

        public bool IsEncyclopediaTierUnlocked(int threshold)
        {
            if (threshold != 25 && threshold != 50 && threshold != 75 && threshold != 100)
                throw new ArgumentOutOfRangeException("threshold");
            return ResearchPercent >= threshold;
        }

        // Absolute updates reject out-of-range values instead of silently clamping input.
        public SwarmFourStageMembraneModel WithProgress(int threatPoints, int membranePercent, int researchPercent)
        {
            return new SwarmFourStageMembraneModel(threatPoints, membranePercent, researchPercent, pactNations, enabledDlcs);
        }

        public SwarmFourStageMembraneModel WithPacts(IEnumerable<string> nations)
        {
            return new SwarmFourStageMembraneModel(ThreatPoints, MembranePercent, ResearchPercent, nations, enabledDlcs);
        }

        // Mirrors the detached numerical effects only; the caller handles the 150 silver cost.
        public SwarmFourStageMembraneModel ExecuteJointDefense()
        {
            return WithProgress(Math.Max(0, ThreatPoints - PlannedJointDefenseSuppression),
                Math.Max(0, MembranePercent - 15), ResearchPercent);
        }

        public string IntegrityDigest { get { return Digest(CanonicalXml(null)); } }

        public string ToXml() { return CanonicalXml(IntegrityDigest); }

        private string CanonicalXml(string digest)
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None };
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("SwarmFourStageMembrane");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("threat", ThreatPoints.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("membrane", MembranePercent.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("research", ResearchPercent.ToString(CultureInfo.InvariantCulture));
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                foreach (string nation in pactNations) { writer.WriteStartElement("Pact"); writer.WriteAttributeString("nation", nation); writer.WriteEndElement(); }
                foreach (string dlc in enabledDlcs) { writer.WriteStartElement("Dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                writer.WriteEndElement();
            }
            return text.ToString();
        }

        private static string Digest(string payload)
        {
            byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder result = new StringBuilder(64);
            foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return result.ToString();
        }

        private static int ReadNumber(XmlElement root, string name, int max)
        {
            string value = root.GetAttribute(name);
            int number;
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number) ||
                number < 0 || number > max || number.ToString(CultureInfo.InvariantCulture) != value)
                throw new InvalidDataException("Invalid " + name + ".");
            return number;
        }

        public static SwarmFourStageMembraneModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 16384) throw new InvalidDataException("Invalid XML length.");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 16384 };
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "SwarmFourStageMembrane" || root.NamespaceURI.Length != 0 ||
                root.Attributes.Count != 5 || !root.HasAttribute("version") || root.GetAttribute("version") != "1" ||
                !root.HasAttribute("threat") || !root.HasAttribute("membrane") || !root.HasAttribute("research") || !root.HasAttribute("sha256"))
                throw new InvalidDataException("Invalid root.");
            foreach (XmlNode node in document.ChildNodes)
                if (node != root && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace)
                    throw new InvalidDataException("Unexpected document content.");
            List<string> pacts = new List<string>();
            List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null || child.NamespaceURI.Length != 0 || child.Attributes.Count != 1 || child.HasChildNodes)
                    throw new InvalidDataException("Invalid entry.");
                if (child.Name == "Pact" && child.HasAttribute("nation")) pacts.Add(child.GetAttribute("nation"));
                else if (child.Name == "Dlc" && child.HasAttribute("name")) dlcs.Add(child.GetAttribute("name"));
                else throw new InvalidDataException("Unknown entry.");
            }
            SwarmFourStageMembraneModel model = new SwarmFourStageMembraneModel(ReadNumber(root, "threat", 1000),
                ReadNumber(root, "membrane", 100), ReadNumber(root, "research", 100), pacts, dlcs);
            string expected = model.IntegrityDigest;
            string supplied = root.GetAttribute("sha256");
            if (supplied.Length != expected.Length) throw new InvalidDataException("Invalid digest.");
            int difference = 0;
            for (int i = 0; i < expected.Length; i++) difference |= expected[i] ^ supplied[i];
            if (difference != 0) throw new InvalidDataException("Digest mismatch.");
            return model;
        }
    }
}
