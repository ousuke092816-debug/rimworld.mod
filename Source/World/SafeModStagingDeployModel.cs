using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum SafeModDiffKind { Add, Update, Unchanged, ForbiddenOverwrite }
    public enum SafeModRollbackKind { DeleteAdded, RestoreOriginal }

    // Values are snapshots, never handles to files. The caller must obtain them safely.
    public sealed class SafeModFile
    {
        private readonly byte[] bytes;
        public string Path { get; private set; }
        public string Sha256 { get; private set; }
        public byte[] Bytes { get { return (byte[])bytes.Clone(); } }
        public SafeModFile(string path, byte[] content, string expectedSha256)
        {
            Path = SafeModStagingDeployModel.ValidatePath(path);
            if (content == null) throw new ArgumentNullException("content");
            bytes = (byte[])content.Clone();
            Sha256 = SafeModStagingDeployModel.Hash(bytes);
            if (expectedSha256 == null || !String.Equals(Sha256, expectedSha256, StringComparison.Ordinal))
                throw new ArgumentException("Content SHA-256 does not match the verified digest.");
        }
    }

    public sealed class SafeModPlanEntry
    {
        public string Path { get; internal set; }
        public SafeModDiffKind Kind { get; internal set; }
        public SafeModFile Staged { get; internal set; }
        public SafeModFile Original { get; internal set; }
    }

    public sealed class SafeModRollbackEntry
    {
        public string Path { get; internal set; }
        public SafeModRollbackKind Kind { get; internal set; }
        public SafeModFile Original { get; internal set; }
    }

    public sealed class SafeModStagingDeployModel
    {
        private readonly ReadOnlyCollection<SafeModFile> staged;
        private readonly ReadOnlyCollection<SafeModFile> originals;
        private readonly ReadOnlyCollection<string> writable;
        private readonly ReadOnlyCollection<string> protectedPaths;
        private readonly ReadOnlyCollection<SafeModPlanEntry> plan;
        private readonly ReadOnlyCollection<SafeModRollbackEntry> rollback;
        private readonly ReadOnlyCollection<SafeModFile> backup;
        public ReadOnlyCollection<SafeModFile> Staged { get { return staged; } }
        public ReadOnlyCollection<SafeModFile> Originals { get { return originals; } }
        public ReadOnlyCollection<string> WritablePaths { get { return writable; } }
        public ReadOnlyCollection<string> ProtectedPaths { get { return protectedPaths; } }
        public ReadOnlyCollection<SafeModPlanEntry> DeployPlan { get { return plan; } }
        public ReadOnlyCollection<SafeModRollbackEntry> RollbackPlan { get { return rollback; } }
        public ReadOnlyCollection<SafeModFile> BackupManifest { get { return backup; } }
        public bool CanDeploy { get; private set; }
        public string StateDigest { get { return Hash(Encoding.UTF8.GetBytes(SafeModStagingXmlCodec.Payload(this))); } }

        public SafeModStagingDeployModel(IEnumerable<SafeModFile> stagedFiles, IEnumerable<SafeModFile> existingFiles,
            IEnumerable<string> explicitlyWritablePaths, IEnumerable<string> additionalProtectedPaths)
        {
            List<SafeModFile> s = SortFiles(stagedFiles), o = SortFiles(existingFiles);
            List<string> w = SortPaths(explicitlyWritablePaths), p = SortPaths(additionalProtectedPaths);
            staged = s.AsReadOnly(); originals = o.AsReadOnly(); writable = w.AsReadOnly(); protectedPaths = p.AsReadOnly();
            Dictionary<string, SafeModFile> old = Map(o);
            HashSet<string> allowed = new HashSet<string>(w, StringComparer.OrdinalIgnoreCase);
            List<SafeModPlanEntry> entries = new List<SafeModPlanEntry>();
            List<SafeModRollbackEntry> undo = new List<SafeModRollbackEntry>();
            List<SafeModFile> backups = new List<SafeModFile>();
            CanDeploy = true;
            foreach (SafeModFile file in s)
            {
                SafeModFile previous;
                old.TryGetValue(file.Path, out previous);
                bool forbidden = !allowed.Contains(file.Path) || IsProtected(file.Path, p) ||
                    HasFileTreeConflict(file.Path, s) || HasFileTreeConflict(file.Path, o) ||
                    (previous != null && !String.Equals(file.Path, previous.Path, StringComparison.Ordinal));
                SafeModDiffKind kind = forbidden ? SafeModDiffKind.ForbiddenOverwrite : previous == null ? SafeModDiffKind.Add :
                    previous.Sha256 == file.Sha256 ? SafeModDiffKind.Unchanged : SafeModDiffKind.Update;
                entries.Add(new SafeModPlanEntry { Path = file.Path, Kind = kind, Staged = file, Original = previous });
                if (forbidden) CanDeploy = false;
                if (kind == SafeModDiffKind.Add || kind == SafeModDiffKind.Update)
                {
                    undo.Add(new SafeModRollbackEntry { Path = file.Path, Kind = previous == null ? SafeModRollbackKind.DeleteAdded : SafeModRollbackKind.RestoreOriginal, Original = previous });
                    if (previous != null) backups.Add(previous);
                }
            }
            plan = entries.AsReadOnly(); rollback = undo.AsReadOnly(); backup = backups.AsReadOnly();
        }

        // Backup must contain exactly the original bytes for every update; additions are recorded as absent in RollbackPlan.
        public bool VerifyBackup(IEnumerable<SafeModFile> backupFiles)
        {
            return SameFiles(backup, backupFiles);
        }
        // A full target inventory is required, including unrelated files, so unexpected changes fail verification.
        public bool VerifyRollback(IEnumerable<SafeModFile> targetFiles)
        {
            return SameFiles(originals, targetFiles);
        }
        public bool ReadyToDeploy(IEnumerable<SafeModFile> backupFiles, IEnumerable<SafeModFile> currentTargetFiles)
        {
            return CanDeploy && VerifyBackup(backupFiles) && SameFiles(originals, currentTargetFiles);
        }
        private static bool SameFiles(IEnumerable<SafeModFile> expected, IEnumerable<SafeModFile> actual)
        {
            try
            {
                Dictionary<string, SafeModFile> a = Map(SortFiles(actual));
                int count = 0;
                foreach (SafeModFile e in expected)
                {
                    count++;
                    SafeModFile f;
                    if (!a.TryGetValue(e.Path, out f) || !String.Equals(e.Path, f.Path, StringComparison.Ordinal) || e.Sha256 != f.Sha256) return false;
                }
                return count == a.Count;
            }
            catch (ArgumentException) { return false; }
        }
        private static bool IsProtected(string path, List<string> extra)
        {
            string[] builtIn = { "Inheritance.Core", "Inheritance.World", "Inheritance.Colony" };
            foreach (string prefix in builtIn) if (Under(path, prefix) || Under(prefix, path)) return true;
            foreach (string prefix in extra) if (Under(path, prefix) || Under(prefix, path)) return true;
            return false;
        }
        private static bool HasFileTreeConflict(string path, IEnumerable<SafeModFile> files)
        {
            foreach (SafeModFile file in files)
                if (!String.Equals(path, file.Path, StringComparison.OrdinalIgnoreCase) &&
                    (Under(path, file.Path) || Under(file.Path, path))) return true;
            return false;
        }
        private static bool Under(string path, string prefix)
        {
            return path.Equals(prefix, StringComparison.OrdinalIgnoreCase) || path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase);
        }
        private static List<SafeModFile> SortFiles(IEnumerable<SafeModFile> files)
        {
            if (files == null) throw new ArgumentNullException("files");
            List<SafeModFile> list = new List<SafeModFile>();
            foreach (SafeModFile file in files) { if (file == null) throw new ArgumentException("Null file."); list.Add(file); }
            list.Sort(delegate(SafeModFile a, SafeModFile b) { return StringComparer.Ordinal.Compare(a.Path, b.Path); });
            Map(list);
            return list;
        }
        private static Dictionary<string, SafeModFile> Map(IEnumerable<SafeModFile> files)
        {
            Dictionary<string, SafeModFile> result = new Dictionary<string, SafeModFile>(StringComparer.OrdinalIgnoreCase);
            foreach (SafeModFile f in files) { if (result.ContainsKey(f.Path)) throw new ArgumentException("Duplicate path."); result.Add(f.Path, f); }
            return result;
        }
        private static List<string> SortPaths(IEnumerable<string> paths)
        {
            if (paths == null) throw new ArgumentNullException("paths");
            List<string> result = new List<string>();
            HashSet<string> unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string path in paths) { string p = ValidatePath(path); if (!unique.Add(p)) throw new ArgumentException("Duplicate path."); result.Add(p); }
            result.Sort(StringComparer.Ordinal); return result;
        }
        public static string ValidatePath(string path)
        {
            if (String.IsNullOrEmpty(path) || path.Length > 1024 || path[0] == '/' || path[0] == '\\' || path.IndexOf('\\') >= 0)
                throw new ArgumentException("Only canonical, relative forward-slash paths are accepted.");
            string[] parts = path.Split('/');
            foreach (string part in parts)
            {
                if (part.Length == 0 || part == "." || part == ".." || part.EndsWith(".", StringComparison.Ordinal) || part.EndsWith(" ", StringComparison.Ordinal)) throw new ArgumentException("Invalid path component.");
                foreach (char c in part) if (c < 32 || c == ':' || c == '*' || c == '?' || c == '"' || c == '<' || c == '>' || c == '|') throw new ArgumentException("Invalid path character.");
                string stem = part.Split('.')[0].ToUpperInvariant();
                if (stem == "CON" || stem == "PRN" || stem == "AUX" || stem == "NUL" || stem == "CONIN$" || stem == "CONOUT$" ||
                    (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) &&
                    ((stem[3] >= '1' && stem[3] <= '9') || stem[3] == '\u00b9' || stem[3] == '\u00b2' || stem[3] == '\u00b3'))) throw new ArgumentException("Reserved path component.");
            }
            try { XmlConvert.VerifyXmlChars(path); }
            catch (XmlException) { throw new ArgumentException("Path contains invalid XML characters."); }
            return path;
        }
        public static string Hash(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException("bytes");
            using (SHA256 sha = SHA256.Create())
            {
                byte[] digest = sha.ComputeHash(bytes); StringBuilder b = new StringBuilder(64);
                foreach (byte value in digest) b.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
    }

    public static class SafeModStagingXmlCodec
    {
        internal static string Payload(SafeModStagingDeployModel model)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter x = XmlWriter.Create(b, settings))
            {
                x.WriteStartElement("State");
                WritePaths(x, "Writable", model.WritablePaths); WritePaths(x, "Protected", model.ProtectedPaths);
                WriteFiles(x, "Staged", model.Staged); WriteFiles(x, "Originals", model.Originals);
                x.WriteEndElement();
            }
            return b.ToString();
        }
        private static void WritePaths(XmlWriter x, string name, IEnumerable<string> paths)
        {
            x.WriteStartElement(name); foreach (string path in paths) { x.WriteStartElement("Path"); x.WriteString(path); x.WriteEndElement(); } x.WriteEndElement();
        }
        private static void WriteFiles(XmlWriter x, string name, IEnumerable<SafeModFile> files)
        {
            x.WriteStartElement(name);
            foreach (SafeModFile file in files) { x.WriteStartElement("File"); x.WriteAttributeString("path", file.Path); x.WriteAttributeString("sha256", file.Sha256); x.WriteString(Convert.ToBase64String(file.Bytes)); x.WriteEndElement(); }
            x.WriteEndElement();
        }
        public static string Serialize(SafeModStagingDeployModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            return "<SafeModStaging version=\"1\" StateDigest=\"" + model.StateDigest + "\">" + Payload(model) + "</SafeModStaging>";
        }
        public static SafeModStagingDeployModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 67108864 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "SafeModStaging" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            XmlNode state = root.SelectSingleNode("State");
            if (state == null) throw new FormatException("Missing state.");
            SafeModStagingDeployModel result = new SafeModStagingDeployModel(ReadFiles(state, "Staged"), ReadFiles(state, "Originals"), ReadPaths(state, "Writable"), ReadPaths(state, "Protected"));
            if (!String.Equals(xml, Serialize(result), StringComparison.Ordinal)) throw new FormatException("Noncanonical or altered state.");
            return result;
        }
        private static List<string> ReadPaths(XmlNode state, string name)
        {
            XmlNode parent = state.SelectSingleNode(name); if (parent == null) throw new FormatException("Missing paths.");
            List<string> result = new List<string>(); foreach (XmlNode n in parent.ChildNodes) { if (n.Name != "Path") throw new FormatException("Invalid path node."); result.Add(n.InnerText); } return result;
        }
        private static List<SafeModFile> ReadFiles(XmlNode state, string name)
        {
            XmlNode parent = state.SelectSingleNode(name); if (parent == null) throw new FormatException("Missing files.");
            List<SafeModFile> result = new List<SafeModFile>();
            foreach (XmlNode n in parent.ChildNodes)
            {
                XmlElement e = n as XmlElement; if (e == null || e.Name != "File") throw new FormatException("Invalid file node.");
                result.Add(new SafeModFile(e.GetAttribute("path"), Convert.FromBase64String(e.InnerText), e.GetAttribute("sha256")));
            }
            return result;
        }
    }
}
