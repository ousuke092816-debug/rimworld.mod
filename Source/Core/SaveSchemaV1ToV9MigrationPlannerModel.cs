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
    // This model plans transitions; it does not transform real save data.
    public sealed class SaveSchemaV1ToV9MigrationPlannerModel
    {
        public sealed class Snapshot
        {
            private readonly ReadOnlyCollection<string> dlcs;
            private readonly ReadOnlyDictionary<string, string> fields;
            public int Version { get; private set; }
            public IList<string> Dlcs { get { return dlcs; } }
            public IDictionary<string, string> Fields { get { return fields; } }

            public Snapshot(int version, IEnumerable<string> dlcs, IEnumerable<KeyValuePair<string, string>> fields)
            {
                CheckVersion(version);
                if (dlcs == null) throw new ArgumentNullException("dlcs");
                if (fields == null) throw new ArgumentNullException("fields");
                List<string> d = new List<string>();
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (string item in dlcs)
                {
                    if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey")
                        throw new ArgumentException("Unsupported DLC.", "dlcs");
                    if (!seen.Add(item)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                    d.Add(item);
                }
                d.Sort(StringComparer.Ordinal);
                SortedDictionary<string, string> f = new SortedDictionary<string, string>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, string> item in fields)
                {
                    CheckText(item.Key, "fields");
                    CheckText(item.Value, "fields");
                    XmlConvert.VerifyXmlChars(item.Key);
                    XmlConvert.VerifyXmlChars(item.Value);
                    if (f.ContainsKey(item.Key)) throw new ArgumentException("Duplicate field.", "fields");
                    f.Add(item.Key, item.Value);
                }
                Version = version;
                this.dlcs = d.AsReadOnly();
                this.fields = new ReadOnlyDictionary<string, string>(f);
            }
        }

        public sealed class Plan
        {
            private readonly ReadOnlyCollection<int> versions;
            public Snapshot Original { get; private set; }
            public IList<int> Versions { get { return versions; } }
            public string BackupDigest { get; private set; }
            internal Plan(Snapshot original, List<int> versions)
            {
                Original = original;
                this.versions = versions.AsReadOnly();
                BackupDigest = Digest(original);
            }
            // A matching digest proves only that the supplied snapshot equals the recorded backup.
            public bool VerifyRollback(Snapshot restored)
            {
                if (restored == null) throw new ArgumentNullException("restored");
                return String.Equals(BackupDigest, Digest(restored), StringComparison.Ordinal);
            }
            public Snapshot Rollback(Snapshot backup)
            {
                if (!VerifyRollback(backup)) throw new InvalidOperationException("Backup integrity check failed.");
                return backup;
            }
        }

        public static Plan CreatePlan(Snapshot original, int targetVersion)
        {
            if (original == null) throw new ArgumentNullException("original");
            CheckVersion(targetVersion);
            if (targetVersion < original.Version) throw new ArgumentException("Downgrades are unsupported.", "targetVersion");
            List<int> versions = new List<int>();
            for (int i = original.Version; i <= targetVersion; i++) versions.Add(i);
            return new Plan(original, versions);
        }

        public static string Serialize(Snapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            StringBuilder builder = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(builder, settings))
            {
                writer.WriteStartElement("SaveHeader");
                writer.WriteAttributeString("version", snapshot.Version.ToString(CultureInfo.InvariantCulture));
                writer.WriteStartElement("Dlcs");
                foreach (string dlc in snapshot.Dlcs) writer.WriteElementString("Dlc", dlc);
                writer.WriteEndElement();
                writer.WriteStartElement("Fields");
                foreach (KeyValuePair<string, string> field in snapshot.Fields)
                {
                    writer.WriteStartElement("Field");
                    writer.WriteAttributeString("key", field.Key);
                    writer.WriteString(field.Value);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
                writer.WriteEndElement();
            }
            return builder.ToString();
        }

        public static Snapshot Deserialize(string xml)
        {
            CheckText(xml, "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "SaveHeader" || root.Attributes.Count != 1 || !root.HasAttribute("version")) throw new FormatException("Invalid root.");
            int version;
            if (!Int32.TryParse(root.GetAttribute("version"), NumberStyles.None, CultureInfo.InvariantCulture, out version)) throw new FormatException("Invalid version.");
            if (root.ChildNodes.Count != 2 || root.ChildNodes[0].Name != "Dlcs" || root.ChildNodes[1].Name != "Fields") throw new FormatException("Invalid sections.");
            XmlElement ds = root.ChildNodes[0] as XmlElement;
            XmlElement fs = root.ChildNodes[1] as XmlElement;
            if (ds == null || fs == null || ds.Attributes.Count != 0 || fs.Attributes.Count != 0) throw new FormatException("Invalid sections.");
            List<string> dlcs = new List<string>();
            List<KeyValuePair<string, string>> fields = new List<KeyValuePair<string, string>>();
            foreach (XmlNode node in ds.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "Dlc" || e.Attributes.Count != 0 || HasElementChildren(e)) throw new FormatException("Invalid DLC.");
                dlcs.Add(e.InnerText);
            }
            foreach (XmlNode node in fs.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "Field" || e.Attributes.Count != 1 || !e.HasAttribute("key") || HasElementChildren(e)) throw new FormatException("Invalid field.");
                fields.Add(new KeyValuePair<string, string>(e.GetAttribute("key"), e.InnerText));
            }
            return new Snapshot(version, dlcs, fields);
        }

        private static bool HasElementChildren(XmlElement element)
        {
            foreach (XmlNode node in element.ChildNodes)
                if (node.NodeType != XmlNodeType.Text && node.NodeType != XmlNodeType.CDATA && node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.SignificantWhitespace) return true;
            return false;
        }
        public static string Digest(Snapshot snapshot)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Serialize(snapshot));
            using (SHA256 hash = SHA256.Create())
            {
                byte[] result = hash.ComputeHash(bytes);
                StringBuilder output = new StringBuilder(64);
                foreach (byte b in result) output.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return output.ToString();
            }
        }
        public static bool VerifyIntegrity(Snapshot snapshot, string expectedDigest)
        {
            CheckText(expectedDigest, "expectedDigest");
            if (expectedDigest.Length != 64) throw new ArgumentException("Invalid digest.", "expectedDigest");
            foreach (char c in expectedDigest) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) throw new ArgumentException("Invalid digest.", "expectedDigest");
            return String.Equals(Digest(snapshot), expectedDigest, StringComparison.Ordinal);
        }
        private static void CheckVersion(int version)
        {
            if (version < 1 || version > 9) throw new ArgumentOutOfRangeException("version");
        }
        private static void CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("Value cannot be empty.", name);
        }
    }
}
