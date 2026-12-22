using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum OdysseyExpeditionStatus { Prepared, InTransit, Resolved, Aborted }

    public sealed class OdysseyExpedition
    {
        public string Id { get; private set; }
        public string SiteId { get; private set; }
        public string CultureKey { get; private set; }
        public OdysseyExpeditionStatus Status { get; internal set; }
        internal OdysseyExpedition(string id, string site, string culture) { Id = id; SiteId = site; CultureKey = culture; Status = OdysseyExpeditionStatus.Prepared; }
    }
    public sealed class OdysseyRelic
    {
        public string CultureKey { get; private set; }
        public string RelicId { get { return "Relic_" + CultureKey; } }
        public bool Discovered { get; internal set; }
        public string OwnerId { get; internal set; }
        internal OdysseyRelic(string culture) { CultureKey = culture; }
    }
    public sealed class OdysseyRelayBonus
    {
        public int Logistics { get; private set; }
        public int Intel { get; private set; }
        internal OdysseyRelayBonus(int logistics, int intel) { Logistics = logistics; Intel = intel; }
    }
    internal sealed class OdysseyOperation
    {
        internal string Kind, A, B, C;
        internal OdysseyOperation(string kind, string a, string b, string c) { Kind = kind; A = a; B = b; C = c; }
    }
    public sealed class OdysseyExpeditionEngine
    {
        private readonly SortedDictionary<string, OdysseyRelic> relics = new SortedDictionary<string, OdysseyRelic>(StringComparer.Ordinal);
        private readonly Dictionary<string, OdysseyExpedition> expeditions = new Dictionary<string, OdysseyExpedition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, SortedSet<string>> links = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        private readonly List<OdysseyOperation> operations = new List<OdysseyOperation>();
        public bool OdysseyEnabled { get; private set; }
        public OdysseyExpeditionEngine(IEnumerable<string> cultureKeys, bool odysseyEnabled)
        {
            if (cultureKeys == null) throw new ArgumentNullException("cultureKeys");
            foreach (string key in cultureKeys) { Token(key); if (relics.ContainsKey(key)) throw new ArgumentException("Duplicate culture."); relics.Add(key, new OdysseyRelic(key)); }
            if (relics.Count != 6) throw new ArgumentException("Exactly six distinct cultures are required.");
            OdysseyEnabled = odysseyEnabled;
        }
        internal static void Token(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Length > 128) throw new ArgumentException("Invalid identifier.");
            foreach (char c in value) if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.') throw new ArgumentException("Invalid identifier.");
        }
        private void Enabled() { if (!OdysseyEnabled) throw new InvalidOperationException("Odyssey is disabled."); }
        public void SetOdysseyEnabled(bool enabled) { OdysseyEnabled = enabled; }
        public ReadOnlyCollection<OdysseyRelic> Relics { get { return new List<OdysseyRelic>(relics.Values).AsReadOnly(); } }
        public ReadOnlyCollection<OdysseyExpedition> Expeditions { get { List<OdysseyExpedition> list = new List<OdysseyExpedition>(expeditions.Values); list.Sort(delegate(OdysseyExpedition a, OdysseyExpedition b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); }); return list.AsReadOnly(); } }
        public OdysseyRelic GetRelic(string culture) { return relics[culture]; }
        public OdysseyExpedition GetExpedition(string id) { return expeditions[id]; }
        public void Prepare(string id, string siteId, string cultureKey)
        {
            Enabled(); Token(id); Token(siteId); Token(cultureKey);
            if (!relics.ContainsKey(cultureKey) || expeditions.ContainsKey(id)) throw new InvalidOperationException("Unknown culture or duplicate expedition.");
            expeditions.Add(id, new OdysseyExpedition(id, siteId, cultureKey)); operations.Add(new OdysseyOperation("prepare", id, siteId, cultureKey));
        }
        public void Launch(string id) { Transition(id, OdysseyExpeditionStatus.Prepared, OdysseyExpeditionStatus.InTransit, "launch"); }
        public void Abort(string id)
        {
            Enabled(); OdysseyExpedition e = expeditions[id];
            if (e.Status != OdysseyExpeditionStatus.Prepared && e.Status != OdysseyExpeditionStatus.InTransit) throw new InvalidOperationException("Cannot abort expedition.");
            e.Status = OdysseyExpeditionStatus.Aborted; operations.Add(new OdysseyOperation("abort", id, "", ""));
        }
        private void Transition(string id, OdysseyExpeditionStatus from, OdysseyExpeditionStatus to, string kind)
        {
            Enabled(); OdysseyExpedition e = expeditions[id]; if (e.Status != from) throw new InvalidOperationException("Invalid expedition transition.");
            e.Status = to; operations.Add(new OdysseyOperation(kind, id, "", ""));
        }
        public void Resolve(string id, bool discovered)
        {
            Enabled(); OdysseyExpedition e = expeditions[id]; if (e.Status != OdysseyExpeditionStatus.InTransit) throw new InvalidOperationException("Expedition is not in transit.");
            OdysseyRelic r = relics[e.CultureKey]; if (discovered && r.Discovered) throw new InvalidOperationException("Relic already discovered.");
            if (discovered) { r.Discovered = true; r.OwnerId = e.SiteId; }
            e.Status = OdysseyExpeditionStatus.Resolved; operations.Add(new OdysseyOperation("resolve", id, discovered ? "1" : "0", ""));
        }
        public void TransferRelic(string culture, string currentOwner, string newOwner)
        {
            Enabled(); Token(currentOwner); Token(newOwner); OdysseyRelic r = relics[culture];
            if (!r.Discovered || r.OwnerId != currentOwner || currentOwner == newOwner) throw new InvalidOperationException("Invalid relic transfer.");
            r.OwnerId = newOwner; operations.Add(new OdysseyOperation("transfer", culture, currentOwner, newOwner));
        }
        public void AddLink(string a, string b) { ChangeLink(a, b, true); }
        public void RemoveLink(string a, string b) { ChangeLink(a, b, false); }
        private void ChangeLink(string a, string b, bool add)
        {
            Enabled(); Token(a); Token(b); if (a == b) throw new ArgumentException("Self link.");
            if (StringComparer.Ordinal.Compare(a, b) > 0) { string t = a; a = b; b = t; }
            SortedSet<string> set; bool exists = links.TryGetValue(a, out set) && set.Contains(b);
            if (exists == add) throw new InvalidOperationException("Link already in requested state.");
            if (add) { if (set == null) { set = new SortedSet<string>(StringComparer.Ordinal); links.Add(a, set); } set.Add(b); }
            else { set.Remove(b); if (set.Count == 0) links.Remove(a); }
            operations.Add(new OdysseyOperation(add ? "link" : "unlink", a, b, ""));
        }
        // One point per reachable peer, capped at five; intel is twice logistics.
        public OdysseyRelayBonus GetBonus(string siteId)
        {
            Token(siteId); if (!OdysseyEnabled) return new OdysseyRelayBonus(0, 0);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal); Queue<string> queue = new Queue<string>(); seen.Add(siteId); queue.Enqueue(siteId);
            while (queue.Count > 0) { string p = queue.Dequeue(); foreach (KeyValuePair<string, SortedSet<string>> pair in links) foreach (string q in pair.Value) { string next = pair.Key == p ? q : (q == p ? pair.Key : null); if (next != null && seen.Add(next)) queue.Enqueue(next); } }
            int n = Math.Min(5, seen.Count - 1); return new OdysseyRelayBonus(n, n * 2);
        }
        internal IEnumerable<string> Cultures { get { return relics.Keys; } }
        internal IEnumerable<OdysseyOperation> Operations { get { return operations; } }
    }
    public static class OdysseyExpeditionXmlCodec
    {
        private static string Payload(OdysseyExpeditionEngine engine)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("OdysseyExpedition"); w.WriteAttributeString("version", "1");
                foreach (string culture in engine.Cultures) { w.WriteStartElement("Culture"); w.WriteAttributeString("id", culture); w.WriteEndElement(); }
                foreach (OdysseyOperation op in engine.Operations) { w.WriteStartElement("Operation"); w.WriteAttributeString("kind", op.Kind); w.WriteAttributeString("a", op.A); w.WriteAttributeString("b", op.B); w.WriteAttributeString("c", op.C); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string StateDigest(OdysseyExpeditionEngine engine)
        {
            if (engine == null) throw new ArgumentNullException("engine");
            using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(engine))); StringBuilder b = new StringBuilder(); foreach (byte value in bytes) b.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public static string Write(OdysseyExpeditionEngine engine)
        {
            string payload = Payload(engine); return "<OdysseySave digest=\"" + StateDigest(engine) + "\">" + payload + "</OdysseySave>";
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        public static OdysseyExpeditionEngine Read(string xml, bool odysseyEnabled)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "OdysseySave") throw new FormatException("Invalid root."); Attributes(root, "digest");
            XmlElement payload = null; foreach (XmlNode n in root.ChildNodes) { if (n.NodeType == XmlNodeType.Whitespace) continue; if (payload != null || n.NodeType != XmlNodeType.Element) throw new FormatException("Invalid payload."); payload = (XmlElement)n; }
            if (payload == null || payload.Name != "OdysseyExpedition") throw new FormatException("Invalid payload."); Attributes(payload, "version"); if (payload.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<string> cultures = new List<string>(); List<OdysseyOperation> ops = new List<OdysseyOperation>(); bool foundOp = false;
            foreach (XmlNode n in payload.ChildNodes)
            {
                if (n.NodeType == XmlNodeType.Whitespace) continue; XmlElement e = n as XmlElement; if (e == null || e.HasChildNodes) throw new FormatException("Invalid record.");
                if (e.Name == "Culture" && !foundOp) { Attributes(e, "id"); cultures.Add(e.GetAttribute("id")); }
                else if (e.Name == "Operation") { foundOp = true; Attributes(e, "kind", "a", "b", "c"); ops.Add(new OdysseyOperation(e.GetAttribute("kind"), e.GetAttribute("a"), e.GetAttribute("b"), e.GetAttribute("c"))); }
                else throw new FormatException("Unexpected record.");
            }
            OdysseyExpeditionEngine model = new OdysseyExpeditionEngine(cultures, true);
            foreach (OdysseyOperation op in ops)
            {
                if (op.Kind == "prepare") model.Prepare(op.A, op.B, op.C);
                else if (op.Kind == "launch" && op.B == "" && op.C == "") model.Launch(op.A);
                else if (op.Kind == "abort" && op.B == "" && op.C == "") model.Abort(op.A);
                else if (op.Kind == "resolve" && (op.B == "0" || op.B == "1") && op.C == "") model.Resolve(op.A, op.B == "1");
                else if (op.Kind == "transfer") model.TransferRelic(op.A, op.B, op.C);
                else if (op.Kind == "link" && op.C == "") model.AddLink(op.A, op.B);
                else if (op.Kind == "unlink" && op.C == "") model.RemoveLink(op.A, op.B);
                else throw new FormatException("Invalid operation.");
            }
            if (!String.Equals(root.GetAttribute("digest"), StateDigest(model), StringComparison.Ordinal)) throw new FormatException("State digest mismatch.");
            model.SetOdysseyEnabled(odysseyEnabled); return model;
        }
    }
}
