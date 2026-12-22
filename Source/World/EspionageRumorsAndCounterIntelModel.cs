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
    // Probabilities and rolls use integer basis points; these rules are model assumptions.
    public sealed class EspionageAgent
    {
        public string Id { get; private set; }
        public int Network { get; private set; }
        public int Reliability { get; private set; }
        public int Exposure { get; private set; }
        public bool DoubleAgent { get; private set; }
        public EspionageAgent(string id, int network, int reliability, int exposure, bool doubleAgent)
        {
            EspionageRumorsAndCounterIntelModel.CheckId(id);
            EspionageRumorsAndCounterIntelModel.CheckRate(network);
            EspionageRumorsAndCounterIntelModel.CheckRate(reliability);
            EspionageRumorsAndCounterIntelModel.CheckRate(exposure);
            Id = id; Network = network; Reliability = reliability; Exposure = exposure; DoubleAgent = doubleAgent;
        }
    }

    public sealed class EspionageAssessment
    {
        public int RumorTruthProbability { get; private set; }
        public int CaptureProbability { get; private set; }
        public int DetectionProbability { get; private set; }
        public bool Captured { get; private set; }
        public bool DoubleAgentExposed { get; private set; }
        internal EspionageAssessment(int truth, int capture, int detection, int captureRoll, int detectionRoll, bool doubleAgent)
        {
            RumorTruthProbability = truth; CaptureProbability = capture; DetectionProbability = detection;
            Captured = captureRoll < capture; DoubleAgentExposed = doubleAgent && detectionRoll < detection;
        }
    }

    public sealed class EspionageRumorsAndCounterIntelModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<EspionageAgent> agents;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<EspionageAgent> Agents { get { return agents; } }
        public int CounterIntel { get; private set; }
        public EspionageRumorsAndCounterIntelModel(IEnumerable<string> dlcs, IEnumerable<EspionageAgent> agents, int counterIntel)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (agents == null) throw new ArgumentNullException("agents");
            CheckRate(counterIntel);
            List<string> d = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in dlcs)
            {
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(item)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                d.Add(item);
            }
            d.Sort(StringComparer.Ordinal);
            List<EspionageAgent> a = new List<EspionageAgent>();
            seen.Clear();
            foreach (EspionageAgent item in agents)
            {
                if (item == null) throw new ArgumentException("Null agent.", "agents");
                if (!seen.Add(item.Id)) throw new ArgumentException("Duplicate agent.", "agents");
                a.Add(item);
            }
            a.Sort(delegate(EspionageAgent x, EspionageAgent y) { return StringComparer.Ordinal.Compare(x.Id, y.Id); });
            this.dlcs = d.AsReadOnly(); this.agents = a.AsReadOnly(); CounterIntel = counterIntel;
        }
        internal static void CheckRate(int value) { if (value < 0 || value > 10000) throw new ArgumentOutOfRangeException("value"); }
        internal static void CheckId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id.Length > 128 || id.Trim() != id) throw new ArgumentException("Invalid ID.", "id");
            XmlConvert.VerifyXmlChars(id);
        }
        public EspionageAssessment Assess(string agentId, int priorTruth, int captureRoll, int detectionRoll)
        {
            CheckId(agentId); CheckRate(priorTruth);
            if (captureRoll < 0 || captureRoll >= 10000) throw new ArgumentOutOfRangeException("captureRoll");
            if (detectionRoll < 0 || detectionRoll >= 10000) throw new ArgumentOutOfRangeException("detectionRoll");
            EspionageAgent agent = null;
            foreach (EspionageAgent candidate in agents) if (candidate.Id == agentId) { agent = candidate; break; }
            if (agent == null) throw new ArgumentException("Unknown agent.", "agentId");
            int truth = (priorTruth + agent.Reliability) / 2;
            int capture = (CounterIntel + agent.Exposure + (10000 - agent.Network)) / 3;
            int detection = (CounterIntel + agent.Exposure + (10000 - agent.Reliability)) / 3;
            return new EspionageAssessment(truth, capture, detection, captureRoll, detectionRoll, agent.DoubleAgent);
        }
        private static string Num(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder result = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(result, settings))
            {
                w.WriteStartElement("espionage"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("counterIntel", Num(CounterIntel));
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (EspionageAgent a in agents)
                {
                    w.WriteStartElement("agent"); w.WriteAttributeString("id", a.Id); w.WriteAttributeString("network", Num(a.Network));
                    w.WriteAttributeString("reliability", Num(a.Reliability)); w.WriteAttributeString("exposure", Num(a.Exposure));
                    w.WriteAttributeString("doubleAgent", a.DoubleAgent ? "true" : "false"); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return result.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder(64);
                foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml() { return "<snapshot sha256=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes or namespace.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static int ParseRate(string s)
        {
            int n;
            if (!Int32.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) || Num(n) != s) throw new FormatException("Invalid number.");
            CheckRate(n); return n;
        }
        public static EspionageRumorsAndCounterIntelModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), settings)) doc.Load(r);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid root.");
            Attributes(root, "sha256");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement p = (XmlElement)root.FirstChild;
            if (p.Name != "espionage") throw new FormatException("Invalid payload.");
            Attributes(p, "version", "counterIntel");
            if (p.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<string> d = new List<string>(); List<EspionageAgent> a = new List<EspionageAgent>();
            foreach (XmlNode node in p.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid entry.");
                if (e.Name == "dlc") { Attributes(e, "name"); d.Add(e.GetAttribute("name")); }
                else if (e.Name == "agent")
                {
                    Attributes(e, "id", "network", "reliability", "exposure", "doubleAgent");
                    string flag = e.GetAttribute("doubleAgent");
                    if (flag != "true" && flag != "false") throw new FormatException("Invalid flag.");
                    a.Add(new EspionageAgent(e.GetAttribute("id"), ParseRate(e.GetAttribute("network")), ParseRate(e.GetAttribute("reliability")), ParseRate(e.GetAttribute("exposure")), flag == "true"));
                }
                else throw new FormatException("Unexpected element.");
            }
            EspionageRumorsAndCounterIntelModel model = new EspionageRumorsAndCounterIntelModel(d, a, ParseRate(p.GetAttribute("counterIntel")));
            if (!String.Equals(root.GetAttribute("sha256"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
