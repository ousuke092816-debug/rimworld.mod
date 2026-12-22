using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

public static class ColonyMedicalTriageAndQuarantineModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static ColonyQuarantinePatient P(string id, int injury, int infection, int medicine) { return new ColonyQuarantinePatient(id, injury, infection, medicine); }
    static ColonyMedicalTriageAndQuarantineModel M(ColonyQuarantinePatient[] p, string[] r, string[] d, int days, int stock) { return new ColonyMedicalTriageAndQuarantineModel(p, r, d, days, stock); }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<triage", StringComparison.Ordinal);
        int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        using (SHA256 h = SHA256.Create()) {
            byte[] bytes = h.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2"));
            return "<snapshot digest=\"" + b.ToString() + "\">" + payload + "</snapshot>";
        }
    }
    public static int Main() {
        string[] none = new string[0]; ColonyQuarantinePatient[] empty = new ColonyQuarantinePatient[0];
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> d = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) d.Add(all[i]);
            ColonyMedicalTriageAndQuarantineModel x = M(empty, none, d.ToArray(), 1, 0);
            Check(x.Dlcs.Count == d.Count, "DLC count " + mask);
            Check(ColonyMedicalTriageAndQuarantineModel.FromXml(x.ToXml()).ToXml() == x.ToXml(), "DLC roundtrip " + mask);
        }
        ColonyQuarantinePatient[] patients = { P("z", 70, 0, 2), P("b", 50, 70, 3), P("a", 70, 70, 4), P("c", 0, 1, 5) };
        ColonyMedicalTriageAndQuarantineModel m = M(patients, new string[] { "r2", "r1" }, all, 3, 10);
        Check(m.Patients[0].Id == "a" && m.Patients[1].Id == "b" && m.Patients[2].Id == "z" && m.Patients[3].Id == "c", "triage ordering");
        Check(m.Assignments[0].RoomId == "r1" && m.Assignments[1].RoomId == "r2" && m.Assignments[2].RoomId == null && m.Assignments[3].RoomId == null, "room assignment");
        Check(m.ProjectedMedicine == 42 && m.MedicineShortfall == 32, "medicine total");
        Check(m.Assignments[0].ProjectedMedicine == 12, "patient medicine");
        Check(M(patients, none, none, 1, 100).MedicineShortfall == 0, "no shortfall");
        Check(M(new ColonyQuarantinePatient[] { P("max", 100, 100, 1000000) }, none, none, 3650, 0).ProjectedMedicine == 3650000000L, "long maximum");
        Check(P(new string('x', 128), 0, 0, 0).Id.Length == 128, "id max");
        Reject(delegate { P(null, 0, 0, 0); }, "null id");
        foreach (string id in new string[] { "", " a", "a ", "a\n", new string('x', 129) }) { string v = id; Reject(delegate { P(v, 0, 0, 0); }, "invalid id"); }
        foreach (int n in new int[] { -1, 101 }) { int v = n; Reject(delegate { P("p", v, 0, 0); }, "injury"); Reject(delegate { P("p", 0, v, 0); }, "infection"); }
        foreach (int n in new int[] { -1, 1000001 }) { int v = n; Reject(delegate { P("p", 0, 0, v); }, "medicine"); }
        foreach (int n in new int[] { 0, 3651 }) { int v = n; Reject(delegate { M(empty, none, none, v, 0); }, "days"); }
        Reject(delegate { M(empty, none, none, 1, -1); }, "stock");
        Reject(delegate { M(null, none, none, 1, 0); }, "null patients"); Reject(delegate { M(empty, null, none, 1, 0); }, "null rooms"); Reject(delegate { M(empty, none, null, 1, 0); }, "null dlcs");
        Reject(delegate { M(new ColonyQuarantinePatient[] { null }, none, none, 1, 0); }, "null patient");
        Reject(delegate { M(new ColonyQuarantinePatient[] { P("x", 0, 0, 0), P("x", 1, 1, 1) }, none, none, 1, 0); }, "duplicate patient");
        Reject(delegate { M(empty, new string[] { "r", "r" }, none, 1, 0); }, "duplicate room");
        Reject(delegate { M(empty, none, new string[] { "Royalty", "Royalty" }, 1, 0); }, "duplicate dlc");
        foreach (string d in new string[] { "Anomaly", "Core", "royalty", "", "Royalty " }) { string v = d; Reject(delegate { M(empty, none, new string[] { v }, 1, 0); }, "unsupported dlc " + v); }
        string xml = m.ToXml(); Check(ColonyMedicalTriageAndQuarantineModel.FromXml(xml).ToXml() == xml, "full roundtrip");
        string[] mutations = { xml.Replace("days=\"3\"", "days=\"0\""), xml.Replace("stock=\"10\"", "stock=\"-1\""), xml.Replace("injury=\"70\"", "injury=\"101\""), xml.Replace("infection=\"70\"", "infection=\"101\""), xml.Replace("medicine=\"4\"", "medicine=\"1000001\""), xml.Replace("id=\"Biotech\"", "id=\"Anomaly\""), xml.Replace("<rooms>", "<rooms extra=\"1\">"), xml.Replace("<patients>", "<patients><extra />"), xml.Replace("<triage ", "<triage extra=\"1\" "), xml.Replace("<room id=\"r1\"", "<room extra=\"1\" id=\"r1\"") };
        foreach (string mutation in mutations) { string v = Rehash(mutation); Reject(delegate { ColonyMedicalTriageAndQuarantineModel.FromXml(v); }, "rehashed mutation"); }
        Reject(delegate { ColonyMedicalTriageAndQuarantineModel.FromXml(xml.Replace("digest=\"", "digest=\"0")); }, "digest");
        Reject(delegate { ColonyMedicalTriageAndQuarantineModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD");
        Reject(delegate { ColonyMedicalTriageAndQuarantineModel.FromXml(null); }, "null XML");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
