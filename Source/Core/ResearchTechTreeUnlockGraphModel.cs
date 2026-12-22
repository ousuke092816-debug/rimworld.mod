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
    public sealed class ResearchTechTreeNode
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public string RequiredDlc { get; private set; }
        public double Bonus { get; private set; }
        public ReadOnlyCollection<string> Prerequisites { get; private set; }

        public ResearchTechTreeNode(string id, string culture, string requiredDlc, double bonus, IEnumerable<string> prerequisites)
        {
            ResearchTechTreeUnlockGraphModel.CheckId(id, "id");
            ResearchTechTreeUnlockGraphModel.CheckCulture(culture);
            if (requiredDlc != null) ResearchTechTreeUnlockGraphModel.CheckDlc(requiredDlc);
            if (Double.IsNaN(bonus) || Double.IsInfinity(bonus) || bonus < 0 || bonus > 10) throw new ArgumentOutOfRangeException("bonus");
            if (prerequisites == null) throw new ArgumentNullException("prerequisites");
            var list = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string p in prerequisites) { ResearchTechTreeUnlockGraphModel.CheckId(p, "prerequisites"); if (!seen.Add(p)) throw new ArgumentException("Duplicate prerequisite."); list.Add(p); }
            list.Sort(StringComparer.Ordinal);
            Id = id; Culture = culture; RequiredDlc = requiredDlc; Bonus = bonus; Prerequisites = list.AsReadOnly();
        }
    }

    public sealed class ResearchTechTreeUnlockGraphModel
    {
        private readonly Dictionary<string, ResearchTechTreeNode> byId;
        public ReadOnlyCollection<ResearchTechTreeNode> Nodes { get; private set; }
        internal static void CheckId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value != value.Trim()) throw new ArgumentException("Invalid identifier.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        internal static void CheckCulture(string culture)
        {
            if (culture == null) throw new ArgumentNullException("culture");
            if (culture != "Starmound" && culture != "Irontree" && culture != "Forge" && culture != "Whitecrown" && culture != "Tidering" && culture != "Skymark") throw new ArgumentException("Unknown culture.");
        }
        internal static void CheckDlc(string dlc)
        {
            if (dlc == null) throw new ArgumentNullException("dlc");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unknown DLC.");
        }
        public ResearchTechTreeUnlockGraphModel(IEnumerable<ResearchTechTreeNode> nodes)
        {
            if (nodes == null) throw new ArgumentNullException("nodes");
            byId = new Dictionary<string, ResearchTechTreeNode>(StringComparer.Ordinal);
            foreach (ResearchTechTreeNode node in nodes) { if (node == null) throw new ArgumentException("Null node."); if (byId.ContainsKey(node.Id)) throw new ArgumentException("Duplicate node."); byId.Add(node.Id, node); }
            var ordered = new List<ResearchTechTreeNode>(byId.Values);
            ordered.Sort(delegate(ResearchTechTreeNode a, ResearchTechTreeNode b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            foreach (ResearchTechTreeNode node in ordered) foreach (string p in node.Prerequisites) if (!byId.ContainsKey(p)) throw new ArgumentException("Unknown prerequisite: " + p);
            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            var dependents = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (ResearchTechTreeNode node in ordered) { remaining.Add(node.Id, node.Prerequisites.Count); dependents.Add(node.Id, new List<string>()); }
            foreach (ResearchTechTreeNode node in ordered) foreach (string p in node.Prerequisites) dependents[p].Add(node.Id);
            var ready = new Queue<string>();
            foreach (ResearchTechTreeNode node in ordered) if (remaining[node.Id] == 0) ready.Enqueue(node.Id);
            int visited = 0;
            while (ready.Count > 0) { string id = ready.Dequeue(); visited++; foreach (string child in dependents[id]) { remaining[child]--; if (remaining[child] == 0) ready.Enqueue(child); } }
            if (visited != ordered.Count) throw new ArgumentException("Cycle detected.");
            Nodes = ordered.AsReadOnly();
        }
        private HashSet<string> ValidateSet(IEnumerable<string> values, bool dlcs)
        {
            if (values == null) throw new ArgumentNullException("values");
            var result = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in values) { if (dlcs) CheckDlc(value); else { CheckId(value, "values"); if (!byId.ContainsKey(value)) throw new ArgumentException("Unknown research."); } if (!result.Add(value)) throw new ArgumentException("Duplicate value."); }
            return result;
        }
        public bool CanUnlock(string id, IEnumerable<string> completed, IEnumerable<string> enabledDlcs)
        {
            CheckId(id, "id"); ResearchTechTreeNode node;
            if (!byId.TryGetValue(id, out node)) throw new ArgumentException("Unknown research.");
            var done = ValidateSet(completed, false); var dlcs = ValidateSet(enabledDlcs, true);
            foreach (string item in done) { ResearchTechTreeNode n = byId[item]; if (n.RequiredDlc != null && !dlcs.Contains(n.RequiredDlc)) throw new ArgumentException("Completed research requires unavailable DLC."); foreach (string p in n.Prerequisites) if (!done.Contains(p)) throw new ArgumentException("Completed research is missing a prerequisite."); }
            if (done.Contains(id) || (node.RequiredDlc != null && !dlcs.Contains(node.RequiredDlc))) return false;
            foreach (string p in node.Prerequisites) if (!done.Contains(p)) return false;
            return true;
        }
        // The node bonus is additive to the base rate only when cultures match.
        public double ResearchSpeed(string id, string culture, double baseSpeed)
        {
            CheckId(id, "id"); CheckCulture(culture); ResearchTechTreeNode node;
            if (!byId.TryGetValue(id, out node)) throw new ArgumentException("Unknown research.");
            if (Double.IsNaN(baseSpeed) || Double.IsInfinity(baseSpeed) || baseSpeed < 0) throw new ArgumentOutOfRangeException("baseSpeed");
            double result = baseSpeed * (node.Culture == culture ? 1 + node.Bonus : 1);
            if (Double.IsInfinity(result)) throw new ArgumentOutOfRangeException("baseSpeed");
            return result;
        }
        private string Payload()
        {
            var s = new StringBuilder();
            var settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter w = XmlWriter.Create(s, settings)) {
                w.WriteStartElement("graph");
                foreach (ResearchTechTreeNode n in Nodes) { w.WriteStartElement("node"); w.WriteAttributeString("id", n.Id); w.WriteAttributeString("culture", n.Culture); if (n.RequiredDlc != null) w.WriteAttributeString("dlc", n.RequiredDlc); w.WriteAttributeString("bonus", n.Bonus.ToString("R", CultureInfo.InvariantCulture)); foreach (string p in n.Prerequisites) { w.WriteStartElement("requires"); w.WriteAttributeString("id", p); w.WriteEndElement(); } w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return s.ToString();
        }
        public string Digest()
        {
            using (SHA256 hash = SHA256.Create()) { byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload())); var s = new StringBuilder(); foreach (byte b in bytes) s.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return s.ToString(); }
        }
        public string ToXml() { return "<snapshot sha256=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        public static ResearchTechTreeUnlockGraphModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            var doc = new XmlDocument(); doc.XmlResolver = null;
            using (var input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("sha256") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement graph = root.FirstChild as XmlElement;
            if (graph == null || graph.Name != "graph" || graph.Attributes.Count != 0) throw new FormatException("Invalid graph.");
            var nodes = new List<ResearchTechTreeNode>();
            foreach (XmlNode child in graph.ChildNodes) {
                XmlElement n = child as XmlElement;
                if (n == null || n.Name != "node" || !n.HasAttribute("id") || !n.HasAttribute("culture") || !n.HasAttribute("bonus") || n.Attributes.Count != (n.HasAttribute("dlc") ? 4 : 3)) throw new FormatException("Invalid node.");
                var prerequisites = new List<string>();
                foreach (XmlNode item in n.ChildNodes) { XmlElement p = item as XmlElement; if (p == null || p.Name != "requires" || p.Attributes.Count != 1 || !p.HasAttribute("id") || p.HasChildNodes) throw new FormatException("Invalid prerequisite."); prerequisites.Add(p.GetAttribute("id")); }
                double bonus; if (!Double.TryParse(n.GetAttribute("bonus"), NumberStyles.Float, CultureInfo.InvariantCulture, out bonus)) throw new FormatException("Invalid bonus.");
                nodes.Add(new ResearchTechTreeNode(n.GetAttribute("id"), n.GetAttribute("culture"), n.HasAttribute("dlc") ? n.GetAttribute("dlc") : null, bonus, prerequisites));
            }
            var result = new ResearchTechTreeUnlockGraphModel(nodes);
            if (!String.Equals(root.GetAttribute("sha256"), result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
