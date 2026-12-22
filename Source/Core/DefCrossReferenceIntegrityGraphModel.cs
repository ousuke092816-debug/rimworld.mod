using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Names are ordinal and case-sensitive. An empty DLC denotes the base game.
    public sealed class DefGraphNode
    {
        public string DefName { get; private set; }
        public string Dlc { get; private set; }
        public DefGraphNode(string defName, string dlc)
        {
            DefCrossReferenceIntegrityGraphModel.CheckName(defName, "defName");
            if (dlc == null) throw new ArgumentNullException("dlc");
            if (dlc != "" && dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                throw new ArgumentException("Unsupported DLC.", "dlc");
            DefName = defName; Dlc = dlc;
        }
    }

    public sealed class DefGraphReference
    {
        public string Source { get; private set; }
        public string Target { get; private set; }
        public DefGraphReference(string source, string target)
        {
            DefCrossReferenceIntegrityGraphModel.CheckName(source, "source");
            DefCrossReferenceIntegrityGraphModel.CheckName(target, "target");
            Source = source; Target = target;
        }
    }

    public sealed class DefCrossReferenceIntegrityGraphModel
    {
        private readonly ReadOnlyCollection<DefGraphNode> nodes;
        private readonly ReadOnlyCollection<DefGraphReference> references;
        private readonly ReadOnlyCollection<DefGraphReference> missing;
        private readonly ReadOnlyCollection<string> cyclic;
        private readonly ReadOnlyCollection<string> isolated;
        public ReadOnlyCollection<DefGraphNode> Nodes { get { return nodes; } }
        public ReadOnlyCollection<DefGraphReference> References { get { return references; } }
        public ReadOnlyCollection<DefGraphReference> MissingReferences { get { return missing; } }
        public ReadOnlyCollection<string> CyclicNodes { get { return cyclic; } }
        public ReadOnlyCollection<string> IsolatedNodes { get { return isolated; } }

        internal static void CheckName(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.Length == 0 || value.Length > 256 || value.Trim() != value)
                throw new ArgumentException("Invalid DefName length or whitespace.", parameter);
            for (int i = 0; i < value.Length; i++)
                if (Char.IsControl(value[i]) || Char.IsWhiteSpace(value[i]) || Char.IsSurrogate(value[i]))
                    throw new ArgumentException("Invalid DefName character.", parameter);
            XmlConvert.VerifyXmlChars(value);
        }

        public DefCrossReferenceIntegrityGraphModel(IEnumerable<DefGraphNode> inputNodes, IEnumerable<DefGraphReference> inputReferences)
        {
            if (inputNodes == null) throw new ArgumentNullException("inputNodes");
            if (inputReferences == null) throw new ArgumentNullException("inputReferences");
            List<DefGraphNode> ns = new List<DefGraphNode>();
            Dictionary<string, List<string>> graph = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (DefGraphNode n in inputNodes)
            {
                if (n == null) throw new ArgumentException("Null node.", "inputNodes");
                if (graph.ContainsKey(n.DefName)) throw new ArgumentException("Duplicate DefName.", "inputNodes");
                graph.Add(n.DefName, new List<string>()); ns.Add(n);
                if (ns.Count > 100000) throw new ArgumentOutOfRangeException("inputNodes");
            }
            ns.Sort(delegate(DefGraphNode a, DefGraphNode b) { return StringComparer.Ordinal.Compare(a.DefName, b.DefName); });
            List<DefGraphReference> rs = new List<DefGraphReference>();
            HashSet<string> pairs = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> connected = new HashSet<string>(StringComparer.Ordinal);
            List<DefGraphReference> ms = new List<DefGraphReference>();
            foreach (DefGraphReference r in inputReferences)
            {
                if (r == null) throw new ArgumentException("Null reference.", "inputReferences");
                if (!graph.ContainsKey(r.Source)) throw new ArgumentException("Unknown source.", "inputReferences");
                if (!pairs.Add(r.Source + "\0" + r.Target)) throw new ArgumentException("Duplicate reference.", "inputReferences");
                rs.Add(r); connected.Add(r.Source);
                if (graph.ContainsKey(r.Target)) { graph[r.Source].Add(r.Target); connected.Add(r.Target); }
                else ms.Add(r);
                if (rs.Count > 1000000) throw new ArgumentOutOfRangeException("inputReferences");
            }
            Comparison<DefGraphReference> compare = delegate(DefGraphReference a, DefGraphReference b) {
                int c = StringComparer.Ordinal.Compare(a.Source, b.Source);
                return c != 0 ? c : StringComparer.Ordinal.Compare(a.Target, b.Target);
            };
            rs.Sort(compare); ms.Sort(compare);
            List<string> cs = new List<string>(); List<string> iso = new List<string>();
            foreach (DefGraphNode n in ns)
            {
                if (!connected.Contains(n.DefName)) iso.Add(n.DefName);
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                Stack<string> pending = new Stack<string>(graph[n.DefName]);
                while (pending.Count > 0)
                {
                    string current = pending.Pop();
                    if (current == n.DefName) { cs.Add(n.DefName); break; }
                    if (seen.Add(current)) foreach (string next in graph[current]) pending.Push(next);
                }
            }
            nodes = ns.AsReadOnly(); references = rs.AsReadOnly(); missing = ms.AsReadOnly(); cyclic = cs.AsReadOnly(); isolated = iso.AsReadOnly();
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("graph"); w.WriteAttributeString("version", "1");
                foreach (DefGraphNode n in nodes) { w.WriteStartElement("node"); w.WriteAttributeString("name", n.DefName); w.WriteAttributeString("dlc", n.Dlc); w.WriteEndElement(); }
                foreach (DefGraphReference r in references) { w.WriteStartElement("reference"); w.WriteAttributeString("source", r.Source); w.WriteAttributeString("target", r.Target); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest
        {
            get
            {
                using (SHA256 hash = SHA256.Create())
                {
                    byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                    StringBuilder b = new StringBuilder(64);
                    foreach (byte value in bytes) b.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                    return b.ToString();
                }
            }
        }
        public string ToXml()
        {
            return "<snapshot sha256=\"" + Digest + "\">" + Payload() + "</snapshot>";
        }
        public static DefCrossReferenceIntegrityGraphModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 100000000) throw new ArgumentOutOfRangeException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 100000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("sha256") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement g = root.FirstChild as XmlElement;
            if (g == null || g.Name != "graph" || g.Attributes.Count != 1 || g.GetAttribute("version") != "1") throw new FormatException("Invalid graph.");
            List<DefGraphNode> ns = new List<DefGraphNode>(); List<DefGraphReference> rs = new List<DefGraphReference>();
            foreach (XmlNode child in g.ChildNodes)
            {
                XmlElement e = child as XmlElement;
                if (e == null || e.HasChildNodes || e.Attributes.Count != 2) throw new FormatException("Invalid graph entry.");
                if (e.Name == "node" && e.HasAttribute("name") && e.HasAttribute("dlc")) ns.Add(new DefGraphNode(e.GetAttribute("name"), e.GetAttribute("dlc")));
                else if (e.Name == "reference" && e.HasAttribute("source") && e.HasAttribute("target")) rs.Add(new DefGraphReference(e.GetAttribute("source"), e.GetAttribute("target")));
                else throw new FormatException("Invalid graph entry.");
            }
            DefCrossReferenceIntegrityGraphModel model = new DefCrossReferenceIntegrityGraphModel(ns, rs);
            if (!String.Equals(root.GetAttribute("sha256"), model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
