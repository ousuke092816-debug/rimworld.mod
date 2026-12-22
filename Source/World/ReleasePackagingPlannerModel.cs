using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.World
{
    public sealed class ReleasePack
    {
        public string Id { get; private set; }
        public ReadOnlyCollection<string> LoadAfter { get; private set; }
        public ReadOnlyCollection<string> ExternalRequirements { get; private set; }
        public ReleasePack(string id, IEnumerable<string> loadAfter)
            : this(id, loadAfter, null) { }
        public ReleasePack(string id, IEnumerable<string> loadAfter, IEnumerable<string> externalRequirements)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentException("Pack ID required.");
            Id = id;
            List<string> dependencies = new List<string>();
            if (loadAfter != null) foreach (string dependency in loadAfter) dependencies.Add(dependency);
            LoadAfter = dependencies.AsReadOnly();
            List<string> external = new List<string>();
            if (externalRequirements != null) foreach (string dependency in externalRequirements) external.Add(dependency);
            ExternalRequirements = external.AsReadOnly();
        }
    }

    public sealed class ReleaseFile
    {
        public string PackId { get; private set; }
        public string Path { get; private set; }
        public string Sha256 { get; private set; }
        public ReleaseFile(string packId, string path, string sha256)
        {
            PackId = packId; Path = path; Sha256 = sha256;
        }
        public static ReleaseFile FromBytes(string packId, string path, byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException("bytes");
            return new ReleaseFile(packId, path, ReleasePackagingPlannerModel.Hash(bytes));
        }
    }

    public sealed class ReleasePackagingPlannerModel
    {
        public const string GameVersion = "1.7";
        public const string ReleaseVersion = "0.4.17";
        public const string ChecksumManifestPath = "SHA256SUMS.txt";
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Dlcs = { "royalty", "ideology", "biotech", "odyssey" };
        public ReadOnlyCollection<ReleasePack> Packs { get; private set; }
        public ReadOnlyCollection<ReleaseFile> Files { get; private set; }
        public string StateDigest { get { return Hash(Encoding.UTF8.GetBytes(ReleasePackagingXmlCodec.Payload(this))); } }

        public ReleasePackagingPlannerModel(string gameVersion, string releaseVersion, IEnumerable<ReleasePack> packs, IEnumerable<ReleaseFile> files)
        {
            if (gameVersion != GameVersion || releaseVersion != ReleaseVersion) throw new ArgumentException("Version mismatch.");
            if (packs == null || files == null) throw new ArgumentNullException();
            List<ReleasePack> p = new List<ReleasePack>(packs);
            ValidateStandardPacks(p);
            List<ReleaseFile> f = new List<ReleaseFile>(files);
            ValidateFiles(p, f);
            f.Sort(delegate(ReleaseFile a, ReleaseFile b) { return StringComparer.Ordinal.Compare(ArchivePath(a), ArchivePath(b)); });
            Packs = p.AsReadOnly(); Files = f.AsReadOnly();
        }

        public static ReadOnlyCollection<ReleasePack> StandardPacks()
        {
            // 22 physical packs: three runtime assemblies and 19 content packs.
            List<ReleasePack> packs = new List<ReleasePack>();
            packs.Add(new ReleasePack("Inheritance.Core", null));
            foreach (string name in new string[] { "World", "Colony" }) packs.Add(new ReleasePack("Inheritance." + name, new string[] { "Inheritance.Core" }));
            packs.Add(new ReleasePack("Inheritance.Genes", new string[] { "Inheritance.Core" }, new string[] { "ludeon.rimworld.biotech" }));
            foreach (string kind in new string[] { "Architecture", "Arsenal", "Species" })
                foreach (string culture in Cultures) packs.Add(new ReleasePack("Inheritance." + kind + "." + culture, new string[] { "Inheritance.Core" }, kind == "Species" ? new string[] { "ludeon.rimworld.biotech", "erdelf.humanoidalienraces" } : null));
            return packs.AsReadOnly();
        }

        public static ReleasePackagingPlannerModel CreateStandard(IEnumerable<ReleaseFile> files)
        { return new ReleasePackagingPlannerModel(GameVersion, ReleaseVersion, StandardPacks(), files); }

        public static void ValidateLoadOrder(IEnumerable<ReleasePack> packs)
        {
            if (packs == null) throw new ArgumentNullException("packs");
            Dictionary<string, int> positions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            List<ReleasePack> list = new List<ReleasePack>(packs);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == null || String.IsNullOrEmpty(list[i].Id) || positions.ContainsKey(list[i].Id)) throw new ArgumentException("Duplicate or missing pack.");
                positions.Add(list[i].Id, i);
            }
            for (int i = 0; i < list.Count; i++)
            {
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string dependency in list[i].LoadAfter)
                {
                    int index;
                    if (String.IsNullOrEmpty(dependency) || !seen.Add(dependency) || !positions.TryGetValue(dependency, out index) || index >= i)
                        throw new ArgumentException("Missing, duplicate, cyclic or out-of-order dependency.");
                }
            }
        }

        private static void ValidateStandardPacks(List<ReleasePack> packs)
        {
            ValidateLoadOrder(packs);
            Dictionary<string, ReleasePack> expected = new Dictionary<string, ReleasePack>(StringComparer.Ordinal);
            foreach (ReleasePack p in StandardPacks()) expected.Add(p.Id, p);
            if (packs.Count != expected.Count) throw new ArgumentException("Incomplete modular pack set.");
            foreach (ReleasePack p in packs)
            {
                ReleasePack template;
                if (!expected.TryGetValue(p.Id, out template) || p.LoadAfter.Count != template.LoadAfter.Count) throw new ArgumentException("Unexpected pack or dependency.");
                for (int i = 0; i < p.LoadAfter.Count; i++) if (p.LoadAfter[i] != template.LoadAfter[i]) throw new ArgumentException("Unexpected dependency.");
                if (p.ExternalRequirements.Count != template.ExternalRequirements.Count) throw new ArgumentException("Unexpected external dependency.");
                for (int i = 0; i < p.ExternalRequirements.Count; i++) if (p.ExternalRequirements[i] != template.ExternalRequirements[i]) throw new ArgumentException("Unexpected external dependency.");
            }
        }

        private static bool ValidPath(string path)
        {
            if (String.IsNullOrEmpty(path) || path.Length > 240 || path[0] == '/' || path.IndexOf('\\') >= 0 || path.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            foreach (string part in path.Split('/'))
            {
                if (part.Length == 0 || part == "." || part == ".." || part.EndsWith(".", StringComparison.Ordinal) || part.EndsWith(" ", StringComparison.Ordinal)) return false;
                foreach (char c in part) if (c < 32 || c > 126 || "<>:\"|?*".IndexOf(c) >= 0) return false;
                string stem = part.Split('.')[0].ToUpperInvariant();
                if (stem == "CON" || stem == "PRN" || stem == "AUX" || stem == "NUL" || (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) && stem[3] >= '1' && stem[3] <= '9')) return false;
            }
            return true;
        }
        private static bool ValidHash(string hash)
        {
            if (hash == null || hash.Length != 64) return false;
            foreach (char c in hash) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            return true;
        }
        private static string ArchivePath(ReleaseFile file) { return file.PackId + "/" + file.Path; }
        private static void ValidateFiles(List<ReleasePack> packs, List<ReleaseFile> files)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ReleasePack pack in packs) ids.Add(pack.Id);
            HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ReleaseFile file in files)
            {
                if (file == null || !ids.Contains(file.PackId) || !ValidPath(file.Path) || !ValidHash(file.Sha256)) throw new ArgumentException("Invalid release file.");
                string path = ArchivePath(file);
                if (!paths.Add(path)) throw new ArgumentException("File collision: " + path);
            }
            foreach (string path in paths)
            {
                int slash = path.IndexOf('/');
                while (slash >= 0) { if (paths.Contains(path.Substring(0, slash))) throw new ArgumentException("File and directory collision."); slash = path.IndexOf('/', slash + 1); }
            }
        }

        public static ReadOnlyCollection<string> PlannedPaths(string packId)
        {
            bool found = false; foreach (ReleasePack p in StandardPacks()) if (p.Id == packId) found = true;
            if (!found) throw new ArgumentException("Unknown pack.");
            List<string> paths = new List<string>(new string[] { "About/About.xml", "LoadFolders.xml", "1.7/Defs/", "1.7/Languages/", "1.7/Patches/" });
            if (packId == "Inheritance.Core" || packId == "Inheritance.World" || packId == "Inheritance.Colony") paths.Add("1.7/Assemblies/" + packId + ".dll");
            foreach (string dlc in Dlcs) paths.Add("1.7/DLC/" + dlc + "/");
            return paths.AsReadOnly();
        }

        public static string LoadFoldersXml()
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = true, NewLineChars = "\n" }))
            {
                w.WriteStartElement("loadFolders"); w.WriteStartElement("v1.7");
                w.WriteElementString("li", "/"); w.WriteElementString("li", "1.7");
                foreach (string dlc in Dlcs) { w.WriteStartElement("li"); w.WriteAttributeString("IfModActive", "ludeon.rimworld." + dlc); w.WriteString("1.7/DLC/" + dlc); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }

        public bool HasRequiredFiles
        {
            get
            {
                HashSet<string> paths = new HashSet<string>(StringComparer.Ordinal);
                foreach (ReleaseFile f in Files) paths.Add(ArchivePath(f));
                foreach (ReleasePack p in Packs)
                {
                    if (!paths.Contains(p.Id + "/About/About.xml") || !paths.Contains(p.Id + "/LoadFolders.xml")) return false;
                    if ((p.Id == "Inheritance.Core" || p.Id == "Inheritance.World" || p.Id == "Inheritance.Colony") && !paths.Contains(p.Id + "/1.7/Assemblies/" + p.Id + ".dll")) return false;
                }
                return true;
            }
        }
        public string ChecksumManifest(IDictionary<string, byte[]> contents)
        {
            if (!HasRequiredFiles) throw new InvalidOperationException("Required inventory is incomplete.");
            if (contents == null || contents.Count != Files.Count) throw new ArgumentException("Complete file bytes required.");
            StringBuilder b = new StringBuilder();
            foreach (ReleaseFile f in Files)
            {
                byte[] bytes;
                if (!contents.TryGetValue(ArchivePath(f), out bytes) || bytes == null || Hash(bytes) != f.Sha256) throw new ArgumentException("File bytes do not match inventory: " + ArchivePath(f));
                if (f.Path == "About/About.xml") { foreach (ReleasePack pack in Packs) if (pack.Id == f.PackId) ValidateAbout(bytes, pack); }
                if (f.Path == "LoadFolders.xml" && !BytesEqual(bytes, new UTF8Encoding(false, true).GetBytes(LoadFoldersXml()))) throw new ArgumentException("Unexpected LoadFolders.xml: " + f.PackId);
                b.Append(f.Sha256).Append("  ").Append(ArchivePath(f)).Append('\n');
            }
            return b.ToString();
        }
        private static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
        private static void ValidateAbout(byte[] bytes, ReleasePack pack)
        {
            string packId = pack.Id;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (MemoryStream stream = new MemoryStream(bytes, false))
            using (XmlReader reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1000000 })) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "ModMetaData" || root.GetElementsByTagName("packageId").Count < 1 || root.SelectNodes("packageId").Count != 1 || root.SelectNodes("supportedVersions").Count != 1 || root.SelectNodes("modVersion").Count != 1 || root.SelectSingleNode("packageId").InnerText != packId.ToLowerInvariant() || root.SelectSingleNode("modVersion").InnerText != ReleaseVersion) throw new ArgumentException("Invalid About.xml: " + packId);
            XmlNode versions = root.SelectSingleNode("supportedVersions");
            if (versions.ChildNodes.Count != 1 || versions.FirstChild.Name != "li" || versions.FirstChild.InnerText != GameVersion) throw new ArgumentException("Invalid supported version: " + packId);
            if (doc.InnerXml.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Excluded content in About.xml.");
            HashSet<string> required = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dep in pack.LoadAfter) required.Add(dep.ToLowerInvariant());
            foreach (string dep in pack.ExternalRequirements) required.Add(dep);
            HashSet<string> actual = new HashSet<string>(StringComparer.Ordinal);
            if (root.SelectNodes("modDependencies").Count > 1 || root.SelectNodes("loadAfter").Count > 1 || root.SelectNodes("loadBefore").Count != 0) throw new ArgumentException("Unsupported or duplicate dependency sections.");
            XmlNode dependencies = root.SelectSingleNode("modDependencies");
            if (dependencies != null) foreach (XmlNode node in dependencies.ChildNodes)
            {
                if (node.Name != "li" || node.SelectNodes("packageId").Count != 1 || !actual.Add(node.SelectSingleNode("packageId").InnerText)) throw new ArgumentException("Invalid dependency.");
            }
            if (!actual.SetEquals(required)) throw new ArgumentException("Unexpected required dependencies: " + packId);
            XmlNode loadAfter = root.SelectSingleNode("loadAfter");
            HashSet<string> after = new HashSet<string>(StringComparer.Ordinal);
            if (loadAfter != null) foreach (XmlNode node in loadAfter.ChildNodes)
            {
                string id = node.InnerText;
                if (node.Name != "li" || node.HasChildNodes && node.FirstChild.NodeType != XmlNodeType.Text ||
                    String.IsNullOrWhiteSpace(id) || id != id.Trim() || id != id.ToLowerInvariant() ||
                    id == packId.ToLowerInvariant() || !after.Add(id)) throw new ArgumentException("Unexpected load order: " + packId);
                foreach (char c in id) if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '.' && c != '_' && c != '-') throw new ArgumentException("Invalid load order package: " + packId);
            }
        }
        internal static string Hash(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create())
            {
                StringBuilder b = new StringBuilder();
                foreach (byte value in sha.ComputeHash(bytes)) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
    }

    public static class ReleasePackagingXmlCodec
    {
        internal static string Payload(ReleasePackagingPlannerModel model)
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false }))
            {
                w.WriteStartElement("releasePackaging"); w.WriteAttributeString("gameVersion", ReleasePackagingPlannerModel.GameVersion); w.WriteAttributeString("releaseVersion", ReleasePackagingPlannerModel.ReleaseVersion);
                w.WriteStartElement("packs");
                foreach (ReleasePack p in model.Packs) { w.WriteStartElement("pack"); w.WriteAttributeString("id", p.Id); foreach (string d in p.LoadAfter) { w.WriteStartElement("after"); w.WriteAttributeString("id", d); w.WriteEndElement(); } foreach (string d in p.ExternalRequirements) { w.WriteStartElement("requires"); w.WriteAttributeString("id", d); w.WriteEndElement(); } w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("files");
                foreach (ReleaseFile f in model.Files) { w.WriteStartElement("file"); w.WriteAttributeString("pack", f.PackId); w.WriteAttributeString("path", f.Path); w.WriteAttributeString("sha256", f.Sha256); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Write(ReleasePackagingPlannerModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            string payload = Payload(model);
            return "<state digest=\"" + model.StateDigest + "\">" + payload + "</state>";
        }
        public static ReleasePackagingPlannerModel Read(string xml)
        {
            if (xml == null || xml.Length > 4000000) throw new ArgumentException("Invalid state XML.");
            try
            {
                XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
                using (StringReader sr = new StringReader(xml))
                using (XmlReader reader = XmlReader.Create(sr, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 })) doc.Load(reader);
                XmlElement root = doc.DocumentElement;
                XmlElement payload = root["releasePackaging"];
                List<ReleasePack> packs = new List<ReleasePack>();
                foreach (XmlNode n in payload["packs"].ChildNodes)
                {
                    XmlElement p = (XmlElement)n; List<string> deps = new List<string>(); List<string> external = new List<string>();
                    foreach (XmlNode d in p.ChildNodes) { if (d.Name == "after") deps.Add(((XmlElement)d).GetAttribute("id")); else if (d.Name == "requires") external.Add(((XmlElement)d).GetAttribute("id")); else throw new FormatException("Unknown dependency."); }
                    packs.Add(new ReleasePack(p.GetAttribute("id"), deps, external));
                }
                List<ReleaseFile> files = new List<ReleaseFile>();
                foreach (XmlNode n in payload["files"].ChildNodes) { XmlElement f = (XmlElement)n; files.Add(new ReleaseFile(f.GetAttribute("pack"), f.GetAttribute("path"), f.GetAttribute("sha256"))); }
                ReleasePackagingPlannerModel model = new ReleasePackagingPlannerModel(payload.GetAttribute("gameVersion"), payload.GetAttribute("releaseVersion"), packs, files);
                if (!String.Equals(xml, Write(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical or altered release state.");
                return model;
            }
            catch (Exception e)
            {
                if (e is OutOfMemoryException) throw;
                throw new FormatException("Invalid release packaging state.", e);
            }
        }
    }
}
