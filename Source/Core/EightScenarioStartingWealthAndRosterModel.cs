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
    public sealed class StartingWealthItem
    {
        public string Id { get; private set; }
        public int Quantity { get; private set; }
        public decimal UnitValue { get; private set; }
        public decimal Food { get; private set; }
        public decimal Medicine { get; private set; }
        public StartingWealthItem(string id, int quantity, decimal unitValue, decimal food, decimal medicine)
        {
            Id = EightScenarioStartingWealthAndRosterModel.Id(id);
            if (quantity < 1 || quantity > 100000) throw new ArgumentOutOfRangeException("quantity");
            EightScenarioStartingWealthAndRosterModel.Range(unitValue, false);
            EightScenarioStartingWealthAndRosterModel.Range(food, false);
            EightScenarioStartingWealthAndRosterModel.Range(medicine, false);
            Quantity = quantity; UnitValue = unitValue; Food = food; Medicine = medicine;
        }
    }
    public sealed class StartingRosterSkill
    {
        public string Id { get; private set; }
        public int Level { get; private set; }
        public StartingRosterSkill(string id, int level)
        {
            Id = EightScenarioStartingWealthAndRosterModel.Id(id);
            if (level < 0 || level > 20) throw new ArgumentOutOfRangeException("level");
            Level = level;
        }
    }
    public sealed class StartingRosterPerson
    {
        public string Id { get; private set; }
        public ReadOnlyCollection<StartingRosterSkill> Skills { get; private set; }
        public StartingRosterPerson(string id, IEnumerable<StartingRosterSkill> skills)
        {
            Id = EightScenarioStartingWealthAndRosterModel.Id(id);
            if (skills == null) throw new ArgumentNullException("skills");
            List<StartingRosterSkill> list = new List<StartingRosterSkill>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (StartingRosterSkill skill in skills) { if (skill == null || !seen.Add(skill.Id)) throw new ArgumentException("Null or duplicate skill."); list.Add(skill); }
            if (list.Count == 0 || list.Count > 100) throw new ArgumentException("Invalid skills count.");
            list.Sort(delegate(StartingRosterSkill a, StartingRosterSkill b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); }); Skills = list.AsReadOnly();
        }
    }
    public sealed class StartingWealthSnapshot
    {
        public string Scenario { get; private set; }
        public ReadOnlyCollection<StartingRosterPerson> Roster { get; private set; }
        public ReadOnlyCollection<StartingWealthItem> Items { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get; private set; }
        public decimal DailyFoodPerPerson { get; private set; }
        public decimal DailyMedicinePerPerson { get; private set; }
        public StartingWealthSnapshot(string scenario, IEnumerable<StartingRosterPerson> roster, IEnumerable<StartingWealthItem> items, IEnumerable<string> dlcs, decimal dailyFoodPerPerson, decimal dailyMedicinePerPerson)
        {
            int count = EightScenarioStartingWealthAndRosterModel.ScenarioCount(scenario);
            if (roster == null || items == null || dlcs == null) throw new ArgumentNullException("collections");
            EightScenarioStartingWealthAndRosterModel.Range(dailyFoodPerPerson, true); EightScenarioStartingWealthAndRosterModel.Range(dailyMedicinePerPerson, true);
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<StartingRosterPerson> people = new List<StartingRosterPerson>();
            foreach (StartingRosterPerson p in roster) { if (p == null || !seen.Add(p.Id)) throw new ArgumentException("Null or duplicate person."); people.Add(p); }
            if (people.Count != count) throw new ArgumentException("Incorrect scenario roster size.");
            people.Sort(delegate(StartingRosterPerson a, StartingRosterPerson b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<StartingWealthItem> stock = new List<StartingWealthItem>(); seen.Clear();
            foreach (StartingWealthItem item in items) { if (item == null || !seen.Add(item.Id)) throw new ArgumentException("Null or duplicate item."); stock.Add(item); }
            if (stock.Count == 0 || stock.Count > 1000) throw new ArgumentException("Invalid item count.");
            stock.Sort(delegate(StartingWealthItem a, StartingWealthItem b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> ds = new List<string>(); seen.Clear();
            foreach (string d in dlcs) { if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC."); if (!seen.Add(d)) throw new ArgumentException("Duplicate DLC."); ds.Add(d); }
            ds.Sort(StringComparer.Ordinal); Scenario = scenario; Roster = people.AsReadOnly(); Items = stock.AsReadOnly(); Dlcs = ds.AsReadOnly(); DailyFoodPerPerson = dailyFoodPerPerson; DailyMedicinePerPerson = dailyMedicinePerPerson;
        }
    }
    public sealed class StartingWealthEvaluation
    {
        public decimal Wealth { get; internal set; }
        public decimal FoodDays { get; internal set; }
        public decimal MedicineDays { get; internal set; }
        public ReadOnlyDictionary<string, decimal> MeanSkills { get; internal set; }
        public decimal SkillBias { get; internal set; }
    }
    public static class EightScenarioStartingWealthAndRosterModel
    {
        public const int SchemaVersion = 9;
        internal static string Id(string value)
        {
            if (value == null) throw new ArgumentNullException("value");
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Invalid identifier.");
            foreach (char c in value) if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid identifier.");
            return value;
        }
        internal static void Range(decimal value, bool positive) { if (value < (positive ? 0.000001m : 0m) || value > 100000m || decimal.Round(value, 6) != value) throw new ArgumentOutOfRangeException("value"); }
        internal static int ScenarioCount(string scenario)
        {
            Id(scenario);
            switch (scenario) { case "Starmound": return 4; case "Irontree": return 5; case "Forge": return 4; case "Whitecrown": return 5; case "Tidering": return 4; case "Skymark": return 4; case "SixCultureMixed": return 8; case "FrontierTradingParty": return 6; default: throw new ArgumentException("Unknown scenario."); }
        }
        // Skill bias is the range of per-skill means; missing skill records count as zero.
        public static StartingWealthEvaluation Evaluate(StartingWealthSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            decimal wealth = 0, food = 0, medicine = 0; SortedDictionary<string, decimal> totals = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
            foreach (StartingWealthItem i in snapshot.Items) { wealth += i.Quantity * i.UnitValue; food += i.Quantity * i.Food; medicine += i.Quantity * i.Medicine; }
            foreach (StartingRosterPerson p in snapshot.Roster) foreach (StartingRosterSkill s in p.Skills) { decimal n; totals.TryGetValue(s.Id, out n); totals[s.Id] = n + s.Level; }
            Dictionary<string, decimal> means = new Dictionary<string, decimal>(StringComparer.Ordinal); decimal min = decimal.MaxValue, max = decimal.MinValue;
            foreach (KeyValuePair<string, decimal> pair in totals) { decimal n = pair.Value / snapshot.Roster.Count; means.Add(pair.Key, n); min = Math.Min(min, n); max = Math.Max(max, n); }
            return new StartingWealthEvaluation { Wealth = wealth, FoodDays = food / (snapshot.Roster.Count * snapshot.DailyFoodPerPerson), MedicineDays = medicine / (snapshot.Roster.Count * snapshot.DailyMedicinePerPerson), MeanSkills = new ReadOnlyDictionary<string, decimal>(means), SkillBias = max - min };
        }
        private static string Num(decimal n) { return n.ToString("0.######", CultureInfo.InvariantCulture); }
        private static string Payload(StartingWealthSnapshot s)
        {
            StringBuilder b = new StringBuilder(); using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, NewLineHandling = NewLineHandling.None }))
            {
                w.WriteStartElement("snapshot"); w.WriteAttributeString("version", "9"); w.WriteAttributeString("scenario", s.Scenario); w.WriteAttributeString("foodRate", Num(s.DailyFoodPerPerson)); w.WriteAttributeString("medicineRate", Num(s.DailyMedicinePerPerson));
                w.WriteStartElement("roster"); foreach (StartingRosterPerson p in s.Roster) { w.WriteStartElement("person"); w.WriteAttributeString("id", p.Id); foreach (StartingRosterSkill k in p.Skills) { w.WriteStartElement("skill"); w.WriteAttributeString("id", k.Id); w.WriteAttributeString("level", k.Level.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); } w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("items"); foreach (StartingWealthItem i in s.Items) { w.WriteStartElement("item"); w.WriteAttributeString("id", i.Id); w.WriteAttributeString("quantity", i.Quantity.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("value", Num(i.UnitValue)); w.WriteAttributeString("food", Num(i.Food)); w.WriteAttributeString("medicine", Num(i.Medicine)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("dlcs"); foreach (string d in s.Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("id", d); w.WriteEndElement(); } w.WriteEndElement(); w.WriteEndElement();
            } return b.ToString();
        }
        public static string Digest(StartingWealthSnapshot s) { if (s == null) throw new ArgumentNullException("s"); using (SHA256 sha = SHA256.Create()) { StringBuilder b = new StringBuilder(); foreach (byte v in sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(s)))) b.Append(v.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); } }
        public static string Serialize(StartingWealthSnapshot s) { return "<model digest=\"" + Digest(s) + "\">" + Payload(s) + "</model>"; }
        private static void Shape(XmlElement e, string name, params string[] attrs) { if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attrs.Length) throw new FormatException("Unexpected XML shape."); foreach (string a in attrs) if (!e.HasAttribute(a)) throw new FormatException("Missing attribute."); }
        private static List<XmlElement> Children(XmlElement e) { List<XmlElement> list = new List<XmlElement>(); foreach (XmlNode n in e.ChildNodes) { XmlElement child = n as XmlElement; if (child != null) list.Add(child); else if (n.NodeType != XmlNodeType.Whitespace && n.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Unexpected content."); } return list; }
        private static int Integer(XmlElement e, string a) { int n; if (!int.TryParse(e.GetAttribute(a), NumberStyles.None, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid integer."); return n; }
        private static decimal DecimalValue(XmlElement e, string a) { decimal n; if (!decimal.TryParse(e.GetAttribute(a), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid decimal."); return n; }
        public static StartingWealthSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml"); if (xml.Length == 0 || xml.Length > 2000000) throw new ArgumentException("Invalid XML length.");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 2000000 }; XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            foreach (XmlNode n in doc.ChildNodes) if (n != doc.DocumentElement && n.NodeType != XmlNodeType.XmlDeclaration && n.NodeType != XmlNodeType.Whitespace) throw new FormatException("Unexpected document content.");
            XmlElement root = doc.DocumentElement; Shape(root, "model", "digest"); List<XmlElement> top = Children(root); if (top.Count != 1) throw new FormatException("Expected snapshot."); XmlElement s = top[0]; Shape(s, "snapshot", "version", "scenario", "foodRate", "medicineRate"); if (s.GetAttribute("version") != "9") throw new FormatException("Unsupported schema.");
            List<XmlElement> groups = Children(s); if (groups.Count != 3) throw new FormatException("Invalid groups."); Shape(groups[0], "roster"); Shape(groups[1], "items"); Shape(groups[2], "dlcs");
            List<StartingRosterPerson> roster = new List<StartingRosterPerson>(); foreach (XmlElement p in Children(groups[0])) { Shape(p, "person", "id"); List<StartingRosterSkill> skills = new List<StartingRosterSkill>(); foreach (XmlElement k in Children(p)) { Shape(k, "skill", "id", "level"); if (Children(k).Count != 0) throw new FormatException("Unexpected skill content."); skills.Add(new StartingRosterSkill(k.GetAttribute("id"), Integer(k, "level"))); } roster.Add(new StartingRosterPerson(p.GetAttribute("id"), skills)); }
            List<StartingWealthItem> items = new List<StartingWealthItem>(); foreach (XmlElement i in Children(groups[1])) { Shape(i, "item", "id", "quantity", "value", "food", "medicine"); if (Children(i).Count != 0) throw new FormatException("Unexpected item content."); items.Add(new StartingWealthItem(i.GetAttribute("id"), Integer(i, "quantity"), DecimalValue(i, "value"), DecimalValue(i, "food"), DecimalValue(i, "medicine"))); }
            List<string> dlcs = new List<string>(); foreach (XmlElement d in Children(groups[2])) { Shape(d, "dlc", "id"); if (Children(d).Count != 0) throw new FormatException("Unexpected DLC content."); dlcs.Add(d.GetAttribute("id")); }
            StartingWealthSnapshot result = new StartingWealthSnapshot(s.GetAttribute("scenario"), roster, items, dlcs, DecimalValue(s, "foodRate"), DecimalValue(s, "medicineRate")); if (!String.Equals(root.GetAttribute("digest"), Digest(result), StringComparison.Ordinal)) throw new FormatException("Digest mismatch."); return result;
        }
    }
}
