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
    public enum EpidemicReservationState { HeldUnresolved = 1, Resolved = 2 }

    public sealed class EpidemicPatient
    {
        public string Id { get; private set; }
        public int Injury { get; private set; }
        public int Infection { get; private set; }
        public int MedicineNeeded { get; private set; }
        public EpidemicPatient(string id, int injury, int infection, int medicineNeeded)
        {
            DelegatedMedicalTriageAndEpidemicModel.Token(id);
            if (injury < 0 || injury > 100) throw new ArgumentOutOfRangeException("injury");
            if (infection < 0 || infection > 100) throw new ArgumentOutOfRangeException("infection");
            if (medicineNeeded < 0) throw new ArgumentOutOfRangeException("medicineNeeded");
            Id = id; Injury = injury; Infection = infection; MedicineNeeded = medicineNeeded;
        }
    }

    public sealed class EpidemicMedicineStock
    {
        public string Id { get; private set; }
        public int Quantity { get; private set; }
        public EpidemicMedicineStock(string id, int quantity)
        {
            DelegatedMedicalTriageAndEpidemicModel.Token(id);
            if (quantity < 0) throw new ArgumentOutOfRangeException("quantity");
            Id = id; Quantity = quantity;
        }
    }

    // Quantity is held in full until external evidence establishes actual consumption.
    public sealed class EpidemicMedicineReservation
    {
        public string Id { get; private set; }
        public string PatientId { get; private set; }
        public string StockId { get; private set; }
        public int Quantity { get; private set; }
        public EpidemicReservationState State { get; private set; }
        public int Consumed { get; private set; }
        public string EvidenceId { get; private set; }
        public EpidemicMedicineReservation(string id, string patientId, string stockId, int quantity,
            EpidemicReservationState state, int consumed, string evidenceId)
        {
            DelegatedMedicalTriageAndEpidemicModel.Token(id);
            DelegatedMedicalTriageAndEpidemicModel.Token(patientId);
            DelegatedMedicalTriageAndEpidemicModel.Token(stockId);
            if (quantity <= 0) throw new ArgumentOutOfRangeException("quantity");
            if (consumed < 0 || consumed > quantity) throw new ArgumentOutOfRangeException("consumed");
            if (state == EpidemicReservationState.HeldUnresolved)
            {
                if (consumed != 0 || evidenceId != null) throw new ArgumentException("Unresolved reservations cannot assert an outcome.");
            }
            else if (state == EpidemicReservationState.Resolved) DelegatedMedicalTriageAndEpidemicModel.Token(evidenceId);
            else throw new ArgumentOutOfRangeException("state");
            Id = id; PatientId = patientId; StockId = stockId; Quantity = quantity;
            State = state; Consumed = consumed; EvidenceId = evidenceId;
        }
    }

    public sealed class EpidemicTriageDecision
    {
        public string PatientId { get; private set; }
        public int Held { get; private set; }
        public int Consumed { get; private set; }
        public int Planned { get; private set; }
        public int Shortfall { get; private set; }
        public bool Critical { get; private set; }
        public bool IsolationRecommended { get; private set; }
        internal EpidemicTriageDecision(string id, int held, int consumed, int planned, int shortfall, bool critical, bool isolate)
        { PatientId = id; Held = held; Consumed = consumed; Planned = planned; Shortfall = shortfall; Critical = critical; IsolationRecommended = isolate; }
    }

    public sealed class EpidemicMedicineAllocation
    {
        public string PatientId { get; private set; }
        public string StockId { get; private set; }
        public int Quantity { get; private set; }
        internal EpidemicMedicineAllocation(string patientId, string stockId, int quantity)
        { PatientId = patientId; StockId = stockId; Quantity = quantity; }
    }

    public sealed class EpidemicTriagePlan
    {
        public bool Epidemic { get; private set; }
        public ReadOnlyCollection<EpidemicTriageDecision> Decisions { get; private set; }
        public ReadOnlyCollection<EpidemicMedicineAllocation> Allocations { get; private set; }
        internal EpidemicTriagePlan(bool epidemic, List<EpidemicTriageDecision> decisions, List<EpidemicMedicineAllocation> allocations)
        { Epidemic = epidemic; Decisions = decisions.AsReadOnly(); Allocations = allocations.AsReadOnly(); }
    }

    // An offline snapshot: stock is the original baseline, and resolved consumption is deducted once.
    // No native medicine is consumed and no treatment, transmission or clinical outcome is simulated.
    public sealed class DelegatedMedicalTriageAndEpidemicModel
    {
        public ReadOnlyCollection<string> Dlcs { get; private set; }
        public ReadOnlyCollection<EpidemicPatient> Patients { get; private set; }
        public ReadOnlyCollection<EpidemicMedicineStock> Stocks { get; private set; }
        public ReadOnlyCollection<EpidemicMedicineReservation> Reservations { get; private set; }
        public int CriticalThreshold { get; private set; }
        public int InfectionThreshold { get; private set; }
        public int EpidemicCount { get; private set; }

        internal static void Token(string value)
        {
            if (value == null) throw new ArgumentNullException("value");
            if (value.Length == 0 || value.Length > 128 || value != value.Trim() || value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid identifier.");
            foreach (char c in value) if (Char.IsControl(c) || Char.IsSurrogate(c)) throw new ArgumentException("Invalid identifier.");
            XmlConvert.VerifyXmlChars(value);
        }

        public DelegatedMedicalTriageAndEpidemicModel(IEnumerable<string> dlcs, IEnumerable<EpidemicPatient> patients,
            IEnumerable<EpidemicMedicineStock> stocks, IEnumerable<EpidemicMedicineReservation> reservations,
            int criticalThreshold, int infectionThreshold, int epidemicCount)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (patients == null) throw new ArgumentNullException("patients");
            if (stocks == null) throw new ArgumentNullException("stocks");
            if (reservations == null) throw new ArgumentNullException("reservations");
            if (criticalThreshold < 1 || criticalThreshold > 100) throw new ArgumentOutOfRangeException("criticalThreshold");
            if (infectionThreshold < 1 || infectionThreshold > 100) throw new ArgumentOutOfRangeException("infectionThreshold");
            if (epidemicCount < 1) throw new ArgumentOutOfRangeException("epidemicCount");
            List<string> dd = new List<string>(); HashSet<string> ds = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs)
            {
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC.");
                if (!ds.Add(d)) throw new ArgumentException("Duplicate DLC."); dd.Add(d);
            }
            Dictionary<string, EpidemicPatient> pm = new Dictionary<string, EpidemicPatient>(StringComparer.Ordinal);
            Dictionary<string, EpidemicMedicineStock> sm = new Dictionary<string, EpidemicMedicineStock>(StringComparer.Ordinal);
            List<EpidemicPatient> pp = new List<EpidemicPatient>(); List<EpidemicMedicineStock> ss = new List<EpidemicMedicineStock>();
            List<EpidemicMedicineReservation> rr = new List<EpidemicMedicineReservation>(); HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> evidence = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<string, int> patientUsed = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> stockUsed = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (EpidemicPatient p in patients) { if (p == null || pm.ContainsKey(p.Id)) throw new ArgumentException("Null or duplicate patient."); pm.Add(p.Id, p); pp.Add(p); }
            foreach (EpidemicMedicineStock s in stocks) { if (s == null || sm.ContainsKey(s.Id)) throw new ArgumentException("Null or duplicate stock."); sm.Add(s.Id, s); ss.Add(s); }
            foreach (EpidemicMedicineReservation r in reservations)
            {
                if (r == null || !ids.Add(r.Id)) throw new ArgumentException("Null or duplicate reservation.");
                EpidemicPatient p; EpidemicMedicineStock s;
                if (!pm.TryGetValue(r.PatientId, out p) || !sm.TryGetValue(r.StockId, out s)) throw new ArgumentException("Unknown reservation reference.");
                if (r.State == EpidemicReservationState.Resolved && !evidence.Add(r.EvidenceId)) throw new ArgumentException("Duplicate evidence.");
                int count = r.State == EpidemicReservationState.HeldUnresolved ? r.Quantity : r.Consumed;
                int a; int b; patientUsed.TryGetValue(p.Id, out a); stockUsed.TryGetValue(s.Id, out b);
                if (count > p.MedicineNeeded - a || count > s.Quantity - b) throw new ArgumentException("Reservations exceed patient need or stock.");
                patientUsed[p.Id] = a + count; stockUsed[s.Id] = b + count; rr.Add(r);
            }
            dd.Sort(StringComparer.Ordinal);
            pp.Sort(delegate(EpidemicPatient a, EpidemicPatient b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            ss.Sort(delegate(EpidemicMedicineStock a, EpidemicMedicineStock b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            rr.Sort(delegate(EpidemicMedicineReservation a, EpidemicMedicineReservation b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            Dlcs = dd.AsReadOnly(); Patients = pp.AsReadOnly(); Stocks = ss.AsReadOnly(); Reservations = rr.AsReadOnly();
            CriticalThreshold = criticalThreshold; InfectionThreshold = infectionThreshold; EpidemicCount = epidemicCount;
        }

        // Caller verifies the original outcome externally. Zero consumption releases the entire hold;
        // partial consumption releases only the remainder. A resolved reservation cannot be resolved again.
        public DelegatedMedicalTriageAndEpidemicModel ResolveHeld(string reservationId, int confirmedConsumed, string evidenceId)
        {
            Token(reservationId); Token(evidenceId); bool found = false;
            List<EpidemicMedicineReservation> next = new List<EpidemicMedicineReservation>();
            foreach (EpidemicMedicineReservation r in Reservations)
            {
                if (r.Id != reservationId) { next.Add(r); continue; }
                found = true;
                if (r.State != EpidemicReservationState.HeldUnresolved) throw new InvalidOperationException("Reservation is already resolved.");
                next.Add(new EpidemicMedicineReservation(r.Id, r.PatientId, r.StockId, r.Quantity, EpidemicReservationState.Resolved, confirmedConsumed, evidenceId));
            }
            if (!found) throw new ArgumentException("Unknown reservation.");
            return new DelegatedMedicalTriageAndEpidemicModel(Dlcs, Patients, Stocks, next, CriticalThreshold, InfectionThreshold, EpidemicCount);
        }

        public EpidemicTriagePlan Plan()
        {
            Dictionary<string, int> available = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> held = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> consumed = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (EpidemicMedicineStock s in Stocks) available.Add(s.Id, s.Quantity);
            foreach (EpidemicPatient p in Patients) { held.Add(p.Id, 0); consumed.Add(p.Id, 0); }
            foreach (EpidemicMedicineReservation r in Reservations)
            {
                int n = r.State == EpidemicReservationState.HeldUnresolved ? r.Quantity : r.Consumed;
                available[r.StockId] -= n;
                if (r.State == EpidemicReservationState.HeldUnresolved) held[r.PatientId] += n; else consumed[r.PatientId] += n;
            }
            int infected = 0; foreach (EpidemicPatient p in Patients) if (p.Infection >= InfectionThreshold) infected++;
            bool epidemic = infected >= EpidemicCount;
            List<EpidemicPatient> order = new List<EpidemicPatient>(Patients);
            order.Sort(delegate(EpidemicPatient a, EpidemicPatient b) { int c = Math.Max(b.Injury, b.Infection).CompareTo(Math.Max(a.Injury, a.Infection)); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<EpidemicTriageDecision> decisions = new List<EpidemicTriageDecision>(); List<EpidemicMedicineAllocation> allocations = new List<EpidemicMedicineAllocation>();
            foreach (EpidemicPatient p in order)
            {
                int need = p.MedicineNeeded - held[p.Id] - consumed[p.Id]; int planned = 0;
                foreach (EpidemicMedicineStock s in Stocks)
                {
                    int n = Math.Min(need, available[s.Id]);
                    if (n > 0) { allocations.Add(new EpidemicMedicineAllocation(p.Id, s.Id, n)); available[s.Id] -= n; need -= n; planned += n; }
                    if (need == 0) break;
                }
                decisions.Add(new EpidemicTriageDecision(p.Id, held[p.Id], consumed[p.Id], planned, need,
                    Math.Max(p.Injury, p.Infection) >= CriticalThreshold, epidemic && p.Infection >= InfectionThreshold));
            }
            return new EpidemicTriagePlan(epidemic, decisions, allocations);
        }

        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string StateXml()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("state"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("critical", Number(CriticalThreshold)); w.WriteAttributeString("infection", Number(InfectionThreshold)); w.WriteAttributeString("epidemicCount", Number(EpidemicCount));
                foreach (string d in Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (EpidemicPatient p in Patients) { w.WriteStartElement("patient"); w.WriteAttributeString("id", p.Id); w.WriteAttributeString("injury", Number(p.Injury)); w.WriteAttributeString("infection", Number(p.Infection)); w.WriteAttributeString("need", Number(p.MedicineNeeded)); w.WriteEndElement(); }
                foreach (EpidemicMedicineStock s in Stocks) { w.WriteStartElement("stock"); w.WriteAttributeString("id", s.Id); w.WriteAttributeString("quantity", Number(s.Quantity)); w.WriteEndElement(); }
                foreach (EpidemicMedicineReservation r in Reservations) { w.WriteStartElement("reservation"); w.WriteAttributeString("id", r.Id); w.WriteAttributeString("patient", r.PatientId); w.WriteAttributeString("stock", r.StockId); w.WriteAttributeString("quantity", Number(r.Quantity)); w.WriteAttributeString("state", r.State == EpidemicReservationState.HeldUnresolved ? "held" : "resolved"); w.WriteAttributeString("consumed", Number(r.Consumed)); w.WriteAttributeString("evidence", r.EvidenceId == null ? "" : r.EvidenceId); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(value)); StringBuilder b = new StringBuilder(64); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string Digest { get { return Hash(StateXml()); } }
        public string ToXml() { string state = StateXml(); return "<medicalEpidemic digest=\"" + Hash(state) + "\">" + state + "</medicalEpidemic>"; }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.NamespaceURI.Length != 0 || e.Attributes.Count != names.Length) throw new FormatException("Invalid attributes or namespace.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static int Integer(XmlElement e, string name)
        {
            string s = e.GetAttribute(name); int n;
            if (!Int32.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) || Number(n) != s) throw new FormatException("Invalid integer.");
            return n;
        }
        public static DelegatedMedicalTriageAndEpidemicModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 10000000) throw new ArgumentException("Invalid XML length.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "medicalEpidemic" || doc.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid state.");
            XmlElement state = (XmlElement)root.FirstChild;
            if (state.Name != "state") throw new FormatException("Invalid state.");
            Attributes(state, "version", "critical", "infection", "epidemicCount");
            if (state.GetAttribute("version") != "1") throw new FormatException("Invalid version.");
            List<string> dd = new List<string>(); List<EpidemicPatient> pp = new List<EpidemicPatient>(); List<EpidemicMedicineStock> ss = new List<EpidemicMedicineStock>(); List<EpidemicMedicineReservation> rr = new List<EpidemicMedicineReservation>();
            foreach (XmlNode node in state.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.HasChildNodes) throw new FormatException("Invalid state child.");
                if (e.Name == "dlc") { Attributes(e, "name"); dd.Add(e.GetAttribute("name")); }
                else if (e.Name == "patient") { Attributes(e, "id", "injury", "infection", "need"); pp.Add(new EpidemicPatient(e.GetAttribute("id"), Integer(e, "injury"), Integer(e, "infection"), Integer(e, "need"))); }
                else if (e.Name == "stock") { Attributes(e, "id", "quantity"); ss.Add(new EpidemicMedicineStock(e.GetAttribute("id"), Integer(e, "quantity"))); }
                else if (e.Name == "reservation")
                {
                    Attributes(e, "id", "patient", "stock", "quantity", "state", "consumed", "evidence");
                    string phase = e.GetAttribute("state"); if (phase != "held" && phase != "resolved") throw new FormatException("Invalid reservation state.");
                    string evidence = e.GetAttribute("evidence");
                    rr.Add(new EpidemicMedicineReservation(e.GetAttribute("id"), e.GetAttribute("patient"), e.GetAttribute("stock"), Integer(e, "quantity"), phase == "held" ? EpidemicReservationState.HeldUnresolved : EpidemicReservationState.Resolved, Integer(e, "consumed"), phase == "held" && evidence.Length == 0 ? null : evidence));
                }
                else throw new FormatException("Unknown state child.");
            }
            DelegatedMedicalTriageAndEpidemicModel result = new DelegatedMedicalTriageAndEpidemicModel(dd, pp, ss, rr, Integer(state, "critical"), Integer(state, "infection"), Integer(state, "epidemicCount"));
            if (!String.Equals(root.GetAttribute("digest"), result.Digest, StringComparison.Ordinal)) throw new FormatException("Integrity digest mismatch.");
            return result;
        }
    }
}
