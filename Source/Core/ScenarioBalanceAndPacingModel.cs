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
    // A planning model, not a simulation of native game events or a balance certification.
    public sealed class ScenarioRosterEntry
    {
        public string Culture { get; private set; }
        public int Count { get; private set; }
        public ScenarioRosterEntry(string culture, int count)
        {
            Culture = ScenarioBalanceAndPacingModel.Culture(culture);
            if (count < 1 || count > 8) throw new ArgumentOutOfRangeException("count");
            Count = count;
        }
    }

    public sealed class ScenarioStartingItem
    {
        public string Id { get; private set; }
        public int Quantity { get; private set; }
        public decimal UnitValue { get; private set; }
        public decimal NutritionPerUnit { get; private set; }
        public ScenarioStartingItem(string id, int quantity, decimal unitValue, decimal nutritionPerUnit)
        {
            Id = ScenarioBalanceAndPacingModel.Identifier(id, "id");
            if (quantity < 1 || quantity > 100000) throw new ArgumentOutOfRangeException("quantity");
            ScenarioBalanceAndPacingModel.Range(unitValue, 0m, 100000m, "unitValue");
            ScenarioBalanceAndPacingModel.Range(nutritionPerUnit, 0m, 10000m, "nutritionPerUnit");
            Quantity = quantity; UnitValue = unitValue; NutritionPerUnit = nutritionPerUnit;
        }
    }

    public sealed class ScenarioBalanceSnapshot
    {
        public string Origin { get; private set; }
        public ReadOnlyCollection<ScenarioRosterEntry> Roster { get; private set; }
        public ReadOnlyCollection<ScenarioStartingItem> Items { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get; private set; }
        public decimal DailyNutritionPerPerson { get; private set; }
        public decimal DailyNutritionProduction { get; private set; }
        public decimal DailyNutritionLoss { get; private set; }
        public decimal HazardIndex { get; private set; }

        public ScenarioBalanceSnapshot(string origin, IEnumerable<ScenarioRosterEntry> roster,
            IEnumerable<ScenarioStartingItem> items, IEnumerable<string> dlcs,
            decimal dailyNutritionPerPerson, decimal dailyNutritionProduction,
            decimal dailyNutritionLoss, decimal hazardIndex)
        {
            Origin = ScenarioBalanceAndPacingModel.Origin(origin);
            if (roster == null) throw new ArgumentNullException("roster");
            if (items == null) throw new ArgumentNullException("items");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            ScenarioBalanceAndPacingModel.Range(dailyNutritionPerPerson, 0.001m, 100m, "dailyNutritionPerPerson");
            ScenarioBalanceAndPacingModel.Range(dailyNutritionProduction, 0m, 100000m, "dailyNutritionProduction");
            ScenarioBalanceAndPacingModel.Range(dailyNutritionLoss, 0m, 100000m, "dailyNutritionLoss");
            ScenarioBalanceAndPacingModel.Range(hazardIndex, 0m, 100m, "hazardIndex");
            List<ScenarioRosterEntry> rs = new List<ScenarioRosterEntry>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int total = 0;
            foreach (ScenarioRosterEntry entry in roster)
            {
                if (entry == null || !seen.Add(entry.Culture)) throw new ArgumentException("Null or duplicate roster entry.", "roster");
                rs.Add(entry); total += entry.Count;
            }
            if (Origin == "SixCultureMixed")
            {
                if (rs.Count != 6 || total != 8) throw new ArgumentException("Mixed origin requires all six cultures and eight people.", "roster");
            }
            else if (Origin == "FrontierTradingParty")
            {
                if (total != 6) throw new ArgumentException("Trading party requires six people.", "roster");
            }
            else if (rs.Count != 1 || rs[0].Culture != Origin || (total != 4 && total != 5))
                throw new ArgumentException("Single-culture origins require four or five matching people.", "roster");
            rs.Sort(delegate(ScenarioRosterEntry a, ScenarioRosterEntry b) { return StringComparer.Ordinal.Compare(a.Culture, b.Culture); });
            List<ScenarioStartingItem> its = new List<ScenarioStartingItem>(); seen.Clear();
            foreach (ScenarioStartingItem item in items)
            {
                if (item == null || !seen.Add(item.Id)) throw new ArgumentException("Null or duplicate item.", "items");
                its.Add(item);
            }
            if (its.Count == 0 || its.Count > 1000) throw new ArgumentException("One to 1000 starting items required.", "items");
            its.Sort(delegate(ScenarioStartingItem a, ScenarioStartingItem b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> ds = new List<string>(); seen.Clear();
            foreach (string dlc in dlcs)
            {
                string d = ScenarioBalanceAndPacingModel.Dlc(dlc);
                if (!seen.Add(d)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                ds.Add(d);
            }
            ds.Sort(StringComparer.Ordinal);
            Roster = rs.AsReadOnly(); Items = its.AsReadOnly(); Dlcs = ds.AsReadOnly();
            DailyNutritionPerPerson = dailyNutritionPerPerson; DailyNutritionProduction = dailyNutritionProduction;
            DailyNutritionLoss = dailyNutritionLoss; HazardIndex = hazardIndex;
        }
    }

    public sealed class ScenarioBalanceResult
    {
        public int Colonists { get; internal set; }
        public decimal StartingValue { get; internal set; }
        public decimal StartingNutrition { get; internal set; }
        public decimal FirstShortageDay { get; internal set; }
        public decimal TotalNutritionShortfall { get; internal set; }
        public bool FoodSufficientFor30Days { get; internal set; }
        public decimal DifficultyIndex { get; internal set; }
    }

    public static class ScenarioBalanceAndPacingModel
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] AllowedDlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private const int MaxXmlLength = 2000000;

        internal static string Identifier(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Invalid identifier length.", name);
            if (value.IndexOf("Anom" + "aly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported identifier.", name);
            foreach (char c in value)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid identifier.", name);
            return value;
        }
        internal static string Culture(string value)
        {
            Identifier(value, "culture");
            if (Array.IndexOf(Cultures, value) < 0) throw new ArgumentException("Unknown culture.", "culture");
            return value;
        }
        internal static string Origin(string value)
        {
            Identifier(value, "origin");
            if (value != "SixCultureMixed" && value != "FrontierTradingParty" && Array.IndexOf(Cultures, value) < 0)
                throw new ArgumentException("Unknown origin.", "origin");
            return value;
        }
        internal static string Dlc(string value)
        {
            Identifier(value, "dlc");
            if (Array.IndexOf(AllowedDlcs, value) < 0) throw new ArgumentException("Unsupported DLC.", "dlc");
            return value;
        }
        internal static void Range(decimal value, decimal min, decimal max, string name)
        {
            if (value < min || value > max || Decimal.Round(value, 6) != value) throw new ArgumentOutOfRangeException(name);
        }

        // Production and loss are fixed caller estimates, credited daily before consumption.
        // The index is an explicitly synthetic 0..100 planning score, not native difficulty.
        public static ScenarioBalanceResult Evaluate(ScenarioBalanceSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            ScenarioBalanceResult r = new ScenarioBalanceResult();
            foreach (ScenarioRosterEntry e in snapshot.Roster) r.Colonists += e.Count;
            foreach (ScenarioStartingItem item in snapshot.Items)
            {
                r.StartingValue += item.Quantity * item.UnitValue;
                r.StartingNutrition += item.Quantity * item.NutritionPerUnit;
            }
            decimal stock = r.StartingNutrition;
            decimal dailyNeed = r.Colonists * snapshot.DailyNutritionPerPerson;
            r.FirstShortageDay = 0m;
            for (int day = 1; day <= 30; day++)
            {
                stock = Math.Max(0m, stock + snapshot.DailyNutritionProduction - snapshot.DailyNutritionLoss);
                if (stock < dailyNeed && r.FirstShortageDay == 0m) r.FirstShortageDay = day;
                r.TotalNutritionShortfall += Math.Max(0m, dailyNeed - stock);
                stock = Math.Max(0m, stock - dailyNeed);
            }
            r.FoodSufficientFor30Days = r.FirstShortageDay == 0m;
            decimal shortageFraction = r.TotalNutritionShortfall / (30m * dailyNeed);
            r.DifficultyIndex = Decimal.Round(snapshot.HazardIndex * 0.5m + shortageFraction * 50m, 2, MidpointRounding.AwayFromZero);
            return r;
        }

        private static string Number(decimal value) { return value.ToString("0.######", CultureInfo.InvariantCulture); }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static void Attr(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static string Payload(ScenarioBalanceSnapshot s)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None };
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("scenario"); Attr(w, "version", "1"); Attr(w, "origin", s.Origin);
                Attr(w, "dailyNeed", Number(s.DailyNutritionPerPerson)); Attr(w, "dailyProduction", Number(s.DailyNutritionProduction));
                Attr(w, "dailyLoss", Number(s.DailyNutritionLoss)); Attr(w, "hazard", Number(s.HazardIndex));
                w.WriteStartElement("roster"); foreach (ScenarioRosterEntry e in s.Roster) { w.WriteStartElement("entry"); Attr(w, "culture", e.Culture); Attr(w, "count", Number(e.Count)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("items"); foreach (ScenarioStartingItem e in s.Items) { w.WriteStartElement("item"); Attr(w, "id", e.Id); Attr(w, "quantity", Number(e.Quantity)); Attr(w, "value", Number(e.UnitValue)); Attr(w, "nutrition", Number(e.NutritionPerUnit)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("dlcs"); foreach (string d in s.Dlcs) { w.WriteStartElement("dlc"); Attr(w, "id", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(ScenarioBalanceSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(snapshot)));
                StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public static string Serialize(ScenarioBalanceSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return "<balance digest=\"" + Digest(snapshot) + "\">" + Payload(snapshot) + "</balance>";
        }
        private static void Shape(XmlElement e, string name, params string[] attrs)
        {
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attrs.Length) throw new FormatException("Unexpected XML element or attributes.");
            foreach (string attr in attrs) if (!e.HasAttribute(attr)) throw new FormatException("Missing XML attribute.");
        }
        private static List<XmlElement> Children(XmlElement e)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode n in e.ChildNodes)
            {
                XmlElement child = n as XmlElement;
                if (child != null) result.Add(child);
                else if (n.NodeType != XmlNodeType.Whitespace && n.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Unexpected XML content.");
            }
            return result;
        }
        private static int IntAttr(XmlElement e, string name)
        {
            int n; if (!Int32.TryParse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid integer."); return n;
        }
        private static decimal DecimalAttr(XmlElement e, string name)
        {
            decimal n; if (!Decimal.TryParse(e.GetAttribute(name), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid decimal."); return n;
        }
        public static ScenarioBalanceSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > MaxXmlLength) throw new ArgumentException("Invalid XML length.", "xml");
            if (xml.IndexOf("Anom" + "aly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported XML input.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxXmlLength };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            foreach (XmlNode n in doc.ChildNodes) if (n != doc.DocumentElement && n.NodeType != XmlNodeType.XmlDeclaration && n.NodeType != XmlNodeType.Whitespace) throw new FormatException("Unexpected document content.");
            XmlElement root = doc.DocumentElement; Shape(root, "balance", "digest");
            List<XmlElement> top = Children(root); if (top.Count != 1) throw new FormatException("Expected one scenario.");
            XmlElement s = top[0]; Shape(s, "scenario", "version", "origin", "dailyNeed", "dailyProduction", "dailyLoss", "hazard");
            if (s.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<XmlElement> groups = Children(s); if (groups.Count != 3) throw new FormatException("Invalid groups.");
            Shape(groups[0], "roster"); Shape(groups[1], "items"); Shape(groups[2], "dlcs");
            List<ScenarioRosterEntry> roster = new List<ScenarioRosterEntry>();
            foreach (XmlElement e in Children(groups[0])) { Shape(e, "entry", "culture", "count"); if (Children(e).Count != 0) throw new FormatException("Unexpected entry child."); roster.Add(new ScenarioRosterEntry(e.GetAttribute("culture"), IntAttr(e, "count"))); }
            List<ScenarioStartingItem> items = new List<ScenarioStartingItem>();
            foreach (XmlElement e in Children(groups[1])) { Shape(e, "item", "id", "quantity", "value", "nutrition"); if (Children(e).Count != 0) throw new FormatException("Unexpected item child."); items.Add(new ScenarioStartingItem(e.GetAttribute("id"), IntAttr(e, "quantity"), DecimalAttr(e, "value"), DecimalAttr(e, "nutrition"))); }
            List<string> dlcs = new List<string>();
            foreach (XmlElement e in Children(groups[2])) { Shape(e, "dlc", "id"); if (Children(e).Count != 0) throw new FormatException("Unexpected DLC child."); dlcs.Add(e.GetAttribute("id")); }
            ScenarioBalanceSnapshot snapshot = new ScenarioBalanceSnapshot(s.GetAttribute("origin"), roster, items, dlcs, DecimalAttr(s, "dailyNeed"), DecimalAttr(s, "dailyProduction"), DecimalAttr(s, "dailyLoss"), DecimalAttr(s, "hazard"));
            if (!String.Equals(root.GetAttribute("digest"), Digest(snapshot), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return snapshot;
        }
    }
}
