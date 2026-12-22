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
    // Slots 0-5 are basic, 6-11 collaborative, 12-17 countermeasure.
    // Slot assignments and edges are supplied by the caller, not game definitions.
    public sealed class Research18Node
    {
        private readonly ReadOnlyCollection<int> prerequisites;
        public int Slot { get; private set; }
        public string Id { get; private set; }
        public string RequiredDlc { get; private set; }
        public IList<int> Prerequisites { get { return prerequisites; } }

        public Research18Node(int slot, string id, string requiredDlc, IEnumerable<int> prerequisites)
        {
            if (slot < 0 || slot >= 18) throw new ArgumentOutOfRangeException("slot");
            if (String.IsNullOrEmpty(id)) throw new ArgumentException("An ID is required.", "id");
            foreach (char c in id)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_'))
                    throw new ArgumentException("Invalid ID.", "id");
            if (requiredDlc == null) throw new ArgumentNullException("requiredDlc");
            if (requiredDlc != "None" && requiredDlc != "Royalty" && requiredDlc != "Ideology" && requiredDlc != "Biotech" && requiredDlc != "Odyssey")
                throw new ArgumentException("Invalid DLC.", "requiredDlc");
            if (prerequisites == null) throw new ArgumentNullException("prerequisites");
            List<int> copy = new List<int>();
            HashSet<int> seen = new HashSet<int>();
            foreach (int p in prerequisites)
            {
                if (p < 0 || p >= 18) throw new ArgumentOutOfRangeException("prerequisites");
                if (!seen.Add(p)) throw new ArgumentException("Duplicate prerequisite.", "prerequisites");
                copy.Add(p);
            }
            copy.Sort();
            Slot = slot; Id = id; RequiredDlc = requiredDlc;
            this.prerequisites = copy.AsReadOnly();
        }
    }

    public sealed class Research18TrackDependencyDagModel
    {
        private readonly ReadOnlyCollection<Research18Node> nodes;
        public IList<Research18Node> Nodes { get { return nodes; } }

        public Research18TrackDependencyDagModel(IEnumerable<Research18Node> source)
        {
            if (source == null) throw new ArgumentNullException("source");
            Research18Node[] slots = new Research18Node[18];
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Research18Node node in source)
            {
                if (node == null) throw new ArgumentException("Null node.", "source");
                if (slots[node.Slot] != null || !ids.Add(node.Id)) throw new ArgumentException("Duplicate slot or ID.", "source");
                slots[node.Slot] = node;
            }
            foreach (Research18Node node in slots) if (node == null) throw new ArgumentException("Exactly 18 slots are required.", "source");
            int[] state = new int[18];
            for (int i = 0; i < 18; i++) Visit(i, slots, state);
            nodes = Array.AsReadOnly(slots);
        }

        private static void Visit(int slot, Research18Node[] nodes, int[] state)
        {
            if (state[slot] == 1) throw new ArgumentException("Cyclic research dependencies.");
            if (state[slot] == 2) return;
            state[slot] = 1;
            foreach (int p in nodes[slot].Prerequisites) Visit(p, nodes, state);
            state[slot] = 2;
        }

        // Completed research must itself be prerequisite-closed and DLC-available.
        public bool CanResearch(int slot, IEnumerable<int> completed, IEnumerable<string> enabledDlc)
        {
            if (slot < 0 || slot >= 18) throw new ArgumentOutOfRangeException("slot");
            if (completed == null) throw new ArgumentNullException("completed");
            if (enabledDlc == null) throw new ArgumentNullException("enabledDlc");
            HashSet<string> dlc = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in enabledDlc)
            {
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Invalid DLC.", "enabledDlc");
                if (!dlc.Add(d)) throw new ArgumentException("Duplicate DLC.", "enabledDlc");
            }
            HashSet<int> done = new HashSet<int>();
            foreach (int i in completed)
            {
                if (i < 0 || i >= 18) throw new ArgumentOutOfRangeException("completed");
                if (!done.Add(i)) throw new ArgumentException("Duplicate completed research.", "completed");
            }
            foreach (int i in done)
            {
                if (nodes[i].RequiredDlc != "None" && !dlc.Contains(nodes[i].RequiredDlc)) throw new ArgumentException("Completed research requires unavailable DLC.", "completed");
                foreach (int p in nodes[i].Prerequisites) if (!done.Contains(p)) throw new ArgumentException("Completed research has missing prerequisites.", "completed");
            }
            if (done.Contains(slot)) return false;
            if (nodes[slot].RequiredDlc != "None" && !dlc.Contains(nodes[slot].RequiredDlc)) return false;
            foreach (int p in nodes[slot].Prerequisites) if (!done.Contains(p)) return false;
            return true;
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None };
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("research18");
                foreach (Research18Node n in nodes)
                {
                    w.WriteStartElement("node");
                    w.WriteAttributeString("slot", n.Slot.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("id", n.Id); w.WriteAttributeString("dlc", n.RequiredDlc);
                    foreach (int p in n.Prerequisites) { w.WriteStartElement("requires"); w.WriteAttributeString("slot", p.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }

        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder();
                foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        public string ToXml()
        {
            return "<snapshot sha256=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }

        public static Research18TrackDependencyDagModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("sha256") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement graph = root.FirstChild as XmlElement;
            if (graph == null || graph.Name != "research18" || graph.Attributes.Count != 0) throw new FormatException("Invalid graph.");
            List<Research18Node> result = new List<Research18Node>();
            foreach (XmlNode raw in graph.ChildNodes)
            {
                XmlElement e = raw as XmlElement;
                if (e == null || e.Name != "node" || e.Attributes.Count != 3 || !e.HasAttribute("slot") || !e.HasAttribute("id") || !e.HasAttribute("dlc")) throw new FormatException("Invalid node.");
                int slot = ParseSlot(e.GetAttribute("slot"));
                List<int> deps = new List<int>();
                foreach (XmlNode child in e.ChildNodes)
                {
                    XmlElement p = child as XmlElement;
                    if (p == null || p.Name != "requires" || p.Attributes.Count != 1 || !p.HasAttribute("slot") || p.HasChildNodes) throw new FormatException("Invalid prerequisite.");
                    deps.Add(ParseSlot(p.GetAttribute("slot")));
                }
                result.Add(new Research18Node(slot, e.GetAttribute("id"), e.GetAttribute("dlc"), deps));
            }
            Research18TrackDependencyDagModel model = new Research18TrackDependencyDagModel(result);
            if (!String.Equals(root.GetAttribute("sha256"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }

        private static int ParseSlot(string text)
        {
            int value;
            if (!Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) || value.ToString(CultureInfo.InvariantCulture) != text) throw new FormatException("Invalid slot.");
            return value;
        }
    }
}
