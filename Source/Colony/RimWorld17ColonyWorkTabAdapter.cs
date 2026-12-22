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
    public enum WorkTabDuty { Doctoring, Growing, Cooking, Crafting, Construction, Mining, Hauling, Research, Guarding }
    public enum WorkTabSort { Name, Efficiency, Fatigue, Priority }
    public enum WorkTabLanguage { English, Japanese }

    // A snapshot uses three caller-defined, non-overlapping shifts (bits 0..2).
    // A skill of -1 means incapable; 0..20 are valid skills. Passion is 0..2.
    public sealed class WorkTabResident
    {
        private readonly int[] skills;
        private readonly int[] passions;
        public string Id { get; private set; }
        public string Name { get; private set; }
        public int Health { get; private set; }
        public int Fatigue { get; private set; }
        public int ShiftMask { get; private set; }
        public WorkTabDuty? Role { get; private set; }

        public WorkTabResident(string id, string name, int health, int fatigue, int shiftMask,
            WorkTabDuty? role, int[] skills, int[] passions)
        {
            CheckText(id, "id"); CheckText(name, "name");
            if (health < 0 || health > 100 || fatigue < 0 || fatigue > 100 || shiftMask < 0 || shiftMask > 7)
                throw new ArgumentOutOfRangeException("health, fatigue or shiftMask");
            if (role.HasValue) Index(role.Value);
            if (skills == null || passions == null || skills.Length != 9 || passions.Length != 9)
                throw new ArgumentException("Nine skills and passions are required.");
            this.skills = (int[])skills.Clone(); this.passions = (int[])passions.Clone();
            for (int i = 0; i < 9; i++)
                if (this.skills[i] < -1 || this.skills[i] > 20 || this.passions[i] < 0 || this.passions[i] > 2)
                    throw new ArgumentException("Invalid skill or passion.");
            Id = id; Name = name; Health = health; Fatigue = fatigue; ShiftMask = shiftMask; Role = role;
        }
        internal static void CheckText(string value, string param)
        {
            if (String.IsNullOrWhiteSpace(value) || value.Length > 200 || value.IndexOfAny(new char[] { '\r', '\n', '\t' }) >= 0)
                throw new ArgumentException("Invalid text.", param);
            XmlConvert.VerifyXmlChars(value);
        }
        internal static int Index(WorkTabDuty duty)
        {
            int i = (int)duty; if (i < 0 || i >= 9) throw new ArgumentOutOfRangeException("duty"); return i;
        }
        public int Skill(WorkTabDuty duty) { return skills[Index(duty)]; }
        public int Passion(WorkTabDuty duty) { return passions[Index(duty)]; }
        // Provisional policy, not a native RimWorld capacity calculation.
        public int ShiftCapacity { get { return Health < 40 || Fatigue >= 80 ? 0 : (Health < 70 || Fatigue >= 50 ? 1 : 3); } }
        public int Efficiency { get { return Health * (100 - Fatigue) / 100; } }
    }

    public sealed class WorkTabAssignment
    {
        public WorkTabDuty Duty { get; private set; }
        public string ResidentId { get; private set; }
        public int Shift { get; private set; }
        internal WorkTabAssignment(WorkTabDuty duty, string id, int shift) { Duty = duty; ResidentId = id; Shift = shift; }
    }

    public sealed class WorkTabRow
    {
        private readonly int?[] priorities;
        public WorkTabResident Resident { get; private set; }
        internal WorkTabRow(WorkTabResident resident, int?[] priorities) { Resident = resident; this.priorities = priorities; }
        // Null is disabled/unavailable; numeric manual priorities are always 1..4.
        public int? Priority(WorkTabDuty duty) { return priorities[WorkTabResident.Index(duty)]; }
    }

    public sealed class RimWorld17ColonyWorkTabAdapter
    {
        private static readonly string[] HeadersEn = { "Name", "Efficiency", "Fatigue", "Priority", "Doctoring", "Growing", "Cooking", "Crafting", "Construction", "Mining", "Hauling", "Research", "Guarding" };
        private static readonly string[] HeadersJa = { "名前", "効率", "疲労", "優先度", "医療", "栽培", "調理", "工芸", "建設", "採掘", "運搬", "研究", "警備" };
        private static readonly WorkTabDuty[] Critical = { WorkTabDuty.Doctoring, WorkTabDuty.Growing, WorkTabDuty.Cooking, WorkTabDuty.Hauling, WorkTabDuty.Guarding };
        private readonly ReadOnlyCollection<WorkTabResident> residents;
        private readonly ReadOnlyCollection<WorkTabAssignment> assignments;
        private readonly ReadOnlyCollection<WorkTabDuty> uncovered;
        private readonly ReadOnlyCollection<WorkTabRow> rows;
        public ReadOnlyCollection<WorkTabResident> Residents { get { return residents; } }
        public ReadOnlyCollection<WorkTabAssignment> Assignments { get { return assignments; } }
        public ReadOnlyCollection<WorkTabDuty> UncoveredCriticalDuties { get { return uncovered; } }
        public ReadOnlyCollection<WorkTabRow> Rows { get { return rows; } }

        private sealed class Slot { public WorkTabResident Resident; public int Shift; public int Duty = -1; }

        public RimWorld17ColonyWorkTabAdapter(IEnumerable<WorkTabResident> input)
        {
            if (input == null) throw new ArgumentNullException("input");
            SortedDictionary<string, WorkTabResident> ordered = new SortedDictionary<string, WorkTabResident>(StringComparer.Ordinal);
            foreach (WorkTabResident r in input)
            {
                if (r == null) throw new ArgumentException("Null resident.");
                ordered.Add(r.Id, r); if (ordered.Count > 1000) throw new ArgumentException("Too many residents.");
            }
            residents = new List<WorkTabResident>(ordered.Values).AsReadOnly();
            List<Slot> slots = new List<Slot>();
            foreach (WorkTabResident r in residents)
            {
                int remaining = r.ShiftCapacity;
                for (int shift = 0; shift < 3 && remaining > 0; shift++)
                    if ((r.ShiftMask & (1 << shift)) != 0) { slots.Add(new Slot { Resident = r, Shift = shift }); remaining--; }
            }
            // Augmenting paths find maximum coverage even when a versatile pawn must move aside.
            for (int duty = 0; duty < Critical.Length; duty++) Match(duty, slots, new bool[slots.Count], new bool[Critical.Length]);
            List<WorkTabAssignment> found = new List<WorkTabAssignment>();
            List<WorkTabDuty> missing = new List<WorkTabDuty>();
            for (int duty = 0; duty < Critical.Length; duty++)
            {
                Slot assigned = slots.Find(delegate(Slot s) { return s.Duty == duty; });
                if (assigned == null) missing.Add(Critical[duty]);
                else found.Add(new WorkTabAssignment(Critical[duty], assigned.Resident.Id, assigned.Shift));
            }
            assignments = found.AsReadOnly(); uncovered = missing.AsReadOnly();
            List<WorkTabRow> result = new List<WorkTabRow>();
            foreach (WorkTabResident r in residents)
            {
                int?[] p = new int?[9];
                for (int i = 0; i < 9; i++)
                {
                    WorkTabDuty d = (WorkTabDuty)i;
                    if (r.ShiftCapacity == 0 || r.ShiftMask == 0 || r.Skill(d) < 0) continue;
                    int score = Score(r, d);
                    p[i] = score >= 60 ? 2 : (score >= 30 ? 3 : 4);
                }
                foreach (WorkTabAssignment a in assignments) if (a.ResidentId == r.Id) p[(int)a.Duty] = 1;
                result.Add(new WorkTabRow(r, p));
            }
            rows = result.AsReadOnly();
        }
        private static int Score(WorkTabResident r, WorkTabDuty duty)
        { return r.Skill(duty) * 3 + r.Passion(duty) * 5 + (r.Role == duty ? 15 : 0); }
        private static bool Match(int duty, List<Slot> slots, bool[] seenSlots, bool[] seenDuties)
        {
            if (seenDuties[duty]) return false;
            seenDuties[duty] = true;
            List<int> candidates = new List<int>();
            for (int i = 0; i < slots.Count; i++) if (slots[i].Resident.Skill(Critical[duty]) >= 0) candidates.Add(i);
            candidates.Sort(delegate(int a, int b) {
                int c = Score(slots[b].Resident, Critical[duty]).CompareTo(Score(slots[a].Resident, Critical[duty]));
                if (c != 0) return c;
                c = StringComparer.Ordinal.Compare(slots[a].Resident.Id, slots[b].Resident.Id);
                return c != 0 ? c : slots[a].Shift.CompareTo(slots[b].Shift);
            });
            foreach (int index in candidates)
            {
                if (seenSlots[index]) continue;
                seenSlots[index] = true;
                int previous = slots[index].Duty;
                if (previous < 0 || Match(previous, slots, seenSlots, seenDuties)) { slots[index].Duty = duty; return true; }
            }
            return false;
        }
        public ReadOnlyCollection<WorkTabRow> Sort(WorkTabSort column, WorkTabDuty duty, bool descending)
        {
            if (!Enum.IsDefined(typeof(WorkTabSort), column)) throw new ArgumentOutOfRangeException("column");
            WorkTabResident.Index(duty);
            List<WorkTabRow> sorted = new List<WorkTabRow>(rows);
            sorted.Sort(delegate(WorkTabRow a, WorkTabRow b) {
                int c;
                if (column == WorkTabSort.Name) c = StringComparer.Ordinal.Compare(a.Resident.Name, b.Resident.Name);
                else if (column == WorkTabSort.Efficiency) c = a.Resident.Efficiency.CompareTo(b.Resident.Efficiency);
                else if (column == WorkTabSort.Fatigue) c = a.Resident.Fatigue.CompareTo(b.Resident.Fatigue);
                else {
                    int? x = a.Priority(duty), y = b.Priority(duty);
                    if (!x.HasValue || !y.HasValue) return x.HasValue ? -1 : (y.HasValue ? 1 : StringComparer.Ordinal.Compare(a.Resident.Id, b.Resident.Id));
                    c = x.Value.CompareTo(y.Value);
                }
                if (descending) c = -c;
                return c != 0 ? c : StringComparer.Ordinal.Compare(a.Resident.Id, b.Resident.Id);
            });
            return sorted.AsReadOnly();
        }
        public static string Header(int column, WorkTabLanguage language)
        {
            if (column < 0 || column >= HeadersEn.Length || !Enum.IsDefined(typeof(WorkTabLanguage), language)) throw new ArgumentOutOfRangeException();
            return language == WorkTabLanguage.Japanese ? HeadersJa[column] : HeadersEn[column];
        }
        public static string Tooltip(int column, WorkTabLanguage language)
        {
            string header = Header(column, language);
            if (language == WorkTabLanguage.Japanese)
                return header + (column == 1 ? "：健康と疲労から計算した目安。" : column == 2 ? "：高いほど作業可能な時間が減少。" : column >= 3 ? "：1が最優先、4が最低優先。無効は作業不可。" : "：入植者の名前。") ;
            return header + (column == 1 ? ": estimated from health and fatigue." : column == 2 ? ": higher fatigue reduces available shifts." : column >= 3 ? ": 1 is highest and 4 is lowest; blank means unavailable." : ": resident name.");
        }

        // Canonical state contains inputs, never unverified projected assignments.
        private const int MaxWorkTabXmlChars = 3500000;

        private static void CheckWorkTabLength(int length)
        {
            if (length > MaxWorkTabXmlChars) throw new ArgumentException("XML too large.");
        }

        public string ToXml()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("WorkTab"); w.WriteAttributeString("version", "1");
                foreach (WorkTabResident r in residents)
                {
                    w.WriteStartElement("Resident"); w.WriteAttributeString("id", r.Id); w.WriteAttributeString("name", r.Name);
                    w.WriteAttributeString("health", r.Health.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("fatigue", r.Fatigue.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("shifts", r.ShiftMask.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("role", r.Role.HasValue ? ((int)r.Role.Value).ToString(CultureInfo.InvariantCulture) : "none");
                    for (int i = 0; i < 9; i++) { w.WriteStartElement("Skill"); w.WriteAttributeString("duty", i.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("level", r.Skill((WorkTabDuty)i).ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("passion", r.Passion((WorkTabDuty)i).ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            CheckWorkTabLength(b.Length);
            return b.ToString();
        }
        private static int Number(XmlElement e, string name) { return Int32.Parse(e.GetAttribute(name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }
        public static RimWorld17ColonyWorkTabAdapter FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            CheckWorkTabLength(xml.Length);
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = MaxWorkTabXmlChars;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "WorkTab" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            List<WorkTabResident> input = new List<WorkTabResident>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "Resident" || e.ChildNodes.Count != 9) throw new FormatException("Invalid resident.");
                int[] skills = new int[9], passions = new int[9];
                for (int i = 0; i < 9; i++)
                {
                    XmlElement skill = e.ChildNodes[i] as XmlElement;
                    if (skill == null || skill.Name != "Skill" || Number(skill, "duty") != i) throw new FormatException("Invalid skill.");
                    skills[i] = Number(skill, "level"); passions[i] = Number(skill, "passion");
                }
                string roleText = e.GetAttribute("role"); WorkTabDuty? role = roleText == "none" ? (WorkTabDuty?)null : (WorkTabDuty)Number(e, "role");
                input.Add(new WorkTabResident(e.GetAttribute("id"), e.GetAttribute("name"), Number(e, "health"), Number(e, "fatigue"), Number(e, "shifts"), role, skills, passions));
                if (input.Count > 1000) throw new FormatException("Too many residents.");
            }
            RimWorld17ColonyWorkTabAdapter model = new RimWorld17ColonyWorkTabAdapter(input);
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or unknown XML content.");
            return model;
        }
        public string Sha256()
        {
            byte[] data = Encoding.UTF8.GetBytes(ToXml());
            using (SHA256 hash = SHA256.Create())
            {
                byte[] digest = hash.ComputeHash(data); StringBuilder result = new StringBuilder(64);
                foreach (byte b in digest) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
    }
}
