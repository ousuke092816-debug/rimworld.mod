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
    // Scores are an explicit simulation policy: goodwill (-100..100), plus
    // 20 per relevant treaty and a proposal preference (-100..100).
    public sealed class GrandCouncilMember
    {
        public string Nation { get; private set; }
        public int Goodwill { get; private set; }
        public int Treaties { get; private set; }
        public int Preference { get; private set; }
        public int Score { get { return Goodwill + Treaties * 20 + Preference; } }
        public bool Supports { get { return Score >= 0; } }
        public GrandCouncilMember(string nation, int goodwill, int treaties, int preference)
        {
            SixNationGrandCouncilVotingSimulationModel.CheckNation(nation);
            if (goodwill < -100 || goodwill > 100) throw new ArgumentOutOfRangeException("goodwill");
            if (treaties < 0 || treaties > 3) throw new ArgumentOutOfRangeException("treaties");
            if (preference < -100 || preference > 100) throw new ArgumentOutOfRangeException("preference");
            Nation = nation; Goodwill = goodwill; Treaties = treaties; Preference = preference;
        }
    }
    public sealed class SixNationGrandCouncilVotingSimulationModel
    {
        public const int SchemaVersion = 9;
        private static readonly string[] NationIds = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Decrees = { "trade_charter", "swarm_containment", "heritage_charter", "frontier_relief" };
        private static readonly string[] DlcIds = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<GrandCouncilMember> members;
        private readonly ReadOnlyCollection<string> dlcs;
        public string Decree { get; private set; }
        public IList<GrandCouncilMember> Members { get { return members; } }
        public IList<string> Dlcs { get { return dlcs; } }
        public int YesCount { get { int n = 0; foreach (GrandCouncilMember m in members) if (m.Supports) n++; return n; } }
        public bool Passed { get { return YesCount >= 4; } }
        // On rejection, a narrower proposal adds 20 to each member's score;
        // it is adopted only if four members support that proposal.
        public bool CompromiseProposed { get { return !Passed; } }
        public int CompromiseYesCount { get { if (Passed) return 0; int n = 0; foreach (GrandCouncilMember m in members) if (m.Score + 20 >= 0) n++; return n; } }
        public bool CompromisePassed { get { return CompromiseProposed && CompromiseYesCount >= 4; } }
        internal static void CheckNation(string nation) { if (nation == null) throw new ArgumentNullException("nation"); if (Array.IndexOf(NationIds, nation) < 0) throw new ArgumentException("Unknown nation", "nation"); }
        public SixNationGrandCouncilVotingSimulationModel(string decree, IEnumerable<GrandCouncilMember> votes, IEnumerable<string> enabledDlcs)
        {
            if (decree == null) throw new ArgumentNullException("decree");
            if (Array.IndexOf(Decrees, decree) < 0) throw new ArgumentException("Unknown decree", "decree");
            if (votes == null) throw new ArgumentNullException("votes");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            Dictionary<string, GrandCouncilMember> map = new Dictionary<string, GrandCouncilMember>(StringComparer.Ordinal);
            foreach (GrandCouncilMember m in votes) { if (m == null || map.ContainsKey(m.Nation)) throw new ArgumentException("Null or duplicate member", "votes"); map.Add(m.Nation, m); }
            if (map.Count != 6) throw new ArgumentException("Six members required", "votes");
            List<GrandCouncilMember> ordered = new List<GrandCouncilMember>(); foreach (string id in NationIds) ordered.Add(map[id]);
            HashSet<string> dlcSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in enabledDlcs) { if (id == null || Array.IndexOf(DlcIds, id) < 0 || !dlcSet.Add(id)) throw new ArgumentException("Unknown or duplicate DLC", "enabledDlcs"); }
            List<string> orderedDlcs = new List<string>(); foreach (string id in DlcIds) if (dlcSet.Contains(id)) orderedDlcs.Add(id);
            Decree = decree; members = ordered.AsReadOnly(); dlcs = orderedDlcs.AsReadOnly();
        }
        private string Payload()
        {
            StringBuilder s = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(s, settings))
            {
                w.WriteStartElement("council"); w.WriteAttributeString("schema", "9"); w.WriteAttributeString("decree", Decree);
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("id", d); w.WriteEndElement(); }
                foreach (GrandCouncilMember m in members) { w.WriteStartElement("member"); w.WriteAttributeString("nation", m.Nation); w.WriteAttributeString("goodwill", m.Goodwill.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("treaties", m.Treaties.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("preference", m.Preference.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return s.ToString();
        }
        private static string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text)); StringBuilder s = new StringBuilder(64); foreach (byte b in bytes) s.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return s.ToString(); }
        }
        public string Digest { get { return Hash(Payload()); } }
        public string ToXml()
        {
            StringBuilder s = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(s, settings)) { w.WriteStartElement("snapshot"); w.WriteAttributeString("digest", Digest); w.WriteRaw(Payload()); w.WriteEndElement(); }
            return s.ToString();
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.NamespaceURI.Length != 0 || e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes");
            foreach (string n in names) if (!e.HasAttribute(n)) throw new FormatException("Missing attribute");
            foreach (XmlAttribute a in e.Attributes) if (a.NamespaceURI.Length != 0 || Array.IndexOf(names, a.Name) < 0) throw new FormatException("Unknown attribute");
        }
        private static int Integer(string s) { int n; if (!Int32.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || n.ToString(CultureInfo.InvariantCulture) != s) throw new FormatException("Invalid integer"); return n; }
        private static void Empty(XmlElement e) { if (e.HasChildNodes) throw new FormatException("Unexpected content"); }
        public static SixNationGrandCouncilVotingSimulationModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "snapshot") throw new FormatException("Invalid root"); Attributes(root, "digest");
            if (doc.ChildNodes.Count != 1 || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Unexpected content");
            XmlElement state = (XmlElement)root.FirstChild; if (state.Name != "council") throw new FormatException("Invalid state"); Attributes(state, "schema", "decree"); if (state.GetAttribute("schema") != "9") throw new FormatException("Invalid schema");
            List<string> dlcs = new List<string>(); List<GrandCouncilMember> members = new List<GrandCouncilMember>();
            foreach (XmlNode node in state.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Unexpected content");
                if (e.Name == "dlc") { Attributes(e, "id"); Empty(e); dlcs.Add(e.GetAttribute("id")); }
                else if (e.Name == "member") { Attributes(e, "nation", "goodwill", "treaties", "preference"); Empty(e); members.Add(new GrandCouncilMember(e.GetAttribute("nation"), Integer(e.GetAttribute("goodwill")), Integer(e.GetAttribute("treaties")), Integer(e.GetAttribute("preference")))); }
                else throw new FormatException("Unknown element");
            }
            SixNationGrandCouncilVotingSimulationModel result = new SixNationGrandCouncilVotingSimulationModel(state.GetAttribute("decree"), members, dlcs);
            if (!String.Equals(root.GetAttribute("digest"), result.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch");
            return result;
        }
    }
}
