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
    // File rows describe ZIP files other than the root SHA256SUMS.txt itself.
    public sealed class WorkshopPackageFile
    {
        public string Path { get; private set; }
        public long Bytes { get; private set; }
        public string Sha256 { get; private set; }

        public WorkshopPackageFile(string path, long bytes, string sha256)
        {
            WorkshopPackageManifestVerifierModel.ValidatePath(path);
            if (bytes < 0) throw new ArgumentOutOfRangeException("bytes");
            WorkshopPackageManifestVerifierModel.ValidateHash(sha256);
            Path = path; Bytes = bytes; Sha256 = sha256.ToLowerInvariant();
        }

        public static WorkshopPackageFile FromBytes(string path, byte[] content)
        {
            if (content == null) throw new ArgumentNullException("content");
            return new WorkshopPackageFile(path, content.LongLength, WorkshopPackageManifestVerifierModel.Hash(content));
        }
    }

    public sealed class WorkshopPackageManifestVerifierModel
    {
        public const string SumsPath = "SHA256SUMS.txt";
        public ReadOnlyCollection<WorkshopPackageFile> Files { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get; private set; }
        public int ListedFileCount { get { return Files.Count; } }
        public int ZipFileCount { get { return checked(Files.Count + 1); } }
        public string Digest { get { return Hash(Encoding.UTF8.GetBytes(SerializePayload())); } }

        public WorkshopPackageManifestVerifierModel(IEnumerable<WorkshopPackageFile> files, IEnumerable<string> dlcs)
        {
            if (files == null) throw new ArgumentNullException("files");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<WorkshopPackageFile> rows = new List<WorkshopPackageFile>();
            HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (WorkshopPackageFile file in files)
            {
                if (file == null) throw new ArgumentException("Null file row.", "files");
                if (String.Equals(file.Path, SumsPath, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("The checksum file is self-excluded.", "files");
                if (!paths.Add(file.Path)) throw new ArgumentException("Duplicate path.", "files");
                rows.Add(file);
            }
            rows.Sort(delegate(WorkshopPackageFile a, WorkshopPackageFile b) { return StringComparer.Ordinal.Compare(a.Path, b.Path); });
            List<string> names = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in dlcs)
            {
                if (name != "Royalty" && name != "Ideology" && name != "Biotech" && name != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(name)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                names.Add(name);
            }
            names.Sort(StringComparer.Ordinal);
            Files = rows.AsReadOnly(); Dlcs = names.AsReadOnly();
        }

        // Caller supplies every ZIP file including SHA256SUMS.txt, hashed from its actual bytes.
        // The checksum file's content is parsed and compared separately by VerifySums.
        public bool VerifyFiles(IEnumerable<WorkshopPackageFile> actual)
        {
            if (actual == null) throw new ArgumentNullException("actual");
            Dictionary<string, WorkshopPackageFile> map = new Dictionary<string, WorkshopPackageFile>(StringComparer.Ordinal);
            HashSet<string> unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (WorkshopPackageFile item in actual)
            {
                if (item == null) throw new ArgumentException("Null file row.", "actual");
                if (!unique.Add(item.Path)) throw new ArgumentException("Duplicate path.", "actual");
                map.Add(item.Path, item);
            }
            if (map.Count != ZipFileCount || !map.ContainsKey(SumsPath)) return false;
            foreach (WorkshopPackageFile expected in Files)
            {
                WorkshopPackageFile found;
                if (!map.TryGetValue(expected.Path, out found) || found.Bytes != expected.Bytes || found.Sha256 != expected.Sha256) return false;
            }
            return true;
        }

        // Accept standard text-mode SHA256SUMS rows: 64 hex digits, two spaces, path.
        public bool VerifySums(string sums)
        {
            if (sums == null) throw new ArgumentNullException("sums");
            Dictionary<string, string> rows = new Dictionary<string, string>(StringComparer.Ordinal);
            HashSet<string> unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (StringReader reader = new StringReader(sums))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Length < 67 || line.Substring(64, 2) != "  ") return false;
                    string path = line.Substring(66); string hash = line.Substring(0, 64);
                    try { ValidatePath(path); ValidateHash(hash); }
                    catch (ArgumentException) { return false; }
                    if (!unique.Add(path) || String.Equals(path, SumsPath, StringComparison.OrdinalIgnoreCase)) return false;
                    rows.Add(path, hash.ToLowerInvariant());
                }
            }
            if (rows.Count != Files.Count) return false;
            foreach (WorkshopPackageFile file in Files)
            {
                string hash;
                if (!rows.TryGetValue(file.Path, out hash) || hash != file.Sha256) return false;
            }
            return true;
        }

        public string ToXml()
        {
            string payload = SerializePayload();
            return payload.Replace("<WorkshopManifest ", "<WorkshopManifest digest=\"" + Digest + "\" ");
        }

        private string SerializePayload()
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("WorkshopManifest");
                writer.WriteAttributeString("listedFiles", ListedFileCount.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("zipFiles", ZipFileCount.ToString(CultureInfo.InvariantCulture));
                foreach (string dlc in Dlcs) { writer.WriteStartElement("Dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                foreach (WorkshopPackageFile file in Files)
                {
                    writer.WriteStartElement("File"); writer.WriteAttributeString("path", file.Path);
                    writer.WriteAttributeString("bytes", file.Bytes.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("sha256", file.Sha256); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        public static WorkshopPackageManifestVerifierModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader text = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(text, settings)) { doc.Load(reader); }
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "WorkshopManifest" || root.Attributes.Count != 3 || !root.HasAttribute("digest") || !root.HasAttribute("listedFiles") || !root.HasAttribute("zipFiles")) throw new FormatException("Invalid manifest root.");
            string digest = root.GetAttribute("digest"); ValidateHash(digest);
            int listed, zip;
            if (!Int32.TryParse(root.GetAttribute("listedFiles"), NumberStyles.None, CultureInfo.InvariantCulture, out listed) || !Int32.TryParse(root.GetAttribute("zipFiles"), NumberStyles.None, CultureInfo.InvariantCulture, out zip)) throw new FormatException("Invalid counts.");
            List<WorkshopPackageFile> files = new List<WorkshopPackageFile>(); List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement element = node as XmlElement;
                if (element == null || element.HasChildNodes) throw new FormatException("Invalid row.");
                if (element.Name == "Dlc" && element.Attributes.Count == 1 && element.HasAttribute("name")) dlcs.Add(element.GetAttribute("name"));
                else if (element.Name == "File" && element.Attributes.Count == 3 && element.HasAttribute("path") && element.HasAttribute("bytes") && element.HasAttribute("sha256"))
                {
                    long length;
                    if (!Int64.TryParse(element.GetAttribute("bytes"), NumberStyles.None, CultureInfo.InvariantCulture, out length)) throw new FormatException("Invalid file size.");
                    files.Add(new WorkshopPackageFile(element.GetAttribute("path"), length, element.GetAttribute("sha256")));
                }
                else throw new FormatException("Invalid row.");
            }
            WorkshopPackageManifestVerifierModel result = new WorkshopPackageManifestVerifierModel(files, dlcs);
            if (listed != result.ListedFileCount || zip != result.ZipFileCount || !String.Equals(digest, result.Digest, StringComparison.OrdinalIgnoreCase)) throw new FormatException("Manifest integrity mismatch.");
            return result;
        }

        internal static void ValidatePath(string path)
        {
            if (String.IsNullOrEmpty(path) || path != path.Trim() || path.IndexOf('\\') >= 0 || path.IndexOf(':') >= 0) throw new ArgumentException("Invalid ZIP path.", "path");
            foreach (string part in path.Split('/')) if (part.Length == 0 || part == "." || part == ".." || part != part.Trim()) throw new ArgumentException("Invalid ZIP path.", "path");
            foreach (char c in path) if (Char.IsControl(c)) throw new ArgumentException("Invalid ZIP path.", "path");
        }
        internal static void ValidateHash(string hash)
        {
            if (hash == null || hash.Length != 64) throw new ArgumentException("Invalid SHA-256.", "hash");
            foreach (char c in hash) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))) throw new ArgumentException("Invalid SHA-256.", "hash");
        }
        internal static string Hash(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes); StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
    }
}

