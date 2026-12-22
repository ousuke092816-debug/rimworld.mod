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
    public sealed class EarlyToEndgameSwarmScalingContractModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        public int Colonists { get; private set; }
        public int BasePoints { get; private set; }
        public int Pressure { get; private set; }
        public int Resistance { get; private set; }
        public int Year { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }

        public EarlyToEndgameSwarmScalingContractModel(int colonists, int basePoints, int pressure, int resistance, int year, IEnumerable<string> dlcs)
        {
            if (colonists < 0 || colonists > 1000000) throw new ArgumentOutOfRangeException("colonists");
            if (basePoints < 150 || basePoints > 10000) throw new ArgumentOutOfRangeException("basePoints");
            if (pressure < 0 || pressure > 100) throw new ArgumentOutOfRangeException("pressure");
            if (resistance < 0 || resistance > 100) throw new ArgumentOutOfRangeException("resistance");
            if (year < 1) throw new ArgumentOutOfRangeException("year");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> copy = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc == null) throw new ArgumentException("Null DLC.", "dlcs");
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                copy.Add(dlc);
            }
            copy.Sort(StringComparer.Ordinal);
            this.dlcs = copy.AsReadOnly();
            Colonists = colonists; BasePoints = basePoints; Pressure = pressure; Resistance = resistance; Year = year;
        }
        public decimal Multiplier
        {
            get { int t = Math.Max(0, Math.Min(12, Colonists - 6)); return ((12 - t) * 425m + t * 775m) / 12000m; }
        }
        public int AdjustedPoints
        {
            get { int t = Math.Max(0, Math.Min(12, Colonists - 6)); long raw = BasePoints + 10L * (Pressure + Resistance); long scaled = raw * ((12 - t) * 425L + t * 775L) / 12000L; return (int)Math.Max(150L, Math.Min(10000L, scaled)); }
        }
        public long EarlyCap
        {
            get { long mobilized = Math.Max(1L, 4L * Colonists / 5L); return 2L * (150L * mobilized * (100 - Resistance) / 100L); }
        }
        public int FinalPoints { get { return Year <= 2 ? (int)Math.Min(AdjustedPoints, EarlyCap) : AdjustedPoints; } }

        public string ToXml()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("SwarmScaling");
                writer.WriteAttributeString("colonists", XmlConvert.ToString(Colonists));
                writer.WriteAttributeString("basePoints", XmlConvert.ToString(BasePoints));
                writer.WriteAttributeString("pressure", XmlConvert.ToString(Pressure));
                writer.WriteAttributeString("resistance", XmlConvert.ToString(Resistance));
                writer.WriteAttributeString("year", XmlConvert.ToString(Year));
                foreach (string dlc in dlcs) writer.WriteElementString("Dlc", dlc);
                writer.WriteEndElement();
            }
            return text.ToString();
        }
        public string Sha256Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ToXml()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static EarlyToEndgameSwarmScalingContractModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "SwarmScaling" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 5) throw new FormatException("Invalid root.");
            string[] names = { "colonists", "basePoints", "pressure", "resistance", "year" };
            int[] values = new int[5];
            for (int i = 0; i < names.Length; i++)
            {
                if (!root.HasAttribute(names[i])) throw new FormatException("Missing attribute.");
                values[i] = XmlConvert.ToInt32(root.GetAttribute(names[i]));
            }
            List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Dlc" || element.NamespaceURI.Length != 0 || element.HasAttributes || element.ChildNodes.Count != 1 || element.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid DLC element.");
                dlcs.Add(element.InnerText);
            }
            foreach (XmlNode node in doc.ChildNodes)
                if (node != root && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace) throw new FormatException("Invalid document content.");
            return new EarlyToEndgameSwarmScalingContractModel(values[0], values[1], values[2], values[3], values[4], dlcs);
        }
    }
}