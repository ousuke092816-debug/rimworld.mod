using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class ModLoadOrderDependency
    {
        public string Before { get; private set; }
        public string After { get; private set; }
        public ModLoadOrderDependency(string before, string after)
        {
            Before = ModLoadOrderAndDependencyResolverModel.ValidateId(before);
            After = ModLoadOrderAndDependencyResolverModel.ValidateId(after);
            if (Before == After) throw new ArgumentException("A mod cannot depend on itself.");
        }
    }

    public sealed class ModLoadOrderAndDependencyResolverModel
    {
        private readonly ReadOnlyCollection<string> mods;
        private readonly ReadOnlyCollection<ModLoadOrderDependency> dependencies;
        private readonly ReadOnlyCollection<string> order;
        public IList<string> Mods { get { return mods; } }
        public IList<ModLoadOrderDependency> Dependencies { get { return dependencies; } }
        public IList<string> LoadOrder { get { return order; } }
        public string Digest { get { return Hash(Payload()); } }

        internal static string ValidateId(string value)
        {
            if (value == null) throw new ArgumentNullException("value");
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Invalid package ID length.");
            string id = value.ToLowerInvariant();
            foreach (char c in id)
                if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '.' || c == '-' || c == '_'))
                    throw new ArgumentException("Invalid package ID.");
            if (id.StartsWith("ludeon.rimworld.", StringComparison.Ordinal) && id != "ludeon.rimworld.royalty" && id != "ludeon.rimworld.ideology" && id != "ludeon.rimworld.biotech" && id != "ludeon.rimworld.odyssey")
                throw new ArgumentException("Unsupported DLC.");
            if (id == "anomaly") throw new ArgumentException("Unsupported DLC.");
            return id;
        }

        public static string DlcPackageId(string name)
        {
            if (name == null) throw new ArgumentNullException("name");
            switch (name.ToLowerInvariant())
            {
                case "royalty": return "ludeon.rimworld.royalty";
                case "ideology": return "ludeon.rimworld.ideology";
                case "biotech": return "ludeon.rimworld.biotech";
                case "odyssey": return "ludeon.rimworld.odyssey";
                default: throw new ArgumentException("Unsupported DLC.", "name");
            }
        }

        public ModLoadOrderAndDependencyResolverModel(IEnumerable<string> packageIds, IEnumerable<ModLoadOrderDependency> edges)
        {
            if (packageIds == null) throw new ArgumentNullException("packageIds");
            if (edges == null) throw new ArgumentNullException("edges");
            SortedSet<string> nodes = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string item in packageIds)
            {
                string id = ValidateId(item);
                if (!nodes.Add(id)) throw new ArgumentException("Duplicate package ID.");
                if (nodes.Count > 4096) throw new ArgumentOutOfRangeException("packageIds");
            }
            if (!nodes.Contains("ludeon.rimworld")) throw new ArgumentException("Base game is required.");
            List<ModLoadOrderDependency> list = new List<ModLoadOrderDependency>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (ModLoadOrderDependency edge in edges)
            {
                if (edge == null) throw new ArgumentException("Null dependency.");
                if (!nodes.Contains(edge.Before) || !nodes.Contains(edge.After)) throw new ArgumentException("Missing dependency endpoint.");
                if (!keys.Add(edge.Before + "\n" + edge.After)) throw new ArgumentException("Duplicate dependency.");
                list.Add(new ModLoadOrderDependency(edge.Before, edge.After));
                if (list.Count > 65536) throw new ArgumentOutOfRangeException("edges");
            }
            foreach (string id in nodes)
            {
                if (id != "ludeon.rimworld") AddImplicit(list, keys, "ludeon.rimworld", id);
                if (id == "inheritance.world" || id == "inheritance.colony")
                {
                    if (!nodes.Contains("inheritance.core")) throw new ArgumentException("Inheritance Core is required.");
                    AddImplicit(list, keys, "inheritance.core", id);
                }
            }
            list.Sort(delegate(ModLoadOrderDependency a, ModLoadOrderDependency b) {
                int n = StringComparer.Ordinal.Compare(a.Before, b.Before);
                return n != 0 ? n : StringComparer.Ordinal.Compare(a.After, b.After);
            });
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, List<string>> next = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string id in nodes) { counts.Add(id, 0); next.Add(id, new List<string>()); }
            foreach (ModLoadOrderDependency edge in list) { counts[edge.After]++; next[edge.Before].Add(edge.After); }
            SortedSet<string> ready = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in nodes) if (counts[id] == 0) ready.Add(id);
            List<string> sorted = new List<string>();
            while (ready.Count > 0)
            {
                string id = ready.Min; ready.Remove(id); sorted.Add(id);
                foreach (string target in next[id]) { counts[target]--; if (counts[target] == 0) ready.Add(target); }
            }
            if (sorted.Count != nodes.Count) throw new ArgumentException("Dependency cycle detected.");
            mods = new List<string>(nodes).AsReadOnly();
            dependencies = list.AsReadOnly();
            order = sorted.AsReadOnly();
        }

        private static void AddImplicit(List<ModLoadOrderDependency> list, HashSet<string> keys, string before, string after)
        {
            if (keys.Add(before + "\n" + after)) list.Add(new ModLoadOrderDependency(before, after));
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("loadOrder"); w.WriteAttributeString("version", "1");
                foreach (string id in mods) { w.WriteStartElement("mod"); w.WriteAttributeString("id", id); w.WriteEndElement(); }
                foreach (ModLoadOrderDependency edge in dependencies) { w.WriteStartElement("dependency"); w.WriteAttributeString("before", edge.Before); w.WriteAttributeString("after", edge.After); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder b = new StringBuilder(64);
                foreach (byte v in bytes) b.Append(v.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml()
        {
            string payload = Payload();
            return "<snapshot digest=\"" + Hash(payload) + "\">" + payload + "</snapshot>";
        }
        public static ModLoadOrderAndDependencyResolverModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 16000000) throw new ArgumentOutOfRangeException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest")) throw new FormatException("Invalid snapshot.");
            XmlElement body = null;
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                if (body != null || node.NodeType != XmlNodeType.Element) throw new FormatException("Invalid snapshot contents.");
                body = (XmlElement)node;
            }
            if (body == null || body.Name != "loadOrder" || body.Attributes.Count != 1 || body.GetAttribute("version") != "1") throw new FormatException("Invalid payload.");
            List<string> ids = new List<string>(); List<ModLoadOrderDependency> edges = new List<ModLoadOrderDependency>();
            foreach (XmlNode node in body.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement el = node as XmlElement;
                if (el == null || el.HasChildNodes) throw new FormatException("Invalid payload entry.");
                if (el.Name == "mod" && el.Attributes.Count == 1 && el.HasAttribute("id")) ids.Add(el.GetAttribute("id"));
                else if (el.Name == "dependency" && el.Attributes.Count == 2 && el.HasAttribute("before") && el.HasAttribute("after")) edges.Add(new ModLoadOrderDependency(el.GetAttribute("before"), el.GetAttribute("after")));
                else throw new FormatException("Invalid payload entry.");
            }
            ModLoadOrderAndDependencyResolverModel model = new ModLoadOrderAndDependencyResolverModel(ids, edges);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
