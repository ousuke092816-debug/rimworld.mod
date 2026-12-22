using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class DelegatedMedicalTriageTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (Exception ex)
        {
            bool expected = ex is ArgumentException || ex is FormatException || ex is System.Xml.XmlException || ex is InvalidOperationException || ex is NotSupportedException;
            Check(expected, name + " unexpected " + ex.GetType().Name);
        }
    }

    private static DelegatedMedicalTriageModel Model(MedicalTriagePatient[] p, MedicalTriageStock[] s, MedicalTriageReservation[] r, int threshold, bool route, int capacity)
    { return new DelegatedMedicalTriageModel(p, s, r, threshold, route, capacity); }

    private static MedicalTriagePatient[] Patients() { return new MedicalTriagePatient[] { new MedicalTriagePatient("p", 80, 3) }; }
    private static MedicalTriageStock[] Stocks() { return new MedicalTriageStock[] { new MedicalTriageStock("s", 3, 1) }; }
    private static MedicalTriageReservation[] None() { return new MedicalTriageReservation[0]; }

    private static string Resign(string xml)
    {
        int start = xml.IndexOf("<state", StringComparison.Ordinal);
        int end = xml.IndexOf("</state>", StringComparison.Ordinal);
        if (start < 0 || end < 0) throw new InvalidOperationException("Missing state in fixture");
        string state = xml.Substring(start, end + "</state>".Length - start);
        byte[] bytes;
        using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(state));
        StringBuilder digest = new StringBuilder();
        foreach (byte b in bytes) digest.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
        return "<medicalTriage digest=\"" + digest.ToString() + "\">" + state + "</medicalTriage>";
    }

    private static void Mutant(string xml, string before, string after, string label)
    {
        Check(xml.IndexOf(before, StringComparison.Ordinal) >= 0, label + " fixture found");
        string changed = Resign(xml.Replace(before, after));
        Reject(delegate { DelegatedMedicalTriageModel.FromXml(changed); }, label);
    }

    private static void TestPlanning()
    {
        MedicalTriagePatient[] p = new MedicalTriagePatient[] {
            new MedicalTriagePatient("z", 20, 1), new MedicalTriagePatient("b", 90, 3),
            new MedicalTriagePatient("a", 90, 4), new MedicalTriagePatient("c", 80, 1),
            new MedicalTriagePatient("none", 0, 0) };
        MedicalTriageStock[] s = new MedicalTriageStock[] {
            new MedicalTriageStock("late", 4, 3), new MedicalTriageStock("y", 2, 1),
            new MedicalTriageStock("x", 2, 1), new MedicalTriageStock("empty", 0, 0) };
        MedicalTriageReservation[] r = new MedicalTriageReservation[] {
            new MedicalTriageReservation("r2", "z", "late", 1), new MedicalTriageReservation("r1", "a", "late", 1) };
        DelegatedMedicalTriageModel m = Model(p, s, r, 80, true, 2);
        string beforePlan = m.ToXml();
        MedicalTriagePlan plan = m.Plan();
        Check(m.Patients[0].Id == "a" && m.Stocks[0].Id == "empty" && m.Reservations[0].Id == "r1", "canonical input ordering");
        Check(plan.Decisions.Count == 5, "all patients present");
        Check(plan.Decisions[0].PatientId == "a" && plan.Decisions[1].PatientId == "b" && plan.Decisions[2].PatientId == "c" && plan.Decisions[3].PatientId == "z" && plan.Decisions[4].PatientId == "none", "severity and ID order");
        Check(plan.Decisions[0].Reserved == 1 && plan.Decisions[0].Planned == 3 && plan.Decisions[0].Shortfall == 0, "reservation and planned medicine");
        Check(plan.Decisions[1].Reserved == 0 && plan.Decisions[1].Planned == 3 && plan.Decisions[1].Shortfall == 0, "second patient supplied");
        Check(plan.Decisions[2].Planned == 0 && plan.Decisions[2].Shortfall == 1, "shortfall");
        Check(plan.Decisions[3].Reserved == 1 && plan.Decisions[3].Planned == 0 && plan.Decisions[3].Shortfall == 0, "fully reserved");
        Check(plan.Decisions[4].Planned == 0 && plan.Decisions[4].Shortfall == 0, "zero need");
        Check(plan.Allocations.Count == 4, "allocation count");
        Check(plan.Allocations[0].PatientId == "a" && plan.Allocations[0].StockId == "x" && plan.Allocations[0].Quantity == 2, "stock tie by ID");
        Check(plan.Allocations[1].StockId == "y" && plan.Allocations[1].Quantity == 1 && plan.Allocations[2].StockId == "y" && plan.Allocations[2].Quantity == 1 && plan.Allocations[3].StockId == "late" && plan.Allocations[3].Quantity == 2, "stock priority and split");
        Check(plan.Decisions[0].Critical && plan.Decisions[1].Critical && plan.Decisions[2].Critical && !plan.Decisions[3].Critical, "inclusive threshold");
        Check(plan.Decisions[0].EmergencyTransferRecommended && plan.Decisions[1].EmergencyTransferRecommended && !plan.Decisions[2].EmergencyTransferRecommended, "transfer capacity order");
        Check(!plan.Decisions[3].EmergencyTransferRecommended, "noncritical transfer");
        Check(!Model(p, s, r, 80, false, 5).Plan().Decisions[0].EmergencyTransferRecommended, "route unavailable");
        Check(!Model(p, s, r, 80, true, 0).Plan().Decisions[0].EmergencyTransferRecommended, "capacity zero");
        Check(Model(p, s, r, 80, true, 3).Plan().Decisions[2].EmergencyTransferRecommended, "capacity three");
        Check(m.Plan().Allocations.Count == plan.Allocations.Count && m.ToXml() == beforePlan, "planning repeatable and nonmutating");
        p[0] = null; s[0] = null; r[0] = null;
        Check(m.Patients.Count == 5 && m.Stocks.Count == 4 && m.Reservations.Count == 2, "input arrays copied");
        Reject(delegate { ((IList<MedicalTriagePatient>)m.Patients).Add(new MedicalTriagePatient("new", 1, 0)); }, "patients read only");
        Reject(delegate { ((IList<MedicalTriageDecision>)plan.Decisions).Clear(); }, "decisions read only");
        DelegatedMedicalTriageModel empty = Model(new MedicalTriagePatient[0], new MedicalTriageStock[0], None(), 1, false, 0);
        Check(empty.Plan().Decisions.Count == 0 && empty.Plan().Allocations.Count == 0, "empty model");
        Check(Model(new MedicalTriagePatient[] { new MedicalTriagePatient("max", 100, 0) }, new MedicalTriageStock[] { new MedicalTriageStock("max", Int32.MaxValue, 1000000) }, None(), 100, true, Int32.MaxValue).Plan().Decisions[0].Critical, "maximum boundaries");
        Check(Model(Patients(), new MedicalTriageStock[0], None(), 81, true, 1).Plan().Decisions[0].Shortfall == 3, "no stock produces full shortfall");
        MedicalTriageReservation[] split = new MedicalTriageReservation[] { new MedicalTriageReservation("one", "p", "s", 1), new MedicalTriageReservation("two", "p", "s", 2) };
        MedicalTriagePlan held = Model(Patients(), Stocks(), split, 80, true, 1).Plan();
        Check(held.Decisions[0].Reserved == 3 && held.Decisions[0].Planned == 0 && held.Allocations.Count == 0, "multiple reservations exactly exhaust need and stock");
        for (int severity = 0; severity <= 100; severity += 20)
        {
            for (int route = 0; route <= 1; route++)
            {
                for (int capacity = 0; capacity <= 1; capacity++)
                {
                    DelegatedMedicalTriageModel scenario = Model(new MedicalTriagePatient[] { new MedicalTriagePatient("p", severity, 0) }, new MedicalTriageStock[0], None(), 60, route == 1, capacity);
                    MedicalTriageDecision d = scenario.Plan().Decisions[0];
                    Check(d.Critical == (severity >= 60) && d.EmergencyTransferRecommended == (severity >= 60 && route == 1 && capacity == 1), "transfer decision matrix");
                    Check(DelegatedMedicalTriageModel.FromXml(scenario.ToXml()).ToXml() == scenario.ToXml(), "scenario XML roundtrip");
                }
            }
        }
    }

    private static void TestInvalidInputs()
    {
        Reject(delegate { new MedicalTriagePatient(null, 1, 1); }, "null ID");
        Reject(delegate { new MedicalTriagePatient("", 1, 1); }, "empty ID");
        Reject(delegate { new MedicalTriagePatient(" p", 1, 1); }, "untrimmed ID");
        Reject(delegate { new MedicalTriagePatient(new string('a', 129), 1, 1); }, "long ID");
        Check(new MedicalTriagePatient(new string('a', 128), 0, Int32.MaxValue).Id.Length == 128, "ID boundary");
        Reject(delegate { new MedicalTriagePatient("bad\n", 1, 1); }, "control ID");
        Reject(delegate { new MedicalTriagePatient("\ud800", 1, 1); }, "surrogate ID");
        string excluded = "Ano" + "maly";
        Reject(delegate { new MedicalTriagePatient(excluded.ToUpperInvariant(), 1, 1); }, "excluded ID case insensitive");
        Reject(delegate { new MedicalTriageStock("prefix" + excluded, 1, 0); }, "excluded stock ID");
        Reject(delegate { new MedicalTriageReservation("r", "p", excluded, 1); }, "excluded reservation ID");
        Reject(delegate { new MedicalTriagePatient("p", -1, 0); }, "severity below range");
        Reject(delegate { new MedicalTriagePatient("p", 101, 0); }, "severity above range");
        Reject(delegate { new MedicalTriagePatient("p", 1, -1); }, "negative need");
        Reject(delegate { new MedicalTriageStock("s", -1, 0); }, "negative stock");
        Reject(delegate { new MedicalTriageStock("s", 0, -1); }, "negative priority");
        Reject(delegate { new MedicalTriageStock("s", 0, 1000001); }, "priority above range");
        Reject(delegate { new MedicalTriageReservation("r", "p", "s", 0); }, "zero reservation");
        Reject(delegate { new MedicalTriageReservation("r", "p", "s", -1); }, "negative reservation");
        Reject(delegate { Model(null, Stocks(), None(), 1, false, 0); }, "null patients");
        Reject(delegate { Model(Patients(), null, None(), 1, false, 0); }, "null stocks");
        Reject(delegate { Model(Patients(), Stocks(), null, 1, false, 0); }, "null reservations");
        Reject(delegate { Model(Patients(), Stocks(), None(), 0, false, 0); }, "threshold low");
        Reject(delegate { Model(Patients(), Stocks(), None(), 101, false, 0); }, "threshold high");
        Reject(delegate { Model(Patients(), Stocks(), None(), 1, false, -1); }, "negative capacity");
        Reject(delegate { Model(new MedicalTriagePatient[] { null }, Stocks(), None(), 1, false, 0); }, "null patient element");
        Reject(delegate { Model(Patients(), new MedicalTriageStock[] { null }, None(), 1, false, 0); }, "null stock element");
        Reject(delegate { Model(Patients(), Stocks(), new MedicalTriageReservation[] { null }, 1, false, 0); }, "null reservation element");
        Reject(delegate { Model(new MedicalTriagePatient[] { Patients()[0], Patients()[0] }, Stocks(), None(), 1, false, 0); }, "duplicate patient");
        Reject(delegate { Model(Patients(), new MedicalTriageStock[] { Stocks()[0], Stocks()[0] }, None(), 1, false, 0); }, "duplicate stock");
        Reject(delegate { Model(Patients(), Stocks(), new MedicalTriageReservation[] { new MedicalTriageReservation("r", "p", "s", 1), new MedicalTriageReservation("r", "p", "s", 1) }, 1, false, 0); }, "duplicate reservation");
        Reject(delegate { Model(Patients(), Stocks(), new MedicalTriageReservation[] { new MedicalTriageReservation("r", "missing", "s", 1) }, 1, false, 0); }, "unknown patient");
        Reject(delegate { Model(Patients(), Stocks(), new MedicalTriageReservation[] { new MedicalTriageReservation("r", "p", "missing", 1) }, 1, false, 0); }, "unknown stock");
        Reject(delegate { Model(Patients(), Stocks(), new MedicalTriageReservation[] { new MedicalTriageReservation("r", "p", "s", 4) }, 1, false, 0); }, "over-reservation");
        Reject(delegate { Model(Patients(), Stocks(), new MedicalTriageReservation[] { new MedicalTriageReservation("r1", "p", "s", 2), new MedicalTriageReservation("r2", "p", "s", 2) }, 1, false, 0); }, "cumulative over-reservation");
        Reject(delegate { Model(Patients(), new MedicalTriageStock[] { new MedicalTriageStock("s", 10, 1) }, new MedicalTriageReservation[] { new MedicalTriageReservation("r", "p", "s", 4) }, 1, false, 0); }, "reservation exceeds need independently");
        Reject(delegate { Model(new MedicalTriagePatient[] { new MedicalTriagePatient("p", 1, 10) }, Stocks(), new MedicalTriageReservation[] { new MedicalTriageReservation("r", "p", "s", 4) }, 1, false, 0); }, "reservation exceeds stock independently");
    }

    private static void TestXml()
    {
        DelegatedMedicalTriageModel m = Model(Patients(), Stocks(), new MedicalTriageReservation[] { new MedicalTriageReservation("r", "p", "s", 1) }, 80, true, 1);
        string xml = m.ToXml();
        DelegatedMedicalTriageModel copy = DelegatedMedicalTriageModel.FromXml(xml);
        Check(copy.ToXml() == xml && copy.Digest == m.Digest, "complete canonical XML roundtrip");
        Check(copy.Patients[0].Id == "p" && copy.Patients[0].Severity == 80 && copy.Patients[0].MedicineNeeded == 3 && copy.Stocks[0].Id == "s" && copy.Stocks[0].Quantity == 3 && copy.Stocks[0].ConsumptionPriority == 1 && copy.Reservations[0].Id == "r" && copy.Reservations[0].PatientId == "p" && copy.Reservations[0].StockId == "s" && copy.Reservations[0].Quantity == 1 && copy.CriticalThreshold == 80 && copy.TransferRouteAvailable && copy.TransferCapacity == 1, "roundtrip all fields");
        DelegatedMedicalTriageModel escaped = Model(new MedicalTriagePatient[] { new MedicalTriagePatient("A&<\"B", 0, 0) }, new MedicalTriageStock[0], None(), 1, false, 0);
        Check(DelegatedMedicalTriageModel.FromXml(escaped.ToXml()).ToXml() == escaped.ToXml(), "XML escaped ID roundtrip");
        Reject(delegate { DelegatedMedicalTriageModel.FromXml(null); }, "null XML");
        Reject(delegate { DelegatedMedicalTriageModel.FromXml(""); }, "empty XML");
        Reject(delegate { DelegatedMedicalTriageModel.FromXml(xml.Replace("severity=\"80\"", "severity=\"79\"")); }, "unrecomputed digest");
        Reject(delegate { DelegatedMedicalTriageModel.FromXml(xml.Replace("digest=\"", "digest=\"0")); }, "invalid digest");
        Reject(delegate { DelegatedMedicalTriageModel.FromXml("<!DOCTYPE medicalTriage [<!ENTITY x 'payload'>]>" + xml); }, "DTD injection");
        Reject(delegate { DelegatedMedicalTriageModel.FromXml("<!DOCTYPE medicalTriage SYSTEM 'file:///nonexistent'>" + xml); }, "external DTD injection");
        Mutant(xml, "version=\"1\"", "version=\"2\"", "version");
        Mutant(xml, "critical=\"80\"", "critical=\"0\"", "threshold");
        Mutant(xml, "route=\"true\"", "route=\"True\"", "route spelling");
        Mutant(xml, "capacity=\"1\"", "capacity=\"01\"", "noncanonical integer");
        Mutant(xml, "capacity=\"1\"", "capacity=\"-1\"", "negative capacity XML");
        Mutant(xml, "severity=\"80\"", "severity=\"101\"", "severity XML");
        Mutant(xml, "need=\"3\"", "need=\"0\"", "reservation exceeds patient need XML");
        Mutant(xml, "priority=\"1\"", "priority=\"1000001\"", "priority XML");
        Mutant(xml, "quantity=\"3\"", "quantity=\"0\"", "reservation exceeds stock XML");
        Mutant(xml, "patient=\"p\"", "patient=\"unknown\"", "dangling patient XML");
        Mutant(xml, "stock=\"s\"", "stock=\"unknown\"", "dangling stock XML");
        Mutant(xml, "<patient ", "<patient extra=\"x\" ", "unknown patient attribute");
        Mutant(xml, " severity=\"80\"", "", "missing patient attribute");
        Mutant(xml, "<stock ", "<unexpected ", "unknown element");
        Mutant(xml, "<patient id=\"p\" severity=\"80\" need=\"3\" />", "<patient id=\"p\" severity=\"80\" need=\"3\"><child /></patient>", "nested content");
        Mutant(xml, "<patient id=\"p\" severity=\"80\" need=\"3\" />", "<patient id=\"p\" severity=\"80\" need=\"3\" /><patient id=\"p\" severity=\"80\" need=\"3\" />", "duplicate patient XML");
        Mutant(xml, "id=\"p\"", "id=\"Ano" + "maly\"", "excluded XML ID");
    }

    public static int Main()
    {
        try { TestPlanning(); TestInvalidInputs(); TestXml(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
