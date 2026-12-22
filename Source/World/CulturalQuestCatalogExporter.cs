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
    public enum CulturalQuestCategory { Culture, Coalition, Purification }
    public enum CulturalQuestStatus { Offered, Accepted, Completed, Failed, Expired }

    public sealed class CulturalQuestDefinition
    {
        public string DefName { get; private set; }
        public CulturalQuestCategory Category { get; private set; }
        public string Culture { get; private set; }
        public string TitleEn { get; private set; }
        public string TitleJa { get; private set; }
        public string DescriptionEn { get; private set; }
        public string DescriptionJa { get; private set; }
        public int Reward { get; private set; }
        public string TitleKey { get { return DefName + "_Title"; } }
        public string DescriptionKey { get { return DefName + "_Description"; } }
        internal CulturalQuestDefinition(string id, CulturalQuestCategory category, string culture, string en, string ja, string descriptionEn, string descriptionJa, int reward)
        { DefName = "INH_Quest_" + id; Category = category; Culture = culture; TitleEn = en; TitleJa = ja; DescriptionEn = descriptionEn; DescriptionJa = descriptionJa; Reward = reward; }
    }

    public static class CulturalQuestCatalogExporter
    {
        private static readonly ReadOnlyCollection<CulturalQuestDefinition> definitions = Create();
        public static ReadOnlyCollection<CulturalQuestDefinition> Definitions { get { return definitions; } }
        private static ReadOnlyCollection<CulturalQuestDefinition> Create()
        {
            List<CulturalQuestDefinition> d = new List<CulturalQuestDefinition>();
            d.Add(new CulturalQuestDefinition("Starmound", CulturalQuestCategory.Culture, "Starmound", "Starmound gathering", "星墓の集い", "Support the Starmound gathering.", "星墓の集いを支援する。", 100));
            d.Add(new CulturalQuestDefinition("Irontree", CulturalQuestCategory.Culture, "Irontree", "Irontree supplies", "鉄樹の物資", "Deliver supplies to Irontree.", "鉄樹へ物資を届ける。", 100));
            d.Add(new CulturalQuestDefinition("Forge", CulturalQuestCategory.Culture, "Forge", "Forge commission", "炉の依頼", "Help fulfill a Forge commission.", "炉の依頼達成を助ける。", 100));
            d.Add(new CulturalQuestDefinition("Whitecrown", CulturalQuestCategory.Culture, "Whitecrown", "Whitecrown envoy", "白冠の使節", "Support a Whitecrown envoy.", "白冠の使節を支援する。", 100));
            d.Add(new CulturalQuestDefinition("Tidering", CulturalQuestCategory.Culture, "Tidering", "Tidering exchange", "潮環の交易", "Assist a Tidering exchange.", "潮環の交易を助ける。", 100));
            d.Add(new CulturalQuestDefinition("Skymark", CulturalQuestCategory.Culture, "Skymark", "Skymark survey", "空標の調査", "Assist a Skymark survey.", "空標の調査を助ける。", 100));
            d.Add(new CulturalQuestDefinition("CoalitionCouncil", CulturalQuestCategory.Coalition, "", "Council of six", "六国評議会", "Support a council of all six nations.", "六国すべての評議会を支援する。", 200));
            d.Add(new CulturalQuestDefinition("CoalitionRelief", CulturalQuestCategory.Coalition, "", "Coalition relief", "連合の救援", "Coordinate relief among the six nations.", "六国間の救援を調整する。", 200));
            d.Add(new CulturalQuestDefinition("CoalitionDefense", CulturalQuestCategory.Coalition, "", "Coalition defense", "連合防衛", "Support the six nations' joint defense.", "六国の共同防衛を支援する。", 200));
            d.Add(new CulturalQuestDefinition("SwarmSurvey", CulturalQuestCategory.Purification, "", "Swarm survey", "還元群の調査", "Survey a Reduction Swarm site for purification.", "還元群の浄化に向けて拠点を調査する。", 300));
            d.Add(new CulturalQuestDefinition("SwarmPurification", CulturalQuestCategory.Purification, "", "Site purification", "拠点の浄化", "Purify a Reduction Swarm site.", "還元群の拠点を浄化する。", 300));
            d.Add(new CulturalQuestDefinition("SwarmRecovery", CulturalQuestCategory.Purification, "", "Purified land recovery", "浄化地の復興", "Help recover land purified of the Reduction Swarm.", "還元群を浄化した土地の復興を助ける。", 300));
            return d.AsReadOnly();
        }
        public static CulturalQuestDefinition Find(string defName)
        { foreach (CulturalQuestDefinition d in definitions) if (d.DefName == defName) return d; throw new ArgumentException("Unknown quest definition.", "defName"); }
        private static string WriteXml(Action<XmlWriter> write)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, s)) { write(w); } return b.ToString();
        }
        // Valid RimWorld 1.7 QuestScriptDef skeletons with rule packs and terminal QuestNode_End (rootSelectionWeight=0 until director spawns).
        public static string ExportQuestScriptDefs()
        {
            return WriteXml(delegate(XmlWriter w) {
                w.WriteStartElement("Defs");
                foreach (CulturalQuestDefinition d in definitions) {
                    w.WriteStartElement("QuestScriptDef"); w.WriteElementString("defName", d.DefName);
                    w.WriteElementString("rootSelectionWeight", "0"); w.WriteElementString("expireDaysRange", "4~8");
                    w.WriteStartElement("questNameRules"); w.WriteStartElement("rulesStrings");
                    w.WriteElementString("li", "questName->" + d.TitleEn);
                    w.WriteEndElement(); w.WriteEndElement();
                    w.WriteStartElement("questDescriptionRules"); w.WriteStartElement("rulesStrings");
                    w.WriteElementString("li", "questDescription->" + d.DescriptionEn);
                    w.WriteEndElement(); w.WriteEndElement();
                    w.WriteStartElement("root"); w.WriteAttributeString("Class", "QuestNode_Sequence");
                    w.WriteStartElement("nodes");
                    w.WriteStartElement("li"); w.WriteAttributeString("Class", "QuestNode_End"); w.WriteEndElement();
                    w.WriteEndElement(); w.WriteEndElement();
                    w.WriteEndElement();
                } w.WriteEndElement();
            });
        }
        public static string ExportKeyedXml(string language)
        {
            if (language != "en" && language != "ja") throw new ArgumentException("Language must be en or ja.", "language");
            return WriteXml(delegate(XmlWriter w) {
                w.WriteStartElement("LanguageData"); foreach (CulturalQuestDefinition d in definitions) {
                    w.WriteElementString(d.TitleKey, language == "en" ? d.TitleEn : d.TitleJa);
                    w.WriteElementString(d.DescriptionKey, language == "en" ? d.DescriptionEn : d.DescriptionJa);
                } w.WriteEndElement();
            });
        }
    }

    public sealed class CulturalQuestInstance
    {
        public string Id { get; private set; }
        public CulturalQuestDefinition Definition { get; private set; }
        public int OfferedDay { get; private set; }
        public int DeadlineDay { get; private set; }
        public CulturalQuestStatus Status { get; internal set; }
        public string PayoutCauseKey { get; internal set; }
        internal CulturalQuestInstance(string id, CulturalQuestDefinition definition, int day, int deadline)
        { Id = id; Definition = definition; OfferedDay = day; DeadlineDay = deadline; Status = CulturalQuestStatus.Offered; PayoutCauseKey = ""; }
    }
    internal sealed class CulturalQuestEvent
    { internal string Kind, Id, Definition, Cause; internal int Day, Deadline; }

    public sealed class CulturalQuestLifecycle
    {
        public const int MaxEvents = 10000;
        private readonly Dictionary<string, CulturalQuestInstance> quests = new Dictionary<string, CulturalQuestInstance>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> causes = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<CulturalQuestEvent> events = new List<CulturalQuestEvent>();
        private int currentDay;
        private int totalReward;
        public int CurrentDay { get { return currentDay; } }
        public int TotalReward { get { return totalReward; } }
        public string StateDigest { get { return CulturalQuestStateXmlCodec.Digest(this); } }
        internal IList<CulturalQuestEvent> Events { get { return events.AsReadOnly(); } }
        internal static void Token(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Length > 128) throw new ArgumentException("Invalid identifier.");
            foreach (char c in value) if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid identifier.");
        }
        private void CheckDay(int day) { if (day < currentDay) throw new ArgumentOutOfRangeException("day"); if (events.Count >= MaxEvents) throw new InvalidOperationException("Event limit reached."); }
        public CulturalQuestInstance Get(string id) { Token(id); CulturalQuestInstance q; if (!quests.TryGetValue(id, out q)) throw new ArgumentException("Unknown quest.", "id"); return q; }
        private void Add(string kind, string id, string def, int day, int deadline, string cause)
        { events.Add(new CulturalQuestEvent { Kind = kind, Id = id, Definition = def, Day = day, Deadline = deadline, Cause = cause }); currentDay = day; }
        public CulturalQuestInstance Offer(string id, string defName, int day, int deadlineDay)
        {
            Token(id); CheckDay(day); if (deadlineDay <= day) throw new ArgumentOutOfRangeException("deadlineDay");
            if (quests.ContainsKey(id)) throw new InvalidOperationException("Duplicate quest instance.");
            CulturalQuestDefinition d = CulturalQuestCatalogExporter.Find(defName);
            CulturalQuestInstance q = new CulturalQuestInstance(id, d, day, deadlineDay); quests.Add(id, q); Add("offer", id, defName, day, deadlineDay, ""); return q;
        }
        public void Accept(string id, int day)
        { CheckDay(day); CulturalQuestInstance q = Get(id); if (q.Status != CulturalQuestStatus.Offered || day >= q.DeadlineDay) throw new InvalidOperationException("Quest cannot be accepted."); q.Status = CulturalQuestStatus.Accepted; Add("accept", id, "", day, 0, ""); }
        public bool Complete(string id, string causeKey, int day)
        {
            Token(causeKey); CulturalQuestInstance q = Get(id); string owner;
            if (causes.TryGetValue(causeKey, out owner)) { if (owner == id && q.Status == CulturalQuestStatus.Completed) return false; throw new InvalidOperationException("Payout cause already used."); }
            CheckDay(day); if (q.Status != CulturalQuestStatus.Accepted || day >= q.DeadlineDay) throw new InvalidOperationException("Quest cannot be completed.");
            int next = checked(totalReward + q.Definition.Reward); causes.Add(causeKey, id); totalReward = next; q.PayoutCauseKey = causeKey; q.Status = CulturalQuestStatus.Completed; Add("complete", id, "", day, 0, causeKey); return true;
        }
        public void Fail(string id, int day)
        { CheckDay(day); CulturalQuestInstance q = Get(id); if (q.Status != CulturalQuestStatus.Accepted || day >= q.DeadlineDay) throw new InvalidOperationException("Quest cannot fail."); q.Status = CulturalQuestStatus.Failed; Add("fail", id, "", day, 0, ""); }
        public void Expire(string id, int day)
        { CheckDay(day); CulturalQuestInstance q = Get(id); if ((q.Status != CulturalQuestStatus.Offered && q.Status != CulturalQuestStatus.Accepted) || day < q.DeadlineDay) throw new InvalidOperationException("Quest cannot expire."); q.Status = CulturalQuestStatus.Expired; Add("expire", id, "", day, 0, ""); }
    }

    public static class CulturalQuestStateXmlCodec
    {
        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Body(CulturalQuestLifecycle model)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, s)) {
                w.WriteStartElement("Events"); foreach (CulturalQuestEvent e in model.Events) {
                    w.WriteStartElement("Event"); w.WriteAttributeString("kind", e.Kind); w.WriteAttributeString("id", e.Id);
                    w.WriteAttributeString("def", e.Definition); w.WriteAttributeString("day", Number(e.Day));
                    w.WriteAttributeString("deadline", Number(e.Deadline)); w.WriteAttributeString("cause", e.Cause); w.WriteEndElement();
                } w.WriteEndElement();
            } return b.ToString();
        }
        public static string Digest(CulturalQuestLifecycle model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes("CulturalQuestState-v1:" + Body(model)))).Replace("-", "").ToLowerInvariant();
        }
        public static string Encode(CulturalQuestLifecycle model)
        { if (model == null) throw new ArgumentNullException("model"); return "<CulturalQuestState version=\"1\" digest=\"" + Digest(model) + "\">" + Body(model) + "</CulturalQuestState>"; }
        private static int ParseNumber(string value)
        { int n; if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || Number(n) != value) throw new FormatException("Invalid number."); return n; }
        public static CulturalQuestLifecycle Decode(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml"); if (xml.Length > 4000000) throw new FormatException("State too large.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "CulturalQuestState" || root.GetAttribute("version") != "1" || root.Attributes.Count != 2 || root.ChildNodes.Count != 1) throw new FormatException("Invalid state root.");
            XmlElement items = root.FirstChild as XmlElement;
            if (items == null || items.Name != "Events" || items.Attributes.Count != 0 || items.ChildNodes.Count > CulturalQuestLifecycle.MaxEvents) throw new FormatException("Invalid event list.");
            CulturalQuestLifecycle model = new CulturalQuestLifecycle();
            foreach (XmlNode node in items.ChildNodes) {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "Event" || e.Attributes.Count != 6 || e.HasChildNodes || !e.HasAttribute("kind") || !e.HasAttribute("id") || !e.HasAttribute("def") || !e.HasAttribute("day") || !e.HasAttribute("deadline") || !e.HasAttribute("cause")) throw new FormatException("Invalid event.");
                string kind = e.GetAttribute("kind"), id = e.GetAttribute("id"), def = e.GetAttribute("def"), cause = e.GetAttribute("cause");
                int day = ParseNumber(e.GetAttribute("day")), deadline = ParseNumber(e.GetAttribute("deadline"));
                if (kind == "offer" && cause == "") model.Offer(id, def, day, deadline);
                else if (kind == "accept" && def == "" && cause == "" && deadline == 0) model.Accept(id, day);
                else if (kind == "complete" && def == "" && deadline == 0) { if (!model.Complete(id, cause, day)) throw new FormatException("Duplicate completion."); }
                else if (kind == "fail" && def == "" && cause == "" && deadline == 0) model.Fail(id, day);
                else if (kind == "expire" && def == "" && cause == "" && deadline == 0) model.Expire(id, day);
                else throw new FormatException("Invalid event fields.");
            }
            if (xml != Encode(model)) throw new FormatException("Noncanonical or corrupted state.");
            return model;
        }
    }
}
