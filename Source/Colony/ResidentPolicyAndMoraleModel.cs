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
    // Policy names are opaque identifiers supplied by the caller, not native policy objects.
    public sealed class ResidentPolicyPreset
    {
        public string FoodPolicy { get; private set; }
        public string ApparelPolicy { get; private set; }
        public string MedicalPolicy { get; private set; }
        public string WorkSchedulePolicy { get; private set; }
        public ResidentPolicyPreset(string foodPolicy, string apparelPolicy, string medicalPolicy, string workSchedulePolicy)
        {
            ResidentPolicyAndMoraleModel.CheckId(foodPolicy); ResidentPolicyAndMoraleModel.CheckId(apparelPolicy);
            ResidentPolicyAndMoraleModel.CheckId(medicalPolicy); ResidentPolicyAndMoraleModel.CheckId(workSchedulePolicy);
            FoodPolicy = foodPolicy; ApparelPolicy = apparelPolicy; MedicalPolicy = medicalPolicy; WorkSchedulePolicy = workSchedulePolicy;
        }
        public ResidentPolicyPreset Clone() { return new ResidentPolicyPreset(FoodPolicy, ApparelPolicy, MedicalPolicy, WorkSchedulePolicy); }
    }

    public enum KinshipKind { Parent, Child, Spouse, Sibling }

    // Direction is explicit: Parent means FromId is the parent of ToId; Child is the reverse.
    public sealed class KinshipEdge
    {
        public string FromId { get; private set; }
        public string ToId { get; private set; }
        public KinshipKind Kind { get; private set; }
        public KinshipEdge(string fromId, string toId, KinshipKind kind)
        {
            ResidentPolicyAndMoraleModel.CheckId(fromId); ResidentPolicyAndMoraleModel.CheckId(toId);
            if (fromId == toId || !Enum.IsDefined(typeof(KinshipKind), kind)) throw new ArgumentException("Invalid kinship edge.");
            FromId = fromId; ToId = toId; Kind = kind;
        }
    }

    public sealed class ResidentMoraleSnapshot
    {
        public string Id { get; private set; }
        public string CultureId { get; private set; }
        public string SiteId { get; internal set; }
        public bool InCustody { get; internal set; }
        public int Morale { get; internal set; }
        public int LastDay { get; internal set; }
        public ResidentPolicyPreset PolicyOverride { get; internal set; }
        internal ResidentMoraleSnapshot(string id, string cultureId, string siteId, bool custody, int morale, int day, ResidentPolicyPreset policy)
        { Id = id; CultureId = cultureId; SiteId = siteId; InCustody = custody; Morale = morale; LastDay = day; PolicyOverride = policy; }
        internal ResidentMoraleSnapshot Copy() { return new ResidentMoraleSnapshot(Id, CultureId, SiteId, InCustody, Morale, LastDay, PolicyOverride == null ? null : PolicyOverride.Clone()); }
    }

    // An offline planning model only. It neither mutates native pawns nor establishes save compatibility.
    public sealed class ResidentPolicyAndMoraleModel
    {
        private readonly SortedDictionary<string, ResidentPolicyPreset> Sites = new SortedDictionary<string, ResidentPolicyPreset>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, ResidentMoraleSnapshot> Residents = new SortedDictionary<string, ResidentMoraleSnapshot>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, KinshipEdge> Edges = new SortedDictionary<string, KinshipEdge>(StringComparer.Ordinal);
        internal List<KeyValuePair<string, ResidentPolicyPreset>> SiteCopies()
        { return new List<KeyValuePair<string, ResidentPolicyPreset>>(Sites); }
        internal List<ResidentMoraleSnapshot> ResidentCopies()
        { List<ResidentMoraleSnapshot> result = new List<ResidentMoraleSnapshot>(); foreach (ResidentMoraleSnapshot r in Residents.Values) result.Add(r.Copy()); return result; }
        internal static void CheckId(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("Identifier must be nonempty.");
            XmlConvert.VerifyXmlChars(value);
        }
        internal static string EdgeKey(KinshipEdge edge)
        {
            return edge.FromId.Length.ToString("D10", CultureInfo.InvariantCulture) + edge.FromId + edge.ToId.Length.ToString("D10", CultureInfo.InvariantCulture) + edge.ToId + ((int)edge.Kind).ToString(CultureInfo.InvariantCulture);
        }
        public void SetSitePolicy(string siteId, ResidentPolicyPreset policy)
        { CheckId(siteId); if (policy == null) throw new ArgumentNullException("policy"); Sites[siteId] = policy.Clone(); }
        public void CloneSitePolicy(string fromSiteId, string toSiteId)
        { CheckId(toSiteId); SetSitePolicy(toSiteId, SitePolicy(fromSiteId)); }
        public ResidentPolicyPreset SitePolicy(string siteId)
        { CheckId(siteId); return Sites[siteId].Clone(); }
        public void AddResident(string id, string cultureId, string siteId, int initialMorale, int lastDay)
        {
            CheckId(id); CheckId(cultureId); CheckId(siteId);
            if (!Sites.ContainsKey(siteId)) throw new ArgumentException("Unknown site.");
            if (initialMorale < 0 || initialMorale > 100 || lastDay < 0) throw new ArgumentOutOfRangeException("initialMorale");
            Residents.Add(id, new ResidentMoraleSnapshot(id, cultureId, siteId, false, initialMorale, lastDay, null));
        }
        public ResidentMoraleSnapshot Resident(string id) { CheckId(id); return Residents[id].Copy(); }
        public ResidentPolicyPreset EffectivePolicy(string id)
        { ResidentMoraleSnapshot r = Residents[id]; return (r.PolicyOverride ?? Sites[r.SiteId]).Clone(); }
        public void SetResidentPolicy(string id, ResidentPolicyPreset policy)
        { if (policy == null) throw new ArgumentNullException("policy"); Residents[id].PolicyOverride = policy.Clone(); }
        public void UseSitePolicy(string id) { Residents[id].PolicyOverride = null; }
        public void MoveResident(string id, string siteId, bool inCustody)
        {
            CheckId(siteId); if (!Sites.ContainsKey(siteId)) throw new ArgumentException("Unknown site.");
            ResidentMoraleSnapshot resident = Residents[id]; resident.SiteId = siteId; resident.InCustody = inCustody;
        }
        public void AddKinship(KinshipEdge edge)
        {
            if (edge == null) throw new ArgumentNullException("edge");
            // The other person may be outside the modeled sites; their identity is still retained.
            Edges.Add(EdgeKey(edge), edge);
        }
        public ReadOnlyCollection<KinshipEdge> KinshipLinks()
        { return new List<KinshipEdge>(Edges.Values).AsReadOnly(); }

        // Each person advances exactly one consecutive day. Food/harmony are measured percentages;
        // festival, food, work and relationships are inputs/assumptions, not native game rules.
        public void AdvanceDay(string residentId, int day, int foodFulfillment, bool festival, int harmony, int workHours)
        {
            ResidentMoraleSnapshot resident = Residents[residentId];
            if (resident.LastDay == Int32.MaxValue || day != resident.LastDay + 1) throw new InvalidOperationException("Day must follow the last processed day.");
            if (foodFulfillment < 0 || foodFulfillment > 100 || harmony < 0 || harmony > 100 || workHours < 0 || workHours > 24) throw new ArgumentOutOfRangeException("daily inputs");
            HashSet<string> cultures = new HashSet<string>(StringComparer.Ordinal);
            foreach (ResidentMoraleSnapshot other in Residents.Values) if (other.SiteId == resident.SiteId && !other.InCustody) cultures.Add(other.CultureId);
            HashSet<string> relatives = new HashSet<string>(StringComparer.Ordinal);
            foreach (KinshipEdge edge in Edges.Values)
            {
                if (edge.FromId == residentId) relatives.Add(edge.ToId);
                if (edge.ToId == residentId) relatives.Add(edge.FromId);
            }
            int together = 0, separated = 0;
            foreach (string id in relatives)
            {
                ResidentMoraleSnapshot relative;
                if (!resident.InCustody && Residents.TryGetValue(id, out relative) && !relative.InCustody && relative.SiteId == resident.SiteId) together++;
                else separated++;
            }
            int delta = (foodFulfillment - 50) / 10 + (festival ? 3 : 0) + (cultures.Count > 1 ? harmony / 25 : 0)
                - Math.Max(0, workHours - 8) + Math.Min(together, 3) - Math.Min(separated, 3);
            resident.Morale = Math.Max(0, Math.Min(100, resident.Morale + delta)); resident.LastDay = day;
        }
        public string StateDigest { get { return ResidentPolicyMoraleXmlCodec.StateDigest(this); } }
    }

    public static class ResidentPolicyMoraleXmlCodec
    {
        private static string Num(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static void Policy(XmlWriter w, ResidentPolicyPreset p)
        { w.WriteAttributeString("food", p.FoodPolicy); w.WriteAttributeString("apparel", p.ApparelPolicy); w.WriteAttributeString("medical", p.MedicalPolicy); w.WriteAttributeString("work", p.WorkSchedulePolicy); }
        private static string Payload(ResidentPolicyAndMoraleModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("state"); w.WriteAttributeString("version", "1");
                w.WriteStartElement("sites"); foreach (KeyValuePair<string, ResidentPolicyPreset> s in model.SiteCopies()) { w.WriteStartElement("site"); w.WriteAttributeString("id", s.Key); Policy(w, s.Value); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("residents"); foreach (ResidentMoraleSnapshot r in model.ResidentCopies())
                {
                    w.WriteStartElement("resident"); w.WriteAttributeString("id", r.Id); w.WriteAttributeString("culture", r.CultureId); w.WriteAttributeString("site", r.SiteId); w.WriteAttributeString("custody", r.InCustody ? "1" : "0"); w.WriteAttributeString("morale", Num(r.Morale)); w.WriteAttributeString("day", Num(r.LastDay));
                    if (r.PolicyOverride != null) { w.WriteStartElement("override"); Policy(w, r.PolicyOverride); w.WriteEndElement(); } w.WriteEndElement();
                } w.WriteEndElement();
                w.WriteStartElement("kinship"); foreach (KinshipEdge e in model.KinshipLinks()) { w.WriteStartElement("edge"); w.WriteAttributeString("from", e.FromId); w.WriteAttributeString("to", e.ToId); w.WriteAttributeString("kind", e.Kind.ToString()); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text); byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(bytes);
            StringBuilder b = new StringBuilder(64); foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
        }
        public static string StateDigest(ResidentPolicyAndMoraleModel model) { return Hash(Payload(model)); }
        public static string Serialize(ResidentPolicyAndMoraleModel model)
        { string payload = Payload(model); return "<residentPolicyMorale digest=\"" + Hash(payload) + "\">" + payload + "</residentPolicyMorale>"; }
        private static int IntValue(XmlElement e, string name) { return Int32.Parse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture); }
        private static ResidentPolicyPreset ReadPolicy(XmlElement e)
        { return new ResidentPolicyPreset(e.GetAttribute("food"), e.GetAttribute("apparel"), e.GetAttribute("medical"), e.GetAttribute("work")); }
        private static XmlElement Element(XmlNode node, string name)
        { XmlElement e = node as XmlElement; if (e == null || e.Name != name) throw new FormatException("Unexpected XML element."); return e; }
        public static ResidentPolicyAndMoraleModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = Element(doc.DocumentElement, "residentPolicyMorale");
            if (root.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            XmlElement state = Element(root.FirstChild, "state");
            if (state.GetAttribute("version") != "1" || state.ChildNodes.Count != 3) throw new FormatException("Invalid version or state.");
            XmlElement sites = Element(state.ChildNodes[0], "sites"), residents = Element(state.ChildNodes[1], "residents"), edges = Element(state.ChildNodes[2], "kinship");
            ResidentPolicyAndMoraleModel model = new ResidentPolicyAndMoraleModel();
            HashSet<string> siteIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in sites.ChildNodes) { XmlElement e = Element(node, "site"); if (!siteIds.Add(e.GetAttribute("id"))) throw new FormatException("Duplicate site."); model.SetSitePolicy(e.GetAttribute("id"), ReadPolicy(e)); }
            foreach (XmlNode node in residents.ChildNodes)
            {
                XmlElement e = Element(node, "resident"); string id = e.GetAttribute("id");
                model.AddResident(id, e.GetAttribute("culture"), e.GetAttribute("site"), IntValue(e, "morale"), IntValue(e, "day"));
                string custody = e.GetAttribute("custody"); if (custody != "0" && custody != "1") throw new FormatException("Invalid custody.");
                model.MoveResident(id, e.GetAttribute("site"), custody == "1");
                if (e.ChildNodes.Count > 1) throw new FormatException("Invalid override.");
                if (e.ChildNodes.Count == 1) model.SetResidentPolicy(id, ReadPolicy(Element(e.FirstChild, "override")));
            }
            foreach (XmlNode node in edges.ChildNodes)
            {
                XmlElement e = Element(node, "edge"); KinshipKind kind;
                if (!Enum.TryParse<KinshipKind>(e.GetAttribute("kind"), false, out kind) || !Enum.IsDefined(typeof(KinshipKind), kind)) throw new FormatException("Invalid kinship kind.");
                model.AddKinship(new KinshipEdge(e.GetAttribute("from"), e.GetAttribute("to"), kind));
            }
            // Require the complete canonical encoding. Unknown fields, duplicates, noncanonical
            // numbers and digest mismatches cannot be silently discarded on the next save.
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Invalid, noncanonical, or altered state.");
            return model;
        }
    }
}
