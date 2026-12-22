using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // Each completed generation records the outgoing leader and the incoming heir.
    public sealed class DynastyGeneration
    {
        public string Leader { get; private set; }
        public string Successor { get; private set; }
        public int Mentorship { get; private set; }
        public string Inscription { get; private set; }

        public DynastyGeneration(string leader, string successor, int mentorship, string inscription)
        {
            Leader = MultiGenerationDynastySuccessionModel.Text(leader, "leader");
            Successor = MultiGenerationDynastySuccessionModel.Text(successor, "successor");
            Inscription = MultiGenerationDynastySuccessionModel.Text(inscription, "inscription");
            if (Leader == Successor) throw new ArgumentException("A leader cannot succeed themselves.");
            if (mentorship < 0 || mentorship > 100) throw new ArgumentOutOfRangeException("mentorship");
            Mentorship = mentorship;
        }
    }

    public sealed class MultiGenerationDynastySuccessionModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<DynastyGeneration> generations;
        public string Founder { get; private set; }
        public string CurrentLeader { get { return generations.Count == 0 ? Founder : generations[generations.Count - 1].Successor; } }
        public string DesignatedSuccessor { get; private set; }
        public IList<string> Dlcs { get { return dlcs; } }
        public IList<DynastyGeneration> Generations { get { return generations; } }
        public int InheritedMentorshipBonus { get { return generations.Count == 0 ? 0 : generations[generations.Count - 1].Mentorship; } }

        internal static string Text(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim() != value) throw new ArgumentException("Text must be nonempty and trimmed.", name);
            XmlConvert.VerifyXmlChars(value);
            return value;
        }

        public MultiGenerationDynastySuccessionModel(string founder, IEnumerable<string> dlcs)
            : this(founder, dlcs, new DynastyGeneration[0], null) { }

        private MultiGenerationDynastySuccessionModel(string founder, IEnumerable<string> sourceDlcs, IEnumerable<DynastyGeneration> sourceGenerations, string designated)
        {
            Founder = Text(founder, "founder");
            if (sourceDlcs == null) throw new ArgumentNullException("sourceDlcs");
            if (sourceGenerations == null) throw new ArgumentNullException("sourceGenerations");
            List<string> d = new List<string>();
            HashSet<string> uniqueDlcs = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in sourceDlcs)
            {
                string value = Text(item, "dlcs");
                if (value != "Royalty" && value != "Ideology" && value != "Biotech" && value != "Odyssey") throw new ArgumentException("Unsupported DLC.");
                if (!uniqueDlcs.Add(value)) throw new ArgumentException("Duplicate DLC.");
                d.Add(value);
            }
            d.Sort(StringComparer.Ordinal);
            dlcs = d.AsReadOnly();
            List<DynastyGeneration> g = new List<DynastyGeneration>();
            HashSet<string> leaders = new HashSet<string>(StringComparer.Ordinal);
            leaders.Add(Founder);
            string current = Founder;
            foreach (DynastyGeneration item in sourceGenerations)
            {
                if (item == null) throw new ArgumentException("Null generation.");
                if (item.Leader != current || !leaders.Add(item.Successor)) throw new ArgumentException("Invalid or duplicate succession.");
                g.Add(item);
                current = item.Successor;
            }
            generations = g.AsReadOnly();
            if (designated != null)
            {
                Text(designated, "designated");
                if (leaders.Contains(designated)) throw new ArgumentException("Successor has already led the dynasty.");
            }
            DesignatedSuccessor = designated;
        }

        public MultiGenerationDynastySuccessionModel Designate(string successor)
        {
            Text(successor, "successor");
            return new MultiGenerationDynastySuccessionModel(Founder, dlcs, generations, successor);
        }

        public MultiGenerationDynastySuccessionModel Retire(int mentorship, string inscription)
        {
            if (DesignatedSuccessor == null) throw new InvalidOperationException("A successor must be designated first.");
            List<DynastyGeneration> next = new List<DynastyGeneration>(generations);
            next.Add(new DynastyGeneration(CurrentLeader, DesignatedSuccessor, mentorship, inscription));
            return new MultiGenerationDynastySuccessionModel(Founder, dlcs, next, null);
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("dynasty");
                w.WriteAttributeString("version", "1");
                w.WriteAttributeString("founder", Founder);
                if (DesignatedSuccessor != null) w.WriteAttributeString("designated", DesignatedSuccessor);
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (DynastyGeneration g in generations)
                {
                    w.WriteStartElement("generation");
                    w.WriteAttributeString("leader", g.Leader);
                    w.WriteAttributeString("successor", g.Successor);
                    w.WriteAttributeString("mentorship", g.Mentorship.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("inscription", g.Inscription);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }

        public string Digest
        {
            get
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                    StringBuilder b = new StringBuilder(64);
                    foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                    return b.ToString();
                }
            }
        }

        public string ToXml()
        {
            return "<snapshot digest=\"" + Digest + "\">" + Payload() + "</snapshot>";
        }

        private static void Attributes(XmlElement element, params string[] allowed)
        {
            foreach (XmlAttribute a in element.Attributes)
            {
                bool found = false;
                foreach (string name in allowed) if (a.Name == name) found = true;
                if (!found) throw new FormatException("Unexpected attribute.");
            }
        }

        private static string Required(XmlElement element, string name)
        {
            if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return element.GetAttribute(name);
        }

        public static MultiGenerationDynastySuccessionModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            Attributes(root, "digest");
            string digest = Required(root, "digest");
            XmlElement data = null;
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType != XmlNodeType.Element || data != null) throw new FormatException("Invalid snapshot content.");
                data = (XmlElement)node;
            }
            if (data == null || data.Name != "dynasty") throw new FormatException("Missing dynasty.");
            Attributes(data, "version", "founder", "designated");
            if (Required(data, "version") != "1") throw new FormatException("Unsupported version.");
            string founder = Required(data, "founder");
            string designated = data.HasAttribute("designated") ? data.GetAttribute("designated") : null;
            List<string> dlcs = new List<string>();
            List<DynastyGeneration> generations = new List<DynastyGeneration>();
            foreach (XmlNode node in data.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid dynasty content.");
                if (e.Name == "dlc") { Attributes(e, "name"); dlcs.Add(Required(e, "name")); }
                else if (e.Name == "generation")
                {
                    Attributes(e, "leader", "successor", "mentorship", "inscription");
                    int mentorship;
                    if (!Int32.TryParse(Required(e, "mentorship"), NumberStyles.None, CultureInfo.InvariantCulture, out mentorship)) throw new FormatException("Invalid mentorship.");
                    generations.Add(new DynastyGeneration(Required(e, "leader"), Required(e, "successor"), mentorship, Required(e, "inscription")));
                }
                else throw new FormatException("Unexpected element.");
            }
            MultiGenerationDynastySuccessionModel result = new MultiGenerationDynastySuccessionModel(founder, dlcs, generations, designated);
            if (!String.Equals(digest, result.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
