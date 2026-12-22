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
    // This is a planning model of the staged definitions, not a simulation of native linking.
    public sealed class FacilityBuildingSnapshot
    {
        public string Id { get; private set; }
        public string DefName { get; private set; }
        public int WorkToBuild { get; private set; }
        public bool Operating { get; private set; }
        public FacilityBuildingSnapshot(string id, string defName, int workToBuild, bool operating)
        {
            FacilityLinkThroughputAndPowerModel.CheckId(id, "id");
            FacilityLinkThroughputAndPowerModel.GetSpec(defName);
            if (workToBuild < 1 || workToBuild > 10000000) throw new ArgumentOutOfRangeException("workToBuild");
            Id = id; DefName = defName; WorkToBuild = workToBuild; Operating = operating;
        }
    }

    public sealed class FacilityTargetSnapshot
    {
        public string Id { get; private set; }
        public string DefName { get; private set; }
        public int LinkLimit { get; private set; }
        public FacilityTargetSnapshot(string id, string defName, int linkLimit)
        {
            FacilityLinkThroughputAndPowerModel.CheckId(id, "id");
            FacilityLinkThroughputAndPowerModel.TargetKind(defName);
            if (linkLimit < 0 || linkLimit > 10000) throw new ArgumentOutOfRangeException("linkLimit");
            Id = id; DefName = defName; LinkLimit = linkLimit;
        }
    }

    public sealed class FacilityLinkSnapshot
    {
        public string BuildingId { get; private set; }
        public string TargetId { get; private set; }
        public decimal Distance { get; private set; }
        public FacilityLinkSnapshot(string buildingId, string targetId, decimal distance)
        {
            FacilityLinkThroughputAndPowerModel.CheckId(buildingId, "buildingId");
            FacilityLinkThroughputAndPowerModel.CheckId(targetId, "targetId");
            if (distance < 0m || distance > 100000m) throw new ArgumentOutOfRangeException("distance");
            BuildingId = buildingId; TargetId = targetId; Distance = distance;
        }
    }

    public sealed class FacilityScenarioSnapshot
    {
        public ReadOnlyCollection<string> ActiveDlcs { get; private set; }
        public ReadOnlyCollection<FacilityBuildingSnapshot> Buildings { get; private set; }
        public ReadOnlyCollection<FacilityTargetSnapshot> Targets { get; private set; }
        public ReadOnlyCollection<FacilityLinkSnapshot> Links { get; private set; }
        public int ExternalSupplyWatts { get; private set; }
        public FacilityScenarioSnapshot(IEnumerable<string> activeDlcs, IEnumerable<FacilityBuildingSnapshot> buildings,
            IEnumerable<FacilityTargetSnapshot> targets, IEnumerable<FacilityLinkSnapshot> links, int externalSupplyWatts)
        {
            if (activeDlcs == null) throw new ArgumentNullException("activeDlcs");
            if (buildings == null) throw new ArgumentNullException("buildings");
            if (targets == null) throw new ArgumentNullException("targets");
            if (links == null) throw new ArgumentNullException("links");
            if (externalSupplyWatts < 0 || externalSupplyWatts > 100000000) throw new ArgumentOutOfRangeException("externalSupplyWatts");
            List<string> ds = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in activeDlcs) { if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC."); if (!seen.Add(d)) throw new ArgumentException("Duplicate DLC."); ds.Add(d); }
            List<FacilityBuildingSnapshot> bs = new List<FacilityBuildingSnapshot>(); seen.Clear();
            foreach (FacilityBuildingSnapshot b in buildings) { if (b == null || !seen.Add(b.Id)) throw new ArgumentException("Null or duplicate building."); bs.Add(b); if (bs.Count > 10000) throw new ArgumentException("Too many buildings."); }
            HashSet<string> buildingIds = new HashSet<string>(seen, StringComparer.Ordinal);
            List<FacilityTargetSnapshot> ts = new List<FacilityTargetSnapshot>(); seen.Clear();
            foreach (FacilityTargetSnapshot t in targets) { if (t == null || !seen.Add(t.Id) || buildingIds.Contains(t.Id)) throw new ArgumentException("Null or duplicate target ID."); ts.Add(t); if (ts.Count > 10000) throw new ArgumentException("Too many targets."); }
            HashSet<string> targetIds = new HashSet<string>(seen, StringComparer.Ordinal);
            List<FacilityLinkSnapshot> ls = new List<FacilityLinkSnapshot>(); seen.Clear();
            foreach (FacilityLinkSnapshot l in links) { if (l == null || !buildingIds.Contains(l.BuildingId) || !targetIds.Contains(l.TargetId) || !seen.Add(l.BuildingId + "|" + l.TargetId)) throw new ArgumentException("Null, duplicate or dangling link."); ls.Add(l); if (ls.Count > 10000) throw new ArgumentException("Too many links."); }
            ds.Sort(StringComparer.Ordinal); bs.Sort(delegate(FacilityBuildingSnapshot a, FacilityBuildingSnapshot b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            ts.Sort(delegate(FacilityTargetSnapshot a, FacilityTargetSnapshot b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            ls.Sort(delegate(FacilityLinkSnapshot a, FacilityLinkSnapshot b) { int c = StringComparer.Ordinal.Compare(a.BuildingId, b.BuildingId); return c != 0 ? c : StringComparer.Ordinal.Compare(a.TargetId, b.TargetId); });
            ActiveDlcs = ds.AsReadOnly(); Buildings = bs.AsReadOnly(); Targets = ts.AsReadOnly(); Links = ls.AsReadOnly(); ExternalSupplyWatts = externalSupplyWatts;
        }
    }

    public sealed class FacilityTargetResult
    {
        public string TargetId { get; private set; }
        public int LinkCount { get; private set; }
        // Nominal sum of compatible in-range operating links, even when a limit or power check fails.
        public decimal Offset { get; private set; }
        public bool WithinLimit { get; private set; }
        internal FacilityTargetResult(string id, int count, decimal offset, bool within) { TargetId = id; LinkCount = count; Offset = offset; WithinLimit = within; }
    }
    public sealed class FacilityEvaluation
    {
        public int GeneratedWatts { get; private set; }
        public int ConsumedWatts { get; private set; }
        public int NetWatts { get; private set; }
        public long TotalWorkToBuild { get; private set; }
        public ReadOnlyCollection<string> Issues { get; private set; }
        public ReadOnlyCollection<FacilityTargetResult> Targets { get; private set; }
        public bool Valid { get { return Issues.Count == 0; } }
        internal FacilityEvaluation(int generated, int consumed, int external, long work, List<string> issues, List<FacilityTargetResult> targets)
        { GeneratedWatts = generated; ConsumedWatts = consumed; NetWatts = checked(external + generated - consumed); TotalWorkToBuild = work; Issues = issues.AsReadOnly(); Targets = targets.AsReadOnly(); }
    }

    public static class FacilityLinkThroughputAndPowerModel
    {
        internal sealed class Spec
        {
            internal readonly string Name, Kind; internal readonly int Work, Watts, MaxDistance; internal readonly decimal Offset;
            internal Spec(string name, string kind, int work, int watts, int distance, decimal offset) { Name = "INH_Arch_" + name; Kind = kind; Work = work; Watts = watts; MaxDistance = distance; Offset = offset; }
        }
        // Work values derive from the standard catalogue's WorkToMake and staged WorkToBuild fallback.
        private static readonly Spec[] Specs = new Spec[] {
            new Spec("StarmoundSteleWall", "", 500, 0, 0, 0m), new Spec("StarmoundArchive", "Research", 1040, 0, 7, .12m), new Spec("StarmoundRepairBench", "Work", 1580, 0, 5, .10m), new Spec("StarmoundAnchorLamp", "", 620, 25, 0, 0m),
            new Spec("IrontreeGreenhouse", "", 500, 220, 0, 0m), new Spec("IrontreeFence", "", 1040, 0, 0, 0m), new Spec("IrontreeBed", "Medical", 1580, 0, 4, .06m), new Spec("IrontreeVat", "Work", 620, 0, 5, .08m),
            new Spec("ForgeFurnace", "", 500, 0, 0, 0m), new Spec("ForgeShieldWall", "", 1040, 0, 0, 0m), new Spec("ForgeAnvil", "Work", 1580, 0, 5, .10m), new Spec("ForgeGenerator", "", 620, -850, 0, 0m),
            new Spec("WhitecrownWatchtower", "", 500, 0, 0, 0m), new Spec("WhitecrownTable", "", 1040, 0, 0, 0m), new Spec("WhitecrownRack", "Work", 1580, 0, 5, .08m), new Spec("WhitecrownFloor", "", 620, 0, 0, 0m),
            new Spec("TideringPurifier", "Medical", 500, 85, 6, .05m), new Spec("TideringSeawall", "", 1040, 0, 0, 0m), new Spec("TideringBasin", "", 1580, 0, 0, 0m), new Spec("TideringRack", "Work", 620, 0, 5, .08m),
            new Spec("SkymarkTower", "Research", 500, 0, 8, .10m), new Spec("SkymarkSignal", "", 1040, 0, 0, 0m), new Spec("SkymarkFrame", "", 1580, 0, 0, 0m), new Spec("SkymarkBench", "Work", 620, 0, 5, .10m)
        };
        internal static void CheckId(string id, string parameter)
        {
            if (id == null) throw new ArgumentNullException(parameter);
            if (id.Length == 0 || id.Length > 128) throw new ArgumentException("Invalid ID.", parameter);
            foreach (char c in id) if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid ID.", parameter);
        }
        internal static Spec GetSpec(string name) { if (name == null) throw new ArgumentNullException("name"); foreach (Spec s in Specs) if (s.Name == name) return s; throw new ArgumentException("Unknown culture building.", "name"); }
        internal static string TargetKind(string name)
        {
            if (name == null) throw new ArgumentNullException("name");
            switch (name) { case "SimpleResearchBench": case "HiTechResearchBench": return "Research"; case "TableMachining": case "ElectricSmithy": case "FueledSmithy": case "HandTailoringBench": case "ElectricTailoringBench": return "Work"; case "HospitalBed": case "Bed": return "Medical"; default: throw new ArgumentException("Unknown target.", "name"); }
        }
        public static int ExpectedWorkToBuild(string defName) { return GetSpec(defName).Work; }
        public static FacilityEvaluation Evaluate(FacilityScenarioSnapshot scenario)
        {
            if (scenario == null) throw new ArgumentNullException("scenario");
            Dictionary<string, FacilityBuildingSnapshot> buildings = new Dictionary<string, FacilityBuildingSnapshot>(StringComparer.Ordinal);
            Dictionary<string, FacilityTargetSnapshot> targets = new Dictionary<string, FacilityTargetSnapshot>(StringComparer.Ordinal);
            Dictionary<string, int> perBuilding = new Dictionary<string, int>(StringComparer.Ordinal), perTarget = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, decimal> offsets = new Dictionary<string, decimal>(StringComparer.Ordinal);
            List<string> issues = new List<string>(); List<FacilityTargetResult> results = new List<FacilityTargetResult>(); int generation = 0, consumption = 0; long work = 0;
            foreach (FacilityBuildingSnapshot b in scenario.Buildings) { Spec s = GetSpec(b.DefName); buildings.Add(b.Id, b); perBuilding.Add(b.Id, 0); work += b.WorkToBuild; if (b.WorkToBuild != s.Work) issues.Add("WorkToBuild mismatch: " + b.Id); if (b.Operating) { if (s.Watts < 0) generation += -s.Watts; else consumption += s.Watts; } }
            foreach (FacilityTargetSnapshot t in scenario.Targets) { targets.Add(t.Id, t); perTarget.Add(t.Id, 0); offsets.Add(t.Id, 0m); }
            foreach (FacilityLinkSnapshot l in scenario.Links) {
                FacilityBuildingSnapshot b = buildings[l.BuildingId]; FacilityTargetSnapshot t = targets[l.TargetId]; Spec s = GetSpec(b.DefName);
                perBuilding[b.Id]++; perTarget[t.Id]++;
                if (s.Kind.Length == 0 || s.Kind != TargetKind(t.DefName)) issues.Add("Incompatible link: " + b.Id + " -> " + t.Id);
                else if (l.Distance > s.MaxDistance) issues.Add("Distance exceeded: " + b.Id + " -> " + t.Id);
                else if (b.Operating) offsets[t.Id] += s.Offset;
            }
            foreach (FacilityBuildingSnapshot b in scenario.Buildings) if (perBuilding[b.Id] > 1) issues.Add("Facility maxSimultaneous exceeded: " + b.Id);
            foreach (FacilityTargetSnapshot t in scenario.Targets) { bool within = perTarget[t.Id] <= t.LinkLimit; if (!within) issues.Add("Target link limit exceeded: " + t.Id); results.Add(new FacilityTargetResult(t.Id, perTarget[t.Id], offsets[t.Id], within)); }
            if ((long)scenario.ExternalSupplyWatts + generation < consumption) issues.Add("Power deficit.");
            return new FacilityEvaluation(generation, consumption, scenario.ExternalSupplyWatts, work, issues, results);
        }
        // The digest covers the UTF-8 canonical XML with no digest attribute; it detects
        // accidental or untrusted modifications but is not a keyed authentication tag.
        public static string Digest(FacilityScenarioSnapshot scenario)
        {
            if (scenario == null) throw new ArgumentNullException("scenario");
            byte[] data = Encoding.UTF8.GetBytes(WriteXml(scenario, null));
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(data); StringBuilder hex = new StringBuilder(64); foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return hex.ToString(); }
        }
        public static string Serialize(FacilityScenarioSnapshot scenario)
        {
            if (scenario == null) throw new ArgumentNullException("scenario");
            return WriteXml(scenario, Digest(scenario));
        }
        private static string Number(decimal value) { return value.ToString("0.############################", CultureInfo.InvariantCulture); }
        private static string WriteXml(FacilityScenarioSnapshot scenario, string digest)
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(output, settings)) {
                w.WriteStartElement("facilityScenario"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("externalSupplyWatts", XmlConvert.ToString(scenario.ExternalSupplyWatts)); if (digest != null) w.WriteAttributeString("sha256", digest);
                w.WriteStartElement("dlcs"); foreach (string d in scenario.ActiveDlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("buildings"); foreach (FacilityBuildingSnapshot b in scenario.Buildings) { w.WriteStartElement("building"); w.WriteAttributeString("id", b.Id); w.WriteAttributeString("def", b.DefName); w.WriteAttributeString("work", XmlConvert.ToString(b.WorkToBuild)); w.WriteAttributeString("operating", XmlConvert.ToString(b.Operating)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("targets"); foreach (FacilityTargetSnapshot t in scenario.Targets) { w.WriteStartElement("target"); w.WriteAttributeString("id", t.Id); w.WriteAttributeString("def", t.DefName); w.WriteAttributeString("limit", XmlConvert.ToString(t.LinkLimit)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("links"); foreach (FacilityLinkSnapshot l in scenario.Links) { w.WriteStartElement("link"); w.WriteAttributeString("building", l.BuildingId); w.WriteAttributeString("target", l.TargetId); w.WriteAttributeString("distance", Number(l.Distance)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return output.ToString();
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new XmlException("Invalid attributes or namespace.");
            foreach (string name in names) if (!element.HasAttribute(name) || element.GetAttributeNode(name).NamespaceURI.Length != 0) throw new XmlException("Missing attribute: " + name);
        }
        private static List<XmlElement> Children(XmlElement parent, string expected)
        {
            List<XmlElement> list = new List<XmlElement>();
            foreach (XmlNode node in parent.ChildNodes) { XmlElement child = node as XmlElement; if (child == null || child.Name != expected || child.NamespaceURI.Length != 0) throw new XmlException("Unexpected content in " + parent.Name); list.Add(child); }
            return list;
        }
        private static void Empty(XmlElement element) { if (element.HasChildNodes) throw new XmlException("Expected empty element."); }
        public static FacilityScenarioSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 10000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.IgnoreWhitespace = true; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            foreach (XmlNode n in doc.ChildNodes) if (n.NodeType != XmlNodeType.XmlDeclaration && n.NodeType != XmlNodeType.Element) throw new XmlException("Unexpected document content.");
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "facilityScenario") throw new XmlException("Invalid root.");
            Attributes(root, "version", "externalSupplyWatts", "sha256"); if (root.GetAttribute("version") != "1") throw new XmlException("Unsupported version.");
            List<XmlElement> sections = new List<XmlElement>(); foreach (XmlNode n in root.ChildNodes) { XmlElement e = n as XmlElement; if (e == null) throw new XmlException("Invalid section."); sections.Add(e); }
            string[] sectionNames = new string[] { "dlcs", "buildings", "targets", "links" }; if (sections.Count != sectionNames.Length) throw new XmlException("Invalid section count.");
            for (int i = 0; i < sections.Count; i++) { if (sections[i].Name != sectionNames[i]) throw new XmlException("Invalid section order."); Attributes(sections[i]); }
            List<string> dlcs = new List<string>(); List<FacilityBuildingSnapshot> buildings = new List<FacilityBuildingSnapshot>(); List<FacilityTargetSnapshot> targets = new List<FacilityTargetSnapshot>(); List<FacilityLinkSnapshot> links = new List<FacilityLinkSnapshot>();
            foreach (XmlElement e in Children(sections[0], "dlc")) { Attributes(e, "name"); Empty(e); dlcs.Add(e.GetAttribute("name")); }
            foreach (XmlElement e in Children(sections[1], "building")) { Attributes(e, "id", "def", "work", "operating"); Empty(e); buildings.Add(new FacilityBuildingSnapshot(e.GetAttribute("id"), e.GetAttribute("def"), XmlConvert.ToInt32(e.GetAttribute("work")), XmlConvert.ToBoolean(e.GetAttribute("operating")))); }
            foreach (XmlElement e in Children(sections[2], "target")) { Attributes(e, "id", "def", "limit"); Empty(e); targets.Add(new FacilityTargetSnapshot(e.GetAttribute("id"), e.GetAttribute("def"), XmlConvert.ToInt32(e.GetAttribute("limit")))); }
            foreach (XmlElement e in Children(sections[3], "link")) { Attributes(e, "building", "target", "distance"); Empty(e); links.Add(new FacilityLinkSnapshot(e.GetAttribute("building"), e.GetAttribute("target"), XmlConvert.ToDecimal(e.GetAttribute("distance")))); }
            FacilityScenarioSnapshot result = new FacilityScenarioSnapshot(dlcs, buildings, targets, links, XmlConvert.ToInt32(root.GetAttribute("externalSupplyWatts")));
            if (!String.Equals(root.GetAttribute("sha256"), Digest(result), StringComparison.Ordinal)) throw new XmlException("SHA-256 mismatch.");
            return result;
        }
    }
}
