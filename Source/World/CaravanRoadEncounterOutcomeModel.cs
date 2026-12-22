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
    public enum CaravanEncounterTerrain { Road, Wilderness, Ruins }

    // Values use a common abstract unit; probabilities are basis points (0..10000).
    public sealed class CaravanEncounterChoice
    {
        public CaravanEncounterTerrain Terrain { get; private set; }
        public int SuccessBasisPoints { get; private set; }
        public int SuccessReward { get; private set; }
        public int FailureLoss { get; private set; }
        public decimal ExpectedReward { get { return (decimal)SuccessBasisPoints * SuccessReward / 10000m; } }
        public decimal ExpectedLoss { get { return (decimal)(10000 - SuccessBasisPoints) * FailureLoss / 10000m; } }
        public decimal ExpectedNet { get { return ExpectedReward - ExpectedLoss; } }

        public CaravanEncounterChoice(CaravanEncounterTerrain terrain, int successBasisPoints, int successReward, int failureLoss)
        {
            if (!Enum.IsDefined(typeof(CaravanEncounterTerrain), terrain)) throw new ArgumentOutOfRangeException("terrain");
            if (successBasisPoints < 0 || successBasisPoints > 10000) throw new ArgumentOutOfRangeException("successBasisPoints");
            if (successReward < 0 || successReward > 1000000) throw new ArgumentOutOfRangeException("successReward");
            if (failureLoss < 0 || failureLoss > 1000000) throw new ArgumentOutOfRangeException("failureLoss");
            Terrain = terrain; SuccessBasisPoints = successBasisPoints; SuccessReward = successReward; FailureLoss = failureLoss;
        }
    }

    public sealed class CaravanRoadEncounterOutcomeModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<CaravanEncounterChoice> choices;
        public string EncounterId { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<CaravanEncounterChoice> Choices { get { return choices; } }

        public CaravanRoadEncounterOutcomeModel(string encounterId, IEnumerable<string> dlcs, IEnumerable<CaravanEncounterChoice> choices)
        {
            if (String.IsNullOrWhiteSpace(encounterId)) throw new ArgumentException("Encounter ID is required.", "encounterId");
            if (encounterId != encounterId.Trim() || encounterId.Length > 128) throw new ArgumentException("Invalid encounter ID.", "encounterId");
            XmlConvert.VerifyXmlChars(encounterId);
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (choices == null) throw new ArgumentNullException("choices");
            List<string> d = new List<string>();
            foreach (string item in dlcs)
            {
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (d.Contains(item)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                d.Add(item);
            }
            d.Sort(StringComparer.Ordinal);
            List<CaravanEncounterChoice> c = new List<CaravanEncounterChoice>();
            bool[] seen = new bool[3];
            foreach (CaravanEncounterChoice choice in choices)
            {
                if (choice == null) throw new ArgumentException("Null choice.", "choices");
                int index = (int)choice.Terrain;
                if (seen[index]) throw new ArgumentException("Duplicate terrain.", "choices");
                seen[index] = true; c.Add(choice);
            }
            if (c.Count != 3) throw new ArgumentException("Exactly three terrain choices are required.", "choices");
            c.Sort(delegate(CaravanEncounterChoice a, CaravanEncounterChoice b) { return a.Terrain.CompareTo(b.Terrain); });
            EncounterId = encounterId; this.dlcs = d.AsReadOnly(); this.choices = c.AsReadOnly();
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("encounter"); w.WriteAttributeString("id", EncounterId);
                w.WriteStartElement("dlcs");
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("choices");
                foreach (CaravanEncounterChoice c in choices)
                {
                    w.WriteStartElement("choice"); w.WriteAttributeString("terrain", c.Terrain.ToString());
                    w.WriteAttributeString("success", c.SuccessBasisPoints.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("reward", c.SuccessReward.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("loss", c.FailureLoss.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }

        public string Digest
        {
            get
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                    StringBuilder b = new StringBuilder(64);
                    foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                    return b.ToString();
                }
            }
        }

        public string ToXml()
        {
            return "<caravanEncounter digest=\"" + Digest + "\">" + Payload() + "</caravanEncounter>";
        }

        private static void Check(XmlElement e, string name, int attributes)
        {
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attributes) throw new FormatException("Unexpected XML element or attributes: " + name);
        }
        private static string Attribute(XmlElement e, string name)
        {
            if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return e.GetAttribute(name);
        }
        private static List<XmlElement> Elements(XmlElement parent)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element != null) result.Add(element);
                else if (node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Unexpected XML content.");
            }
            return result;
        }
        private static int Number(string value)
        {
            int n;
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid number.");
            return n;
        }
        public static CaravanRoadEncounterOutcomeModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; Check(root, "caravanEncounter", 1); string digest = Attribute(root, "digest");
            List<XmlElement> outer = Elements(root); if (outer.Count != 1) throw new FormatException("Expected one encounter.");
            XmlElement encounter = outer[0]; Check(encounter, "encounter", 1); string id = Attribute(encounter, "id");
            List<XmlElement> sections = Elements(encounter); if (sections.Count != 2) throw new FormatException("Expected DLC and choices.");
            Check(sections[0], "dlcs", 0); Check(sections[1], "choices", 0);
            List<string> dlcs = new List<string>();
            foreach (XmlElement e in Elements(sections[0])) { Check(e, "dlc", 1); if (Elements(e).Count != 0) throw new FormatException("Unexpected DLC content."); dlcs.Add(Attribute(e, "name")); }
            List<CaravanEncounterChoice> choices = new List<CaravanEncounterChoice>();
            foreach (XmlElement e in Elements(sections[1]))
            {
                Check(e, "choice", 4); if (Elements(e).Count != 0) throw new FormatException("Unexpected choice content.");
                string terrain = Attribute(e, "terrain"); CaravanEncounterTerrain t;
                if (terrain == "Road") t = CaravanEncounterTerrain.Road;
                else if (terrain == "Wilderness") t = CaravanEncounterTerrain.Wilderness;
                else if (terrain == "Ruins") t = CaravanEncounterTerrain.Ruins;
                else throw new FormatException("Unknown terrain.");
                choices.Add(new CaravanEncounterChoice(t, Number(Attribute(e, "success")), Number(Attribute(e, "reward")), Number(Attribute(e, "loss"))));
            }
            CaravanRoadEncounterOutcomeModel model = new CaravanRoadEncounterOutcomeModel(id, dlcs, choices);
            if (!String.Equals(digest, model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
