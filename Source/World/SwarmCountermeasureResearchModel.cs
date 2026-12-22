using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum SwarmResearch { SensorSweeps, HardenedBulkheads, PurifierRelays, CoalitionComms, CarapaceDisruptors, CoreNeutralizer }
    public enum SwarmSalvageSource { SwarmWreck, PurifiedRelay, DeactivatedCore }

    public sealed class SwarmResearchNode
    {
        public SwarmResearch Id { get; private set; }
        public string DefName { get; private set; }
        public string LabelEn { get; private set; }
        public string LabelJa { get; private set; }
        public int ResearchCost { get; private set; }
        public int DataCost { get; private set; }
        public int X { get; private set; }
        public int Y { get; private set; }
        internal readonly int PrerequisiteMask;
        internal SwarmResearchNode(SwarmResearch id, string def, string en, string ja, int cost, int data, int x, int y, int prerequisites)
        { Id = id; DefName = def; LabelEn = en; LabelJa = ja; ResearchCost = cost; DataCost = data; X = x; Y = y; PrerequisiteMask = prerequisites; }
        public ReadOnlyCollection<SwarmResearch> Prerequisites
        {
            get { List<SwarmResearch> result = new List<SwarmResearch>(); for (int i = 0; i < 6; i++) if ((PrerequisiteMask & (1 << i)) != 0) result.Add((SwarmResearch)i); return result.AsReadOnly(); }
        }
    }

    // Detached policy model. All rewards, costs, and percentage-point bonuses are provisional.
    // The caller is responsible for confirming salvage and completed native research.
    public sealed class SwarmCountermeasureResearchModel
    {
        public const int MaximumEvents = 1024;
        public const int MaximumInventory = 100000;
        public const int MaximumTacticalBonusPercent = 25;
        public const int MaximumAdaptationReductionPercent = 30;
        private static readonly SwarmResearchNode[] nodes = new SwarmResearchNode[] {
            new SwarmResearchNode(SwarmResearch.SensorSweeps, "INH_Swarm_SensorSweeps", "Sensor sweeps", "センサー掃討", 500, 2, 0, 0, 0),
            new SwarmResearchNode(SwarmResearch.HardenedBulkheads, "INH_Swarm_HardenedBulkheads", "Hardened bulkheads", "強化隔壁", 700, 3, 1, 0, 1),
            new SwarmResearchNode(SwarmResearch.PurifierRelays, "INH_Swarm_PurifierRelays", "Purifier relays", "浄化中継器", 800, 4, 1, 1, 1),
            new SwarmResearchNode(SwarmResearch.CoalitionComms, "INH_Swarm_CoalitionComms", "Coalition communications", "連合通信", 900, 5, 2, 0, 2),
            new SwarmResearchNode(SwarmResearch.CarapaceDisruptors, "INH_Swarm_CarapaceDisruptors", "Carapace disruptors", "甲殻撹乱装置", 1100, 6, 2, 1, 4),
            new SwarmResearchNode(SwarmResearch.CoreNeutralizer, "INH_Swarm_CoreNeutralizer", "Core neutralizer", "中枢無力化装置", 1600, 8, 3, 0, 24)
        };
        private readonly HashSet<string> claimed = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string[]> events = new List<string[]>();
        private int mask, steel, components, data;
        public static ReadOnlyCollection<SwarmResearchNode> Nodes { get { return Array.AsReadOnly(nodes); } }
        public int Steel { get { return steel; } }
        public int Components { get { return components; } }
        public int ResearchData { get { return data; } }
        public int TacticalBonusPercent { get { return Math.Min(MaximumTacticalBonusPercent, Bonus(1, 3) + Bonus(2, 4) + Bonus(3, 3) + Bonus(4, 7) + Bonus(5, 8)); } }
        public int AdaptationReductionPercent { get { return Math.Min(MaximumAdaptationReductionPercent, Bonus(0, 5) + Bonus(2, 5) + Bonus(3, 5) + Bonus(4, 7) + Bonus(5, 8)); } }
        private int Bonus(int id, int value) { return (mask & (1 << id)) != 0 ? value : 0; }
        private static int Index(SwarmResearch id) { int i = (int)id; if (i < 0 || i >= nodes.Length) throw new ArgumentOutOfRangeException("id"); return i; }
        public bool IsCompleted(SwarmResearch id) { return (mask & (1 << Index(id))) != 0; }
        public bool CanComplete(SwarmResearch id) { int i = Index(id); return (mask & (1 << i)) == 0 && (mask & nodes[i].PrerequisiteMask) == nodes[i].PrerequisiteMask && data >= nodes[i].DataCost && events.Count < MaximumEvents; }
        private void Room() { if (events.Count >= MaximumEvents) throw new InvalidOperationException("Event limit reached."); }
        private static void Token(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Length > 64) throw new ArgumentException("Invalid salvage identifier.");
            foreach (char c in value) if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-')) throw new ArgumentException("Invalid salvage identifier.");
        }
        public void ClaimSalvage(string id, SwarmSalvageSource source)
        {
            Room(); Token(id); int s, c, d;
            switch (source) {
                case SwarmSalvageSource.SwarmWreck: s = 20; c = 1; d = 2; break;
                case SwarmSalvageSource.PurifiedRelay: s = 35; c = 2; d = 4; break;
                case SwarmSalvageSource.DeactivatedCore: s = 50; c = 3; d = 6; break;
                default: throw new ArgumentOutOfRangeException("source");
            }
            if (claimed.Contains(id)) throw new InvalidOperationException("Salvage already claimed.");
            if (steel > MaximumInventory - s || components > MaximumInventory - c || data > MaximumInventory - d) throw new InvalidOperationException("Inventory limit reached.");
            claimed.Add(id); steel += s; components += c; data += d; events.Add(new string[] { "salvage", id, ((int)source).ToString(CultureInfo.InvariantCulture) });
        }
        public void Complete(SwarmResearch id)
        {
            Room(); int i = Index(id); if (!CanComplete(id)) throw new InvalidOperationException("Research is unavailable.");
            data -= nodes[i].DataCost; mask |= 1 << i; events.Add(new string[] { "research", nodes[i].DefName });
        }
        public static int ApplyAdaptationReduction(int resistancePercent, int reductionPercent)
        {
            if (resistancePercent < 0 || resistancePercent > 100) throw new ArgumentOutOfRangeException("resistancePercent");
            if (reductionPercent < 0 || reductionPercent > MaximumAdaptationReductionPercent) throw new ArgumentOutOfRangeException("reductionPercent");
            return Math.Max(0, resistancePercent - reductionPercent);
        }
        private sealed class Utf8Writer : StringWriter { public override Encoding Encoding { get { return new UTF8Encoding(false); } } }
        private static XmlWriter Writer(StringWriter output) { return XmlWriter.Create(output, new XmlWriterSettings { Indent = false, OmitXmlDeclaration = true, NewLineHandling = NewLineHandling.None }); }
        public string SaveXml()
        {
            using (Utf8Writer output = new Utf8Writer()) {
                using (XmlWriter w = Writer(output)) {
                    w.WriteStartElement("SwarmCountermeasureState"); w.WriteAttributeString("version", "1");
                    foreach (string[] e in events) { w.WriteStartElement(e[0]); if (e[0] == "salvage") { w.WriteAttributeString("id", e[1]); w.WriteAttributeString("source", e[2]); } else w.WriteAttributeString("def", e[1]); w.WriteEndElement(); }
                    w.WriteEndElement();
                } return output.ToString();
            }
        }
        public static SwarmCountermeasureResearchModel LoadXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 131072) throw new InvalidDataException("State too large.");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 131072 };
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "SwarmCountermeasureState" || root.Attributes.Count != 1 || root.GetAttribute("version") != "1") throw new InvalidDataException("Invalid state root.");
            SwarmCountermeasureResearchModel model = new SwarmCountermeasureResearchModel();
            try {
                foreach (XmlNode n in root.ChildNodes) {
                    XmlElement e = n as XmlElement; if (e == null || e.HasChildNodes) throw new InvalidDataException("Invalid event.");
                    if (e.Name == "salvage" && e.Attributes.Count == 2 && e.HasAttribute("id") && e.HasAttribute("source")) {
                        int source; if (!Int32.TryParse(e.GetAttribute("source"), NumberStyles.None, CultureInfo.InvariantCulture, out source)) throw new InvalidDataException("Invalid source.");
                        model.ClaimSalvage(e.GetAttribute("id"), (SwarmSalvageSource)source);
                    } else if (e.Name == "research" && e.Attributes.Count == 1 && e.HasAttribute("def")) {
                        int i; for (i = 0; i < nodes.Length && nodes[i].DefName != e.GetAttribute("def"); i++) { }
                        if (i == nodes.Length) throw new InvalidDataException("Unknown research."); model.Complete((SwarmResearch)i);
                    } else throw new InvalidDataException("Unknown event.");
                }
            } catch (ArgumentException ex) { throw new InvalidDataException("Invalid event.", ex); }
              catch (InvalidOperationException ex) { throw new InvalidDataException("Invalid event sequence.", ex); }
            if (model.SaveXml() != xml) throw new InvalidDataException("Noncanonical state XML.");
            return model;
        }
        public static string ExportResearchDefsXml()
        {
            using (Utf8Writer output = new Utf8Writer()) {
                using (XmlWriter w = Writer(output)) {
                    w.WriteStartElement("Defs"); w.WriteStartElement("ResearchTabDef"); w.WriteElementString("defName", "INH_SwarmCountermeasureTab"); w.WriteElementString("label", "Swarm countermeasures"); w.WriteEndElement();
                    foreach (SwarmResearchNode n in nodes) {
                        w.WriteStartElement("ResearchProjectDef"); w.WriteElementString("defName", n.DefName); w.WriteElementString("label", n.LabelEn); w.WriteElementString("description", "Develop " + n.LabelEn.ToLowerInvariant() + " against the Reduction Swarm.");
                        w.WriteElementString("baseCost", n.ResearchCost.ToString(CultureInfo.InvariantCulture)); w.WriteElementString("techLevel", "Industrial"); w.WriteElementString("tab", "INH_SwarmCountermeasureTab");
                        w.WriteElementString("researchViewX", n.X.ToString(CultureInfo.InvariantCulture)); w.WriteElementString("researchViewY", n.Y.ToString(CultureInfo.InvariantCulture));
                        if (n.PrerequisiteMask != 0) { w.WriteStartElement("prerequisites"); foreach (SwarmResearch p in n.Prerequisites) w.WriteElementString("li", nodes[(int)p].DefName); w.WriteEndElement(); }
                        w.WriteEndElement();
                    } w.WriteEndElement();
                } return output.ToString();
            }
        }
        public static string ExportKeyedXml(bool japanese)
        {
            using (Utf8Writer output = new Utf8Writer()) {
                using (XmlWriter w = Writer(output)) {
                    w.WriteStartElement("LanguageData"); w.WriteElementString("INH_SwarmCountermeasureTab_Label", japanese ? "群体対策" : "Swarm countermeasures");
                    foreach (SwarmResearchNode n in nodes) { w.WriteElementString(n.DefName + "_Label", japanese ? n.LabelJa : n.LabelEn); w.WriteElementString(n.DefName + "_Description", japanese ? "還元群に対抗するため、" + n.LabelJa + "を研究する。" : "Develop " + n.LabelEn.ToLowerInvariant() + " against the Reduction Swarm."); }
                    w.WriteEndElement();
                } return output.ToString();
            }
        }
    }
}
