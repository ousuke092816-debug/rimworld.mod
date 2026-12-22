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
    // Offline planning inputs. Severity and thresholds are caller-defined, not game rules.
    public sealed class MedicalTriagePatient
    {
        public string Id { get; private set; }
        public int Severity { get; private set; }
        public int MedicineNeeded { get; private set; }
        public MedicalTriagePatient(string id, int severity, int medicineNeeded)
        {
            DelegatedMedicalTriageModel.CheckId(id);
            if (severity < 0 || severity > 100) throw new ArgumentOutOfRangeException("severity");
            if (medicineNeeded < 0) throw new ArgumentOutOfRangeException("medicineNeeded");
            Id = id; Severity = severity; MedicineNeeded = medicineNeeded;
        }
    }

    public sealed class MedicalTriageStock
    {
        public string Id { get; private set; }
        public int Quantity { get; private set; }
        // Lower numbers are consumed first; equal priorities use ordinal ID order.
        public int ConsumptionPriority { get; private set; }
        public MedicalTriageStock(string id, int quantity, int consumptionPriority)
        {
            DelegatedMedicalTriageModel.CheckId(id);
            if (quantity < 0) throw new ArgumentOutOfRangeException("quantity");
            if (consumptionPriority < 0 || consumptionPriority > 1000000) throw new ArgumentOutOfRangeException("consumptionPriority");
            Id = id; Quantity = quantity; ConsumptionPriority = consumptionPriority;
        }
    }

    public sealed class MedicalTriageReservation
    {
        public string Id { get; private set; }
        public string PatientId { get; private set; }
        public string StockId { get; private set; }
        public int Quantity { get; private set; }
        public MedicalTriageReservation(string id, string patientId, string stockId, int quantity)
        {
            DelegatedMedicalTriageModel.CheckId(id); DelegatedMedicalTriageModel.CheckId(patientId); DelegatedMedicalTriageModel.CheckId(stockId);
            if (quantity <= 0) throw new ArgumentOutOfRangeException("quantity");
            Id = id; PatientId = patientId; StockId = stockId; Quantity = quantity;
        }
    }

    public sealed class MedicalTriageAllocation
    {
        public string PatientId { get; private set; }
        public string StockId { get; private set; }
        public int Quantity { get; private set; }
        internal MedicalTriageAllocation(string patientId, string stockId, int quantity) { PatientId = patientId; StockId = stockId; Quantity = quantity; }
    }

    public sealed class MedicalTriageDecision
    {
        public string PatientId { get; private set; }
        public int Severity { get; private set; }
        public int Reserved { get; private set; }
        public int Planned { get; private set; }
        public int Shortfall { get; private set; }
        public bool Critical { get; private set; }
        public bool EmergencyTransferRecommended { get; private set; }
        internal MedicalTriageDecision(string id, int severity, int reserved, int planned, int shortfall, bool critical, bool transfer)
        { PatientId = id; Severity = severity; Reserved = reserved; Planned = planned; Shortfall = shortfall; Critical = critical; EmergencyTransferRecommended = transfer; }
    }

    public sealed class MedicalTriagePlan
    {
        private readonly ReadOnlyCollection<MedicalTriageDecision> decisions;
        private readonly ReadOnlyCollection<MedicalTriageAllocation> allocations;
        public ReadOnlyCollection<MedicalTriageDecision> Decisions { get { return decisions; } }
        public ReadOnlyCollection<MedicalTriageAllocation> Allocations { get { return allocations; } }
        internal MedicalTriagePlan(List<MedicalTriageDecision> d, List<MedicalTriageAllocation> a) { decisions = d.AsReadOnly(); allocations = a.AsReadOnly(); }
    }

    public sealed class DelegatedMedicalTriageModel
    {
        private readonly ReadOnlyCollection<MedicalTriagePatient> patients;
        private readonly ReadOnlyCollection<MedicalTriageStock> stocks;
        private readonly ReadOnlyCollection<MedicalTriageReservation> reservations;
        public ReadOnlyCollection<MedicalTriagePatient> Patients { get { return patients; } }
        public ReadOnlyCollection<MedicalTriageStock> Stocks { get { return stocks; } }
        public ReadOnlyCollection<MedicalTriageReservation> Reservations { get { return reservations; } }
        public int CriticalThreshold { get; private set; }
        public bool TransferRouteAvailable { get; private set; }
        public int TransferCapacity { get; private set; }

        internal static void CheckId(string value)
        {
            if (value == null) throw new ArgumentNullException("value");
            if (value.Length == 0 || value.Length > 128 || value != value.Trim()) throw new ArgumentException("Invalid identifier.");
            if (value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported content identifier.");
            foreach (char c in value) if (Char.IsControl(c) || Char.IsSurrogate(c)) throw new ArgumentException("Invalid identifier.");
            XmlConvert.VerifyXmlChars(value);
        }
        public DelegatedMedicalTriageModel(IEnumerable<MedicalTriagePatient> patientItems, IEnumerable<MedicalTriageStock> stockItems,
            IEnumerable<MedicalTriageReservation> reservationItems, int criticalThreshold, bool transferRouteAvailable, int transferCapacity)
        {
            if (patientItems == null) throw new ArgumentNullException("patientItems");
            if (stockItems == null) throw new ArgumentNullException("stockItems");
            if (reservationItems == null) throw new ArgumentNullException("reservationItems");
            if (criticalThreshold < 1 || criticalThreshold > 100) throw new ArgumentOutOfRangeException("criticalThreshold");
            if (transferCapacity < 0) throw new ArgumentOutOfRangeException("transferCapacity");
            List<MedicalTriagePatient> pp = new List<MedicalTriagePatient>();
            List<MedicalTriageStock> ss = new List<MedicalTriageStock>();
            List<MedicalTriageReservation> rr = new List<MedicalTriageReservation>();
            Dictionary<string, MedicalTriagePatient> pm = new Dictionary<string, MedicalTriagePatient>(StringComparer.Ordinal);
            Dictionary<string, MedicalTriageStock> sm = new Dictionary<string, MedicalTriageStock>(StringComparer.Ordinal);
            Dictionary<string, int> patientReserved = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> stockReserved = new Dictionary<string, int>(StringComparer.Ordinal);
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (MedicalTriagePatient p in patientItems) { if (p == null || pm.ContainsKey(p.Id)) throw new ArgumentException("Null or duplicate patient."); pm.Add(p.Id, p); pp.Add(p); }
            foreach (MedicalTriageStock s in stockItems) { if (s == null || sm.ContainsKey(s.Id)) throw new ArgumentException("Null or duplicate stock."); sm.Add(s.Id, s); ss.Add(s); }
            foreach (MedicalTriageReservation r in reservationItems)
            {
                if (r == null || !ids.Add(r.Id)) throw new ArgumentException("Null or duplicate reservation.");
                MedicalTriagePatient p; MedicalTriageStock s;
                if (!pm.TryGetValue(r.PatientId, out p) || !sm.TryGetValue(r.StockId, out s)) throw new ArgumentException("Reservation references unknown input.");
                int a; int b; patientReserved.TryGetValue(p.Id, out a); stockReserved.TryGetValue(s.Id, out b);
                if (r.Quantity > p.MedicineNeeded - a || r.Quantity > s.Quantity - b) throw new ArgumentException("Reservation exceeds need or stock.");
                patientReserved[p.Id] = a + r.Quantity; stockReserved[s.Id] = b + r.Quantity; rr.Add(r);
            }
            pp.Sort(delegate(MedicalTriagePatient a, MedicalTriagePatient b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            ss.Sort(delegate(MedicalTriageStock a, MedicalTriageStock b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            rr.Sort(delegate(MedicalTriageReservation a, MedicalTriageReservation b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            patients = pp.AsReadOnly(); stocks = ss.AsReadOnly(); reservations = rr.AsReadOnly();
            CriticalThreshold = criticalThreshold; TransferRouteAvailable = transferRouteAvailable; TransferCapacity = transferCapacity;
        }

        // Existing reservations are preserved. Planning does not consume stock or create durable reservations.
        // All critical patients are candidates for transfer; route availability and capacity gate recommendations.
        public MedicalTriagePlan Plan()
        {
            Dictionary<string, int> available = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> reserved = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (MedicalTriageStock s in stocks) available.Add(s.Id, s.Quantity);
            foreach (MedicalTriageReservation r in reservations) { available[r.StockId] -= r.Quantity; int n; reserved.TryGetValue(r.PatientId, out n); reserved[r.PatientId] = n + r.Quantity; }
            List<MedicalTriagePatient> order = new List<MedicalTriagePatient>(patients);
            order.Sort(delegate(MedicalTriagePatient a, MedicalTriagePatient b) { int c = b.Severity.CompareTo(a.Severity); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<MedicalTriageStock> stockOrder = new List<MedicalTriageStock>(stocks);
            stockOrder.Sort(delegate(MedicalTriageStock a, MedicalTriageStock b) { int c = a.ConsumptionPriority.CompareTo(b.ConsumptionPriority); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<MedicalTriageDecision> decisions = new List<MedicalTriageDecision>(); List<MedicalTriageAllocation> allocations = new List<MedicalTriageAllocation>();
            int capacity = TransferCapacity;
            foreach (MedicalTriagePatient p in order)
            {
                int held; reserved.TryGetValue(p.Id, out held); int need = p.MedicineNeeded - held; int planned = 0;
                foreach (MedicalTriageStock s in stockOrder)
                {
                    int n = Math.Min(need, available[s.Id]);
                    if (n > 0) { allocations.Add(new MedicalTriageAllocation(p.Id, s.Id, n)); available[s.Id] -= n; need -= n; planned += n; }
                    if (need == 0) break;
                }
                bool critical = p.Severity >= CriticalThreshold; bool transfer = critical && TransferRouteAvailable && capacity > 0;
                if (transfer) capacity--;
                decisions.Add(new MedicalTriageDecision(p.Id, p.Severity, held, planned, need, critical, transfer));
            }
            return new MedicalTriagePlan(decisions, allocations);
        }

        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value)); StringBuilder b = new StringBuilder(64); foreach (byte x in bytes) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        private static XmlWriterSettings WriterSettings() { XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize; return s; }
        private string StateXml()
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, WriterSettings()))
            {
                w.WriteStartElement("state"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("critical", Number(CriticalThreshold)); w.WriteAttributeString("route", TransferRouteAvailable ? "true" : "false"); w.WriteAttributeString("capacity", Number(TransferCapacity));
                foreach (MedicalTriagePatient p in patients) { w.WriteStartElement("patient"); w.WriteAttributeString("id", p.Id); w.WriteAttributeString("severity", Number(p.Severity)); w.WriteAttributeString("need", Number(p.MedicineNeeded)); w.WriteEndElement(); }
                foreach (MedicalTriageStock s in stocks) { w.WriteStartElement("stock"); w.WriteAttributeString("id", s.Id); w.WriteAttributeString("quantity", Number(s.Quantity)); w.WriteAttributeString("priority", Number(s.ConsumptionPriority)); w.WriteEndElement(); }
                foreach (MedicalTriageReservation r in reservations) { w.WriteStartElement("reservation"); w.WriteAttributeString("id", r.Id); w.WriteAttributeString("patient", r.PatientId); w.WriteAttributeString("stock", r.StockId); w.WriteAttributeString("quantity", Number(r.Quantity)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest { get { return Hash(StateXml()); } }
        public string ToXml() { string state = StateXml(); return "<medicalTriage digest=\"" + Hash(state) + "\">" + state + "</medicalTriage>"; }

        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Invalid attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static int IntAttribute(XmlElement e, string name)
        {
            int value; string text = e.GetAttribute(name);
            if (!Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) || Number(value) != text) throw new FormatException("Invalid integer.");
            return value;
        }
        private static void Empty(XmlElement e) { if (e.HasChildNodes) throw new FormatException("Unexpected child content."); }
        public static DelegatedMedicalTriageModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 10000000) throw new ArgumentException("Invalid XML length.");
            if (xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported content.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "medicalTriage" || doc.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid state.");
            XmlElement state = (XmlElement)root.FirstChild;
            if (state.Name != "state") throw new FormatException("Invalid state.");
            Attributes(state, "version", "critical", "route", "capacity");
            if (state.GetAttribute("version") != "1") throw new FormatException("Invalid version.");
            string route = state.GetAttribute("route"); if (route != "true" && route != "false") throw new FormatException("Invalid route.");
            List<MedicalTriagePatient> pp = new List<MedicalTriagePatient>(); List<MedicalTriageStock> ss = new List<MedicalTriageStock>(); List<MedicalTriageReservation> rr = new List<MedicalTriageReservation>();
            foreach (XmlNode node in state.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Unexpected state content."); Empty(e);
                if (e.Name == "patient") { Attributes(e, "id", "severity", "need"); pp.Add(new MedicalTriagePatient(e.GetAttribute("id"), IntAttribute(e, "severity"), IntAttribute(e, "need"))); }
                else if (e.Name == "stock") { Attributes(e, "id", "quantity", "priority"); ss.Add(new MedicalTriageStock(e.GetAttribute("id"), IntAttribute(e, "quantity"), IntAttribute(e, "priority"))); }
                else if (e.Name == "reservation") { Attributes(e, "id", "patient", "stock", "quantity"); rr.Add(new MedicalTriageReservation(e.GetAttribute("id"), e.GetAttribute("patient"), e.GetAttribute("stock"), IntAttribute(e, "quantity"))); }
                else throw new FormatException("Unknown state element.");
            }
            DelegatedMedicalTriageModel result = new DelegatedMedicalTriageModel(pp, ss, rr, IntAttribute(state, "critical"), route == "true", IntAttribute(state, "capacity"));
            if (!String.Equals(root.GetAttribute("digest"), result.Digest, StringComparison.Ordinal)) throw new FormatException("Integrity digest mismatch.");
            return result;
        }
    }
}
