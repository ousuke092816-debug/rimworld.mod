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
    // Claims are supplied by the caller; they do not prove what the prose means.
    public sealed class WorkshopContractPack
    {
        public string Id { get; private set; }
        public string ModVersion { get; private set; }
        public string GameVersion { get; private set; }
        public ReadOnlyCollection<string> RequiredDlc { get; private set; }

        public WorkshopContractPack(string id, string modVersion, string gameVersion, IEnumerable<string> requiredDlc)
        {
            WorkshopContractRules.PackId(id);
            WorkshopContractRules.Version(modVersion, "modVersion");
            WorkshopContractRules.Version(gameVersion, "gameVersion");
            Id = id; ModVersion = modVersion; GameVersion = gameVersion;
            RequiredDlc = WorkshopContractRules.Dlcs(requiredDlc, "requiredDlc");
        }
    }

    public sealed class WorkshopContractDocument
    {
        public string Language { get; private set; }
        public string Kind { get; private set; }
        public string Text { get; private set; }
        public string ModVersion { get; private set; }
        public string GameVersion { get; private set; }
        public bool ZeroDlc { get; private set; }
        public ReadOnlyCollection<string> PackOrder { get; private set; }
        public ReadOnlyCollection<string> OptionalDlc { get; private set; }

        public WorkshopContractDocument(string language, string kind, string text, string modVersion,
            string gameVersion, bool zeroDlc, IEnumerable<string> packOrder, IEnumerable<string> optionalDlc)
        {
            if (language == null) throw new ArgumentNullException("language");
            if (language != "ja" && language != "en") throw new ArgumentException("Unknown language.", "language");
            if (kind == null) throw new ArgumentNullException("kind");
            if (kind != "description" && kind != "faq") throw new ArgumentException("Unknown document kind.", "kind");
            WorkshopContractRules.Text(text, "text", 200000);
            if (text.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Unsupported DLC mention.", "text");
            WorkshopContractRules.Version(modVersion, "modVersion");
            WorkshopContractRules.Version(gameVersion, "gameVersion");
            Language = language; Kind = kind; Text = text; ModVersion = modVersion; GameVersion = gameVersion;
            ZeroDlc = zeroDlc; PackOrder = WorkshopContractRules.PackIds(packOrder, "packOrder");
            OptionalDlc = WorkshopContractRules.Dlcs(optionalDlc, "optionalDlc");
        }
    }

    public sealed class WorkshopReleaseMetadataSnapshot
    {
        public ReadOnlyCollection<WorkshopContractPack> Packs { get; private set; }
        public ReadOnlyCollection<WorkshopContractDocument> Documents { get; private set; }

        public WorkshopReleaseMetadataSnapshot(IEnumerable<WorkshopContractPack> packs, IEnumerable<WorkshopContractDocument> documents)
        {
            if (packs == null) throw new ArgumentNullException("packs");
            if (documents == null) throw new ArgumentNullException("documents");
            List<WorkshopContractPack> ps = new List<WorkshopContractPack>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (WorkshopContractPack p in packs)
            {
                if (p == null || !ids.Add(p.Id) || ps.Count >= 3) throw new ArgumentException("Null, duplicate or excess pack.", "packs");
                ps.Add(p);
            }
            if (ps.Count != 3) throw new ArgumentException("Exactly three packs are required.", "packs");
            List<WorkshopContractDocument> ds = new List<WorkshopContractDocument>();
            ids.Clear();
            foreach (WorkshopContractDocument d in documents)
            {
                if (d == null || !ids.Add(d.Language + ":" + d.Kind) || ds.Count >= 4) throw new ArgumentException("Null, duplicate or excess document.", "documents");
                ds.Add(d);
            }
            if (ds.Count != 4) throw new ArgumentException("Both document kinds in both languages are required.", "documents");
            ds.Sort(delegate(WorkshopContractDocument a, WorkshopContractDocument b) {
                int n = StringComparer.Ordinal.Compare(a.Language, b.Language);
                return n != 0 ? n : StringComparer.Ordinal.Compare(a.Kind, b.Kind);
            });
            Packs = ps.AsReadOnly(); Documents = ds.AsReadOnly();
        }
    }

    public static class WorkshopReleaseMetadataContractModel
    {
        private static readonly string[] Order = { "inheritance.core", "inheritance.world", "inheritance.colony" };
        private static readonly string[] Optional = { "Biotech", "Ideology", "Odyssey", "Royalty" };

        // Checks structured claims only. Human review must compare the claims with the actual prose.
        public static ReadOnlyCollection<string> Validate(WorkshopReleaseMetadataSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            List<string> issues = new List<string>();
            string mod = snapshot.Packs[0].ModVersion; string game = snapshot.Packs[0].GameVersion;
            for (int i = 0; i < 3; i++)
            {
                WorkshopContractPack p = snapshot.Packs[i];
                if (p.Id != Order[i]) issues.Add("Pack load order: " + p.Id);
                if (p.ModVersion != mod || p.GameVersion != game) issues.Add("Pack version: " + p.Id);
                if (p.RequiredDlc.Count != 0) issues.Add("Required DLC: " + p.Id);
            }
            foreach (WorkshopContractDocument d in snapshot.Documents)
            {
                string label = d.Language + "/" + d.Kind;
                if (d.ModVersion != mod || d.GameVersion != game) issues.Add("Document version: " + label);
                if (!d.ZeroDlc) issues.Add("Zero-DLC declaration: " + label);
                if (!WorkshopContractRules.Same(d.PackOrder, Order)) issues.Add("Document load order: " + label);
                if (!WorkshopContractRules.Same(d.OptionalDlc, Optional)) issues.Add("Optional DLC declaration: " + label);
            }
            return issues.AsReadOnly();
        }

        public static string Digest(WorkshopReleaseMetadataSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            byte[] bytes = Encoding.UTF8.GetBytes(Payload(snapshot));
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder hex = new StringBuilder(64);
                foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return hex.ToString();
            }
        }

        public static string Serialize(WorkshopReleaseMetadataSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return "<workshopRelease sha256=\"" + Digest(snapshot) + "\">" + Payload(snapshot) + "</workshopRelease>";
        }

        // Only the exact canonical representation is accepted. The digest detects corruption, not malicious edits.
        public static WorkshopReleaseMetadataSnapshot Deserialize(string xml)
        {
            WorkshopContractRules.Text(xml, "xml", 2000000);
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 2000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "workshopRelease" || root.Attributes.Count != 1 || !root.HasAttribute("sha256")) throw new FormatException("Invalid envelope.");
            string digest = root.GetAttribute("sha256");
            XmlElement contract = WorkshopContractRules.Child(root, "contract");
            XmlElement packs = WorkshopContractRules.Child(contract, "packs");
            XmlElement documents = WorkshopContractRules.Child(contract, "documents");
            List<WorkshopContractPack> ps = new List<WorkshopContractPack>();
            foreach (XmlNode node in packs.ChildNodes)
            {
                XmlElement p = WorkshopContractRules.Element(node, "pack");
                ps.Add(new WorkshopContractPack(WorkshopContractRules.Value(p, "id"), WorkshopContractRules.Value(p, "modVersion"),
                    WorkshopContractRules.Value(p, "gameVersion"), WorkshopContractRules.Values(p, "requiredDlc")));
            }
            List<WorkshopContractDocument> ds = new List<WorkshopContractDocument>();
            foreach (XmlNode node in documents.ChildNodes)
            {
                XmlElement d = WorkshopContractRules.Element(node, "document");
                string zero = WorkshopContractRules.Value(d, "zeroDlc");
                if (zero != "true" && zero != "false") throw new FormatException("Invalid boolean.");
                ds.Add(new WorkshopContractDocument(WorkshopContractRules.Value(d, "language"), WorkshopContractRules.Value(d, "kind"),
                    WorkshopContractRules.Value(d, "text"), WorkshopContractRules.Value(d, "modVersion"), WorkshopContractRules.Value(d, "gameVersion"),
                    zero == "true", WorkshopContractRules.Values(d, "packOrder"), WorkshopContractRules.Values(d, "optionalDlc")));
            }
            WorkshopReleaseMetadataSnapshot result = new WorkshopReleaseMetadataSnapshot(ps, ds);
            if (!String.Equals(digest, Digest(result), StringComparison.Ordinal) || !String.Equals(xml, Serialize(result), StringComparison.Ordinal))
                throw new FormatException("Digest mismatch or noncanonical XML.");
            return result;
        }

        private static string Payload(WorkshopReleaseMetadataSnapshot snapshot)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            settings.ConformanceLevel = ConformanceLevel.Fragment; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("contract"); w.WriteStartElement("packs");
                foreach (WorkshopContractPack p in snapshot.Packs)
                {
                    w.WriteStartElement("pack"); w.WriteElementString("id", p.Id); w.WriteElementString("modVersion", p.ModVersion);
                    w.WriteElementString("gameVersion", p.GameVersion); WorkshopContractRules.WriteList(w, "requiredDlc", p.RequiredDlc); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteStartElement("documents");
                foreach (WorkshopContractDocument d in snapshot.Documents)
                {
                    w.WriteStartElement("document"); w.WriteElementString("language", d.Language); w.WriteElementString("kind", d.Kind);
                    w.WriteElementString("text", d.Text); w.WriteElementString("modVersion", d.ModVersion); w.WriteElementString("gameVersion", d.GameVersion);
                    w.WriteElementString("zeroDlc", d.ZeroDlc ? "true" : "false"); WorkshopContractRules.WriteList(w, "packOrder", d.PackOrder);
                    WorkshopContractRules.WriteList(w, "optionalDlc", d.OptionalDlc); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
    }

    internal static class WorkshopContractRules
    {
        internal static void Text(string value, string name, int max)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value.Length > max) throw new ArgumentException("Empty or oversized text.", name);
            try { XmlConvert.VerifyXmlChars(value); } catch (XmlException ex) { throw new ArgumentException("Invalid XML characters.", name, ex); }
        }
        internal static void Version(string value, string name)
        {
            Text(value, name, 64); string[] parts = value.Split('.');
            if (parts.Length < 2 || parts.Length > 4) throw new ArgumentException("Version must have two to four numeric components.", name);
            foreach (string part in parts)
            {
                int number;
                if (part.Length == 0 || (part.Length > 1 && part[0] == '0') || !Int32.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out number) || number < 0)
                    throw new ArgumentException("Invalid version component.", name);
            }
        }
        internal static void PackId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id != "inheritance.core" && id != "inheritance.world" && id != "inheritance.colony") throw new ArgumentException("Unknown pack ID.", "id");
        }
        internal static ReadOnlyCollection<string> PackIds(IEnumerable<string> source, string name)
        {
            if (source == null) throw new ArgumentNullException(name);
            List<string> list = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in source) { PackId(id); if (!seen.Add(id) || list.Count >= 3) throw new ArgumentException("Duplicate or excess pack.", name); list.Add(id); }
            if (list.Count != 3) throw new ArgumentException("Three pack IDs required.", name);
            return list.AsReadOnly();
        }
        internal static ReadOnlyCollection<string> Dlcs(IEnumerable<string> source, string name)
        {
            if (source == null) throw new ArgumentNullException(name);
            List<string> list = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in source)
            {
                if (dlc == null) throw new ArgumentException("Null DLC.", name);
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", name);
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", name);
                list.Add(dlc);
            }
            list.Sort(StringComparer.Ordinal); return list.AsReadOnly();
        }
        internal static bool Same(IList<string> a, string[] b)
        {
            if (a.Count != b.Length) return false;
            for (int i = 0; i < b.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
        internal static void WriteList(XmlWriter w, string name, IEnumerable<string> values)
        {
            w.WriteStartElement(name); foreach (string v in values) w.WriteElementString("item", v); w.WriteEndElement();
        }
        internal static XmlElement Element(XmlNode node, string name)
        {
            XmlElement e = node as XmlElement;
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0) throw new FormatException("Invalid element: " + name);
            return e;
        }
        internal static XmlElement Child(XmlElement parent, string name)
        {
            XmlElement found = null;
            foreach (XmlNode n in parent.ChildNodes) if (n is XmlElement && n.Name == name) { if (found != null) throw new FormatException("Duplicate element: " + name); found = Element(n, name); }
            if (found == null) throw new FormatException("Missing element: " + name);
            return found;
        }
        internal static string Value(XmlElement parent, string name)
        {
            XmlElement e = Child(parent, name);
            foreach (XmlNode n in e.ChildNodes) if (n.NodeType != XmlNodeType.Text && n.NodeType != XmlNodeType.Whitespace && n.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Invalid text: " + name);
            return e.InnerText;
        }
        internal static List<string> Values(XmlElement parent, string name)
        {
            XmlElement e = Child(parent, name); List<string> list = new List<string>();
            foreach (XmlNode n in e.ChildNodes)
            {
                XmlElement item = Element(n, "item");
                foreach (XmlNode child in item.ChildNodes) if (child.NodeType != XmlNodeType.Text) throw new FormatException("Invalid list item.");
                list.Add(item.InnerText);
                if (list.Count > 4) throw new FormatException("Too many list items.");
            }
            return list;
        }
    }
}
