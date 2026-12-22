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
    // These costs and durations follow the existing cultural-title model; they are
    // offline policy, not a claim about the native Royalty rules or integration.
    public sealed class RoyalPrivilegeTitle
    {
        public string Nation { get; private set; }
        public string NationJapanese { get; private set; }
        public int Tier { get; private set; }
        public string English { get; private set; }
        public string Japanese { get; private set; }
        public int RequiredFavor { get { return Tier * 5; } }
        internal RoyalPrivilegeTitle(string nation, string nationJapanese, int tier, string english, string japanese)
        { Nation = nation; NationJapanese = nationJapanese; Tier = tier; English = english; Japanese = japanese; }
    }

    public sealed class RoyalPrivilegePermit
    {
        public string Id { get; private set; }
        public string English { get; private set; }
        public string Japanese { get; private set; }
        public int FavorCost { get; private set; }
        public long CooldownTicks { get; private set; }
        internal RoyalPrivilegePermit(string id, string english, string japanese, int cost, long cooldown)
        { Id = id; English = english; Japanese = japanese; FavorCost = cost; CooldownTicks = cooldown; }
    }

    public static class RoyalTitlePrivilegeMatrixModel
    {
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] NationsJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[,] TitlesEn = {
            { "Stone Keeper", "Archive Warden", "High Archivist" }, { "Root Keeper", "Grove Warden", "Elder of the Grove" },
            { "Forge Keeper", "Forge Warden", "Master of the Forge" }, { "Crown Envoy", "Crown Steward", "High Steward" },
            { "Tide Keeper", "Harbor Warden", "Tide Councillor" }, { "Sky Envoy", "Sky Warden", "Sky Councillor" } };
        private static readonly string[,] TitlesJa = {
            { "石守", "記録守", "大記録官" }, { "根守", "森守", "森の長老" },
            { "炉守", "鍛冶守", "鍛冶の長" }, { "王冠の使者", "王冠の執政", "大執政" },
            { "潮守", "港守", "潮の評議員" }, { "空の使者", "空守", "空の評議員" } };
        private static readonly RoyalPrivilegePermit[] Permits = {
            new RoyalPrivilegePermit("EnvoyEscort", "Envoy escort", "使節護衛", 3, 60000),
            new RoyalPrivilegePermit("EmergencyRationDrop", "Emergency ration drop", "緊急食糧投下", 4, 60000),
            new RoyalPrivilegePermit("TradeTariffWaiver", "Trade tariff waiver", "交易関税免除", 2, 60000),
            new RoyalPrivilegePermit("GarrisonReinforcement", "Garrison reinforcement", "守備隊増援", 6, 120000) };

        internal static void Token(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.Length == 0 || value.Length > 128 || value.IndexOf("Anom" + "aly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid identifier.", parameter);
            foreach (char c in value) if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.') throw new ArgumentException("Invalid identifier.", parameter);
        }
        public static RoyalPrivilegeTitle Title(string nation, int tier)
        {
            Token(nation, "nation");
            if (tier < 1 || tier > 3) throw new ArgumentOutOfRangeException("tier");
            int index = Array.IndexOf(Nations, nation);
            if (index < 0) throw new ArgumentException("Unknown nation.", "nation");
            return new RoyalPrivilegeTitle(Nations[index], NationsJa[index], tier, TitlesEn[index, tier - 1], TitlesJa[index, tier - 1]);
        }
        public static ReadOnlyCollection<RoyalPrivilegeTitle> Titles()
        {
            List<RoyalPrivilegeTitle> result = new List<RoyalPrivilegeTitle>();
            foreach (string nation in Nations) for (int tier = 1; tier <= 3; tier++) result.Add(Title(nation, tier));
            return result.AsReadOnly();
        }
        public static ReadOnlyCollection<RoyalPrivilegePermit> Support() { return new List<RoyalPrivilegePermit>(Permits).AsReadOnly(); }
        public static RoyalPrivilegePermit Permit(string id)
        {
            Token(id, "id");
            foreach (RoyalPrivilegePermit permit in Permits) if (permit.Id == id) return permit;
            throw new ArgumentException("Unknown permit.", "id");
        }
        internal static string[] ValidateDlc(IEnumerable<string> dlcs)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                Token(dlc, "dlcs");
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unknown DLC.", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
            }
            string[] result = new string[seen.Count]; seen.CopyTo(result); Array.Sort(result, StringComparer.Ordinal); return result;
        }
    }

    // A snapshot belongs to one actor and one nation. Inactive Royalty is a
    // validated inert state: all operations return the same unchanged snapshot.
    public sealed class RoyalPrivilegeSnapshot
    {
        private readonly string[] dlcs;
        private readonly long[] next;
        public string ActorId { get; private set; }
        public string Nation { get; private set; }
        public int Tier { get; private set; }
        public int Favor { get; private set; }
        public bool RoyaltyActive { get { return Array.IndexOf(dlcs, "Royalty") >= 0; } }
        public ReadOnlyCollection<string> Dlcs { get { return Array.AsReadOnly((string[])dlcs.Clone()); } }

        public RoyalPrivilegeSnapshot(string actorId, string nation, IEnumerable<string> dlcs)
            : this(actorId, nation, dlcs, 0, 0, new long[4]) { }
        internal RoyalPrivilegeSnapshot(string actorId, string nation, IEnumerable<string> dlcs, int tier, int favor, long[] nextTicks)
        {
            RoyalTitlePrivilegeMatrixModel.Token(actorId, "actorId");
            RoyalTitlePrivilegeMatrixModel.Title(nation, 1);
            if (tier < 0 || tier > 3) throw new ArgumentOutOfRangeException("tier");
            if (favor < 0) throw new ArgumentOutOfRangeException("favor");
            if (nextTicks == null) throw new ArgumentNullException("nextTicks");
            if (nextTicks.Length != 4) throw new ArgumentException("Invalid cooldown count.", "nextTicks");
            this.dlcs = RoyalTitlePrivilegeMatrixModel.ValidateDlc(dlcs);
            this.next = (long[])nextTicks.Clone();
            ReadOnlyCollection<RoyalPrivilegePermit> supports = RoyalTitlePrivilegeMatrixModel.Support();
            for (int i = 0; i < this.next.Length; i++)
                if (this.next[i] < 0 || (this.next[i] != 0 && (tier == 0 || this.next[i] < supports[i].CooldownTicks))) throw new ArgumentException("Invalid cooldown.", "nextTicks");
            if (!RoyaltyActive && (tier != 0 || favor != 0)) throw new ArgumentException("Inactive Royalty requires an inert state.");
            ActorId = actorId; Nation = nation; Tier = tier; Favor = favor;
        }
        private static int PermitIndex(string id)
        {
            RoyalTitlePrivilegeMatrixModel.Permit(id);
            ReadOnlyCollection<RoyalPrivilegePermit> permits = RoyalTitlePrivilegeMatrixModel.Support();
            for (int i = 0; i < permits.Count; i++) if (permits[i].Id == id) return i;
            throw new ArgumentException("Unknown permit.", "id");
        }
        public long NextPermitTick(string permit) { return next[PermitIndex(permit)]; }
        public RoyalPrivilegeSnapshot GrantFavor(int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException("amount");
            if (!RoyaltyActive) return this;
            return new RoyalPrivilegeSnapshot(ActorId, Nation, dlcs, Tier, checked(Favor + amount), next);
        }
        public RoyalPrivilegeSnapshot EarnNextTitle()
        {
            if (!RoyaltyActive) return this;
            if (Tier == 3) throw new InvalidOperationException("Maximum title tier.");
            int cost = RoyalTitlePrivilegeMatrixModel.Title(Nation, Tier + 1).RequiredFavor;
            if (Favor < cost) throw new InvalidOperationException("Insufficient favor.");
            return new RoyalPrivilegeSnapshot(ActorId, Nation, dlcs, Tier + 1, Favor - cost, next);
        }
        public RoyalPrivilegeSnapshot RequestPermit(string permit, long tick)
        {
            int index = PermitIndex(permit);
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            if (!RoyaltyActive) return this;
            RoyalPrivilegePermit support = RoyalTitlePrivilegeMatrixModel.Permit(permit);
            if (Tier == 0) throw new InvalidOperationException("Title required.");
            if (tick < next[index]) throw new InvalidOperationException("Permit is cooling down.");
            if (Favor < support.FavorCost) throw new InvalidOperationException("Insufficient favor.");
            long[] updated = (long[])next.Clone(); updated[index] = checked(tick + support.CooldownTicks);
            return new RoyalPrivilegeSnapshot(ActorId, Nation, dlcs, Tier, Favor - support.FavorCost, updated);
        }
    }

    public static class RoyalPrivilegeXml
    {
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(RoyalPrivilegeSnapshot state)
        {
            if (state == null) throw new ArgumentNullException("state");
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("RoyalPrivilege"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("actor", state.ActorId); w.WriteAttributeString("nation", state.Nation);
                w.WriteAttributeString("tier", Number(state.Tier)); w.WriteAttributeString("favor", Number(state.Favor));
                foreach (string dlc in state.Dlcs) { w.WriteStartElement("Dlc"); w.WriteAttributeString("id", dlc); w.WriteEndElement(); }
                foreach (RoyalPrivilegePermit permit in RoyalTitlePrivilegeMatrixModel.Support()) { w.WriteStartElement("Permit"); w.WriteAttributeString("id", permit.Id); w.WriteAttributeString("next", Number(state.NextPermitTick(permit.Id))); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(RoyalPrivilegeSnapshot state)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(state))); StringBuilder b = new StringBuilder(64);
                foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }
        public static string Serialize(RoyalPrivilegeSnapshot state)
        {
            string payload = Payload(state);
            // The digest covers the complete canonical payload, excluding only itself.
            return payload.Insert(payload.IndexOf('>'), " digest=\"" + Digest(state) + "\"");
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Invalid attributes.");
            foreach (XmlAttribute a in element.Attributes) if (a.NamespaceURI.Length != 0 || Array.IndexOf(names, a.Name) < 0) throw new FormatException("Invalid attribute.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static long ParseNumber(string text, long max)
        {
            long number;
            if (!Int64.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number) || number < 0 || number > max || Number(number) != text) throw new FormatException("Invalid number.");
            return number;
        }
        public static RoyalPrivilegeSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 65536) throw new FormatException("Invalid XML length.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 65536;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
            using (StringReader source = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(source, settings)) document.Load(reader);
            foreach (XmlNode node in document.ChildNodes) if (node.NodeType != XmlNodeType.Element && node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.XmlDeclaration) throw new FormatException("Invalid document content.");
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "RoyalPrivilege" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, "version", "actor", "nation", "tier", "favor", "digest");
            if (root.GetAttribute("version") != "1") throw new FormatException("Invalid version.");
            int tier = (int)ParseNumber(root.GetAttribute("tier"), 3), favor = (int)ParseNumber(root.GetAttribute("favor"), Int32.MaxValue);
            List<string> dlcs = new List<string>(); Dictionary<string, long> permits = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement child = node as XmlElement;
                if (child == null || child.NamespaceURI.Length != 0 || child.HasChildNodes) throw new FormatException("Invalid child.");
                if (child.Name == "Dlc") { Attributes(child, "id"); dlcs.Add(child.GetAttribute("id")); }
                else if (child.Name == "Permit")
                {
                    Attributes(child, "id", "next"); string id = child.GetAttribute("id"); RoyalTitlePrivilegeMatrixModel.Permit(id);
                    if (permits.ContainsKey(id)) throw new FormatException("Duplicate permit.");
                    permits.Add(id, ParseNumber(child.GetAttribute("next"), Int64.MaxValue));
                }
                else throw new FormatException("Unknown child.");
            }
            ReadOnlyCollection<RoyalPrivilegePermit> supported = RoyalTitlePrivilegeMatrixModel.Support();
            if (permits.Count != supported.Count) throw new FormatException("Invalid permit count.");
            long[] next = new long[supported.Count]; for (int i = 0; i < supported.Count; i++) next[i] = permits[supported[i].Id];
            RoyalPrivilegeSnapshot result = new RoyalPrivilegeSnapshot(root.GetAttribute("actor"), root.GetAttribute("nation"), dlcs, tier, favor, next);
            if (!String.Equals(root.GetAttribute("digest"), Digest(result), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
