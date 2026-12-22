using System;
using Inheritance.Colony;

public static class DelegatedMedicalTriageAndEpidemicModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static EpidemicMedicineReservation Hold(string id, string patient, string stock, int n) { return new EpidemicMedicineReservation(id, patient, stock, n, EpidemicReservationState.HeldUnresolved, 0, null); }
    static DelegatedMedicalTriageAndEpidemicModel Make()
    {
        return new DelegatedMedicalTriageAndEpidemicModel(new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" },
            new EpidemicPatient[] { new EpidemicPatient("b", 10, 60, 4), new EpidemicPatient("a", 80, 60, 4) },
            new EpidemicMedicineStock[] { new EpidemicMedicineStock("z", 2), new EpidemicMedicineStock("x", 3) },
            new EpidemicMedicineReservation[] { Hold("r", "a", "x", 2) }, 80, 60, 2);
    }
    public static int Main()
    {
        DelegatedMedicalTriageAndEpidemicModel m = Make(); EpidemicTriagePlan p = m.Plan();
        Check(p.Epidemic, "epidemic boundary"); Check(p.Decisions.Count == 2, "decision count");
        Check(p.Decisions[0].PatientId == "a", "priority"); Check(p.Decisions[0].Critical, "critical boundary");
        Check(p.Decisions[0].IsolationRecommended && p.Decisions[1].IsolationRecommended, "isolation");
        Check(!p.Decisions[1].Critical, "noncritical"); Check(p.Decisions[0].Held == 2, "held");
        Check(p.Decisions[0].Planned == 2 && p.Decisions[0].Shortfall == 0, "first allocation");
        Check(p.Decisions[1].Planned == 1 && p.Decisions[1].Shortfall == 3, "shortage");
        Check(p.Allocations.Count == 3, "allocation count"); Check(p.Allocations[0].StockId == "x" && p.Allocations[0].Quantity == 1, "stock ordering");
        DelegatedMedicalTriageAndEpidemicModel resolved = m.ResolveHeld("r", 1, "proof");
        Check(m.Reservations[0].State == EpidemicReservationState.HeldUnresolved, "immutable original");
        Check(resolved.Plan().Decisions[0].Consumed == 1 && resolved.Plan().Decisions[0].Held == 0, "resolved consumption");
        Check(resolved.Plan().Decisions[0].Planned == 3, "released quantity");
        Reject(delegate { resolved.ResolveHeld("r", 0, "other"); }, "resolve twice");
        Reject(delegate { m.ResolveHeld("missing", 0, "proof"); }, "unknown hold");
        Reject(delegate { m.ResolveHeld("r", 3, "proof"); }, "over consume");
        Check(m.ResolveHeld("r", 0, "proof").Plan().Decisions[0].Planned == 4, "zero consumption");
        string xml = m.ToXml(); DelegatedMedicalTriageAndEpidemicModel round = DelegatedMedicalTriageAndEpidemicModel.FromXml(xml);
        Check(round.ToXml() == xml, "exact round trip"); Check(round.Digest == m.Digest, "digest round trip");
        string[] changes = { "version=\"1\"", "critical=\"80\"", "infection=\"60\"", "epidemicCount=\"2\"", "name=\"Biotech\"", "id=\"a\"", "injury=\"80\"", "need=\"4\"", "quantity=\"3\"", "patient=\"a\"", "stock=\"x\"", "state=\"held\"", "consumed=\"0\"", "evidence=\"\"" };
        foreach (string part in changes) { string bad = xml.Replace(part, part.Replace("=\"", "=\"9")); Reject(delegate { DelegatedMedicalTriageAndEpidemicModel.FromXml(bad); }, "mutation " + part); }
        Reject(delegate { DelegatedMedicalTriageAndEpidemicModel.FromXml(xml.Replace("<state ", "<state extra=\"1\" ")); }, "extra attribute");
        Reject(delegate { DelegatedMedicalTriageAndEpidemicModel.FromXml(xml.Replace("</state>", "<unknown /></state>")); }, "extra element");
        Reject(delegate { DelegatedMedicalTriageAndEpidemicModel.FromXml("<!DOCTYPE medicalEpidemic [<!ENTITY x 'bad'>]>" + xml); }, "DTD");
        Reject(delegate { DelegatedMedicalTriageAndEpidemicModel.FromXml(xml.Replace("Biotech", "Anomaly")); }, "Anomaly XML");
        Reject(delegate { new EpidemicPatient("Anomaly", 0, 0, 0); }, "Anomaly identifier");
        Reject(delegate { new EpidemicPatient("p", -1, 0, 0); }, "injury below");
        Reject(delegate { new EpidemicPatient("p", 101, 0, 0); }, "injury above");
        Reject(delegate { new EpidemicPatient("p", 0, 101, 0); }, "infection above");
        Reject(delegate { new EpidemicPatient("p", 0, 0, -1); }, "negative need");
        Reject(delegate { new EpidemicMedicineStock("s", -1); }, "negative stock");
        Reject(delegate { Hold("r", "a", "x", 0); }, "zero reservation");
        Reject(delegate { new DelegatedMedicalTriageAndEpidemicModel(new string[] { "Anomaly" }, m.Patients, m.Stocks, m.Reservations, 80, 60, 2); }, "unsupported DLC");
        Reject(delegate { new DelegatedMedicalTriageAndEpidemicModel(m.Dlcs, m.Patients, m.Stocks, m.Reservations, 0, 60, 2); }, "critical threshold");
        Reject(delegate { new DelegatedMedicalTriageAndEpidemicModel(m.Dlcs, m.Patients, m.Stocks, m.Reservations, 80, 101, 2); }, "infection threshold");
        Reject(delegate { new DelegatedMedicalTriageAndEpidemicModel(m.Dlcs, m.Patients, m.Stocks, m.Reservations, 80, 60, 0); }, "epidemic count");
        Reject(delegate { new DelegatedMedicalTriageAndEpidemicModel(m.Dlcs, m.Patients, m.Stocks, new EpidemicMedicineReservation[] { Hold("r", "a", "x", 4) }, 80, 60, 2); }, "over stock");
        Reject(delegate { new DelegatedMedicalTriageAndEpidemicModel(m.Dlcs, m.Patients, m.Stocks, new EpidemicMedicineReservation[] { Hold("r", "missing", "x", 1) }, 80, 60, 2); }, "unknown patient");
        Check(new EpidemicPatient("p", 0, 100, Int32.MaxValue).MedicineNeeded == Int32.MaxValue, "limits");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
