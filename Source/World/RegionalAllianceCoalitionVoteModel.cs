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
    // All money values are integer units. Rates and thresholds use basis points.
    public sealed class RegionalAllianceCoalitionMember
    {
        public string Id { get; private set; }
        public int VoteWeight { get; private set; }
        public int CostWeight { get; private set; }
        public long ExitBasis { get; private set; }
        public RegionalAllianceCoalitionMember(string id, int voteWeight, int costWeight, long exitBasis)
        {
            if (String.IsNullOrEmpty(id) || id != id.Trim()) throw new ArgumentException("Invalid member id.", "id");
            XmlConvert.VerifyXmlChars(id);
            if (voteWeight < 1 || voteWeight > 1000000) throw new ArgumentOutOfRangeException("voteWeight");
            if (costWeight < 1 || costWeight > 1000000) throw new ArgumentOutOfRangeException("costWeight");
            if (exitBasis < 0 || exitBasis > 1000000000) throw new ArgumentOutOfRangeException("exitBasis");
            Id = id; VoteWeight = voteWeight; CostWeight = costWeight; ExitBasis = exitBasis;
        }
    }

    public sealed class RegionalAllianceCoalitionVoteModel
    {
        private readonly ReadOnlyCollection<RegionalAllianceCoalitionMember> members;
        private readonly ReadOnlyCollection<string> dlcs;
        public IList<RegionalAllianceCoalitionMember> Members { get { return members; } }
        public IList<string> Dlcs { get { return dlcs; } }
        public int ApprovalBasisPoints { get; private set; }
        public int ExitPenaltyBasisPoints { get; private set; }

        public RegionalAllianceCoalitionVoteModel(IEnumerable<RegionalAllianceCoalitionMember> members, IEnumerable<string> dlcs, int approvalBasisPoints, int exitPenaltyBasisPoints)
        {
            if (members == null) throw new ArgumentNullException("members");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (approvalBasisPoints < 1 || approvalBasisPoints > 10000) throw new ArgumentOutOfRangeException("approvalBasisPoints");
            if (exitPenaltyBasisPoints < 0 || exitPenaltyBasisPoints > 10000) throw new ArgumentOutOfRangeException("exitPenaltyBasisPoints");
            List<RegionalAllianceCoalitionMember> m = new List<RegionalAllianceCoalitionMember>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (RegionalAllianceCoalitionMember item in members)
            {
                if (item == null || !ids.Add(item.Id)) throw new ArgumentException("Null or duplicate member.", "members");
                m.Add(item);
                if (m.Count > 10000) throw new ArgumentException("Too many members.", "members");
            }
            if (m.Count < 2) throw new ArgumentException("At least two members are required.", "members");
            m.Sort(delegate(RegionalAllianceCoalitionMember a, RegionalAllianceCoalitionMember b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> d = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in dlcs)
            {
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(item)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                d.Add(item);
            }
            d.Sort(StringComparer.Ordinal);
            this.members = m.AsReadOnly(); this.dlcs = d.AsReadOnly();
            ApprovalBasisPoints = approvalBasisPoints; ExitPenaltyBasisPoints = exitPenaltyBasisPoints;
        }

        private RegionalAllianceCoalitionMember Find(string id)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentException("Invalid member id.", "id");
            foreach (RegionalAllianceCoalitionMember m in members) if (m.Id == id) return m;
            throw new ArgumentException("Unknown member.", "id");
        }

        // Unlisted members vote against; the threshold is inclusive.
        public bool IsApproved(IEnumerable<string> supportingIds)
        {
            if (supportingIds == null) throw new ArgumentNullException("supportingIds");
            long yes = 0, total = 0;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (RegionalAllianceCoalitionMember m in members) total += m.VoteWeight;
            foreach (string id in supportingIds)
            {
                RegionalAllianceCoalitionMember m = Find(id);
                if (!seen.Add(id)) throw new ArgumentException("Duplicate vote.", "supportingIds");
                yes += m.VoteWeight;
            }
            return yes * 10000 >= total * ApprovalBasisPoints;
        }

        // Largest remainders are assigned by member id for deterministic conservation.
        public IDictionary<string, long> AllocateDeploymentCost(long totalCost)
        {
            if (totalCost < 0 || totalCost > 1000000000) throw new ArgumentOutOfRangeException("totalCost");
            long totalWeight = 0, allocated = 0;
            foreach (RegionalAllianceCoalitionMember m in members) totalWeight += m.CostWeight;
            Dictionary<string, long> result = new Dictionary<string, long>(StringComparer.Ordinal);
            List<KeyValuePair<string, long>> remainder = new List<KeyValuePair<string, long>>();
            foreach (RegionalAllianceCoalitionMember m in members)
            {
                long product = totalCost * m.CostWeight;
                long share = product / totalWeight;
                result.Add(m.Id, share); allocated += share;
                remainder.Add(new KeyValuePair<string, long>(m.Id, product % totalWeight));
            }
            remainder.Sort(delegate(KeyValuePair<string, long> a, KeyValuePair<string, long> b) {
                int c = b.Value.CompareTo(a.Value); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Key, b.Key);
            });
            for (int i = 0; i < totalCost - allocated; i++) result[remainder[i].Key]++;
            return new ReadOnlyDictionary<string, long>(result);
        }

        // Fractional units round down.
        public long CalculateExitPenalty(string memberId) { return Find(memberId).ExitBasis * ExitPenaltyBasisPoints / 10000; }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("alliance");
                w.WriteAttributeString("approval", XmlConvert.ToString(ApprovalBasisPoints));
                w.WriteAttributeString("exitRate", XmlConvert.ToString(ExitPenaltyBasisPoints));
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (RegionalAllianceCoalitionMember m in members)
                {
                    w.WriteStartElement("member"); w.WriteAttributeString("id", m.Id);
                    w.WriteAttributeString("vote", XmlConvert.ToString(m.VoteWeight)); w.WriteAttributeString("cost", XmlConvert.ToString(m.CostWeight));
                    w.WriteAttributeString("exitBasis", XmlConvert.ToString(m.ExitBasis)); w.WriteEndElement();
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
                StringBuilder b = new StringBuilder(); foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }
        public string ToXml()
        {
            return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Invalid attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static void Empty(XmlElement e)
        {
            if (e.HasChildNodes) throw new FormatException("Unexpected content.");
        }
        public static RegionalAllianceCoalitionVoteModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement a = (XmlElement)root.FirstChild;
            if (a.Name != "alliance") throw new FormatException("Invalid alliance.");
            Attributes(a, "approval", "exitRate");
            List<string> d = new List<string>(); List<RegionalAllianceCoalitionMember> m = new List<RegionalAllianceCoalitionMember>();
            foreach (XmlNode node in a.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Unexpected content.");
                if (e.Name == "dlc") { Attributes(e, "name"); Empty(e); d.Add(e.GetAttribute("name")); }
                else if (e.Name == "member") { Attributes(e, "id", "vote", "cost", "exitBasis"); Empty(e); m.Add(new RegionalAllianceCoalitionMember(e.GetAttribute("id"), XmlConvert.ToInt32(e.GetAttribute("vote")), XmlConvert.ToInt32(e.GetAttribute("cost")), XmlConvert.ToInt64(e.GetAttribute("exitBasis")))); }
                else throw new FormatException("Unknown element.");
            }
            RegionalAllianceCoalitionVoteModel result = new RegionalAllianceCoalitionVoteModel(m, d, XmlConvert.ToInt32(a.GetAttribute("approval")), XmlConvert.ToInt32(a.GetAttribute("exitRate")));
            if (!String.Equals(root.GetAttribute("digest"), result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
