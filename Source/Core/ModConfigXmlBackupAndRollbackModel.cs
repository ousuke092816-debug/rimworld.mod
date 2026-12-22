using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Pure contract: callers are responsible for durable, atomic file operations.
    public sealed class ModConfigXmlBackupAndRollbackModel
    {
        private readonly string modsConfig;
        private readonly string prefs;
        private readonly string modsDigest;
        private readonly string prefsDigest;
        private readonly ReadOnlyCollection<string> dlcs;

        public string ModsConfigXml { get { return modsConfig; } }
        public string PrefsXml { get { return prefs; } }
        public string ModsConfigSha256 { get { return modsDigest; } }
        public string PrefsSha256 { get { return prefsDigest; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }

        private ModConfigXmlBackupAndRollbackModel(string mods, string preferences, IList<string> supportedDlcs)
        {
            modsConfig = NormalizeXml(mods);
            prefs = NormalizeXml(preferences);
            modsDigest = Digest(modsConfig);
            prefsDigest = Digest(prefs);
            dlcs = new ReadOnlyCollection<string>(new List<string>(supportedDlcs));
        }

        public static ModConfigXmlBackupAndRollbackModel Capture(string modsConfigXml, string prefsXml, IEnumerable<string> activeDlcs)
        {
            if (activeDlcs == null) throw new ArgumentNullException("activeDlcs");
            List<string> items = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string value in activeDlcs)
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("DLC name is required.", "activeDlcs");
                if (value != value.Trim()) throw new ArgumentException("DLC name has surrounding whitespace.", "activeDlcs");
                string canonical;
                if (String.Equals(value, "Royalty", StringComparison.OrdinalIgnoreCase)) canonical = "Royalty";
                else if (String.Equals(value, "Ideology", StringComparison.OrdinalIgnoreCase)) canonical = "Ideology";
                else if (String.Equals(value, "Biotech", StringComparison.OrdinalIgnoreCase)) canonical = "Biotech";
                else if (String.Equals(value, "Odyssey", StringComparison.OrdinalIgnoreCase)) canonical = "Odyssey";
                else throw new ArgumentException("Unsupported DLC.", "activeDlcs");
                if (!seen.Add(canonical)) throw new ArgumentException("Duplicate DLC.", "activeDlcs");
                items.Add(canonical);
            }
            items.Sort(StringComparer.Ordinal);
            return new ModConfigXmlBackupAndRollbackModel(modsConfigXml, prefsXml, items);
        }

        public bool Verify(string currentModsConfigXml, string currentPrefsXml)
        {
            return Digest(NormalizeXml(currentModsConfigXml)) == modsDigest &&
                   Digest(NormalizeXml(currentPrefsXml)) == prefsDigest;
        }

        // A rollback is offered only after a reported failure and verification of both copies.
        public ModConfigXmlRollbackPlan CreateRollbackPlan(bool operationFailed, string backupModsConfigXml, string backupPrefsXml)
        {
            if (!operationFailed) throw new InvalidOperationException("Rollback requires a failed operation.");
            if (!Verify(backupModsConfigXml, backupPrefsXml)) throw new InvalidOperationException("Backup integrity check failed.");
            return new ModConfigXmlRollbackPlan(modsConfig, prefs, modsDigest, prefsDigest);
        }

        public string ToXml()
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("ModConfigBackup");
                writer.WriteAttributeString("version", "1");
                writer.WriteStartElement("Dlcs");
                foreach (string dlc in dlcs) writer.WriteElementString("Dlc", dlc);
                writer.WriteEndElement();
                WriteEntry(writer, "ModsConfig", modsConfig, modsDigest);
                WriteEntry(writer, "Prefs", prefs, prefsDigest);
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        public static ModConfigXmlBackupAndRollbackModel FromXml(string xml)
        {
            XmlDocument doc = ReadDocument(xml);
            XmlElement root = doc.DocumentElement;
            if (root.Name != "ModConfigBackup" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 1 || root.GetAttribute("version") != "1")
                throw new FormatException("Invalid backup header.");
            List<XmlElement> children = Elements(root);
            if (children.Count != 3 || children[0].Name != "Dlcs" || children[1].Name != "ModsConfig" || children[2].Name != "Prefs")
                throw new FormatException("Invalid backup entries.");
            XmlElement list = children[0];
            if (list.NamespaceURI.Length != 0 || list.Attributes.Count != 0) throw new FormatException("Invalid DLC list.");
            List<string> names = new List<string>();
            foreach (XmlElement element in Elements(list))
            {
                if (element.Name != "Dlc" || element.NamespaceURI.Length != 0 || element.Attributes.Count != 0) throw new FormatException("Invalid DLC entry.");
                names.Add(TextOnly(element));
            }
            string modHash;
            string prefsHash;
            string mods = ReadEntry(children[1], out modHash);
            string preferences = ReadEntry(children[2], out prefsHash);
            ModConfigXmlBackupAndRollbackModel result = Capture(mods, preferences, names);
            if (!String.Equals(result.modsDigest, modHash, StringComparison.Ordinal) || !String.Equals(result.prefsDigest, prefsHash, StringComparison.Ordinal))
                throw new FormatException("Backup digest mismatch.");
            return result;
        }

        private static void WriteEntry(XmlWriter writer, string name, string content, string hash)
        {
            writer.WriteStartElement(name);
            writer.WriteAttributeString("sha256", hash);
            writer.WriteString(content);
            writer.WriteEndElement();
        }

        private static string ReadEntry(XmlElement element, out string hash)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != 1 || !element.HasAttribute("sha256")) throw new FormatException("Invalid backup entry.");
            hash = element.GetAttribute("sha256");
            if (hash.Length != 64) throw new FormatException("Invalid digest.");
            for (int i = 0; i < hash.Length; i++)
                if (!((hash[i] >= '0' && hash[i] <= '9') || (hash[i] >= 'a' && hash[i] <= 'f'))) throw new FormatException("Invalid digest.");
            return TextOnly(element);
        }

        private static string TextOnly(XmlElement element)
        {
            foreach (XmlNode node in element.ChildNodes)
                if (node.NodeType != XmlNodeType.Text && node.NodeType != XmlNodeType.CDATA && node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.SignificantWhitespace)
                    throw new FormatException("Expected text only.");
            return element.InnerText;
        }

        private static List<XmlElement> Elements(XmlElement parent)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element != null) result.Add(element);
                else if (node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Unexpected backup content.");
            }
            return result;
        }

        private static XmlDocument ReadDocument(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 16 * 1024 * 1024;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            if (doc.DocumentElement == null) throw new FormatException("XML root is required.");
            return doc;
        }

        public static string NormalizeXml(string xml)
        {
            XmlDocument doc = ReadDocument(xml);
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                foreach (XmlNode node in doc.ChildNodes)
                    if (node.NodeType != XmlNodeType.XmlDeclaration) node.WriteTo(writer);
            }
            return output.ToString();
        }

        private static string Digest(string text)
        {
            byte[] bytes = new UTF8Encoding(false, true).GetBytes(text);
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
    }

    public sealed class ModConfigXmlRollbackPlan
    {
        public string ModsConfigXml { get; private set; }
        public string PrefsXml { get; private set; }
        public string ModsConfigSha256 { get; private set; }
        public string PrefsSha256 { get; private set; }

        internal ModConfigXmlRollbackPlan(string mods, string prefs, string modsHash, string prefsHash)
        {
            ModsConfigXml = mods;
            PrefsXml = prefs;
            ModsConfigSha256 = modsHash;
            PrefsSha256 = prefsHash;
        }
    }
}
