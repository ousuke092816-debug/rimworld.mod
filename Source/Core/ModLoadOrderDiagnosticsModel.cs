using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Offline evaluation only: the caller supplies the actual load-folder documents
    // and the complete active package order. No filesystem or game state is read.
    public sealed class LoadFolderRule151
    {
        public string Folder { get; private set; }
        public string Condition { get; private set; }
        internal LoadFolderRule151(string folder, string condition)
        { Folder = folder; Condition = condition; }
    }

    public sealed class ModLoadOrderDiagnosticsModel
    {
        private const string Har = "erdelf.humanoidalienraces";
        private static readonly string[] Modules = { "inheritance.core", "inheritance.world", "inheritance.colony" };
        private static readonly string[] Gates = { "ludeon.rimworld.royalty", "ludeon.rimworld.ideology", "ludeon.rimworld.biotech", "ludeon.rimworld.odyssey", Har };
        private static readonly string[] CompatPaths = { "Compat/Royalty", "Compat/Ideology", "Compat/Biotech", "Compat/Odyssey", "Compat/HAR" };
        private readonly List<string> order;
        private readonly List<LoadFolderRule151>[] rules;
        public int DlcMask { get; private set; }
        public bool HarActive { get; private set; }
        public ReadOnlyCollection<string> PackageOrder { get { return order.AsReadOnly(); } }

        private ModLoadOrderDiagnosticsModel(int mask, bool har, IEnumerable<string> packages, List<LoadFolderRule151>[] input)
        {
            if (mask < 0 || mask > 15) throw new ArgumentOutOfRangeException("mask");
            if (packages == null) throw new ArgumentNullException("packages");
            DlcMask = mask; HarActive = har;
            order = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in packages)
            {
                string id = PackageId(item);
                if (!seen.Add(id)) throw new ArgumentException("Duplicate package ID.", "packages");
                if (order.Count >= 4096) throw new ArgumentException("Too many packages.", "packages");
                order.Add(id);
            }
            if (order.Count == 0) throw new ArgumentException("Package order cannot be empty.", "packages");
            rules = new List<LoadFolderRule151>[3];
            for (int i = 0; i < 3; i++) rules[i] = ValidateRules(input[i]);
        }

        // The bit order is Royalty, Ideology, Biotech, Odyssey. A missing
        // LoadFolders.xml can be represented explicitly by ImplicitRootXml.
        public const string ImplicitRootXml = "<loadFolders><v1.7><li>/</li></v1.7></loadFolders>";
        public static ModLoadOrderDiagnosticsModel Create(int mask, bool har, IEnumerable<string> packages, string coreXml, string worldXml, string colonyXml)
        {
            return new ModLoadOrderDiagnosticsModel(mask, har, packages, new List<LoadFolderRule151>[] {
                ReadLoadFolders(coreXml), ReadLoadFolders(worldXml), ReadLoadFolders(colonyXml) });
        }

        public ReadOnlyCollection<LoadFolderRule151> Rules(int moduleIndex)
        { CheckModule(moduleIndex); return rules[moduleIndex].AsReadOnly(); }

        public ReadOnlyCollection<string> ActiveFolders(int moduleIndex)
        {
            CheckModule(moduleIndex);
            List<string> result = new List<string>();
            foreach (LoadFolderRule151 rule in rules[moduleIndex])
                if (IsActive(rule.Condition)) result.Add(rule.Folder);
            return result.AsReadOnly();
        }

        // Issues are derived from inputs, never restored as trusted state.
        public ReadOnlyCollection<string> Diagnose()
        {
            List<string> result = new List<string>();
            int[] index = new int[3];
            for (int i = 0; i < 3; i++)
            {
                index[i] = order.IndexOf(Modules[i]);
                if (index[i] < 0) result.Add("MissingPackage:" + Modules[i]);
                bool root = false;
                foreach (LoadFolderRule151 rule in rules[i])
                {
                    if (rule.Folder == "/" && rule.Condition.Length == 0) root = true;
                    for (int gate = 0; gate < Gates.Length; gate++)
                        if ((String.Equals(rule.Folder, CompatPaths[gate], StringComparison.OrdinalIgnoreCase) || rule.Folder.StartsWith(CompatPaths[gate] + "/", StringComparison.OrdinalIgnoreCase)) && rule.Condition != Gates[gate])
                            result.Add("WrongFolderCondition:" + Modules[i] + ":" + rule.Folder);
                }
                if (!root) result.Add("MissingUnconditionalRoot:" + Modules[i]);
            }
            for (int i = 0; i < 3; i++)
                for (int j = i + 1; j < 3; j++)
                    if (index[i] >= 0 && index[j] >= 0 && index[i] > index[j])
                        result.Add("WrongOrder:" + Modules[i] + ":" + Modules[j]);
            return result.AsReadOnly();
        }

        public string ToXml()
        {
            string payload = WritePayload();
            StringBuilder sb = new StringBuilder();
            XmlWriterSettings settings = WriterSettings();
            using (XmlWriter writer = XmlWriter.Create(sb, settings))
            {
                writer.WriteStartElement("diagnostic");
                writer.WriteAttributeString("sha256", Hash(payload));
                writer.WriteRaw(payload);
                writer.WriteEndElement();
            }
            return sb.ToString();
        }

        public string Digest { get { return Hash(WritePayload()); } }

        public static ModLoadOrderDiagnosticsModel FromXml(string xml)
        {
            XmlDocument doc = Parse(xml);
            XmlElement root = doc.DocumentElement;
            RequireElement(root, "diagnostic", "sha256");
            string digest = root.GetAttribute("sha256");
            List<XmlElement> top = Children(root);
            if (top.Count != 1) throw new FormatException("Invalid snapshot envelope.");
            XmlElement data = top[0];
            RequireElement(data, "snapshot", "mask", "har");
            int mask;
            if (!Int32.TryParse(data.GetAttribute("mask"), out mask)) throw new FormatException("Invalid mask.");
            bool har;
            if (data.GetAttribute("har") == "true") har = true;
            else if (data.GetAttribute("har") == "false") har = false;
            else throw new FormatException("Invalid flag.");
            List<XmlElement> sections = Children(data);
            if (sections.Count != 4) throw new FormatException("Invalid sections.");
            RequireElement(sections[0], "packages");
            List<string> packages = new List<string>();
            foreach (XmlElement e in Children(sections[0]))
            { RequireElement(e, "package", "id"); RequireEmpty(e); packages.Add(e.GetAttribute("id")); }
            List<LoadFolderRule151>[] parsed = new List<LoadFolderRule151>[3];
            for (int i = 0; i < 3; i++)
            {
                RequireElement(sections[i + 1], "module", "id");
                if (sections[i + 1].GetAttribute("id") != Modules[i]) throw new FormatException("Invalid module order.");
                parsed[i] = new List<LoadFolderRule151>();
                foreach (XmlElement e in Children(sections[i + 1]))
                {
                    RequireElement(e, "folder", "path", "condition"); RequireEmpty(e);
                    parsed[i].Add(new LoadFolderRule151(e.GetAttribute("path"), e.GetAttribute("condition")));
                }
            }
            ModLoadOrderDiagnosticsModel model = new ModLoadOrderDiagnosticsModel(mask, har, packages, parsed);
            if (digest != model.Digest || xml != model.ToXml()) throw new FormatException("Snapshot integrity or canonical form mismatch.");
            return model;
        }

        private string WritePayload()
        {
            StringBuilder sb = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(sb, WriterSettings()))
            {
                w.WriteStartElement("snapshot"); w.WriteAttributeString("mask", DlcMask.ToString(System.Globalization.CultureInfo.InvariantCulture));
                w.WriteAttributeString("har", HarActive ? "true" : "false");
                w.WriteStartElement("packages");
                foreach (string id in order) { w.WriteStartElement("package"); w.WriteAttributeString("id", id); w.WriteEndElement(); }
                w.WriteEndElement();
                for (int i = 0; i < 3; i++)
                {
                    w.WriteStartElement("module"); w.WriteAttributeString("id", Modules[i]);
                    foreach (LoadFolderRule151 r in rules[i])
                    { w.WriteStartElement("folder"); w.WriteAttributeString("path", r.Folder); w.WriteAttributeString("condition", r.Condition); w.WriteEndElement(); }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return sb.ToString();
        }

        private static XmlWriterSettings WriterSettings()
        { return new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None }; }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder sb = new StringBuilder(64);
                foreach (byte b in bytes) sb.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        private bool IsActive(string condition)
        {
            if (condition.Length == 0) return true;
            for (int i = 0; i < 4; i++) if (condition == Gates[i]) return (DlcMask & (1 << i)) != 0;
            return condition == Har && HarActive;
        }
        private static void CheckModule(int i) { if (i < 0 || i >= 3) throw new ArgumentOutOfRangeException("moduleIndex"); }
        private static XmlDocument Parse(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 1048576) throw new ArgumentException("Invalid XML length.", "xml");
            RejectExcluded(xml);
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1048576 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            return doc;
        }
        private static List<LoadFolderRule151> ReadLoadFolders(string xml)
        {
            XmlDocument doc = Parse(xml);
            RequireElement(doc.DocumentElement, "loadFolders");
            List<XmlElement> versions = Children(doc.DocumentElement);
            if (versions.Count != 1) throw new FormatException("Expected one version section.");
            RequireElement(versions[0], "v1.7");
            List<LoadFolderRule151> result = new List<LoadFolderRule151>();
            foreach (XmlElement e in Children(versions[0]))
            {
                if (e.Name != "li" || e.NamespaceURI.Length != 0 || e.Attributes.Count > 1 || (e.Attributes.Count == 1 && e.Attributes[0].Name != "IfModActive")) throw new FormatException("Unsupported folder rule.");
                foreach (XmlNode node in e.ChildNodes) if (node.NodeType != XmlNodeType.Text && node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Invalid folder content.");
                string condition = e.HasAttribute("IfModActive") ? e.GetAttribute("IfModActive") : "";
                if (e.HasAttribute("IfModActive") && condition.Length == 0) throw new FormatException("Empty condition.");
                result.Add(new LoadFolderRule151(e.InnerText.Trim(), condition));
            }
            return ValidateRules(result);
        }
        private static List<LoadFolderRule151> ValidateRules(List<LoadFolderRule151> input)
        {
            if (input == null || input.Count == 0 || input.Count > 1024) throw new ArgumentException("Invalid folder rules.");
            List<LoadFolderRule151> result = new List<LoadFolderRule151>();
            HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (LoadFolderRule151 r in input)
            {
                if (r == null || r.Folder == null || r.Condition == null) throw new ArgumentException("Null rule.");
                string folder = r.Folder;
                if (folder.Length == 0 || folder.Length > 256 || folder != folder.Trim()) throw new ArgumentException("Invalid folder path.");
                RejectExcluded(folder);
                if (folder != "/")
                {
                    string[] parts = folder.Split('/');
                    foreach (string part in parts)
                    {
                        if (part.Length == 0 || part == "." || part == "..") throw new ArgumentException("Invalid folder path.");
                        foreach (char c in part) if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid folder path.");
                    }
                }
                if (!paths.Add(folder)) throw new ArgumentException("Duplicate folder path.");
                string condition = r.Condition.Length == 0 ? "" : PackageId(r.Condition);
                if (condition.Length != 0 && Array.IndexOf(Gates, condition) < 0) throw new ArgumentException("Unsupported condition.");
                result.Add(new LoadFolderRule151(folder, condition));
            }
            return result;
        }
        private static string PackageId(string value)
        {
            if (value == null) throw new ArgumentNullException("value");
            if (value.Length == 0 || value.Length > 256 || value != value.Trim()) throw new ArgumentException("Invalid package ID.");
            RejectExcluded(value);
            string id = value.ToLowerInvariant();
            string[] parts = id.Split('.');
            if (parts.Length < 2) throw new ArgumentException("Invalid package ID.");
            foreach (string part in parts)
            {
                if (part.Length == 0) throw new ArgumentException("Invalid package ID.");
                foreach (char c in part) if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-')) throw new ArgumentException("Invalid package ID.");
            }
            return id;
        }
        private static void RejectExcluded(string value)
        {
            char[] forbidden = { 'a', 'n', 'o', 'm', 'a', 'l', 'y' };
            if (value.IndexOf(new string(forbidden), StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported input.");
        }
        private static void RequireElement(XmlElement e, string name, params string[] attrs)
        {
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attrs.Length) throw new FormatException("Unexpected XML element.");
            foreach (string attr in attrs) if (!e.HasAttribute(attr)) throw new FormatException("Missing XML attribute.");
        }
        private static List<XmlElement> Children(XmlElement e)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode n in e.ChildNodes)
            {
                XmlElement child = n as XmlElement;
                if (child != null) result.Add(child);
                else if (n.NodeType != XmlNodeType.Whitespace && n.NodeType != XmlNodeType.SignificantWhitespace && n.NodeType != XmlNodeType.Comment) throw new FormatException("Unexpected XML content.");
            }
            return result;
        }
        private static void RequireEmpty(XmlElement e) { if (e.HasChildNodes) throw new FormatException("Expected empty element."); }
    }
}
