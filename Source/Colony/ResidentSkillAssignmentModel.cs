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
    public enum ResidentWorkRole { Farming, Mining, Crafting, Medical, Trading, Guarding }
    public enum ResidentPassion { None, Minor, Major }

    // Immutable caller-supplied snapshot; health and skill values are not native pawn objects.
    public sealed class ResidentSkillProfile
    {
        private readonly int[] skills;
        private readonly ResidentPassion[] passions;
        public string Id { get; private set; }
        public string SiteId { get; private set; }
        public bool Starving { get; private set; }
        public bool Injured { get; private set; }
        public bool Deceased { get; private set; }
        public bool Eligible { get { return !Starving && !Injured && !Deceased; } }
        public ResidentSkillProfile(string id, string siteId, bool starving, bool injured, bool deceased, int[] skills, ResidentPassion[] passions)
        {
            ResidentSkillAssignmentModel.CheckId(id); ResidentSkillAssignmentModel.CheckId(siteId);
            if (skills == null || passions == null || skills.Length != 6 || passions.Length != 6) throw new ArgumentException("Six skills and passions are required, in role order.");
            this.skills = (int[])skills.Clone(); this.passions = (ResidentPassion[])passions.Clone();
            for (int i = 0; i < 6; i++)
                if (this.skills[i] < 0 || this.skills[i] > 20 || !Enum.IsDefined(typeof(ResidentPassion), this.passions[i])) throw new ArgumentException("Invalid skill or passion.");
            Id = id; SiteId = siteId; Starving = starving; Injured = injured; Deceased = deceased;
        }
        public int Skill(ResidentWorkRole role) { return skills[ResidentSkillAssignmentModel.RoleIndex(role)]; }
        public ResidentPassion Passion(ResidentWorkRole role) { return passions[ResidentSkillAssignmentModel.RoleIndex(role)]; }
    }

    public sealed class ResidentWorkSite
    {
        private readonly int[] demand;
        public string Id { get; private set; }
        public ResidentWorkRole PrimaryRole { get; private set; }
        public ResidentWorkSite(string id, ResidentWorkRole primaryRole, int[] demand)
        {
            ResidentSkillAssignmentModel.CheckId(id); ResidentSkillAssignmentModel.RoleIndex(primaryRole);
            if (demand == null || demand.Length != 6) throw new ArgumentException("Six staffing requirements are required.");
            this.demand = (int[])demand.Clone();
            for (int i = 0; i < 6; i++) if (this.demand[i] < 0 || this.demand[i] > 10000) throw new ArgumentOutOfRangeException("demand");
            Id = id; PrimaryRole = primaryRole;
        }
        public int Demand(ResidentWorkRole role) { return demand[ResidentSkillAssignmentModel.RoleIndex(role)]; }
    }

    public sealed class ResidentWorkAssignment
    {
        public string SiteId { get; private set; }
        public string ResidentId { get; private set; }
        public ResidentWorkRole Role { get; private set; }
        public int Throughput { get; private set; }
        internal ResidentWorkAssignment(string site, string resident, ResidentWorkRole role, int throughput)
        { SiteId = site; ResidentId = resident; Role = role; Throughput = throughput; }
    }

    // One deterministic shift. Critical roles are filled first, then the site's primary role,
    // then other roles in enum order. Each resident works at most one role at their own site.
    // Skill wins, then passion, then ordinal ID. Throughput units = hours * (skill + 1);
    // passions break ties only and never change skills or productivity.
    public sealed class ResidentSkillAssignmentModel
    {
        private readonly ReadOnlyCollection<ResidentWorkSite> sites;
        private readonly ReadOnlyCollection<ResidentSkillProfile> residents;
        private readonly ReadOnlyCollection<ResidentWorkAssignment> assignments;
        public int ShiftHours { get; private set; }
        public ReadOnlyCollection<ResidentWorkSite> Sites { get { return sites; } }
        public ReadOnlyCollection<ResidentSkillProfile> Residents { get { return residents; } }
        public ReadOnlyCollection<ResidentWorkAssignment> Assignments { get { return assignments; } }
        internal static int RoleIndex(ResidentWorkRole role) { int i = (int)role; if (i < 0 || i >= 6) throw new ArgumentOutOfRangeException("role"); return i; }
        internal static void CheckId(string id)
        {
            if (String.IsNullOrWhiteSpace(id) || id.Length > 256 || id.IndexOfAny(new char[] { '\r', '\n', '\t' }) >= 0) throw new ArgumentException("Invalid identifier.");
            XmlConvert.VerifyXmlChars(id);
        }
        public ResidentSkillAssignmentModel(int shiftHours, IEnumerable<ResidentWorkSite> sites, IEnumerable<ResidentSkillProfile> residents)
        {
            if (shiftHours < 1 || shiftHours > 24) throw new ArgumentOutOfRangeException("shiftHours");
            if (sites == null || residents == null) throw new ArgumentNullException("sites or residents");
            ShiftHours = shiftHours;
            SortedDictionary<string, ResidentWorkSite> bySite = new SortedDictionary<string, ResidentWorkSite>(StringComparer.Ordinal);
            foreach (ResidentWorkSite s in sites) { if (s == null) throw new ArgumentException("Null site."); bySite.Add(s.Id, s); if (bySite.Count > 10000) throw new ArgumentException("Too many sites."); }
            SortedDictionary<string, ResidentSkillProfile> byId = new SortedDictionary<string, ResidentSkillProfile>(StringComparer.Ordinal);
            foreach (ResidentSkillProfile r in residents) { if (r == null || !bySite.ContainsKey(r.SiteId)) throw new ArgumentException("Resident has an unknown site."); byId.Add(r.Id, r); if (byId.Count > 10000) throw new ArgumentException("Too many residents."); }
            this.sites = new List<ResidentWorkSite>(bySite.Values).AsReadOnly();
            this.residents = new List<ResidentSkillProfile>(byId.Values).AsReadOnly();
            List<ResidentWorkAssignment> result = new List<ResidentWorkAssignment>();
            foreach (ResidentWorkSite s in this.sites)
            {
                List<ResidentSkillProfile> available = new List<ResidentSkillProfile>();
                foreach (ResidentSkillProfile r in this.residents) if (r.SiteId == s.Id && r.Eligible) available.Add(r);
                List<ResidentWorkRole> order = new List<ResidentWorkRole>();
                order.Add(ResidentWorkRole.Medical); order.Add(ResidentWorkRole.Guarding);
                if (!order.Contains(s.PrimaryRole)) order.Add(s.PrimaryRole);
                for (int i = 0; i < 6; i++) if (!order.Contains((ResidentWorkRole)i)) order.Add((ResidentWorkRole)i);
                foreach (ResidentWorkRole role in order)
                {
                    int count = Math.Min(s.Demand(role), available.Count);
                    available.Sort(delegate(ResidentSkillProfile a, ResidentSkillProfile b) {
                        int c = b.Skill(role).CompareTo(a.Skill(role));
                        if (c == 0) c = b.Passion(role).CompareTo(a.Passion(role));
                        return c == 0 ? StringComparer.Ordinal.Compare(a.Id, b.Id) : c;
                    });
                    for (int i = 0; i < count; i++)
                    { ResidentSkillProfile r = available[i]; result.Add(new ResidentWorkAssignment(s.Id, r.Id, role, shiftHours * (r.Skill(role) + 1))); }
                    available.RemoveRange(0, count);
                }
            }
            assignments = result.AsReadOnly();
        }
        public int Staffed(string siteId, ResidentWorkRole role)
        { FindSite(siteId); RoleIndex(role); int n = 0; foreach (ResidentWorkAssignment a in assignments) if (a.SiteId == siteId && a.Role == role) n++; return n; }
        public int Throughput(string siteId, ResidentWorkRole role)
        { FindSite(siteId); RoleIndex(role); int n = 0; foreach (ResidentWorkAssignment a in assignments) if (a.SiteId == siteId && a.Role == role) n = checked(n + a.Throughput); return n; }
        public bool Understaffed(string siteId, ResidentWorkRole role) { return Staffed(siteId, role) < FindSite(siteId).Demand(role); }
        public bool CriticalUnderstaffed(string siteId) { return Understaffed(siteId, ResidentWorkRole.Medical) || Understaffed(siteId, ResidentWorkRole.Guarding); }
        private ResidentWorkSite FindSite(string id) { CheckId(id); foreach (ResidentWorkSite s in sites) if (s.Id == id) return s; throw new ArgumentException("Unknown site."); }
        public string StateDigest { get { return ResidentSkillAssignmentXmlCodec.StateDigest(this); } }
    }

    public static class ResidentSkillAssignmentXmlCodec
    {
        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Bool(bool b) { return b ? "true" : "false"; }
        private static string Payload(ResidentSkillAssignmentModel model, string digest)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder sb = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(sb, settings))
            {
                w.WriteStartElement("ResidentSkillAssignment"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("shiftHours", Number(model.ShiftHours));
                if (digest != null) w.WriteAttributeString("digest", digest);
                foreach (ResidentWorkSite s in model.Sites)
                {
                    w.WriteStartElement("Site"); w.WriteAttributeString("id", s.Id); w.WriteAttributeString("primary", s.PrimaryRole.ToString());
                    for (int i = 0; i < 6; i++) w.WriteAttributeString("d" + Number(i), Number(s.Demand((ResidentWorkRole)i)));
                    w.WriteEndElement();
                }
                foreach (ResidentSkillProfile r in model.Residents)
                {
                    w.WriteStartElement("Resident"); w.WriteAttributeString("id", r.Id); w.WriteAttributeString("site", r.SiteId);
                    w.WriteAttributeString("starving", Bool(r.Starving)); w.WriteAttributeString("injured", Bool(r.Injured)); w.WriteAttributeString("deceased", Bool(r.Deceased));
                    for (int i = 0; i < 6; i++) { w.WriteAttributeString("s" + Number(i), Number(r.Skill((ResidentWorkRole)i))); w.WriteAttributeString("p" + Number(i), r.Passion((ResidentWorkRole)i).ToString()); }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return sb.ToString();
        }
        public static string StateDigest(ResidentSkillAssignmentModel model)
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(model, null))); StringBuilder s = new StringBuilder(64); foreach (byte b in hash) s.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return s.ToString(); }
        }
        public static string Serialize(ResidentSkillAssignmentModel model) { return Payload(model, StateDigest(model)); }
        private static int IntAttr(XmlElement e, string name) { return Int32.Parse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture); }
        private static bool BoolAttr(XmlElement e, string name) { string value = e.GetAttribute(name); if (value == "true") return true; if (value == "false") return false; throw new FormatException("Invalid boolean."); }
        public static ResidentSkillAssignmentModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "ResidentSkillAssignment" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root or version.");
            List<ResidentWorkSite> sites = new List<ResidentWorkSite>(); List<ResidentSkillProfile> residents = new List<ResidentSkillProfile>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Unexpected node.");
                if (e.Name == "Site")
                {
                    int[] demand = new int[6]; for (int i = 0; i < 6; i++) demand[i] = IntAttr(e, "d" + Number(i));
                    ResidentWorkRole role; if (!Enum.TryParse<ResidentWorkRole>(e.GetAttribute("primary"), false, out role)) throw new FormatException("Invalid role.");
                    sites.Add(new ResidentWorkSite(e.GetAttribute("id"), role, demand));
                }
                else if (e.Name == "Resident")
                {
                    int[] skills = new int[6]; ResidentPassion[] passions = new ResidentPassion[6];
                    for (int i = 0; i < 6; i++) { skills[i] = IntAttr(e, "s" + Number(i)); if (!Enum.TryParse<ResidentPassion>(e.GetAttribute("p" + Number(i)), false, out passions[i])) throw new FormatException("Invalid passion."); }
                    residents.Add(new ResidentSkillProfile(e.GetAttribute("id"), e.GetAttribute("site"), BoolAttr(e, "starving"), BoolAttr(e, "injured"), BoolAttr(e, "deceased"), skills, passions));
                }
                else throw new FormatException("Unexpected element.");
            }
            ResidentSkillAssignmentModel model = new ResidentSkillAssignmentModel(IntAttr(root, "shiftHours"), sites, residents);
            if (!String.Equals(Serialize(model), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical or invalid state digest.");
            return model;
        }
    }
}
