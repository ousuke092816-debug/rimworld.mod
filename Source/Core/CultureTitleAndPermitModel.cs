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
    public enum CulturalPermit { EnvoyEscort, EmergencyRationDrop, TradeTariffWaiver, GarrisonReinforcement }

    public sealed class CulturalTitle
    {
        public string Culture { get; private set; }
        public int Tier { get; private set; }
        public string DefName { get; private set; }
        public string English { get; private set; }
        public string Japanese { get; private set; }
        public int FavorCost { get { return Tier * 5; } }
        internal CulturalTitle(string culture, int tier, string english, string japanese)
        { Culture = culture; Tier = tier; DefName = "INH_Title_" + culture + "_" + tier.ToString(CultureInfo.InvariantCulture); English = english; Japanese = japanese; }
    }

    public static class CulturalTitleCatalogue
    {
        public static ReadOnlyCollection<CulturalTitle> Create()
        {
            string[] cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
            string[,] en = { { "Stone Keeper", "Archive Warden", "High Archivist" }, { "Root Keeper", "Grove Warden", "Elder of the Grove" }, { "Forge Keeper", "Forge Warden", "Master of the Forge" }, { "Crown Envoy", "Crown Steward", "High Steward" }, { "Tide Keeper", "Harbor Warden", "Tide Councillor" }, { "Sky Envoy", "Sky Warden", "Sky Councillor" } };
            string[,] ja = { { "石守", "記録守", "大記録官" }, { "根守", "森守", "森の長老" }, { "炉守", "鍛冶守", "鍛冶の長" }, { "王冠の使者", "王冠の執政", "大執政" }, { "潮守", "港守", "潮の評議員" }, { "空の使者", "空守", "空の評議員" } };
            List<CulturalTitle> result = new List<CulturalTitle>();
            for (int i = 0; i < cultures.Length; i++) for (int j = 0; j < 3; j++) result.Add(new CulturalTitle(cultures[i], j + 1, en[i, j], ja[i, j]));
            return result.AsReadOnly();
        }
        public static CulturalTitle Find(string culture, int tier)
        { foreach (CulturalTitle t in Create()) if (t.Culture == culture && t.Tier == tier) return t; throw new ArgumentException("Unknown culture or title tier."); }
    }

    public sealed class CulturalTitleEvent
    {
        public string Kind { get; private set; }
        public string Cause { get; private set; }
        public string Value { get; private set; }
        public long Tick { get; private set; }
        internal CulturalTitleEvent(string kind, string cause, string value, long tick) { Kind = kind; Cause = cause; Value = value; Tick = tick; }
    }

    // One instance represents one actor's standing in one culture. Values are model policy, not vanilla rules.
    public sealed class CultureTitleAndPermitModel
    {
        private readonly List<CulturalTitleEvent> events = new List<CulturalTitleEvent>();
        private readonly Dictionary<CulturalPermit, long> nextPermit = new Dictionary<CulturalPermit, long>();
        public string ActorId { get; private set; }
        public string Culture { get; private set; }
        public int Favor { get; private set; }
        public int Tier { get; private set; }
        public ReadOnlyCollection<CulturalTitleEvent> History { get { return events.AsReadOnly(); } }
        public CultureTitleAndPermitModel(string actorId, string culture)
        { Token(actorId); CulturalTitleCatalogue.Find(culture, 1); ActorId = actorId; Culture = culture; }
        private static void Token(string value)
        { if (String.IsNullOrEmpty(value) || value.Length > 128) throw new ArgumentException("Invalid identifier."); foreach (char c in value) if (!(Char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid identifier."); }
        public static int PermitCost(CulturalPermit permit)
        { switch (permit) { case CulturalPermit.EnvoyEscort: return 3; case CulturalPermit.EmergencyRationDrop: return 4; case CulturalPermit.TradeTariffWaiver: return 2; case CulturalPermit.GarrisonReinforcement: return 6; default: throw new ArgumentOutOfRangeException("permit"); } }
        public static long PermitCooldown(CulturalPermit permit)
        { PermitCost(permit); return permit == CulturalPermit.GarrisonReinforcement ? 120000L : 60000L; }
        private bool Begin(string kind, string cause, string value, long tick)
        {
            Token(cause); if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            foreach (CulturalTitleEvent e in events) if (e.Cause == cause) { if (e.Kind == kind && e.Value == value && e.Tick == tick) return false; throw new InvalidOperationException("CauseConflict"); }
            if (events.Count > 0 && tick < events[events.Count - 1].Tick) throw new InvalidOperationException("TickRegression"); return true;
        }
        public void GrantFavor(string cause, int amount, long tick)
        { string value = amount.ToString(CultureInfo.InvariantCulture); if (!Begin("Favor", cause, value, tick)) return; if (amount <= 0 || amount > Int32.MaxValue - Favor) throw new ArgumentOutOfRangeException("amount"); Favor += amount; events.Add(new CulturalTitleEvent("Favor", cause, value, tick)); }
        public void EarnNextTitle(string cause, bool royaltyActive, long tick)
        {
            string value = (Tier + 1).ToString(CultureInfo.InvariantCulture);
            // Retry is identified before computing the next tier.
            foreach (CulturalTitleEvent e in events) if (e.Cause == cause && e.Kind == "Title" && e.Tick == tick) return;
            if (!Begin("Title", cause, value, tick)) return;
            if (!royaltyActive) throw new InvalidOperationException("RoyaltyInactive");
            CulturalTitle title = CulturalTitleCatalogue.Find(Culture, Tier + 1); if (Favor < title.FavorCost) throw new InvalidOperationException("InsufficientFavor");
            Favor -= title.FavorCost; Tier++; events.Add(new CulturalTitleEvent("Title", cause, value, tick));
        }
        public void RequestPermit(string cause, CulturalPermit permit, bool royaltyActive, long tick)
        {
            int cost = PermitCost(permit); string value = permit.ToString(); if (!Begin("Permit", cause, value, tick)) return;
            if (!royaltyActive) throw new InvalidOperationException("RoyaltyInactive"); if (Tier == 0) throw new InvalidOperationException("TitleRequired");
            long next; if (nextPermit.TryGetValue(permit, out next) && tick < next) throw new InvalidOperationException("Cooldown");
            if (Favor < cost) throw new InvalidOperationException("InsufficientFavor");
            long available = checked(tick + PermitCooldown(permit)); Favor -= cost; nextPermit[permit] = available; events.Add(new CulturalTitleEvent("Permit", cause, value, tick));
        }
        public long NextPermitTick(CulturalPermit permit) { PermitCost(permit); long tick; return nextPermit.TryGetValue(permit, out tick) ? tick : 0L; }
        public string StateDigest { get { return CultureTitleAndPermitXmlCodec.Digest(this); } }
    }

    public static class CultureTitleAndPermitXmlCodec
    {
        private static string Canonical(CultureTitleAndPermitModel model)
        {
            StringBuilder b = new StringBuilder();
            Append(b, "1"); Append(b, model.ActorId); Append(b, model.Culture);
            foreach (CulturalTitleEvent e in model.History) { Append(b, e.Kind); Append(b, e.Cause); Append(b, e.Value); Append(b, e.Tick.ToString(CultureInfo.InvariantCulture)); }
            return b.ToString();
        }
        private static void Append(StringBuilder b, string value) { b.Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(value); }
        public static string Digest(CultureTitleAndPermitModel model)
        { if (model == null) throw new ArgumentNullException("model"); using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Canonical(model))); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); } }
        public static string Serialize(CultureTitleAndPermitModel model)
        {
            if (model == null) throw new ArgumentNullException("model"); StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = true;
            using (XmlWriter w = XmlWriter.Create(b, s)) { w.WriteStartElement("CultureTitleState"); w.WriteAttributeString("format", "1"); w.WriteAttributeString("actor", model.ActorId); w.WriteAttributeString("culture", model.Culture); w.WriteAttributeString("count", model.History.Count.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("digest", Digest(model));
                foreach (CulturalTitleEvent e in model.History) { w.WriteStartElement("Event"); w.WriteAttributeString("kind", e.Kind); w.WriteAttributeString("cause", e.Cause); w.WriteAttributeString("value", e.Value); w.WriteAttributeString("tick", e.Tick.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); } w.WriteEndElement(); }
            return b.ToString();
        }
        private static void Attributes(XmlElement e, params string[] names)
        { if (e.Attributes.Count != names.Length) throw new FormatException("Invalid attributes."); foreach (XmlAttribute a in e.Attributes) if (a.NamespaceURI.Length != 0 || Array.IndexOf(names, a.Name) < 0) throw new FormatException("Invalid attribute."); foreach (string n in names) if (!e.HasAttribute(n)) throw new FormatException("Missing attribute."); }
        public static CultureTitleAndPermitModel Deserialize(string xml, string expectedActor, string expectedCulture)
        {
            if (xml == null) throw new ArgumentNullException("xml"); XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null; XmlDocument d = new XmlDocument(); d.XmlResolver = null; d.PreserveWhitespace = true;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, s)) d.Load(reader);
            foreach (XmlNode n in d.ChildNodes) if (n.NodeType != XmlNodeType.Element && n.NodeType != XmlNodeType.Whitespace && n.NodeType != XmlNodeType.XmlDeclaration) throw new FormatException("Unexpected document content.");
            XmlElement root = d.DocumentElement; if (root == null || root.Name != "CultureTitleState" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root."); Attributes(root, "format", "actor", "culture", "count", "digest");
            if (root.GetAttribute("format") != "1" || (expectedActor != null && root.GetAttribute("actor") != expectedActor) || (expectedCulture != null && root.GetAttribute("culture") != expectedCulture)) throw new FormatException("State identity mismatch.");
            int count; if (!Int32.TryParse(root.GetAttribute("count"), NumberStyles.None, CultureInfo.InvariantCulture, out count) || count < 0 || count.ToString(CultureInfo.InvariantCulture) != root.GetAttribute("count")) throw new FormatException("Invalid count.");
            CultureTitleAndPermitModel model = new CultureTitleAndPermitModel(root.GetAttribute("actor"), root.GetAttribute("culture")); int seen = 0;
            foreach (XmlNode n in root.ChildNodes) { if (n.NodeType == XmlNodeType.Whitespace || n.NodeType == XmlNodeType.SignificantWhitespace) continue; XmlElement e = n as XmlElement; if (e == null || e.Name != "Event" || e.NamespaceURI.Length != 0 || e.HasChildNodes) throw new FormatException("Invalid event."); Attributes(e, "kind", "cause", "value", "tick");
                long tick; string tickText = e.GetAttribute("tick"); if (!Int64.TryParse(tickText, NumberStyles.None, CultureInfo.InvariantCulture, out tick) || tick < 0 || tick.ToString(CultureInfo.InvariantCulture) != tickText) throw new FormatException("Invalid tick.");
                string kind = e.GetAttribute("kind"), value = e.GetAttribute("value"), cause = e.GetAttribute("cause"); int before = model.History.Count;
                if (kind == "Favor") { int amount; if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out amount) || amount.ToString(CultureInfo.InvariantCulture) != value) throw new FormatException("Invalid favor."); model.GrantFavor(cause, amount, tick); }
                else if (kind == "Title") { if (value != (model.Tier + 1).ToString(CultureInfo.InvariantCulture)) throw new FormatException("Invalid tier."); model.EarnNextTitle(cause, true, tick); }
                else if (kind == "Permit") { CulturalPermit permit; if (!Enum.TryParse<CulturalPermit>(value, false, out permit) || !Enum.IsDefined(typeof(CulturalPermit), permit) || permit.ToString() != value) throw new FormatException("Invalid permit."); model.RequestPermit(cause, permit, true, tick); }
                else throw new FormatException("Unknown event."); if (model.History.Count != before + 1) throw new FormatException("Duplicate cause."); seen++; }
            if (seen != count || !String.Equals(root.GetAttribute("digest"), Digest(model), StringComparison.Ordinal)) throw new FormatException("Count or digest mismatch."); return model;
        }
    }

    public static class CultureTitleXmlExporter
    {
        public static string ExportRoyalTitleDefs()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = true;
            using (XmlWriter w = XmlWriter.Create(b, s)) { w.WriteStartElement("Defs"); foreach (CulturalTitle t in CulturalTitleCatalogue.Create()) { w.WriteStartElement("RoyalTitleDef"); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Royalty"); w.WriteElementString("defName", t.DefName); w.WriteElementString("label", t.English); w.WriteElementString("description", t.English + " of " + t.Culture + "."); w.WriteStartElement("tags"); w.WriteElementString("li", "INH_Title_" + t.Culture); w.WriteEndElement(); w.WriteElementString("awardThought", "GainedTitle"); w.WriteElementString("lostThought", "LostTitle"); w.WriteElementString("seniority", (t.Tier * 100).ToString(CultureInfo.InvariantCulture)); w.WriteElementString("favorCost", t.FavorCost.ToString(CultureInfo.InvariantCulture)); w.WriteElementString("changeHeirQuestPoints", (800 + t.Tier * 400).ToString(CultureInfo.InvariantCulture)); w.WriteElementString("awardWorkerClass", "RoyalTitleAwardWorker_Instant"); w.WriteEndElement(); } w.WriteEndElement(); } return b.ToString();
        }
        public static string ExportKeyed(bool japanese)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = true;
            using (XmlWriter w = XmlWriter.Create(b, s)) { w.WriteStartElement("LanguageData"); foreach (CulturalTitle t in CulturalTitleCatalogue.Create()) w.WriteElementString(t.DefName, japanese ? t.Japanese : t.English);
                string[] en = { "Envoy escort", "Emergency ration drop", "Trade tariff waiver", "Garrison reinforcement" }; string[] ja = { "使節護衛", "緊急食糧投下", "交易関税免除", "守備隊増援" };
                for (int i = 0; i < en.Length; i++) w.WriteElementString("INH_Permit_" + ((CulturalPermit)i).ToString(), japanese ? ja[i] : en[i]); w.WriteEndElement(); } return b.ToString();
        }
    }
}
