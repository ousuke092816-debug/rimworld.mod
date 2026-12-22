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
    // A held case owns its reservations until an explicit resolution releases them.
    public sealed class MedicalTriageRecoveryReservation
    {
        public string Id { get; private set; }
        public string StockId { get; private set; }
        public int Quantity { get; private set; }
        public MedicalTriageRecoveryReservation(string id, string stockId, int quantity)
        {
            DelegatedMedicalTriageRecoveryModel.CheckText(id, "id");
            DelegatedMedicalTriageRecoveryModel.CheckText(stockId, "stockId");
            if (quantity <= 0) throw new ArgumentOutOfRangeException("quantity");
            Id = id; StockId = stockId; Quantity = quantity;
        }
    }

    public sealed class MedicalTriageRecoveryCase
    {
        private readonly ReadOnlyCollection<MedicalTriageRecoveryReservation> reservations;
        public string Id { get; private set; }
        public string PatientId { get; private set; }
        public bool HeldUnresolved { get; private set; }
        public string Resolution { get; private set; }
        public ReadOnlyCollection<MedicalTriageRecoveryReservation> Reservations { get { return reservations; } }
        public MedicalTriageRecoveryCase(string id, string patientId, bool heldUnresolved, string resolution, IEnumerable<MedicalTriageRecoveryReservation> items)
        {
            DelegatedMedicalTriageRecoveryModel.CheckText(id, "id");
            DelegatedMedicalTriageRecoveryModel.CheckText(patientId, "patientId");
            if (items == null) throw new ArgumentNullException("items");
            if (heldUnresolved) { if (resolution != null) throw new ArgumentException("Held cases cannot have a resolution."); }
            else DelegatedMedicalTriageRecoveryModel.CheckText(resolution, "resolution");
            List<MedicalTriageRecoveryReservation> list = new List<MedicalTriageRecoveryReservation>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (MedicalTriageRecoveryReservation item in items)
            {
                if (item == null || !ids.Add(item.Id)) throw new ArgumentException("Null or duplicate reservation.");
                list.Add(item);
            }
            if (!heldUnresolved && list.Count != 0) throw new ArgumentException("Resolved cases cannot retain reservations.");
            list.Sort(delegate(MedicalTriageRecoveryReservation a, MedicalTriageRecoveryReservation b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            Id = id; PatientId = patientId; HeldUnresolved = heldUnresolved; Resolution = resolution; reservations = list.AsReadOnly();
        }
    }

    public sealed class MedicalTriageRecoveryResult
    {
        public DelegatedMedicalTriageRecoveryModel Snapshot { get; private set; }
        public ReadOnlyCollection<MedicalTriageRecoveryReservation> Released { get; private set; }
        internal MedicalTriageRecoveryResult(DelegatedMedicalTriageRecoveryModel snapshot, List<MedicalTriageRecoveryReservation> released)
        { Snapshot = snapshot; Released = released.AsReadOnly(); }
    }

    public sealed class DelegatedMedicalTriageRecoveryModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<MedicalTriageRecoveryCase> cases;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<MedicalTriageRecoveryCase> Cases { get { return cases; } }
        internal static void CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value != value.Trim()) throw new ArgumentException("Invalid text.", name);
            foreach (char c in value) if (Char.IsControl(c) || Char.IsSurrogate(c)) throw new ArgumentException("Invalid text.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        public DelegatedMedicalTriageRecoveryModel(IEnumerable<string> dlcItems, IEnumerable<MedicalTriageRecoveryCase> caseItems)
        {
            if (dlcItems == null) throw new ArgumentNullException("dlcItems");
            if (caseItems == null) throw new ArgumentNullException("caseItems");
            List<string> ds = new List<string>(); HashSet<string> seenDlc = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcItems)
            {
                if (d == null) throw new ArgumentNullException("dlcItems");
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC.");
                if (!seenDlc.Add(d)) throw new ArgumentException("Duplicate DLC."); ds.Add(d);
            }
            List<MedicalTriageRecoveryCase> cs = new List<MedicalTriageRecoveryCase>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal); HashSet<string> reservationIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (MedicalTriageRecoveryCase c in caseItems)
            {
                if (c == null || !ids.Add(c.Id)) throw new ArgumentException("Null or duplicate case.");
                foreach (MedicalTriageRecoveryReservation r in c.Reservations) if (!reservationIds.Add(r.Id)) throw new ArgumentException("Duplicate reservation.");
                cs.Add(c);
            }
            ds.Sort(StringComparer.Ordinal); cs.Sort(delegate(MedicalTriageRecoveryCase a, MedicalTriageRecoveryCase b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            dlcs = ds.AsReadOnly(); cases = cs.AsReadOnly();
        }
        // Returns released reservation identities and quantities; the caller applies inventory effects once.
        public MedicalTriageRecoveryResult Resolve(string caseId, string resolution)
        {
            CheckText(caseId, "caseId"); CheckText(resolution, "resolution");
            List<MedicalTriageRecoveryCase> next = new List<MedicalTriageRecoveryCase>();
            List<MedicalTriageRecoveryReservation> released = new List<MedicalTriageRecoveryReservation>(); bool found = false;
            foreach (MedicalTriageRecoveryCase c in cases)
            {
                if (c.Id == caseId)
                {
                    found = true; if (!c.HeldUnresolved) throw new InvalidOperationException("Case already resolved.");
                    released.AddRange(c.Reservations);
                    next.Add(new MedicalTriageRecoveryCase(c.Id, c.PatientId, false, resolution, new MedicalTriageRecoveryReservation[0]));
                }
                else next.Add(c);
            }
            if (!found) throw new ArgumentException("Unknown case.", "caseId");
            return new MedicalTriageRecoveryResult(new DelegatedMedicalTriageRecoveryModel(dlcs, next), released);
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("recovery"); w.WriteAttributeString("version", "1");
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (MedicalTriageRecoveryCase c in cases)
                {
                    w.WriteStartElement("case"); w.WriteAttributeString("id", c.Id); w.WriteAttributeString("patient", c.PatientId); w.WriteAttributeString("held", c.HeldUnresolved ? "true" : "false");
                    if (!c.HeldUnresolved) w.WriteAttributeString("resolution", c.Resolution);
                    foreach (MedicalTriageRecoveryReservation r in c.Reservations) { w.WriteStartElement("reservation"); w.WriteAttributeString("id", r.Id); w.WriteAttributeString("stock", r.StockId); w.WriteAttributeString("quantity", r.Quantity.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        public static DelegatedMedicalTriageRecoveryModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement state = (XmlElement)root.FirstChild; if (state.Name != "recovery" || state.GetAttribute("version") != "1") throw new FormatException("Invalid recovery state.");
            List<string> ds = new List<string>(); List<MedicalTriageRecoveryCase> cs = new List<MedicalTriageRecoveryCase>();
            foreach (XmlNode node in state.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Invalid node.");
                if (e.Name == "dlc") { ds.Add(e.GetAttribute("name")); continue; }
                if (e.Name != "case") throw new FormatException("Invalid case.");
                string heldText = e.GetAttribute("held"); if (heldText != "true" && heldText != "false") throw new FormatException("Invalid held state.");
                bool held = heldText == "true"; List<MedicalTriageRecoveryReservation> rs = new List<MedicalTriageRecoveryReservation>();
                foreach (XmlNode child in e.ChildNodes)
                {
                    XmlElement r = child as XmlElement; if (r == null || r.Name != "reservation") throw new FormatException("Invalid reservation.");
                    int quantity; if (!Int32.TryParse(r.GetAttribute("quantity"), NumberStyles.None, CultureInfo.InvariantCulture, out quantity)) throw new FormatException("Invalid quantity.");
                    rs.Add(new MedicalTriageRecoveryReservation(r.GetAttribute("id"), r.GetAttribute("stock"), quantity));
                }
                cs.Add(new MedicalTriageRecoveryCase(e.GetAttribute("id"), e.GetAttribute("patient"), held, held ? null : e.GetAttribute("resolution"), rs));
            }
            DelegatedMedicalTriageRecoveryModel model = new DelegatedMedicalTriageRecoveryModel(ds, cs);
            // Requiring canonical XML rejects unknown fields, duplicates, comments and digest changes.
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt snapshot.");
            return model;
        }
    }
}
