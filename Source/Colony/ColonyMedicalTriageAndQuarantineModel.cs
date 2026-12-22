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
    public sealed class ColonyQuarantinePatient
    {
        public string Id { get; private set; }
        public int Injury { get; private set; }
        public int Infection { get; private set; }
        public int MedicinePerDay { get; private set; }
        public ColonyQuarantinePatient(string id, int injury, int infection, int medicinePerDay)
        {
            ColonyMedicalTriageAndQuarantineModel.CheckId(id);
            if (injury < 0 || injury > 100) throw new ArgumentOutOfRangeException("injury");
            if (infection < 0 || infection > 100) throw new ArgumentOutOfRangeException("infection");
            if (medicinePerDay < 0 || medicinePerDay > 1000000) throw new ArgumentOutOfRangeException("medicinePerDay");
            Id = id; Injury = injury; Infection = infection; MedicinePerDay = medicinePerDay;
        }
    }

    public sealed class ColonyQuarantineAssignment
    {
        public ColonyQuarantinePatient Patient { get; private set; }
        public string RoomId { get; private set; }
        public long ProjectedMedicine { get; private set; }
        internal ColonyQuarantineAssignment(ColonyQuarantinePatient patient, string roomId, int days)
        {
            Patient = patient; RoomId = roomId; ProjectedMedicine = (long)patient.MedicinePerDay * days;
        }
    }

    // Each room holds one infectious patient. Ties are resolved by ordinal ID.
    public sealed class ColonyMedicalTriageAndQuarantineModel
    {
        public ReadOnlyCollection<ColonyQuarantinePatient> Patients { get; private set; }
        public ReadOnlyCollection<string> Rooms { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get; private set; }
        public ReadOnlyCollection<ColonyQuarantineAssignment> Assignments { get; private set; }
        public int Days { get; private set; }
        public int MedicineStock { get; private set; }
        public long ProjectedMedicine { get; private set; }
        public long MedicineShortfall { get { return Math.Max(0L, ProjectedMedicine - MedicineStock); } }

        internal static void CheckId(string value)
        {
            if (value == null) throw new ArgumentNullException("value");
            if (value.Length == 0 || value.Length > 128 || value.Trim() != value) throw new ArgumentException("Invalid identifier.");
            XmlConvert.VerifyXmlChars(value);
            for (int i = 0; i < value.Length; i++) if (char.IsControl(value[i])) throw new ArgumentException("Invalid identifier.");
        }

        public ColonyMedicalTriageAndQuarantineModel(IEnumerable<ColonyQuarantinePatient> patients, IEnumerable<string> rooms, IEnumerable<string> dlcs, int days, int medicineStock)
        {
            if (patients == null) throw new ArgumentNullException("patients");
            if (rooms == null) throw new ArgumentNullException("rooms");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (days < 1 || days > 3650) throw new ArgumentOutOfRangeException("days");
            if (medicineStock < 0) throw new ArgumentOutOfRangeException("medicineStock");
            List<ColonyQuarantinePatient> ps = new List<ColonyQuarantinePatient>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ColonyQuarantinePatient p in patients) { if (p == null) throw new ArgumentException("Null patient."); if (!ids.Add(p.Id)) throw new ArgumentException("Duplicate patient."); ps.Add(p); }
            ps.Sort(delegate(ColonyQuarantinePatient a, ColonyQuarantinePatient b) { int n = Math.Max(b.Injury, b.Infection).CompareTo(Math.Max(a.Injury, a.Infection)); if (n == 0) n = b.Infection.CompareTo(a.Infection); return n == 0 ? StringComparer.Ordinal.Compare(a.Id, b.Id) : n; });
            List<string> rs = ValidateStrings(rooms, false); List<string> ds = ValidateStrings(dlcs, true);
            List<ColonyQuarantineAssignment> assignments = new List<ColonyQuarantineAssignment>(); int room = 0; long total = 0;
            foreach (ColonyQuarantinePatient p in ps) { string assigned = null; if (p.Infection > 0 && room < rs.Count) assigned = rs[room++]; ColonyQuarantineAssignment a = new ColonyQuarantineAssignment(p, assigned, days); assignments.Add(a); total = checked(total + a.ProjectedMedicine); }
            Patients = ps.AsReadOnly(); Rooms = rs.AsReadOnly(); Dlcs = ds.AsReadOnly(); Assignments = assignments.AsReadOnly(); Days = days; MedicineStock = medicineStock; ProjectedMedicine = total;
        }
        private static List<string> ValidateStrings(IEnumerable<string> values, bool dlc)
        {
            List<string> result = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string s in values) { CheckId(s); if (dlc && s != "Royalty" && s != "Ideology" && s != "Biotech" && s != "Odyssey") throw new ArgumentException("Unsupported DLC."); if (!seen.Add(s)) throw new ArgumentException("Duplicate identifier."); result.Add(s); }
            result.Sort(StringComparer.Ordinal); return result;
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("triage"); w.WriteAttributeString("days", Number(Days)); w.WriteAttributeString("stock", Number(MedicineStock));
                w.WriteStartElement("dlcs"); foreach (string d in Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("id", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("rooms"); foreach (string r in Rooms) { w.WriteStartElement("room"); w.WriteAttributeString("id", r); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("patients"); foreach (ColonyQuarantinePatient p in Patients) { w.WriteStartElement("patient"); w.WriteAttributeString("id", p.Id); w.WriteAttributeString("injury", Number(p.Injury)); w.WriteAttributeString("infection", Number(p.Infection)); w.WriteAttributeString("medicine", Number(p.MedicinePerDay)); w.WriteEndElement(); } w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 hash = SHA256.Create()) { byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        private static int ParseInt(string s) { return int.Parse(s, NumberStyles.None, CultureInfo.InvariantCulture); }
        public static ColonyMedicalTriageAndQuarantineModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            XmlElement data = root["triage"]; if (data == null || data["dlcs"] == null || data["rooms"] == null || data["patients"] == null) throw new FormatException("Missing data.");
            List<string> ds = new List<string>(); foreach (XmlNode node in data["dlcs"].ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "dlc") throw new FormatException("Invalid DLC."); ds.Add(e.GetAttribute("id")); }
            List<string> rs = new List<string>(); foreach (XmlNode node in data["rooms"].ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "room") throw new FormatException("Invalid room."); rs.Add(e.GetAttribute("id")); }
            List<ColonyQuarantinePatient> ps = new List<ColonyQuarantinePatient>(); foreach (XmlNode node in data["patients"].ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "patient") throw new FormatException("Invalid patient."); ps.Add(new ColonyQuarantinePatient(e.GetAttribute("id"), ParseInt(e.GetAttribute("injury")), ParseInt(e.GetAttribute("infection")), ParseInt(e.GetAttribute("medicine")))); }
            ColonyMedicalTriageAndQuarantineModel result = new ColonyMedicalTriageAndQuarantineModel(ps, rs, ds, ParseInt(data.GetAttribute("days")), ParseInt(data.GetAttribute("stock")));
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or altered snapshot.");
            return result;
        }
    }
}
