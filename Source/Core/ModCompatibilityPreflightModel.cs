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
    // Offline diagnostics describe only the supplied load plan and XML documents.
    public sealed class CompatibilityMod
    {
        public string Id { get; private set; }
        public int LoadOrder { get; private set; }
        public CompatibilityMod(string id, int loadOrder)
        {
            Id = CompatibilityValidation.Text(id, "id", 128);
            if (loadOrder < 0 || loadOrder > 100000) throw new ArgumentOutOfRangeException("loadOrder");
            LoadOrder = loadOrder;
        }
    }

    public sealed class CompatibilityDef
    {
        public string ModId { get; private set; }
        public string DefType { get; private set; }
        public string DefName { get; private set; }
        public CompatibilityDef(string modId, string defType, string defName)
        {
            ModId = CompatibilityValidation.Text(modId, "modId", 128);
            DefType = CompatibilityValidation.Text(defType, "defType", 128);
            DefName = CompatibilityValidation.Text(defName, "defName", 128);
        }
    }

    public sealed class CompatibilityFolder
    {
        public string ModId { get; private set; }
        public string Path { get; private set; }
        public string RequiredDlc { get; private set; }
        public int Sequence { get; private set; }
        public CompatibilityFolder(string modId, string path, string requiredDlc, int sequence)
        {
            ModId = CompatibilityValidation.Text(modId, "modId", 128);
            Path = CompatibilityValidation.Text(path, "path", 256);
            if (path.IndexOf('\\') >= 0 || path.StartsWith("/", StringComparison.Ordinal) || path.IndexOf(':') >= 0)
                throw new ArgumentException("Folder must be a relative forward-slash path.", "path");
            foreach (string part in path.Split('/'))
                if (part.Length == 0 || part == "." || part == "..") throw new ArgumentException("Invalid path segment.", "path");
            if (requiredDlc == null) throw new ArgumentNullException("requiredDlc");
            if (requiredDlc.Length != 0 && requiredDlc != "Royalty" && requiredDlc != "Ideology" && requiredDlc != "Biotech" && requiredDlc != "Odyssey")
                throw new ArgumentException("Unsupported DLC.", "requiredDlc");
            if (sequence < 0 || sequence > 100000) throw new ArgumentOutOfRangeException("sequence");
            RequiredDlc = requiredDlc;
            Sequence = sequence;
        }
    }

    public sealed class CompatibilityPatch
    {
        public string ModId { get; private set; }
        public string Id { get; private set; }
        public string XPath { get; private set; }
        public string TargetXml { get; private set; }
        public int ExpectedMatches { get; private set; }
        public CompatibilityPatch(string modId, string id, string xpath, string targetXml, int expectedMatches)
        {
            ModId = CompatibilityValidation.Text(modId, "modId", 128);
            Id = CompatibilityValidation.Text(id, "id", 128);
            XPath = CompatibilityValidation.Text(xpath, "xpath", 4096);
            TargetXml = CompatibilityValidation.Text(targetXml, "targetXml", 1000000);
            if (expectedMatches < 1 || expectedMatches > 100000) throw new ArgumentOutOfRangeException("expectedMatches");
            CompatibilityValidation.ParseXml(TargetXml);
            ExpectedMatches = expectedMatches;
        }
    }

    public sealed class CompatibilitySnapshot
    {
        public ReadOnlyCollection<CompatibilityMod> Mods { get; private set; }
        public ReadOnlyCollection<CompatibilityDef> Defs { get; private set; }
        public ReadOnlyCollection<CompatibilityFolder> Folders { get; private set; }
        public ReadOnlyCollection<CompatibilityPatch> Patches { get; private set; }
        public CompatibilitySnapshot(IEnumerable<CompatibilityMod> mods, IEnumerable<CompatibilityDef> defs,
            IEnumerable<CompatibilityFolder> folders, IEnumerable<CompatibilityPatch> patches)
        {
            if (mods == null || defs == null || folders == null || patches == null) throw new ArgumentNullException("collections");
            List<CompatibilityMod> ms = new List<CompatibilityMod>();
            List<CompatibilityDef> ds = new List<CompatibilityDef>();
            List<CompatibilityFolder> fs = new List<CompatibilityFolder>();
            List<CompatibilityPatch> ps = new List<CompatibilityPatch>();
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<int> orders = new HashSet<int>();
            foreach (CompatibilityMod m in mods)
            {
                if (m == null || !ids.Add(m.Id) || !orders.Add(m.LoadOrder)) throw new ArgumentException("Null or duplicate mod or order.");
                ms.Add(m); if (ms.Count > 10000) throw new ArgumentException("Too many mods.");
            }
            if (ms.Count == 0) throw new ArgumentException("At least one mod is required.");
            HashSet<string> keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CompatibilityDef d in defs)
            {
                if (d == null || !ids.Contains(d.ModId) || !keys.Add(Key(d.ModId, d.DefType, d.DefName))) throw new ArgumentException("Invalid or duplicate definition.");
                ds.Add(d); if (ds.Count > 100000) throw new ArgumentException("Too many definitions.");
            }
            keys.Clear(); orders.Clear();
            foreach (CompatibilityFolder f in folders)
            {
                if (f == null || !ids.Contains(f.ModId) || !keys.Add(Key(f.ModId, f.Path, "")) || !orders.Add(f.Sequence)) throw new ArgumentException("Invalid or duplicate folder or sequence.");
                fs.Add(f); if (fs.Count > 100000) throw new ArgumentException("Too many folders.");
            }
            keys.Clear();
            foreach (CompatibilityPatch p in patches)
            {
                if (p == null || !ids.Contains(p.ModId) || !keys.Add(Key(p.ModId, p.Id, ""))) throw new ArgumentException("Invalid or duplicate patch.");
                ps.Add(p); if (ps.Count > 10000) throw new ArgumentException("Too many patches.");
            }
            ms.Sort(delegate(CompatibilityMod a, CompatibilityMod b) { return a.LoadOrder.CompareTo(b.LoadOrder); });
            ds.Sort(delegate(CompatibilityDef a, CompatibilityDef b) { return StringComparer.Ordinal.Compare(Key(a.ModId, a.DefType, a.DefName), Key(b.ModId, b.DefType, b.DefName)); });
            fs.Sort(delegate(CompatibilityFolder a, CompatibilityFolder b) { return a.Sequence.CompareTo(b.Sequence); });
            ps.Sort(delegate(CompatibilityPatch a, CompatibilityPatch b) { return StringComparer.Ordinal.Compare(Key(a.ModId, a.Id, ""), Key(b.ModId, b.Id, "")); });
            Mods = ms.AsReadOnly(); Defs = ds.AsReadOnly(); Folders = fs.AsReadOnly(); Patches = ps.AsReadOnly();
        }
        internal static string Key(string a, string b, string c) { return a.Length.ToString(CultureInfo.InvariantCulture) + ":" + a + b.Length.ToString(CultureInfo.InvariantCulture) + ":" + b + c.Length.ToString(CultureInfo.InvariantCulture) + ":" + c; }
    }

    public sealed class CompatibilityFinding
    {
        public string Code { get; private set; }
        public string Subject { get; private set; }
        public string Detail { get; private set; }
        internal CompatibilityFinding(string code, string subject, string detail) { Code = code; Subject = subject; Detail = detail; }
    }

    public static class ModCompatibilityPreflightModel
    {
        public static ReadOnlyCollection<CompatibilityFinding> Diagnose(CompatibilitySnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            List<CompatibilityFinding> findings = new List<CompatibilityFinding>();
            Dictionary<string, CompatibilityDef> defs = new Dictionary<string, CompatibilityDef>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> order = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (CompatibilityMod m in snapshot.Mods) order.Add(m.Id, m.LoadOrder);
            foreach (CompatibilityDef d in snapshot.Defs)
            {
                string key = CompatibilitySnapshot.Key(d.DefType, d.DefName, "");
                CompatibilityDef first;
                if (defs.TryGetValue(key, out first)) findings.Add(new CompatibilityFinding("DefNameCollision", d.DefType + "/" + d.DefName, first.ModId + " / " + d.ModId));
                else defs.Add(key, d);
            }
            int previous = -1;
            foreach (CompatibilityFolder f in snapshot.Folders)
            {
                int current = order[f.ModId];
                if (current < previous) findings.Add(new CompatibilityFinding("FolderOrderRegression", f.ModId + "/" + f.Path, "Folder sequence goes back to an earlier mod."));
                previous = Math.Max(previous, current);
            }
            foreach (CompatibilityPatch p in snapshot.Patches)
            {
                string subject = p.ModId + "/" + p.Id;
                if (p.XPath.IndexOf("//", StringComparison.Ordinal) >= 0 || p.XPath.IndexOf('*') >= 0)
                    findings.Add(new CompatibilityFinding("BroadXPath", subject, "Descendant or wildcard selection requires review."));
                try
                {
                    XmlDocument doc = CompatibilityValidation.ParseXml(p.TargetXml);
                    XmlNodeList selected = doc.SelectNodes(p.XPath);
                    if (selected == null || selected.Count != p.ExpectedMatches)
                        findings.Add(new CompatibilityFinding("XPathMatchCount", subject, "Expected " + p.ExpectedMatches.ToString(CultureInfo.InvariantCulture) + ", matched " + (selected == null ? 0 : selected.Count).ToString(CultureInfo.InvariantCulture) + "."));
                    if (selected != null) foreach (XmlNode node in selected)
                        if (node.NodeType != XmlNodeType.Element || node == doc.DocumentElement)
                        { findings.Add(new CompatibilityFinding("XPathTarget", subject, "Selection includes a non-element or document root.")); break; }
                }
                catch (XPathException) { findings.Add(new CompatibilityFinding("InvalidXPath", subject, "Expression cannot select nodes from the supplied document.")); }
            }
            return findings.AsReadOnly();
        }

        public static string Serialize(CompatibilitySnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            string payload = Payload(snapshot);
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = Writer(b)) { w.WriteStartElement("compatibility"); w.WriteAttributeString("sha256", Hash(payload)); w.WriteElementString("payload", payload); w.WriteEndElement(); }
            return b.ToString();
        }

        public static CompatibilitySnapshot Deserialize(string xml)
        {
            CompatibilityValidation.Text(xml, "xml", 12000000);
            XmlDocument doc = CompatibilityValidation.ParseXml(xml);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "compatibility" || root.Attributes.Count != 1 || !root.HasAttribute("sha256") || root.ChildNodes.Count != 1 || root.FirstChild.Name != "payload") throw new FormatException("Invalid envelope.");
            string payload = root.FirstChild.InnerText;
            if (!String.Equals(root.GetAttribute("sha256"), Hash(payload), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            XmlDocument data = CompatibilityValidation.ParseXml(payload);
            if (data.DocumentElement == null || data.DocumentElement.Name != "snapshot" || data.DocumentElement.Attributes.Count != 0) throw new FormatException("Invalid snapshot.");
            List<CompatibilityMod> mods = new List<CompatibilityMod>(); List<CompatibilityDef> defs = new List<CompatibilityDef>();
            List<CompatibilityFolder> folders = new List<CompatibilityFolder>(); List<CompatibilityPatch> patches = new List<CompatibilityPatch>();
            foreach (XmlNode node in data.DocumentElement.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid record.");
                if (e.Name == "mod" && e.Attributes.Count == 2) mods.Add(new CompatibilityMod(Attr(e, "id"), Number(Attr(e, "order"))));
                else if (e.Name == "def" && e.Attributes.Count == 3) defs.Add(new CompatibilityDef(Attr(e, "mod"), Attr(e, "type"), Attr(e, "name")));
                else if (e.Name == "folder" && e.Attributes.Count == 4) folders.Add(new CompatibilityFolder(Attr(e, "mod"), Attr(e, "path"), Attr(e, "dlc"), Number(Attr(e, "sequence"))));
                else if (e.Name == "patch" && e.Attributes.Count == 5) patches.Add(new CompatibilityPatch(Attr(e, "mod"), Attr(e, "id"), Attr(e, "xpath"), Attr(e, "xml"), Number(Attr(e, "expected"))));
                else throw new FormatException("Unknown record.");
            }
            CompatibilitySnapshot result = new CompatibilitySnapshot(mods, defs, folders, patches);
            if (!String.Equals(xml, Serialize(result), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML.");
            return result;
        }

        public static string Digest(CompatibilitySnapshot snapshot) { if (snapshot == null) throw new ArgumentNullException("snapshot"); return Hash(Payload(snapshot)); }
        private static string Attr(XmlElement e, string name) { if (!e.HasAttribute(name)) throw new FormatException("Missing attribute."); return e.GetAttribute(name); }
        private static int Number(string value) { int n; if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid number."); return n; }
        private static string Hash(string value) { using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value)); StringBuilder b = new StringBuilder(64); foreach (byte x in bytes) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); } }
        private static XmlWriter Writer(StringBuilder b) { XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize; return XmlWriter.Create(b, s); }
        private static void A(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static string Payload(CompatibilitySnapshot s)
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = Writer(b))
            {
                w.WriteStartElement("snapshot");
                foreach (CompatibilityMod m in s.Mods) { w.WriteStartElement("mod"); A(w, "id", m.Id); A(w, "order", m.LoadOrder.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                foreach (CompatibilityDef d in s.Defs) { w.WriteStartElement("def"); A(w, "mod", d.ModId); A(w, "type", d.DefType); A(w, "name", d.DefName); w.WriteEndElement(); }
                foreach (CompatibilityFolder f in s.Folders) { w.WriteStartElement("folder"); A(w, "mod", f.ModId); A(w, "path", f.Path); A(w, "dlc", f.RequiredDlc); A(w, "sequence", f.Sequence.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                foreach (CompatibilityPatch p in s.Patches) { w.WriteStartElement("patch"); A(w, "mod", p.ModId); A(w, "id", p.Id); A(w, "xpath", p.XPath); A(w, "xml", p.TargetXml); A(w, "expected", p.ExpectedMatches.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
    }

    internal static class CompatibilityValidation
    {
        internal static string Text(string value, string name, int max)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > max || String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Invalid text length or whitespace.", name);
            if (value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported input.", name);
            XmlConvert.VerifyXmlChars(value);
            return value;
        }
        internal static XmlDocument ParseXml(string text)
        {
            XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null; s.MaxCharactersInDocument = 12000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(text)) using (XmlReader reader = XmlReader.Create(input, s)) doc.Load(reader);
            CheckNode(doc);
            return doc;
        }
        private static void CheckNode(XmlNode node)
        {
            if ((node.Name != null && node.Name.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) || (node.Value != null && node.Value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0)) throw new ArgumentException("Unsupported XML input.");
            if (node.Attributes != null) foreach (XmlAttribute a in node.Attributes) CheckNode(a);
            foreach (XmlNode child in node.ChildNodes) CheckNode(child);
        }
    }
}
