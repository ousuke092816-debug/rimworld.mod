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
    // Caller supplied planning data; no native spawning or balance policy is implied.
    public sealed class PrologueResource
    {
        public string Id { get; private set; }
        public int Quantity { get; private set; }
        public PrologueResource(string id, int quantity)
        {
            Id = EightScenarioPrologueStateBuilderModel.Identifier(id);
            if (quantity < 1 || quantity > 1000000) throw new ArgumentOutOfRangeException("quantity");
            Quantity = quantity;
        }
    }
    public sealed class PrologueRelation
    {
        public string Nation { get; private set; }
        public int Value { get; private set; }
        public PrologueRelation(string nation, int value)
        {
            Nation = EightScenarioPrologueStateBuilderModel.Nation(nation);
            if (value < -100 || value > 100) throw new ArgumentOutOfRangeException("value");
            Value = value;
        }
    }
    public sealed class PrologueCity
    {
        public string Nation { get; private set; }
        public int Tier { get; private set; }
        public int Tile { get; private set; }
        public PrologueCity(string nation, int tier, int tile)
        {
            Nation = EightScenarioPrologueStateBuilderModel.Nation(nation);
            if (tier < 1 || tier > 4) throw new ArgumentOutOfRangeException("tier");
            if (tile < 0) throw new ArgumentOutOfRangeException("tile");
            Tier = tier; Tile = tile;
        }
    }
    public sealed class PrologueSnapshot
    {
        public string Scenario { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get; private set; }
        public ReadOnlyCollection<PrologueResource> Resources { get; private set; }
        public ReadOnlyCollection<PrologueRelation> Relations { get; private set; }
        public ReadOnlyCollection<PrologueCity> Cities { get; private set; }
        public bool LiraEligible { get; private set; }
        public bool LiraAlreadyIntroduced { get; private set; }
        public bool IntroduceLira { get { return LiraEligible && !LiraAlreadyIntroduced; } }
        public PrologueSnapshot(string scenario, IEnumerable<string> dlcs, IEnumerable<PrologueResource> resources,
            IEnumerable<PrologueRelation> relations, IEnumerable<PrologueCity> cities, bool liraEligible, bool liraAlreadyIntroduced)
        {
            Scenario = EightScenarioPrologueStateBuilderModel.Scenario(scenario);
            if (dlcs == null || resources == null || relations == null || cities == null) throw new ArgumentNullException("collections");
            List<string> ds = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string d in dlcs) { EightScenarioPrologueStateBuilderModel.Dlc(d); if (!seen.Add(d)) throw new ArgumentException("Duplicate DLC."); ds.Add(d); }
            ds.Sort(StringComparer.Ordinal); Dlcs = ds.AsReadOnly();
            List<PrologueResource> rs = new List<PrologueResource>(); seen.Clear();
            foreach (PrologueResource r in resources) { if (r == null || !seen.Add(r.Id)) throw new ArgumentException("Null or duplicate resource."); rs.Add(r); if (rs.Count > 1000) throw new ArgumentException("Too many resources."); }
            if (rs.Count == 0) throw new ArgumentException("Resources required.");
            rs.Sort(delegate(PrologueResource a, PrologueResource b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); }); Resources = rs.AsReadOnly();
            List<PrologueRelation> rel = new List<PrologueRelation>(); seen.Clear();
            foreach (PrologueRelation r in relations) { if (r == null || !seen.Add(r.Nation)) throw new ArgumentException("Null or duplicate relation."); rel.Add(r); }
            if (rel.Count != 6) throw new ArgumentException("Six relations required.");
            rel.Sort(delegate(PrologueRelation a, PrologueRelation b) { return StringComparer.Ordinal.Compare(a.Nation, b.Nation); }); Relations = rel.AsReadOnly();
            List<PrologueCity> cs = new List<PrologueCity>(); seen.Clear(); HashSet<int> tiles = new HashSet<int>();
            foreach (PrologueCity c in cities) { if (c == null || !seen.Add(c.Nation + ":" + c.Tier.ToString(CultureInfo.InvariantCulture)) || !tiles.Add(c.Tile)) throw new ArgumentException("Null or duplicate city or tile."); cs.Add(c); }
            if (cs.Count != 24) throw new ArgumentException("Twenty-four cities required.");
            cs.Sort(delegate(PrologueCity a, PrologueCity b) { int n = StringComparer.Ordinal.Compare(a.Nation, b.Nation); return n != 0 ? n : a.Tier.CompareTo(b.Tier); }); Cities = cs.AsReadOnly();
            LiraEligible = liraEligible; LiraAlreadyIntroduced = liraAlreadyIntroduced;
        }
    }
    public static class EightScenarioPrologueStateBuilderModel
    {
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        internal static string Identifier(string s)
        {
            if (s == null) throw new ArgumentNullException("id");
            if (s.Length == 0 || s.Length > 128) throw new ArgumentException("Invalid identifier.");
            foreach (char c in s) if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid identifier.");
            return s;
        }
        internal static string Nation(string s) { if (s == null) throw new ArgumentNullException("nation"); if (Array.IndexOf(Nations, s) < 0) throw new ArgumentException("Unknown nation."); return s; }
        internal static string Scenario(string s) { if (s == null) throw new ArgumentNullException("scenario"); if (Array.IndexOf(Nations, s) < 0 && s != "SixCultureMixed" && s != "FrontierTradingParty") throw new ArgumentException("Unknown scenario."); return s; }
        internal static void Dlc(string s) { if (s == null) throw new ArgumentNullException("dlc"); if (Array.IndexOf(Dlcs, s) < 0) throw new ArgumentException("Unsupported DLC."); }
        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(PrologueSnapshot s)
        {
            if (s == null) throw new ArgumentNullException("snapshot");
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None }))
            {
                w.WriteStartElement("prologue"); w.WriteAttributeString("scenario", s.Scenario); w.WriteAttributeString("eligible", XmlConvert.ToString(s.LiraEligible)); w.WriteAttributeString("introduced", XmlConvert.ToString(s.LiraAlreadyIntroduced));
                w.WriteStartElement("dlcs"); foreach (string d in s.Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("id", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("resources"); foreach (PrologueResource r in s.Resources) { w.WriteStartElement("resource"); w.WriteAttributeString("id", r.Id); w.WriteAttributeString("quantity", Number(r.Quantity)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("relations"); foreach (PrologueRelation r in s.Relations) { w.WriteStartElement("relation"); w.WriteAttributeString("nation", r.Nation); w.WriteAttributeString("value", Number(r.Value)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("cities"); foreach (PrologueCity c in s.Cities) { w.WriteStartElement("city"); w.WriteAttributeString("nation", c.Nation); w.WriteAttributeString("tier", Number(c.Tier)); w.WriteAttributeString("tile", Number(c.Tile)); w.WriteEndElement(); } w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(PrologueSnapshot snapshot)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Payload(snapshot));
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(bytes); StringBuilder b = new StringBuilder(64); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public static string Serialize(PrologueSnapshot snapshot) { return "<state sha256=\"" + Digest(snapshot) + "\">" + Payload(snapshot) + "</state>"; }
        public static PrologueSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 1000000) throw new ArgumentException("Invalid XML length.");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1000000 })) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "state" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid state.");
            XmlElement p = (XmlElement)root.FirstChild;
            List<string> ds = new List<string>(); List<PrologueResource> rs = new List<PrologueResource>(); List<PrologueRelation> rel = new List<PrologueRelation>(); List<PrologueCity> cs = new List<PrologueCity>();
            if (p.Name != "prologue" || p.ChildNodes.Count != 4) throw new FormatException("Invalid prologue.");
            XmlElement d = p.ChildNodes[0] as XmlElement, rsrc = p.ChildNodes[1] as XmlElement, relations = p.ChildNodes[2] as XmlElement, cities = p.ChildNodes[3] as XmlElement;
            if (d == null || rsrc == null || relations == null || cities == null || d.Name != "dlcs" || rsrc.Name != "resources" || relations.Name != "relations" || cities.Name != "cities") throw new FormatException("Invalid sections.");
            foreach (XmlNode n in d.ChildNodes) { XmlElement e = n as XmlElement; if (e == null || e.Name != "dlc") throw new FormatException(); ds.Add(e.GetAttribute("id")); }
            foreach (XmlNode n in rsrc.ChildNodes) { XmlElement e = n as XmlElement; if (e == null || e.Name != "resource") throw new FormatException(); rs.Add(new PrologueResource(e.GetAttribute("id"), XmlConvert.ToInt32(e.GetAttribute("quantity")))); }
            foreach (XmlNode n in relations.ChildNodes) { XmlElement e = n as XmlElement; if (e == null || e.Name != "relation") throw new FormatException(); rel.Add(new PrologueRelation(e.GetAttribute("nation"), XmlConvert.ToInt32(e.GetAttribute("value")))); }
            foreach (XmlNode n in cities.ChildNodes) { XmlElement e = n as XmlElement; if (e == null || e.Name != "city") throw new FormatException(); cs.Add(new PrologueCity(e.GetAttribute("nation"), XmlConvert.ToInt32(e.GetAttribute("tier")), XmlConvert.ToInt32(e.GetAttribute("tile")))); }
            PrologueSnapshot result = new PrologueSnapshot(p.GetAttribute("scenario"), ds, rs, rel, cs, XmlConvert.ToBoolean(p.GetAttribute("eligible")), XmlConvert.ToBoolean(p.GetAttribute("introduced")));
            if (!String.Equals(xml, Serialize(result), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return result;
        }
    }
}
