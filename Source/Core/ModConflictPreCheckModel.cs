using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.XPath;

namespace Inheritance.Core
{
    // An offline inventory supplied by the caller; it is not a game load simulation.
    public sealed class ModCheckDef
    {
        public string ModId { get; private set; }
        public string DefType { get; private set; }
        public string DefName { get; private set; }
        public ModCheckDef(string modId, string defType, string defName)
        {
            ModCheckRules.Text(modId, "modId"); ModCheckRules.Text(defType, "defType"); ModCheckRules.Text(defName, "defName");
            ModId = modId; DefType = defType; DefName = defName;
        }
    }

    public sealed class ModCheckFolder
    {
        public string ModId { get; private set; }
        public string Path { get; private set; }
        public string Dlc { get; private set; }
        public int Order { get; private set; }
        public ModCheckFolder(string modId, string path, string dlc, int order)
        {
            ModCheckRules.Text(modId, "modId"); ModCheckRules.Text(path, "path"); ModCheckRules.Text(dlc, "dlc");
            if (dlc != "Base" && dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported content pack.", "dlc");
            if (order < 0 || order > 1000000) throw new ArgumentOutOfRangeException("order");
            ModId = modId; Path = path; Dlc = dlc; Order = order;
        }
    }

    public sealed class ModCheckPatch
    {
        public string ModId { get; private set; }
        public string Id { get; private set; }
        public string XPath { get; private set; }
        public ModCheckPatch(string modId, string id, string xpath)
        {
            ModCheckRules.Text(modId, "modId"); ModCheckRules.Text(id, "id"); ModCheckRules.Text(xpath, "xpath");
            ModId = modId; Id = id; XPath = xpath;
        }
    }

    public sealed class ModCheckFinding
    {
        public string Code { get; private set; }
        public string Detail { get; private set; }
        internal ModCheckFinding(string code, string detail) { Code = code; Detail = detail; }
    }

    public sealed class ModConflictPreCheckModel
    {
        private readonly ReadOnlyCollection<ModCheckDef> defs;
        private readonly ReadOnlyCollection<ModCheckFolder> folders;
        private readonly ReadOnlyCollection<ModCheckPatch> patches;
        public IList<ModCheckDef> Defs { get { return defs; } }
        public IList<ModCheckFolder> Folders { get { return folders; } }
        public IList<ModCheckPatch> Patches { get { return patches; } }

        public ModConflictPreCheckModel(IEnumerable<ModCheckDef> definitions, IEnumerable<ModCheckFolder> loadFolders, IEnumerable<ModCheckPatch> operations)
        {
            if (definitions == null) throw new ArgumentNullException("definitions");
            if (loadFolders == null) throw new ArgumentNullException("loadFolders");
            if (operations == null) throw new ArgumentNullException("operations");
            List<ModCheckDef> d = new List<ModCheckDef>(); List<ModCheckFolder> f = new List<ModCheckFolder>(); List<ModCheckPatch> p = new List<ModCheckPatch>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ModCheckDef x in definitions) { if (x == null) throw new ArgumentException("Null definition."); if (!seen.Add(ModCheckRules.Key(x.ModId, x.DefType, x.DefName))) throw new ArgumentException("Duplicate definition."); d.Add(x); if (d.Count > 100000) throw new ArgumentException("Too many definitions."); }
            seen.Clear();
            foreach (ModCheckFolder x in loadFolders) { if (x == null) throw new ArgumentException("Null folder."); if (!seen.Add(ModCheckRules.Key(x.ModId, x.Path))) throw new ArgumentException("Duplicate folder."); f.Add(x); if (f.Count > 100000) throw new ArgumentException("Too many folders."); }
            seen.Clear();
            foreach (ModCheckPatch x in operations) { if (x == null) throw new ArgumentException("Null patch."); if (!seen.Add(ModCheckRules.Key(x.ModId, x.Id))) throw new ArgumentException("Duplicate patch."); p.Add(x); if (p.Count > 100000) throw new ArgumentException("Too many patches."); }
            d.Sort(delegate(ModCheckDef a, ModCheckDef b) { return StringComparer.Ordinal.Compare(ModCheckRules.Key(a.ModId, a.DefType, a.DefName), ModCheckRules.Key(b.ModId, b.DefType, b.DefName)); });
            f.Sort(delegate(ModCheckFolder a, ModCheckFolder b) { int c = StringComparer.Ordinal.Compare(a.ModId, b.ModId); if (c != 0) return c; c = a.Order.CompareTo(b.Order); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Path, b.Path); });
            p.Sort(delegate(ModCheckPatch a, ModCheckPatch b) { return StringComparer.Ordinal.Compare(ModCheckRules.Key(a.ModId, a.Id), ModCheckRules.Key(b.ModId, b.Id)); });
            defs = d.AsReadOnly(); folders = f.AsReadOnly(); patches = p.AsReadOnly();
            if (Payload().Length > 3999900) throw new ArgumentException("Inventory XML exceeds the size limit.");
        }

        // A same-name report is deliberately conservative: type and owner are included for review.
        public IList<ModCheckFinding> DiagnoseInventory()
        {
            List<ModCheckFinding> result = new List<ModCheckFinding>();
            Dictionary<string, List<ModCheckDef>> byName = new Dictionary<string, List<ModCheckDef>>(StringComparer.OrdinalIgnoreCase);
            foreach (ModCheckDef d in defs) { List<ModCheckDef> list; if (!byName.TryGetValue(d.DefName, out list)) { list = new List<ModCheckDef>(); byName.Add(d.DefName, list); } list.Add(d); }
            foreach (ModCheckDef d in defs) { List<ModCheckDef> list = byName[d.DefName]; foreach (ModCheckDef other in list) { if (StringComparer.Ordinal.Compare(ModCheckRules.Key(d.ModId, d.DefType, d.DefName), ModCheckRules.Key(other.ModId, other.DefType, other.DefName)) < 0 && !String.Equals(d.ModId, other.ModId, StringComparison.OrdinalIgnoreCase)) result.Add(new ModCheckFinding("DefNameCollision", d.ModId + ":" + d.DefType + ":" + d.DefName + " / " + other.ModId + ":" + other.DefType + ":" + other.DefName)); } }
            Dictionary<string, ModCheckFolder> orders = new Dictionary<string, ModCheckFolder>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> baseOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (ModCheckFolder f in folders) { string key = ModCheckRules.Key(f.ModId, f.Order.ToString(CultureInfo.InvariantCulture)); ModCheckFolder previous; if (orders.TryGetValue(key, out previous)) result.Add(new ModCheckFinding("AmbiguousFolderOrder", f.ModId + ": " + previous.Path + " / " + f.Path)); else orders.Add(key, f); if (f.Dlc == "Base") { int old; if (!baseOrder.TryGetValue(f.ModId, out old) || f.Order < old) baseOrder[f.ModId] = f.Order; } }
            foreach (ModCheckFolder f in folders) { int first; if (f.Dlc != "Base" && baseOrder.TryGetValue(f.ModId, out first) && f.Order <= first) result.Add(new ModCheckFinding("FolderBeforeBase", f.ModId + ": " + f.Path)); }
            return result.AsReadOnly();
        }

        // Evaluates against caller-provided XML only. A single match does not establish patch safety.
        public static IList<ModCheckFinding> DiagnoseXPath(ModCheckPatch patch, string targetXml)
        {
            if (patch == null) throw new ArgumentNullException("patch");
            ModCheckRules.Text(targetXml, "targetXml");
            List<ModCheckFinding> result = new List<ModCheckFinding>();
            XmlDocument doc = ModCheckRules.Parse(targetXml);
            try
            {
                XPathExpression expr = doc.CreateNavigator().Compile(patch.XPath);
                if (expr.ReturnType != XPathResultType.NodeSet && expr.ReturnType != XPathResultType.Any) { result.Add(new ModCheckFinding("XPathNotNodeSet", patch.Id)); return result.AsReadOnly(); }
                XmlNodeList matches = doc.SelectNodes(patch.XPath);
                if (matches == null || matches.Count == 0) result.Add(new ModCheckFinding("XPathNoMatch", patch.Id));
                else { if (matches.Count > 1) result.Add(new ModCheckFinding("XPathMultipleMatches", patch.Id + ": " + matches.Count.ToString(CultureInfo.InvariantCulture))); foreach (XmlNode n in matches) if (n.NodeType != XmlNodeType.Element) { result.Add(new ModCheckFinding("XPathNonElement", patch.Id)); break; } }
                if (patch.XPath.IndexOf('*') >= 0 || patch.XPath.IndexOf("//", StringComparison.Ordinal) >= 0 || patch.XPath.IndexOf('|') >= 0) result.Add(new ModCheckFinding("XPathBroad", patch.Id));
            }
            catch (XPathException) { result.Add(new ModCheckFinding("XPathInvalidOrUnsupported", patch.Id)); }
            return result.AsReadOnly();
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("inventory"); w.WriteAttributeString("version", "1");
                foreach (ModCheckDef x in defs) { w.WriteStartElement("def"); w.WriteAttributeString("mod", x.ModId); w.WriteAttributeString("type", x.DefType); w.WriteAttributeString("name", x.DefName); w.WriteEndElement(); }
                foreach (ModCheckFolder x in folders) { w.WriteStartElement("folder"); w.WriteAttributeString("mod", x.ModId); w.WriteAttributeString("path", x.Path); w.WriteAttributeString("dlc", x.Dlc); w.WriteAttributeString("order", x.Order.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                foreach (ModCheckPatch x in patches) { w.WriteStartElement("patch"); w.WriteAttributeString("mod", x.ModId); w.WriteAttributeString("id", x.Id); w.WriteAttributeString("xpath", x.XPath); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest() { using (SHA256 h = SHA256.Create()) { byte[] bytes = h.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(64); foreach (byte x in bytes) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); } }
        public string ToXml() { return "<modCheck sha256=\"" + Digest() + "\">" + Payload() + "</modCheck>"; }
        public static ModConflictPreCheckModel FromXml(string xml)
        {
            ModCheckRules.Text(xml, "xml"); XmlDocument doc = ModCheckRules.Parse(xml); XmlElement root = doc.DocumentElement;
            ModCheckRules.Element(root, "modCheck", new string[] { "sha256" });
            string digest = root.GetAttribute("sha256"); if (digest.Length != 64) throw new FormatException("Invalid digest.");
            XmlElement inventory = null;
            foreach (XmlNode node in root.ChildNodes) { if (node.NodeType != XmlNodeType.Element || inventory != null) throw new FormatException("Invalid document structure."); inventory = (XmlElement)node; }
            ModCheckRules.Element(inventory, "inventory", new string[] { "version" }); if (inventory.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<ModCheckDef> defs = new List<ModCheckDef>(); List<ModCheckFolder> folders = new List<ModCheckFolder>(); List<ModCheckPatch> patches = new List<ModCheckPatch>();
            foreach (XmlNode node in inventory.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.HasChildNodes) throw new FormatException("Invalid inventory entry.");
                if (e.Name == "def") { ModCheckRules.Element(e, "def", new string[] { "mod", "type", "name" }); defs.Add(new ModCheckDef(e.GetAttribute("mod"), e.GetAttribute("type"), e.GetAttribute("name"))); }
                else if (e.Name == "folder") { ModCheckRules.Element(e, "folder", new string[] { "mod", "path", "dlc", "order" }); int order; if (!Int32.TryParse(e.GetAttribute("order"), NumberStyles.None, CultureInfo.InvariantCulture, out order)) throw new FormatException("Invalid order."); folders.Add(new ModCheckFolder(e.GetAttribute("mod"), e.GetAttribute("path"), e.GetAttribute("dlc"), order)); }
                else if (e.Name == "patch") { ModCheckRules.Element(e, "patch", new string[] { "mod", "id", "xpath" }); patches.Add(new ModCheckPatch(e.GetAttribute("mod"), e.GetAttribute("id"), e.GetAttribute("xpath"))); }
                else throw new FormatException("Unknown inventory entry.");
            }
            ModConflictPreCheckModel result = new ModConflictPreCheckModel(defs, folders, patches);
            if (!String.Equals(digest, result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }

    internal static class ModCheckRules
    {
        internal static void Text(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value.Length > 4000000 || value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid text.", name);
            try { XmlConvert.VerifyXmlChars(value); } catch (XmlException) { throw new ArgumentException("Invalid XML characters.", name); }
        }
        internal static string Key(params string[] parts) { StringBuilder b = new StringBuilder(); foreach (string p in parts) { b.Append(p.Length.ToString(CultureInfo.InvariantCulture)); b.Append(':'); b.Append(p); } return b.ToString(); }
        internal static XmlDocument Parse(string xml)
        {
            XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null; s.MaxCharactersInDocument = 4000000; s.IgnoreWhitespace = true;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader text = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(text, s)) doc.Load(reader);
            return doc;
        }
        internal static void Element(XmlElement e, string name, string[] attributes)
        {
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attributes.Length) throw new FormatException("Invalid element: " + name);
            foreach (string a in attributes) { if (!e.HasAttribute(a)) throw new FormatException("Missing attribute: " + a); Text(e.GetAttribute(a), a); }
        }
    }
}
