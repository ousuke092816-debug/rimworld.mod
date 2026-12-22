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
    // The catalogue is a snapshot of the board's published quantities, not a game adapter.
    public sealed class CulturalEconomyQuest
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public string RequiredItem { get; private set; }
        public int RequiredCount { get; private set; }
        public int RewardSilver { get; private set; }
        public string BonusItem { get; private set; }
        public int BonusCount { get; private set; }
        public int Goodwill { get; private set; }
        public int DurationDays { get; private set; }
        internal CulturalEconomyQuest(string id, string culture, string item, int count, int silver, string bonus, int bonusCount, int goodwill, int duration)
        { Id = "INH_Quest_" + id; Culture = culture; RequiredItem = item; RequiredCount = count; RewardSilver = silver; BonusItem = bonus; BonusCount = bonusCount; Goodwill = goodwill; DurationDays = duration; }
    }

    public sealed class CulturalEconomyItem
    {
        public string Item { get; private set; }
        public long Count { get; private set; }
        public CulturalEconomyItem(string item, long count)
        {
            CulturalQuestEconomyModel.ValidateToken(item, "item");
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            Item = item; Count = count;
        }
    }

    public sealed class CulturalEconomyQuestSnapshot
    {
        public string Id { get; private set; }
        public int AcceptedDay { get; private set; }
        public int DeadlineDay { get; private set; }
        internal CulturalEconomyQuestSnapshot(string id, int accepted, int deadline)
        { Id = id; AcceptedDay = accepted; DeadlineDay = deadline; }
    }

    public sealed class CulturalEconomySnapshot
    {
        public int Day { get; private set; }
        public ReadOnlyCollection<CulturalEconomyItem> Inventory { get; private set; }
        public ReadOnlyCollection<CulturalEconomyQuestSnapshot> Active { get; private set; }
        public ReadOnlyCollection<string> Completed { get; private set; }
        public ReadOnlyDictionary<string, int> Goodwill { get; private set; }
        internal CulturalEconomySnapshot(int day, List<CulturalEconomyItem> inventory, List<CulturalEconomyQuestSnapshot> active, List<string> completed, Dictionary<string, int> goodwill)
        { Day = day; Inventory = inventory.AsReadOnly(); Active = active.AsReadOnly(); Completed = completed.AsReadOnly(); Goodwill = new ReadOnlyDictionary<string, int>(goodwill); }
    }

    internal sealed class CulturalEconomyEvent
    {
        internal string Kind, Quest, Cause;
        internal int Day;
        internal CulturalEconomyEvent(string kind, string quest, string cause, int day)
        { Kind = kind; Quest = quest; Cause = cause; Day = day; }
    }

    // One board has a finite catalogue: every definition pays at most once, even after reload.
    // Inventory and goodwill are local accounting projections; external transfers are out of scope.
    public sealed class CulturalQuestEconomyModel
    {
        public const int MaxActive = 3;
        public const int MaxEvents = 4096;
        private static readonly string[] cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly ReadOnlyCollection<CulturalEconomyQuest> catalog = MakeCatalog();
        private readonly SortedDictionary<string, long> initial = new SortedDictionary<string, long>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, long> inventory = new SortedDictionary<string, long>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, CulturalEconomyQuestSnapshot> active = new SortedDictionary<string, CulturalEconomyQuestSnapshot>(StringComparer.Ordinal);
        private readonly SortedSet<string> completed = new SortedSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> causes = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> goodwill = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<CulturalEconomyEvent> events = new List<CulturalEconomyEvent>();
        private int day;
        public static ReadOnlyCollection<CulturalEconomyQuest> Catalog { get { return catalog; } }
        internal SortedDictionary<string, long> Initial { get { return initial; } }
        internal IList<CulturalEconomyEvent> Events { get { return events.AsReadOnly(); } }

        private static ReadOnlyCollection<CulturalEconomyQuest> MakeCatalog()
        {
            List<CulturalEconomyQuest> q = new List<CulturalEconomyQuest>();
            q.Add(new CulturalEconomyQuest("Starmound", "starmound", "Steel", 35, 260, "INH_Apparel_StarmoundRobe", 1, 12, 15));
            q.Add(new CulturalEconomyQuest("Irontree", "irontree", "WoodLog", 60, 240, "MedicineIndustrial", 5, 12, 15));
            q.Add(new CulturalEconomyQuest("Forge", "forge", "Steel", 45, 300, "ComponentIndustrial", 4, 12, 15));
            q.Add(new CulturalEconomyQuest("Whitecrown", "whitecrown", "Silver", 120, 280, "INH_Apparel_WhitecrownCoat", 1, 12, 15));
            q.Add(new CulturalEconomyQuest("Tidering", "tidering", "WoodLog", 50, 260, "Chemfuel", 60, 12, 15));
            q.Add(new CulturalEconomyQuest("Skymark", "skymark", "Steel", 40, 290, "Plasteel", 25, 12, 15));
            q.Add(new CulturalEconomyQuest("CoalitionCouncil", "", "Silver", 180, 420, "Gold", 25, 6, 20));
            q.Add(new CulturalEconomyQuest("CoalitionRelief", "", "WoodLog", 80, 380, "MealSurvivalPack", 15, 6, 20));
            q.Add(new CulturalEconomyQuest("CoalitionDefense", "", "Steel", 75, 450, "ComponentIndustrial", 6, 6, 20));
            q.Add(new CulturalEconomyQuest("SwarmSurvey", "", "Silver", 150, 480, "Plasteel", 35, 8, 25));
            q.Add(new CulturalEconomyQuest("SwarmPurification", "", "Steel", 90, 550, "MedicineIndustrial", 8, 8, 25));
            q.Add(new CulturalEconomyQuest("SwarmRecovery", "", "WoodLog", 90, 520, "INH_Exch_CoastalScoutGear", 1, 8, 25));
            return q.AsReadOnly();
        }
        internal static void ValidateToken(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Invalid token.", name);
            string forbidden = new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' });
            if (value.IndexOf(forbidden, StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported token.", name);
            foreach (char c in value)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid token.", name);
        }
        public CulturalQuestEconomyModel(IEnumerable<CulturalEconomyItem> startingInventory)
        {
            if (startingInventory == null) throw new ArgumentNullException("startingInventory");
            foreach (CulturalEconomyItem item in startingInventory)
            {
                if (item == null) throw new ArgumentException("Null inventory item.", "startingInventory");
                if (initial.ContainsKey(item.Item)) throw new ArgumentException("Duplicate inventory item.", "startingInventory");
                if (initial.Count >= 256) throw new ArgumentException("Too many inventory items.", "startingInventory");
                initial.Add(item.Item, item.Count); inventory.Add(item.Item, item.Count);
            }
            foreach (string culture in cultures) goodwill.Add(culture, 0);
        }
        public static CulturalEconomyQuest Find(string id)
        {
            ValidateToken(id, "id");
            foreach (CulturalEconomyQuest q in catalog) if (q.Id == id) return q;
            throw new ArgumentException("Unknown quest.", "id");
        }
        private void CheckEvent(int eventDay)
        {
            if (eventDay < day || eventDay < 0) throw new ArgumentOutOfRangeException("eventDay");
            if (events.Count >= MaxEvents) throw new InvalidOperationException("Event limit reached.");
        }
        private void Record(string kind, string id, string cause, int eventDay)
        { events.Add(new CulturalEconomyEvent(kind, id, cause, eventDay)); day = eventDay; }
        public void Accept(string id, int eventDay)
        {
            CulturalEconomyQuest q = Find(id); CheckEvent(eventDay);
            if (active.ContainsKey(id) || completed.Contains(id)) throw new InvalidOperationException("Quest already active or completed.");
            if (active.Count >= MaxActive) throw new InvalidOperationException("Active quest limit reached.");
            int deadline = checked(eventDay + q.DurationDays);
            active.Add(id, new CulturalEconomyQuestSnapshot(id, eventDay, deadline)); Record("accept", id, "", eventDay);
        }
        public void Abandon(string id, int eventDay)
        {
            Find(id); CheckEvent(eventDay);
            if (!active.ContainsKey(id)) throw new InvalidOperationException("Quest is not active.");
            active.Remove(id); Record("abandon", id, "", eventDay);
        }
        public void Complete(string id, string cause, int eventDay)
        {
            CulturalEconomyQuest q = Find(id); ValidateToken(cause, "cause"); CheckEvent(eventDay);
            CulturalEconomyQuestSnapshot a;
            if (!active.TryGetValue(id, out a) || eventDay >= a.DeadlineDay) throw new InvalidOperationException("Quest is not active or has expired.");
            if (causes.Contains(cause)) throw new InvalidOperationException("Completion cause already used.");
            long required = Count(q.RequiredItem);
            if (required < q.RequiredCount) throw new InvalidOperationException("Insufficient inventory.");
            // Calculate all results before changing state; silver may itself be the delivered item.
            long silver = Count("Silver");
            if (q.RequiredItem == "Silver") silver -= q.RequiredCount;
            silver = checked(silver + q.RewardSilver);
            long bonus = checked(Count(q.BonusItem) + q.BonusCount);
            Dictionary<string, int> nextGoodwill = new Dictionary<string, int>(goodwill, StringComparer.Ordinal);
            foreach (string c in cultures) if (q.Culture == "" || q.Culture == c) nextGoodwill[c] = checked(nextGoodwill[c] + q.Goodwill);
            if (q.RequiredItem != "Silver") inventory[q.RequiredItem] = required - q.RequiredCount;
            inventory["Silver"] = silver; inventory[q.BonusItem] = bonus;
            foreach (string c in cultures) goodwill[c] = nextGoodwill[c];
            active.Remove(id); completed.Add(id); causes.Add(cause); Record("complete", id, cause, eventDay);
        }
        public long Count(string item)
        {
            ValidateToken(item, "item"); long value;
            return inventory.TryGetValue(item, out value) ? value : 0;
        }
        public CulturalEconomySnapshot Snapshot()
        {
            List<CulturalEconomyItem> items = new List<CulturalEconomyItem>();
            foreach (KeyValuePair<string, long> entry in inventory) items.Add(new CulturalEconomyItem(entry.Key, entry.Value));
            return new CulturalEconomySnapshot(day, items, new List<CulturalEconomyQuestSnapshot>(active.Values), new List<string>(completed), new Dictionary<string, int>(goodwill, StringComparer.Ordinal));
        }
    }

    public static class CulturalQuestEconomyXml
    {
        private const int MaxXml = 4000000;
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Body(CulturalQuestEconomyModel model)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("State"); w.WriteStartElement("Inventory");
                foreach (KeyValuePair<string, long> item in model.Initial)
                { w.WriteStartElement("Item"); w.WriteAttributeString("id", item.Key); w.WriteAttributeString("count", Number(item.Value)); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("Events");
                foreach (CulturalEconomyEvent e in model.Events)
                { w.WriteStartElement("Event"); w.WriteAttributeString("kind", e.Kind); w.WriteAttributeString("quest", e.Quest); w.WriteAttributeString("cause", e.Cause); w.WriteAttributeString("day", Number(e.Day)); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(CulturalQuestEconomyModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes("CulturalQuestEconomy-v1:" + Body(model)))).Replace("-", "").ToLowerInvariant();
        }
        public static string Encode(CulturalQuestEconomyModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            return "<CulturalQuestEconomy version=\"1\" digest=\"" + Digest(model) + "\">" + Body(model) + "</CulturalQuestEconomy>";
        }
        private static long ParseNumber(string value)
        {
            long n; if (!Int64.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || Number(n) != value) throw new FormatException("Invalid number."); return n;
        }
        private static XmlElement Element(XmlNode node, string name, int attributes, int children)
        {
            XmlElement e = node as XmlElement;
            if (e == null || e.Name != name || e.Attributes.Count != attributes || (children >= 0 && e.ChildNodes.Count != children)) throw new FormatException("Invalid XML structure.");
            return e;
        }
        private static string Attr(XmlElement e, string name)
        { if (!e.HasAttribute(name)) throw new FormatException("Missing XML attribute."); return e.GetAttribute(name); }
        public static CulturalQuestEconomyModel Decode(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > MaxXml) throw new FormatException("State too large.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = MaxXml;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = Element(doc.DocumentElement, "CulturalQuestEconomy", 2, 1);
            if (Attr(root, "version") != "1") throw new FormatException("Unsupported version.");
            Attr(root, "digest"); XmlElement state = Element(root.FirstChild, "State", 0, 2);
            XmlElement items = Element(state.FirstChild, "Inventory", 0, -1);
            XmlElement log = Element(state.LastChild, "Events", 0, -1);
            if (items.ChildNodes.Count > 256 || log.ChildNodes.Count > CulturalQuestEconomyModel.MaxEvents) throw new FormatException("State limit exceeded.");
            List<CulturalEconomyItem> starting = new List<CulturalEconomyItem>();
            foreach (XmlNode node in items.ChildNodes)
            { XmlElement item = Element(node, "Item", 2, 0); starting.Add(new CulturalEconomyItem(Attr(item, "id"), ParseNumber(Attr(item, "count")))); }
            CulturalQuestEconomyModel model = new CulturalQuestEconomyModel(starting);
            foreach (XmlNode node in log.ChildNodes)
            {
                XmlElement e = Element(node, "Event", 4, 0);
                string kind = Attr(e, "kind"), id = Attr(e, "quest"), cause = Attr(e, "cause"); long n = ParseNumber(Attr(e, "day"));
                if (n > Int32.MaxValue) throw new FormatException("Invalid day."); int eventDay = (int)n;
                if (kind == "accept" && cause == "") model.Accept(id, eventDay);
                else if (kind == "abandon" && cause == "") model.Abandon(id, eventDay);
                else if (kind == "complete") model.Complete(id, cause, eventDay);
                else throw new FormatException("Invalid event.");
            }
            if (!String.Equals(xml, Encode(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupted state.");
            return model;
        }
    }
}
