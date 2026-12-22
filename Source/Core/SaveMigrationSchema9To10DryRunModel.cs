using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    /// <summary>An immutable, validated XML snapshot for migration rehearsal.</summary>
    public sealed class SaveMigrationSchema9To10Snapshot
    {
        private readonly string xml;
        // Keep the original string reference independently of the public XML/digest pair.
        private readonly string originalXml;
        private readonly string digest;
        private readonly int schemaVersion;
        private readonly string dlc;

        internal SaveMigrationSchema9To10Snapshot(string normalizedXml, int version, string contentDlc)
        {
            xml = normalizedXml;
            originalXml = normalizedXml;
            schemaVersion = version;
            dlc = contentDlc;
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(xml));
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) builder.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                digest = builder.ToString();
            }
        }

        public string Xml { get { return xml; } }
        public string Digest { get { return digest; } }
        public int SchemaVersion { get { return schemaVersion; } }
        public string Dlc { get { return dlc; } }

        internal void VerifyOriginalXml()
        {
            if (!String.Equals(xml, originalXml, StringComparison.Ordinal))
                throw new InvalidOperationException("Snapshot XML changed after parsing.");
        }
    }

    /// <summary>Validates and rehearses a version change without interpreting unknown XML.</summary>
    public static class SaveMigrationSchema9To10DryRunModel
    {
        public static SaveMigrationSchema9To10Snapshot Parse(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlDocument document = Load(xml);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "save" || root.NamespaceURI.Length != 0)
                throw new FormatException("Expected an unqualified save root.");
            string versionText = root.GetAttribute("schemaVersion");
            int version;
            if (!Int32.TryParse(versionText, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out version) || (versionText != "9" && versionText != "10"))
                throw new FormatException("Schema version must be 9 or 10.");
            string dlc = root.GetAttribute("dlc");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                throw new FormatException("Unsupported DLC.");
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "entry" || element.NamespaceURI.Length != 0) continue;
                string key = element.GetAttribute("key");
                if (String.IsNullOrWhiteSpace(key) || key != key.Trim()) throw new FormatException("Entry key is required and must not have surrounding whitespace.");
                if (!keys.Add(key)) throw new FormatException("Duplicate entry key.");
                if (!element.HasAttribute("value") || String.IsNullOrWhiteSpace(element.GetAttribute("value"))) throw new FormatException("Entry value is required.");
            }
            return new SaveMigrationSchema9To10Snapshot(Serialize(document), version, dlc);
        }

        public static SaveMigrationSchema9To10Snapshot DryRun(SaveMigrationSchema9To10Snapshot source)
        {
            if (source == null) throw new ArgumentNullException("source");
            if (source.SchemaVersion != 9) throw new ArgumentOutOfRangeException("source", "Expected schema 9.");
            SaveMigrationSchema9To10Snapshot checkedSource = Parse(source.Xml);
            if (!String.Equals(source.Digest, checkedSource.Digest, StringComparison.Ordinal)) throw new InvalidOperationException("Snapshot digest mismatch.");
            source.VerifyOriginalXml();
            XmlDocument document = Load(source.Xml);
            document.DocumentElement.SetAttribute("schemaVersion", "10");
            SaveMigrationSchema9To10Snapshot result = Parse(Serialize(document));
            XmlDocument verify = Load(result.Xml);
            verify.DocumentElement.SetAttribute("schemaVersion", "9");
            if (!String.Equals(source.Xml, Serialize(verify), StringComparison.Ordinal)) throw new InvalidOperationException("Migration did not preserve the source document.");
            return result;
        }

        private static XmlDocument Load(string xml)
        {
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            document.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            return document;
        }

        private static string Serialize(XmlDocument document)
        {
            StringBuilder result = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(result, settings)) document.DocumentElement.WriteTo(writer);
            return result.ToString();
        }
    }
}
