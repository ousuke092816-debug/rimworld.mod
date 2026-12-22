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
    // Detached interchange model; neither its XML nor its key policy is native Scribe.
    public enum SaveForwardDecision { Direct, MigrateEightToNine, FutureSchemaUnknown, DowngradeBlocked }
    public enum SaveForwardLoadStatus { Loaded, Corrupt, Unsupported }

    public sealed class SaveForwardExcludedInputException : ArgumentException
    {
        public SaveForwardExcludedInputException() : base("Excluded input is not permitted.") { }
    }

    public sealed class SaveForwardSnapshot
    {
        private readonly ReadOnlyCollection<string> keys;
        private readonly ReadOnlyCollection<string> dlcs;
        public int Schema { get; private set; }
        public string ScopeId { get; private set; }
        public long NextSequence { get; private set; }
        public string WorldMode { get; private set; }
        public ReadOnlyCollection<string> Keys { get { return keys; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }

        public SaveForwardSnapshot(int schema, string scopeId, long nextSequence, string worldMode,
            IEnumerable<string> scribeKeys, IEnumerable<string> enabledDlcs)
        {
            if (schema < 8 || schema > 10) throw new ArgumentOutOfRangeException("schema");
            SaveMigrationForwardCompatModel.CheckText(scopeId, "scopeId");
            Guid scope;
            if (!Guid.TryParseExact(scopeId, "N", out scope) || scope == Guid.Empty || scope.ToString("N") != scopeId)
                throw new ArgumentException("Scope must be a nonempty lowercase N-format GUID.", "scopeId");
            if (nextSequence < 1) throw new ArgumentOutOfRangeException("nextSequence");
            SaveMigrationForwardCompatModel.CheckText(worldMode, "worldMode");
            if (worldMode != "vanilla" && worldMode != "six-nations") throw new ArgumentException("Invalid world mode.", "worldMode");
            if (scribeKeys == null) throw new ArgumentNullException("scribeKeys");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            List<string> k = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string key in scribeKeys)
            {
                SaveMigrationForwardCompatModel.CheckText(key, "scribeKeys");
                if (key.Length > 128 || !key.StartsWith("INH_", StringComparison.Ordinal) || key.Length == 4)
                    throw new ArgumentException("Invalid key prefix or length.", "scribeKeys");
                for (int i = 4; i < key.Length; i++)
                    if (!((key[i] >= 'A' && key[i] <= 'Z') || (key[i] >= 'a' && key[i] <= 'z') ||
                        (key[i] >= '0' && key[i] <= '9') || key[i] == '_'))
                        throw new ArgumentException("Invalid key character.", "scribeKeys");
                if (!seen.Add(key)) throw new ArgumentException("Duplicate key.", "scribeKeys");
                k.Add(key);
                if (k.Count > 1024) throw new ArgumentException("Too many keys.", "scribeKeys");
            }
            List<string> d = new List<string>();
            seen.Clear();
            foreach (string dlc in enabledDlcs)
            {
                SaveMigrationForwardCompatModel.CheckText(dlc, "enabledDlcs");
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "enabledDlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
                d.Add(dlc);
            }
            k.Sort(StringComparer.Ordinal);
            d.Sort(StringComparer.Ordinal);
            keys = k.AsReadOnly();
            dlcs = d.AsReadOnly();
            Schema = schema; ScopeId = scopeId; NextSequence = nextSequence; WorldMode = worldMode;
        }
    }

    public sealed class SaveForwardLoadResult
    {
        public SaveForwardLoadStatus Status { get; private set; }
        public SaveForwardDecision? Decision { get; private set; }
        public SaveForwardSnapshot Snapshot { get; private set; }
        internal SaveForwardLoadResult(SaveForwardLoadStatus status, SaveForwardDecision? decision, SaveForwardSnapshot snapshot)
        { Status = status; Decision = decision; Snapshot = snapshot; }
    }

    public static class SaveMigrationForwardCompatModel
    {
        internal static void CheckText(string text, string name)
        {
            if (text == null) throw new ArgumentNullException(name);
            if (text.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new SaveForwardExcludedInputException();
            if (text.Length == 0 || String.IsNullOrWhiteSpace(text)) throw new ArgumentException("Empty input.", name);
        }

        // Schema 10 has no approved contract, including for a hypothetical schema 10 reader.
        public static SaveForwardDecision Assess(int savedSchema, int readerSchema)
        {
            if (savedSchema < 8 || savedSchema > 10) throw new ArgumentOutOfRangeException("savedSchema");
            if (readerSchema < 8 || readerSchema > 10) throw new ArgumentOutOfRangeException("readerSchema");
            if (savedSchema == 10 || readerSchema == 10) return SaveForwardDecision.FutureSchemaUnknown;
            if (savedSchema > readerSchema) return SaveForwardDecision.DowngradeBlocked;
            if (savedSchema == 8 && readerSchema == 9) return SaveForwardDecision.MigrateEightToNine;
            return SaveForwardDecision.Direct;
        }

        // Models only the header transition; native payload migration requires separate validation.
        public static SaveForwardSnapshot MigrateEightToNine(SaveForwardSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            if (snapshot.Schema != 8) throw new InvalidOperationException("Expected schema 8.");
            return new SaveForwardSnapshot(9, snapshot.ScopeId, snapshot.NextSequence, snapshot.WorldMode, snapshot.Keys, snapshot.Dlcs);
        }

        private static string WriteXml(SaveForwardSnapshot snapshot, string digest)
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("SaveForwardSnapshot");
                writer.WriteAttributeString("schema", snapshot.Schema.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("scope", snapshot.ScopeId);
                writer.WriteAttributeString("nextSequence", snapshot.NextSequence.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("worldMode", snapshot.WorldMode);
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                writer.WriteStartElement("Keys");
                foreach (string key in snapshot.Keys) writer.WriteElementString("Key", key);
                writer.WriteEndElement();
                writer.WriteStartElement("Dlcs");
                foreach (string dlc in snapshot.Dlcs) writer.WriteElementString("Dlc", dlc);
                writer.WriteEndElement();
                writer.WriteEndElement();
            }
            return text.ToString();
        }

        public static string Digest(SaveForwardSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            byte[] input = Encoding.UTF8.GetBytes(WriteXml(snapshot, null));
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(input);
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public static string Serialize(SaveForwardSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return WriteXml(snapshot, Digest(snapshot));
        }

        private static void ExactAttributes(XmlElement element, params string[] names)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes or namespace.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
            foreach (XmlAttribute attr in element.Attributes) CheckText(attr.Value, attr.Name);
        }

        private static List<string> ReadList(XmlElement element, string containerName, string itemName)
        {
            if (element.Name != containerName) throw new FormatException("Unexpected list.");
            ExactAttributes(element);
            List<string> result = new List<string>();
            foreach (XmlNode node in element.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != itemName) throw new FormatException("Unexpected list item.");
                ExactAttributes(item);
                if (item.ChildNodes.Count != 1 || item.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid item content.");
                CheckText(item.InnerText, itemName);
                result.Add(item.InnerText);
                if (result.Count > 1024) throw new FormatException("Too many items.");
            }
            return result;
        }

        private static void RejectExcludedXml(XmlNode node)
        {
            Stack<XmlNode> pending = new Stack<XmlNode>();
            pending.Push(node);
            while (pending.Count > 0)
            {
                XmlNode current = pending.Pop();
                if (current.Name.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (current.Value != null && current.Value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0))
                    throw new SaveForwardExcludedInputException();
                if (current.Attributes != null)
                    foreach (XmlAttribute attribute in current.Attributes) pending.Push(attribute);
                foreach (XmlNode child in current.ChildNodes) pending.Push(child);
            }
        }

        public static SaveForwardSnapshot Deserialize(string xml)
        {
            CheckText(xml, "xml");
            if (xml.Length > 1048576) throw new ArgumentException("Document too large.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.IgnoreWhitespace = true;
            settings.MaxCharactersInDocument = 1048576;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            RejectExcludedXml(doc);
            if (doc.ChildNodes.Count != 1 || doc.DocumentElement == null || doc.DocumentElement.Name != "SaveForwardSnapshot")
                throw new FormatException("Unexpected document.");
            XmlElement root = doc.DocumentElement;
            ExactAttributes(root, "schema", "scope", "nextSequence", "worldMode", "sha256");
            if (root.ChildNodes.Count != 2 || !(root.ChildNodes[0] is XmlElement) || !(root.ChildNodes[1] is XmlElement))
                throw new FormatException("Unexpected document content.");
            int schema; long sequence;
            string schemaText = root.GetAttribute("schema");
            string sequenceText = root.GetAttribute("nextSequence");
            if (!Int32.TryParse(schemaText, NumberStyles.None, CultureInfo.InvariantCulture, out schema) || schema.ToString(CultureInfo.InvariantCulture) != schemaText ||
                !Int64.TryParse(sequenceText, NumberStyles.None, CultureInfo.InvariantCulture, out sequence) || sequence.ToString(CultureInfo.InvariantCulture) != sequenceText)
                throw new FormatException("Invalid numeric field.");
            SaveForwardSnapshot snapshot = new SaveForwardSnapshot(schema, root.GetAttribute("scope"), sequence, root.GetAttribute("worldMode"),
                ReadList((XmlElement)root.ChildNodes[0], "Keys", "Key"), ReadList((XmlElement)root.ChildNodes[1], "Dlcs", "Dlc"));
            if (!String.Equals(root.GetAttribute("sha256"), Digest(snapshot), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return snapshot;
        }

        // No partial data or replacement defaults escape when parsing or compatibility fails.
        public static SaveForwardLoadResult LoadSafely(string xml, int readerSchema)
        {
            if (readerSchema < 8 || readerSchema > 10) throw new ArgumentOutOfRangeException("readerSchema");
            if (xml == null) throw new ArgumentNullException("xml");
            try
            {
                SaveForwardSnapshot snapshot = Deserialize(xml);
                SaveForwardDecision decision = Assess(snapshot.Schema, readerSchema);
                if (decision == SaveForwardDecision.FutureSchemaUnknown || decision == SaveForwardDecision.DowngradeBlocked)
                    return new SaveForwardLoadResult(SaveForwardLoadStatus.Unsupported, decision, null);
                return new SaveForwardLoadResult(SaveForwardLoadStatus.Loaded, decision, snapshot);
            }
            catch (SaveForwardExcludedInputException) { throw; }
            catch (XmlException) { return new SaveForwardLoadResult(SaveForwardLoadStatus.Corrupt, null, null); }
            catch (FormatException) { return new SaveForwardLoadResult(SaveForwardLoadStatus.Corrupt, null, null); }
            catch (ArgumentException) { return new SaveForwardLoadResult(SaveForwardLoadStatus.Corrupt, null, null); }
        }
    }
}
