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
    // Weights and reward IDs are caller-supplied model policy, not native game data.
    public sealed class OdysseyLootEntry
    {
        public string Id { get; private set; }
        public int Weight { get; private set; }

        public OdysseyLootEntry(string id, int weight)
        {
            OdysseyRelicExpeditionLootModel.CheckId(id, "id");
            if (weight < 1 || weight > 1000000) throw new ArgumentOutOfRangeException("weight");
            Id = id;
            Weight = weight;
        }
    }

    public sealed class OdysseyLootClaim
    {
        public string SiteId { get; private set; }
        public string RewardId { get; private set; }

        public OdysseyLootClaim(string siteId, string rewardId)
        {
            OdysseyRelicExpeditionLootModel.CheckId(siteId, "siteId");
            OdysseyRelicExpeditionLootModel.CheckId(rewardId, "rewardId");
            SiteId = siteId;
            RewardId = rewardId;
        }
    }

    // Immutable snapshot: entries, enabled packs, and claims are copied and sorted.
    public sealed class OdysseyRelicExpeditionLootModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<OdysseyLootEntry> entries;
        private readonly ReadOnlyCollection<OdysseyLootClaim> claims;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<OdysseyLootEntry> Entries { get { return entries; } }
        public ReadOnlyCollection<OdysseyLootClaim> Claims { get { return claims; } }
        public bool Enabled { get { return dlcs.Contains("Odyssey"); } }

        internal static void CheckId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid identifier.", name);
            foreach (char c in value)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid identifier.", name);
        }

        public OdysseyRelicExpeditionLootModel(IEnumerable<string> enabledDlcs, IEnumerable<OdysseyLootEntry> rewardTable, IEnumerable<OdysseyLootClaim> history)
        {
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (rewardTable == null) throw new ArgumentNullException("rewardTable");
            if (history == null) throw new ArgumentNullException("history");
            SortedSet<string> packs = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string pack in enabledDlcs)
            {
                CheckId(pack, "enabledDlcs");
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey") throw new ArgumentException("Unknown DLC.");
                if (!packs.Add(pack)) throw new ArgumentException("Duplicate DLC.");
            }
            SortedDictionary<string, OdysseyLootEntry> table = new SortedDictionary<string, OdysseyLootEntry>(StringComparer.Ordinal);
            long total = 0;
            foreach (OdysseyLootEntry entry in rewardTable)
            {
                if (entry == null) throw new ArgumentException("Null reward.");
                if (table.ContainsKey(entry.Id)) throw new ArgumentException("Duplicate reward.");
                total += entry.Weight;
                if (total > Int32.MaxValue) throw new ArgumentException("Total weight too large.");
                table.Add(entry.Id, entry);
            }
            if (table.Count == 0) throw new ArgumentException("Empty reward table.");
            SortedDictionary<string, OdysseyLootClaim> sites = new SortedDictionary<string, OdysseyLootClaim>(StringComparer.Ordinal);
            HashSet<string> awarded = new HashSet<string>(StringComparer.Ordinal);
            foreach (OdysseyLootClaim claim in history)
            {
                if (claim == null) throw new ArgumentException("Null claim.");
                if (!table.ContainsKey(claim.RewardId)) throw new ArgumentException("Unknown reward.");
                if (sites.ContainsKey(claim.SiteId) || !awarded.Add(claim.RewardId)) throw new ArgumentException("Duplicate claim.");
                sites.Add(claim.SiteId, claim);
            }
            dlcs = new List<string>(packs).AsReadOnly();
            entries = new List<OdysseyLootEntry>(table.Values).AsReadOnly();
            claims = new List<OdysseyLootClaim>(sites.Values).AsReadOnly();
        }

        public OdysseyRelicExpeditionLootModel WithDlcs(IEnumerable<string> enabledDlcs)
        {
            return new OdysseyRelicExpeditionLootModel(enabledDlcs, entries, claims);
        }

        // ticket is an externally generated zero-based draw in [0, AvailableWeight).
        // Disabled or exhausted tables return this snapshot and no reward.
        public OdysseyRelicExpeditionLootModel ScanAndClaim(string siteId, int ticket, out string rewardId)
        {
            CheckId(siteId, "siteId");
            if (ticket < 0) throw new ArgumentOutOfRangeException("ticket");
            rewardId = null;
            if (!Enabled) return this;
            HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
            foreach (OdysseyLootClaim claim in claims)
            {
                if (claim.SiteId == siteId) throw new InvalidOperationException("Site already claimed.");
                used.Add(claim.RewardId);
            }
            int weight = AvailableWeight;
            if (weight == 0) return this;
            if (ticket >= weight) throw new ArgumentOutOfRangeException("ticket");
            foreach (OdysseyLootEntry entry in entries)
            {
                if (used.Contains(entry.Id)) continue;
                if (ticket < entry.Weight)
                {
                    List<OdysseyLootClaim> next = new List<OdysseyLootClaim>(claims);
                    next.Add(new OdysseyLootClaim(siteId, entry.Id));
                    OdysseyRelicExpeditionLootModel result = new OdysseyRelicExpeditionLootModel(dlcs, entries, next);
                    rewardId = entry.Id;
                    return result;
                }
                ticket -= entry.Weight;
            }
            throw new InvalidOperationException("Invalid weight state.");
        }

        public int AvailableWeight
        {
            get
            {
                if (!Enabled) return 0;
                HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
                foreach (OdysseyLootClaim claim in claims) used.Add(claim.RewardId);
                int total = 0;
                foreach (OdysseyLootEntry entry in entries) if (!used.Contains(entry.Id)) total += entry.Weight;
                return total;
            }
        }

        public string ToXml()
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("OdysseyLoot");
                writer.WriteAttributeString("version", "1");
                writer.WriteStartElement("Dlcs");
                foreach (string pack in dlcs) { writer.WriteStartElement("Dlc"); writer.WriteAttributeString("id", pack); writer.WriteEndElement(); }
                writer.WriteEndElement();
                writer.WriteStartElement("Rewards");
                foreach (OdysseyLootEntry entry in entries) { writer.WriteStartElement("Reward"); writer.WriteAttributeString("id", entry.Id); writer.WriteAttributeString("weight", entry.Weight.ToString(CultureInfo.InvariantCulture)); writer.WriteEndElement(); }
                writer.WriteEndElement();
                writer.WriteStartElement("Claims");
                foreach (OdysseyLootClaim claim in claims) { writer.WriteStartElement("Claim"); writer.WriteAttributeString("site", claim.SiteId); writer.WriteAttributeString("reward", claim.RewardId); writer.WriteEndElement(); }
                writer.WriteEndElement();
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ToXml()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        private static void Shape(XmlElement element, string name, params string[] attributes)
        {
            if (element.Name != name || element.NamespaceURI.Length != 0 || element.Attributes.Count != attributes.Length) throw new FormatException("Unexpected XML element or attributes.");
            foreach (string attribute in attributes) if (!element.HasAttribute(attribute)) throw new FormatException("Missing XML attribute.");
        }

        private static List<XmlElement> Children(XmlElement parent)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) throw new FormatException("Unexpected XML content.");
                result.Add(element);
            }
            return result;
        }

        public static OdysseyRelicExpeditionLootModel FromXml(string xml, string expectedDigest)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (expectedDigest == null) throw new ArgumentNullException("expectedDigest");
            if (xml.Length == 0 || xml.Length > 4000000 || xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new FormatException("Invalid XML input.");
            if (expectedDigest.Length != 64) throw new ArgumentException("Invalid digest.");
            foreach (char c in expectedDigest) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) throw new ArgumentException("Invalid digest.");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader source = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(source, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null) throw new FormatException("Missing root.");
            foreach (XmlNode node in doc.ChildNodes) if (node != root && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace) throw new FormatException("Unexpected document content.");
            Shape(root, "OdysseyLoot", "version");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<XmlElement> sections = Children(root);
            if (sections.Count != 3) throw new FormatException("Invalid sections.");
            Shape(sections[0], "Dlcs"); Shape(sections[1], "Rewards"); Shape(sections[2], "Claims");
            List<string> packs = new List<string>();
            List<OdysseyLootEntry> rewards = new List<OdysseyLootEntry>();
            List<OdysseyLootClaim> history = new List<OdysseyLootClaim>();
            foreach (XmlElement item in Children(sections[0])) { Shape(item, "Dlc", "id"); if (Children(item).Count != 0) throw new FormatException("Unexpected content."); packs.Add(item.GetAttribute("id")); }
            foreach (XmlElement item in Children(sections[1]))
            {
                Shape(item, "Reward", "id", "weight"); if (Children(item).Count != 0) throw new FormatException("Unexpected content.");
                int weight;
                if (!Int32.TryParse(item.GetAttribute("weight"), NumberStyles.None, CultureInfo.InvariantCulture, out weight)) throw new FormatException("Invalid weight.");
                rewards.Add(new OdysseyLootEntry(item.GetAttribute("id"), weight));
            }
            foreach (XmlElement item in Children(sections[2])) { Shape(item, "Claim", "site", "reward"); if (Children(item).Count != 0) throw new FormatException("Unexpected content."); history.Add(new OdysseyLootClaim(item.GetAttribute("site"), item.GetAttribute("reward"))); }
            OdysseyRelicExpeditionLootModel result = new OdysseyRelicExpeditionLootModel(packs, rewards, history);
            if (!String.Equals(result.Digest(), expectedDigest, StringComparison.Ordinal)) throw new InvalidDataException("Digest mismatch.");
            return result;
        }
    }
}
