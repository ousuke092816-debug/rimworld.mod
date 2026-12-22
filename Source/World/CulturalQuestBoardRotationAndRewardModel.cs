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
    public sealed class CulturalBoardQuest
    {
        public string Id { get; private set; }
        public string RequiredItem { get; private set; }
        public int RequiredCount { get; private set; }
        public int Silver { get; private set; }
        public string BonusItem { get; private set; }
        public int BonusCount { get; private set; }
        public int DurationDays { get; private set; }
        public bool UniqueEquipment { get; private set; }
        internal CulturalBoardQuest(string id, string item, int count, int silver, string bonus, int bonusCount, int duration, bool equipment)
        { Id = "INH_Quest_" + id; RequiredItem = item; RequiredCount = count; Silver = silver; BonusItem = bonus; BonusCount = bonusCount; DurationDays = duration; UniqueEquipment = equipment; }
    }

    public sealed class CulturalBoardItem
    {
        public string Id { get; private set; }
        public long Count { get; private set; }
        public CulturalBoardItem(string id, long count)
        {
            CulturalQuestBoardRotationAndRewardModel.CheckToken(id, "id");
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            Id = id; Count = count;
        }
    }

    public sealed class CulturalBoardActiveQuest
    {
        public string Id { get; private set; }
        public int AcceptedDay { get; private set; }
        public int DeadlineDay { get; private set; }
        internal CulturalBoardActiveQuest(string id, int day, int deadline)
        { Id = id; AcceptedDay = day; DeadlineDay = deadline; }
    }

    internal sealed class CulturalBoardEvent
    {
        internal readonly string Kind, Quest;
        internal readonly int Day;
        internal CulturalBoardEvent(string kind, string quest, int day) { Kind = kind; Quest = quest; Day = day; }
    }

    // Independent accounting model. A season is 15 days, with three consecutive
    // catalogue entries offered per season, repeating every four seasons. Accepted
    // quests survive rotation but expire at the start of their deadline day.
    // Equipment already in stock suppresses its bonus; consumables remain stackable.
    // These rotation and uniqueness rules are model assumptions, not game integration.
    public sealed class CulturalQuestBoardRotationAndRewardModel
    {
        public const int SeasonDays = 15;
        public const int MaxDay = 1000000;
        public const int MaxEvents = 4096;
        private static readonly ReadOnlyCollection<CulturalBoardQuest> catalog = MakeCatalog();
        private readonly SortedDictionary<string, long> initial;
        private readonly SortedDictionary<string, long> inventory;
        private readonly SortedDictionary<string, CulturalBoardActiveQuest> active;
        private readonly SortedSet<string> completed;
        private readonly SortedSet<string> dlcs;
        private readonly List<CulturalBoardEvent> events;
        private int day;

        private static ReadOnlyCollection<CulturalBoardQuest> MakeCatalog()
        {
            List<CulturalBoardQuest> q = new List<CulturalBoardQuest>();
            q.Add(new CulturalBoardQuest("Starmound", "Steel", 35, 260, "INH_App_StarmoundMantle", 1, 15, true));
            q.Add(new CulturalBoardQuest("Irontree", "WoodLog", 60, 240, "MedicineIndustrial", 5, 15, false));
            q.Add(new CulturalBoardQuest("Forge", "Steel", 45, 300, "ComponentIndustrial", 4, 15, false));
            q.Add(new CulturalBoardQuest("Whitecrown", "Silver", 120, 280, "INH_App_WhitecrownCoat", 1, 15, true));
            q.Add(new CulturalBoardQuest("Tidering", "WoodLog", 50, 260, "Chemfuel", 60, 15, false));
            q.Add(new CulturalBoardQuest("Skymark", "Steel", 40, 290, "Plasteel", 25, 15, false));
            q.Add(new CulturalBoardQuest("CoalitionCouncil", "Silver", 180, 420, "Gold", 25, 20, false));
            q.Add(new CulturalBoardQuest("CoalitionRelief", "WoodLog", 80, 380, "MealSurvivalPack", 15, 20, false));
            q.Add(new CulturalBoardQuest("CoalitionDefense", "Steel", 75, 450, "ComponentIndustrial", 6, 20, false));
            q.Add(new CulturalBoardQuest("SwarmSurvey", "Silver", 150, 480, "Plasteel", 35, 25, false));
            q.Add(new CulturalBoardQuest("SwarmPurification", "Steel", 90, 550, "MedicineIndustrial", 8, 25, false));
            q.Add(new CulturalBoardQuest("SwarmRecovery", "WoodLog", 90, 520, "INH_Exch_CoastalScoutGear", 1, 25, true));
            return q.AsReadOnly();
        }
        public static ReadOnlyCollection<CulturalBoardQuest> Catalog { get { return catalog; } }
        internal static void CheckToken(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Invalid token length.", name);
            foreach (char c in value)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid token.", name);
        }
        private static void CheckDlc(string value)
        {
            if (value == null) throw new ArgumentNullException("dlc");
            if (value != "Royalty" && value != "Ideology" && value != "Biotech" && value != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
        }
        public CulturalQuestBoardRotationAndRewardModel(IEnumerable<CulturalBoardItem> startingInventory, IEnumerable<string> enabledDlcs)
        {
            if (startingInventory == null) throw new ArgumentNullException("startingInventory");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            initial = new SortedDictionary<string, long>(StringComparer.Ordinal);
            inventory = new SortedDictionary<string, long>(StringComparer.Ordinal);
            active = new SortedDictionary<string, CulturalBoardActiveQuest>(StringComparer.Ordinal);
            completed = new SortedSet<string>(StringComparer.Ordinal);
            dlcs = new SortedSet<string>(StringComparer.Ordinal);
            events = new List<CulturalBoardEvent>();
            foreach (CulturalBoardItem item in startingInventory)
            {
                if (item == null) throw new ArgumentException("Null inventory entry.", "startingInventory");
                if (initial.Count >= 256 || initial.ContainsKey(item.Id)) throw new ArgumentException("Duplicate or excessive inventory.", "startingInventory");
                initial.Add(item.Id, item.Count); inventory.Add(item.Id, item.Count);
            }
            foreach (string dlc in enabledDlcs)
            { CheckDlc(dlc); if (!dlcs.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs"); }
        }
        private CulturalQuestBoardRotationAndRewardModel(CulturalQuestBoardRotationAndRewardModel source)
        {
            initial = new SortedDictionary<string, long>(source.initial, StringComparer.Ordinal);
            inventory = new SortedDictionary<string, long>(source.inventory, StringComparer.Ordinal);
            active = new SortedDictionary<string, CulturalBoardActiveQuest>(source.active, StringComparer.Ordinal);
            completed = new SortedSet<string>(source.completed, StringComparer.Ordinal);
            dlcs = new SortedSet<string>(source.dlcs, StringComparer.Ordinal);
            events = new List<CulturalBoardEvent>(source.events); day = source.day;
        }
        public int Day { get { return day; } }
        public int Season { get { return day / SeasonDays; } }
        public ReadOnlyCollection<string> EnabledDlcs { get { return new List<string>(dlcs).AsReadOnly(); } }
        public ReadOnlyCollection<string> Completed { get { return new List<string>(completed).AsReadOnly(); } }
        public ReadOnlyCollection<CulturalBoardActiveQuest> Active { get { return new List<CulturalBoardActiveQuest>(active.Values).AsReadOnly(); } }
        public ReadOnlyCollection<CulturalBoardItem> Inventory
        {
            get { List<CulturalBoardItem> items = new List<CulturalBoardItem>(); foreach (KeyValuePair<string, long> p in inventory) items.Add(new CulturalBoardItem(p.Key, p.Value)); return items.AsReadOnly(); }
        }
        public ReadOnlyCollection<CulturalBoardQuest> Offered
        {
            get { List<CulturalBoardQuest> offered = new List<CulturalBoardQuest>(); int start = (Season % 4) * 3; for (int i = 0; i < 3; i++) if (!completed.Contains(catalog[start + i].Id)) offered.Add(catalog[start + i]); return offered.AsReadOnly(); }
        }
        public long Count(string id) { CheckToken(id, "id"); long count; return inventory.TryGetValue(id, out count) ? count : 0; }
        public static CulturalBoardQuest Find(string id)
        {
            CheckToken(id, "id"); foreach (CulturalBoardQuest q in catalog) if (q.Id == id) return q;
            throw new ArgumentException("Unknown quest.", "id");
        }
        private void CheckEventDay(int eventDay)
        {
            if (eventDay < day || eventDay > MaxDay) throw new ArgumentOutOfRangeException("eventDay");
            if (events.Count >= MaxEvents) throw new InvalidOperationException("Event limit reached.");
        }
        private void SetDay(int value)
        {
            day = value;
            List<string> expired = new List<string>();
            foreach (CulturalBoardActiveQuest q in active.Values) if (q.DeadlineDay <= day) expired.Add(q.Id);
            foreach (string id in expired) active.Remove(id);
        }
        public CulturalQuestBoardRotationAndRewardModel AdvanceTo(int eventDay)
        {
            CheckEventDay(eventDay);
            if (eventDay == day) throw new ArgumentException("Day must advance.", "eventDay");
            CulturalQuestBoardRotationAndRewardModel next = new CulturalQuestBoardRotationAndRewardModel(this);
            next.SetDay(eventDay); next.events.Add(new CulturalBoardEvent("advance", "", eventDay)); return next;
        }
        public CulturalQuestBoardRotationAndRewardModel Accept(string id)
        {
            CulturalBoardQuest q = Find(id); CheckEventDay(day);
            bool offered = false; foreach (CulturalBoardQuest entry in Offered) if (entry.Id == id) offered = true;
            if (!offered || active.ContainsKey(id) || active.Count >= 3) throw new InvalidOperationException("Quest cannot be accepted.");
            CulturalQuestBoardRotationAndRewardModel next = new CulturalQuestBoardRotationAndRewardModel(this);
            next.active.Add(id, new CulturalBoardActiveQuest(id, day, checked(day + q.DurationDays)));
            next.events.Add(new CulturalBoardEvent("accept", id, day)); return next;
        }
        public CulturalQuestBoardRotationAndRewardModel Abandon(string id)
        {
            Find(id); CheckEventDay(day);
            if (!active.ContainsKey(id)) throw new InvalidOperationException("Quest is not active.");
            CulturalQuestBoardRotationAndRewardModel next = new CulturalQuestBoardRotationAndRewardModel(this);
            next.active.Remove(id); next.events.Add(new CulturalBoardEvent("abandon", id, day)); return next;
        }
        public CulturalQuestBoardRotationAndRewardModel Complete(string id)
        {
            CulturalBoardQuest q = Find(id); CheckEventDay(day);
            if (!active.ContainsKey(id)) throw new InvalidOperationException("Quest is not active.");
            if (Count(q.RequiredItem) < q.RequiredCount) throw new InvalidOperationException("Insufficient inventory.");
            CulturalQuestBoardRotationAndRewardModel next = new CulturalQuestBoardRotationAndRewardModel(this);
            next.inventory[q.RequiredItem] = next.Count(q.RequiredItem) - q.RequiredCount;
            next.inventory["Silver"] = checked(next.Count("Silver") + q.Silver);
            if (!q.UniqueEquipment || next.Count(q.BonusItem) == 0)
                next.inventory[q.BonusItem] = checked(next.Count(q.BonusItem) + q.BonusCount);
            next.active.Remove(id); next.completed.Add(id); next.events.Add(new CulturalBoardEvent("complete", id, day)); return next;
        }
        internal IEnumerable<KeyValuePair<string, long>> Initial { get { return initial; } }
        internal IEnumerable<CulturalBoardEvent> Events { get { return events; } }
    }

    // Digest covers canonical UTF-8 state, and detects corruption rather than authenticating it.
    public static class CulturalQuestBoardRotationAndRewardXml
    {
        private static string Number(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Body(CulturalQuestBoardRotationAndRewardModel model)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("State"); w.WriteStartElement("Dlcs");
                foreach (string dlc in model.EnabledDlcs) { w.WriteStartElement("Dlc"); w.WriteAttributeString("id", dlc); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("Inventory");
                foreach (KeyValuePair<string, long> item in model.Initial) { w.WriteStartElement("Item"); w.WriteAttributeString("id", item.Key); w.WriteAttributeString("count", Number(item.Value)); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("Events");
                foreach (CulturalBoardEvent e in model.Events) { w.WriteStartElement("Event"); w.WriteAttributeString("kind", e.Kind); w.WriteAttributeString("quest", e.Quest); w.WriteAttributeString("day", Number(e.Day)); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(CulturalQuestBoardRotationAndRewardModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (SHA256 hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes("CulturalQuestBoardRotationAndReward-v1:" + Body(model)))).Replace("-", "").ToLowerInvariant();
        }
        public static string Encode(CulturalQuestBoardRotationAndRewardModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            return "<CulturalQuestBoard version=\"1\" digest=\"" + Digest(model) + "\">" + Body(model) + "</CulturalQuestBoard>";
        }
        private static XmlElement Element(XmlNode node, string name, params string[] attributes)
        {
            XmlElement e = node as XmlElement;
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attributes.Length) throw new FormatException("Invalid element: " + name);
            foreach (string a in attributes) if (!e.HasAttribute(a)) throw new FormatException("Missing attribute: " + a);
            return e;
        }
        private static long ParseNumber(string text)
        {
            long n; if (!Int64.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out n) || Number(n) != text) throw new FormatException("Invalid number."); return n;
        }
        public static CulturalQuestBoardRotationAndRewardModel Decode(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.IgnoreWhitespace = true;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            if (doc.ChildNodes.Count != 1) throw new FormatException("Unexpected document content.");
            XmlElement root = Element(doc.DocumentElement, "CulturalQuestBoard", "version", "digest");
            if (root.GetAttribute("version") != "1" || root.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            XmlElement state = Element(root.FirstChild, "State");
            if (state.ChildNodes.Count != 3) throw new FormatException("Invalid state.");
            XmlElement dlcList = Element(state.ChildNodes[0], "Dlcs");
            XmlElement itemList = Element(state.ChildNodes[1], "Inventory");
            XmlElement eventList = Element(state.ChildNodes[2], "Events");
            List<string> dlcs = new List<string>(); List<CulturalBoardItem> items = new List<CulturalBoardItem>();
            foreach (XmlNode node in dlcList.ChildNodes) { XmlElement e = Element(node, "Dlc", "id"); if (e.HasChildNodes) throw new FormatException("Invalid DLC entry."); dlcs.Add(e.GetAttribute("id")); }
            foreach (XmlNode node in itemList.ChildNodes) { XmlElement e = Element(node, "Item", "id", "count"); if (e.HasChildNodes) throw new FormatException("Invalid item entry."); items.Add(new CulturalBoardItem(e.GetAttribute("id"), ParseNumber(e.GetAttribute("count")))); }
            CulturalQuestBoardRotationAndRewardModel model = new CulturalQuestBoardRotationAndRewardModel(items, dlcs);
            foreach (XmlNode node in eventList.ChildNodes)
            {
                XmlElement e = Element(node, "Event", "kind", "quest", "day"); if (e.HasChildNodes) throw new FormatException("Invalid event entry.");
                long n = ParseNumber(e.GetAttribute("day")); if (n > CulturalQuestBoardRotationAndRewardModel.MaxDay) throw new FormatException("Invalid day.");
                int eventDay = (int)n; string kind = e.GetAttribute("kind"); string quest = e.GetAttribute("quest");
                if (kind == "advance") { if (quest != "") throw new FormatException("Invalid advance."); model = model.AdvanceTo(eventDay); }
                else
                {
                    if (eventDay != model.Day) throw new FormatException("Event day mismatch.");
                    if (kind == "accept") model = model.Accept(quest);
                    else if (kind == "abandon") model = model.Abandon(quest);
                    else if (kind == "complete") model = model.Complete(quest);
                    else throw new FormatException("Unknown event.");
                }
            }
            if (!String.Equals(root.GetAttribute("digest"), Digest(model), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
