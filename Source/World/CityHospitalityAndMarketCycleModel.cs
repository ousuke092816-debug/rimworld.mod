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
    public enum HospitalityChoice { Participate = 1, Listen = 2, Observe = 3 }

    public sealed class HospitalityCulture
    {
        public string Key { get; private set; }
        public string Name { get; private set; }
        public string EventName { get; private set; }
        public string GuestRole { get; private set; }
        public int ParticipationCost { get; private set; }
        public string RewardItem { get; private set; }
        public int RewardCount { get; private set; }
        internal int[] BaseTrends;
        internal HospitalityCulture(string key, string name, string eventName, string role, int cost, string item, int count, int a, int b, int c, int d)
        { Key = key; Name = name; EventName = eventName; GuestRole = role; ParticipationCost = cost; RewardItem = item; RewardCount = count; BaseTrends = new int[] { a, b, c, d }; }
    }

    public sealed class HospitalityEncounter
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public int Day { get; private set; }
        // Zero means the encounter has not yet been resolved.
        public int Choice { get; private set; }
        public int SilverCost { get { return Choice == 1 ? CityHospitalityAndMarketCycleModel.GetCulture(Culture).ParticipationCost : 0; } }
        public int Goodwill { get { return Choice == 1 ? 6 : Choice == 2 ? 2 : 0; } }
        public bool RefreshMarket { get { return Choice == 2; } }
        public bool JournalEntry { get { return Choice == 3; } }
        public string RewardItem { get { return Choice == 1 ? CityHospitalityAndMarketCycleModel.GetCulture(Culture).RewardItem : String.Empty; } }
        public int RewardCount { get { return Choice == 1 ? CityHospitalityAndMarketCycleModel.GetCulture(Culture).RewardCount : 0; } }
        internal HospitalityEncounter(string id, string culture, int day, int choice) { Id = id; Culture = culture; Day = day; Choice = choice; }
    }

    public sealed class HospitalityGuest
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public int InvitedDay { get; private set; }
        internal HospitalityGuest(string id, string culture, int day) { Id = id; Culture = culture; InvitedDay = day; }
    }

    public sealed class HospitalityGuestMilestone
    {
        public string GuestId { get; private set; }
        public string Culture { get; private set; }
        public int Day { get; private set; }
        public bool IsGift { get; private set; }
        public string GiftItem { get { return IsGift ? CityHospitalityAndMarketCycleModel.GetCulture(Culture).RewardItem : String.Empty; } }
        public int GiftCount { get { return IsGift ? CityHospitalityAndMarketCycleModel.GuestGiftCount(Culture) : 0; } }
        public int Goodwill { get { return IsGift ? 0 : 5; } }
        public bool JournalEntry { get { return !IsGift; } }
        internal HospitalityGuestMilestone(HospitalityGuest guest, int day, bool gift) { GuestId = guest.Id; Culture = guest.Culture; Day = day; IsGift = gift; }
    }

    public sealed class HospitalityMarket
    {
        public string Culture { get; private set; }
        public int Cycle { get; private set; }
        public int Food { get; private set; }
        public int Steel { get; private set; }
        public int Medicine { get; private set; }
        public int Crafts { get; private set; }
        internal HospitalityMarket(string culture, int cycle, int food, int steel, int medicine, int crafts)
        { Culture = culture; Cycle = cycle; Food = food; Steel = steel; Medicine = medicine; Crafts = crafts; }
    }

    // Immutable, detached planning snapshots. Milestones describe due effects, not actual game deliveries.
    // SHA-256 detects corruption; it is not a keyed authentication mechanism.
    public sealed class CityHospitalityAndMarketCycleModel
    {
        public const int MaxActiveGuests = 2, GuestCost = 120, GuestDurationDays = 10, GiftDay = 5, MarketIntervalDays = 5;
        private const int MaxRecords = 10000;
        private static readonly HospitalityCulture[] Cultures = new HospitalityCulture[] {
            new HospitalityCulture("starmound", "星墓 (Starmound)", "碑文解読会", "記録官", 40, "ComponentIndustrial", 2, 1, 0, 0, -1),
            new HospitalityCulture("irontree", "鉄樹 (Irontree)", "林冠茶会", "農林技師", 35, "MedicineHerbal", 10, -1, 1, -1, 0),
            new HospitalityCulture("forge", "炉 (Forge)", "夜間鍛造市", "鍛造師範", 45, "Steel", 75, 1, -1, 1, -1),
            new HospitalityCulture("whitecrown", "白冠 (Whitecrown)", "聖堂診療奉仕", "巡回医師", 45, "MedicineIndustrial", 5, 0, 1, -1, 0),
            new HospitalityCulture("tidering", "潮環 (Tidering)", "潮見競漕", "水利商", 35, "MealSurvivalPack", 8, -1, 0, 1, 0),
            new HospitalityCulture("skymark", "空標 (Skymark)", "灯台星見会", "気象測量士", 40, "ComponentIndustrial", 2, 1, 0, 0, -1)
        };
        private readonly List<string> dlc;
        private readonly List<HospitalityGuest> guests;
        private readonly List<HospitalityEncounter> encounters;
        public int Day { get; private set; }
        public ReadOnlyCollection<string> Dlc { get { return dlc.AsReadOnly(); } }
        public ReadOnlyCollection<HospitalityGuest> Guests { get { return guests.AsReadOnly(); } }
        public ReadOnlyCollection<HospitalityEncounter> Encounters { get { return encounters.AsReadOnly(); } }
        public static ReadOnlyCollection<HospitalityCulture> CultureCatalog { get { return Array.AsReadOnly(Cultures); } }

        public CityHospitalityAndMarketCycleModel(int day, IEnumerable<string> enabledDlc)
            : this(day, enabledDlc, new List<HospitalityGuest>(), new List<HospitalityEncounter>()) { }

        private CityHospitalityAndMarketCycleModel(int day, IEnumerable<string> enabledDlc, IEnumerable<HospitalityGuest> guestRecords, IEnumerable<HospitalityEncounter> eventRecords)
        {
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (enabledDlc == null) throw new ArgumentNullException("enabledDlc");
            Day = day; dlc = new List<string>();
            foreach (string item in enabledDlc)
            {
                if (item == null) throw new ArgumentNullException("enabledDlc");
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey") throw new ArgumentException("Unsupported DLC.");
                if (dlc.Contains(item)) throw new ArgumentException("Duplicate DLC.");
                dlc.Add(item);
            }
            dlc.Sort(StringComparer.Ordinal); guests = new List<HospitalityGuest>(guestRecords); encounters = new List<HospitalityEncounter>(eventRecords);
            if (guests.Count > MaxRecords || encounters.Count > MaxRecords) throw new ArgumentException("Too many records.");
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (HospitalityGuest g in guests)
            {
                if (g == null) throw new ArgumentException("Null guest."); ValidateId(g.Id); GetCulture(g.Culture);
                if (!ids.Add(g.Id) || g.InvitedDay < 0 || g.InvitedDay > day || g.InvitedDay > Int32.MaxValue - GuestDurationDays) throw new ArgumentException("Invalid guest.");
            }
            // Validate capacity across the entire history, including after deserialization.
            List<int> starts = new List<int>(); foreach (HospitalityGuest g in guests) starts.Add(g.InvitedDay); starts.Sort();
            for (int i = 2; i < starts.Count; i++) if ((long)starts[i - 2] + GuestDurationDays > starts[i]) throw new ArgumentException("Guest capacity exceeded.");
            ids.Clear(); int pending = 0;
            foreach (HospitalityEncounter e in encounters)
            {
                if (e == null) throw new ArgumentException("Null encounter."); ValidateId(e.Id); GetCulture(e.Culture);
                if (!ids.Add(e.Id) || e.Day < 0 || e.Day > day || e.Choice < 0 || e.Choice > 3) throw new ArgumentException("Invalid encounter.");
                if (e.Choice == 0) pending++;
            }
            if (pending > 1) throw new ArgumentException("Multiple pending encounters.");
            guests.Sort(delegate(HospitalityGuest a, HospitalityGuest b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            encounters.Sort(delegate(HospitalityEncounter a, HospitalityEncounter b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
        }

        private static void ValidateId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id.Length > 128) throw new ArgumentException("Invalid identifier.");
            if (id.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported content.");
            foreach (char c in id) if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid identifier.");
        }
        private static int CultureIndex(string key)
        {
            if (key == null) throw new ArgumentNullException("culture");
            for (int i = 0; i < Cultures.Length; i++) if (Cultures[i].Key == key) return i;
            throw new ArgumentException("Unknown culture.");
        }
        public static HospitalityCulture GetCulture(string key) { return Cultures[CultureIndex(key)]; }
        internal static int GuestGiftCount(string culture)
        { int[] counts = new int[] { 3, 12, 90, 6, 10, 3 }; return counts[CultureIndex(culture)]; }
        public static HospitalityEncounter PreviewChoice(string culture, HospitalityChoice choice)
        {
            GetCulture(culture); if (!Enum.IsDefined(typeof(HospitalityChoice), choice)) throw new ArgumentOutOfRangeException("choice");
            return new HospitalityEncounter("preview", culture, 0, (int)choice);
        }
        private CityHospitalityAndMarketCycleModel Copy(int day, IEnumerable<HospitalityGuest> g, IEnumerable<HospitalityEncounter> e)
        { return new CityHospitalityAndMarketCycleModel(day, dlc, g, e); }
        public CityHospitalityAndMarketCycleModel AdvanceTo(int day)
        { if (day < Day) throw new ArgumentOutOfRangeException("day"); return Copy(day, guests, encounters); }
        public int ActiveGuestCount
        { get { int count = 0; foreach (HospitalityGuest g in guests) if ((long)g.InvitedDay + GuestDurationDays > Day) count++; return count; } }
        public CityHospitalityAndMarketCycleModel Invite(string id, string culture, int availableSilver)
        {
            ValidateId(id); GetCulture(culture); if (availableSilver < 0) throw new ArgumentOutOfRangeException("availableSilver");
            if (availableSilver < GuestCost || ActiveGuestCount >= MaxActiveGuests) throw new InvalidOperationException("Insufficient silver or guest capacity.");
            List<HospitalityGuest> copy = new List<HospitalityGuest>(guests); copy.Add(new HospitalityGuest(id, culture, Day)); return Copy(Day, copy, encounters);
        }
        public CityHospitalityAndMarketCycleModel DrawEncounter(string id, string culture)
        {
            ValidateId(id); GetCulture(culture); foreach (HospitalityEncounter e in encounters) if (e.Choice == 0) throw new InvalidOperationException("An encounter is already pending.");
            List<HospitalityEncounter> copy = new List<HospitalityEncounter>(encounters); copy.Add(new HospitalityEncounter(id, culture, Day, 0)); return Copy(Day, guests, copy);
        }
        public CityHospitalityAndMarketCycleModel ResolveEncounter(string id, HospitalityChoice choice, int availableSilver)
        {
            ValidateId(id); if (!Enum.IsDefined(typeof(HospitalityChoice), choice)) throw new ArgumentOutOfRangeException("choice");
            if (availableSilver < 0) throw new ArgumentOutOfRangeException("availableSilver");
            List<HospitalityEncounter> copy = new List<HospitalityEncounter>(encounters); int index = copy.FindIndex(delegate(HospitalityEncounter e) { return e.Id == id; });
            if (index < 0 || copy[index].Choice != 0) throw new InvalidOperationException("Encounter is not pending.");
            HospitalityEncounter old = copy[index]; if (choice == HospitalityChoice.Participate && availableSilver < GetCulture(old.Culture).ParticipationCost) throw new InvalidOperationException("Insufficient silver.");
            copy[index] = new HospitalityEncounter(old.Id, old.Culture, old.Day, (int)choice); return Copy(Day, guests, copy);
        }
        // Historical milestones remain queryable after a skipped day and after XML round trips.
        public ReadOnlyCollection<HospitalityGuestMilestone> Milestones
        {
            get
            {
                List<HospitalityGuestMilestone> result = new List<HospitalityGuestMilestone>();
                foreach (HospitalityGuest g in guests) { if ((long)g.InvitedDay + GiftDay <= Day) result.Add(new HospitalityGuestMilestone(g, g.InvitedDay + GiftDay, true)); if ((long)g.InvitedDay + GuestDurationDays <= Day) result.Add(new HospitalityGuestMilestone(g, g.InvitedDay + GuestDurationDays, false)); }
                result.Sort(delegate(HospitalityGuestMilestone a, HospitalityGuestMilestone b) { int c = a.Day.CompareTo(b.Day); return c != 0 ? c : StringComparer.Ordinal.Compare(a.GuestId, b.GuestId); });
                return result.AsReadOnly();
            }
        }
        private static int Clamp(int n) { return Math.Max(-1, Math.Min(1, n)); }
        public HospitalityMarket Market(string culture)
        {
            int i = CultureIndex(culture), cycle = Day / MarketIntervalDays, p = (cycle + i) % 3; int[] b = Cultures[i].BaseTrends;
            return new HospitalityMarket(culture, cycle, Clamp(b[0] + (p == 0 ? 0 : p == 1 ? 1 : -1)), Clamp(b[1] + (p == 1 ? 0 : p == 2 ? 1 : -1)), Clamp(b[2] + (p == 2 ? 0 : p == 0 ? 1 : -1)), Clamp(b[3] + (p == 0 ? -1 : p == 1 ? 0 : 1)));
        }

        private static string N(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("hospitality"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("day", N(Day));
                w.WriteStartElement("dlc"); foreach (string d in dlc) { w.WriteStartElement("item"); w.WriteAttributeString("name", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("guests"); foreach (HospitalityGuest g in guests) { w.WriteStartElement("guest"); w.WriteAttributeString("id", g.Id); w.WriteAttributeString("culture", g.Culture); w.WriteAttributeString("day", N(g.InvitedDay)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("encounters"); foreach (HospitalityEncounter e in encounters) { w.WriteStartElement("encounter"); w.WriteAttributeString("id", e.Id); w.WriteAttributeString("culture", e.Culture); w.WriteAttributeString("day", N(e.Day)); w.WriteAttributeString("choice", N(e.Choice)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string value) { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        public string Digest { get { return Hash(Payload()); } }
        public string ToXml()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, s)) { w.WriteStartElement("snapshot"); w.WriteAttributeString("sha256", Digest); w.WriteRaw(Payload()); w.WriteEndElement(); }
            return b.ToString();
        }
        private static void Shape(XmlElement e, string name, params string[] attributes)
        {
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attributes.Length) throw new FormatException("Invalid XML element.");
            foreach (string a in attributes) if (!e.HasAttribute(a)) throw new FormatException("Missing XML attribute.");
        }
        private static List<XmlElement> Children(XmlElement e)
        {
            List<XmlElement> result = new List<XmlElement>(); foreach (XmlNode n in e.ChildNodes) { XmlElement child = n as XmlElement; if (child == null) throw new FormatException("Unexpected XML content."); result.Add(child); } return result;
        }
        private static int Number(string value)
        {
            int n; if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || N(n) != value) throw new FormatException("Invalid number."); return n;
        }
        public static CityHospitalityAndMarketCycleModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml"); if (xml.Length == 0 || xml.Length > 5000000) throw new ArgumentException("Invalid XML length.");
            XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null; s.IgnoreWhitespace = true; s.MaxCharactersInDocument = 5000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, s)) doc.Load(reader);
            foreach (XmlNode node in doc.ChildNodes) if (node != doc.DocumentElement && node.NodeType != XmlNodeType.XmlDeclaration) throw new FormatException("Unexpected document content.");
            XmlElement root = doc.DocumentElement; Shape(root, "snapshot", "sha256"); List<XmlElement> r = Children(root); if (r.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement payload = r[0]; Shape(payload, "hospitality", "version", "day"); if (payload.GetAttribute("version") != "1") throw new FormatException("Unknown version.");
            List<XmlElement> sections = Children(payload); if (sections.Count != 3) throw new FormatException("Invalid sections.");
            Shape(sections[0], "dlc"); Shape(sections[1], "guests"); Shape(sections[2], "encounters");
            List<string> ds = new List<string>(); foreach (XmlElement e in Children(sections[0])) { Shape(e, "item", "name"); if (Children(e).Count != 0) throw new FormatException("Invalid item."); ds.Add(e.GetAttribute("name")); }
            List<HospitalityGuest> gs = new List<HospitalityGuest>(); foreach (XmlElement e in Children(sections[1])) { Shape(e, "guest", "id", "culture", "day"); if (Children(e).Count != 0) throw new FormatException("Invalid guest."); gs.Add(new HospitalityGuest(e.GetAttribute("id"), e.GetAttribute("culture"), Number(e.GetAttribute("day")))); }
            List<HospitalityEncounter> es = new List<HospitalityEncounter>(); foreach (XmlElement e in Children(sections[2])) { Shape(e, "encounter", "id", "culture", "day", "choice"); if (Children(e).Count != 0) throw new FormatException("Invalid encounter."); es.Add(new HospitalityEncounter(e.GetAttribute("id"), e.GetAttribute("culture"), Number(e.GetAttribute("day")), Number(e.GetAttribute("choice")))); }
            CityHospitalityAndMarketCycleModel result = new CityHospitalityAndMarketCycleModel(Number(payload.GetAttribute("day")), ds, gs, es);
            if (!String.Equals(root.GetAttribute("sha256"), result.Digest, StringComparison.Ordinal)) throw new InvalidOperationException("Snapshot digest mismatch.");
            return result;
        }
    }
}
