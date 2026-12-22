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
    // A snapshot of the installed supported DLCs. Bit positions are stable in XML.
    public sealed class FourDlcSynergyEligibilityMatrixModel
    {
        private static readonly string[] Names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly int mask;
        private readonly ReadOnlyCollection<string> enabled;

        public FourDlcSynergyEligibilityMatrixModel(IEnumerable<string> enabledDlcs)
        {
            mask = ParseNames(enabledDlcs);
            enabled = NamesForMask(mask).AsReadOnly();
        }

        private FourDlcSynergyEligibilityMatrixModel(int value)
        {
            if (value < 0 || value > 15) throw new ArgumentOutOfRangeException("value");
            mask = value;
            enabled = NamesForMask(mask).AsReadOnly();
        }

        public int Mask { get { return mask; } }
        public ReadOnlyCollection<string> EnabledDlcs { get { return enabled; } }

        public static FourDlcSynergyEligibilityMatrixModel FromMask(int mask)
        {
            return new FourDlcSynergyEligibilityMatrixModel(mask);
        }

        // An empty requirement is valid for content available without DLC.
        public bool IsEligible(IEnumerable<string> requiredDlcs)
        {
            int required = ParseNames(requiredDlcs);
            return (mask & required) == required;
        }

        public string Digest { get { return ComputeDigest(mask); } }

        public string ToXml()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("FourDlcSynergyEligibility");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("sha256", Digest);
                foreach (string name in enabled) writer.WriteElementString("Dlc", name);
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        public static FourDlcSynergyEligibilityMatrixModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0) throw new ArgumentException("XML is empty.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "FourDlcSynergyEligibility" || root.NamespaceURI.Length != 0 ||
                root.Attributes.Count != 2 || root.GetAttribute("version") != "1" || !root.HasAttribute("sha256"))
                throw new FormatException("Invalid matrix root or attributes.");
            foreach (XmlNode node in document.ChildNodes)
                if (node != root && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace)
                    throw new FormatException("Unexpected document content.");
            List<string> names = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Dlc" || element.NamespaceURI.Length != 0 || element.HasAttributes ||
                    element.ChildNodes.Count != 1 || element.FirstChild.NodeType != XmlNodeType.Text)
                    throw new FormatException("Invalid DLC element.");
                names.Add(element.InnerText);
            }
            FourDlcSynergyEligibilityMatrixModel result = new FourDlcSynergyEligibilityMatrixModel(names);
            if (!String.Equals(root.GetAttribute("sha256"), result.Digest, StringComparison.Ordinal))
                throw new FormatException("Matrix digest mismatch.");
            return result;
        }

        private static int ParseNames(IEnumerable<string> names)
        {
            if (names == null) throw new ArgumentNullException("names");
            int value = 0;
            foreach (string name in names)
            {
                if (String.IsNullOrEmpty(name)) throw new ArgumentException("DLC name must be nonempty.", "names");
                int index = Array.IndexOf(Names, name);
                if (index < 0) throw new ArgumentException("Unsupported DLC name.", "names");
                int bit = 1 << index;
                if ((value & bit) != 0) throw new ArgumentException("Duplicate DLC name.", "names");
                value |= bit;
            }
            return value;
        }

        private static List<string> NamesForMask(int value)
        {
            List<string> result = new List<string>();
            for (int i = 0; i < Names.Length; i++) if ((value & (1 << i)) != 0) result.Add(Names[i]);
            return result;
        }

        // Domain-separated canonical payload, independent of XML formatting and DLC order.
        private static string ComputeDigest(int value)
        {
            byte[] bytes = Encoding.UTF8.GetBytes("FourDlcSynergyEligibility/v1/" + value.ToString(CultureInfo.InvariantCulture));
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
    }
}
