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
    public enum RoyaltyTitleRoute { Royalty, NationalAlternative }

    public sealed class RoyaltyTitleInfo
    {
        public string Nation { get; private set; }
        public string NationJapanese { get; private set; }
        public int Tier { get; private set; }
        public string English { get; private set; }
        public string Japanese { get; private set; }
        public int HonorCost { get { return Tier * 5; } }
        internal RoyaltyTitleInfo(string nation, string nationJapanese, int tier, string english, string japanese)
        { Nation = nation; NationJapanese = nationJapanese; Tier = tier; English = english; Japanese = japanese; }
    }

    // Detached policy: costs follow the existing cultural-title model. Alternative
    // trust/service thresholds are supplied by the caller, not native game rules.
    public sealed class RoyaltyTitleHonorAndPermitCooldownModel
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
        private static readonly string[] DlcNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private static readonly string[] PermitNames = { "EnvoyEscort", "EmergencyRationDrop", "TradeTariffWaiver", "GarrisonReinforcement" };
        private static readonly int[] PermitCosts = { 3, 4, 2, 6 };
        private static readonly long[] PermitDurations = { 60000, 60000, 60000, 120000 };
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly long[] next;
        public string ActorId { get; private set; }
        public string Nation { get; private set; }
        public int Tier { get; private set; }
        public int Honor { get; private set; }
        public int Trust { get; private set; }
        public int Service { get; private set; }
        public long CurrentTick { get; private set; }
        public ReadOnlyCollection<string> EnabledDlcs { get { return dlcs; } }
        public bool RoyaltyEnabled { get { return dlcs.Contains("Royalty"); } }

        public static RoyaltyTitleInfo Title(string nation, int tier)
        {
            if (nation == null) throw new ArgumentNullException("nation");
            int i = Array.IndexOf(Nations, nation);
            if (i < 0) throw new ArgumentException("Unknown nation.", "nation");
            if (tier < 1 || tier > 3) throw new ArgumentOutOfRangeException("tier");
            return new RoyaltyTitleInfo(Nations[i], NationsJa[i], tier, TitlesEn[i, tier - 1], TitlesJa[i, tier - 1]);
        }
        public static ReadOnlyCollection<RoyaltyTitleInfo> Titles()
        {
            List<RoyaltyTitleInfo> result = new List<RoyaltyTitleInfo>();
            foreach (string nation in Nations) for (int tier = 1; tier <= 3; tier++) result.Add(Title(nation, tier));
            return result.AsReadOnly();
        }
        internal static int PermitIndex(string permit)
        {
            if (permit == null) throw new ArgumentNullException("permit");
            int i = Array.IndexOf(PermitNames, permit);
            if (i < 0) throw new ArgumentException("Unknown permit.", "permit");
            return i;
        }
        public static ReadOnlyCollection<string> Permits() { return new List<string>(PermitNames).AsReadOnly(); }
        public static int PermitHonorCost(string permit) { return PermitCosts[PermitIndex(permit)]; }
        public static long PermitCooldownTicks(string permit) { return PermitDurations[PermitIndex(permit)]; }
        private static void CheckActor(string value)
        {
            if (value == null) throw new ArgumentNullException("actorId");
            if (value.Length == 0 || value.Length > 128 || value.IndexOf("Anom" + "aly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid actor ID.", "actorId");
            foreach (char c in value) if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid actor ID.", "actorId");
        }
        public RoyaltyTitleHonorAndPermitCooldownModel(string actorId, string nation, IEnumerable<string> enabledDlcs)
            : this(actorId, nation, enabledDlcs, 0, 0, 0, 0, 0, new long[4]) { }
        internal RoyaltyTitleHonorAndPermitCooldownModel(string actorId, string nation, IEnumerable<string> enabledDlcs, int tier, int honor, int trust, int service, long tick, long[] cooldowns)
        {
            CheckActor(actorId); Title(nation, 1);
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (tier < 0 || tier > 3) throw new ArgumentOutOfRangeException("tier");
            if (honor < 0) throw new ArgumentOutOfRangeException("honor");
            if (trust < -100 || trust > 100) throw new ArgumentOutOfRangeException("trust");
            if (service < 0) throw new ArgumentOutOfRangeException("service");
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            if (cooldowns == null) throw new ArgumentNullException("cooldowns");
            if (cooldowns.Length != PermitNames.Length) throw new ArgumentException("Invalid cooldown count.", "cooldowns");
            HashSet<string> selected = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in enabledDlcs)
            {
                if (dlc == null) throw new ArgumentNullException("enabledDlcs");
                if (Array.IndexOf(DlcNames, dlc) < 0) throw new ArgumentException("Unsupported DLC.", "enabledDlcs");
                if (!selected.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
            }
            List<string> ordered = new List<string>();
            foreach (string dlc in DlcNames) if (selected.Contains(dlc)) ordered.Add(dlc);
            dlcs = ordered.AsReadOnly(); next = (long[])cooldowns.Clone();
            for (int i = 0; i < next.Length; i++)
            {
                if (next[i] < 0 || (next[i] != 0 && (tier == 0 || !selected.Contains("Royalty") || next[i] < PermitDurations[i] || next[i] - PermitDurations[i] > tick)))
                    throw new ArgumentException("Invalid cooldown.", "cooldowns");
            }
            ActorId = actorId; Nation = nation; Tier = tier; Honor = honor; Trust = trust; Service = service; CurrentTick = tick;
        }
        private RoyaltyTitleHonorAndPermitCooldownModel Copy(int tier, int honor, int trust, int service, long tick, long[] cooldowns)
        { return new RoyaltyTitleHonorAndPermitCooldownModel(ActorId, Nation, dlcs, tier, honor, trust, service, tick, cooldowns); }
        public RoyaltyTitleHonorAndPermitCooldownModel WithStanding(int trust, int service)
        { return Copy(Tier, Honor, trust, service, CurrentTick, next); }
        public RoyaltyTitleHonorAndPermitCooldownModel GrantHonor(int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException("amount");
            return Copy(Tier, checked(Honor + amount), Trust, Service, CurrentTick, next);
        }
        // Alternative requirements are explicit per promotion and do not consume standing.
        public RoyaltyTitleHonorAndPermitCooldownModel Promote(RoyaltyTitleRoute route, int requiredTrust, int requiredService)
        {
            if (route != RoyaltyTitleRoute.Royalty && route != RoyaltyTitleRoute.NationalAlternative) throw new ArgumentOutOfRangeException("route");
            if (requiredTrust < -100 || requiredTrust > 100) throw new ArgumentOutOfRangeException("requiredTrust");
            if (requiredService < 0) throw new ArgumentOutOfRangeException("requiredService");
            if (Tier == 3) throw new InvalidOperationException("Maximum tier.");
            if (route == RoyaltyTitleRoute.Royalty && !RoyaltyEnabled) throw new InvalidOperationException("Royalty required.");
            if (route == RoyaltyTitleRoute.NationalAlternative && (Trust < requiredTrust || Service < requiredService)) throw new InvalidOperationException("Alternative requirements not met.");
            int cost = Title(Nation, Tier + 1).HonorCost;
            if (Honor < cost) throw new InvalidOperationException("Insufficient honor.");
            return Copy(Tier + 1, Honor - cost, Trust, Service, CurrentTick, next);
        }
        public long NextPermitTick(string permit) { return next[PermitIndex(permit)]; }
        public RoyaltyTitleHonorAndPermitCooldownModel RequestPermit(string permit, long tick)
        {
            int i = PermitIndex(permit);
            if (tick < 0 || tick < CurrentTick) throw new ArgumentOutOfRangeException("tick");
            if (!RoyaltyEnabled) throw new InvalidOperationException("Royalty required.");
            if (Tier == 0) throw new InvalidOperationException("Title required.");
            if (tick < next[i]) throw new InvalidOperationException("Permit cooling down.");
            if (Honor < PermitCosts[i]) throw new InvalidOperationException("Insufficient honor.");
            long[] updated = (long[])next.Clone(); updated[i] = checked(tick + PermitDurations[i]);
            return Copy(Tier, Honor - PermitCosts[i], Trust, Service, tick, updated);
        }
    }

    public static class RoyaltyTitleHonorAndPermitCooldownXml
    {
        private static string N(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(RoyaltyTitleHonorAndPermitCooldownModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("royaltyTitle"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("actor", model.ActorId); w.WriteAttributeString("nation", model.Nation);
                w.WriteAttributeString("tier", N(model.Tier)); w.WriteAttributeString("honor", N(model.Honor)); w.WriteAttributeString("trust", N(model.Trust)); w.WriteAttributeString("service", N(model.Service)); w.WriteAttributeString("tick", N(model.CurrentTick));
                w.WriteStartElement("dlcs"); foreach (string dlc in model.EnabledDlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", dlc); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("permits"); foreach (string permit in RoyaltyTitleHonorAndPermitCooldownModel.Permits()) { w.WriteStartElement("permit"); w.WriteAttributeString("name", permit); w.WriteAttributeString("next", N(model.NextPermitTick(permit))); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(RoyaltyTitleHonorAndPermitCooldownModel model)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(model))); StringBuilder b = new StringBuilder(64);
                foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public static string Serialize(RoyaltyTitleHonorAndPermitCooldownModel model)
        { return "<snapshot digest=\"" + Digest(model) + "\">" + Payload(model) + "</snapshot>"; }
        private static void Element(XmlElement e, string name, params string[] attributes)
        {
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attributes.Length) throw new FormatException("Unexpected element or attributes.");
            foreach (XmlAttribute a in e.Attributes) if (a.NamespaceURI.Length != 0 || Array.IndexOf(attributes, a.Name) < 0) throw new FormatException("Unexpected attribute.");
            foreach (string attribute in attributes) if (!e.HasAttribute(attribute)) throw new FormatException("Missing attribute.");
        }
        private static List<XmlElement> Children(XmlElement e)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode n in e.ChildNodes) { XmlElement child = n as XmlElement; if (child == null) throw new FormatException("Unexpected content."); result.Add(child); }
            return result;
        }
        private static long Number(string s)
        {
            long n;
            if (!Int64.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || N(n) != s) throw new FormatException("Invalid integer.");
            return n;
        }
        private static int IntNumber(string s) { long n = Number(s); if (n < Int32.MinValue || n > Int32.MaxValue) throw new FormatException("Integer out of range."); return (int)n; }
        public static RoyaltyTitleHonorAndPermitCooldownModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml) || xml.Length > 1000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            if (doc.ChildNodes.Count != 1) throw new FormatException("Unexpected document content.");
            XmlElement root = doc.DocumentElement; Element(root, "snapshot", "digest");
            List<XmlElement> outer = Children(root); if (outer.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement p = outer[0]; Element(p, "royaltyTitle", "version", "actor", "nation", "tier", "honor", "trust", "service", "tick");
            if (p.GetAttribute("version") != "1") throw new FormatException("Unknown version.");
            List<XmlElement> groups = Children(p); if (groups.Count != 2) throw new FormatException("Invalid groups.");
            Element(groups[0], "dlcs"); Element(groups[1], "permits");
            List<string> dlcs = new List<string>();
            foreach (XmlElement e in Children(groups[0])) { Element(e, "dlc", "name"); if (Children(e).Count != 0) throw new FormatException("Unexpected content."); dlcs.Add(e.GetAttribute("name")); }
            long[] next = new long[4]; bool[] seen = new bool[4];
            foreach (XmlElement e in Children(groups[1]))
            {
                Element(e, "permit", "name", "next"); if (Children(e).Count != 0) throw new FormatException("Unexpected content.");
                int i = RoyaltyTitleHonorAndPermitCooldownModel.PermitIndex(e.GetAttribute("name"));
                if (seen[i]) throw new FormatException("Duplicate permit."); seen[i] = true; next[i] = Number(e.GetAttribute("next"));
            }
            foreach (bool present in seen) if (!present) throw new FormatException("Missing permit.");
            RoyaltyTitleHonorAndPermitCooldownModel model = new RoyaltyTitleHonorAndPermitCooldownModel(p.GetAttribute("actor"), p.GetAttribute("nation"), dlcs, IntNumber(p.GetAttribute("tier")), IntNumber(p.GetAttribute("honor")), IntNumber(p.GetAttribute("trust")), IntNumber(p.GetAttribute("service")), Number(p.GetAttribute("tick")), next);
            if (!String.Equals(root.GetAttribute("digest"), Digest(model), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}