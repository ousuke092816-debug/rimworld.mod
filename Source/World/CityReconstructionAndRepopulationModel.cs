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
    // Planning model: each percentage point costs baseCost * (100 + current progress) / 100,
    // rounded up. Return rate is limited by both reconstruction and safety.
    public sealed class CityReconstructionAndRepopulationModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        public string CityId { get; private set; }
        public int Progress { get; private set; }
        public int Safety { get; private set; }
        public int DisplacedPopulation { get; private set; }
        public int BaseCost { get; private set; }
        public IList<string> Dlcs { get { return dlcs; } }
        public int ReturnRate { get { return Math.Min(Progress, Safety); } }
        public int ReturnedPopulation { get { return (int)((long)DisplacedPopulation * ReturnRate / 100); } }

        public CityReconstructionAndRepopulationModel(string cityId, int progress, int safety,
            int displacedPopulation, int baseCost, IEnumerable<string> dlcs)
        {
            if (cityId == null) throw new ArgumentNullException("cityId");
            if (String.IsNullOrWhiteSpace(cityId) || cityId != cityId.Trim()) throw new ArgumentException("Invalid city identifier.", "cityId");
            try { XmlConvert.VerifyXmlChars(cityId); } catch (XmlException) { throw new ArgumentException("Invalid city identifier.", "cityId"); }
            if (progress < 0 || progress > 100) throw new ArgumentOutOfRangeException("progress");
            if (safety < 0 || safety > 100) throw new ArgumentOutOfRangeException("safety");
            if (displacedPopulation < 0 || displacedPopulation > 100000000) throw new ArgumentOutOfRangeException("displacedPopulation");
            if (baseCost < 1 || baseCost > 1000000) throw new ArgumentOutOfRangeException("baseCost");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> list = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                list.Add(dlc);
            }
            list.Sort(StringComparer.Ordinal);
            this.dlcs = list.AsReadOnly();
            CityId = cityId; Progress = progress; Safety = safety;
            DisplacedPopulation = displacedPopulation; BaseCost = baseCost;
        }

        public long CostTo(int targetProgress)
        {
            if (targetProgress < Progress || targetProgress > 100) throw new ArgumentOutOfRangeException("targetProgress");
            long cost = 0;
            for (int p = Progress; p < targetProgress; p++) cost += ((long)BaseCost * (100 + p) + 99) / 100;
            return cost;
        }

        public CityReconstructionAndRepopulationModel Advance(int targetProgress, long supplies)
        {
            if (supplies < 0) throw new ArgumentOutOfRangeException("supplies");
            if (CostTo(targetProgress) > supplies) throw new InvalidOperationException("Insufficient supplies.");
            return new CityReconstructionAndRepopulationModel(CityId, targetProgress, Safety, DisplacedPopulation, BaseCost, dlcs);
        }

        public CityReconstructionAndRepopulationModel WithSafety(int safety)
        {
            return new CityReconstructionAndRepopulationModel(CityId, Progress, safety, DisplacedPopulation, BaseCost, dlcs);
        }

        private string Payload()
        {
            StringBuilder builder = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(builder, settings))
            {
                writer.WriteStartElement("cityReconstruction");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("id", CityId);
                writer.WriteAttributeString("progress", XmlConvert.ToString(Progress));
                writer.WriteAttributeString("safety", XmlConvert.ToString(Safety));
                writer.WriteAttributeString("displaced", XmlConvert.ToString(DisplacedPopulation));
                writer.WriteAttributeString("baseCost", XmlConvert.ToString(BaseCost));
                foreach (string dlc in dlcs) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                writer.WriteEndElement();
            }
            return builder.ToString();
        }

        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string ToXml()
        {
            string payload = Payload();
            return "<reconstructionSnapshot digest=\"" + Digest() + "\">" + payload + "</reconstructionSnapshot>";
        }

        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }

        public static CityReconstructionAndRepopulationModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 1000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "reconstructionSnapshot") throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement data = (XmlElement)root.FirstChild;
            if (data.Name != "cityReconstruction") throw new FormatException("Invalid payload.");
            Attributes(data, "version", "id", "progress", "safety", "displaced", "baseCost");
            if (data.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<string> list = new List<string>();
            foreach (XmlNode node in data.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null || child.Name != "dlc" || child.HasChildNodes) throw new FormatException("Invalid DLC element.");
                Attributes(child, "name"); list.Add(child.GetAttribute("name"));
            }
            CityReconstructionAndRepopulationModel result = new CityReconstructionAndRepopulationModel(
                data.GetAttribute("id"), XmlConvert.ToInt32(data.GetAttribute("progress")), XmlConvert.ToInt32(data.GetAttribute("safety")),
                XmlConvert.ToInt32(data.GetAttribute("displaced")), XmlConvert.ToInt32(data.GetAttribute("baseCost")), list);
            if (!String.Equals(root.GetAttribute("digest"), result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
