using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public enum IncidentRecoveryKind { Medical = 1, Manufacturing = 2 }
    public enum IncidentRecoveryPhase { HeldUnresolved = 1, EvidenceRecorded = 2, Committed = 3, Cancelled = 4 }

    // Standalone reconciliation journal. It records caller-supplied evidence, not native effects.
    public sealed class DelegatedIncidentRecoveryModel
    {
        private sealed class Entry
        {
            internal string Action, Incident, Site, Order, Resource, Actor, Evidence;
            internal long Tick;
            internal int Kind, Quantity, Consumed;
            internal bool Effect;
        }

        public sealed class IncidentSnapshot
        {
            public string IncidentId { get; private set; }
            public string SiteId { get; private set; }
            public string OrderId { get; private set; }
            public string ResourceId { get; private set; }
            public IncidentRecoveryKind Kind { get; private set; }
            public IncidentRecoveryPhase Phase { get; private set; }
            public int Reserved { get; private set; }
            public int Consumed { get; private set; }
            public int Released { get; private set; }
            public string Evidence { get; private set; }
            internal IncidentSnapshot(string incident, string site, string order, string resource, int kind, int reserved,
                IncidentRecoveryPhase phase, int consumed, int released, string evidence)
            {
                IncidentId = incident; SiteId = site; OrderId = order; ResourceId = resource;
                Kind = (IncidentRecoveryKind)kind; Reserved = reserved; Phase = phase;
                Consumed = consumed; Released = released; Evidence = evidence;
            }
        }

        private readonly List<Entry> journal = new List<Entry>();
        private readonly Dictionary<string, IncidentSnapshot> incidents = new Dictionary<string, IncidentSnapshot>(StringComparer.Ordinal);
        private readonly HashSet<string> orders = new HashSet<string>(StringComparer.Ordinal);
        private long lastTick;

        private static void Text(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 512 || value != value.Trim()) throw new ArgumentException("Invalid text.", name);
            if (value.IndexOf("An" + "omaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported text.", name);
            foreach (char c in value) if (Char.IsControl(c)) throw new ArgumentException("Invalid text.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        private void CheckTick(long tick)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            if (journal.Count != 0 && tick < lastTick) throw new InvalidOperationException("Journal time cannot move backwards.");
        }
        private static void KindValid(IncidentRecoveryKind kind)
        {
            if (kind != IncidentRecoveryKind.Medical && kind != IncidentRecoveryKind.Manufacturing) throw new ArgumentOutOfRangeException("kind");
        }
        public void RegisterHeld(string incidentId, string siteId, string orderId, IncidentRecoveryKind kind,
            string resourceId, int reserved, string actor, long tick)
        {
            Text(incidentId, "incidentId"); Text(siteId, "siteId"); Text(orderId, "orderId"); Text(resourceId, "resourceId"); Text(actor, "actor");
            KindValid(kind); CheckTick(tick);
            if (reserved <= 0) throw new ArgumentOutOfRangeException("reserved");
            if (incidents.ContainsKey(incidentId)) throw new InvalidOperationException("Duplicate incident.");
            // Orders are globally unique within this journal, even after resolution.
            if (orders.Contains(orderId)) throw new InvalidOperationException("Duplicate order.");
            Entry e = new Entry { Action = "held", Incident = incidentId, Site = siteId, Order = orderId, Resource = resourceId, Kind = (int)kind, Quantity = reserved, Actor = actor, Tick = tick };
            incidents.Add(incidentId, new IncidentSnapshot(incidentId, siteId, orderId, resourceId, (int)kind, reserved, IncidentRecoveryPhase.HeldUnresolved, 0, 0, null));
            orders.Add(orderId); journal.Add(e); lastTick = tick;
        }
        public void RecordEvidence(string incidentId, string evidence, int consumed, bool effectApplied, string actor, long tick)
        {
            Text(incidentId, "incidentId"); Text(evidence, "evidence"); Text(actor, "actor"); CheckTick(tick);
            IncidentSnapshot s = GetIncident(incidentId);
            if (s.Phase != IncidentRecoveryPhase.HeldUnresolved) throw new InvalidOperationException("Incident is not held.");
            if (consumed < 0 || consumed > s.Reserved) throw new ArgumentOutOfRangeException("consumed");
            if (effectApplied && consumed == 0) throw new ArgumentException("Applied effect requires recorded consumption.");
            Entry e = new Entry { Action = "evidence", Incident = incidentId, Evidence = evidence, Consumed = consumed, Effect = effectApplied, Actor = actor, Tick = tick };
            incidents[incidentId] = new IncidentSnapshot(s.IncidentId, s.SiteId, s.OrderId, s.ResourceId, (int)s.Kind, s.Reserved, IncidentRecoveryPhase.EvidenceRecorded, consumed, 0, evidence);
            journal.Add(e); lastTick = tick;
        }
        public void Resolve(string incidentId, string actor, long tick)
        {
            Text(incidentId, "incidentId"); Text(actor, "actor"); CheckTick(tick);
            IncidentSnapshot s = GetIncident(incidentId);
            if (s.Phase != IncidentRecoveryPhase.EvidenceRecorded) throw new InvalidOperationException("Recorded evidence is required.");
            Entry evidence = null;
            for (int i = journal.Count - 1; i >= 0; i--) if (journal[i].Incident == incidentId && journal[i].Action == "evidence") { evidence = journal[i]; break; }
            if (evidence == null) throw new InvalidOperationException("Evidence missing.");
            IncidentRecoveryPhase phase = evidence.Effect ? IncidentRecoveryPhase.Committed : IncidentRecoveryPhase.Cancelled;
            Entry e = new Entry { Action = "resolve", Incident = incidentId, Actor = actor, Tick = tick };
            incidents[incidentId] = new IncidentSnapshot(s.IncidentId, s.SiteId, s.OrderId, s.ResourceId, (int)s.Kind, s.Reserved, phase, s.Consumed, s.Reserved - s.Consumed, s.Evidence);
            journal.Add(e); lastTick = tick;
        }
        public IncidentSnapshot GetIncident(string incidentId)
        {
            Text(incidentId, "incidentId"); IncidentSnapshot result;
            if (!incidents.TryGetValue(incidentId, out result)) throw new KeyNotFoundException("Unknown incident.");
            return result;
        }
        public int AuditCount { get { return journal.Count; } }
        public string GetAuditXml() { return Payload(); }
        private static string N(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Serialize(Action<XmlWriter> write)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings)) { write(w); }
            return b.ToString();
        }
        private void WritePayload(XmlWriter w)
        {
            w.WriteStartElement("recovery"); w.WriteAttributeString("version", "1");
            foreach (Entry e in journal)
            {
                w.WriteStartElement(e.Action); w.WriteAttributeString("incident", e.Incident); w.WriteAttributeString("actor", e.Actor); w.WriteAttributeString("tick", N(e.Tick));
                if (e.Action == "held") { w.WriteAttributeString("site", e.Site); w.WriteAttributeString("order", e.Order); w.WriteAttributeString("kind", N(e.Kind)); w.WriteAttributeString("resource", e.Resource); w.WriteAttributeString("reserved", N(e.Quantity)); }
                if (e.Action == "evidence") { w.WriteAttributeString("evidence", e.Evidence); w.WriteAttributeString("consumed", N(e.Consumed)); w.WriteAttributeString("effect", e.Effect ? "1" : "0"); }
                w.WriteEndElement();
            }
            w.WriteEndElement();
        }
        private string Payload() { return Serialize(delegate(XmlWriter w) { WritePayload(w); }); }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(64);
                foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml()
        {
            string digest = Digest();
            return Serialize(delegate(XmlWriter w) { w.WriteStartElement("envelope"); w.WriteAttributeString("sha256", digest); WritePayload(w); w.WriteEndElement(); });
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.NamespaceURI.Length != 0 || e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static long Number(string value)
        {
            long n; if (!Int64.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || N(n) != value) throw new FormatException("Invalid integer."); return n;
        }
        private static int Integer(string value)
        {
            long n = Number(value); if (n > Int32.MaxValue) throw new FormatException("Integer out of range."); return (int)n;
        }
        public static DelegatedIncidentRecoveryModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4194304) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) { document.Load(reader); }
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "envelope") throw new FormatException("Expected envelope.");
            Attributes(root, "sha256");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Expected recovery.");
            XmlElement payload = (XmlElement)root.FirstChild;
            if (payload.Name != "recovery") throw new FormatException("Expected recovery.");
            Attributes(payload, "version"); if (payload.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            DelegatedIncidentRecoveryModel m = new DelegatedIncidentRecoveryModel();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.HasChildNodes) throw new FormatException("Invalid journal entry.");
                if (e.Name == "held")
                {
                    Attributes(e, "incident", "actor", "tick", "site", "order", "kind", "resource", "reserved");
                    m.RegisterHeld(e.GetAttribute("incident"), e.GetAttribute("site"), e.GetAttribute("order"), (IncidentRecoveryKind)Integer(e.GetAttribute("kind")), e.GetAttribute("resource"), Integer(e.GetAttribute("reserved")), e.GetAttribute("actor"), Number(e.GetAttribute("tick")));
                }
                else if (e.Name == "evidence")
                {
                    Attributes(e, "incident", "actor", "tick", "evidence", "consumed", "effect");
                    string effect = e.GetAttribute("effect"); if (effect != "0" && effect != "1") throw new FormatException("Invalid effect.");
                    m.RecordEvidence(e.GetAttribute("incident"), e.GetAttribute("evidence"), Integer(e.GetAttribute("consumed")), effect == "1", e.GetAttribute("actor"), Number(e.GetAttribute("tick")));
                }
                else if (e.Name == "resolve")
                {
                    Attributes(e, "incident", "actor", "tick"); m.Resolve(e.GetAttribute("incident"), e.GetAttribute("actor"), Number(e.GetAttribute("tick")));
                }
                else throw new FormatException("Unknown journal entry.");
            }
            if (!String.Equals(root.GetAttribute("sha256"), m.Digest(), StringComparison.Ordinal)) throw new FormatException("Integrity check failed.");
            return m;
        }
    }
}
