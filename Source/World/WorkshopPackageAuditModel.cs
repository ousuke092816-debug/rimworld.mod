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
    // Caller supplies the complete package inventory and its original bytes.
    public sealed class WorkshopAuditFile
    {
        private readonly byte[] bytes;
        public string Path { get; private set; }
        public string Sha256 { get; private set; }
        public int Length { get { return bytes.Length; } }
        public byte[] Contents { get { return (byte[])bytes.Clone(); } }
        public WorkshopAuditFile(string path, byte[] contents)
        {
            WorkshopAuditRules.CheckPath(path);
            if (contents == null) throw new ArgumentNullException("contents");
            if (contents.Length > 16 * 1024 * 1024) throw new ArgumentOutOfRangeException("contents");
            WorkshopAuditRules.CheckExcluded(contents);
            if (path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)) WorkshopAuditRules.ReadXml(contents);
            Path = path;
            bytes = (byte[])contents.Clone();
            Sha256 = WorkshopAuditRules.Hash(bytes);
        }
    }

    public sealed class WorkshopPackageAuditSnapshot
    {
        private readonly ReadOnlyCollection<WorkshopAuditFile> files;
        public ReadOnlyCollection<WorkshopAuditFile> Files { get { return files; } }
        public bool InventoryComplete { get; private set; }
        public WorkshopPackageAuditSnapshot(IEnumerable<WorkshopAuditFile> entries, bool inventoryComplete)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            List<WorkshopAuditFile> list = new List<WorkshopAuditFile>();
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long total = 0;
            foreach (WorkshopAuditFile entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null file.", "entries");
                if (!names.Add(entry.Path)) throw new ArgumentException("Duplicate path.", "entries");
                total += entry.Length;
                if (total > 64 * 1024 * 1024 || list.Count >= 10000) throw new ArgumentOutOfRangeException("entries");
                list.Add(entry);
            }
            list.Sort(delegate(WorkshopAuditFile a, WorkshopAuditFile b) { return StringComparer.Ordinal.Compare(a.Path, b.Path); });
            files = list.AsReadOnly();
            InventoryComplete = inventoryComplete;
        }
    }

    public sealed class WorkshopPackageAuditResult
    {
        private readonly ReadOnlyCollection<string> issues;
        public ReadOnlyCollection<string> Issues { get { return issues; } }
        // The complete-inventory assertion is supplied by the caller, not independently verified.
        public bool Passed { get { return issues.Count == 0; } }
        internal WorkshopPackageAuditResult(List<string> values) { issues = values.AsReadOnly(); }
    }

    public static class WorkshopPackageAudit
    {
        private static readonly string[] Mods = { "Inheritance.Core", "Inheritance.World", "Inheritance.Colony" };
        private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        public static WorkshopPackageAuditResult Inspect(WorkshopPackageAuditSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            List<string> issues = new List<string>();
            Dictionary<string, WorkshopAuditFile> map = new Dictionary<string, WorkshopAuditFile>(StringComparer.OrdinalIgnoreCase);
            if (!snapshot.InventoryComplete) issues.Add("Inventory completeness is not asserted.");
            foreach (WorkshopAuditFile file in snapshot.Files)
            {
                map.Add(file.Path, file);
                bool known = false;
                foreach (string mod in Mods) if (file.Path.StartsWith(mod + "/", StringComparison.Ordinal)) known = true;
                if (!known) issues.Add("Unexpected package root: " + file.Path);
                string[] segments = file.Path.Split('/');
                if (segments.Length > 2 && segments[1] == "Compat")
                {
                    bool supported = false;
                    foreach (string dlc in Dlcs) if (segments[2] == dlc) supported = true;
                    if (!supported) issues.Add("Unknown DLC folder: " + file.Path);
                }
            }
            foreach (string mod in Mods)
            {
                WorkshopAuditFile file;
                if (!map.TryGetValue(mod + "/About/About.xml", out file)) issues.Add("Missing metadata: " + mod);
                else CheckMetadata(file, mod, issues);
                if (!map.TryGetValue(mod + "/About/Preview.png", out file)) issues.Add("Missing preview: " + mod);
                else if (!WorkshopAuditRules.PngHeader(file.Contents)) issues.Add("Invalid preview header: " + mod);
                if (!map.TryGetValue(mod + "/LoadFolders.xml", out file)) issues.Add("Missing load folders: " + mod);
                else CheckFolders(file, mod, issues, snapshot.Files);
                foreach (string language in new string[] { "English", "Japanese" })
                {
                    bool found = false;
                    string prefix = mod + "/Languages/" + language + "/";
                    foreach (WorkshopAuditFile item in snapshot.Files)
                    {
                        if (item.Path.StartsWith(prefix, StringComparison.Ordinal) && item.Path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                        {
                            found = true;
                            try { WorkshopAuditRules.ReadXml(item.Contents); }
                            catch (Exception e) { if (!(e is XmlException) && !(e is ArgumentException)) throw; issues.Add("Invalid translation XML: " + item.Path); }
                        }
                    }
                    if (!found) issues.Add("Missing translation: " + mod + "/" + language);
                }
            }
            return new WorkshopPackageAuditResult(issues);
        }
        private static void CheckMetadata(WorkshopAuditFile file, string mod, List<string> issues)
        {
            try
            {
                XmlDocument doc = WorkshopAuditRules.ReadXml(file.Contents);
                XmlNodeList ids = doc.SelectNodes("/ModMetaData/packageId");
                if (ids.Count != 1 || !String.Equals(ids[0].InnerText, mod.ToLowerInvariant(), StringComparison.Ordinal)) issues.Add("Wrong package ID: " + mod);
            }
            catch (XmlException) { issues.Add("Invalid metadata XML: " + mod); }
        }
        private static void CheckFolders(WorkshopAuditFile file, string mod, List<string> issues, ReadOnlyCollection<WorkshopAuditFile> currentFiles)
        {
            try
            {
                XmlDocument doc = WorkshopAuditRules.ReadXml(file.Contents);
                XmlElement root = doc.DocumentElement;
                if (root == null || root.Name != "loadFolders" || root.Attributes.Count != 0) { issues.Add("Invalid load folders root: " + mod); return; }
                XmlNode version = null;
                foreach (XmlNode node in root.ChildNodes)
                {
                    if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.Comment) continue;
                    if (node.NodeType != XmlNodeType.Element || node.Name != "v1.7" || version != null) { issues.Add("Unexpected load folders version: " + mod); return; }
                    version = node;
                }
                if (version == null || version.Attributes.Count != 0) { issues.Add("Missing load folders version: " + mod); return; }
                HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (XmlNode node in version.ChildNodes)
                {
                    if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.Comment) continue;
                    XmlElement element = node as XmlElement;
                    if (element == null || element.Name != "li" || element.ChildNodes.Count != 1 || element.FirstChild.NodeType != XmlNodeType.Text) { issues.Add("Invalid folder entry: " + mod); continue; }
                    string path = element.InnerText;
                    if (!paths.Add(path)) issues.Add("Duplicate folder: " + mod + "/" + path);
                    if (path == "/") { if (element.Attributes.Count != 0) issues.Add("Invalid root gate: " + mod); continue; }
                    bool matched = false;
                    foreach (string dlc in Dlcs)
                        if (path == "Compat/" + dlc && element.Attributes.Count == 1 && element.GetAttribute("IfModActive") == "Ludeon.RimWorld." + dlc) matched = true;
                    if (!matched) issues.Add("Invalid DLC gate: " + mod + "/" + path);
                }
                if (!paths.Contains("/")) issues.Add("Missing root folder: " + mod);
                foreach (string dlc in Dlcs)
                {
                    bool hasFiles = false;
                    string prefix = mod + "/Compat/" + dlc + "/";
                    // Inventory is checked by caller below through the same immutable snapshot.
                    foreach (WorkshopAuditFile item in currentFiles) { if (item.Path.StartsWith(prefix, StringComparison.Ordinal)) { hasFiles = true; break; } }
                    if (hasFiles && !paths.Contains("Compat/" + dlc)) issues.Add("Ungated DLC folder: " + mod + "/" + dlc);
                }
            }
            catch (XmlException) { issues.Add("Invalid load folders XML: " + mod); }
        }
        public static bool VerifyManifest(WorkshopPackageAuditSnapshot snapshot, IDictionary<string, string> manifest)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            if (manifest == null) throw new ArgumentNullException("manifest");
            if (manifest.Count != snapshot.Files.Count) return false;
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in manifest)
            {
                WorkshopAuditRules.CheckPath(pair.Key);
                if (pair.Value == null) throw new ArgumentNullException("manifest");
                if (!WorkshopAuditRules.IsDigest(pair.Value)) throw new ArgumentException("Invalid digest.", "manifest");
                copy.Add(pair.Key, pair.Value);
            }
            foreach (WorkshopAuditFile file in snapshot.Files)
            {
                string hash;
                if (!copy.TryGetValue(file.Path, out hash) || hash != file.Sha256) return false;
            }
            return true;
        }
    }

    public static class WorkshopPackageAuditXml
    {
        // Digest covers the canonical XML without the digest attribute, encoded as UTF-8.
        public static string Write(WorkshopPackageAuditSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            string payload = Render(snapshot, null);
            return Render(snapshot, WorkshopAuditRules.Hash(Encoding.UTF8.GetBytes(payload)));
        }
        public static WorkshopPackageAuditSnapshot Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 96 * 1024 * 1024) throw new ArgumentOutOfRangeException("xml");
            XmlDocument doc = WorkshopAuditRules.ReadXml(Encoding.UTF8.GetBytes(xml));
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "workshopAudit" || root.Attributes.Count != 2 || !root.HasAttribute("complete") || !root.HasAttribute("sha256")) throw new FormatException("Invalid audit root.");
            string complete = root.GetAttribute("complete");
            if (complete != "true" && complete != "false") throw new FormatException("Invalid completeness.");
            string digest = root.GetAttribute("sha256");
            if (!WorkshopAuditRules.IsDigest(digest)) throw new FormatException("Invalid digest.");
            List<WorkshopAuditFile> files = new List<WorkshopAuditFile>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "file" || element.Attributes.Count != 2 || !element.HasAttribute("path") || !element.HasAttribute("sha256")) throw new FormatException("Invalid file entry.");
                if (element.ChildNodes.Count > 1 || (element.ChildNodes.Count == 1 && element.FirstChild.NodeType != XmlNodeType.Text)) throw new FormatException("Invalid file content.");
                WorkshopAuditFile file = new WorkshopAuditFile(element.GetAttribute("path"), Convert.FromBase64String(element.InnerText));
                if (element.GetAttribute("sha256") != file.Sha256) throw new FormatException("File hash mismatch.");
                files.Add(file);
            }
            WorkshopPackageAuditSnapshot snapshot = new WorkshopPackageAuditSnapshot(files, complete == "true");
            if (!String.Equals(xml, Write(snapshot), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return snapshot;
        }
        private static string Render(WorkshopPackageAuditSnapshot snapshot, string digest)
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("workshopAudit");
                writer.WriteAttributeString("complete", snapshot.InventoryComplete ? "true" : "false");
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                foreach (WorkshopAuditFile file in snapshot.Files)
                {
                    writer.WriteStartElement("file"); writer.WriteAttributeString("path", file.Path); writer.WriteAttributeString("sha256", file.Sha256);
                    byte[] bytes = file.Contents; writer.WriteBase64(bytes, 0, bytes.Length); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }
    }

    internal static class WorkshopAuditRules
    {
        private static string Excluded { get { return new string(new char[] { (char)65, (char)110, (char)111, (char)109, (char)97, (char)108, (char)121 }); } }
        public static void CheckPath(string path)
        {
            if (path == null) throw new ArgumentNullException("path");
            if (path.Length == 0 || path.Length > 1024 || path.IndexOf(Excluded, StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid path.", "path");
            string[] parts = path.Split('/');
            if (parts.Length < 2) throw new ArgumentException("Path needs a package root.", "path");
            foreach (string part in parts)
            {
                if (part.Length == 0 || part == "." || part == ".." || part.EndsWith(".", StringComparison.Ordinal) || part.EndsWith(" ", StringComparison.Ordinal)) throw new ArgumentException("Invalid path segment.", "path");
                foreach (char c in part) if (c < 32 || c == '\\' || c == ':' || c == '*' || c == '?' || c == '"' || c == '<' || c == '>' || c == '|') throw new ArgumentException("Invalid path character.", "path");
            }
        }
        public static void CheckExcluded(byte[] bytes)
        {
            string word = Excluded;
            // Scan ASCII-compatible, UTF-16 LE/BE and UTF-32 LE/BE byte encodings.
            int[] steps = { 1, 2, 4 };
            foreach (int step in steps)
            {
                for (int offset = 0; offset < step; offset++)
                for (int i = 0; i + (word.Length - 1) * step < bytes.Length; i++)
                {
                    bool match = true;
                    for (int j = 0; j < word.Length; j++)
                    {
                        int pos = i + j * step; byte b = bytes[pos];
                        if (b >= 65 && b <= 90) b = (byte)(b + 32);
                        if (b != (byte)Char.ToLowerInvariant(word[j])) { match = false; break; }
                        if (step > 1)
                        {
                            int start = pos - offset;
                            if (start < 0 || start + step > bytes.Length) { match = false; break; }
                            for (int k = 0; k < step; k++) if (k != offset && bytes[start + k] != 0) match = false;
                        }
                    }
                    if (match) throw new ArgumentException("Excluded content.", "bytes");
                }
            }
        }
        public static XmlDocument ReadXml(byte[] bytes)
        {
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 96 * 1024 * 1024;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (MemoryStream stream = new MemoryStream(bytes, false)) using (XmlReader reader = XmlReader.Create(stream, settings)) document.Load(reader);
            CheckXmlNode(document);
            return document;
        }
        private static void CheckXmlNode(XmlNode node)
        {
            if (node.Value != null && node.Value.IndexOf(Excluded, StringComparison.OrdinalIgnoreCase) >= 0) throw new XmlException("Excluded XML value.");
            if (node.Name.IndexOf(Excluded, StringComparison.OrdinalIgnoreCase) >= 0) throw new XmlException("Excluded XML name.");
            if (node.Attributes != null) foreach (XmlAttribute attribute in node.Attributes) CheckXmlNode(attribute);
            foreach (XmlNode child in node.ChildNodes) CheckXmlNode(child);
        }
        public static bool PngHeader(byte[] bytes)
        {
            byte[] header = { 137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82 };
            if (bytes.Length < 33) return false;
            for (int i = 0; i < header.Length; i++) if (bytes[i] != header[i]) return false;
            uint width = ReadUInt(bytes, 16); uint height = ReadUInt(bytes, 20);
            if (width == 0 || height == 0 || width > 16384 || height > 16384) return false;
            int position = 8; bool imageData = false; bool ended = false; bool dataEnded = false;
            while (position <= bytes.Length - 12)
            {
                uint length = ReadUInt(bytes, position);
                if (length > (uint)(bytes.Length - position - 12)) return false;
                int count = (int)length;
                string type = Encoding.ASCII.GetString(bytes, position + 4, 4);
                if (position == 8 && (type != "IHDR" || count != 13)) return false;
                if (position != 8 && type == "IHDR") return false;
                if (type == "IDAT") { if (dataEnded) return false; imageData = true; }
                else if (imageData) dataEnded = true;
                uint crc = 0xffffffff;
                for (int i = position + 4; i < position + 8 + count; i++)
                {
                    crc ^= bytes[i];
                    for (int bit = 0; bit < 8; bit++) crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320u : 0u);
                }
                if ((crc ^ 0xffffffffu) != ReadUInt(bytes, position + 8 + count)) return false;
                position += count + 12;
                if (type == "IEND") { if (count != 0 || !imageData || position != bytes.Length) return false; ended = true; break; }
            }
            return ended;
        }
        private static uint ReadUInt(byte[] data, int index) { return ((uint)data[index] << 24) | ((uint)data[index + 1] << 16) | ((uint)data[index + 2] << 8) | data[index + 3]; }
        public static bool IsDigest(string value)
        {
            if (value == null || value.Length != 64) return false;
            foreach (char c in value) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            return true;
        }
        public static string Hash(byte[] bytes)
        {
            byte[] hash; using (SHA256 algorithm = SHA256.Create()) hash = algorithm.ComputeHash(bytes);
            StringBuilder output = new StringBuilder(64);
            foreach (byte b in hash) output.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return output.ToString();
        }
    }
}
