using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    // Six caller-defined pillars avoid inventing victory thresholds or ending rules.
    public sealed class HomeOnThisWorldPillar
    {
        public string Id { get; private set; }
        public int Progress { get; private set; }
        public int Target { get; private set; }
        public bool Complete { get { return Progress >= Target; } }
        public HomeOnThisWorldPillar(string id, int progress, int target)
        {
            HomeOnThisWorldVictoryMilestoneModel.CheckText(id, "id");
            if (target <= 0) throw new ArgumentOutOfRangeException("target");
            if (progress < 0 || progress > target) throw new ArgumentOutOfRangeException("progress");
            Id = id; Progress = progress; Target = target;
        }
    }

    public enum HomeOnThisWorldEnding { SingleMetropolis = 0, Federation = 1, SixNationMediation = 2 }

    public sealed class HomeOnThisWorldVictoryMilestoneModel
    {
        private readonly ReadOnlyCollection<HomeOnThisWorldPillar> pillars;
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<string> charter;
        public IList<HomeOnThisWorldPillar> Pillars { get { return pillars; } }
        public IList<string> Dlcs { get { return dlcs; } }
        public IList<string> Charter { get { return charter; } }
        public string CommunityName { get; private set; }
        public HomeOnThisWorldEnding Ending { get; private set; }
        public bool Declared { get; private set; }
        public bool Ready { get { foreach (HomeOnThisWorldPillar p in pillars) if (!p.Complete) return false; return true; } }

        internal static void CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim() != value) throw new ArgumentException("Text must be nonempty and trimmed.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        public HomeOnThisWorldVictoryMilestoneModel(IEnumerable<HomeOnThisWorldPillar> pillars, IEnumerable<string> dlcs, string communityName, IEnumerable<string> charter, HomeOnThisWorldEnding ending, bool declared)
        {
            if (pillars == null) throw new ArgumentNullException("pillars");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (charter == null) throw new ArgumentNullException("charter");
            CheckText(communityName, "communityName");
            if (!Enum.IsDefined(typeof(HomeOnThisWorldEnding), ending)) throw new ArgumentOutOfRangeException("ending");
            List<HomeOnThisWorldPillar> ps = new List<HomeOnThisWorldPillar>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (HomeOnThisWorldPillar p in pillars) { if (p == null) throw new ArgumentException("Null pillar.", "pillars"); if (!ids.Add(p.Id)) throw new ArgumentException("Duplicate pillar.", "pillars"); ps.Add(p); }
            if (ps.Count != 6) throw new ArgumentException("Exactly six pillars are required.", "pillars");
            ps.Sort(delegate(HomeOnThisWorldPillar a, HomeOnThisWorldPillar b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> ds = new List<string>(); ids.Clear();
            foreach (string d in dlcs) { CheckText(d, "dlcs"); if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs"); if (!ids.Add(d)) throw new ArgumentException("Duplicate DLC.", "dlcs"); ds.Add(d); }
            ds.Sort(StringComparer.Ordinal);
            List<string> cs = new List<string>(); ids.Clear();
            foreach (string c in charter) { CheckText(c, "charter"); if (c != "charter_open_hearth" && c != "charter_living_archive" && c != "charter_mutual_shield" && c != "charter_fair_water_trade" && c != "charter_ethical_genes" && c != "charter_eternal_home") throw new ArgumentException("Unknown charter.", "charter"); if (!ids.Add(c)) throw new ArgumentException("Duplicate charter.", "charter"); cs.Add(c); }
            if (cs.Count != 3) throw new ArgumentException("Exactly three charter articles are required.", "charter");
            cs.Sort(StringComparer.Ordinal);
            this.pillars = ps.AsReadOnly(); this.dlcs = ds.AsReadOnly(); this.charter = cs.AsReadOnly(); CommunityName = communityName; Ending = ending; Declared = declared;
            if (declared && !Ready) throw new ArgumentException("All six pillars must be complete before declaration.", "declared");
        }
        public HomeOnThisWorldVictoryMilestoneModel Declare()
        {
            if (Declared) throw new InvalidOperationException("Already declared.");
            if (!Ready) throw new InvalidOperationException("All six pillars must be complete.");
            return new HomeOnThisWorldVictoryMilestoneModel(pillars, dlcs, CommunityName, charter, Ending, true);
        }
        public HomeOnThisWorldEnding GetEnding()
        {
            if (!Declared) throw new InvalidOperationException("Declaration required.");
            return Ending;
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, s)) {
                w.WriteStartElement("HomeOnThisWorld"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("name", CommunityName); w.WriteAttributeString("ending", Ending.ToString()); w.WriteAttributeString("declared", XmlConvert.ToString(Declared));
                foreach (HomeOnThisWorldPillar p in pillars) { w.WriteStartElement("Pillar"); w.WriteAttributeString("id", p.Id); w.WriteAttributeString("progress", XmlConvert.ToString(p.Progress)); w.WriteAttributeString("target", XmlConvert.ToString(p.Target)); w.WriteEndElement(); }
                foreach (string d in dlcs) { w.WriteStartElement("Dlc"); w.WriteAttributeString("id", d); w.WriteEndElement(); }
                foreach (string c in charter) { w.WriteStartElement("Charter"); w.WriteAttributeString("id", c); w.WriteEndElement(); }
                w.WriteEndElement();
            } return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte v in bytes) b.Append(v.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string ToXml() { return "<Snapshot sha256=\"" + Digest() + "\">" + Payload() + "</Snapshot>"; }
        public static HomeOnThisWorldVictoryMilestoneModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "Snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("sha256") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement data = root.FirstChild as XmlElement;
            if (data == null || data.Name != "HomeOnThisWorld" || data.Attributes.Count != 4 || data.GetAttribute("version") != "1" || !data.HasAttribute("name") || !data.HasAttribute("ending") || !data.HasAttribute("declared")) throw new FormatException("Invalid payload.");
            HomeOnThisWorldEnding ending; if (!Enum.TryParse<HomeOnThisWorldEnding>(data.GetAttribute("ending"), false, out ending) || !Enum.IsDefined(typeof(HomeOnThisWorldEnding), ending)) throw new FormatException("Invalid ending.");
            List<HomeOnThisWorldPillar> ps = new List<HomeOnThisWorldPillar>(); List<string> ds = new List<string>(); List<string> cs = new List<string>();
            foreach (XmlNode node in data.ChildNodes) {
                XmlElement e = node as XmlElement; if (e == null || e.HasChildNodes) throw new FormatException("Invalid item.");
                if (e.Name == "Pillar" && e.Attributes.Count == 3 && e.HasAttribute("id") && e.HasAttribute("progress") && e.HasAttribute("target")) ps.Add(new HomeOnThisWorldPillar(e.GetAttribute("id"), XmlConvert.ToInt32(e.GetAttribute("progress")), XmlConvert.ToInt32(e.GetAttribute("target"))));
                else if (e.Name == "Dlc" && e.Attributes.Count == 1 && e.HasAttribute("id")) ds.Add(e.GetAttribute("id"));
                else if (e.Name == "Charter" && e.Attributes.Count == 1 && e.HasAttribute("id")) cs.Add(e.GetAttribute("id"));
                else throw new FormatException("Unknown item.");
            }
            HomeOnThisWorldVictoryMilestoneModel result = new HomeOnThisWorldVictoryMilestoneModel(ps, ds, data.GetAttribute("name"), cs, ending, XmlConvert.ToBoolean(data.GetAttribute("declared")));
            if (!String.Equals(root.GetAttribute("sha256"), result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
