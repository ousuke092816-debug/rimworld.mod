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
    public enum FrontlineCampaignPhase { Dormant, Escalating, Containing, Contained }
    public enum PurificationStatus { Prepared, Cleared, Repelled }
    public enum PurificationForce { Player, Coalition }

    public sealed class FrontlineNode
    {
        public int Tile { get; private set; }
        public int Encroachment { get; internal set; }
        public int HiveStrength { get; internal set; }
        public int RelayStrength { get; internal set; }
        internal readonly SortedSet<int> Links = new SortedSet<int>();
        internal FrontlineNode(int tile, int encroachment, int hive, int relay)
        { Tile = tile; Encroachment = encroachment; HiveStrength = hive; RelayStrength = relay; }
        public ReadOnlyCollection<int> AdjacentTiles { get { return new List<int>(Links).AsReadOnly(); } }
    }

    public sealed class PurificationOperation
    {
        public string Id { get; private set; }
        public int Tile { get; private set; }
        public PurificationForce Force { get; private set; }
        public string Tactic { get; private set; }
        public int Strength { get; private set; }
        public PurificationStatus Status { get; internal set; }
        public int AppliedResistancePercent { get; internal set; }
        public int EffectiveStrength { get; internal set; }
        internal PurificationOperation(string id, int tile, PurificationForce force, string tactic, int strength)
        { Id = id; Tile = tile; Force = force; Tactic = tactic; Strength = strength; Status = PurificationStatus.Prepared; }
    }

    internal sealed class FrontlineEvent
    {
        internal readonly string Kind, A, B, C, D, E;
        internal FrontlineEvent(string kind, string a, string b, string c, string d, string e)
        { Kind = kind; A = a; B = b; C = c; D = d; E = e; }
    }

    // Standalone deterministic policy model; no game runtime or DLC integration.
    public sealed class ReductionSwarmFrontlineModel
    {
        public const int MaximumResistancePercent = 35;
        public const int MaximumEvents = 4096;
        private readonly SortedDictionary<int, FrontlineNode> nodes = new SortedDictionary<int, FrontlineNode>();
        private readonly SortedDictionary<string, PurificationOperation> operations = new SortedDictionary<string, PurificationOperation>(StringComparer.Ordinal);
        private readonly List<FrontlineEvent> events = new List<FrontlineEvent>();
        private string lastTactic;
        private int tacticStreak;
        private int peakThreat;
        internal IList<FrontlineEvent> Events { get { return events.AsReadOnly(); } }
        public ReadOnlyCollection<FrontlineNode> Nodes { get { return new List<FrontlineNode>(nodes.Values).AsReadOnly(); } }
        public ReadOnlyCollection<PurificationOperation> Operations { get { return new List<PurificationOperation>(operations.Values).AsReadOnly(); } }
        public int PeakThreat { get { return peakThreat; } }
        public int CurrentThreat { get { int total = 0; foreach (FrontlineNode n in nodes.Values) total += n.Encroachment + n.HiveStrength + n.RelayStrength; return total; } }
        public FrontlineCampaignPhase Phase
        {
            get { int now = CurrentThreat; return now == 0 ? (peakThreat == 0 ? FrontlineCampaignPhase.Dormant : FrontlineCampaignPhase.Contained) : (now < peakThreat ? FrontlineCampaignPhase.Containing : FrontlineCampaignPhase.Escalating); }
        }
        public FrontlineNode GetNode(int tile) { return nodes[tile]; }
        public PurificationOperation GetOperation(string id) { return operations[id]; }
        private static string N(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static void Range(int value, string name) { if (value < 0 || value > 100) throw new ArgumentOutOfRangeException(name); }
        private static void Token(string value, string name)
        {
            if (String.IsNullOrEmpty(value) || value.Length > 64) throw new ArgumentException("Invalid identifier.", name);
            foreach (char c in value) if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '-' && c != '_' && c != '.') throw new ArgumentException("Invalid identifier.", name);
        }
        private void Room() { if (events.Count >= MaximumEvents) throw new InvalidOperationException("Event limit reached."); }
        private void Peak() { peakThreat = Math.Max(peakThreat, CurrentThreat); }
        public void AddNode(int tile, int encroachment, int hiveStrength, int relayStrength)
        {
            Room(); if (tile < 0) throw new ArgumentOutOfRangeException("tile"); Range(encroachment, "encroachment"); Range(hiveStrength, "hiveStrength"); Range(relayStrength, "relayStrength");
            if (nodes.Count >= 512 || nodes.ContainsKey(tile)) throw new InvalidOperationException("Duplicate tile or node limit reached.");
            nodes.Add(tile, new FrontlineNode(tile, encroachment, hiveStrength, relayStrength)); Peak();
            events.Add(new FrontlineEvent("node", N(tile), N(encroachment), N(hiveStrength), N(relayStrength), ""));
        }
        public void AddLink(int firstTile, int secondTile)
        {
            Room(); if (firstTile == secondTile) throw new ArgumentException("Self link.");
            FrontlineNode first = nodes[firstTile], second = nodes[secondTile];
            if (first.Links.Contains(secondTile)) throw new InvalidOperationException("Duplicate link.");
            first.Links.Add(secondTile); second.Links.Add(firstTile);
            events.Add(new FrontlineEvent("link", N(firstTile), N(secondTile), "", "", ""));
        }
        public int AdjacentSpreadPressure(int tile)
        {
            FrontlineNode target = nodes[tile]; int pressure = 0;
            foreach (int adjacent in target.Links)
            {
                FrontlineNode source = nodes[adjacent];
                if (source.HiveStrength + source.RelayStrength > 0)
                    pressure = Math.Min(100, pressure + Math.Max(1, (source.Encroachment + source.HiveStrength + source.RelayStrength) / 10));
            }
            return pressure;
        }
        public void AdvanceSpread()
        {
            Room(); Dictionary<int, int> next = new Dictionary<int, int>();
            foreach (FrontlineNode n in nodes.Values) next.Add(n.Tile, Math.Min(100, n.Encroachment + AdjacentSpreadPressure(n.Tile)));
            foreach (FrontlineNode n in nodes.Values) n.Encroachment = next[n.Tile];
            Peak(); events.Add(new FrontlineEvent("spread", "", "", "", "", ""));
        }
        public int ResistanceFor(string tactic)
        {
            Token(tactic, "tactic"); return tactic == lastTactic ? Math.Min(MaximumResistancePercent, tacticStreak * 5) : 0;
        }
        public void PreparePurification(string id, int tile, PurificationForce force, string tactic, int strength)
        {
            Room(); Token(id, "id"); Token(tactic, "tactic"); Range(strength, "strength"); if (strength == 0) throw new ArgumentOutOfRangeException("strength");
            if (!Enum.IsDefined(typeof(PurificationForce), force)) throw new ArgumentOutOfRangeException("force");
            FrontlineNode node = nodes[tile]; if (node.Encroachment + node.HiveStrength + node.RelayStrength == 0) throw new InvalidOperationException("Tile is clear.");
            if (operations.ContainsKey(id)) throw new InvalidOperationException("Duplicate operation.");
            foreach (PurificationOperation o in operations.Values) if (o.Tile == tile && o.Status == PurificationStatus.Prepared) throw new InvalidOperationException("Tile already has a prepared operation.");
            operations.Add(id, new PurificationOperation(id, tile, force, tactic, strength));
            events.Add(new FrontlineEvent("prepare", id, N(tile), N((int)force), tactic, N(strength)));
        }
        public PurificationOperation Execute(string id)
        {
            Room(); PurificationOperation operation = operations[id]; if (operation.Status != PurificationStatus.Prepared) throw new InvalidOperationException("Operation already executed.");
            FrontlineNode node = nodes[operation.Tile]; int resistance = ResistanceFor(operation.Tactic);
            int power = Math.Max(1, operation.Strength * (100 - resistance) / 100); int remaining = power;
            int hit = Math.Min(node.Encroachment, remaining); node.Encroachment -= hit; remaining -= hit;
            hit = Math.Min(node.HiveStrength, remaining); node.HiveStrength -= hit; remaining -= hit;
            hit = Math.Min(node.RelayStrength, remaining); node.RelayStrength -= hit;
            operation.AppliedResistancePercent = resistance; operation.EffectiveStrength = power;
            operation.Status = node.Encroachment + node.HiveStrength + node.RelayStrength == 0 ? PurificationStatus.Cleared : PurificationStatus.Repelled;
            if (lastTactic == operation.Tactic) tacticStreak = Math.Min(7, tacticStreak + 1); else { lastTactic = operation.Tactic; tacticStreak = 1; }
            events.Add(new FrontlineEvent("execute", id, "", "", "", "")); return operation;
        }
    }

    public static class ReductionSwarmFrontlineXmlCodec
    {
        private const int MaxXmlChars = 1000000;
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }
        private static string Body(ReductionSwarmFrontlineModel model)
        {
            StringBuilder text = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("events");
                foreach (FrontlineEvent e in model.Events)
                {
                    w.WriteStartElement("event"); w.WriteAttributeString("k", e.Kind); w.WriteAttributeString("a", e.A); w.WriteAttributeString("b", e.B); w.WriteAttributeString("c", e.C); w.WriteAttributeString("d", e.D); w.WriteAttributeString("e", e.E); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return text.ToString();
        }
        public static string StateDigest(ReductionSwarmFrontlineModel model) { if (model == null) throw new ArgumentNullException("model"); return Hash(Body(model)); }
        public static string Write(ReductionSwarmFrontlineModel model)
        {
            if (model == null) throw new ArgumentNullException("model"); string body = Body(model);
            return "<frontline version=\"1\" digest=\"" + Hash(body) + "\">" + body + "</frontline>";
        }
        private static int Int(string value) { int result; if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result)) throw new FormatException("Invalid integer."); return result; }
        public static ReductionSwarmFrontlineModel Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml"); if (xml.Length > MaxXmlChars) throw new FormatException("XML limit exceeded.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = MaxXmlChars;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "frontline" || root.NamespaceURI != "" || root.Attributes.Count != 2 || root.GetAttribute("version") != "1" || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            XmlElement list = root.FirstChild as XmlElement;
            if (list == null || list.Name != "events" || list.NamespaceURI != "" || list.Attributes.Count != 0) throw new FormatException("Invalid events.");
            ReductionSwarmFrontlineModel model = new ReductionSwarmFrontlineModel();
            foreach (XmlNode child in list.ChildNodes)
            {
                XmlElement e = child as XmlElement;
                if (e == null || e.Name != "event" || e.NamespaceURI != "" || e.Attributes.Count != 6 || e.HasChildNodes || !e.HasAttribute("k") || !e.HasAttribute("a") || !e.HasAttribute("b") || !e.HasAttribute("c") || !e.HasAttribute("d") || !e.HasAttribute("e")) throw new FormatException("Invalid event.");
                string k = e.GetAttribute("k"), a = e.GetAttribute("a"), b = e.GetAttribute("b"), c = e.GetAttribute("c"), d = e.GetAttribute("d"), v = e.GetAttribute("e");
                if (k == "node") model.AddNode(Int(a), Int(b), Int(c), Int(d));
                else if (k == "link") model.AddLink(Int(a), Int(b));
                else if (k == "spread") model.AdvanceSpread();
                else if (k == "prepare") model.PreparePurification(a, Int(b), (PurificationForce)Int(c), d, Int(v));
                else if (k == "execute") model.Execute(a);
                else throw new FormatException("Unknown event.");
            }
            if (!String.Equals(xml, Write(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical or tampered state.");
            return model;
        }
    }
}
