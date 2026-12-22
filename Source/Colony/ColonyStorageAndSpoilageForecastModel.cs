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
    // Quantities and consumption use the same caller-defined unit. A lot expires at
    // the start of ExpiryDay (day zero is the first simulated day).
    public sealed class StorageForecastLot
    {
        public string Id { get; private set; }
        public decimal Quantity { get; private set; }
        public int ExpiryDay { get; private set; }
        public StorageForecastLot(string id, decimal quantity, int expiryDay)
        {
            if (String.IsNullOrWhiteSpace(id) || id != id.Trim() || id.Length > 128) throw new ArgumentException("Invalid lot ID.", "id");
            XmlConvert.VerifyXmlChars(id);
            if (quantity < 0 || quantity > 1000000m) throw new ArgumentOutOfRangeException("quantity");
            if (expiryDay < 0 || expiryDay > 1000000) throw new ArgumentOutOfRangeException("expiryDay");
            Id = id; Quantity = quantity; ExpiryDay = expiryDay;
        }
    }

    public sealed class ColonyStorageAndSpoilageForecastModel
    {
        private readonly ReadOnlyCollection<StorageForecastLot> lots;
        private readonly ReadOnlyCollection<string> dlcs;
        public IList<StorageForecastLot> Lots { get { return lots; } }
        public IList<string> Dlcs { get { return dlcs; } }
        public decimal DailyConsumption { get; private set; }
        public int ForecastDays { get; private set; }
        public int WinterDays { get; private set; }
        public int EmergencyThresholdDays { get; private set; }
        public int SafeDays { get; private set; }
        public decimal SpoiledQuantity { get; private set; }
        public decimal RemainingQuantity { get; private set; }
        public bool WinterSafe { get { return SafeDays >= WinterDays; } }
        public bool EmergencyRationTriggered { get { return SafeDays <= EmergencyThresholdDays; } }

        public ColonyStorageAndSpoilageForecastModel(IEnumerable<StorageForecastLot> lots, IEnumerable<string> dlcs, decimal dailyConsumption, int forecastDays, int winterDays, int emergencyThresholdDays)
        {
            if (lots == null) throw new ArgumentNullException("lots");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (dailyConsumption <= 0 || dailyConsumption > 1000000m) throw new ArgumentOutOfRangeException("dailyConsumption");
            if (forecastDays < 1 || forecastDays > 10000) throw new ArgumentOutOfRangeException("forecastDays");
            if (winterDays < 0 || winterDays > forecastDays) throw new ArgumentOutOfRangeException("winterDays");
            if (emergencyThresholdDays < 0 || emergencyThresholdDays > forecastDays) throw new ArgumentOutOfRangeException("emergencyThresholdDays");
            List<StorageForecastLot> ls = new List<StorageForecastLot>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (StorageForecastLot lot in lots) {
                if (lot == null) throw new ArgumentException("Null lot.", "lots");
                if (!ids.Add(lot.Id)) throw new ArgumentException("Duplicate lot ID.", "lots");
                ls.Add(lot); if (ls.Count > 10000) throw new ArgumentException("Too many lots.", "lots");
            }
            if (ls.Count == 0) throw new ArgumentException("At least one lot is required.", "lots");
            ls.Sort(delegate(StorageForecastLot a, StorageForecastLot b) { int c = a.ExpiryDay.CompareTo(b.ExpiryDay); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> ds = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs) {
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(d)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                ds.Add(d);
            }
            ds.Sort(StringComparer.Ordinal);
            this.lots = ls.AsReadOnly(); this.dlcs = ds.AsReadOnly();
            DailyConsumption = dailyConsumption; ForecastDays = forecastDays; WinterDays = winterDays; EmergencyThresholdDays = emergencyThresholdDays;
            decimal[] remaining = new decimal[ls.Count];
            for (int i = 0; i < ls.Count; i++) remaining[i] = ls[i].Quantity;
            decimal spoiled = 0; int safe = 0; bool shortage = false;
            for (int day = 0; day < forecastDays; day++) {
                for (int i = 0; i < ls.Count; i++) if (ls[i].ExpiryDay <= day) { spoiled += remaining[i]; remaining[i] = 0; }
                decimal need = dailyConsumption;
                for (int i = 0; i < ls.Count && need > 0; i++) { decimal take = Math.Min(need, remaining[i]); remaining[i] -= take; need -= take; }
                if (need > 0) shortage = true;
                if (!shortage) safe++;
            }
            decimal total = 0; foreach (decimal n in remaining) total += n;
            SafeDays = safe; SpoiledQuantity = spoiled; RemainingQuantity = total;
        }

        private static string Number(decimal n) { return n.ToString("0.############################", CultureInfo.InvariantCulture); }
        private string WriteXml(string digest)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings)) {
                w.WriteStartElement("storageForecast");
                w.WriteAttributeString("version", "1");
                w.WriteAttributeString("daily", Number(DailyConsumption));
                w.WriteAttributeString("days", ForecastDays.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("winter", WinterDays.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("threshold", EmergencyThresholdDays.ToString(CultureInfo.InvariantCulture));
                if (digest != null) w.WriteAttributeString("sha256", digest);
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (StorageForecastLot lot in lots) { w.WriteStartElement("lot"); w.WriteAttributeString("id", lot.Id); w.WriteAttributeString("quantity", Number(lot.Quantity)); w.WriteAttributeString("expiry", lot.ExpiryDay.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create()) {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(WriteXml(null)));
                StringBuilder b = new StringBuilder(64); foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }
        public string ToXml() { return WriteXml(Digest()); }
        public static ColonyStorageAndSpoilageForecastModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "storageForecast" || root.GetAttribute("version") != "1") throw new FormatException("Invalid forecast root.");
            List<string> ds = new List<string>(); List<StorageForecastLot> ls = new List<StorageForecastLot>();
            foreach (XmlNode node in root.ChildNodes) {
                XmlElement e = node as XmlElement;
                if (e == null) throw new FormatException("Invalid child.");
                if (e.Name == "dlc") ds.Add(e.GetAttribute("name"));
                else if (e.Name == "lot") ls.Add(new StorageForecastLot(e.GetAttribute("id"), Decimal.Parse(e.GetAttribute("quantity"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture), Int32.Parse(e.GetAttribute("expiry"), NumberStyles.None, CultureInfo.InvariantCulture)));
                else throw new FormatException("Invalid child.");
            }
            ColonyStorageAndSpoilageForecastModel result = new ColonyStorageAndSpoilageForecastModel(ls, ds, Decimal.Parse(root.GetAttribute("daily"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture), Int32.Parse(root.GetAttribute("days"), NumberStyles.None, CultureInfo.InvariantCulture), Int32.Parse(root.GetAttribute("winter"), NumberStyles.None, CultureInfo.InvariantCulture), Int32.Parse(root.GetAttribute("threshold"), NumberStyles.None, CultureInfo.InvariantCulture));
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or invalid forecast XML or digest.");
            return result;
        }
    }
}
