using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum GiftNation { Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark }
    public enum GiftCategory { Silver, Art, Woodcraft, Metalcraft, Ceremonial, Maritime, Astronomy }
    public enum GiftDiplomaticState { Peace, War, Ceasefire }

    public sealed class DiplomaticGiftReceipt
    {
        public string CauseKey { get; internal set; }
        public bool IsReparation { get; internal set; }
        public int Day { get; internal set; }
        public GiftCategory Category { get; internal set; }
        public int Quantity { get; internal set; }
        public int OccupiedCities { get; internal set; }
        public long SilverTransferred { get; internal set; }
        public long WeightedValue { get; internal set; }
        public int RelationChange { get; internal set; }
    }

    // Independent policy model; all prices, preferences and thresholds are provisional.
    public sealed class DiplomaticGiftAndFavorModel
    {
        private readonly int[] initialItems, playerItems, nationItems;
        private readonly List<DiplomaticGiftReceipt> ledger = new List<DiplomaticGiftReceipt>();
        private readonly Dictionary<string, DiplomaticGiftReceipt> causes = new Dictionary<string, DiplomaticGiftReceipt>(StringComparer.Ordinal);
        private readonly long initialPlayerSilver, initialNationSilver;
        private readonly int initialRelation, warStartDay;
        private readonly bool initialWar;
        private int lastDay, quadrum = -1, awarded;
        private long quadrumValue;
        public GiftNation Nation { get; private set; }
        public long PlayerSilver { get; private set; }
        public long NationSilver { get; private set; }
        public int Relation { get; private set; }
        public GiftDiplomaticState State { get; private set; }
        public IList<DiplomaticGiftReceipt> Ledger { get { return ledger.AsReadOnly(); } }
        public string StateDigest { get { return DiplomaticGiftFavorXmlCodec.Digest(this); } }
        internal long InitialPlayerSilver { get { return initialPlayerSilver; } }
        internal long InitialNationSilver { get { return initialNationSilver; } }
        internal int InitialRelation { get { return initialRelation; } }
        internal bool InitialWar { get { return initialWar; } }
        internal int WarStartDay { get { return warStartDay; } }
        internal int InitialItem(int i) { return initialItems[i]; }

        public DiplomaticGiftAndFavorModel(GiftNation nation, long playerSilver, long nationSilver, int[] items, int relation, bool atWar, int warStart)
        {
            if (!Enum.IsDefined(typeof(GiftNation), nation)) throw new ArgumentException("Invalid nation.");
            if (playerSilver < 0 || playerSilver > 1000000000 || nationSilver < 0 || nationSilver > 1000000000) throw new ArgumentOutOfRangeException("playerSilver");
            if (items == null || items.Length != 6) throw new ArgumentException("Six category counts required.");
            initialItems = (int[])items.Clone(); playerItems = (int[])items.Clone(); nationItems = new int[6];
            foreach (int item in items) if (item < 0 || item > 1000000) throw new ArgumentOutOfRangeException("items");
            if (relation < -100 || relation > 100 || warStart < 0 || (!atWar && warStart != 0)) throw new ArgumentOutOfRangeException("relation");
            Nation = nation; initialPlayerSilver = PlayerSilver = playerSilver; initialNationSilver = NationSilver = nationSilver;
            initialRelation = Relation = relation; initialWar = atWar; warStartDay = warStart;
            State = atWar ? GiftDiplomaticState.War : GiftDiplomaticState.Peace; lastDay = warStart;
        }
        private static void CheckCategory(GiftCategory category)
        {
            if (!Enum.IsDefined(typeof(GiftCategory), category)) throw new ArgumentException("Invalid category.");
        }
        public int PlayerItems(GiftCategory category) { CheckCategory(category); if (category == GiftCategory.Silver) throw new ArgumentException("Silver is not an item."); return playerItems[(int)category - 1]; }
        public int NationItems(GiftCategory category) { CheckCategory(category); if (category == GiftCategory.Silver) throw new ArgumentException("Silver is not an item."); return nationItems[(int)category - 1]; }
        // Each nation prefers its corresponding craft (150%) and rejects the next craft.
        public int PreferencePercent(GiftCategory category)
        {
            CheckCategory(category);
            if (category == GiftCategory.Silver) return 100;
            int index = (int)category - 1, nation = (int)Nation;
            return index == nation ? 150 : index == (nation + 1) % 6 ? 0 : 100;
        }
        private static void Key(string key)
        {
            if (String.IsNullOrWhiteSpace(key) || key != key.Trim() || key.Length > 128) throw new ArgumentException("Invalid cause key.");
            XmlConvert.VerifyXmlChars(key);
        }
        private DiplomaticGiftReceipt Existing(string key, bool reparation, int day, GiftCategory category, int quantity, int cities)
        {
            Key(key); DiplomaticGiftReceipt old;
            if (!causes.TryGetValue(key, out old)) return null;
            if (old.IsReparation != reparation || old.Day != day || old.Category != category || old.Quantity != quantity || old.OccupiedCities != cities) throw new InvalidOperationException("Cause key conflict.");
            return old;
        }
        private void Add(DiplomaticGiftReceipt receipt) { causes.Add(receipt.CauseKey, receipt); ledger.Add(receipt); lastDay = receipt.Day; }
        private static long Discount(long value)
        {
            long first = Math.Min(value, 1000), second = Math.Min(Math.Max(0, value - 1000), 2000), rest = Math.Max(0, value - 3000);
            return first * 10 + second * 5 + rest;
        }
        public DiplomaticGiftReceipt Give(string causeKey, int day, GiftCategory category, int quantity)
        {
            DiplomaticGiftReceipt prior = Existing(causeKey, false, day, category, quantity, 0); if (prior != null) return prior;
            if (ledger.Count >= 10000) throw new InvalidOperationException("Ledger is full.");
            CheckCategory(category);
            if (day < lastDay || quantity <= 0 || quantity > 1000000) throw new ArgumentOutOfRangeException("quantity");
            if (State == GiftDiplomaticState.War) throw new InvalidOperationException("Gifts are unavailable during war.");
            int preference = PreferencePercent(category); if (preference == 0) throw new InvalidOperationException("Insulting gift rejected.");
            if (category == GiftCategory.Silver ? PlayerSilver < quantity : playerItems[(int)category - 1] < quantity) throw new InvalidOperationException("Insufficient holdings.");
            int q = day / 15; long previous = q == quadrum ? quadrumValue : 0; int priorAward = q == quadrum ? awarded : 0;
            long weighted = (long)quantity * (category == GiftCategory.Silver ? 1 : 100) * preference / 100;
            long next = checked(previous + weighted);
            int target = (int)Math.Min(20L, Discount(next) / 1000); int points = Math.Max(0, target - priorAward);
            int change = Math.Min(points, 100 - Relation);
            DiplomaticGiftReceipt receipt = new DiplomaticGiftReceipt { CauseKey = causeKey, Day = day, Category = category, Quantity = quantity, WeightedValue = weighted, RelationChange = change, SilverTransferred = category == GiftCategory.Silver ? quantity : 0 };
            if (category == GiftCategory.Silver) { PlayerSilver -= quantity; NationSilver += quantity; }
            else { int i = (int)category - 1; playerItems[i] -= quantity; nationItems[i] += quantity; }
            quadrum = q; quadrumValue = next; awarded = target; Relation += change; Add(receipt); return receipt;
        }
        public long QuoteReparation(int day, int occupiedCities)
        {
            if (State != GiftDiplomaticState.War) throw new InvalidOperationException("Reparations require war.");
            if (day < lastDay || occupiedCities < 0 || occupiedCities > 10000) throw new ArgumentOutOfRangeException("day");
            return 500L + (long)(day - warStartDay) * 20 + (long)occupiedCities * 300 + Math.Max(0, -Relation) * 10L;
        }
        public DiplomaticGiftReceipt PayReparation(string causeKey, int day, int occupiedCities)
        {
            DiplomaticGiftReceipt prior = Existing(causeKey, true, day, GiftCategory.Silver, 0, occupiedCities); if (prior != null) return prior;
            if (ledger.Count >= 10000) throw new InvalidOperationException("Ledger is full.");
            long amount = QuoteReparation(day, occupiedCities);
            if (PlayerSilver < amount) throw new InvalidOperationException("Insufficient silver for reparations.");
            DiplomaticGiftReceipt receipt = new DiplomaticGiftReceipt { CauseKey = causeKey, IsReparation = true, Day = day, Category = GiftCategory.Silver, OccupiedCities = occupiedCities, SilverTransferred = amount };
            PlayerSilver -= amount; NationSilver += amount; State = GiftDiplomaticState.Ceasefire; Add(receipt); return receipt;
        }
    }

    public static class DiplomaticGiftFavorXmlCodec
    {
        private static void A(XmlWriter w, string name, object value) { w.WriteAttributeString(name, Convert.ToString(value, CultureInfo.InvariantCulture)); }
        private static string Payload(DiplomaticGiftAndFavorModel m)
        {
            if (m == null) throw new ArgumentNullException("m");
            StringBuilder s = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(s, new XmlWriterSettings { OmitXmlDeclaration = true, NewLineHandling = NewLineHandling.Entitize }))
            {
                w.WriteStartElement("giftState"); A(w, "version", 1); A(w, "nation", (int)m.Nation); A(w, "playerSilver", m.InitialPlayerSilver); A(w, "nationSilver", m.InitialNationSilver); A(w, "relation", m.InitialRelation); A(w, "war", m.InitialWar ? 1 : 0); A(w, "warStart", m.WarStartDay);
                w.WriteStartElement("items"); for (int i = 0; i < 6; i++) { w.WriteStartElement("item"); A(w, "count", m.InitialItem(i)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("ledger"); foreach (DiplomaticGiftReceipt r in m.Ledger) { w.WriteStartElement("event"); A(w, "cause", r.CauseKey); A(w, "kind", r.IsReparation ? 1 : 0); A(w, "day", r.Day); A(w, "category", (int)r.Category); A(w, "quantity", r.Quantity); A(w, "cities", r.OccupiedCities); A(w, "silver", r.SilverTransferred); A(w, "value", r.WeightedValue); A(w, "relationChange", r.RelationChange); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("current"); A(w, "playerSilver", m.PlayerSilver); A(w, "nationSilver", m.NationSilver); A(w, "relation", m.Relation); A(w, "state", (int)m.State); for (int i = 1; i <= 6; i++) { w.WriteStartElement("item"); A(w, "player", m.PlayerItems((GiftCategory)i)); A(w, "nation", m.NationItems((GiftCategory)i)); w.WriteEndElement(); } w.WriteEndElement(); w.WriteEndElement();
            }
            return s.ToString();
        }
        public static string Digest(DiplomaticGiftAndFavorModel m)
        {
            using (SHA256 sha = SHA256.Create()) { byte[] b = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(m))); return BitConverter.ToString(b).Replace("-", "").ToLowerInvariant(); }
        }
        public static string Serialize(DiplomaticGiftAndFavorModel m) { return "<diplomaticGift digest=\"" + Digest(m) + "\">" + Payload(m) + "</diplomaticGift>"; }
        private static int Int(XmlElement e, string name) { return Int32.Parse(e.GetAttribute(name), NumberStyles.Integer, CultureInfo.InvariantCulture); }
        private static long Long(XmlElement e, string name) { return Int64.Parse(e.GetAttribute(name), NumberStyles.Integer, CultureInfo.InvariantCulture); }
        public static DiplomaticGiftAndFavorModel Deserialize(string xml)
        {
            if (xml == null || xml.Length > 16000000) throw new ArgumentException("Invalid XML length.");
            XmlDocument d = new XmlDocument(); d.XmlResolver = null;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 16000000 })) d.Load(r);
            XmlElement root = d.DocumentElement; if (root == null || root.Name != "diplomaticGift" || root.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            XmlElement state = root.FirstChild as XmlElement;
            if (state == null || state.Name != "giftState" || state.ChildNodes.Count != 3) throw new FormatException("Invalid state.");
            XmlElement items = state.ChildNodes[0] as XmlElement, events = state.ChildNodes[1] as XmlElement;
            if (items == null || items.Name != "items" || items.ChildNodes.Count != 6 || events == null || events.Name != "ledger" || events.ChildNodes.Count > 10000) throw new FormatException("Invalid contents.");
            int[] counts = new int[6]; for (int i = 0; i < 6; i++) { XmlElement e = items.ChildNodes[i] as XmlElement; if (e == null || e.Name != "item") throw new FormatException("Invalid item."); counts[i] = Int(e, "count"); }
            int war = Int(state, "war"); if (war != 0 && war != 1) throw new FormatException("Invalid war.");
            DiplomaticGiftAndFavorModel m = new DiplomaticGiftAndFavorModel((GiftNation)Int(state, "nation"), Long(state, "playerSilver"), Long(state, "nationSilver"), counts, Int(state, "relation"), war == 1, Int(state, "warStart"));
            foreach (XmlNode node in events.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "event") throw new FormatException("Invalid event.");
                int kind = Int(e, "kind"); if (kind == 0) m.Give(e.GetAttribute("cause"), Int(e, "day"), (GiftCategory)Int(e, "category"), Int(e, "quantity")); else if (kind == 1) m.PayReparation(e.GetAttribute("cause"), Int(e, "day"), Int(e, "cities")); else throw new FormatException("Invalid event kind.");
            }
            if (!String.Equals(xml, Serialize(m), StringComparison.Ordinal)) throw new FormatException("State is noncanonical or inconsistent.");
            return m;
        }
    }
}
