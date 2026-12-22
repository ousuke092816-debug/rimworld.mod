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
    public enum RosterDuty { Rest, Shift, Emergency, MedicalRest }

    public sealed class RosterMember
    {
        public string Id { get; private set; }
        public int Fatigue { get; private set; }
        public bool NeedsMedicalRest { get; private set; }
        public RosterDuty Duty { get; private set; }

        public RosterMember(string id, int fatigue, bool needsMedicalRest, RosterDuty duty)
        {
            if (String.IsNullOrEmpty(id) || id.Trim() != id) throw new ArgumentException("Invalid member id.", "id");
            XmlConvert.VerifyXmlChars(id);
            if (fatigue < 0 || fatigue > 100) throw new ArgumentOutOfRangeException("fatigue");
            if (!Enum.IsDefined(typeof(RosterDuty), duty)) throw new ArgumentOutOfRangeException("duty");
            if (needsMedicalRest && duty != RosterDuty.MedicalRest) throw new ArgumentException("Medical rest is required.", "duty");
            if (!needsMedicalRest && duty == RosterDuty.MedicalRest) throw new ArgumentException("Medical rest requires a medical need.", "duty");
            Id = id; Fatigue = fatigue; NeedsMedicalRest = needsMedicalRest; Duty = duty;
        }
    }

    public sealed class DelegatedRosterShiftAndFatigueModel
    {
        private readonly ReadOnlyCollection<RosterMember> members;
        private readonly ReadOnlyCollection<string> dlcs;
        public IList<RosterMember> Members { get { return members; } }
        public IList<string> Dlcs { get { return dlcs; } }
        public int Round { get; private set; }

        public DelegatedRosterShiftAndFatigueModel(int round, IEnumerable<RosterMember> members, IEnumerable<string> dlcs)
        {
            if (round < 0) throw new ArgumentOutOfRangeException("round");
            if (members == null) throw new ArgumentNullException("members");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<RosterMember> people = new List<RosterMember>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (RosterMember member in members)
            {
                if (member == null) throw new ArgumentException("Null member.", "members");
                if (!ids.Add(member.Id)) throw new ArgumentException("Duplicate member.", "members");
                people.Add(member);
            }
            if (people.Count == 0) throw new ArgumentException("Roster is empty.", "members");
            people.Sort(delegate(RosterMember a, RosterMember b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> packs = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlcs)
            {
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(pack)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                packs.Add(pack);
            }
            packs.Sort(StringComparer.Ordinal);
            Round = round; this.members = people.AsReadOnly(); this.dlcs = packs.AsReadOnly();
        }

        // One round: medical rest takes priority, then emergency duty, then ordinary shifts.
        // Lower fatigue is assigned first; equal fatigue rotates by round and stable member order.
        public DelegatedRosterShiftAndFatigueModel Advance(int shiftCount, int emergencyCount)
        {
            if (shiftCount < 0 || shiftCount > members.Count) throw new ArgumentOutOfRangeException("shiftCount");
            if (emergencyCount < 0 || emergencyCount > members.Count) throw new ArgumentOutOfRangeException("emergencyCount");
            if (Round == Int32.MaxValue) throw new InvalidOperationException("Round limit reached.");
            List<int> eligible = new List<int>();
            for (int i = 0; i < members.Count; i++) if (!members[i].NeedsMedicalRest) eligible.Add(i);
            if ((long)shiftCount + emergencyCount > eligible.Count) throw new ArgumentException("Insufficient eligible members.");
            int offset = Round % members.Count;
            eligible.Sort(delegate(int a, int b) {
                int c = members[a].Fatigue.CompareTo(members[b].Fatigue);
                if (c != 0) return c;
                return ((a - offset + members.Count) % members.Count).CompareTo((b - offset + members.Count) % members.Count);
            });
            RosterDuty[] duties = new RosterDuty[members.Count];
            for (int i = 0; i < members.Count; i++) duties[i] = members[i].NeedsMedicalRest ? RosterDuty.MedicalRest : RosterDuty.Rest;
            for (int i = 0; i < emergencyCount; i++) duties[eligible[i]] = RosterDuty.Emergency;
            for (int i = emergencyCount; i < emergencyCount + shiftCount; i++) duties[eligible[i]] = RosterDuty.Shift;
            List<RosterMember> next = new List<RosterMember>();
            for (int i = 0; i < members.Count; i++)
            {
                int delta = duties[i] == RosterDuty.Emergency ? 25 : duties[i] == RosterDuty.Shift ? 15 : duties[i] == RosterDuty.MedicalRest ? -25 : -15;
                int fatigue = Math.Max(0, Math.Min(100, members[i].Fatigue + delta));
                next.Add(new RosterMember(members[i].Id, fatigue, members[i].NeedsMedicalRest, duties[i]));
            }
            return new DelegatedRosterShiftAndFatigueModel(Round + 1, next, dlcs);
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("roster"); w.WriteAttributeString("round", Round.ToString(CultureInfo.InvariantCulture));
                foreach (string pack in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", pack); w.WriteEndElement(); }
                foreach (RosterMember m in members)
                {
                    w.WriteStartElement("member"); w.WriteAttributeString("id", m.Id);
                    w.WriteAttributeString("fatigue", m.Fatigue.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("medical", m.NeedsMedicalRest ? "true" : "false");
                    w.WriteAttributeString("duty", m.Duty.ToString()); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }

        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder();
                foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        public string ToXml()
        {
            return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }

        public static DelegatedRosterShiftAndFatigueModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            XmlElement roster = root.SelectSingleNode("roster") as XmlElement;
            if (roster == null) throw new FormatException("Missing roster.");
            int round = XmlConvert.ToInt32(roster.GetAttribute("round"));
            List<string> packs = new List<string>(); List<RosterMember> people = new List<RosterMember>();
            foreach (XmlNode node in roster.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) throw new FormatException("Invalid node.");
                if (element.Name == "dlc") packs.Add(element.GetAttribute("name"));
                else if (element.Name == "member")
                {
                    RosterDuty duty;
                    if (!Enum.TryParse<RosterDuty>(element.GetAttribute("duty"), false, out duty)) throw new FormatException("Invalid duty.");
                    people.Add(new RosterMember(element.GetAttribute("id"), XmlConvert.ToInt32(element.GetAttribute("fatigue")), XmlConvert.ToBoolean(element.GetAttribute("medical")), duty));
                }
                else throw new FormatException("Invalid element.");
            }
            DelegatedRosterShiftAndFatigueModel result = new DelegatedRosterShiftAndFatigueModel(round, people, packs);
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return result;
        }
    }
}
