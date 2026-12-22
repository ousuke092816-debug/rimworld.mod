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
    public enum FoodReserveWarning { None, SevenDays, ThreeDays, OneDay }

    // An acknowledgement of food already moved in this model, keyed by a stable transport ID.
    public sealed class FoodTransportReceipt
    {
        public string TransportId { get; private set; }
        public long Amount { get; private set; }

        public FoodTransportReceipt(string transportId, long amount)
        {
            DelegatedFoodReserveAndStarvationGuardModel.CheckId(transportId, "transportId");
            if (amount <= 0) throw new ArgumentOutOfRangeException("amount");
            TransportId = transportId;
            Amount = amount;
        }
    }

    // Quantities and daily consumption use the same caller-defined integer food unit.
    // The caller is responsible for ensuring that an actual transport occurred exactly once.
    public sealed class DelegatedFoodReserveAndStarvationGuardModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<FoodTransportReceipt> receipts;
        public string SiteId { get; private set; }
        public string HomeId { get; private set; }
        public int Day { get; private set; }
        public long HomeFood { get; private set; }
        public long Reserve { get; private set; }
        public long DailyConsumption { get; private set; }
        public long TotalUnmetConsumption { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<FoodTransportReceipt> Receipts { get { return receipts; } }

        public DelegatedFoodReserveAndStarvationGuardModel(string siteId, string homeId, int day,
            long homeFood, long reserve, long dailyConsumption, long totalUnmetConsumption,
            IEnumerable<string> enabledDlcs, IEnumerable<FoodTransportReceipt> transportReceipts)
        {
            CheckId(siteId, "siteId");
            CheckId(homeId, "homeId");
            if (siteId == homeId) throw new ArgumentException("Home and delegated site must differ.");
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (homeFood < 0) throw new ArgumentOutOfRangeException("homeFood");
            if (reserve < 0) throw new ArgumentOutOfRangeException("reserve");
            if (dailyConsumption < 0) throw new ArgumentOutOfRangeException("dailyConsumption");
            if (totalUnmetConsumption < 0) throw new ArgumentOutOfRangeException("totalUnmetConsumption");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (transportReceipts == null) throw new ArgumentNullException("transportReceipts");
            SortedSet<string> dlcSet = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string dlc in enabledDlcs)
            {
                if (dlc == null) throw new ArgumentNullException("enabledDlcs");
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "enabledDlcs");
                if (!dlcSet.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
            }
            SortedDictionary<string, FoodTransportReceipt> sorted = new SortedDictionary<string, FoodTransportReceipt>(StringComparer.Ordinal);
            foreach (FoodTransportReceipt receipt in transportReceipts)
            {
                if (receipt == null) throw new ArgumentException("Null transport receipt.", "transportReceipts");
                if (sorted.ContainsKey(receipt.TransportId)) throw new ArgumentException("Duplicate transport ID.", "transportReceipts");
                sorted.Add(receipt.TransportId, receipt);
            }
            SiteId = siteId; HomeId = homeId; Day = day; HomeFood = homeFood; Reserve = reserve;
            DailyConsumption = dailyConsumption; TotalUnmetConsumption = totalUnmetConsumption;
            dlcs = new List<string>(dlcSet).AsReadOnly();
            receipts = new List<FoodTransportReceipt>(sorted.Values).AsReadOnly();
        }

        internal static void CheckId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid identifier.", name);
            foreach (char c in value)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                    (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid identifier.", name);
        }

        // Inclusive thresholds; no demand means no depletion warning, even for an empty reserve.
        public FoodReserveWarning Warning
        {
            get
            {
                if (DailyConsumption == 0) return FoodReserveWarning.None;
                if ((decimal)Reserve <= (decimal)DailyConsumption) return FoodReserveWarning.OneDay;
                if ((decimal)Reserve <= (decimal)DailyConsumption * 3m) return FoodReserveWarning.ThreeDays;
                if ((decimal)Reserve <= (decimal)DailyConsumption * 7m) return FoodReserveWarning.SevenDays;
                return FoodReserveWarning.None;
            }
        }

        // A day is charged at most once: callers pass an absolute day, never a duration.
        public DelegatedFoodReserveAndStarvationGuardModel AdvanceToDay(int targetDay)
        {
            if (targetDay < Day) throw new ArgumentOutOfRangeException("targetDay");
            if (targetDay == Day) return this;
            decimal demand = (decimal)(targetDay - Day) * DailyConsumption;
            decimal consumed = Math.Min(demand, (decimal)Reserve);
            decimal unmet = demand - consumed + TotalUnmetConsumption;
            if (unmet > long.MaxValue) throw new OverflowException("Unmet food exceeds the supported range.");
            return new DelegatedFoodReserveAndStarvationGuardModel(SiteId, HomeId, targetDay, HomeFood,
                Reserve - (long)consumed, DailyConsumption, (long)unmet, dlcs, receipts);
        }

        // Replay of the same ID and amount is a no-op; mismatched replay is an error.
        // Updating the returned snapshot and the external inventory atomically is the caller's responsibility.
        public DelegatedFoodReserveAndStarvationGuardModel ApplyTransport(string transportId, long amount)
        {
            CheckId(transportId, "transportId");
            if (amount <= 0) throw new ArgumentOutOfRangeException("amount");
            foreach (FoodTransportReceipt receipt in receipts)
                if (receipt.TransportId == transportId)
                {
                    if (receipt.Amount != amount) throw new InvalidOperationException("Transport ID already has a different amount.");
                    return this;
                }
            if (amount > HomeFood) throw new InvalidOperationException("Insufficient home food.");
            if (amount > long.MaxValue - Reserve) throw new OverflowException("Reserve exceeds the supported range.");
            List<FoodTransportReceipt> updated = new List<FoodTransportReceipt>(receipts);
            updated.Add(new FoodTransportReceipt(transportId, amount));
            return new DelegatedFoodReserveAndStarvationGuardModel(SiteId, HomeId, Day, HomeFood - amount,
                Reserve + amount, DailyConsumption, TotalUnmetConsumption, dlcs, updated);
        }

        // The digest covers the normalized payload, excluding the digest attribute itself.
        public string ComputeDigest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(WriteXml(null)));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string ToXml() { return WriteXml(ComputeDigest()); }

        private string WriteXml(string digest)
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(output, settings))
            {
                w.WriteStartElement("foodReserve");
                w.WriteAttributeString("version", "1");
                w.WriteAttributeString("site", SiteId); w.WriteAttributeString("home", HomeId);
                Number(w, "day", Day); Number(w, "homeFood", HomeFood); Number(w, "reserve", Reserve);
                Number(w, "daily", DailyConsumption); Number(w, "unmet", TotalUnmetConsumption);
                if (digest != null) w.WriteAttributeString("sha256", digest);
                w.WriteStartElement("dlcs");
                foreach (string dlc in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", dlc); w.WriteEndElement(); }
                w.WriteEndElement();
                w.WriteStartElement("receipts");
                foreach (FoodTransportReceipt r in receipts)
                { w.WriteStartElement("receipt"); w.WriteAttributeString("id", r.TransportId); Number(w, "amount", r.Amount); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return output.ToString();
        }

        private static void Number(XmlWriter w, string name, long number)
        { w.WriteAttributeString(name, number.ToString(CultureInfo.InvariantCulture)); }

        public static DelegatedFoodReserveAndStarvationGuardModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0) throw new ArgumentException("Empty XML.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 10000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader text = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(text, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            Attributes(root, "foodReserve", "version", "site", "home", "day", "homeFood", "reserve", "daily", "unmet", "sha256");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<XmlElement> sections = Children(root);
            if (sections.Count != 2) throw new FormatException("Expected two sections.");
            Attributes(sections[0], "dlcs"); Attributes(sections[1], "receipts");
            List<string> dlcs = new List<string>();
            foreach (XmlElement e in Children(sections[0]))
            { Attributes(e, "dlc", "name"); Empty(e); dlcs.Add(e.GetAttribute("name")); }
            List<FoodTransportReceipt> receipts = new List<FoodTransportReceipt>();
            foreach (XmlElement e in Children(sections[1]))
            { Attributes(e, "receipt", "id", "amount"); Empty(e); receipts.Add(new FoodTransportReceipt(e.GetAttribute("id"), ParseLong(e, "amount"))); }
            long day = ParseLong(root, "day");
            if (day > int.MaxValue) throw new FormatException("Day is out of range.");
            DelegatedFoodReserveAndStarvationGuardModel model = new DelegatedFoodReserveAndStarvationGuardModel(
                root.GetAttribute("site"), root.GetAttribute("home"), (int)day, ParseLong(root, "homeFood"),
                ParseLong(root, "reserve"), ParseLong(root, "daily"), ParseLong(root, "unmet"), dlcs, receipts);
            string digest = root.GetAttribute("sha256");
            if (!String.Equals(digest, model.ComputeDigest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }

        private static long ParseLong(XmlElement element, string attribute)
        {
            long value;
            string text = element.GetAttribute(attribute);
            if (!Int64.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) ||
                value.ToString(CultureInfo.InvariantCulture) != text) throw new FormatException("Invalid number: " + attribute);
            return value;
        }

        private static void Attributes(XmlElement element, string name, params string[] names)
        {
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length)
                throw new FormatException("Unexpected element or attributes: " + name);
            foreach (string attribute in names)
                if (!element.HasAttribute(attribute)) throw new FormatException("Missing attribute: " + attribute);
        }

        private static List<XmlElement> Children(XmlElement parent)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child != null) result.Add(child);
                else if (node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.SignificantWhitespace)
                    throw new FormatException("Unexpected XML content.");
            }
            return result;
        }

        private static void Empty(XmlElement element)
        { if (Children(element).Count != 0) throw new FormatException("Unexpected child element."); }
    }
}
