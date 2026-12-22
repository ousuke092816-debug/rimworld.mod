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
    public sealed class EquilibriumNation
    {
        public string Name { get; private set; }
        public int Cities { get; private set; }
        public EquilibriumNation(string name, int cities)
        {
            SixNationDynamicPeaceWarEquilibriumModel.CheckNation(name);
            if (cities < 3 || cities > 5) throw new ArgumentOutOfRangeException("cities");
            Name = name; Cities = cities;
        }
    }

    public sealed class EquilibriumPair
    {
        public string First { get; private set; }
        public string Second { get; private set; }
        public int AllianceStart { get; private set; }
        public int AllianceEnd { get; private set; }
        public bool AtWar { get; private set; }
        public EquilibriumPair(string first, string second, int allianceStart, int allianceEnd, bool atWar)
        {
            SixNationDynamicPeaceWarEquilibriumModel.CheckNation(first);
            SixNationDynamicPeaceWarEquilibriumModel.CheckNation(second);
            if (first == second) throw new ArgumentException("A pair needs distinct nations.");
            if (allianceStart == -1 && allianceEnd == -1) { }
            else if (allianceStart < 0 || (long)allianceEnd - allianceStart < 45 || (long)allianceEnd - allianceStart > 75 || allianceEnd > Int32.MaxValue - 30)
                throw new ArgumentOutOfRangeException("allianceEnd");
            if (StringComparer.Ordinal.Compare(first, second) > 0) { string t = first; first = second; second = t; }
            First = first; Second = second; AllianceStart = allianceStart; AllianceEnd = allianceEnd; AtWar = atWar;
        }
        public bool IsAllied(int day) { return AllianceStart >= 0 && day >= AllianceStart && day < AllianceEnd; }
        public bool IsProtected(int day) { return AllianceStart >= 0 && day >= AllianceStart && day < AllianceEnd + 30; }
    }

    public sealed class SixNationDynamicPeaceWarEquilibriumModel
    {
        private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Supported = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<EquilibriumNation> nations;
        private readonly ReadOnlyCollection<EquilibriumPair> pairs;
        private readonly ReadOnlyCollection<string> dlcs;
        public int Day { get; private set; }
        public IList<EquilibriumNation> Nations { get { return nations; } }
        public IList<EquilibriumPair> Pairs { get { return pairs; } }
        public IList<string> Dlcs { get { return dlcs; } }
        internal static void CheckNation(string name)
        {
            if (name == null) throw new ArgumentNullException("name");
            if (Array.IndexOf(Names, name) < 0) throw new ArgumentException("Unknown nation.", "name");
        }
        public SixNationDynamicPeaceWarEquilibriumModel(int day, IEnumerable<EquilibriumNation> nations, IEnumerable<EquilibriumPair> pairs, IEnumerable<string> dlcs)
        {
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (nations == null) throw new ArgumentNullException("nations");
            if (pairs == null) throw new ArgumentNullException("pairs");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<EquilibriumNation> ns = new List<EquilibriumNation>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (EquilibriumNation n in nations) { if (n == null) throw new ArgumentException("Null nation."); if (!seen.Add(n.Name)) throw new ArgumentException("Duplicate nation."); ns.Add(n); }
            if (ns.Count != 6) throw new ArgumentException("Exactly six nations are required.");
            ns.Sort(delegate(EquilibriumNation a, EquilibriumNation b) { return StringComparer.Ordinal.Compare(a.Name, b.Name); });
            List<EquilibriumPair> ps = new List<EquilibriumPair>(); seen.Clear(); int wars = 0;
            foreach (EquilibriumPair p in pairs)
            {
                if (p == null) throw new ArgumentException("Null pair.");
                if (!seen.Add(p.First + "|" + p.Second)) throw new ArgumentException("Duplicate pair.");
                if (p.AllianceStart > day) throw new ArgumentException("Future alliance.");
                if (p.AtWar) { wars++; if (p.IsProtected(day)) throw new ArgumentException("War during alliance or truce."); }
                ps.Add(p);
            }
            if (wars > 2) throw new ArgumentException("At most two wars are allowed.");
            ps.Sort(delegate(EquilibriumPair a, EquilibriumPair b) { int c = StringComparer.Ordinal.Compare(a.First, b.First); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Second, b.Second); });
            List<string> ds = new List<string>(); seen.Clear();
            foreach (string d in dlcs) { if (d == null) throw new ArgumentException("Null DLC."); if (Array.IndexOf(Supported, d) < 0) throw new ArgumentException("Unsupported DLC."); if (!seen.Add(d)) throw new ArgumentException("Duplicate DLC."); ds.Add(d); }
            ds.Sort(StringComparer.Ordinal);
            Day = day; this.nations = ns.AsReadOnly(); this.pairs = ps.AsReadOnly(); this.dlcs = ds.AsReadOnly();
        }
        private EquilibriumPair Find(string first, string second)
        {
            CheckNation(first); CheckNation(second); if (first == second) throw new ArgumentException("A pair needs distinct nations.");
            foreach (EquilibriumPair p in pairs) if ((p.First == first && p.Second == second) || (p.First == second && p.Second == first)) return p;
            return new EquilibriumPair(first, second, -1, -1, false);
        }
        private SixNationDynamicPeaceWarEquilibriumModel Replace(EquilibriumPair replacement)
        {
            List<EquilibriumPair> ps = new List<EquilibriumPair>();
            foreach (EquilibriumPair p in pairs) if (p.First != replacement.First || p.Second != replacement.Second) ps.Add(p);
            ps.Add(replacement); return new SixNationDynamicPeaceWarEquilibriumModel(Day, nations, ps, dlcs);
        }
        public SixNationDynamicPeaceWarEquilibriumModel AdvanceTo(int day)
        { if (day < Day) throw new ArgumentOutOfRangeException("day"); return new SixNationDynamicPeaceWarEquilibriumModel(day, nations, pairs, dlcs); }
        public SixNationDynamicPeaceWarEquilibriumModel FormAlliance(string first, string second, int duration)
        {
            if (duration < 45 || duration > 75 || Day > Int32.MaxValue - duration - 30) throw new ArgumentOutOfRangeException("duration");
            EquilibriumPair p = Find(first, second); if (p.AtWar || p.IsAllied(Day)) throw new InvalidOperationException("Pair is at war or already allied.");
            return Replace(new EquilibriumPair(first, second, Day, Day + duration, false));
        }
        public SixNationDynamicPeaceWarEquilibriumModel SetWar(string first, string second, bool atWar)
        {
            EquilibriumPair p = Find(first, second); if (atWar && p.IsProtected(Day)) throw new InvalidOperationException("Pair is protected.");
            return Replace(new EquilibriumPair(first, second, p.AllianceStart, p.AllianceEnd, atWar));
        }
        public SixNationDynamicPeaceWarEquilibriumModel TransferCity(string from, string to)
        {
            CheckNation(from); CheckNation(to); if (from == to) throw new ArgumentException("Nations must differ.");
            List<EquilibriumNation> ns = new List<EquilibriumNation>();
            foreach (EquilibriumNation n in nations) ns.Add(new EquilibriumNation(n.Name, n.Cities + (n.Name == from ? -1 : (n.Name == to ? 1 : 0))));
            return new SixNationDynamicPeaceWarEquilibriumModel(Day, ns, pairs, dlcs);
        }
        public string ToXml()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("equilibrium"); w.WriteAttributeString("day", Day.ToString(CultureInfo.InvariantCulture));
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (EquilibriumNation n in nations) { w.WriteStartElement("nation"); w.WriteAttributeString("name", n.Name); w.WriteAttributeString("cities", n.Cities.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                foreach (EquilibriumPair p in pairs) { w.WriteStartElement("pair"); w.WriteAttributeString("first", p.First); w.WriteAttributeString("second", p.Second); w.WriteAttributeString("start", p.AllianceStart.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("end", p.AllianceEnd.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("war", p.AtWar ? "true" : "false"); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ToXml())); StringBuilder b = new StringBuilder(); foreach (byte v in hash) b.Append(v.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
            if (e.NamespaceURI.Length != 0) throw new FormatException("Unexpected namespace.");
        }
        private static int Number(string value) { int n; if (!Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid integer."); return n; }
        public static SixNationDynamicPeaceWarEquilibriumModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "equilibrium") throw new FormatException("Invalid root."); Attributes(root, "day");
            List<EquilibriumNation> ns = new List<EquilibriumNation>(); List<EquilibriumPair> ps = new List<EquilibriumPair>(); List<string> ds = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement e = node as XmlElement; if (e == null || e.HasChildNodes) throw new FormatException("Invalid element.");
                if (e.Name == "dlc") { Attributes(e, "name"); ds.Add(e.GetAttribute("name")); }
                else if (e.Name == "nation") { Attributes(e, "name", "cities"); ns.Add(new EquilibriumNation(e.GetAttribute("name"), Number(e.GetAttribute("cities")))); }
                else if (e.Name == "pair") { Attributes(e, "first", "second", "start", "end", "war"); string war = e.GetAttribute("war"); if (war != "true" && war != "false") throw new FormatException("Invalid war flag."); ps.Add(new EquilibriumPair(e.GetAttribute("first"), e.GetAttribute("second"), Number(e.GetAttribute("start")), Number(e.GetAttribute("end")), war == "true")); }
                else throw new FormatException("Unknown element.");
            }
            return new SixNationDynamicPeaceWarEquilibriumModel(Number(root.GetAttribute("day")), ns, ps, ds);
        }
    }
}
