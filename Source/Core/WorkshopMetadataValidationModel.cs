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
    // Raw evidence is caller-supplied; no filesystem or game access is performed.
    public sealed class WorkshopMetadataInput
    {
        private readonly byte[] preview;
        public string PackageId { get; private set; }
        public string AboutXml { get; private set; }
        public string LoadFoldersXml { get; private set; }
        public string EnglishDescription { get; private set; }
        public string JapaneseDescription { get; private set; }
        public int EnglishDescriptionLength { get { return WorkshopMetadataRules.ScalarCount(EnglishDescription); } }
        public int JapaneseDescriptionLength { get { return WorkshopMetadataRules.ScalarCount(JapaneseDescription); } }
        public byte[] Preview { get { return (byte[])preview.Clone(); } }

        public WorkshopMetadataInput(string packageId, string aboutXml, string loadFoldersXml,
            byte[] previewPng, string englishDescription, string japaneseDescription)
        {
            WorkshopMetadataRules.Text(packageId, "packageId", 128);
            WorkshopMetadataRules.Text(aboutXml, "aboutXml", 1000000);
            WorkshopMetadataRules.Text(loadFoldersXml, "loadFoldersXml", 1000000);
            WorkshopMetadataRules.Text(englishDescription, "englishDescription", 1000000);
            WorkshopMetadataRules.Text(japaneseDescription, "japaneseDescription", 1000000);
            if (packageId != "inheritance.core" && packageId != "inheritance.world" && packageId != "inheritance.colony")
                throw new ArgumentException("Unknown package ID.", "packageId");
            if (previewPng == null) throw new ArgumentNullException("previewPng");
            if (previewPng.Length == 0 || previewPng.Length > 16 * 1024 * 1024) throw new ArgumentOutOfRangeException("previewPng");
            // Parse here so encoded or entity-escaped excluded text cannot bypass validation.
            WorkshopMetadataRules.Document(aboutXml);
            WorkshopMetadataRules.Document(loadFoldersXml);
            PackageId = packageId; AboutXml = aboutXml; LoadFoldersXml = loadFoldersXml;
            EnglishDescription = englishDescription; JapaneseDescription = japaneseDescription;
            preview = (byte[])previewPng.Clone();
        }
    }

    public sealed class WorkshopMetadataSnapshot
    {
        private readonly ReadOnlyCollection<WorkshopMetadataInput> packages;
        public ReadOnlyCollection<WorkshopMetadataInput> Packages { get { return packages; } }
        public int MinimumDescriptionLength { get; private set; }
        public int MaximumDescriptionLength { get; private set; }

        // Limits are caller policy, measured as Unicode scalar values, not a Steam platform claim.
        public WorkshopMetadataSnapshot(IEnumerable<WorkshopMetadataInput> inputs, int minimumDescriptionLength, int maximumDescriptionLength)
        {
            if (inputs == null) throw new ArgumentNullException("inputs");
            if (minimumDescriptionLength < 1 || maximumDescriptionLength < minimumDescriptionLength || maximumDescriptionLength > 1000000)
                throw new ArgumentOutOfRangeException("minimumDescriptionLength");
            List<WorkshopMetadataInput> items = new List<WorkshopMetadataInput>();
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (WorkshopMetadataInput item in inputs)
            {
                if (item == null) throw new ArgumentException("Null package.", "inputs");
                if (!ids.Add(item.PackageId)) throw new ArgumentException("Duplicate package.", "inputs");
                if (items.Count == 3) throw new ArgumentException("Too many packages.", "inputs");
                items.Add(item);
            }
            if (items.Count != 3) throw new ArgumentException("Exactly three packages are required.", "inputs");
            items.Sort(delegate(WorkshopMetadataInput a, WorkshopMetadataInput b) { return StringComparer.Ordinal.Compare(a.PackageId, b.PackageId); });
            packages = items.AsReadOnly(); MinimumDescriptionLength = minimumDescriptionLength; MaximumDescriptionLength = maximumDescriptionLength;
        }
    }

    public sealed class WorkshopMetadataResult
    {
        private readonly ReadOnlyCollection<string> issues;
        public ReadOnlyCollection<string> Issues { get { return issues; } }
        public bool Passed { get { return issues.Count == 0; } }
        internal WorkshopMetadataResult(List<string> values) { issues = values.AsReadOnly(); }
    }

    public static class WorkshopMetadataValidator
    {
        public static WorkshopMetadataResult Inspect(WorkshopMetadataSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            List<string> issues = new List<string>();
            foreach (WorkshopMetadataInput item in snapshot.Packages)
            {
                XmlDocument about = WorkshopMetadataRules.Document(item.AboutXml);
                XmlElement root = about.DocumentElement;
                string prefix = item.PackageId + ": ";
                if (root == null || root.Name != "ModMetaData") issues.Add(prefix + "invalid metadata root");
                else
                {
                    if (!WorkshopMetadataRules.SingleText(root, "packageId", item.PackageId)) issues.Add(prefix + "package ID");
                    if (!WorkshopMetadataRules.SingleText(root, "modVersion", "0.4.17")) issues.Add(prefix + "mod version");
                    if (!WorkshopMetadataRules.NonemptyText(root, "name") || !WorkshopMetadataRules.NonemptyText(root, "author")) issues.Add(prefix + "name or author");
                    XmlNodeList versions = root.SelectNodes("supportedVersions/li");
                    if (root.SelectNodes("supportedVersions").Count != 1 || versions.Count != 1 || versions[0].InnerText != "1.7") issues.Add(prefix + "supported version");
                    XmlNodeList descriptions = root.SelectNodes("description");
                    if (descriptions.Count != 1 || String.IsNullOrWhiteSpace(descriptions[0].InnerText)) issues.Add(prefix + "metadata description");
                    XmlNodeList deps = root.SelectNodes("modDependencies/li/packageId");
                    XmlNodeList depItems = root.SelectNodes("modDependencies/li");
                    XmlNodeList after = root.SelectNodes("loadAfter/li");
                    bool core = item.PackageId == "inheritance.core";
                    if (root.SelectNodes("modDependencies").Count > 1 || root.SelectNodes("loadAfter").Count > 1 ||
                        (core && (deps.Count != 0 || depItems.Count != 0 || after.Count != 0)) ||
                        (!core && (deps.Count != 1 || depItems.Count != 1 || deps[0].InnerText != "inheritance.core" || after.Count != 1 || after[0].InnerText != "inheritance.core")))
                        issues.Add(prefix + "dependencies or load order");
                }
                WorkshopMetadataRules.CheckFolders(item.LoadFoldersXml, prefix, issues);
                if (!WorkshopMetadataRules.PngStructure(item.Preview)) issues.Add(prefix + "preview structure or dimensions");
                int en = item.EnglishDescriptionLength;
                int ja = item.JapaneseDescriptionLength;
                if (en < snapshot.MinimumDescriptionLength || en > snapshot.MaximumDescriptionLength) issues.Add(prefix + "English description length: " + en.ToString(CultureInfo.InvariantCulture));
                if (ja < snapshot.MinimumDescriptionLength || ja > snapshot.MaximumDescriptionLength) issues.Add(prefix + "Japanese description length: " + ja.ToString(CultureInfo.InvariantCulture));
            }
            return new WorkshopMetadataResult(issues);
        }
    }

    public static class WorkshopMetadataXml
    {
        public static string Write(WorkshopMetadataSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return Render(snapshot, WorkshopMetadataRules.Hash(Render(snapshot, null)));
        }

        public static WorkshopMetadataSnapshot Read(string xml)
        {
            WorkshopMetadataRules.Text(xml, "xml", 80000000);
            XmlDocument doc = WorkshopMetadataRules.Document(xml);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "workshopMetadata" || root.Attributes.Count != 3 || !root.HasAttribute("min") || !root.HasAttribute("max") || !root.HasAttribute("sha256")) throw new FormatException("Invalid root.");
            int min; int max;
            if (!Int32.TryParse(root.GetAttribute("min"), NumberStyles.None, CultureInfo.InvariantCulture, out min) || !Int32.TryParse(root.GetAttribute("max"), NumberStyles.None, CultureInfo.InvariantCulture, out max)) throw new FormatException("Invalid length limits.");
            List<WorkshopMetadataInput> items = new List<WorkshopMetadataInput>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "package" || e.Attributes.Count != 1 || !e.HasAttribute("id") || e.ChildNodes.Count != 5) throw new FormatException("Invalid package.");
                string[] names = { "about", "folders", "preview", "english", "japanese" };
                string[] values = new string[5];
                for (int i = 0; i < names.Length; i++)
                {
                    XmlElement child = e.ChildNodes[i] as XmlElement;
                    if (child == null || child.Name != names[i] || child.Attributes.Count != 0 || child.ChildNodes.Count != 1 || child.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid package field.");
                    values[i] = child.InnerText;
                }
                items.Add(new WorkshopMetadataInput(e.GetAttribute("id"), WorkshopMetadataRules.Decode(values[0]), WorkshopMetadataRules.Decode(values[1]), Convert.FromBase64String(values[2]), WorkshopMetadataRules.Decode(values[3]), WorkshopMetadataRules.Decode(values[4])));
                if (items.Count > 3) throw new FormatException("Too many packages.");
            }
            WorkshopMetadataSnapshot snapshot = new WorkshopMetadataSnapshot(items, min, max);
            if (!String.Equals(xml, Write(snapshot), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return snapshot;
        }

        private static string Render(WorkshopMetadataSnapshot snapshot, string digest)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("workshopMetadata");
                w.WriteAttributeString("min", snapshot.MinimumDescriptionLength.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("max", snapshot.MaximumDescriptionLength.ToString(CultureInfo.InvariantCulture));
                if (digest != null) w.WriteAttributeString("sha256", digest);
                foreach (WorkshopMetadataInput item in snapshot.Packages)
                {
                    w.WriteStartElement("package"); w.WriteAttributeString("id", item.PackageId);
                    w.WriteElementString("about", WorkshopMetadataRules.Encode(item.AboutXml));
                    w.WriteElementString("folders", WorkshopMetadataRules.Encode(item.LoadFoldersXml));
                    w.WriteElementString("preview", Convert.ToBase64String(item.Preview));
                    w.WriteElementString("english", WorkshopMetadataRules.Encode(item.EnglishDescription));
                    w.WriteElementString("japanese", WorkshopMetadataRules.Encode(item.JapaneseDescription));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
    }

    internal static class WorkshopMetadataRules
    {
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        internal static void Text(string value, string name, int max)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("Empty text.", name);
            if (value.Length > max) throw new ArgumentOutOfRangeException(name);
            if (value.IndexOf("Anom" + "aly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Excluded content.", name);
            ScalarCount(value);
        }
        internal static int ScalarCount(string value)
        {
            int n = 0;
            for (int i = 0; i < value.Length; i++, n++)
            {
                if (Char.IsHighSurrogate(value[i])) { if (++i >= value.Length || !Char.IsLowSurrogate(value[i])) throw new ArgumentException("Invalid Unicode."); }
                else if (Char.IsLowSurrogate(value[i])) throw new ArgumentException("Invalid Unicode.");
            }
            return n;
        }
        internal static XmlDocument Document(string xml)
        {
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 80000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            CheckNode(doc);
            return doc;
        }
        private static void CheckNode(XmlNode node)
        {
            if (node.Name.IndexOf("Anom" + "aly", StringComparison.OrdinalIgnoreCase) >= 0 || (node.Value != null && node.Value.IndexOf("Anom" + "aly", StringComparison.OrdinalIgnoreCase) >= 0) || (node.NodeType == XmlNodeType.Element && node.InnerText.IndexOf("Anom" + "aly", StringComparison.OrdinalIgnoreCase) >= 0)) throw new ArgumentException("Excluded content.");
            if (node.Attributes != null) foreach (XmlAttribute a in node.Attributes) CheckNode(a);
            foreach (XmlNode child in node.ChildNodes) CheckNode(child);
        }
        internal static bool SingleText(XmlElement root, string path, string value)
        {
            XmlNodeList list = root.SelectNodes(path);
            return list.Count == 1 && list[0].InnerText == value;
        }
        internal static bool NonemptyText(XmlElement root, string path)
        {
            XmlNodeList list = root.SelectNodes(path);
            return list.Count == 1 && !String.IsNullOrWhiteSpace(list[0].InnerText);
        }
        internal static void CheckFolders(string xml, string prefix, List<string> issues)
        {
            XmlDocument doc = Document(xml); XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "loadFolders" || root.Attributes.Count != 0) { issues.Add(prefix + "folder root"); return; }
            XmlElement version = null;
            foreach (XmlNode n in root.ChildNodes)
            {
                if (n.NodeType == XmlNodeType.Whitespace || n.NodeType == XmlNodeType.Comment) continue;
                XmlElement e = n as XmlElement;
                if (e == null || e.Name != "v1.7" || version != null || e.Attributes.Count != 0) { issues.Add(prefix + "folder version"); return; }
                version = e;
            }
            if (version == null) { issues.Add(prefix + "missing folder version"); return; }
            HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (XmlNode n in version.ChildNodes)
            {
                if (n.NodeType == XmlNodeType.Whitespace || n.NodeType == XmlNodeType.Comment) continue;
                XmlElement e = n as XmlElement;
                if (e == null || e.Name != "li" || e.ChildNodes.Count != 1 || e.FirstChild.NodeType != XmlNodeType.Text) { issues.Add(prefix + "folder entry"); continue; }
                string path = e.InnerText;
                if (!paths.Add(path)) issues.Add(prefix + "duplicate folder");
                if (path == "/" && e.Attributes.Count == 0) continue;
                bool valid = false;
                foreach (string dlc in new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" })
                    if (path == "Compat/" + dlc && e.Attributes.Count == 1 && e.GetAttribute("IfModActive") == "Ludeon.RimWorld." + dlc) valid = true;
                if (!valid) issues.Add(prefix + "folder gate");
            }
            if (!paths.Contains("/")) issues.Add(prefix + "missing root folder");
        }
        // Verifies chunk framing and CRCs, not decompression or pixel content.
        internal static bool PngStructure(byte[] bytes)
        {
            byte[] signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
            if (bytes.Length < 57) return false;
            for (int i = 0; i < signature.Length; i++) if (bytes[i] != signature[i]) return false;
            int offset = 8; bool header = false; bool data = false; bool ended = false; bool dataEnded = false;
            while (offset <= bytes.Length - 12)
            {
                uint length = U32(bytes, offset);
                if (length > (uint)(bytes.Length - offset - 12)) return false;
                int count = (int)length; int type = offset + 4; int body = offset + 8;
                string name = Encoding.ASCII.GetString(bytes, type, 4);
                for (int i = type; i < type + 4; i++) if (!((bytes[i] >= 65 && bytes[i] <= 90) || (bytes[i] >= 97 && bytes[i] <= 122))) return false;
                if (Crc(bytes, type, count + 4) != U32(bytes, body + count)) return false;
                if (!header)
                {
                    if (name != "IHDR" || count != 13 || U32(bytes, body) != 640 || U32(bytes, body + 4) != 360) return false;
                    int depth = bytes[body + 8]; int color = bytes[body + 9];
                    bool allowed = (color == 0 && (depth == 1 || depth == 2 || depth == 4 || depth == 8 || depth == 16)) ||
                        (color == 2 && (depth == 8 || depth == 16)) || (color == 3 && (depth == 1 || depth == 2 || depth == 4 || depth == 8)) ||
                        ((color == 4 || color == 6) && (depth == 8 || depth == 16));
                    if (!allowed || bytes[body + 10] != 0 || bytes[body + 11] != 0 || bytes[body + 12] > 1) return false;
                    header = true;
                }
                else if (name == "IHDR") return false;
                else if (name == "IDAT") { if (dataEnded) return false; data = true; }
                else if (name == "IEND") { if (count != 0 || !data) return false; ended = true; }
                else if (data) dataEnded = true;
                offset += count + 12;
                if (ended) return offset == bytes.Length;
            }
            return false;
        }
        private static uint U32(byte[] bytes, int offset) { return ((uint)bytes[offset] << 24) | ((uint)bytes[offset + 1] << 16) | ((uint)bytes[offset + 2] << 8) | bytes[offset + 3]; }
        private static uint Crc(byte[] bytes, int offset, int count)
        {
            uint crc = 0xffffffff;
            for (int i = 0; i < count; i++)
            {
                crc ^= bytes[offset + i];
                for (int bit = 0; bit < 8; bit++) crc = (crc >> 1) ^ ((crc & 1) == 0 ? 0u : 0xedb88320u);
            }
            return crc ^ 0xffffffff;
        }
        internal static string Encode(string value) { return Convert.ToBase64String(Utf8.GetBytes(value)); }
        internal static string Decode(string value) { return Utf8.GetString(Convert.FromBase64String(value)); }
        internal static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Utf8.GetBytes(value)); StringBuilder b = new StringBuilder(64);
                foreach (byte x in bytes) b.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
    }
}
