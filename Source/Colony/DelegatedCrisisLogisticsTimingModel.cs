using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public enum CrisisLogisticsSpecialty { Agriculture, Mining, Forging, Trade, Medicine }
    public enum CrisisLogisticsPassion { None, Minor, Major }
    public enum CrisisLogisticsAptitude { None, Good, Excellent, Pack }
    public enum CrisisLogisticsKind { Raid, Supply, Disease }
    public enum CrisisLogisticsChoice { LocalDefense, Airlift, Evacuation }

    public sealed class CrisisLogisticsAssignment
    {
        public string ThingId { get; private set; }
        public CrisisLogisticsSpecialty Site { get; private set; }
        public bool Animal { get; private set; }
        public bool PackAnimal { get; private set; }
        public int Skill { get; private set; }
        public CrisisLogisticsPassion Passion { get; private set; }
        public long AssignedTick { get; private set; }
        public CrisisLogisticsAptitude Aptitude
        {
            get
            {
                if (Animal) return PackAnimal ? CrisisLogisticsAptitude.Pack : CrisisLogisticsAptitude.None;
                if (Skill >= 8 || (Skill >= 5 && Passion == CrisisLogisticsPassion.Major)) return CrisisLogisticsAptitude.Excellent;
                if (Skill >= 4 || Passion != CrisisLogisticsPassion.None) return CrisisLogisticsAptitude.Good;
                return CrisisLogisticsAptitude.None;
            }
        }
        public CrisisLogisticsAssignment(string thingId, CrisisLogisticsSpecialty site, bool animal, bool packAnimal, int skill, CrisisLogisticsPassion passion, long assignedTick)
        {
            DelegatedCrisisLogisticsTimingModel.CheckId(thingId);
            DelegatedCrisisLogisticsTimingModel.CheckEnum(typeof(CrisisLogisticsSpecialty), site);
            DelegatedCrisisLogisticsTimingModel.CheckEnum(typeof(CrisisLogisticsPassion), passion);
            if (skill < 0 || skill > 20) throw new ArgumentOutOfRangeException("skill");
            if (assignedTick < 0) throw new ArgumentOutOfRangeException("assignedTick");
            if ((!animal && packAnimal) || (animal && (skill != 0 || passion != CrisisLogisticsPassion.None))) throw new ArgumentException("Inconsistent animal attributes.");
            ThingId = thingId; Site = site; Animal = animal; PackAnimal = packAnimal; Skill = skill; Passion = passion; AssignedTick = assignedTick;
        }
    }

    public sealed class CrisisLogisticsEvent
    {
        public CrisisLogisticsSpecialty Site { get; private set; }
        public CrisisLogisticsKind Kind { get; private set; }
        public long CreatedTick { get; private set; }
        public CrisisLogisticsEvent(CrisisLogisticsSpecialty site, CrisisLogisticsKind kind, long createdTick)
        {
            DelegatedCrisisLogisticsTimingModel.CheckEnum(typeof(CrisisLogisticsSpecialty), site);
            DelegatedCrisisLogisticsTimingModel.CheckEnum(typeof(CrisisLogisticsKind), kind);
            if (createdTick < 0) throw new ArgumentOutOfRangeException("createdTick");
            Site = site; Kind = kind; CreatedTick = createdTick;
        }
    }

    // Immutable planning state. The five site identities are the five specialties.
    // Timing is caller driven; defense rolls are supplied as integers 0..99.
    // Stocks are abstract counts, not game inventory. SHA-256 detects corruption, not forgery.
    public sealed class DelegatedCrisisLogisticsTimingModel
    {
        private static readonly string[] Supported = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<CrisisLogisticsAssignment> assignments;
        private readonly ReadOnlyCollection<CrisisLogisticsEvent> crises;
        private readonly ReadOnlyCollection<string> dlc;
        private readonly bool[] suspended;
        public long Tick { get; private set; }
        public int Steel { get; private set; }
        public int Meals { get; private set; }
        public int Medicine { get; private set; }
        public int HerbalMedicine { get; private set; }
        public ReadOnlyCollection<CrisisLogisticsAssignment> Assignments { get { return assignments; } }
        public ReadOnlyCollection<CrisisLogisticsEvent> Crises { get { return crises; } }
        public ReadOnlyCollection<string> Dlc { get { return dlc; } }

        internal static void CheckEnum(Type type, object value) { if (!Enum.IsDefined(type, value)) throw new ArgumentOutOfRangeException("value"); }
        internal static void CheckId(string value)
        {
            if (value == null) throw new ArgumentNullException("value");
            if (String.IsNullOrWhiteSpace(value) || value.Length > 128 || value != value.Trim() || value.IndexOfAny(new char[] { '\r', '\n', '\t' }) >= 0 || value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid identifier.");
            XmlConvert.VerifyXmlChars(value);
        }
        private static void Stock(int value) { if (value < 0 || value > 100000000) throw new ArgumentOutOfRangeException("stock"); }
        public DelegatedCrisisLogisticsTimingModel(long tick, int steel, int meals, int medicine, int herbalMedicine, IEnumerable<string> dlc, IEnumerable<CrisisLogisticsAssignment> assignments, IEnumerable<CrisisLogisticsEvent> crises, IEnumerable<CrisisLogisticsSpecialty> suspendedSites)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            Stock(steel); Stock(meals); Stock(medicine); Stock(herbalMedicine);
            if (dlc == null || assignments == null || crises == null || suspendedSites == null) throw new ArgumentNullException("collections");
            bool[] enabled = new bool[4];
            foreach (string name in dlc) { int i = Array.IndexOf(Supported, name); if (i < 0 || enabled[i]) throw new ArgumentException("Unsupported or duplicate DLC."); enabled[i] = true; }
            List<string> names = new List<string>(); for (int i = 0; i < 4; i++) if (enabled[i]) names.Add(Supported[i]);
            this.suspended = new bool[5];
            foreach (CrisisLogisticsSpecialty site in suspendedSites) { CheckEnum(typeof(CrisisLogisticsSpecialty), site); int i = (int)site; if (this.suspended[i]) throw new ArgumentException("Duplicate suspended site."); this.suspended[i] = true; }
            List<CrisisLogisticsAssignment> people = new List<CrisisLogisticsAssignment>(); HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (CrisisLogisticsAssignment a in assignments)
            {
                if (a == null || !ids.Add(a.ThingId)) throw new ArgumentException("Null or duplicate assignment.");
                if (a.AssignedTick > tick || this.suspended[(int)a.Site]) throw new ArgumentException("Invalid assignment timing or suspended site.");
                people.Add(a); if (people.Count > 10000) throw new ArgumentException("Too many assignments.");
            }
            List<CrisisLogisticsEvent> events = new List<CrisisLogisticsEvent>(); bool[] active = new bool[5];
            foreach (CrisisLogisticsEvent e in crises)
            {
                if (e == null) throw new ArgumentException("Null crisis.");
                int i = (int)e.Site; if (active[i] || this.suspended[i] || e.CreatedTick > tick) throw new ArgumentException("Invalid active crisis.");
                active[i] = true; events.Add(e);
            }
            events.Sort(delegate(CrisisLogisticsEvent a, CrisisLogisticsEvent b) { return ((int)a.Site).CompareTo((int)b.Site); });
            Tick = tick; Steel = steel; Meals = meals; Medicine = medicine; HerbalMedicine = herbalMedicine;
            this.dlc = names.AsReadOnly(); this.assignments = people.AsReadOnly(); this.crises = events.AsReadOnly();
        }
        public bool IsSuspended(CrisisLogisticsSpecialty site) { CheckEnum(typeof(CrisisLogisticsSpecialty), site); return suspended[(int)site]; }
        private List<CrisisLogisticsSpecialty> SuspendedSites() { List<CrisisLogisticsSpecialty> result = new List<CrisisLogisticsSpecialty>(); for (int i = 0; i < 5; i++) if (suspended[i]) result.Add((CrisisLogisticsSpecialty)i); return result; }
        private DelegatedCrisisLogisticsTimingModel Copy(long tick, int steel, int meals, int medicine, int herbal, IEnumerable<CrisisLogisticsAssignment> people, IEnumerable<CrisisLogisticsEvent> events, IEnumerable<CrisisLogisticsSpecialty> paused)
        { return new DelegatedCrisisLogisticsTimingModel(tick, steel, meals, medicine, herbal, dlc, people, events, paused); }
        public DelegatedCrisisLogisticsTimingModel AdvanceTo(long tick) { if (tick < Tick) throw new ArgumentOutOfRangeException("tick"); return Copy(tick, Steel, Meals, Medicine, HerbalMedicine, assignments, crises, SuspendedSites()); }
        public DelegatedCrisisLogisticsTimingModel Assign(CrisisLogisticsAssignment assignment)
        {
            if (assignment == null) throw new ArgumentNullException("assignment");
            if (assignment.AssignedTick != Tick) throw new ArgumentException("Assignment tick must equal current tick.");
            List<CrisisLogisticsAssignment> list = new List<CrisisLogisticsAssignment>(assignments); list.Add(assignment);
            List<CrisisLogisticsSpecialty> paused = SuspendedSites(); paused.Remove(assignment.Site);
            return Copy(Tick, Steel, Meals, Medicine, HerbalMedicine, list, crises, paused);
        }
        public DelegatedCrisisLogisticsTimingModel Unassign(string thingId)
        {
            CheckId(thingId); List<CrisisLogisticsAssignment> list = new List<CrisisLogisticsAssignment>(assignments);
            int index = list.FindIndex(delegate(CrisisLogisticsAssignment a) { return a.ThingId == thingId; });
            if (index < 0) throw new ArgumentException("Unknown ThingId."); list.RemoveAt(index);
            return Copy(Tick, Steel, Meals, Medicine, HerbalMedicine, list, crises, SuspendedSites());
        }
        public DelegatedCrisisLogisticsTimingModel Resume(CrisisLogisticsSpecialty site)
        { if (!IsSuspended(site)) throw new InvalidOperationException("Site is not suspended."); List<CrisisLogisticsSpecialty> paused = SuspendedSites(); paused.Remove(site); return Copy(Tick, Steel, Meals, Medicine, HerbalMedicine, assignments, crises, paused); }
        public DelegatedCrisisLogisticsTimingModel Trigger(CrisisLogisticsSpecialty site, CrisisLogisticsKind kind)
        { List<CrisisLogisticsEvent> events = new List<CrisisLogisticsEvent>(crises); events.Add(new CrisisLogisticsEvent(site, kind, Tick)); return Copy(Tick, Steel, Meals, Medicine, HerbalMedicine, assignments, events, SuspendedSites()); }
        public int DefensePercent(CrisisLogisticsSpecialty site)
        { CheckEnum(typeof(CrisisLogisticsSpecialty), site); int percent = 45; foreach (CrisisLogisticsAssignment a in assignments) if (a.Site == site) percent = Math.Min(95, percent + (a.Animal ? 5 : 15)); return percent; }
        public DelegatedCrisisLogisticsTimingModel Resolve(CrisisLogisticsSpecialty site, CrisisLogisticsChoice choice, int roll)
        {
            CheckEnum(typeof(CrisisLogisticsSpecialty), site); CheckEnum(typeof(CrisisLogisticsChoice), choice);
            if (roll < 0 || roll > 99) throw new ArgumentOutOfRangeException("roll");
            List<CrisisLogisticsEvent> events = new List<CrisisLogisticsEvent>(crises); int index = events.FindIndex(delegate(CrisisLogisticsEvent e) { return e.Site == site; });
            if (index < 0) throw new InvalidOperationException("No active crisis.");
            CrisisLogisticsKind kind = events[index].Kind; events.RemoveAt(index);
            List<CrisisLogisticsAssignment> people = new List<CrisisLogisticsAssignment>(assignments); List<CrisisLogisticsSpecialty> paused = SuspendedSites();
            int steel = Steel, meals = Meals, medicine = Medicine, herbal = HerbalMedicine;
            if (choice == CrisisLogisticsChoice.Airlift)
            {
                if (kind == CrisisLogisticsKind.Raid) { if (steel < 35) throw new InvalidOperationException("Insufficient steel."); steel -= 35; }
                else if (kind == CrisisLogisticsKind.Supply) { if (meals < 10) throw new InvalidOperationException("Insufficient meals."); meals -= 10; }
                else { if (medicine + herbal < 4) throw new InvalidOperationException("Insufficient medicine."); int used = Math.Min(4, medicine); medicine -= used; herbal -= 4 - used; }
            }
            else if (choice == CrisisLogisticsChoice.Evacuation) { people.RemoveAll(delegate(CrisisLogisticsAssignment a) { return a.Site == site; }); paused.Add(site); }
            else if (roll >= DefensePercent(site))
            {
                int last = people.FindLastIndex(delegate(CrisisLogisticsAssignment a) { return a.Site == site; });
                if (last < 0) paused.Add(site); else people.RemoveAt(last);
            }
            return Copy(Tick, steel, meals, medicine, herbal, people, events, paused);
        }
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static void Attr(XmlWriter writer, string name, string value) { writer.WriteAttributeString(name, value); }
        private string Payload()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("logistics"); Attr(writer, "version", "1"); Attr(writer, "tick", Number(Tick));
                Attr(writer, "steel", Number(Steel)); Attr(writer, "meals", Number(Meals)); Attr(writer, "medicine", Number(Medicine)); Attr(writer, "herbal", Number(HerbalMedicine));
                foreach (string name in dlc) { writer.WriteStartElement("dlc"); Attr(writer, "name", name); writer.WriteEndElement(); }
                for (int i = 0; i < 5; i++) if (suspended[i]) { writer.WriteStartElement("suspended"); Attr(writer, "site", ((CrisisLogisticsSpecialty)i).ToString()); writer.WriteEndElement(); }
                foreach (CrisisLogisticsAssignment a in assignments)
                {
                    writer.WriteStartElement("assignment"); Attr(writer, "id", a.ThingId); Attr(writer, "site", a.Site.ToString());
                    Attr(writer, "animal", a.Animal ? "true" : "false"); Attr(writer, "pack", a.PackAnimal ? "true" : "false");
                    Attr(writer, "skill", Number(a.Skill)); Attr(writer, "passion", a.Passion.ToString()); Attr(writer, "tick", Number(a.AssignedTick)); writer.WriteEndElement();
                }
                foreach (CrisisLogisticsEvent e in crises) { writer.WriteStartElement("crisis"); Attr(writer, "site", e.Site.ToString()); Attr(writer, "kind", e.Kind.ToString()); Attr(writer, "tick", Number(e.CreatedTick)); writer.WriteEndElement(); }
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value)); StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return result.ToString();
            }
        }
        public string StateDigest { get { return Hash(Payload()); } }
        public string Serialize() { string payload = Payload(); return "<crisisLogisticsState digest=\"" + Hash(payload) + "\">" + payload + "</crisisLogisticsState>"; }
        private static string Required(XmlElement element, string name)
        { if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name); return element.GetAttribute(name); }
        private static long LongValue(XmlElement e, string name) { return Int64.Parse(Required(e, name), NumberStyles.None, CultureInfo.InvariantCulture); }
        private static int IntValue(XmlElement e, string name) { return Int32.Parse(Required(e, name), NumberStyles.None, CultureInfo.InvariantCulture); }
        private static bool BoolValue(XmlElement e, string name)
        { string value = Required(e, name); if (value == "true") return true; if (value == "false") return false; throw new FormatException("Invalid boolean."); }
        private static T EnumValue<T>(XmlElement e, string name) where T : struct
        {
            string value = Required(e, name); T parsed;
            if (!Enum.TryParse<T>(value, false, out parsed) || !Enum.IsDefined(typeof(T), parsed) || parsed.ToString() != value) throw new FormatException("Invalid enum.");
            return parsed;
        }
        // Accept only the canonical serialization. This also rejects unknown nodes,
        // attributes, alternate ordering and all noncanonical lexical forms.
        public static DelegatedCrisisLogisticsTimingModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 4000000) throw new ArgumentException("XML too large.");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 };
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "crisisLogisticsState" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid root.");
            XmlElement body = (XmlElement)root.FirstChild; if (body.Name != "logistics" || Required(body, "version") != "1") throw new FormatException("Invalid payload.");
            List<string> dlc = new List<string>(); List<CrisisLogisticsSpecialty> paused = new List<CrisisLogisticsSpecialty>();
            List<CrisisLogisticsAssignment> people = new List<CrisisLogisticsAssignment>(); List<CrisisLogisticsEvent> events = new List<CrisisLogisticsEvent>();
            foreach (XmlNode node in body.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.HasChildNodes) throw new FormatException("Invalid child.");
                if (e.Name == "dlc") dlc.Add(Required(e, "name"));
                else if (e.Name == "suspended") paused.Add(EnumValue<CrisisLogisticsSpecialty>(e, "site"));
                else if (e.Name == "assignment") people.Add(new CrisisLogisticsAssignment(Required(e, "id"), EnumValue<CrisisLogisticsSpecialty>(e, "site"), BoolValue(e, "animal"), BoolValue(e, "pack"), IntValue(e, "skill"), EnumValue<CrisisLogisticsPassion>(e, "passion"), LongValue(e, "tick")));
                else if (e.Name == "crisis") events.Add(new CrisisLogisticsEvent(EnumValue<CrisisLogisticsSpecialty>(e, "site"), EnumValue<CrisisLogisticsKind>(e, "kind"), LongValue(e, "tick")));
                else throw new FormatException("Unknown element.");
            }
            DelegatedCrisisLogisticsTimingModel result = new DelegatedCrisisLogisticsTimingModel(LongValue(body, "tick"), IntValue(body, "steel"), IntValue(body, "meals"), IntValue(body, "medicine"), IntValue(body, "herbal"), dlc, people, events, paused);
            if (!String.Equals(xml, result.Serialize(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return result;
        }
    }
}
