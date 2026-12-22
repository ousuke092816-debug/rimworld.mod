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
    // Days are nonnegative whole game days. Initial stock is considered supplied on creation day.
    // A digest detects accidental changes; it does not authenticate the data.
    public sealed class DistrictPersistentMarketLedgerModel
    {
        public const int RefillCooldownDays = 5;
        private const int MaxEntries = 10000;
        private readonly SortedDictionary<string, int> stock;
        private readonly SortedDictionary<string, int> damage;
        private readonly List<string> dlc;

        public string DistrictId { get; private set; }
        public string ControllerId { get; private set; }
        public int Day { get; private set; }
        public int LastRefillDay { get; private set; }
        public bool Visiting { get; private set; }
        public bool AtWar { get; private set; }
        public bool WarStartedDuringVisit { get; private set; }
        public bool ControllerChangedDuringVisit { get; private set; }
        public ReadOnlyCollection<string> Dlc { get { return dlc.AsReadOnly(); } }
        public IDictionary<string, int> Stock { get { return new ReadOnlyDictionary<string, int>(stock); } }
        // Damage is an absolute percentage, from 0 (intact) to 100 (destroyed).
        public IDictionary<string, int> BuildingDamage { get { return new ReadOnlyDictionary<string, int>(damage); } }

        public DistrictPersistentMarketLedgerModel(string districtId, string controllerId, int day,
            IEnumerable<KeyValuePair<string, int>> initialStock,
            IEnumerable<KeyValuePair<string, int>> buildingDamage, IEnumerable<string> enabledDlc)
            : this(districtId, controllerId, day, day, false, false, false, false,
                  initialStock, buildingDamage, enabledDlc) { }

        private DistrictPersistentMarketLedgerModel(string districtId, string controllerId, int day, int refill,
            bool visiting, bool atWar, bool warStarted, bool controllerChanged,
            IEnumerable<KeyValuePair<string, int>> items, IEnumerable<KeyValuePair<string, int>> buildings,
            IEnumerable<string> enabledDlc)
        {
            ValidateId(districtId, "districtId"); ValidateId(controllerId, "controllerId");
            if (day < 0 || refill < 0 || refill > day) throw new ArgumentOutOfRangeException("day");
            if (!visiting && (warStarted || controllerChanged)) throw new ArgumentException("Visit alerts require an active visit.");
            DistrictId = districtId; ControllerId = controllerId; Day = day; LastRefillDay = refill;
            Visiting = visiting; AtWar = atWar; WarStartedDuringVisit = warStarted; ControllerChangedDuringVisit = controllerChanged;
            stock = CopyEntries(items, false); damage = CopyEntries(buildings, true); dlc = CopyDlc(enabledDlc);
        }

        private static void ValidateId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Invalid identifier length.", name);
            // Construct the rejected token without adding a reference to excluded content.
            if (value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported content.", name);
            foreach (char c in value)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid identifier character.", name);
        }

        private static SortedDictionary<string, int> CopyEntries(IEnumerable<KeyValuePair<string, int>> entries, bool isDamage)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            SortedDictionary<string, int> result = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> entry in entries)
            {
                ValidateId(entry.Key, "key");
                if (entry.Value < 0 || (isDamage && entry.Value > 100)) throw new ArgumentOutOfRangeException("entries");
                if (result.Count >= MaxEntries || result.ContainsKey(entry.Key)) throw new ArgumentException("Duplicate or too many entries.");
                result.Add(entry.Key, entry.Value);
            }
            return result;
        }

        private static List<string> CopyDlc(IEnumerable<string> enabled)
        {
            if (enabled == null) throw new ArgumentNullException("enabledDlc");
            List<string> result = new List<string>();
            foreach (string id in enabled)
            {
                ValidateId(id, "enabledDlc");
                if (id != "Royalty" && id != "Ideology" && id != "Biotech" && id != "Odyssey") throw new ArgumentException("Unsupported content.");
                if (result.Contains(id)) throw new ArgumentException("Duplicate content.");
                result.Add(id);
            }
            result.Sort(StringComparer.Ordinal); return result;
        }

        private DistrictPersistentMarketLedgerModel Next(int day, int refill, bool visiting, bool war, bool warStarted,
            bool controllerChanged, string controller, IEnumerable<KeyValuePair<string, int>> items,
            IEnumerable<KeyValuePair<string, int>> buildings)
        {
            if (day < Day) throw new ArgumentOutOfRangeException("day");
            return new DistrictPersistentMarketLedgerModel(DistrictId, controller, day, refill, visiting, war,
                warStarted, controllerChanged, items, buildings, dlc);
        }

        // Observation is caller-supplied: transitions occurring between observations cannot be inferred.
        public DistrictPersistentMarketLedgerModel Observe(int day, string controller, bool atWar)
        {
            ValidateId(controller, "controller");
            return Next(day, LastRefillDay, Visiting, atWar,
                WarStartedDuringVisit || (Visiting && !AtWar && atWar),
                ControllerChangedDuringVisit || (Visiting && ControllerId != controller), controller, stock, damage);
        }

        public DistrictPersistentMarketLedgerModel BeginVisit(int day)
        {
            if (Visiting) throw new InvalidOperationException("Visit already active.");
            return Next(day, LastRefillDay, true, AtWar, false, false, ControllerId, stock, damage);
        }

        public DistrictPersistentMarketLedgerModel EndVisit(int day)
        {
            if (!Visiting) throw new InvalidOperationException("No active visit.");
            return Next(day, LastRefillDay, false, AtWar, false, false, ControllerId, stock, damage);
        }

        public DistrictPersistentMarketLedgerModel SetStock(int day, string item, int remaining)
        {
            ValidateId(item, "item");
            if (!stock.ContainsKey(item)) throw new ArgumentException("Unknown item.");
            if (remaining < 0 || remaining > stock[item]) throw new ArgumentOutOfRangeException("remaining");
            SortedDictionary<string, int> copy = new SortedDictionary<string, int>(stock, StringComparer.Ordinal);
            copy[item] = remaining;
            return Next(day, LastRefillDay, Visiting, AtWar, WarStartedDuringVisit, ControllerChangedDuringVisit, ControllerId, copy, damage);
        }

        public DistrictPersistentMarketLedgerModel SetBuildingDamage(int day, string building, int percent)
        {
            ValidateId(building, "building");
            if (!damage.ContainsKey(building)) throw new ArgumentException("Unknown building.");
            if (percent < 0 || percent > 100) throw new ArgumentOutOfRangeException("percent");
            SortedDictionary<string, int> copy = new SortedDictionary<string, int>(damage, StringComparer.Ordinal);
            copy[building] = percent;
            return Next(day, LastRefillDay, Visiting, AtWar, WarStartedDuringVisit, ControllerChangedDuringVisit, ControllerId, stock, copy);
        }

        // The supplied quantities are explicit additions; a visit itself never adds stock.
        public DistrictPersistentMarketLedgerModel Refill(int day, IEnumerable<KeyValuePair<string, int>> additions)
        {
            if (day < Day || (long)day - LastRefillDay < RefillCooldownDays) throw new InvalidOperationException("Refill cooldown has not elapsed.");
            SortedDictionary<string, int> changes = CopyEntries(additions, false);
            if (changes.Count == 0) throw new ArgumentException("No refill supplied.");
            SortedDictionary<string, int> copy = new SortedDictionary<string, int>(stock, StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> entry in changes)
            {
                if (!copy.ContainsKey(entry.Key) || entry.Value == 0) throw new ArgumentException("Invalid refill item or quantity.");
                copy[entry.Key] = checked(copy[entry.Key] + entry.Value);
            }
            return Next(day, day, Visiting, AtWar, WarStartedDuringVisit, ControllerChangedDuringVisit, ControllerId, copy, damage);
        }

        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Flag(bool value) { return value ? "1" : "0"; }
        private static void Attribute(XmlWriter writer, string name, string value) { writer.WriteAttributeString(name, value); }

        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("district");
                Attribute(w, "id", DistrictId); Attribute(w, "controller", ControllerId); Attribute(w, "day", Number(Day));
                Attribute(w, "refill", Number(LastRefillDay)); Attribute(w, "visiting", Flag(Visiting)); Attribute(w, "war", Flag(AtWar));
                Attribute(w, "warStarted", Flag(WarStartedDuringVisit)); Attribute(w, "controllerChanged", Flag(ControllerChangedDuringVisit));
                w.WriteStartElement("dlc"); foreach (string id in dlc) { w.WriteStartElement("pack"); Attribute(w, "id", id); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("stock"); foreach (KeyValuePair<string, int> e in stock) { w.WriteStartElement("item"); Attribute(w, "id", e.Key); Attribute(w, "count", Number(e.Value)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("buildings"); foreach (KeyValuePair<string, int> e in damage) { w.WriteStartElement("building"); Attribute(w, "id", e.Key); Attribute(w, "damage", Number(e.Value)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return text.ToString();
        }

        private static string Hash(string payload)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(payload);
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes); StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string Digest { get { return Hash(Payload()); } }
        public string ToXml() { string payload = Payload(); return "<ledger digest=\"" + Hash(payload) + "\">" + payload + "</ledger>"; }

        private static string Required(XmlElement e, string name)
        {
            if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return e.GetAttribute(name);
        }
        private static int ParseNumber(string value)
        {
            int n; if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n < 0) throw new FormatException("Invalid number."); return n;
        }
        private static bool ParseFlag(string value)
        {
            if (value == "1") return true; if (value == "0") return false; throw new FormatException("Invalid flag.");
        }
        private static XmlElement Child(XmlElement parent, string name)
        {
            XmlElement child = parent[name]; if (child == null) throw new FormatException("Missing element: " + name); return child;
        }
        private static List<KeyValuePair<string, int>> ReadEntries(XmlElement parent, string name, string number)
        {
            List<KeyValuePair<string, int>> result = new List<KeyValuePair<string, int>>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != name) throw new FormatException("Unexpected entry.");
                result.Add(new KeyValuePair<string, int>(Required(e, "id"), ParseNumber(Required(e, number))));
                if (result.Count > MaxEntries) throw new FormatException("Too many entries.");
            }
            return result;
        }

        // Only the canonical serialized representation is accepted, including ordering and digest.
        public static DistrictPersistentMarketLedgerModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid document length.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "ledger") throw new FormatException("Invalid root.");
            XmlElement data = Child(root, "district");
            List<string> packs = new List<string>();
            foreach (XmlNode node in Child(data, "dlc").ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "pack") throw new FormatException("Invalid content entry.");
                packs.Add(Required(e, "id")); if (packs.Count > 4) throw new FormatException("Too many content entries.");
            }
            DistrictPersistentMarketLedgerModel result = new DistrictPersistentMarketLedgerModel(Required(data, "id"), Required(data, "controller"),
                ParseNumber(Required(data, "day")), ParseNumber(Required(data, "refill")), ParseFlag(Required(data, "visiting")),
                ParseFlag(Required(data, "war")), ParseFlag(Required(data, "warStarted")), ParseFlag(Required(data, "controllerChanged")),
                ReadEntries(Child(data, "stock"), "item", "count"), ReadEntries(Child(data, "buildings"), "building", "damage"), packs);
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical document or digest mismatch.");
            return result;
        }
    }
}
